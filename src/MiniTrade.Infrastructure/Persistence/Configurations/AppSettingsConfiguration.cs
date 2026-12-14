using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using MiniTrade.Domain.Entities;

namespace MiniTrade.Infrastructure.Persistence.Configurations;

internal sealed class AppSettingsConfiguration : IEntityTypeConfiguration<AppSettings>
{
    public void Configure(EntityTypeBuilder<AppSettings> builder)
    {
        builder.ToTable("app_settings");

        builder.HasKey(s => s.Id);
        builder.Property(s => s.Id).ValueGeneratedNever();

        builder.Property(s => s.BusinessName)
            .HasMaxLength(120)
            .IsRequired();

        builder.Property(s => s.Address)
            .HasMaxLength(250);

        builder.Property(s => s.Phone)
            .HasMaxLength(40);

        builder.Property(s => s.CurrencyCode)
            .HasMaxLength(10)
            .IsRequired();

        builder.Property(s => s.CurrencySymbol)
            .HasMaxLength(5)
            .IsRequired();

        builder.Property(s => s.TaxEnabled)
            .IsRequired();

        builder.Property(s => s.DefaultTaxRatePercent)
            .HasPrecision(5, 2)
            .IsRequired();

        builder.Property(s => s.UiLanguage)
            .HasConversion<string>()
            .HasMaxLength(8)
            .IsRequired();

        builder.Property(s => s.ThemeMode)
            .HasConversion<string>()
            .HasMaxLength(16)
            .IsRequired();

        builder.Property(s => s.AutoBackupOnExit)
            .IsRequired();

        builder.Property(s => s.BackupFolderPath)
            .HasMaxLength(500);
    }
}
