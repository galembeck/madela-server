using Domain.Enumerator;

namespace Domain.Interfaces;

public interface ICurrentUser
{
    Guid? Id { get; }
    string? Name { get; }
    bool IsAuthenticated { get; }
    IReadOnlySet<Permission> Permissions { get; }
}
