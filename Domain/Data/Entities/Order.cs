using Domain.Enumerator;

namespace Domain.Entities;

public sealed class Order : BaseEntity
{
    public required SalesChannel Channel { get; set; }

    /// <summary>The order number in the sales channel. Unique within the channel.</summary>
    public required string Code { get; set; }

    public required DateOnly OrderedOn { get; set; }
    public required DateOnly ShipBy { get; set; }
    public required string ShippingService { get; set; }
    public required string Recipient { get; set; }
    public required string City { get; set; }
    public required string State { get; set; }
    public OrderStatus Status { get; set; } = OrderStatus.OPEN;

    /// <summary>When the order was shipped or canceled.</summary>
    public DateTimeOffset? ClosedAt { get; set; }

    public List<OrderItem> Items { get; init; } = [];
}

public sealed class OrderItem
{
    public required Guid ProductId { get; init; }
    public required int Quantity { get; set; }
}
