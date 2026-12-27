using Domain.Entities;
namespace Domain.Repository;

public interface IUserRepository : IRepository<User, Guid>
{
    Task<User?> FindByEmailAsync(string email, CancellationToken ct = default);
    Task<bool> IsEmailReservedAsync(string email, CancellationToken ct = default);
}
