# Feature 08 — Store/Client Payments & Immutable Debit/Credit Ledger

## 1. Goal & Scope
Provide dedicated workflows to **pay Stores** (settling Accounts Payable) and **collect from Clients** (settling Accounts Receivable), backed by an immutable double-entry **Ledger (`LedgerEntries`)** so every financial movement (`Cash`, `Payables`, `Receivables`, `Inventory`, `Revenue`, `COGS`, `Tax`) is traceable and auditable.

---

## 2. User Workflows
1. **Pay Store (Settle Payable):** Select a Store with an outstanding balance, view unpaid/partially paid Purchase Invoices, enter payment `Amount`, `Method` (`Cash` / `Bank`), `Date`, `Reference`, and `Notes`, and post payment.
2. **Receive Client Payment (Collect Receivable):** Select a Client with an outstanding balance, view unpaid/partially paid Sales Invoices, enter collected `Amount`, `Method`, `Date`, and post receipt.
3. **FIFO / Selected Invoice Allocation:** Automatically apply the payment to the oldest unpaid invoice(s) for that contact (or a user-selected invoice) so invoice `PaidAmount` and status (`Unpaid` -> `Partial` -> `Paid`) stay synchronized.
4. **Ledger Explorer:** Filterable, read-only chronological journal showing `Date`, `EntryType`, `Account`, `Debit`, `Credit`, `Reference`, and `Description`.

---

## 3. Domain & Application Contracts

### Entities (`MiniTrade.Domain`)
- `Payment`: `Id`, `PaymentNumber` (`PAY-00001` / `RCT-00001`), `Direction` (`ToStore` | `FromClient`), `StoreId?`, `ClientId?`, `PurchaseInvoiceId?`, `SalesInvoiceId?`, `Amount`, `Method` (`Cash` | `Bank`), `PaidAtUtc`, `Reference?`, `Notes?`, `CreatedByUserId`, `CreatedAtUtc`
- `LedgerEntry`: `Id`, `TransactionGroupId` (`Guid`), `OccurredAtUtc`, `EntryType` (`Purchase` | `Sale` | `PaymentOut` | `PaymentIn` | `Assembly` | `Adjustment`), `ReferenceType`, `ReferenceId`, `Account` (`Cash` | `AccountsPayable` | `AccountsReceivable` | `Inventory` | `SalesRevenue` | `COGS` | `TaxInput` | `TaxOutput` | `ManufacturingOffset`), `DebitAmount`, `CreditAmount`, `Description`, `CreatedByUserId`

### Use Cases (`MiniTrade.Application/Features/Payments` & `Reports`)
- `PayStoreCommand(StoreId, Amount, Method, PaidAt, PurchaseInvoiceId?, Reference?, Notes?)` -> `Result<PaymentDto>`
- `ReceiveClientPaymentCommand(ClientId, Amount, Method, PaidAt, SalesInvoiceId?, Reference?, Notes?)` -> `Result<PaymentDto>`
- `ListPaymentsQuery(Direction?, StoreId?, ClientId?, FromDate?, ToDate?)`
- `QueryLedgerEntriesQuery(FromDate?, ToDate?, Account?, EntryType?)`

### Validation & Accounting Rules
- `Amount` MUST be `> 0`.
- `ToStore` requires valid `StoreId` (`ClientId == null`); `FromClient` requires valid `ClientId` (`StoreId == null`).
- **Overpayment Guard:** `Amount` cannot exceed the target invoice's remaining balance (when invoice-linked) or the contact's total outstanding payable/receivable balance.
- **Balanced Ledger Invariant:** Every `TransactionGroupId` MUST satisfy `Sum(DebitAmount) == Sum(CreditAmount)`.
  - `PayStore`: Debit `AccountsPayable` / Credit `Cash`.
  - `ReceiveClientPayment`: Debit `Cash` / Credit `AccountsReceivable`.
- **Immutability:** Posted `Payments` and `LedgerEntries` MUST NEVER be edited or deleted.

---

## 4. Logging & Metrics
- Emit `minitrade.transactions.posted{type="payment"}` and `minitrade.transactions.duration{type="payment"}`.

---

## 5. PR Slice Breakdown
1. **Slice 1 (`Domain` + `Application`):** `Payment`, `LedgerEntry`, FIFO/invoice allocation logic, balanced-entry invariant assertions, validators, unit tests.
2. **Slice 2 (`Infrastructure`):** EF Core configurations, migration, atomic `UnitOfWork` payment persistence, ledger query repository, integration tests.
3. **Slice 3 (`App` / WPF):** Pay Store dialog/page, Receive Client Payment dialog/page, Payments history, and Ledger Explorer view.

---

## 6. Acceptance Criteria
- Paying \$40 toward a \$100 unpaid Store purchase updates invoice `PaidAmount` to \$40 (`Partial`), reduces Store payable to \$60, reduces Cash by \$40, and posts balanced Debit/Credit ledger entries.
- Attempting to pay more than the Store's outstanding payable fails validation cleanly.
- Every transaction group in `LedgerEntries` balances (`Sum(Debit) == Sum(Credit)`).
