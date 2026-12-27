using Domain.Enumerator;
using Microsoft.AspNetCore.Authorization;

namespace Api.Authentication;

/// <summary>Only lets in users whose role has the permission. Repeated attributes must all pass.</summary>
[AttributeUsage(AttributeTargets.Class | AttributeTargets.Method, AllowMultiple = true)]
public sealed class RequirePermissionAttribute(Permission permission)
    : AuthorizeAttribute, IAuthorizationRequirement, IAuthorizationRequirementData
{
    public Permission Permission => permission;

    public IEnumerable<IAuthorizationRequirement> GetRequirements() => [this];
}
