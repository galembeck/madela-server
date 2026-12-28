using Domain.Entities;
using Domain.Enumerator;
using Domain.Repository;
using Microsoft.EntityFrameworkCore;

namespace Repository;

public sealed class OrderRepository(AppDbContext context) : BaseRepository<Order, Guid>(context), IOrderRepository
{
    public Task<bool> IsCodeReservedAsync(SalesChannel channel, string code, Guid? exceptId, CancellationToken ct = default) =>
        IncludingDeleted.AnyAsync(x => x.Channel == channel && x.Code == code && x.Id != exceptId, ct);

    public async Task<bool> LockOpenAsync(Guid id, CancellationToken ct = default)
    {
        // An update holds the row lock until the transaction ends.
        var now = DateTimeOffset.UtcNow;
        var actor = Context.ResolveActor(null);
        return await Entities.Where(x => x.Id == id && x.Status == OrderStatus.OPEN).ExecuteUpdateAsync(set => set
            .SetProperty(x => x.UpdatedAt, now)
            .SetProperty(x => x.UpdatedBy, actor), ct) == 1;
    }

    public async Task<bool> CloseAsync(Guid id, OrderStatus status, CancellationToken ct = default)
    {
        var now = DateTimeOffset.UtcNow;
        var actor = Context.ResolveActor(null);
        return await Entities.Where(x => x.Id == id && x.Status == OrderStatus.OPEN).ExecuteUpdateAsync(set => set
            .SetProperty(x => x.Status, status)
            .SetProperty(x => x.ClosedAt, now)
            .SetProperty(x => x.UpdatedAt, now)
            .SetProperty(x => x.UpdatedBy, actor), ct) == 1;
    }
}
