using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using MiniTrade.Domain.Entities;

namespace MiniTrade.Infrastructure.Persistence.Configurations;

internal sealed class PurchaseInvoiceConfiguration : IEntityTypeConfiguration<PurchaseInvoice>
{
    public void Configure(EntityTypeBuilder<PurchaseInvoice> builder)
    {
        builder.ToTable("purchase_invoices");
        builder.HasKey(p => p.Id);

        builder.Property(p => p.InvoiceNumber).HasMaxLength(32).IsRequired();
        builder.HasIndex(p => p.InvoiceNumber).IsUnique();

        builder.Property(p => p.InvoiceDateUtc).HasConversion<UtcTicksConverter>().IsRequired();
        builder.Property(p => p.TaxMode).HasConversion<string>().HasMaxLength(16).IsRequired();
        builder.Property(p => p.TaxRatePercent).HasPrecision(5, 2).IsRequired();

        builder.Property(p => p.Subtotal).HasConversion<MoneyToMinorUnitsConverter>().IsRequired();
        builder.Property(p => p.TaxAmount).HasConversion<MoneyToMinorUnitsConverter>().IsRequired();
        builder.Property(p => p.TotalAmount).HasConversion<MoneyToMinorUnitsConverter>().IsRequired();
        builder.Property(p => p.PaidAmount).HasConversion<MoneyToMinorUnitsConverter>().IsRequired();
        builder.Property(p => p.Notes).HasMaxLength(500);
        builder.Property(p => p.CreatedByUserId).IsRequired();
        builder.Property(p => p.CreatedAtUtc).IsRequired();

        builder.HasIndex(p => new { p.StoreId, p.InvoiceDateUtc });

        builder.HasOne<Store>()
            .WithMany()
            .HasForeignKey(p => p.StoreId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasMany(p => p.Lines)
            .WithOne()
            .HasForeignKey(l => l.PurchaseInvoiceId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.Navigation(p => p.Lines).UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}

internal sealed class PurchaseLineConfiguration : IEntityTypeConfiguration<PurchaseLine>
{
    public void Configure(EntityTypeBuilder<PurchaseLine> builder)
    {
        builder.ToTable("purchase_lines");
        builder.HasKey(l => l.Id);

        builder.Property(l => l.Quantity).HasPrecision(18, 4).IsRequired();
        builder.Property(l => l.UnitPrice).HasConversion<MoneyToMinorUnitsConverter>().IsRequired();
        builder.Property(l => l.NetUnitCost).HasConversion<MoneyToMinorUnitsConverter>().IsRequired();
        builder.Property(l => l.LineNetTotal).HasConversion<MoneyToMinorUnitsConverter>().IsRequired();
        builder.Property(l => l.LineTaxAmount).HasConversion<MoneyToMinorUnitsConverter>().IsRequired();
        builder.Property(l => l.LineGrossTotal).HasConversion<MoneyToMinorUnitsConverter>().IsRequired();

        builder.HasOne<Item>()
            .WithMany()
            .HasForeignKey(l => l.ItemId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

internal sealed class LedgerEntryConfiguration : IEntityTypeConfiguration<LedgerEntry>
{
    public void Configure(EntityTypeBuilder<LedgerEntry> builder)
    {
        builder.ToTable("ledger_entries");
        builder.HasKey(e => e.Id);

        builder.Property(e => e.TransactionGroupId).IsRequired();
        builder.Property(e => e.OccurredAtUtc).HasConversion<UtcTicksConverter>().IsRequired();
        builder.Property(e => e.EntryType).HasConversion<string>().HasMaxLength(24).IsRequired();
        builder.Property(e => e.ReferenceType).HasMaxLength(40).IsRequired();
        builder.Property(e => e.ReferenceId).IsRequired();
        builder.Property(e => e.Account).HasConversion<string>().HasMaxLength(32).IsRequired();
        builder.Property(e => e.DebitAmount).HasConversion<MoneyToMinorUnitsConverter>().IsRequired();
        builder.Property(e => e.CreditAmount).HasConversion<MoneyToMinorUnitsConverter>().IsRequired();
        builder.Property(e => e.Description).HasMaxLength(250).IsRequired();
        builder.Property(e => e.CreatedByUserId).IsRequired();

        builder.HasIndex(e => e.TransactionGroupId);
        builder.HasIndex(e => new { e.Account, e.OccurredAtUtc });
    }
}
