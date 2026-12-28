using Domain.Entities;
using Domain.Exceptions;
using Domain.Repository;

namespace Domain.Services;

public sealed class ProductService(IProductRepository products) : IProductService
{
    public async Task<List<Product>> ListAsync(CancellationToken ct = default) =>
        [.. (await products.GetAllAsync(ct: ct)).OrderBy(x => x.Name, StringComparer.InvariantCultureIgnoreCase)];

    public async Task<Product> GetByIdAsync(Guid id, CancellationToken ct = default) =>
        await products.GetAsync(id, ct) ?? throw new NotFoundException("Product not found.");

    public async Task<Product> CreateAsync(ProductInput input, CancellationToken ct = default)
    {
        await EnsureNameIsFreeAsync(input.Name, null, ct);
        return await products.InsertAsync(Build(Guid.CreateVersion7(), 0, input), ct: ct);
    }

    public async Task<Product> UpdateAsync(Guid id, uint version, ProductInput input, CancellationToken ct = default)
    {
        await EnsureNameIsFreeAsync(input.Name, id, ct);
        return await products.UpdateAsync(Build(id, version, input), ct: ct);
    }

    private async Task EnsureNameIsFreeAsync(string name, Guid? exceptId, CancellationToken ct)
    {
        if (await products.IsNameReservedAsync(name.Trim(), exceptId, ct))
            throw new BusinessException("There is already a product with this name.");
    }

    private static Product Build(Guid id, uint version, ProductInput input) => new()
    {
        Id = id,
        Version = version,
        Name = input.Name.Trim(),
        PhotoUrl = string.IsNullOrWhiteSpace(input.PhotoUrl) ? null : input.PhotoUrl.Trim(),
        Stock = input.Stock,
        MinimumStock = input.MinimumStock,
        WoodSpecies = input.WoodSpecies,
        WoodArea = input.WoodArea
    };
}
