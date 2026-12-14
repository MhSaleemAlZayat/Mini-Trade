using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using MiniTrade.Domain.Entities;

namespace MiniTrade.Infrastructure.Persistence.Configurations;

internal sealed class BomRecipeConfiguration : IEntityTypeConfiguration<BomRecipe>
{
    public void Configure(EntityTypeBuilder<BomRecipe> builder)
    {
        builder.ToTable("bom_recipes");
        builder.HasKey(r => r.Id);

        builder.Property(r => r.Name).HasMaxLength(120).IsRequired();
        builder.Property(r => r.NormalizedName).HasMaxLength(120).IsRequired();
        builder.HasIndex(r => r.NormalizedName).IsUnique();

        builder.Property(r => r.DefaultOutputQuantity).HasPrecision(18, 4).IsRequired();
        builder.Property(r => r.DefaultLaborCost).HasConversion<MoneyToMinorUnitsConverter>().IsRequired();
        builder.Property(r => r.IsActive).IsRequired();
        builder.Property(r => r.CreatedAtUtc).IsRequired();

        builder.HasOne<Item>().WithMany().HasForeignKey(r => r.OutputItemId).OnDelete(DeleteBehavior.Restrict);
        builder.HasMany(r => r.Lines).WithOne().HasForeignKey(l => l.BomRecipeId).OnDelete(DeleteBehavior.Cascade);
        builder.Navigation(r => r.Lines).UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}

internal sealed class BomRecipeLineConfiguration : IEntityTypeConfiguration<BomRecipeLine>
{
    public void Configure(EntityTypeBuilder<BomRecipeLine> builder)
    {
        builder.ToTable("bom_recipe_lines");
        builder.HasKey(l => l.Id);

        builder.Property(l => l.QuantityRequired).HasPrecision(18, 4).IsRequired();
        builder.HasOne<Item>().WithMany().HasForeignKey(l => l.ComponentItemId).OnDelete(DeleteBehavior.Restrict);
    }
}

internal sealed class ProductionOrderConfiguration : IEntityTypeConfiguration<ProductionOrder>
{
    public void Configure(EntityTypeBuilder<ProductionOrder> builder)
    {
        builder.ToTable("production_orders");
        builder.HasKey(o => o.Id);

        builder.Property(o => o.OrderNumber).HasMaxLength(32).IsRequired();
        builder.HasIndex(o => o.OrderNumber).IsUnique();

        builder.Property(o => o.OutputQuantity).HasPrecision(18, 4).IsRequired();
        builder.Property(o => o.ComponentsTotalCost).HasConversion<MoneyToMinorUnitsConverter>().IsRequired();
        builder.Property(o => o.LaborOrOverheadCost).HasConversion<MoneyToMinorUnitsConverter>().IsRequired();
        builder.Property(o => o.TotalCost).HasConversion<MoneyToMinorUnitsConverter>().IsRequired();
        builder.Property(o => o.UnitCost).HasConversion<MoneyToMinorUnitsConverter>().IsRequired();
        builder.Property(o => o.ProducedAtUtc).HasConversion<UtcTicksConverter>().IsRequired();
        builder.Property(o => o.Notes).HasMaxLength(500);
        builder.Property(o => o.CreatedByUserId).IsRequired();
        builder.Property(o => o.CreatedAtUtc).IsRequired();

        builder.HasIndex(o => new { o.OutputItemId, o.ProducedAtUtc });

        builder.HasOne<Item>().WithMany().HasForeignKey(o => o.OutputItemId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<BomRecipe>().WithMany().HasForeignKey(o => o.BomRecipeId).OnDelete(DeleteBehavior.SetNull);
        builder.HasMany(o => o.Consumptions).WithOne().HasForeignKey(c => c.ProductionOrderId).OnDelete(DeleteBehavior.Cascade);
        builder.Navigation(o => o.Consumptions).UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}

internal sealed class ProductionConsumptionConfiguration : IEntityTypeConfiguration<ProductionConsumption>
{
    public void Configure(EntityTypeBuilder<ProductionConsumption> builder)
    {
        builder.ToTable("production_consumptions");
        builder.HasKey(c => c.Id);

        builder.Property(c => c.QuantityUsed).HasPrecision(18, 4).IsRequired();
        builder.Property(c => c.UnitCostAtConsumption).HasConversion<MoneyToMinorUnitsConverter>().IsRequired();
        builder.Property(c => c.LineTotalCost).HasConversion<MoneyToMinorUnitsConverter>().IsRequired();

        builder.HasOne<Item>().WithMany().HasForeignKey(c => c.ComponentItemId).OnDelete(DeleteBehavior.Restrict);
    }
}
