using Domain.Entities;
using Domain.Enumerator;
using Domain.Services;

namespace Api.DTO.Products;

/// <param name="Id">Product ID.</param>
/// <param name="Version">Send it back when updating, so newer changes are not overwritten.</param>
/// <param name="Name">Product name.</param>
/// <param name="PhotoUrl">Address of the photo.</param>
/// <param name="Stock">Finished pieces in stock.</param>
/// <param name="MinimumStock">Pieces the stock should always have.</param>
/// <param name="WoodSpecies">TEAK or PINE.</param>
/// <param name="WoodArea">Wood used by one piece, in square meters.</param>
public sealed record ProductResponse(Guid Id, uint Version, string Name, string? PhotoUrl, int Stock, int MinimumStock,
    WoodSpecies? WoodSpecies, decimal? WoodArea) : PublicBaseDto(Id)
{
    public static ProductResponse From(Product product) => new(product.Id, product.Version, product.Name,
        product.PhotoUrl, product.Stock, product.MinimumStock, product.WoodSpecies, product.WoodArea);
}

/// <param name="Name">Product name, up to 100 characters. Must be unique.</param>
/// <param name="PhotoUrl">Optional HTTPS address of the photo.</param>
/// <param name="Stock">Finished pieces in stock.</param>
/// <param name="MinimumStock">Pieces the stock should always have.</param>
/// <param name="WoodSpecies">TEAK or PINE. Leave it out, with the area, for products without wood.</param>
/// <param name="WoodArea">Wood used by one piece, in square meters.</param>
/// <param name="Version">Version being edited. Required when updating, ignored when creating.</param>
public sealed record ProductRequest(string? Name, string? PhotoUrl, int? Stock, int? MinimumStock,
    WoodSpecies? WoodSpecies, decimal? WoodArea, uint? Version)
{
    public ProductInput ToInput() =>
        new(Name!, PhotoUrl, Stock!.Value, MinimumStock!.Value, WoodSpecies, WoodArea);
}
