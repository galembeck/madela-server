using Domain.Entities;
using Domain.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Repository.Configurations;

internal sealed class ProductConfiguration : BaseEntityConfiguration<Product>
{
    protected override void ConfigureEntity(EntityTypeBuilder<Product> builder)
    {
        builder.ToTable(table => table.HasCheckConstraint("CK_Products_Stock", "\"Stock\" >= 0 AND \"MinimumStock\" >= 0"));
        builder.Property(x => x.Name).HasMaxLength(ProductRules.NameMaxLength);
        builder.Property(x => x.PhotoUrl).HasMaxLength(ProductRules.PhotoUrlMaxLength);
        builder.Property(x => x.WoodSpecies).HasConversion<string>().HasMaxLength(20);
        builder.Property(x => x.WoodArea).HasPrecision(8, 4);
        builder.HasIndex(x => x.Name).IsUnique();
    }
}
