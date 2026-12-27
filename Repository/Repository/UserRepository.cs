using Domain.Entities;
using Domain.Repository;
using Microsoft.EntityFrameworkCore;

namespace Repository;

public sealed class UserRepository(AppDbContext context) : BaseRepository<User, Guid>(context), IUserRepository
{
    public Task<User?> FindByEmailAsync(string email, CancellationToken ct = default) =>
        Query().SingleOrDefaultAsync(user => user.Email == email, ct);

    public Task<bool> IsEmailReservedAsync(string email, CancellationToken ct = default) =>
        IncludingDeleted.AnyAsync(user => user.Email == email, ct);
}
