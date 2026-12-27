using Domain.Entities;
using Domain.Enumerator;
using Domain.Exceptions;
using Domain.Interfaces;
using Domain.Repository;

namespace Domain.Services;

public sealed class UserService(IUserRepository users, IRepository<RefreshToken, Guid> refreshTokens,
    IPasswordService passwords, IUnitOfWork unitOfWork) : BaseService<User, IUserRepository>(users), IUserService
{
    public async Task<User> CreateAsync(NewUser input, CancellationToken ct = default)
    {
        var name = input.Name.Trim();
        var email = UserRules.NormalizeEmail(input.Email);
        if (name.Length is 0 or > UserRules.NameMaxLength)
            throw new RequestValidationException("Enter a name of 1 to 100 characters.");
        if (email.Length > UserRules.EmailMaxLength || !System.Net.Mail.MailAddress.TryCreate(email, out var parsed) || parsed.Address != email)
            throw new RequestValidationException("Enter a valid e-mail.");
        if (!Enum.IsDefined(input.Role))
            throw new RequestValidationException("Invalid role.");
        if (!UserRules.IsValidPassword(input.Password))
            throw new RequestValidationException(UserRules.PasswordMessage);
        if (await Repository.IsEmailReservedAsync(email, ct))
            throw new ConflictException("This e-mail is already registered.");

        return await InsertAsync(new User
        {
            Name = name,
            Email = email,
            Role = input.Role,
            PasswordHash = passwords.Hash(input.Password)
        }, ct);
    }

    public async Task<User> UpdateProfileAsync(Guid id, string name, UserRole role, bool isActive, Guid? actorId,
        CancellationToken ct = default)
    {
        if (id == actorId && (role != UserRole.ADMIN || !isActive))
            throw new BusinessException("You cannot remove your own admin access.");

        await using var transaction = await unitOfWork.BeginTransactionAsync(ct);
        var user = await UpdatePartialAsync(id, row =>
        {
            row.Name = name.Trim();
            row.Role = role;
            row.IsActive = isActive;
        }, ct);
        if (!isActive) await refreshTokens.ExecuteSoftDeleteAsync(x => x.UserId == id, ct: ct);
        await transaction.CommitAsync(ct);
        return user;
    }
}
