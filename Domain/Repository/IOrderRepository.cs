using Domain.Entities;
using Domain.Enumerator;

namespace Domain.Repository;

public interface IOrderRepository : IRepository<Order, Guid>
{
    Task<bool> IsCodeReservedAsync(SalesChannel channel, string code, Guid? exceptId, CancellationToken ct = default);

    /// <summary>Keeps others from changing an open order until the transaction ends. Returns false when it is not open.</summary>
    Task<bool> LockOpenAsync(Guid id, CancellationToken ct = default);

    /// <summary>Ships or cancels an open order. Returns false when it is not open.</summary>
    Task<bool> CloseAsync(Guid id, OrderStatus status, CancellationToken ct = default);
}
