using Domain.Entities;

namespace Domain.Repository;

public interface IProductRepository : IRepository<Product, Guid>
{
    Task<bool> IsNameReservedAsync(string name, Guid? exceptId, CancellationToken ct = default);

    /// <summary>Takes pieces out of the stock in one step. Returns false, changing nothing, when there are not enough.</summary>
    Task<bool> TakeStockAsync(Guid id, int quantity, CancellationToken ct = default);
}
