using Domain.Data.Models;
using Domain.Enumerator;

namespace Domain.Services;

public sealed record OrderItemInput(Guid ProductId, int Quantity);

public sealed record OrderInput(SalesChannel Channel, string Code, DateOnly OrderedOn, DateOnly ShipBy,
    string ShippingService, string Recipient, string City, string State, IReadOnlyList<OrderItemInput> Items);

public interface IOrderService
{
    /// <summary>All open orders, the most urgent first.</summary>
    Task<List<OrderView>> ListOpenAsync(CancellationToken ct = default);

    /// <summary>Products that need more pieces to cover the open orders and the minimum stock.</summary>
    Task<List<ProductDemand>> ListDemandsAsync(CancellationToken ct = default);

    Task<OrderView> GetByIdAsync(Guid id, CancellationToken ct = default);
    Task<OrderView> CreateAsync(OrderInput input, CancellationToken ct = default);
    Task<OrderView> UpdateAsync(Guid id, OrderInput input, CancellationToken ct = default);

    /// <summary>Closes the order and takes its pieces out of the stock.</summary>
    Task<OrderView> ShipAsync(Guid id, CancellationToken ct = default);

    Task<OrderView> CancelAsync(Guid id, CancellationToken ct = default);
}
