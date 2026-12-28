using Domain.Enumerator;

namespace Domain.Entities;

public sealed class Product : BaseEntity
{
    public required string Name { get; set; }
    public string? PhotoUrl { get; set; }
    public int Stock { get; set; }
    public int MinimumStock { get; set; }
    public WoodSpecies? WoodSpecies { get; set; }

    /// <summary>Wood used by one piece, in square meters.</summary>
    public decimal? WoodArea { get; set; }
}
