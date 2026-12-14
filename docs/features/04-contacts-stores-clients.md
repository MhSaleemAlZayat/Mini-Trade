# Feature 04 — Stores (Suppliers) & Clients (Customers)

## 1. Goal & Scope
Manage the **Stores** you purchase items from and the **Clients** you sell raw or manufactured products to, providing real-time payable/receivable balances and full per-contact transaction histories.

---

## 2. User Workflows
1. **Stores Directory:** Add/edit/archive stores (`Name`, `Phone`, `Address`, `Notes`), search by name/phone, and see **Total Purchased**, **Total Paid**, and **Current Balance You Owe**.
2. **Clients Directory:** Add/edit/archive clients (`Name`, `Phone`, `Address`, `Notes`), search by name/phone, and see **Total Sold**, **Total Collected**, and **Current Balance Owed to You**.
3. **Contact Statement / Detail View:** Click any Store or Client to inspect all chronological invoices and payments for that contact.

---

## 3. Domain & Application Contracts

### Entities (`MiniTrade.Domain`)
- `Store`: `Id`, `Name`, `Phone?`, `Address?`, `Notes?`, `IsActive`, `CreatedAtUtc`
- `Client`: `Id`, `Name`, `Phone?`, `Address?`, `Notes?`, `IsActive`, `CreatedAtUtc`

### Use Cases (`MiniTrade.Application/Features/Contacts`)
- Stores: `CreateStoreCommand`, `UpdateStoreCommand`, `ArchiveStoreCommand`, `ListStoresQuery` (includes computed `OutstandingPayable`), `GetStoreStatementQuery`
- Clients: `CreateClientCommand`, `UpdateClientCommand`, `ArchiveClientCommand`, `ListClientsQuery` (includes computed `OutstandingReceivable`), `GetClientStatementQuery`

### Validation Rules & Constraints
- `Name`: Required, trimmed, `1–120` chars.
- Warn or prevent duplicate active Store/Client names if exact case-insensitive match exists (configurable; enforce trimmed non-empty uniqueness or clear validation message).
- **Referential Integrity & Disable Feature:**
  - A Store or Client with any recorded transactions (invoices or payments) CANNOT be deleted (`Contacts.HasHistory`).
  - Users can **Disable / Re-enable** (`IsActive = false / true`) any Store or Client directly from the directory.
  - Disabled (`IsActive == false`) Stores and Clients MUST NOT appear when creating Purchase or Sales invoices (and are rejected by invoice handlers), while remaining visible on historical statements and reports.
- Balances (`OutstandingPayable`, `OutstandingReceivable`) are derived consistently from posted invoices minus payments (never edited manually outside recorded transactions).

---

## 4. Bilingual (Arabic RTL / English LTR) UI Requirements
- Clean mirrored RTL/LTR DataGrids and Contact Statement drawers with localized column headers (`رصيد مستحق` / `Balance Due`).

---

## 5. PR Slice Breakdown
1. **Slice 1 (`Domain` + `Application`):** `Store` & `Client` entities, CRUD + Statement queries, validators, and unit tests.
2. **Slice 2 (`Infrastructure`):** EF Core configurations, migration, repositories computing accurate balances, and integration tests.
3. **Slice 3 (`App` / WPF):** Stores page, Clients page, Add/Edit dialogs, and Contact Statement detail panel.

---

## 6. Acceptance Criteria
- Users can create, edit, search, and archive Stores and Clients.
- Archiving a Store/Client with historical invoices succeeds without breaking past records; hard deletion is blocked when history exists.
- Contact list displays accurate live payable/receivable balances matching the sum of unpaid invoices minus payments.
