using Domain.Data.Models;

namespace Domain.Services;

public interface IAuthService
{
    Task<AuthSession> AuthenticateAsync(string email, string password, CancellationToken ct = default);
    Task<AuthSession> RefreshAsync(string refreshToken, CancellationToken ct = default);
    Task RevokeAsync(string refreshToken, Guid userId, CancellationToken ct = default);
    Task SendRecoveryCodeAsync(string email, CancellationToken ct = default);
    Task VerifyRecoveryCodeAsync(string email, string code, CancellationToken ct = default);
    Task RecoverPasswordAsync(string email, string code, string password, CancellationToken ct = default);
}
