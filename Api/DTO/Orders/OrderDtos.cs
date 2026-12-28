using Domain.Data.Models;
using Domain.Enumerator;
using Domain.Services;

namespace Api.DTO.Orders;

public sealed record OrderItemResponse(Guid ProductId, string ProductName, string? PhotoUrl, int Quantity);

/// <summary>A production batch. Orders have none until production exists in the API.</summary>
public sealed record OrderBatchResponse(string Code, DateOnly DueDate, bool IsLate);

/// <param name="Id">Order ID.</param>
/// <param name="Channel">Where the order was sold.</param>
/// <param name="Code">Order number in the sales channel.</param>
/// <param name="OrderedOn">Date of the sale.</param>
/// <param name="ShipBy">Last day to ship.</param>
/// <param name="ShippingService">Carrier or service, such as Correios PAC.</param>
/// <param name="Recipient">Who receives the order.</param>
/// <param name="City">Destination city.</param>
/// <param name="State">Destination state, with two letters.</param>
/// <param name="Status">OPEN, SHIPPED or CANCELED.</param>
/// <param name="Situation">What an open order waits for. Null once it is shipped or canceled.</param>
/// <param name="Batch">Always null until production exists in the API.</param>
/// <param name="ClosedAt">When it was shipped or canceled.</param>
/// <param name="Items">Products and quantities.</param>
public sealed record OrderResponse(Guid Id, SalesChannel Channel, string Code, DateOnly OrderedOn, DateOnly ShipBy,
    string ShippingService, string Recipient, string City, string State, OrderStatus Status, OrderSituation? Situation,
    OrderBatchResponse? Batch, DateTimeOffset? ClosedAt, IReadOnlyList<OrderItemResponse> Items) : PublicBaseDto(Id)
{
    public static OrderResponse From(OrderView view)
    {
        var order = view.Order;
        return new(order.Id, order.Channel, order.Code, order.OrderedOn, order.ShipBy, order.ShippingService,
            order.Recipient, order.City, order.State, order.Status, view.Situation, null, order.ClosedAt,
            [.. order.Items.Select(item => (Item: item, Product: view.Products[item.ProductId]))
                .OrderBy(x => x.Product.Name)
                .Select(x => new OrderItemResponse(x.Item.ProductId, x.Product.Name, x.Product.PhotoUrl, x.Item.Quantity))]);
    }
}

/// <param name="ProductId">Product ID.</param>
/// <param name="ProductName">Product name.</param>
/// <param name="PhotoUrl">Address of the photo.</param>
/// <param name="Sold">Pieces in open orders.</param>
/// <param name="Stock">Finished pieces in stock.</param>
/// <param name="MinimumStock">Pieces the stock should always have.</param>
/// <param name="Missing">Pieces to produce: sold plus the minimum, minus the stock.</param>
/// <param name="WoodSpecies">Wood used by the product.</param>
/// <param name="WoodArea">Wood needed for the missing pieces, in square meters.</param>
/// <param name="BatchPieces">Always null until production exists in the API.</param>
public sealed record ProductDemandResponse(Guid ProductId, string ProductName, string? PhotoUrl, int Sold, int Stock,
    int MinimumStock, int Missing, WoodSpecies? WoodSpecies, decimal? WoodArea, int? BatchPieces)
{
    public static ProductDemandResponse From(ProductDemand demand)
    {
        var product = demand.Product;
        return new(product.Id, product.Name, product.PhotoUrl, demand.Sold, product.Stock, product.MinimumStock,
            demand.Missing, product.WoodSpecies, product.WoodArea * demand.Missing, null);
    }
}

/// <param name="ProductId">Product ID.</param>
/// <param name="Quantity">Pieces, from 1 to 1000.</param>
public sealed record OrderItemRequest(Guid? ProductId, int? Quantity);

/// <param name="Channel">NUVEMSHOP, MERCADO_LIVRE, SHOPEE or SHEIN.</param>
/// <param name="Code">Order number in the sales channel. Must be unique within it.</param>
/// <param name="OrderedOn">Date of the sale.</param>
/// <param name="ShipBy">Last day to ship. Cannot be before the sale.</param>
/// <param name="ShippingService">Carrier or service, such as Correios PAC.</param>
/// <param name="Recipient">Who receives the order.</param>
/// <param name="City">Destination city.</param>
/// <param name="State">Destination state, with two letters.</param>
/// <param name="Items">From 1 to 50 products, each one only once.</param>
public sealed record OrderRequest(SalesChannel? Channel, string? Code, DateOnly? OrderedOn, DateOnly? ShipBy,
    string? ShippingService, string? Recipient, string? City, string? State, IReadOnlyList<OrderItemRequest>? Items)
{
    public OrderInput ToInput() => new(Channel!.Value, Code!, OrderedOn!.Value, ShipBy!.Value, ShippingService!,
        Recipient!, City!, State!, [.. Items!.Select(x => new OrderItemInput(x.ProductId!.Value, x.Quantity!.Value))]);
}
