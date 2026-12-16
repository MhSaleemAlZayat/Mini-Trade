# Mini-Trade

**Local-First Inventory, Light Manufacturing, Invoicing & Double-Entry Accounting for Windows**

![.NET 11](https://img.shields.io/badge/.NET-11.0-512BD4?logo=dotnet&logoColor=white)
![WPF Fluent](https://img.shields.io/badge/UI-WPF%20Fluent%20(Win11)-0078D4?logo=windows&logoColor=white)
![SQLite](https://img.shields.io/badge/Database-Embedded%20SQLite-003B57?logo=sqlite&logoColor=white)
![QuestPDF](https://img.shields.io/badge/PDF-QuestPDF%20Community-E34F26)
![Languages](https://img.shields.io/badge/Languages-English%20(LTR)%20%7C%20Arabic%20(RTL)-107C10)
![Installer](https://img.shields.io/badge/Installer-Windows%20MSI%20(x64)-0078D4)

**Mini-Trade** is a 100% offline-capable Windows desktop application designed for small workshops, makers, and retail traders who buy raw components, optionally assemble them into finished products (e.g., buying LED lamps, batteries, and oak wood bases to build illuminated vases), sell items **as-is or after manufacturing**, manage **Stores (Suppliers)** and **Clients (Customers)** on cash or credit, print **bilingual PDF invoices**, and track **real-time profit, cash flow, payables, receivables, and an immutable Debit/Credit ledger**.

![Mini-Trade Executive Dashboard](docs/images/01-dashboard-light.png)

---

## Table of Contents

- [Key Capabilities](#key-capabilities)
- [End-to-End Walkthrough (A to Z)](#end-to-end-walkthrough-a-to-z)
  - [A. Install & Initial Setup](#a-install--initial-setup)
  - [B. Inventory Catalog, Multi-Categories & Item Types](#b-inventory-catalog-multi-categories--item-types)
  - [C. Stores (Suppliers) & Clients (Customers)](#c-stores-suppliers--clients-customers)
  - [D. Purchasing Raw Materials (Cash / Partial / Credit + Optional VAT)](#d-purchasing-raw-materials-cash--partial--credit--optional-vat)
  - [E. Light Manufacturing & Assembly (BOM Recipes & Production)](#e-light-manufacturing--assembly-bom-recipes--production)
  - [F. Sales Operations & Printable Bilingual PDF Invoices](#f-sales-operations--printable-bilingual-pdf-invoices)
  - [G. Store Payments, Client Receipts & Immutable Ledger](#g-store-payments-client-receipts--immutable-ledger)
  - [H. Executive Dashboard, Financial Reports & CSV Export](#h-executive-dashboard-financial-reports--csv-export)
  - [I. Bilingual Arabic (RTL) & Modern Fluent Dark Mode](#i-bilingual-arabic-rtl--modern-fluent-dark-mode)
  - [J. Safe SQLite Backup, Restore & Local Diagnostics](#j-safe-sqlite-backup-restore--local-diagnostics)
- [Architecture & Tech Stack](#architecture--tech-stack)
- [Building, Testing & Creating the MSI Installer](#building-testing--creating-the-msi-installer)
- [Data Storage & Security](#data-storage--security)

---

## Key Capabilities

| Area | Highlights |
| --- | --- |
| **Inventory & Tagging** | Unified item model (`CanPurchase`, `CanManufacture`, `CanSell`), weighted moving-average cost, reorder alerts, stock movement audit trail, and **multi-category / multi-type** tagging (created on the fly or managed separately). |
| **Light Manufacturing** | Reusable **BOM Recipes** with live proportional quantity/cost scaling when changing Output Quantity, automatic UI + backend insufficient-stock blocking with inline shortage warnings, optional labor/overhead cost allocation, and automatic finished-good unit costing. |
| **Purchasing & Sales** | Cash, partial, or full-credit invoices, optional **Tax / VAT** (`None`, `Exclusive`, `Inclusive`), single configurable currency, inline validation under inputs, and **no negative stock** enforcement. |
| **Bilingual PDF Invoices** | Printable **English (LTR)** and **Arabic (RTL)** A4 invoices generated locally via **QuestPDF (Community License)**, automatically hiding VAT rows when `TaxAmount == 0`. |
| **Payables, Receivables & Ledger** | Pay Stores (`PAY-*`), collect from Clients (`RCT-*`) with automatic **FIFO** or targeted invoice allocation, overpayment guards, and a read-only balanced **Debit/Credit Ledger**. |
| **Reports & Dashboard** | Live KPI cards, Profit & Loss, Cash Flow, Tax summary, Stores to Pay, Clients Who Owe, Inventory Valuation, Production History, and UTF-8 **CSV export**. |
| **Modern Windows 11 UI** | `WPF-UI` Fluent Mica window, **System / Light / Dark** themes, live **English (LTR) ↔ Arabic (RTL)** switching, smoothly animated RTL/LTR-aware collapsible sidebar, horizontal scrolling on all multi-column grids, and confirmation dialogs on destructive actions. |
| **Zero-Prerequisite MSI** | Self-contained `win-x64` Windows `.msi` installer bundling `.NET 11`, embedded SQLite (`e_sqlite3.dll`), and QuestPDF — end users install nothing extra. |

---

## End-to-End Walkthrough (A to Z)

Follow this complete, mathematically verified business scenario — **Artisan Craft Studio** — to see how every module in Mini-Trade works together from raw-material purchase to profit reporting.

### A. Install & Initial Setup

1. **Install via MSI (End Users):** Double-click `MiniTrade.Setup.msi` (or `MiniTrade-1.0.0-x64.msi`) and follow the Windows Setup Wizard. No `.NET` runtime or SQLite installation is required.
2. **First-Run Setup Wizard:** On first launch, Mini-Trade automatically creates `%LocalAppData%\MiniTrade\minitrade.db` and prompts you to create your **Admin** username & password (hashed locally with PBKDF2-SHA256, 120,000 iterations), business name (`Artisan Craft Studio`), currency (`USD` / `$`), optional VAT (`10%`), and default language (`English` or `العربية`).

---

### B. Inventory Catalog, Multi-Categories & Item Types

Open **Inventory** to create both raw components and finished products. You can assign multiple **Categories** and **Item Types** to any product—or type new ones on the fly.

For our walkthrough, we create 4 items:

| SKU | Name | Capabilities | Categories | Item Types | Default Sale Price | Reorder Level |
| --- | --- | --- | --- | --- | ---: | ---: |
| `LMP-01` | Warm LED Lamp | Purchase, Sell | Lighting, Raw Materials | Electronics | $15.00 | 5 |
| `BAT-01` | Rechargeable Battery | Purchase, Sell | Raw Materials | Electronics | $8.00 | 5 |
| `WOD-01` | Oak Wood Base | Purchase | Raw Materials | Woodwork | — | 5 |
| `VAS-01` | Illuminated Oak Vase | Manufacture, Sell | Finished Goods, Home Decor, Lighting | Handcrafted, Woodwork | $65.00 | 2 |

![Inventory and Product Catalog](docs/images/02-inventory.png)

---

### C. Stores (Suppliers) & Clients (Customers)

Open **Stores & Clients** to manage who you buy from and who you sell to:

- **Stores (Suppliers):** `ElectroParts Wholesale` and `Timber & Craft Supply`
- **Clients (Customers):** `Lumina Home Boutique` and `Nordic Living Gallery`

> **Business Rules Enforced Automatically:**
> - Any Store or Client with posted invoices or payments **cannot be deleted** (`Contacts.HasHistory`) to preserve financial audit history.
> - Instead, you can **Disable** a Store or Client so it no longer appears in new Purchase or Sales invoice pickers while keeping historical statements intact.

![Stores and Clients Directory](docs/images/03-contacts.png)

---

### D. Purchasing Raw Materials (Cash / Partial / Credit + Optional VAT)

Open **Purchases → New Purchase** to record incoming inventory:

1. **`PUR-00001` — ElectroParts Wholesale (Partial Payment + 10% Exclusive VAT):**
   - 10 × `Warm LED Lamp` @ `$8.00` = `$80.00`
   - 10 × `Rechargeable Battery` @ `$4.00` = `$40.00`
   - Subtotal: `$120.00` + VAT (10%): `$12.00` = **Grand Total: `$132.00`**
   - Paid Now: **`$80.00`** → Remaining Payable to ElectroParts: **`$52.00`**
2. **`PUR-00002` — Timber & Craft Supply (Paid in Full, No VAT):**
   - 10 × `Oak Wood Base` @ `$6.00` = **`$60.00`**, Paid Now: **`$60.00`**

Stock quantities and weighted average unit costs (`$8.00`, `$4.00`, `$6.00`) update atomically, and balanced ledger entries are written (`Inventory` + `TaxInput` = `Cash` + `AccountsPayable`).

![Purchases History and Detail](docs/images/04-purchases.png)

---

### E. Light Manufacturing & Assembly (BOM Recipes & Production)

Open **Assembly** to turn raw components into finished goods:

1. **Create BOM Recipe (`Illuminated Oak Vase BOM`):**
   - Output: `1 × Illuminated Oak Vase (VAS-01)`
   - Components: `1 × Warm LED Lamp` + `1 × Rechargeable Battery` + `1 × Oak Wood Base`
   - Default Labor / Overhead: `$7.00` per unit
2. **Execute Production Order (`PRD-00001` — Build 5 Vases):**
   - Select **Finished Product** + **Load Saved Recipe**, then change **Output Quantity** from `1` to `5` — Mini-Trade automatically scales every component's required quantity, line cost, stock-shortage indicator, and labor cost live. If any component lacks sufficient stock, an inline shortage warning appears and **Complete Build** is disabled until stock is available.
   - Consumes: `5 × Lamp ($40.00)` + `5 × Battery ($20.00)` + `5 × Wood Base ($30.00)` = **`$90.00` components**
   - Labor / Overhead: **`$35.00`**
   - Total Batch Cost: **`$125.00`** → Adds **5 × `VAS-01`** to stock at an exact unit cost of **`$25.00 / pcs`**.

![Manufacturing and Assembly History](docs/images/05-manufacturing.png)

---

### F. Sales Operations & Printable Bilingual PDF Invoices

Open **Sales → New Sale** to sell **both manufactured goods and raw spare items**:

1. **`SAL-00001` — Lumina Home Boutique (Partial Payment + 10% Exclusive VAT):**
   - 3 × `Illuminated Oak Vase` @ `$65.00` = `$195.00` *(COGS: 3 × $25 = $75.00)*
   - 2 × `Rechargeable Battery` (sold *as-is*!) @ `$8.00` = `$16.00` *(COGS: 2 × $4 = $8.00)*
   - Subtotal: `$211.00` + VAT (10%): `$21.10` = **Grand Total: `$232.10`**
   - Paid Now: **`$150.00`** → Remaining Receivable: **`$82.10`**
2. **`SAL-00002` — Nordic Living Gallery (Paid in Full, No VAT):**
   - 1 × `Illuminated Oak Vase` @ `$65.00` *(COGS: $25.00)*, Paid Now: **`$65.00`**

Click the **Print / Export PDF** icon on any invoice to generate a crisp A4 PDF in the active UI language (**English LTR** or **Arabic RTL**)—VAT rows appear automatically on `SAL-00001` and are cleanly hidden on VAT-free `SAL-00002`.

![Sales History, Details and PDF Export](docs/images/06-sales.png)

---

### G. Store Payments, Client Receipts & Immutable Ledger

Open **Payments & Ledger** to settle balances after invoice dates:

1. **Pay Store (`PAY-00001`):** Pay **`$30.00`** cash to `ElectroParts Wholesale` → reduces payable from `$52.00` to **`$22.00`** and updates `PUR-00001` paid amount to `$110.00`.
2. **Receive Client Payment (`RCT-00001`):** Collect **`$50.00`** via bank transfer from `Lumina Home Boutique` → reduces receivable from `$82.10` to **`$32.10`** and updates `SAL-00001` paid amount to `$200.00`.
3. **Audit the Immutable Ledger Explorer:** Every Purchase, Assembly, Sale, and Payment writes balanced double-entry rows where `Total Debit == Total Credit` at all times.

![Payments and Immutable Ledger Explorer](docs/images/07-payments-ledger.png)

---

### H. Executive Dashboard, Financial Reports & CSV Export

Open **Reports** (or **Dashboard**) to verify that every number across the entire application reconciles 100%:

| Financial Metric | Calculation from Scenario | Result |
| --- | --- | ---: |
| **Sales Revenue (Net)** | `$211.00 + $65.00` | **$276.00** |
| **Cost of Goods Sold (COGS)** | `(4 × $25.00 Vase) + (2 × $4.00 Battery)` | **$108.00** |
| **Gross Profit (Margin)** | `$276.00 − $108.00` (`60.87%`) | **$168.00** |
| **Cash Inflow** | `$150.00 + $65.00 + $50.00` | **$265.00** |
| **Cash Outflow** | `$80.00 + $60.00 + $30.00` | **$170.00** |
| **Net Cash Balance** | `$265.00 − $170.00` | **$95.00** |
| **Tax Collected / Paid / Net** | `$21.10 collected − $12.00 paid` | **$9.10** |
| **Remaining Inventory Value** | `1×Vase($25) + 3×Bat($12) + 5×Lamp($40) + 5×Wood($30)` | **$107.00** |
| **Owed to Stores (Payables)** | `ElectroParts ($52.00 − $30.00)` | **$22.00** |
| **Owed by Clients (Receivables)** | `Lumina Boutique ($82.10 − $50.00)` | **$32.10** |

Payables, Receivables, and Inventory Valuation reports also support one-click **UTF-8 CSV export**.

![Financial Reports Profit and Loss and Cash Flow](docs/images/08-reports.png)

---

### I. Bilingual Arabic (RTL) & Modern Fluent Dark Mode

Toggle **Language (`العربية` / `English`)** and **Theme (`System` / `Light` / `Dark`)** at any time from the sidebar—the entire window, navigation drawer, animations, dialogs, and PDF invoices immediately adapt to Right-to-Left Arabic or Left-to-Right English.

![Arabic RTL and Dark Mode Executive Dashboard](docs/images/09-dashboard-dark-ar.png)

---

### J. Safe SQLite Backup, Restore & Local Diagnostics

- **Settings → Database Backup & Restore:**
  - **Backup Now** uses SQLite's online `BackupDatabase` API to create a consistent `.db` snapshot safely even while WAL mode is active.
  - **Auto-Backup on Exit** can optionally save a timestamped backup to your chosen folder whenever you close Mini-Trade.
  - **Restore from Backup** validates the 16-byte `SQLite format 3` header and `__EFMigrationsHistory` schema table, automatically saves a pre-restore safety snapshot under `%LocalAppData%\MiniTrade\recovery\`, clears SQLite connection pools, replaces the database, and signs out cleanly.
- **Diagnostics:** Inspect live SQLite health, schema migration status, database file size, and open the rolling Serilog logs folder (`%LocalAppData%\MiniTrade\logs\`).

---

## Architecture & Tech Stack

Mini-Trade follows **Clean Architecture** with strict layer boundaries enforced across 4 source projects and 4 test projects:

```mermaid
flowchart TD
    App["MiniTrade.App (WPF + WPF-UI 4.3 + MVVM)"] --> Application["MiniTrade.Application (Use Cases, DTOs, FluentValidation)"]
    App --> Infrastructure["MiniTrade.Infrastructure (EF Core 11 + SQLite + QuestPDF + Serilog)"]
    Infrastructure --> Application
    Application --> Domain["MiniTrade.Domain (Pure Entities, Value Objects, Result/Error — 0 NuGet deps)"]
```

| Project | Responsibility |
| --- | --- |
| `src/MiniTrade.Domain` | Pure business entities (`Item`, `Store`, `Client`, `PurchaseInvoice`, `BomRecipe`, `ProductionOrder`, `SalesInvoice`, `Payment`, `LedgerEntry`), value objects (`Money` stored as `long` minor units, `Sku`, `TaxRate`), and `Result<T>` pattern. |
| `src/MiniTrade.Application` | Command/query handlers, FluentValidation validators, repository/PDF/backup ports, and OpenTelemetry-compatible `AppMetrics`. |
| `src/MiniTrade.Infrastructure` | EF Core 11 + SQLite persistence (`AppDbContext` + migrations), `QuestPdfInvoiceService`, `SqliteBackupService`, `Pbkdf2PasswordHasher`, and `SqliteHealthService`. |
| `src/MiniTrade.App` | Windows 11 Fluent WPF desktop shell, ViewModels (`CommunityToolkit.Mvvm`), EN/AR resource dictionaries, theme/localization services, and dialogs. |
| `installer/MiniTrade.Setup` | Visual Studio Installer Project (`.vdproj`) producing self-contained `MiniTrade.Setup.msi`. |
| `installer/MiniTrade.Installer` | WiX Toolset v5 (`WixToolset.Sdk/5.0.2`) project + `scripts/build-msi.ps1` producing `MiniTrade-<ver>-x64.msi`. |

---

## Building, Testing & Creating the MSI Installer

### Prerequisites (Developers Only)
- Windows 10/11 (x64)
- [.NET 11 SDK](https://dotnet.microsoft.com/)
- *(Optional, for `.vdproj`)* Visual Studio with **Microsoft Visual Studio Installer Projects** extension

### Run the Application
```powershell
dotnet run --project src/MiniTrade.App/MiniTrade.App.csproj
```

### Run All Tests (Domain, Application, Infrastructure, App)
```powershell
dotnet test MiniTrade.slnx
```
*(Verifies 71 automated tests including SQLite migrations, BOM recipe scaling & short-stock guards, FIFO payment allocation, end-to-end financial reconciliation, English & Arabic PDF generation, and 100% EN/AR localization key parity.)*

### Build the Windows `.msi` Installer
- **Option 1 — Visual Studio Installer Project (`.vdproj`):**
  Open `MiniTrade.slnx` in Visual Studio, switch to **Release**, right-click **`MiniTrade.Setup`** → **Build** (outputs `installer/MiniTrade.Setup/Release/MiniTrade.Setup.msi`).
- **Option 2 — One-Command WiX v5 CLI Script:**
  ```powershell
  .\scripts\build-msi.ps1 -Version 1.0.0
  ```
  Outputs `artifacts/installer/MiniTrade-1.0.0-x64.msi`.

---

## Data Storage & Security

- **Local-First Storage:** All user data lives in `%LocalAppData%\MiniTrade\` (`minitrade.db`, `logs/`, `recovery/`) — preserved cleanly across `.msi` upgrades and uninstalls.
- **Exact Money Precision:** All monetary values are stored in SQLite as integer minor units (`long`) with `MidpointRounding.AwayFromZero` to eliminate floating-point rounding drift.
- **Password Security:** Passwords are never stored in plain text; each user gets a random cryptographic salt and PBKDF2-SHA256 (`120,000` iterations) hash.
- **Immutable Accounting:** Posted invoices, payments, stock movements, and double-entry ledger rows cannot be silently altered or deleted.
