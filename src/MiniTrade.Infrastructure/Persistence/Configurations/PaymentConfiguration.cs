using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using MiniTrade.Domain.Entities;

namespace MiniTrade.Infrastructure.Persistence.Configurations;

internal sealed class PaymentConfiguration : IEntityTypeConfiguration<Payment>
{
    public void Configure(EntityTypeBuilder<Payment> builder)
    {
        builder.ToTable("payments");
        builder.HasKey(p => p.Id);

        builder.Property(p => p.PaymentNumber).HasMaxLength(32).IsRequired();
        builder.HasIndex(p => p.PaymentNumber).IsUnique();

        builder.Property(p => p.Direction).HasConversion<string>().HasMaxLength(16).IsRequired();
        builder.Property(p => p.Amount).HasConversion<MoneyToMinorUnitsConverter>().IsRequired();
        builder.Property(p => p.Method).HasConversion<string>().HasMaxLength(16).IsRequired();
        builder.Property(p => p.PaidAtUtc).HasConversion<UtcTicksConverter>().IsRequired();
        builder.Property(p => p.Reference).HasMaxLength(80);
        builder.Property(p => p.Notes).HasMaxLength(500);
        builder.Property(p => p.CreatedByUserId).IsRequired();
        builder.Property(p => p.CreatedAtUtc).IsRequired();

        builder.HasIndex(p => new { p.StoreId, p.PaidAtUtc });
        builder.HasIndex(p => new { p.ClientId, p.PaidAtUtc });

        builder.HasOne<Store>()
            .WithMany()
            .HasForeignKey(p => p.StoreId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<Client>()
            .WithMany()
            .HasForeignKey(p => p.ClientId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<PurchaseInvoice>()
            .WithMany()
            .HasForeignKey(p => p.PurchaseInvoiceId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<SalesInvoice>()
            .WithMany()
            .HasForeignKey(p => p.SalesInvoiceId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
