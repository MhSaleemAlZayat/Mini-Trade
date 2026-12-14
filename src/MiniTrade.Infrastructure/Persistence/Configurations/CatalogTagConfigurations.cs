using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using MiniTrade.Domain.Entities;

namespace MiniTrade.Infrastructure.Persistence.Configurations;

internal sealed class CategoryConfiguration : IEntityTypeConfiguration<Category>
{
    public void Configure(EntityTypeBuilder<Category> builder)
    {
        builder.ToTable("categories");
        builder.HasKey(c => c.Id);

        builder.Property(c => c.Name).HasMaxLength(80).IsRequired();
        builder.Property(c => c.NormalizedName).HasMaxLength(80).IsRequired();
        builder.HasIndex(c => c.NormalizedName).IsUnique();

        builder.Property(c => c.Description).HasMaxLength(250);
        builder.Property(c => c.IsActive).IsRequired();
        builder.Property(c => c.CreatedAtUtc).IsRequired();
    }
}

internal sealed class ItemTypeConfiguration : IEntityTypeConfiguration<ItemType>
{
    public void Configure(EntityTypeBuilder<ItemType> builder)
    {
        builder.ToTable("item_types");
        builder.HasKey(t => t.Id);

        builder.Property(t => t.Name).HasMaxLength(80).IsRequired();
        builder.Property(t => t.NormalizedName).HasMaxLength(80).IsRequired();
        builder.HasIndex(t => t.NormalizedName).IsUnique();

        builder.Property(t => t.Description).HasMaxLength(250);
        builder.Property(t => t.IsActive).IsRequired();
        builder.Property(t => t.CreatedAtUtc).IsRequired();
    }
}
