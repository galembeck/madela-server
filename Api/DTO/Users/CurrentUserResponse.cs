using Domain.Authorization;
using Domain.Entities;
using Domain.Enumerator;

namespace Api.DTO.Users;

/// <param name="Id">User ID.</param>
/// <param name="Name">Full name.</param>
/// <param name="Email">E-mail used to sign in.</param>
/// <param name="Permissions">Only for choosing what to show. Every endpoint checks the permission again.</param>
public sealed record CurrentUserResponse(Guid Id, string Name, string Email,
    IReadOnlyList<Permission> Permissions) : PublicBaseDto(Id)
{
    public static CurrentUserResponse From(User user) =>
        new(user.Id, user.Name, user.Email, [.. RolePermissions.For(user.Role).Order()]);
}
