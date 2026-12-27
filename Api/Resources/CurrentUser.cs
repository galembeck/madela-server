using System.Security.Claims;
using Api.Authentication;
using Domain.Authorization;
using Domain.Enumerator;
using Domain.Interfaces;

namespace Api.Resources;

internal sealed class CurrentUser(IHttpContextAccessor accessor) : ICurrentUser
{
    private ClaimsPrincipal? Principal => accessor.HttpContext?.User;
    public bool IsAuthenticated => Principal?.Identity?.IsAuthenticated == true;
    public Guid? Id => IsAuthenticated && Guid.TryParse(Principal?.FindFirstValue("sub"), out var id) ? id : null;
    public string? Name => Principal?.Identity?.Name;
    public IReadOnlySet<Permission> Permissions => RolePermissions.For(Role);

    private UserRole? Role => IsAuthenticated &&
        Enum.TryParse<UserRole>(Principal?.FindFirstValue(ActiveUserEvents.RoleClaim), out var role) ? role : null;
}
