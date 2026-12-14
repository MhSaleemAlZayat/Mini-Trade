# Feature 05 — Purchasing Operations (Stores, Credit/Debit & Costing)

## 1. Goal & Scope
Record item purchases from **Stores** with cash, partial, or full-credit payment, optional Tax/VAT, automatic inventory stock increments, weighted-average unit cost updates, Accounts Payable tracking, and balanced ledger entries.

---

## 2. User Workflows
1. **Create Purchase Invoice:** Select an active `Store`, invoice date, optional Tax/VAT mode (`None`, `Exclusive`, `Inclusive`) + rate, and add one or more items (`Item`, `Quantity`, `UnitPrice`).
2. **Payment Entry (Cash / Partial / Credit):** Enter `PaidAmount` (`0` = full credit owed to Store; `Total` = paid in full; in-between = partial payment).
3. **Post Purchase:** Inside one atomic database transaction:
   - Increase each purchased item's `QuantityOnHand` and recalculate `AvgUnitCost`.
   - Record `PurchaseInvoice` and `PurchaseLines`.
   - If `PaidAmount > 0`, record cash outflow (`Payment` / `LedgerEntry`).
   - Record Accounts Payable balance for any unpaid remainder (`Total - PaidAmount`).
4. **Browse & Print:** List purchases filtered by Store, date range, and payment status (`Paid` / `Partial` / `Unpaid`), inspect details, and print/export Purchase PDF.

---

## 3. Domain & Application Contracts

### Entities (`MiniTrade.Domain`)
- `PurchaseInvoice`: `Id`, `InvoiceNumber` (`PUR-00001`), `StoreId`, `InvoiceDateUtc`, `TaxMode`, `TaxRatePercent`, `Subtotal`, `TaxAmount`, `TotalAmount`, `PaidAmount`, `Notes?`, `CreatedByUserId`, `CreatedAtUtc`
- `PurchaseLine`: `Id`, `PurchaseInvoiceId`, `ItemId`, `Quantity`, `UnitPrice`, `LineNetTotal`, `LineTaxAmount`, `LineGrossTotal`

### Use Cases (`MiniTrade.Application/Features/Purchases`)
- `CreatePurchaseInvoiceCommand(StoreId, InvoiceDate, TaxMode, TaxRatePercent, PaidAmount, Notes, Lines[])` -> `Result<PurchaseDetailDto>`
- `ListPurchasesQuery(StoreId?, FromDate?, ToDate?, PaymentStatus?)`
- `GetPurchaseDetailQuery(PurchaseInvoiceId)`

### Validation & Accounting Rules
- Store must exist and be active (`IsActive == true`).
- At least `1` line item; every line must reference an active `Item` with `CanPurchase == true`, `Quantity > 0`, and `UnitPrice >= 0`.
- `PaidAmount`: `0 <= PaidAmount <= TotalAmount`.
- **Optional Tax/VAT:**
  - When `AppSettings.TaxEnabled == false` or `TaxMode == None`, `TaxRatePercent = 0` and `TaxAmount = 0`.
  - `Exclusive`: `TaxAmount = Subtotal * Rate / 100`, `Total = Subtotal + TaxAmount`.
  - `Inclusive`: `TaxAmount = Gross - (Gross / (1 + Rate / 100))`, `Subtotal = Gross - TaxAmount`.
- **Weighted-Average Unit Cost:** Computed on net pre-tax unit cost:
  `NewAvgCost = ((OldQty * OldAvgCost) + (Qty * NetUnitCost)) / (OldQty + Qty)` rounded via `MidpointRounding.AwayFromZero`.
- **Balanced Ledger Entries (`Debit == Credit`):**
  - Debit `Inventory` (`Subtotal`) + Debit `TaxInput` (if `TaxAmount > 0`)
  - Credit `Cash` (`PaidAmount`) + Credit `AccountsPayable` (`TotalAmount - PaidAmount`)

---

## 4. Logging & Metrics
- Log `Information` with `{InvoiceNumber}`, `{StoreId}`, `{TotalMinor}`, `{OperationId}`.
- Record `minitrade.transactions.posted{type="purchase"}` and `minitrade.transactions.duration{type="purchase"}`.

---

## 5. PR Slice Breakdown
1. **Slice 1 (`Domain` + `Application`):** `PurchaseInvoice`, `PurchaseLine`, Tax + Weighted-Average Cost domain logic, `CreatePurchaseInvoice` handler, validators, and unit tests.
2. **Slice 2 (`Infrastructure`):** EF Core configurations, migration, atomic `UnitOfWork` purchase repository + integration tests verifying rollback if any step fails.
3. **Slice 3 (`App` / WPF):** New Purchase screen (live subtotal/VAT/remaining-due preview), Purchases history list, and Purchase detail modal.

---

## 6. Acceptance Criteria
- Buying 10 lamps @ \$2 and later 10 lamps @ \$4 updates stock to 20 and `AvgUnitCost` to \$3.00.
- Partial/credit purchases accurately increase the Store's payable balance and write balanced ledger entries.
- Failure partway through posting rolls back stock, invoice, and ledger atomically.
