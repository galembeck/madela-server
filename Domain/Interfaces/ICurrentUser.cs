namespace Domain.Interfaces;

public interface ICurrentUser
{
    Guid? Id { get; }
    string? Name { get; }
    bool IsAuthenticated { get; }
    IReadOnlyList<string> Roles { get; }
}
