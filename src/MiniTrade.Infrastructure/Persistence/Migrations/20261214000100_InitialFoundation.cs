using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MiniTrade.Infrastructure.Persistence.Migrations;

/// <inheritdoc />
public partial class InitialFoundation : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "app_settings",
            columns: table => new
            {
                Id = table.Column<int>(type: "INTEGER", nullable: false),
                BusinessName = table.Column<string>(type: "TEXT", maxLength: 120, nullable: false),
                Address = table.Column<string>(type: "TEXT", maxLength: 250, nullable: true),
                Phone = table.Column<string>(type: "TEXT", maxLength: 40, nullable: true),
                CurrencyCode = table.Column<string>(type: "TEXT", maxLength: 10, nullable: false),
                CurrencySymbol = table.Column<string>(type: "TEXT", maxLength: 5, nullable: false),
                TaxEnabled = table.Column<bool>(type: "INTEGER", nullable: false),
                DefaultTaxRatePercent = table.Column<decimal>(type: "TEXT", precision: 5, scale: 2, nullable: false),
                UiLanguage = table.Column<string>(type: "TEXT", maxLength: 8, nullable: false),
                AutoBackupOnExit = table.Column<bool>(type: "INTEGER", nullable: false),
                BackupFolderPath = table.Column<string>(type: "TEXT", maxLength: 500, nullable: true),
                LastBackupAtUtc = table.Column<DateTimeOffset>(type: "TEXT", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_app_settings", x => x.Id);
            });

        migrationBuilder.CreateTable(
            name: "users",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "TEXT", nullable: false),
                Username = table.Column<string>(type: "TEXT", maxLength: 32, nullable: false),
                NormalizedUsername = table.Column<string>(type: "TEXT", maxLength: 32, nullable: false),
                PasswordHash = table.Column<string>(type: "TEXT", maxLength: 256, nullable: false),
                PasswordSalt = table.Column<string>(type: "TEXT", maxLength: 128, nullable: false),
                Role = table.Column<string>(type: "TEXT", maxLength: 16, nullable: false),
                IsActive = table.Column<bool>(type: "INTEGER", nullable: false),
                CreatedAtUtc = table.Column<DateTimeOffset>(type: "TEXT", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_users", x => x.Id);
            });

        migrationBuilder.CreateIndex(
            name: "IX_users_NormalizedUsername",
            table: "users",
            column: "NormalizedUsername",
            unique: true);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(name: "app_settings");
        migrationBuilder.DropTable(name: "users");
    }
}
