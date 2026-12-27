using System.Security.Claims;
using Domain.Repository;
using Microsoft.AspNetCore.Authentication.JwtBearer;

namespace Api.Authentication;

/// <summary>Checks the account on every request, so deactivation and role changes apply immediately.</summary>
internal static class ActiveUserEvents
{
    internal static async Task ValidateAsync(TokenValidatedContext context)
    {
        var identity = context.Principal?.Identity as ClaimsIdentity;
        var users = context.HttpContext.RequestServices.GetRequiredService<IUserRepository>();
        var user = Guid.TryParse(identity?.FindFirst("sub")?.Value, out var id)
            ? await users.GetAsync(id, context.HttpContext.RequestAborted) : null;
        if (user is not { IsActive: true })
        {
            context.Fail("The account is not active.");
            return;
        }

        foreach (var claim in identity!.FindAll(identity.RoleClaimType).ToArray()) identity.RemoveClaim(claim);
        identity.AddClaim(new Claim(identity.RoleClaimType, user.Role.ToString()));
    }
}
