using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MiniTrade.Infrastructure.Persistence.Migrations;

/// <inheritdoc />
public partial class AddPurchasesAndLedger : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "ledger_entries",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "TEXT", nullable: false),
                TransactionGroupId = table.Column<Guid>(type: "TEXT", nullable: false),
                OccurredAtUtc = table.Column<long>(type: "INTEGER", nullable: false),
                EntryType = table.Column<string>(type: "TEXT", maxLength: 24, nullable: false),
                ReferenceType = table.Column<string>(type: "TEXT", maxLength: 40, nullable: false),
                ReferenceId = table.Column<Guid>(type: "TEXT", nullable: false),
                Account = table.Column<string>(type: "TEXT", maxLength: 32, nullable: false),
                DebitAmount = table.Column<long>(type: "INTEGER", nullable: false),
                CreditAmount = table.Column<long>(type: "INTEGER", nullable: false),
                Description = table.Column<string>(type: "TEXT", maxLength: 250, nullable: false),
                CreatedByUserId = table.Column<Guid>(type: "TEXT", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_ledger_entries", x => x.Id);
            });

        migrationBuilder.CreateTable(
            name: "purchase_invoices",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "TEXT", nullable: false),
                InvoiceNumber = table.Column<string>(type: "TEXT", maxLength: 32, nullable: false),
                StoreId = table.Column<Guid>(type: "TEXT", nullable: false),
                InvoiceDateUtc = table.Column<long>(type: "INTEGER", nullable: false),
                TaxMode = table.Column<string>(type: "TEXT", maxLength: 16, nullable: false),
                TaxRatePercent = table.Column<decimal>(type: "TEXT", precision: 5, scale: 2, nullable: false),
                Subtotal = table.Column<long>(type: "INTEGER", nullable: false),
                TaxAmount = table.Column<long>(type: "INTEGER", nullable: false),
                TotalAmount = table.Column<long>(type: "INTEGER", nullable: false),
                PaidAmount = table.Column<long>(type: "INTEGER", nullable: false),
                Notes = table.Column<string>(type: "TEXT", maxLength: 500, nullable: true),
                CreatedByUserId = table.Column<Guid>(type: "TEXT", nullable: false),
                CreatedAtUtc = table.Column<DateTimeOffset>(type: "TEXT", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_purchase_invoices", x => x.Id);
                table.ForeignKey(
                    name: "FK_purchase_invoices_stores_StoreId",
                    column: x => x.StoreId,
                    principalTable: "stores",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "purchase_lines",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "TEXT", nullable: false),
                PurchaseInvoiceId = table.Column<Guid>(type: "TEXT", nullable: false),
                ItemId = table.Column<Guid>(type: "TEXT", nullable: false),
                Quantity = table.Column<decimal>(type: "TEXT", precision: 18, scale: 4, nullable: false),
                UnitPrice = table.Column<long>(type: "INTEGER", nullable: false),
                NetUnitCost = table.Column<long>(type: "INTEGER", nullable: false),
                LineNetTotal = table.Column<long>(type: "INTEGER", nullable: false),
                LineTaxAmount = table.Column<long>(type: "INTEGER", nullable: false),
                LineGrossTotal = table.Column<long>(type: "INTEGER", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_purchase_lines", x => x.Id);
                table.ForeignKey(
                    name: "FK_purchase_lines_items_ItemId",
                    column: x => x.ItemId,
                    principalTable: "items",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_purchase_lines_purchase_invoices_PurchaseInvoiceId",
                    column: x => x.PurchaseInvoiceId,
                    principalTable: "purchase_invoices",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateIndex(
            name: "IX_ledger_entries_Account_OccurredAtUtc",
            table: "ledger_entries",
            columns: ["Account", "OccurredAtUtc"]);

        migrationBuilder.CreateIndex(
            name: "IX_ledger_entries_TransactionGroupId",
            table: "ledger_entries",
            column: "TransactionGroupId");

        migrationBuilder.CreateIndex(
            name: "IX_purchase_invoices_InvoiceNumber",
            table: "purchase_invoices",
            column: "InvoiceNumber",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_purchase_invoices_StoreId_InvoiceDateUtc",
            table: "purchase_invoices",
            columns: ["StoreId", "InvoiceDateUtc"]);

        migrationBuilder.CreateIndex(
            name: "IX_purchase_lines_ItemId",
            table: "purchase_lines",
            column: "ItemId");

        migrationBuilder.CreateIndex(
            name: "IX_purchase_lines_PurchaseInvoiceId",
            table: "purchase_lines",
            column: "PurchaseInvoiceId");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(name: "ledger_entries");
        migrationBuilder.DropTable(name: "purchase_lines");
        migrationBuilder.DropTable(name: "purchase_invoices");
    }
}
