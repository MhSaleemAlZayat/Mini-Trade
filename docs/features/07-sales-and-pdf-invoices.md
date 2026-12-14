# Feature 07 — Sales Operations & Bilingual Printable PDF Invoices

## 1. Goal & Scope
Enable selling **any sellable item**—whether purchased raw *as-is* (e.g., a spare battery/lamp) or manufactured (e.g., an assembled vase)—to **Clients** on cash, partial, or credit terms, computing exact Cost of Goods Sold (COGS) and Gross Profit, supporting optional Tax/VAT, and generating clean **bilingual (Arabic RTL / English LTR) printable PDF invoices** via **QuestPDF (Community License)**.

---

## 2. User Workflows
1. **Create Sales Invoice:** Select an active `Client`, invoice date, optional Tax/VAT (`None`, `Exclusive`, `Inclusive`), and add line items (`Item` where `CanSell == true`, `Quantity`, `UnitPrice` pre-filled from `DefaultSalePrice`).
2. **Payment Entry (Cash / Partial / Credit):** Enter `PaidAmount` (`0` = full credit owed by Client; `Total` = paid in full; in-between = partial payment).
3. **Post Sale:** Inside one atomic transaction:
   - Verify stock availability for all lines (`QuantityOnHand >= Quantity`).
   - Deduct sold quantities, capture `UnitCostAtSale` (`Item.AvgUnitCost`), and compute `TotalCogs`.
   - Record `SalesInvoice` and `SalesLines`.
   - Record cash inflow (`PaidAmount`) and Accounts Receivable (`TotalAmount - PaidAmount`).
   - Write balanced `LedgerEntries`.
4. **Print / Export PDF Invoice:** From the posted sale (or Sales History), click **Print / Save PDF** in the active language (`Arabic RTL` or `English LTR`), save or open directly in the system PDF viewer/printer.

---

## 3. Domain & Application Contracts

### Entities (`MiniTrade.Domain`)
- `SalesInvoice`: `Id`, `InvoiceNumber` (`SAL-00001`), `ClientId`, `InvoiceDateUtc`, `TaxMode`, `TaxRatePercent`, `Subtotal`, `TaxAmount`, `TotalAmount`, `PaidAmount`, `TotalCogs`, `Notes?`, `CreatedByUserId`, `CreatedAtUtc`
- `SalesLine`: `Id`, `SalesInvoiceId`, `ItemId`, `Quantity`, `UnitPrice`, `UnitCostAtSale`, `LineNetTotal`, `LineTaxAmount`, `LineGrossTotal`, `LineCogs`

### Ports & Use Cases
- `IInvoicePdfService`: `Task<Result<string>> GenerateSalesInvoicePdfAsync(SalesInvoicePdfModel model, string outputPath, AppLanguage language, CancellationToken ct)` (also supports Purchase invoice summary PDFs)
- `CreateSalesInvoiceCommand(ClientId, InvoiceDate, TaxMode, TaxRatePercent, PaidAmount, Notes, Lines[])` -> `Result<SalesDetailDto>`
- `ListSalesQuery(ClientId?, FromDate?, ToDate?, PaymentStatus?)`
- `GetSalesDetailQuery(SalesInvoiceId)`
- `ExportSalesInvoicePdfCommand(SalesInvoiceId, OutputPath, AppLanguage)` -> `Result<string>`

### Validation & Accounting Rules
- Client must exist and be active; at least `1` line item (`CanSell == true`, `Quantity > 0`, `UnitPrice >= 0`).
- **No Negative Stock:** Reject sale if any item lacks sufficient `QuantityOnHand` (merge duplicate item lines or sum total requested qty per item before checking stock!).
- `PaidAmount`: `0 <= PaidAmount <= TotalAmount`.
- **Balanced Ledger Entries (`Debit == Credit`):**
  - Debit `Cash` (`PaidAmount`) + Debit `AccountsReceivable` (`TotalAmount - PaidAmount`)
  - Credit `SalesRevenue` (`Subtotal`) + Credit `TaxOutput` (if `TaxAmount > 0`)
  - Debit `COGS` (`TotalCogs`) / Credit `Inventory` (`TotalCogs`)

---

## 4. QuestPDF Invoice Requirements (Community License)
- Initialize `QuestPDF.Settings.License = LicenseType.Community;` once at application startup.
- **Bilingual Layout:**
  - `AppLanguage.Ar`: `ContentFromRightToLeft()`, Arabic-capable Unicode font (`Segoe UI` / `Cairo` / bundled `Noto Sans Arabic`), Arabic headers (`فاتورة مبيعات`, `العميل`, `الإجمالي`, `المدفوع`, `المتبقي`).
  - `AppLanguage.En`: `ContentFromLeftToRight()`, English labels.
- **Optional VAT Display:** Render Tax/VAT rows and percentage ONLY when `TaxAmount > 0`.

---

## 5. Logging & Metrics
- Emit `minitrade.transactions.posted{type="sale"}`, `minitrade.transactions.duration{type="sale"}`, and `minitrade.pdf.export.duration{language, doc_type}`.

---

## 6. PR Slice Breakdown
1. **Slice 1 (`Domain` + `Application`):** `SalesInvoice`, `SalesLine`, duplicate-line stock check, COGS + Tax + Ledger rules, validators, unit tests.
2. **Slice 2 (`Infrastructure`):** EF Core persistence, atomic `UnitOfWork` sale repository, `QuestPdfInvoiceService` (English + Arabic RTL), and integration + PDF smoke tests (`en` & `ar`).
3. **Slice 3 (`App` / WPF):** New Sale screen, Sales History list, Sale Detail view, and Print / Export PDF action.

---

## 7. Acceptance Criteria
- Selling a manufactured Vase OR a raw Battery deducts stock and records exact `TotalCogs` at current `AvgUnitCost`.
- Selling more than available stock (even split across two lines for the same item) is rejected with zero DB changes.
- Both English LTR and Arabic RTL PDFs render cleanly with optional Tax/VAT hidden when `TaxAmount == 0`.
