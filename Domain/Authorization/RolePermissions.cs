using System.Collections.Frozen;
using Domain.Enumerator;

namespace Domain.Authorization;

/// <summary>What each role can do. A role that is not listed here can do nothing.</summary>
public static class RolePermissions
{
    private static readonly FrozenDictionary<UserRole, FrozenSet<Permission>> ByRole =
        new Dictionary<UserRole, FrozenSet<Permission>>
        {
            [UserRole.ADMIN] = Enum.GetValues<Permission>().ToFrozenSet(),
            [UserRole.FINANCE] = FrozenSet.Create(
                Permission.ORDERS_VIEW,
                Permission.PRODUCTION_VIEW,
                Permission.PRODUCTS_VIEW,
                Permission.PURCHASES_VIEW,
                Permission.PURCHASES_EDIT,
                Permission.FINANCE_VIEW,
                Permission.FINANCE_EDIT,
                Permission.REPORTS_VIEW,
                Permission.SETTINGS_COSTS,
                Permission.SETTINGS_EXPENSES),
            [UserRole.PRODUCTION] = FrozenSet.Create(
                Permission.ORDERS_VIEW,
                Permission.PRODUCTION_VIEW,
                Permission.PRODUCTION_EDIT,
                Permission.PRODUCTS_VIEW,
                Permission.PURCHASES_VIEW)
        }.ToFrozenDictionary();

    public static IReadOnlySet<Permission> For(UserRole? role) =>
        role is { } value && ByRole.TryGetValue(value, out var permissions) ? permissions : FrozenSet<Permission>.Empty;
}
