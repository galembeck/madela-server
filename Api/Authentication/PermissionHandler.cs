using Domain.Interfaces;
using Microsoft.AspNetCore.Authorization;

namespace Api.Authentication;

internal sealed class PermissionHandler(ICurrentUser user) : AuthorizationHandler<RequirePermissionAttribute>
{
    protected override Task HandleRequirementAsync(AuthorizationHandlerContext context,
        RequirePermissionAttribute requirement)
    {
        if (user.Permissions.Contains(requirement.Permission)) context.Succeed(requirement);
        return Task.CompletedTask;
    }
}
