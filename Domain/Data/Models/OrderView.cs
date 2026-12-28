using Domain.Entities;
using Domain.Enumerator;

namespace Domain.Data.Models;

/// <param name="Situation">Null once the order is shipped or canceled.</param>
/// <param name="Products">Every product in the order, by ID.</param>
public sealed record OrderView(Order Order, OrderSituation? Situation, IReadOnlyDictionary<Guid, Product> Products);
