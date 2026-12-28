using Domain.Entities;

namespace Domain.Data.Models;

/// <param name="Sold">Pieces in open orders.</param>
public sealed record ProductDemand(Product Product, int Sold)
{
    /// <summary>Pieces needed to cover the open orders and still keep the minimum stock.</summary>
    public int Missing => Math.Max(Sold + Product.MinimumStock - Product.Stock, 0);
}
