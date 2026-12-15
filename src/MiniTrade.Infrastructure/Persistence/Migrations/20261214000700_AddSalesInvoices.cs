using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MiniTrade.Infrastructure.Persistence.Migrations;

/// <inheritdoc />
public partial class AddSalesInvoices : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "sales_invoices",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "TEXT", nullable: false),
                InvoiceNumber = table.Column<string>(type: "TEXT", maxLength: 32, nullable: false),
                ClientId = table.Column<Guid>(type: "TEXT", nullable: false),
                InvoiceDateUtc = table.Column<long>(type: "INTEGER", nullable: false),
                TaxMode = table.Column<string>(type: "TEXT", maxLength: 16, nullable: false),
                TaxRatePercent = table.Column<decimal>(type: "TEXT", precision: 5, scale: 2, nullable: false),
                Subtotal = table.Column<long>(type: "INTEGER", nullable: false),
                TaxAmount = table.Column<long>(type: "INTEGER", nullable: false),
                TotalAmount = table.Column<long>(type: "INTEGER", nullable: false),
                PaidAmount = table.Column<long>(type: "INTEGER", nullable: false),
                TotalCogs = table.Column<long>(type: "INTEGER", nullable: false),
                Notes = table.Column<string>(type: "TEXT", maxLength: 500, nullable: true),
                CreatedByUserId = table.Column<Guid>(type: "TEXT", nullable: false),
                CreatedAtUtc = table.Column<DateTimeOffset>(type: "TEXT", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_sales_invoices", x => x.Id);
                table.ForeignKey("FK_sales_invoices_clients_ClientId", x => x.ClientId, "clients", "Id", onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "sales_lines",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "TEXT", nullable: false),
                SalesInvoiceId = table.Column<Guid>(type: "TEXT", nullable: false),
                ItemId = table.Column<Guid>(type: "TEXT", nullable: false),
                Quantity = table.Column<decimal>(type: "TEXT", precision: 18, scale: 4, nullable: false),
                UnitPrice = table.Column<long>(type: "INTEGER", nullable: false),
                UnitCostAtSale = table.Column<long>(type: "INTEGER", nullable: false),
                LineNetTotal = table.Column<long>(type: "INTEGER", nullable: false),
                LineTaxAmount = table.Column<long>(type: "INTEGER", nullable: false),
                LineGrossTotal = table.Column<long>(type: "INTEGER", nullable: false),
                LineCogs = table.Column<long>(type: "INTEGER", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_sales_lines", x => x.Id);
                table.ForeignKey("FK_sales_lines_items_ItemId", x => x.ItemId, "items", "Id", onDelete: ReferentialAction.Restrict);
                table.ForeignKey("FK_sales_lines_sales_invoices_SalesInvoiceId", x => x.SalesInvoiceId, "sales_invoices", "Id", onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateIndex("IX_sales_invoices_ClientId_InvoiceDateUtc", "sales_invoices", ["ClientId", "InvoiceDateUtc"]);
        migrationBuilder.CreateIndex("IX_sales_invoices_InvoiceNumber", "sales_invoices", "InvoiceNumber", unique: true);
        migrationBuilder.CreateIndex("IX_sales_lines_ItemId", "sales_lines", "ItemId");
        migrationBuilder.CreateIndex("IX_sales_lines_SalesInvoiceId", "sales_lines", "SalesInvoiceId");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable("sales_lines");
        migrationBuilder.DropTable("sales_invoices");
    }
}
