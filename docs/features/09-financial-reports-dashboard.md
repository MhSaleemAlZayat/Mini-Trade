# Feature 09 — Financial Reports & Executive Dashboard

## 1. Goal & Scope
Deliver the **Dashboard** and core **Financial & Operational Reports** so the business owner immediately sees stock health, cash flow, profit & loss, what Stores must be paid, what Clients owe, and manufacturing output—in both **English (LTR)** and **Arabic (RTL)**.

---

## 2. Reports & Dashboard Scope

### 1. Executive Dashboard
- **KPI Cards:** Current Cash Balance, Total Owed to Stores (Payables), Total Owed by Clients (Receivables), Total Inventory Valuation.
- **Period Summary (Today / This Month):** Total Sales Revenue, COGS, Gross Profit, Purchases Total.
- **Actionable Alerts:** Low-stock items (`QuantityOnHand <= ReorderLevel`), top unpaid Stores, top overdue/unpaid Clients, and quick-action buttons (`New Sale`, `New Purchase`, `Build Product`).

### 2. Stores to Pay (Accounts Payable Report)
- Lists each Store with `Total Purchased`, `Total Paid`, `Outstanding Payable`, last purchase/payment date, and drill-down to unpaid Purchase Invoices + one-click **Pay Store** shortcut.

### 3. Clients Who Owe You (Accounts Receivable Report)
- Lists each Client with `Total Sold`, `Total Collected`, `Outstanding Receivable`, last sale/receipt date, and drill-down to unpaid Sales Invoices + one-click **Collect Payment** shortcut.

### 4. Inventory Valuation & Stock Report
- Lists stocked items with `SKU`, `Name`, `Categories`, `Types`, `Qty On Hand`, `Avg Unit Cost`, `Total Stock Value (Qty * AvgCost)`, and `ReorderLevel`.
- Supports filtering by **Categories**, **Item Types**, and **Low Stock Only**, plus grand total inventory value.

### 5. Profit & Loss + Cash Flow Summary (Date Range)
- Filterable by `FromDate` and `ToDate`:
  - **Income & Profit:** Gross Sales (net of tax), Cost of Goods Sold (COGS), **Gross Profit** & **Gross Margin %**, Tax Collected vs Tax Paid (when VAT enabled).
  - **Cash Flow:** Cash Received (cash sales + client collections) vs Cash Paid Out (cash purchases + store settlements) = **Net Cash Change**.

### 6. Production / Assembly History Report
- Filterable by date range and finished product: shows `OrderNumber`, `Date`, `OutputItem`, `OutputQty`, `ComponentsCost`, `LaborCost`, `TotalCost`, `UnitCost`, and expandable component breakdown.

---

## 3. Application Contracts (`MiniTrade.Application/Features/Reports`)
- `GetDashboardSummaryQuery` -> `DashboardSummaryDto`
- `GetPayablesReportQuery(IncludeZeroBalances?)` -> `PayablesReportDto`
- `GetReceivablesReportQuery(IncludeZeroBalances?)` -> `ReceivablesReportDto`
- `GetInventoryValuationQuery(CategoryIds[]?, ItemTypeIds[]?, LowStockOnly?)` -> `InventoryValuationReportDto`
- `GetProfitAndLossQuery(FromDate, ToDate)` -> `ProfitAndLossReportDto`
- `GetProductionHistoryQuery(FromDate?, ToDate?, OutputItemId?)` -> `ProductionHistoryReportDto`

### Accuracy & Performance Constraints
- All report aggregations derive directly from posted invoices, payments, production orders, and `LedgerEntries` (never cached/stale numbers that drift from actual transactions).
- All monetary aggregations use `decimal` / `long` minor units with `MidpointRounding.AwayFromZero`.
- Log `Warning` if any report query exceeds `1000 ms`.

---

## 4. Bilingual (Arabic RTL / English LTR) & Export
- Every report title, KPI card, column header, and summary footer is fully localized in `Strings.en.xaml` and `Strings.ar.xaml`.
- Support CSV export (or printable PDF summary) for Payables, Receivables, Inventory Valuation, and P&L reports.

---

## 5. PR Slice Breakdown
1. **Slice 1 (`Application`):** Report DTOs, query handlers, date-range validators, and unit tests.
2. **Slice 2 (`Infrastructure`):** Optimized EF Core / SQLite read-only (`AsNoTracking`) report queries + integration tests validating P&L, Payables, Receivables, and Valuation math across sample Purchase -> Assembly -> Sale -> Payment scenarios.
3. **Slice 3 (`App` / WPF):** Dashboard page + tabbed Reports workspace with date filters, Category/Type filters, and quick-action drill-downs.

---

## 6. Acceptance Criteria
- End-to-end scenario (Purchase Lamp/Battery/Wood partially on credit -> Assemble Vase -> Sell Vase partially on credit -> Pay Store & Collect from Client) produces 100% consistent numbers across Dashboard, Payables, Receivables, Valuation, P&L, and Ledger.
- All reports render cleanly in both English (LTR) and Arabic (RTL).
