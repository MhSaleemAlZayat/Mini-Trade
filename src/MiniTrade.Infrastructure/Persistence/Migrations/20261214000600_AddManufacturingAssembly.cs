using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MiniTrade.Infrastructure.Persistence.Migrations;

/// <inheritdoc />
public partial class AddManufacturingAssembly : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "bom_recipes",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "TEXT", nullable: false),
                Name = table.Column<string>(type: "TEXT", maxLength: 120, nullable: false),
                NormalizedName = table.Column<string>(type: "TEXT", maxLength: 120, nullable: false),
                OutputItemId = table.Column<Guid>(type: "TEXT", nullable: false),
                DefaultOutputQuantity = table.Column<decimal>(type: "TEXT", precision: 18, scale: 4, nullable: false),
                DefaultLaborCost = table.Column<long>(type: "INTEGER", nullable: false),
                IsActive = table.Column<bool>(type: "INTEGER", nullable: false),
                CreatedAtUtc = table.Column<DateTimeOffset>(type: "TEXT", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_bom_recipes", x => x.Id);
                table.ForeignKey("FK_bom_recipes_items_OutputItemId", x => x.OutputItemId, "items", "Id", onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "bom_recipe_lines",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "TEXT", nullable: false),
                BomRecipeId = table.Column<Guid>(type: "TEXT", nullable: false),
                ComponentItemId = table.Column<Guid>(type: "TEXT", nullable: false),
                QuantityRequired = table.Column<decimal>(type: "TEXT", precision: 18, scale: 4, nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_bom_recipe_lines", x => x.Id);
                table.ForeignKey("FK_bom_recipe_lines_bom_recipes_BomRecipeId", x => x.BomRecipeId, "bom_recipes", "Id", onDelete: ReferentialAction.Cascade);
                table.ForeignKey("FK_bom_recipe_lines_items_ComponentItemId", x => x.ComponentItemId, "items", "Id", onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "production_orders",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "TEXT", nullable: false),
                OrderNumber = table.Column<string>(type: "TEXT", maxLength: 32, nullable: false),
                BomRecipeId = table.Column<Guid>(type: "TEXT", nullable: true),
                OutputItemId = table.Column<Guid>(type: "TEXT", nullable: false),
                OutputQuantity = table.Column<decimal>(type: "TEXT", precision: 18, scale: 4, nullable: false),
                ComponentsTotalCost = table.Column<long>(type: "INTEGER", nullable: false),
                LaborOrOverheadCost = table.Column<long>(type: "INTEGER", nullable: false),
                TotalCost = table.Column<long>(type: "INTEGER", nullable: false),
                UnitCost = table.Column<long>(type: "INTEGER", nullable: false),
                ProducedAtUtc = table.Column<long>(type: "INTEGER", nullable: false),
                Notes = table.Column<string>(type: "TEXT", maxLength: 500, nullable: true),
                CreatedByUserId = table.Column<Guid>(type: "TEXT", nullable: false),
                CreatedAtUtc = table.Column<DateTimeOffset>(type: "TEXT", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_production_orders", x => x.Id);
                table.ForeignKey("FK_production_orders_bom_recipes_BomRecipeId", x => x.BomRecipeId, "bom_recipes", "Id", onDelete: ReferentialAction.SetNull);
                table.ForeignKey("FK_production_orders_items_OutputItemId", x => x.OutputItemId, "items", "Id", onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "production_consumptions",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "TEXT", nullable: false),
                ProductionOrderId = table.Column<Guid>(type: "TEXT", nullable: false),
                ComponentItemId = table.Column<Guid>(type: "TEXT", nullable: false),
                QuantityUsed = table.Column<decimal>(type: "TEXT", precision: 18, scale: 4, nullable: false),
                UnitCostAtConsumption = table.Column<long>(type: "INTEGER", nullable: false),
                LineTotalCost = table.Column<long>(type: "INTEGER", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_production_consumptions", x => x.Id);
                table.ForeignKey("FK_production_consumptions_items_ComponentItemId", x => x.ComponentItemId, "items", "Id", onDelete: ReferentialAction.Restrict);
                table.ForeignKey("FK_production_consumptions_production_orders_ProductionOrderId", x => x.ProductionOrderId, "production_orders", "Id", onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateIndex("IX_bom_recipe_lines_BomRecipeId", "bom_recipe_lines", "BomRecipeId");
        migrationBuilder.CreateIndex("IX_bom_recipe_lines_ComponentItemId", "bom_recipe_lines", "ComponentItemId");
        migrationBuilder.CreateIndex("IX_bom_recipes_NormalizedName", "bom_recipes", "NormalizedName", unique: true);
        migrationBuilder.CreateIndex("IX_bom_recipes_OutputItemId", "bom_recipes", "OutputItemId");
        migrationBuilder.CreateIndex("IX_production_consumptions_ComponentItemId", "production_consumptions", "ComponentItemId");
        migrationBuilder.CreateIndex("IX_production_consumptions_ProductionOrderId", "production_consumptions", "ProductionOrderId");
        migrationBuilder.CreateIndex("IX_production_orders_BomRecipeId", "production_orders", "BomRecipeId");
        migrationBuilder.CreateIndex("IX_production_orders_OrderNumber", "production_orders", "OrderNumber", unique: true);
        migrationBuilder.CreateIndex("IX_production_orders_OutputItemId_ProducedAtUtc", "production_orders", ["OutputItemId", "ProducedAtUtc"]);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable("bom_recipe_lines");
        migrationBuilder.DropTable("production_consumptions");
        migrationBuilder.DropTable("production_orders");
        migrationBuilder.DropTable("bom_recipes");
    }
}
