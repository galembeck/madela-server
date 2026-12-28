using Domain.Data.Models;
using Domain.Entities;
using Domain.Enumerator;
using Domain.Exceptions;
using Domain.Interfaces;
using Domain.Repository;

namespace Domain.Services;

public sealed class OrderService(IOrderRepository orders, IProductRepository products, IUnitOfWork unitOfWork)
    : IOrderService
{
    public async Task<List<OrderView>> ListOpenAsync(CancellationToken ct = default)
    {
        var open = await orders.GetAllAsync(x => x.Status == OrderStatus.OPEN, ct);
        var byId = await GetProductsAsync(open, ct);
        var situations = OrderPlanner.Plan(open, byId);
        return [.. OrderPlanner.Prioritize(open).Select(order => new OrderView(order, situations[order.Id], byId))];
    }

    public async Task<List<ProductDemand>> ListDemandsAsync(CancellationToken ct = default)
    {
        var open = await orders.GetAllAsync(x => x.Status == OrderStatus.OPEN, ct);
        var sold = open.SelectMany(x => x.Items).GroupBy(x => x.ProductId)
            .ToDictionary(x => x.Key, x => x.Sum(item => item.Quantity));
        return [.. (await products.GetAllAsync(ct: ct))
            .Select(product => new ProductDemand(product, sold.GetValueOrDefault(product.Id)))
            .Where(demand => demand.Missing > 0)
            .OrderByDescending(demand => demand.Sold > demand.Product.Stock)
            .ThenByDescending(demand => demand.Missing)
            .ThenBy(demand => demand.Product.Name)];
    }

    public async Task<OrderView> GetByIdAsync(Guid id, CancellationToken ct = default)
    {
        var order = await orders.GetAsync(id, ct) ?? throw NotFound();
        if (order.Status != OrderStatus.OPEN) return new(order, null, await GetProductsAsync([order], ct));

        // The situation depends on the other open orders, which share the same stock.
        return (await ListOpenAsync(ct)).FirstOrDefault(x => x.Order.Id == id) ?? throw NotFound();
    }

    public async Task<OrderView> CreateAsync(OrderInput input, CancellationToken ct = default)
    {
        await EnsureValidAsync(input, null, ct);
        var order = await orders.InsertAsync(new Order
        {
            Channel = input.Channel,
            Code = OrderRules.NormalizeCode(input.Code),
            OrderedOn = input.OrderedOn,
            ShipBy = input.ShipBy,
            ShippingService = input.ShippingService.Trim(),
            Recipient = input.Recipient.Trim(),
            City = input.City.Trim(),
            State = input.State.Trim().ToUpperInvariant(),
            Items = [.. input.Items.Select(x => new OrderItem { ProductId = x.ProductId, Quantity = x.Quantity })]
        }, ct: ct);
        return await GetByIdAsync(order.Id, ct);
    }

    public async Task<OrderView> UpdateAsync(Guid id, OrderInput input, CancellationToken ct = default)
    {
        await EnsureValidAsync(input, id, ct);
        await using (var transaction = await unitOfWork.BeginTransactionAsync(ct))
        {
            if (!await orders.LockOpenAsync(id, ct)) throw await NotOpenAsync(id, ct);
            await orders.UpdatePartialAsync(id, order =>
            {
                order.Channel = input.Channel;
                order.Code = OrderRules.NormalizeCode(input.Code);
                order.OrderedOn = input.OrderedOn;
                order.ShipBy = input.ShipBy;
                order.ShippingService = input.ShippingService.Trim();
                order.Recipient = input.Recipient.Trim();
                order.City = input.City.Trim();
                order.State = input.State.Trim().ToUpperInvariant();
                ReplaceItems(order.Items, input.Items);
            }, ct: ct);
            await transaction.CommitAsync(ct);
        }
        return await GetByIdAsync(id, ct);
    }

    public async Task<OrderView> ShipAsync(Guid id, CancellationToken ct = default)
    {
        await using (var transaction = await unitOfWork.BeginTransactionAsync(ct))
        {
            if (!await orders.CloseAsync(id, OrderStatus.SHIPPED, ct)) throw await NotOpenAsync(id, ct);
            var order = await orders.GetAsync(id, ct) ?? throw NotFound();

            // Always in the same sequence, so two shipments can't block each other.
            foreach (var item in order.Items.OrderBy(x => x.ProductId))
                if (!await products.TakeStockAsync(item.ProductId, item.Quantity, ct))
                    throw new BusinessException("There is not enough stock to ship this order.");
            await transaction.CommitAsync(ct);
        }
        return await GetByIdAsync(id, ct);
    }

    public async Task<OrderView> CancelAsync(Guid id, CancellationToken ct = default)
    {
        if (!await orders.CloseAsync(id, OrderStatus.CANCELED, ct)) throw await NotOpenAsync(id, ct);
        return await GetByIdAsync(id, ct);
    }

    private async Task<Dictionary<Guid, Product>> GetProductsAsync(IEnumerable<Order> source, CancellationToken ct) =>
        (await products.GetByIdsAsync(source.SelectMany(x => x.Items).Select(x => x.ProductId).Distinct(), ct))
        .ToDictionary(x => x.Id);

    private async Task EnsureValidAsync(OrderInput input, Guid? id, CancellationToken ct)
    {
        if (await orders.IsCodeReservedAsync(input.Channel, OrderRules.NormalizeCode(input.Code), id, ct))
            throw new ConflictException("This channel already has an order with this code.");
        var ids = input.Items.Select(x => x.ProductId).ToArray();
        if (await products.CountAsync(x => ids.Contains(x.Id), ct) != ids.Length)
            throw new BusinessException("One of the products does not exist.");
    }

    private static void ReplaceItems(List<OrderItem> current, IReadOnlyList<OrderItemInput> next)
    {
        current.RemoveAll(item => next.All(x => x.ProductId != item.ProductId));
        foreach (var input in next)
        {
            if (current.Find(x => x.ProductId == input.ProductId) is { } existing) existing.Quantity = input.Quantity;
            else current.Add(new OrderItem { ProductId = input.ProductId, Quantity = input.Quantity });
        }
    }

    private async Task<DomainException> NotOpenAsync(Guid id, CancellationToken ct) =>
        await orders.ExistsAsync(x => x.Id == id, ct)
            ? new BusinessException("This order was already shipped or canceled.") : NotFound();

    private static NotFoundException NotFound() => new("Order not found.");
}
