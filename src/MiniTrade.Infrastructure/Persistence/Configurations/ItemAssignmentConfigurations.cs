using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using MiniTrade.Domain.Entities;

namespace MiniTrade.Infrastructure.Persistence.Configurations;

internal sealed class ItemCategoryConfiguration : IEntityTypeConfiguration<ItemCategory>
{
    public void Configure(EntityTypeBuilder<ItemCategory> builder)
    {
        builder.ToTable("item_categories");
        builder.HasKey(x => new { x.ItemId, x.CategoryId });

        builder.HasOne(x => x.Category)
            .WithMany()
            .HasForeignKey(x => x.CategoryId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

internal sealed class ItemTypeAssignmentConfiguration : IEntityTypeConfiguration<ItemTypeAssignment>
{
    public void Configure(EntityTypeBuilder<ItemTypeAssignment> builder)
    {
        builder.ToTable("item_type_assignments");
        builder.HasKey(x => new { x.ItemId, x.ItemTypeId });

        builder.HasOne(x => x.ItemType)
            .WithMany()
            .HasForeignKey(x => x.ItemTypeId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

internal sealed class StockMovementConfiguration : IEntityTypeConfiguration<StockMovement>
{
    public void Configure(EntityTypeBuilder<StockMovement> builder)
    {
        builder.ToTable("stock_movements");
        builder.HasKey(m => m.Id);

        builder.Property(m => m.MovementType)
            .HasConversion<string>()
            .HasMaxLength(32)
            .IsRequired();

        builder.Property(m => m.QuantityDelta).HasPrecision(18, 4).IsRequired();
        builder.Property(m => m.BalanceAfter).HasPrecision(18, 4).IsRequired();
        builder.Property(m => m.UnitCost)
            .HasConversion<MoneyToMinorUnitsConverter>()
            .IsRequired();

        builder.Property(m => m.ReferenceType).HasMaxLength(40).IsRequired();
        builder.Property(m => m.Notes).HasMaxLength(250);
        builder.Property(m => m.OccurredAtUtc)
            .HasConversion<UtcTicksConverter>()
            .IsRequired();
        builder.Property(m => m.CreatedByUserId).IsRequired();

        builder.HasIndex(m => new { m.ItemId, m.OccurredAtUtc });

        builder.HasOne<Item>()
            .WithMany()
            .HasForeignKey(m => m.ItemId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
