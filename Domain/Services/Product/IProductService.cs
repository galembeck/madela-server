using Domain.Entities;
using Domain.Enumerator;

namespace Domain.Services;

public sealed record ProductInput(string Name, string? PhotoUrl, int Stock, int MinimumStock,
    WoodSpecies? WoodSpecies, decimal? WoodArea);

public interface IProductService
{
    Task<List<Product>> ListAsync(CancellationToken ct = default);
    Task<Product> GetByIdAsync(Guid id, CancellationToken ct = default);
    Task<Product> CreateAsync(ProductInput input, CancellationToken ct = default);

    /// <param name="version">Version the person was editing. A newer one is never overwritten.</param>
    Task<Product> UpdateAsync(Guid id, uint version, ProductInput input, CancellationToken ct = default);
}
