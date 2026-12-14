using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MiniTrade.Infrastructure.Persistence.Migrations;

/// <inheritdoc />
public partial class AddStoresAndClients : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "clients",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "TEXT", nullable: false),
                Name = table.Column<string>(type: "TEXT", maxLength: 120, nullable: false),
                NormalizedName = table.Column<string>(type: "TEXT", maxLength: 120, nullable: false),
                Phone = table.Column<string>(type: "TEXT", maxLength: 40, nullable: true),
                Address = table.Column<string>(type: "TEXT", maxLength: 250, nullable: true),
                Notes = table.Column<string>(type: "TEXT", maxLength: 500, nullable: true),
                IsActive = table.Column<bool>(type: "INTEGER", nullable: false),
                CreatedAtUtc = table.Column<DateTimeOffset>(type: "TEXT", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_clients", x => x.Id);
            });

        migrationBuilder.CreateTable(
            name: "stores",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "TEXT", nullable: false),
                Name = table.Column<string>(type: "TEXT", maxLength: 120, nullable: false),
                NormalizedName = table.Column<string>(type: "TEXT", maxLength: 120, nullable: false),
                Phone = table.Column<string>(type: "TEXT", maxLength: 40, nullable: true),
                Address = table.Column<string>(type: "TEXT", maxLength: 250, nullable: true),
                Notes = table.Column<string>(type: "TEXT", maxLength: 500, nullable: true),
                IsActive = table.Column<bool>(type: "INTEGER", nullable: false),
                CreatedAtUtc = table.Column<DateTimeOffset>(type: "TEXT", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_stores", x => x.Id);
            });

        migrationBuilder.CreateIndex(
            name: "IX_clients_NormalizedName",
            table: "clients",
            column: "NormalizedName",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_stores_NormalizedName",
            table: "stores",
            column: "NormalizedName",
            unique: true);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(name: "clients");
        migrationBuilder.DropTable(name: "stores");
    }
}
