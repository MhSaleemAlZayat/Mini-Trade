using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using MiniTrade.Domain.Entities;

namespace MiniTrade.Infrastructure.Persistence.Configurations;

internal sealed class SalesInvoiceConfiguration : IEntityTypeConfiguration<SalesInvoice>
{
    public void Configure(EntityTypeBuilder<SalesInvoice> builder)
    {
        builder.ToTable("sales_invoices");
        builder.HasKey(s => s.Id);

        builder.Property(s => s.InvoiceNumber).HasMaxLength(32).IsRequired();
        builder.HasIndex(s => s.InvoiceNumber).IsUnique();

        builder.Property(s => s.InvoiceDateUtc).HasConversion<UtcTicksConverter>().IsRequired();
        builder.Property(s => s.TaxMode).HasConversion<string>().HasMaxLength(16).IsRequired();
        builder.Property(s => s.TaxRatePercent).HasPrecision(5, 2).IsRequired();

        builder.Property(s => s.Subtotal).HasConversion<MoneyToMinorUnitsConverter>().IsRequired();
        builder.Property(s => s.TaxAmount).HasConversion<MoneyToMinorUnitsConverter>().IsRequired();
        builder.Property(s => s.TotalAmount).HasConversion<MoneyToMinorUnitsConverter>().IsRequired();
        builder.Property(s => s.PaidAmount).HasConversion<MoneyToMinorUnitsConverter>().IsRequired();
        builder.Property(s => s.TotalCogs).HasConversion<MoneyToMinorUnitsConverter>().IsRequired();
        builder.Property(s => s.Notes).HasMaxLength(500);
        builder.Property(s => s.CreatedByUserId).IsRequired();
        builder.Property(s => s.CreatedAtUtc).IsRequired();

        builder.HasIndex(s => new { s.ClientId, s.InvoiceDateUtc });

        builder.HasOne<Client>()
            .WithMany()
            .HasForeignKey(s => s.ClientId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasMany(s => s.Lines)
            .WithOne()
            .HasForeignKey(l => l.SalesInvoiceId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.Navigation(s => s.Lines).UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}

internal sealed class SalesLineConfiguration : IEntityTypeConfiguration<SalesLine>
{
    public void Configure(EntityTypeBuilder<SalesLine> builder)
    {
        builder.ToTable("sales_lines");
        builder.HasKey(l => l.Id);

        builder.Property(l => l.Quantity).HasPrecision(18, 4).IsRequired();
        builder.Property(l => l.UnitPrice).HasConversion<MoneyToMinorUnitsConverter>().IsRequired();
        builder.Property(l => l.UnitCostAtSale).HasConversion<MoneyToMinorUnitsConverter>().IsRequired();
        builder.Property(l => l.LineNetTotal).HasConversion<MoneyToMinorUnitsConverter>().IsRequired();
        builder.Property(l => l.LineTaxAmount).HasConversion<MoneyToMinorUnitsConverter>().IsRequired();
        builder.Property(l => l.LineGrossTotal).HasConversion<MoneyToMinorUnitsConverter>().IsRequired();
        builder.Property(l => l.LineCogs).HasConversion<MoneyToMinorUnitsConverter>().IsRequired();

        builder.HasOne<Item>()
            .WithMany()
            .HasForeignKey(l => l.ItemId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
