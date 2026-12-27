using Domain.Entities;
using Domain.Enumerator;

namespace Api.DTO.Users;

public sealed record UserResponse(Guid Id, string Name, string Email, UserRole Role, bool IsActive,
    DateTimeOffset? LastAccessAt) : PublicBaseDto(Id)
{
    public static UserResponse From(User user) =>
        new(user.Id, user.Name, user.Email, user.Role, user.IsActive, user.LastAccessAt);
}

/// <param name="Name">Full name, up to 100 characters.</param>
/// <param name="Email">E-mail used to sign in.</param>
/// <param name="Role">ADMIN, FINANCE or PRODUCTION.</param>
/// <param name="Password">Initial password: 8 to 256 characters with at least one number.</param>
public sealed record CreateUserRequest(string? Name, string? Email, UserRole? Role, string? Password);

/// <param name="Name">Full name, up to 100 characters.</param>
/// <param name="Role">ADMIN, FINANCE or PRODUCTION.</param>
/// <param name="IsActive">False blocks access immediately.</param>
public sealed record UpdateUserRequest(string? Name, UserRole? Role, bool? IsActive);
