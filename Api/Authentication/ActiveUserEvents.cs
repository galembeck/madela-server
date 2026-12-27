using System.Security.Claims;
using Domain.Repository;
using Microsoft.AspNetCore.Authentication.JwtBearer;

namespace Api.Authentication;

/// <summary>
/// Reads the account from the database on every request, so deactivation and role changes apply immediately.
/// The role never comes from the token.
/// </summary>
internal static class ActiveUserEvents
{
    internal const string RoleClaim = "role";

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

        foreach (var claim in identity!.FindAll(RoleClaim).ToArray()) identity.RemoveClaim(claim);
        identity.AddClaim(new Claim(RoleClaim, user.Role.ToString()));
    }
}
