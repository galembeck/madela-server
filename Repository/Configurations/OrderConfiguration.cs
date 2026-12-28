using Domain.Entities;
using Domain.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Repository.Configurations;

internal sealed class OrderConfiguration : BaseEntityConfiguration<Order>
{
    protected override void ConfigureEntity(EntityTypeBuilder<Order> builder)
    {
        builder.Property(x => x.Channel).HasConversion<string>().HasMaxLength(20);
        builder.Property(x => x.Status).HasConversion<string>().HasMaxLength(20);
        builder.Property(x => x.Code).HasMaxLength(OrderRules.CodeMaxLength);
        builder.Property(x => x.ShippingService).HasMaxLength(OrderRules.ShippingServiceMaxLength);
        builder.Property(x => x.Recipient).HasMaxLength(OrderRules.RecipientMaxLength);
        builder.Property(x => x.City).HasMaxLength(OrderRules.CityMaxLength);
        builder.Property(x => x.State).HasMaxLength(2);
        builder.HasIndex(x => new { x.Channel, x.Code }).IsUnique();
        builder.HasIndex(x => x.Status);

        // Items belong to their order: they load, save and change together with it.
        builder.OwnsMany(x => x.Items, items =>
        {
            items.ToTable("OrderItems", table => table.HasCheckConstraint("CK_OrderItems_Quantity", "\"Quantity\" > 0"));
            items.WithOwner().HasForeignKey("OrderId");
            items.HasKey("OrderId", nameof(OrderItem.ProductId));
            items.Property(x => x.ProductId).ValueGeneratedNever();
            items.HasOne<Product>().WithMany().HasForeignKey(x => x.ProductId).OnDelete(DeleteBehavior.Restrict);
        });
    }
}
