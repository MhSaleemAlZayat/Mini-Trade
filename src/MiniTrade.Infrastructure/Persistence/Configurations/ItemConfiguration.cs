using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using MiniTrade.Domain.Entities;

namespace MiniTrade.Infrastructure.Persistence.Configurations;

internal sealed class ItemConfiguration : IEntityTypeConfiguration<Item>
{
    public void Configure(EntityTypeBuilder<Item> builder)
    {
        builder.ToTable("items");
        builder.HasKey(i => i.Id);

        builder.Property(i => i.Sku).HasMaxLength(40).IsRequired();
        builder.Property(i => i.NormalizedSku).HasMaxLength(40).IsRequired();
        builder.HasIndex(i => i.NormalizedSku).IsUnique();

        builder.Property(i => i.Name).HasMaxLength(120).IsRequired();
        builder.Property(i => i.Unit).HasMaxLength(20).IsRequired();
        builder.Property(i => i.Description).HasMaxLength(500);

        builder.Property(i => i.CanPurchase).IsRequired();
        builder.Property(i => i.CanManufacture).IsRequired();
        builder.Property(i => i.CanSell).IsRequired();

        builder.Property(i => i.QuantityOnHand).HasPrecision(18, 4).IsRequired();
        builder.Property(i => i.ReorderLevel).HasPrecision(18, 4).IsRequired();

        builder.Property(i => i.AvgUnitCost)
            .HasConversion<MoneyToMinorUnitsConverter>()
            .IsRequired();

        builder.Property(i => i.DefaultSalePrice)
            .HasConversion<MoneyToMinorUnitsConverter>()
            .IsRequired();

        builder.Property(i => i.IsActive).IsRequired();
        builder.Property(i => i.CreatedAtUtc).IsRequired();

        builder.HasMany(i => i.Categories)
            .WithOne()
            .HasForeignKey(c => c.ItemId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.Navigation(i => i.Categories).UsePropertyAccessMode(PropertyAccessMode.Field);

        builder.HasMany(i => i.ItemTypes)
            .WithOne()
            .HasForeignKey(t => t.ItemId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.Navigation(i => i.ItemTypes).UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}
