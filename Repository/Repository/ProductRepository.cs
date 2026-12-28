using Domain.Entities;
using Domain.Repository;
using Microsoft.EntityFrameworkCore;

namespace Repository;

public sealed class ProductRepository(AppDbContext context) : BaseRepository<Product, Guid>(context), IProductRepository
{
    public Task<bool> IsNameReservedAsync(string name, Guid? exceptId, CancellationToken ct = default) =>
        IncludingDeleted.AnyAsync(x => x.Name.ToLower() == name.ToLower() && x.Id != exceptId, ct);

    public async Task<bool> TakeStockAsync(Guid id, int quantity, CancellationToken ct = default)
    {
        var now = DateTimeOffset.UtcNow;
        var actor = Context.ResolveActor(null);
        return await Entities.Where(x => x.Id == id && x.Stock >= quantity).ExecuteUpdateAsync(set => set
            .SetProperty(x => x.Stock, x => x.Stock - quantity)
            .SetProperty(x => x.UpdatedAt, now)
            .SetProperty(x => x.UpdatedBy, actor), ct) == 1;
    }
}
