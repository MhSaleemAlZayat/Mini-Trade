using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MiniTrade.Infrastructure.Persistence.Migrations;

/// <inheritdoc />
public partial class AddPayments : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "payments",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "TEXT", nullable: false),
                PaymentNumber = table.Column<string>(type: "TEXT", maxLength: 32, nullable: false),
                Direction = table.Column<string>(type: "TEXT", maxLength: 16, nullable: false),
                StoreId = table.Column<Guid>(type: "TEXT", nullable: true),
                ClientId = table.Column<Guid>(type: "TEXT", nullable: true),
                PurchaseInvoiceId = table.Column<Guid>(type: "TEXT", nullable: true),
                SalesInvoiceId = table.Column<Guid>(type: "TEXT", nullable: true),
                Amount = table.Column<long>(type: "INTEGER", nullable: false),
                Method = table.Column<string>(type: "TEXT", maxLength: 16, nullable: false),
                PaidAtUtc = table.Column<long>(type: "INTEGER", nullable: false),
                Reference = table.Column<string>(type: "TEXT", maxLength: 80, nullable: true),
                Notes = table.Column<string>(type: "TEXT", maxLength: 500, nullable: true),
                CreatedByUserId = table.Column<Guid>(type: "TEXT", nullable: false),
                CreatedAtUtc = table.Column<DateTimeOffset>(type: "TEXT", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_payments", x => x.Id);
                table.ForeignKey("FK_payments_clients_ClientId", x => x.ClientId, "clients", "Id", onDelete: ReferentialAction.Restrict);
                table.ForeignKey("FK_payments_purchase_invoices_PurchaseInvoiceId", x => x.PurchaseInvoiceId, "purchase_invoices", "Id", onDelete: ReferentialAction.Restrict);
                table.ForeignKey("FK_payments_sales_invoices_SalesInvoiceId", x => x.SalesInvoiceId, "sales_invoices", "Id", onDelete: ReferentialAction.Restrict);
                table.ForeignKey("FK_payments_stores_StoreId", x => x.StoreId, "stores", "Id", onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateIndex("IX_payments_ClientId_PaidAtUtc", "payments", ["ClientId", "PaidAtUtc"]);
        migrationBuilder.CreateIndex("IX_payments_PaymentNumber", "payments", "PaymentNumber", unique: true);
        migrationBuilder.CreateIndex("IX_payments_PurchaseInvoiceId", "payments", "PurchaseInvoiceId");
        migrationBuilder.CreateIndex("IX_payments_SalesInvoiceId", "payments", "SalesInvoiceId");
        migrationBuilder.CreateIndex("IX_payments_StoreId_PaidAtUtc", "payments", ["StoreId", "PaidAtUtc"]);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable("payments");
    }
}
