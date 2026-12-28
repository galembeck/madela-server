using Domain.Entities;
using Domain.Enumerator;

namespace Domain.Services;

/// <summary>Shares the stock among the open orders.</summary>
public static class OrderPlanner
{
    /// <summary>The order in which open orders get the stock: first the ones that must ship first.</summary>
    public static List<Order> Prioritize(IEnumerable<Order> orders) =>
        [.. orders.OrderBy(x => x.ShipBy).ThenBy(x => x.OrderedOn).ThenBy(x => x.Id)];

    /// <summary>
    /// An order is ready when the stock covers all its items. An order that can't be completed holds no stock,
    /// so the next ones can still ship.
    /// </summary>
    public static Dictionary<Guid, OrderSituation> Plan(IEnumerable<Order> openOrders,
        IReadOnlyDictionary<Guid, Product> products)
    {
        var available = products.ToDictionary(x => x.Key, x => x.Value.Stock);
        var situations = new Dictionary<Guid, OrderSituation>();
        foreach (var order in Prioritize(openOrders))
        {
            var isReady = order.Items.All(item => available.GetValueOrDefault(item.ProductId) >= item.Quantity);
            if (isReady)
                foreach (var item in order.Items)
                    available[item.ProductId] -= item.Quantity;
            situations[order.Id] = isReady ? OrderSituation.READY : OrderSituation.MISSING_BATCH;
        }
        return situations;
    }
}
