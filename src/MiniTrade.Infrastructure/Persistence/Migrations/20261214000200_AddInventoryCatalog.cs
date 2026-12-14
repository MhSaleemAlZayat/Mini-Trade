using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MiniTrade.Infrastructure.Persistence.Migrations;

/// <inheritdoc />
public partial class AddInventoryCatalog : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "categories",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "TEXT", nullable: false),
                Name = table.Column<string>(type: "TEXT", maxLength: 80, nullable: false),
                NormalizedName = table.Column<string>(type: "TEXT", maxLength: 80, nullable: false),
                Description = table.Column<string>(type: "TEXT", maxLength: 250, nullable: true),
                IsActive = table.Column<bool>(type: "INTEGER", nullable: false),
                CreatedAtUtc = table.Column<DateTimeOffset>(type: "TEXT", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_categories", x => x.Id);
            });

        migrationBuilder.CreateTable(
            name: "item_types",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "TEXT", nullable: false),
                Name = table.Column<string>(type: "TEXT", maxLength: 80, nullable: false),
                NormalizedName = table.Column<string>(type: "TEXT", maxLength: 80, nullable: false),
                Description = table.Column<string>(type: "TEXT", maxLength: 250, nullable: true),
                IsActive = table.Column<bool>(type: "INTEGER", nullable: false),
                CreatedAtUtc = table.Column<DateTimeOffset>(type: "TEXT", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_item_types", x => x.Id);
            });

        migrationBuilder.CreateTable(
            name: "items",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "TEXT", nullable: false),
                Sku = table.Column<string>(type: "TEXT", maxLength: 40, nullable: false),
                NormalizedSku = table.Column<string>(type: "TEXT", maxLength: 40, nullable: false),
                Name = table.Column<string>(type: "TEXT", maxLength: 120, nullable: false),
                Unit = table.Column<string>(type: "TEXT", maxLength: 20, nullable: false),
                Description = table.Column<string>(type: "TEXT", maxLength: 500, nullable: true),
                CanPurchase = table.Column<bool>(type: "INTEGER", nullable: false),
                CanManufacture = table.Column<bool>(type: "INTEGER", nullable: false),
                CanSell = table.Column<bool>(type: "INTEGER", nullable: false),
                QuantityOnHand = table.Column<decimal>(type: "TEXT", precision: 18, scale: 4, nullable: false),
                AvgUnitCost = table.Column<long>(type: "INTEGER", nullable: false),
                DefaultSalePrice = table.Column<long>(type: "INTEGER", nullable: false),
                ReorderLevel = table.Column<decimal>(type: "TEXT", precision: 18, scale: 4, nullable: false),
                IsActive = table.Column<bool>(type: "INTEGER", nullable: false),
                CreatedAtUtc = table.Column<DateTimeOffset>(type: "TEXT", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_items", x => x.Id);
            });

        migrationBuilder.CreateTable(
            name: "item_categories",
            columns: table => new
            {
                ItemId = table.Column<Guid>(type: "TEXT", nullable: false),
                CategoryId = table.Column<Guid>(type: "TEXT", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_item_categories", x => new { x.ItemId, x.CategoryId });
                table.ForeignKey(
                    name: "FK_item_categories_categories_CategoryId",
                    column: x => x.CategoryId,
                    principalTable: "categories",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_item_categories_items_ItemId",
                    column: x => x.ItemId,
                    principalTable: "items",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "item_type_assignments",
            columns: table => new
            {
                ItemId = table.Column<Guid>(type: "TEXT", nullable: false),
                ItemTypeId = table.Column<Guid>(type: "TEXT", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_item_type_assignments", x => new { x.ItemId, x.ItemTypeId });
                table.ForeignKey(
                    name: "FK_item_type_assignments_item_types_ItemTypeId",
                    column: x => x.ItemTypeId,
                    principalTable: "item_types",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_item_type_assignments_items_ItemId",
                    column: x => x.ItemId,
                    principalTable: "items",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "stock_movements",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "TEXT", nullable: false),
                ItemId = table.Column<Guid>(type: "TEXT", nullable: false),
                MovementType = table.Column<string>(type: "TEXT", maxLength: 32, nullable: false),
                QuantityDelta = table.Column<decimal>(type: "TEXT", precision: 18, scale: 4, nullable: false),
                BalanceAfter = table.Column<decimal>(type: "TEXT", precision: 18, scale: 4, nullable: false),
                UnitCost = table.Column<long>(type: "INTEGER", nullable: false),
                ReferenceType = table.Column<string>(type: "TEXT", maxLength: 40, nullable: false),
                ReferenceId = table.Column<Guid>(type: "TEXT", nullable: true),
                Notes = table.Column<string>(type: "TEXT", maxLength: 250, nullable: true),
                OccurredAtUtc = table.Column<long>(type: "INTEGER", nullable: false),
                CreatedByUserId = table.Column<Guid>(type: "TEXT", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_stock_movements", x => x.Id);
                table.ForeignKey(
                    name: "FK_stock_movements_items_ItemId",
                    column: x => x.ItemId,
                    principalTable: "items",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateIndex(
            name: "IX_categories_NormalizedName",
            table: "categories",
            column: "NormalizedName",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_item_categories_CategoryId",
            table: "item_categories",
            column: "CategoryId");

        migrationBuilder.CreateIndex(
            name: "IX_item_type_assignments_ItemTypeId",
            table: "item_type_assignments",
            column: "ItemTypeId");

        migrationBuilder.CreateIndex(
            name: "IX_item_types_NormalizedName",
            table: "item_types",
            column: "NormalizedName",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_items_NormalizedSku",
            table: "items",
            column: "NormalizedSku",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_stock_movements_ItemId_OccurredAtUtc",
            table: "stock_movements",
            columns: ["ItemId", "OccurredAtUtc"]);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(name: "item_categories");
        migrationBuilder.DropTable(name: "item_type_assignments");
        migrationBuilder.DropTable(name: "stock_movements");
        migrationBuilder.DropTable(name: "categories");
        migrationBuilder.DropTable(name: "item_types");
        migrationBuilder.DropTable(name: "items");
    }
}
