using System.Security.Cryptography;
using System.Text;
using Domain.Data.Models;
using Domain.Entities;
using Domain.Exceptions;
using Domain.Interfaces;
using Domain.Repository;

namespace Domain.Services;

public sealed class AuthService(IUserRepository users, IRepository<RefreshToken, Guid> refreshTokens,
    IPasswordService passwords, IEmailService emails, IUnitOfWork unitOfWork, AuthSettings settings) : IAuthService
{
    // Leaves out characters that are easy to confuse, such as 0 and O.
    private const string CodeAlphabet = "ABCDEFGHJKLMNPQRSTUVWXYZ23456789";
    public const int RecoveryCodeLength = 6;

    public async Task<AuthSession> AuthenticateAsync(string email, string password, CancellationToken ct = default)
    {
        var user = await users.FindByEmailAsync(UserRules.NormalizeEmail(email), ct);
        if (!passwords.Verify(user?.PasswordHash, password) || user is not { IsActive: true })
            throw new UnauthorizedException("Invalid e-mail or password.");
        return await StartSessionAsync(user, ct);
    }

    public async Task<AuthSession> RefreshAsync(string refreshToken, CancellationToken ct = default)
    {
        var hash = HashToken(refreshToken);
        var saved = (await refreshTokens.GetAllAsync(x => x.TokenHash == hash, ct)).SingleOrDefault();
        if (saved == null || saved.ExpiresAt <= DateTimeOffset.UtcNow) throw InvalidSession();

        // Each token works once. When two requests race, only one deletes the row.
        if (await refreshTokens.ExecuteSoftDeleteAsync(x => x.Id == saved.Id, saved.UserId.ToString(), ct) != 1)
            throw InvalidSession();

        var user = await users.GetAsync(saved.UserId, ct);
        if (user is not { IsActive: true }) throw InvalidSession();
        return await StartSessionAsync(user, ct);
    }

    public async Task RevokeAsync(string refreshToken, Guid userId, CancellationToken ct = default)
    {
        var hash = HashToken(refreshToken);
        await refreshTokens.ExecuteSoftDeleteAsync(x => x.TokenHash == hash && x.UserId == userId, ct: ct);
    }

    public async Task SendRecoveryCodeAsync(string email, CancellationToken ct = default)
    {
        var user = await users.FindByEmailAsync(UserRules.NormalizeEmail(email), ct);
        var now = DateTimeOffset.UtcNow;
        var code = RandomNumberGenerator.GetString(CodeAlphabet, RecoveryCodeLength);
        var codeHash = passwords.Hash(code);
        // Callers get the same answer for unknown accounts, and at most one e-mail a minute goes to each account.
        if (user is not { IsActive: true } ||
            user.RecoveryCodeExpiresAt > now.AddMinutes(settings.RecoveryCodeMinutes - 1)) return;

        await users.UpdatePartialAsync(user.Id, row =>
        {
            row.RecoveryCodeHash = codeHash;
            row.RecoveryCodeExpiresAt = now.AddMinutes(settings.RecoveryCodeMinutes);
            row.RecoveryAttempts = 0;
        }, ct: ct);
        emails.SendRecoveryCode(user.Email, user.Name, code, settings.RecoveryCodeMinutes);
    }

    public async Task VerifyRecoveryCodeAsync(string email, string code, CancellationToken ct = default)
    {
        var id = await CheckRecoveryCodeAsync(email, code, ct);
        // Give the attempt back, so only wrong codes use up the limit.
        await users.UpdatePartialAsync(id, row => row.RecoveryAttempts--, ct: ct);
    }

    public async Task RecoverPasswordAsync(string email, string code, string password, CancellationToken ct = default)
    {
        if (!UserRules.IsValidPassword(password)) throw new RequestValidationException(UserRules.PasswordMessage);

        var id = await CheckRecoveryCodeAsync(email, code, ct);
        await using var transaction = await unitOfWork.BeginTransactionAsync(ct);
        await users.UpdatePartialAsync(id, row =>
        {
            row.PasswordHash = passwords.Hash(password);
            row.RecoveryCodeHash = null;
            row.RecoveryCodeExpiresAt = null;
            row.RecoveryAttempts = 0;
        }, id.ToString(), ct);
        await refreshTokens.ExecuteSoftDeleteAsync(x => x.UserId == id, id.ToString(), ct);
        await transaction.CommitAsync(ct);
    }

    private async Task<Guid> CheckRecoveryCodeAsync(string email, string code, CancellationToken ct)
    {
        var user = await users.FindByEmailAsync(UserRules.NormalizeEmail(email), ct);
        var canTry = user is { IsActive: true, RecoveryCodeHash: not null } &&
            user.RecoveryCodeExpiresAt > DateTimeOffset.UtcNow && user.RecoveryAttempts < settings.RecoveryMaxAttempts;

        // Count the attempt before checking the code, so parallel guesses cannot skip the limit.
        if (canTry) user = await users.UpdatePartialAsync(user!.Id, row => row.RecoveryAttempts++, ct: ct);
        if (!passwords.Verify(canTry ? user!.RecoveryCodeHash : null, code.Trim().ToUpperInvariant()))
            throw new BusinessException("Invalid or expired code.");
        return user!.Id;
    }

    private async Task<AuthSession> StartSessionAsync(User user, CancellationToken ct)
    {
        var token = Convert.ToHexString(RandomNumberGenerator.GetBytes(64));
        var now = DateTimeOffset.UtcNow;
        var expiresAt = now.AddDays(settings.RefreshTokenDays);
        var actor = user.Id.ToString();
        await refreshTokens.InsertAsync(new RefreshToken
        {
            UserId = user.Id,
            TokenHash = HashToken(token),
            ExpiresAt = expiresAt
        }, actor, ct);
        await users.ExecuteUpdateAsync(x => x.Id == user.Id, x => x.LastAccessAt, now, actor, ct);
        return new(user, token, expiresAt);
    }

    private static string HashToken(string token) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token)));

    private static UnauthorizedException InvalidSession() => new("The session has expired. Sign in again.");
}
