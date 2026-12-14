# AGENT.md — Mini-Trade (Local-First Inventory, Light Manufacturing & Accounting Desktop App)

This document is the single source of truth for AI agents and developers working on **Mini-Trade**. Every architectural decision, code change, validation rule, and Git workflow must follow the constraints defined here.

---

## 1. Business Goal & Product Vision

Build a **100% local-first, offline-capable Windows desktop application** for small-business trading, inventory tracking, light manufacturing (assembling raw components into finished products), supplier/client credit-debit management, basic financial reporting, and printable PDF invoicing.

### Core Workflow Example
1. **Buy** raw materials (e.g., *Lamp*, *Battery*, *Wood*) from **Stores** (on cash, partial payment, or credit).
2. **Track** exact quantities and weighted-average unit costs in **Inventory**.
3. **Sell** items directly *as-is*, **OR combine/manufacture** components (via saved BOM recipes or ad-hoc assembly) into finished products (e.g., *Vase*) with automatic component stock deduction and unit cost calculation.
4. **Sell** raw or manufactured products to **Clients** (cash, partial, or credit) and generate **printable PDF invoices** (with optional Tax/VAT).
5. **Settle & Report** on what you owe **Stores** (Accounts Payable), what **Clients** owe you (Accounts Receivable), Inventory Valuation, Profit & Loss, and Production History—protected by **username/password login** and safe **SQLite Backup & Restore**.

### Core Principles
- **100% Local-First & Private:** All operational and financial data stays on the user's PC in a single local SQLite database. Zero cloud dependencies.
- **Strict Financial Integrity:** Exact decimal/integer arithmetic (no `double`/`float` rounding drift), atomic ACID transactions across stock + balances + ledger, and immutable posted financial history.
- **Clean Separation of Concerns:** Business rules, accounting math, and validation live strictly in `Domain` and `Application`, completely decoupled from WPF UI and SQLite/QuestPDF infrastructure.
- **Bilingual Native (Arabic RTL & English LTR):** Full right-to-left (Arabic) and left-to-right (English) support across the WPF UI, validation messages, reports, and printable PDF invoices.
- **Modern Windows 11 Fluent UX:** Native Fluent styling (`WPF-UI` `FluentWindow`, Mica backdrop, `SymbolIcon` iconography) with full **Light**, **Dark**, and **System** (OS-synced) theme support using dynamic theme brushes (zero hardcoded light-only colors).

---

## 2. Clean Architecture & Project Structure

The solution strictly follows **Clean Architecture** on **.NET 11 (Windows)**. Dependencies must **only point inward** toward `Domain`.

```text
Mini-Trade/
├── AGENT.md
├── MiniTrade.slnx                         # (or MiniTrade.sln)
├── .gitignore
├── docs/
│   └── features/                          # Optional per-feature specs
├── src/
│   ├── MiniTrade.Domain/                  # Enterprise rules (ZERO external NuGet dependencies)
│   │   ├── Common/                        # Entity<TId>, AuditableEntity, Result<T>, Error
│   │   ├── Entities/                      # User, AppSettings (incl. UiLanguage), Item, Category,
│   │   │                                  # ItemType, ItemCategory, ItemTypeAssignment, Store, Client,
│   │   │                                  # BomRecipe, BomRecipeLine, ProductionOrder,
│   │   │                                  # PurchaseInvoice, SalesInvoice, Payment, LedgerEntry
│   │   ├── Enums/                         # UserRole, AppLanguage (En, Ar), AppThemeMode (System, Light, Dark),
│   │   │                                  # TaxMode, PaymentDirection, PaymentMethod, LedgerEntryType, LedgerAccount
│   │   ├── ValueObjects/                  # Money, Quantity, TaxRate, Sku, Username
│   │   └── Exceptions/                    # DomainException, InsufficientStockException
│   │
│   ├── MiniTrade.Application/             # Use cases & ports (Depends ONLY on Domain)
│   │   ├── Abstractions/
│   │   │   ├── Persistence/               # IItemRepository, ICategoryRepository, IItemTypeRepository,
│   │   │   │                              # IStoreRepository, IClientRepository, IPurchaseRepository,
│   │   │   │                              # ISalesRepository, IProductionRepository, IPaymentRepository,
│   │   │   │                              # ILedgerRepository, IUserRepository, ISettingsRepository, IUnitOfWork
│   │   │   ├── Security/                  # IPasswordHasher, ICurrentUserService
│   │   │   ├── Pdf/                       # IInvoicePdfService
│   │   │   ├── Backup/                    # IDatabaseBackupService
│   │   │   ├── Diagnostics/               # IAppHealthService, IAppMetrics
│   │   │   └── Time/                      # IDateTimeProvider
│   │   ├── Features/
│   │   │   ├── Auth/                      # CreateInitialAdmin, Login, ChangePassword, ManageUsers
│   │   │   ├── Settings/                  # GetSettings, UpdateSettings, BackupDatabase, RestoreDatabase
│   │   │   ├── Items/                     # CreateItem, UpdateItem, ListItems, GetStockMovements,
│   │   │   │                              # ManageCategories (CRUD + quick-create),
│   │   │   │                              # ManageItemTypes (CRUD + quick-create)
│   │   │   ├── Contacts/                  # Store & Client CRUD + Balance Queries
│   │   │   ├── Purchases/                 # CreatePurchaseInvoice, ListPurchases, GetPurchaseDetail
│   │   │   ├── Manufacturing/             # ManageBomRecipes, ExecuteProductionOrder, ListProductionOrders
│   │   │   ├── Sales/                     # CreateSalesInvoice, ListSales, GetSalesDetail, ExportInvoicePdf
│   │   │   ├── Payments/                  # PayStore, ReceiveClientPayment, ListPayments
│   │   │   └── Reports/                   # PayablesReport, ReceivablesReport, InventoryValuation,
│   │   │                                  # ProfitAndLossReport, ProductionHistoryReport, LedgerQuery
│   │   ├── DTOs/                          # Immutable C# records for requests/responses
│   │   └── Validators/                    # FluentValidation validators for all commands/queries
│   │
│   ├── MiniTrade.Infrastructure/          # Adapters & external concerns (Depends on Application + Domain)
│   │   ├── Persistence/
│   │   │   ├── AppDbContext.cs            # EF Core + SQLite
│   │   │   ├── Configurations/            # Fluent API entity configurations & Money conversions
│   │   │   ├── Migrations/                # EF Core migrations
│   │   │   ├── UnitOfWork.cs              # Explicit ACID transaction management
│   │   │   └── Repositories/              # Concrete repository & report query implementations
│   │   ├── Security/
│   │   │   └── Pbkdf2PasswordHasher.cs    # Salted PBKDF2-SHA256 (or Argon2id) password hashing
│   │   ├── Pdf/
│   │   │   └── QuestPdfInvoiceService.cs  # QuestPDF (Community License) printable invoices
│   │   ├── Backup/
│   │   │   └── SqliteBackupService.cs     # SqliteConnection.BackupDatabase + safe restore
│   │   ├── Diagnostics/
│   │   │   ├── SqliteHealthService.cs     # DB integrity/readiness, backup folder & font checks
│   │   │   └── AppMetrics.cs              # System.Diagnostics.Metrics Meter("MiniTrade.App")
│   │   └── DependencyInjection.cs         # AddInfrastructure()
│   │
│   └── MiniTrade.App/                     # WPF Composition Root & UI (Depends on Application + Infrastructure)
│       ├── Resources/
│       │   └── Strings/                   # Strings.en.xaml & Strings.ar.xaml (or .resx) dictionaries
│       ├── ViewModels/                    # CommunityToolkit.Mvvm ObservableObject / RelayCommand
│       ├── Views/                         # XAML Pages/Windows (Login, Dashboard, Inventory, Assembly,
│       │                                  # Purchases, Sales, Payments, Reports, Settings)
│       ├── Services/                      # INavigationService, IDialogService, ILocalizationService,
│       │                                  # IThemeService (System/Light/Dark), CurrentUserSession
│       ├── Converters/                    # Value converters (Currency formatting, Visibility, etc.)
│       ├── App.xaml.cs                    # Generic Host DI setup, migrations, QuestPDF license init
│       └── MainWindow.xaml
│
└── tests/
    ├── MiniTrade.Domain.Tests/            # Unit tests for entities, Money, tax/costing invariants
    ├── MiniTrade.Application.Tests/       # Unit tests for use cases & validators (mocked ports)
    └── MiniTrade.Infrastructure.Tests/    # SQLite transaction, backup/restore, and PDF generation tests
```

### Strict Layer Boundary Rules
1. **`MiniTrade.Domain`** MUST have **zero** package references to EF Core, WPF, QuestPDF, Serilog, or any infrastructure library.
2. **`MiniTrade.Application`** MUST depend **only** on `MiniTrade.Domain` (plus lightweight abstractions: `FluentValidation`, `Microsoft.Extensions.Logging.Abstractions`, `Microsoft.Extensions.DependencyInjection.Abstractions`). It defines interfaces (ports) only—never concrete SQLite, EF Core, file-system, or PDF implementations.
3. **`MiniTrade.Infrastructure`** implements all ports defined in `Application`. EF Core `DbContext`, `SqliteConnection`, and QuestPDF types MUST NEVER leak out of `Infrastructure`.
4. **`MiniTrade.App` (WPF)** ViewModels and Views MUST remain thin presentation adapters:
   - No `DbContext`, SQL, business calculations (COGS, weighted average cost, VAT math, balance calculation), or direct file-copy backup logic inside Views, code-behind, or ViewModels.
   - Code-behind (`.xaml.cs`) must contain UI-only concerns (e.g., `PasswordBox` binding forwarding, focus, print dialog trigger), never business logic.
   - Wire ViewModels strictly to Application handlers/services via DI.

---

## 3. Bilingual Requirements (Arabic RTL & English LTR)

### WPF UI Localization & RTL/LTR FlowDirection
- Maintain complete English (`en`) and Arabic (`ar`) string dictionaries (`Strings.en.xaml` / `Strings.ar.xaml` or `.resx`). **Zero hardcoded user-facing strings** in XAML views or ViewModels.
- Switching language (persisted in `AppSettings.UiLanguage`) MUST dynamically update:
  1. `CultureInfo.CurrentUICulture` / active resource dictionary.
  2. Root window & dialog `FlowDirection` (`FlowDirection.RightToLeft` for Arabic `ar`, `FlowDirection.LeftToRight` for English `en`).
- **XAML Layout Rules for Clean RTL Mirroring:**
  - Rely on WPF `FlowDirection` inheritance rather than hardcoding flipped alignments or absolute `Canvas` coordinates.
  - Keep numeric inputs, SKUs, invoice codes (`SAL-00001`), phone numbers, and decimal values readable with clean alignment and invariant parsing (supporting standard digits cleanly regardless of UI culture).
  - Test every screen and dialog in both `en` (LTR) and `ar` (RTL) to ensure zero clipped labels, overlapping controls, or reversed DataGrid columns.

### Decoupled Localized Validation & Errors
- `Domain` and `Application` MUST return structured error codes (e.g., `Error.Validation("InsufficientStock", ...)` or `FluentValidation` error codes) without referencing WPF resource dictionaries.
- `MiniTrade.App` maps error codes (and optional parameters like item name / missing qty) to the active Arabic or English resource string via `ILocalizationService`.

### Bilingual Printable PDF Invoices (QuestPDF)
- Support generating Purchase & Sales PDFs in **Arabic (RTL)** or **English (LTR)** (matching active language or invoice export preference).
- Use QuestPDF's RTL layout support (`ContentFromRightToLeft()` for `ar`, `ContentFromLeftToRight()` for `en`) and configure an Arabic-capable Unicode font (e.g., `Segoe UI`, `Tahoma`, `Cairo`, or bundled `Noto Sans Arabic` TTF) so Arabic text shapes and joins properly.
- All PDF headings, table columns, subtotal/VAT labels, and paid/due summaries must be localized in both `ar` and `en`.

### Modern Windows 11 UI & Theming Rules
- Support **`AppThemeMode`** (`System`, `Light`, `Dark`) persisted in `AppSettings.ThemeMode` and switchable live via `IThemeService` (`WPF-UI` `ApplicationThemeManager` + `SystemThemeWatcher`).
- Use `ui:FluentWindow` (`WindowBackdropType="Mica"`, `ExtendsContentIntoTitleBar="True"`, `ui:TitleBar`) and consistent `ui:SymbolIcon` icons across navigation, theme controls, and primary actions.
- **No Hardcoded Light/Dark Brushes:** Always use dynamic Fluent theme brushes (`CardBackgroundFillColorDefaultBrush`, `TextFillColorPrimaryBrush`, `ControlStrokeColorDefaultBrush`, etc.) and theme-aware `DataGrid` styles so every screen is crisp and high-contrast in both Light and Dark modes.
- **Destructive Action Confirmation (Mandatory Rule):** Deleting any record in the UI (Clients, Stores, Categories, Item Types, BOM Recipes, or any future deletable entity) MUST first display a localized warning confirmation dialog (`IDialogService.Confirm(...)` naming the target record, defaulting to `No`, and respecting active Arabic RTL / English LTR direction). Never delete any record directly on click.
- **Inline Input Validation Feedback (Mandatory Rule):** All data-entry forms MUST validate required fields, dates, and numeric ranges before submitting and display localized inline validation text directly **under each invalid input** (`SystemFillColorCriticalBrush`, collapsed when valid, cleared automatically as the user edits the field). Avoid relying solely on modal message boxes for form validation; reserve error dialogs for unexpected system failures.

---

## 4. Technical Rules, Validations & Constraints

### .NET & Compiler Standards
- **Target Framework:** `.NET 11` (`net11.0` for `Domain`, `Application`, `Infrastructure`, and tests; `net11.0-windows` with `<UseWPF>true</UseWPF>` for `MiniTrade.App`).
- **Compiler Hygiene:** `<Nullable>enable</Nullable>`, `<ImplicitUsings>enable</ImplicitUsings>`, `<TreatWarningsAsErrors>true</TreatWarningsAsErrors>`.
- **Async Everywhere:** All database queries, use-case handlers, PDF exports, and backup/restore operations MUST be `async` and accept a `CancellationToken` (`ct`). Never block UI threads with `.Result` or `.Wait()`.
- **Error Handling:**
  - Use the `Result<T>` pattern in `Domain`/`Application` for expected business failures (invalid credentials, insufficient stock, duplicate SKU, over-payment, invalid restore file).
  - Register global exception handlers in `MiniTrade.App` (`DispatcherUnhandledException`, `AppDomain.UnhandledException`, `TaskScheduler.UnobservedTaskException`) to log failures cleanly and present a safe user-friendly dialog.

### Money, Single-Currency & Costing Rules
- **Single Currency Only:** Configurable `CurrencyCode` (e.g., `USD`) and `CurrencySymbol` (e.g., `$`) in `AppSettings`. Do not introduce multi-currency FX complexity.
- **No Floating-Point Money:** NEVER use `float` or `double` for prices, totals, tax, balances, or unit costs.
  - Represent money in `Domain`/`Application` with a `Money` value object (backed by `decimal` or `long` minor units) using `MidpointRounding.AwayFromZero`.
  - Persist monetary columns in SQLite as `INTEGER` (`long` minor units, e.g., cents) via EF Core value converters—because SQLite lacks a native fixed-point `DECIMAL` type.
- **Weighted-Average Unit Cost:**
  - On **Purchase**: `NewAvgCost = ((ExistingQty * ExistingAvgCost) + (PurchasedQty * PurchaseUnitCost)) / (ExistingQty + PurchasedQty)`. (Use net pre-tax unit cost or configured costing rule consistently—document and test it.)
  - On **Manufacturing / Assembly**: `FinishedUnitCost = (Sum(ComponentQty * ComponentAvgCost) + LaborOrOverheadCost) / OutputQty`, then blend into existing finished stock via weighted average.
  - On **Sale**: Record `UnitCostAtSale` / `TotalCogs` using the item's current `AvgUnitCost` at the time of sale so historical profit reports remain accurate even if supplier prices change later.

### Domain & Application Validation Rules
Enforced via `Domain` invariants AND `FluentValidation` in `Application/Validators`:

1. **Authentication & Users:**
   - First-run bootstrap: If zero users exist, force creation of an initial `Admin` user before accessing the app.
   - `Username`: Required, trimmed, `3–32` chars, alphanumeric + `_` / `-` / `.`, unique (case-insensitive).
   - `Password`: Required, minimum `8` characters. Stored strictly as salted **PBKDF2-SHA256** (`>= 100,000` iterations) or **Argon2id** hash. Never store, return in DTOs, or log plaintext passwords or hashes.
   - Every Purchase, Production Order, Sale, and Payment records `CreatedByUserId`.

2. **Items, Categories & Types:**
   - `Name`: Required (`1–120` chars). `Sku`: Required (`1–40` chars), unique (case-insensitive). `Unit`: Required (e.g., `pcs`, `kg`, `m`).
   - `QuantityOnHand`, `AvgUnitCost`, `DefaultSalePrice`, and `ReorderLevel` MUST be `>= 0`.
   - **No Negative Stock:** Sales and Manufacturing consumptions MUST reject any operation that would reduce `QuantityOnHand < 0`, returning a clear `InsufficientStock` error listing the short item(s).
   - **Multiple Categories & Types (Many-to-Many):**
     - A product (`Item`) may belong to **0, 1, or many** user-defined `Categories` (e.g., *Lighting*, *Home Decor*, *Raw Materials*) and **0, 1, or many** user-defined `ItemTypes` (e.g., *Electrical*, *Wooden*, *Fragile*, *Finished Good*).
     - Users can manage Categories and Item Types **separately** (dedicated management screen) **and create/assign them on the fly** directly from the Create/Edit Product form.
     - `Category.Name` and `ItemType.Name`: Required, trimmed, `1–80` chars, unique (case-insensitive). On-the-fly creation reuses an existing active match (or fails clearly on duplicate in standalone CRUD).
     - Prevent hard-deleting a Category or Type currently assigned to existing items (archive via `IsActive = false` or require unassigning first). Inventory lists and valuation reports must support filtering by multiple Categories and Types.

3. **Stores & Clients:**
   - `Name`: Required (`1–120` chars). Optional phone, address, and notes.
   - **No Delete With Transactions:** Cannot delete a Store or Client that has existing transactions (invoices or payments); return `Contacts.HasHistory` and require disabling instead.
   - **Disabled Contacts Hidden from New Invoices:** Disabled (`IsActive == false`) Stores and Clients MUST NOT appear in Store/Client pickers when creating Purchase or Sales invoices (and invoice creation handlers MUST reject inactive contacts), while remaining readable on historical statements and reports.

4. **Purchases & Sales Invoices:**
   - Must reference a valid active `Store` (Purchase) or `Client` (Sale).
   - Must contain `>= 1` line item; each line requires `Quantity > 0` and `UnitPrice >= 0`.
   - `InvoiceNumber`: Auto-generated sequentially (`PUR-00001`, `SAL-00001`) and unique.
   - `PaidAmount`: Must satisfy `0 <= PaidAmount <= TotalAmount`. Remaining `TotalAmount - PaidAmount` automatically creates/updates Payables (to Store) or Receivables (from Client).

5. **Optional Tax / VAT:**
   - Controlled by `AppSettings.TaxEnabled` (optional, off or configurable by default).
   - Each invoice records `TaxMode` (`None`, `Exclusive`, `Inclusive`) and `TaxRatePercent` (`0 <= rate <= 100`).
   - When `TaxMode == None`, `TaxRatePercent` and `TaxAmount` MUST be `0`.
   - **Exclusive:** `TaxAmount = Subtotal * (Rate / 100)`, `Total = Subtotal + TaxAmount`.
   - **Inclusive:** `Total = GrossTotal`, `TaxAmount = Total - (Total / (1 + Rate / 100))`, `Subtotal = Total - TaxAmount`.

6. **Manufacturing / Assembly:**
   - Supports both saved **BOM Recipes** and **Ad-hoc Production Orders**.
   - Requires `OutputItemId`, `OutputQuantity > 0`, `LaborOrOverheadCost >= 0`, and `>= 1` component line with `QuantityUsed > 0`.
   - The `OutputItemId` MUST NOT appear in its own component lines (no circular self-consumption).
   - All component quantities must be available in stock at execution time.

7. **Payments & Immutable Ledger:**
   - `Amount` MUST be `> 0`.
   - Direction (`ToStore` / `FromClient`) must match the target contact (`StoreId` vs `ClientId`).
   - Default rule: Payment cannot exceed current outstanding payable/receivable balance for that contact (preventing accidental over-settlement).
   - **Atomic Transactions & Immutability:** Every Purchase, Production Order, Sale, and Payment MUST execute inside a single `IUnitOfWork` SQLite transaction updating stock, costs, invoice/contact balances, and balanced `LedgerEntries` (`Total Debit == Total Credit`) together. Posted financial documents and `LedgerEntries` MUST NEVER be hard-deleted or silently mutated.

### Printable PDF Invoices (QuestPDF)
- Use **QuestPDF** configured once at startup: `QuestPDF.Settings.License = LicenseType.Community;`.
- Invoice PDFs must include: Business header (name, address, phone), Invoice #, Date, Contact info (Client/Store), itemized lines (`Item`, `Qty`, `Unit`, `Unit Price`, `Line Total`), `Paid` & `Balance Due`, and configured currency symbol.
- **RTL & Arabic Support:** Honor `ar` (`ContentFromRightToLeft()`) vs `en` (`ContentFromLeftToRight()`) with an Arabic-capable Unicode font so Arabic client/item names and invoice labels render cleanly without disconnected glyphs.
- **Optional Tax Display:** Render Tax/VAT lines and rate ONLY when `TaxAmount > 0` (keep invoice clean when Tax/VAT is unused).

### SQLite Database Backup & Restore Constraints
- **Backup:** MUST use SQLite's online backup API (`SqliteConnection.BackupDatabase`) to produce a consistent standalone `.db` snapshot (optionally packaged with metadata), never raw `File.Copy` on an active WAL database. Support manual backup + optional `AutoBackupOnExit`.
- **Restore:**
  1. Verify file exists, has valid SQLite header (`SQLite format 3\0`), and passes schema/migration compatibility check.
  2. Automatically create a **pre-restore safety backup** of the current database before replacing anything.
  3. Close active DbContext scopes, call `SqliteConnection.ClearAllPools()`, delete stale `-wal` / `-shm` files, atomically replace the target `.db` file, verify startup migration health, and reset the session back to the **Login** screen.

### Logging & Privacy Constraints
- Use **Serilog** writing structured logs to daily-rolling local files (`logs/minitrade-.log`, 14-day retention, gitignored).
- `Domain` MUST NOT reference any logging package; `Application` may only use `ILogger<T>`; Serilog configuration lives strictly in `MiniTrade.App`.
- Always use structured message templates (`logger.LogInformation("Created sale {InvoiceId} for {TotalMinor}", id, total)`); never string interpolation (`$"..."`).
- **Privacy:** NEVER log passwords, salts, password hashes, or sensitive personal notes. Log safe metadata/IDs only (`UserId`, `InvoiceId`, `ItemId`, `ElapsedMs`, `OperationId`).
- **Required Log Levels:**
  - `Critical`: Startup crashes, SQLite unavailability/corruption, unrecoverable migration failures.
  - `Error`: Unhandled exceptions, failed database transactions/rollbacks, PDF export failures, backup/restore errors.
  - `Warning`: Validation failures, insufficient stock attempts, failed login attempts, slow DB/report queries (`> 1000ms`), low-stock threshold alerts.
  - `Information`: App startup/shutdown, user sign-in/sign-out, posted purchases/sales/assemblies/payments, database backup/restore completions.
  - `Debug`: Detailed query timings, migration checks, and UI navigation transitions.
- **Operation Correlation:** Tag each user action (Purchase, Assembly, Sale, Payment, PDF export, Backup/Restore) with an `Activity` / `OperationId` via `LogContext.PushProperty` so all logs for one operation trace together.

### Local-First Monitoring, Diagnostics & Metrics
- **In-App Health & Readiness Checks (`IAppHealthService`):**
  - Run startup readiness checks and expose an on-demand **System Diagnostics** section in Settings showing:
    - SQLite connectivity & `PRAGMA integrity_check` status, active schema migration version, and database file size.
    - Backup directory writability and last successful backup timestamp.
    - Arabic/English PDF font availability for QuestPDF.
    - Quick link to open the local `logs/` folder for troubleshooting.
- **Native .NET Metrics (`System.Diagnostics.Metrics.Meter("MiniTrade.App")`):**
  - Emit local in-process metrics (inspectable via `dotnet-counters` without any cloud service):
    - `minitrade.transactions.posted` (Counter, tagged by `type`: `purchase` | `sale` | `assembly` | `payment`)
    - `minitrade.transactions.duration` (Histogram, ms, tagged by `type`)
    - `minitrade.auth.login_attempts` (Counter, tagged by `outcome`: `success` | `failure`)
    - `minitrade.pdf.export.duration` (Histogram, ms, tagged by `language`, `doc_type`)
    - `minitrade.backup.operations` (Counter, tagged by `operation`: `backup` | `restore`, `outcome`)
    - `minitrade.app.unhandled_exceptions` (Counter)
- **100% Local by Default:** Telemetry and metrics stay strictly local. Any optional OTLP exporter (e.g., local Aspire Dashboard) must be opt-in via local configuration and never phone home to external servers.

### Testing & Verification (Definition of Done)
Before completing any task or PR, verify:
1. `dotnet build` succeeds with `0` errors and `0` warnings.
2. `dotnet test` passes all tests in:
   - `MiniTrade.Domain.Tests` (Money rounding, Tax Exclusive/Inclusive math, negative stock guards, BOM cycle checks).
   - `MiniTrade.Application.Tests` (Purchase weighted-avg cost, Assembly consumption & finished unit cost, Sale COGS, Credit/Debit ledger balance, FluentValidation rules).
   - `MiniTrade.Infrastructure.Tests` (SQLite ACID rollback on failure, Backup & Restore round-trip verification, QuestPDF invoice generation smoke tests in both `en` and `ar`).
   - Resource parity check confirming every English UI string key has an Arabic translation.
3. No Clean Architecture layer boundary violations were introduced.

---

## 5. Git Policies (Branching, Commits & Small PRs)

All work must follow strict Git hygiene so every branch, commit, and Pull Request stays **small, focused, and easy to review**.

### Branching Strategy
- **`main` is protected:** Always green (`dotnet build` and `dotnet test` passing). Never commit directly to `main`.
- **Short-lived, single-purpose branches:** Create one branch per task or slice using `<type>/<scope>-<short-slug>`:
  - `feat/<scope>-<slug>` (e.g., `feat/domain-core-entities`, `feat/pdf-sales-invoice`, `feat/backup-sqlite-restore`)
  - `fix/<scope>-<slug>` (e.g., `fix/costing-weighted-average-rounding`)
  - `refactor/<scope>-<slug>`
  - `docs/<slug>` | `test/<scope>-<slug>` | `chore/<slug>`
- **Keep branches after merge:** Do not delete merged branches automatically so history stays easy to trace.

### Keeping PRs Small & Slicing Features
- **Target Size:** Aim for **`<= 300` lines of handwritten code changed** per PR (excluding EF Core generated migrations and test fixtures).
- **Hard Split Rule:** If a PR exceeds **`~500` lines** or mixes unrelated concerns, split it into stacked or sequential PRs.
- **Slice Every Feature Cleanly:**
  1. **Slice 1 (`Domain` + `Application`):** Entities, value objects, ports, handlers, validators, and unit tests.
  2. **Slice 2 (`Infrastructure`):** EF Core configurations/migrations, repositories, PDF or Backup service, and integration tests.
  3. **Slice 3 (`App` / WPF UI):** ViewModels, XAML views, navigation wiring, and manual UI verification.
- **Strict `.gitignore`:** Never commit local databases (`*.db`, `*.db-wal`, `*.db-shm`, `*.bak`), exported invoice PDFs, `logs/`, `bin/`, `obj/`, or `.vs/`.

### Atomic Commit Standards (Conventional Commits)
- Format: `<type>(<scope>): <imperative summary>` (`<= 72` chars).
- **Types:** `feat`, `fix`, `refactor`, `test`, `docs`, `perf`, `chore`.
- **Scopes:** `domain`, `app`, `infra`, `ui`, `i18n`, `auth`, `inventory`, `assembly`, `purchases`, `sales`, `payments`, `reports`, `pdf`, `backup`.
- **Example:** `feat(assembly): compute finished unit cost from component averages`
- Every commit must compile cleanly (`dotnet build`) and represent one logical unit of change.

### Git Workflow & Pull Request Checklist
- Use standard `git` commands (`git status`, `git checkout -b`, `git commit`, `git push`). Do not rely on `gh` CLI if using manual GitHub UI.
- Workflow for each task:
  1. Ensure `main` is up to date and branch off `main` (`git checkout -b <type>/<scope>-<slug>`).
  2. Implement the single focused slice, run `dotnet build` and `dotnet test`, and commit atomically (referencing issue numbers if applicable, e.g., `Refs #1` / `Closes #1`).
  3. Push the branch (`git push -u origin <branch>`) and summarize the PR with:
     - **Summary (What & Why)**
     - **Linked Issue** (`Closes #<issue-number>` if applicable)
     - **Layers Touched** (`Domain` / `Application` / `Infrastructure` / `App`)
     - **Verification** (`dotnet build`, `dotnet test`, and UI check if WPF touched)

---

## 6. Build Roadmap & Feature Index

Detailed requirements, domain contracts, validation rules, PR slice breakdowns, and acceptance criteria live in `docs/features/`. Load only the spec relevant to your current task.

| #  | Feature                                                      | Phase | Spec File                                                                      |
| -- | ------------------------------------------------------------ | ----- | ------------------------------------------------------------------------------ |
| 01 | Foundation, Auth, Settings, Bilingual RTL & Local Diagnostics | 01    | [01-foundation-auth-settings.md](docs/features/01-foundation-auth-settings.md) |
| 02 | Safe SQLite Database Backup & Restore                        | 01    | [02-database-backup-restore.md](docs/features/02-database-backup-restore.md)   |
| 03 | Inventory Catalog, Multi-Categories & Multi-Types            | 02    | [03-inventory-categories-types.md](docs/features/03-inventory-categories-types.md) |
| 04 | Stores (Suppliers) & Clients (Customers)                     | 02    | [04-contacts-stores-clients.md](docs/features/04-contacts-stores-clients.md)   |
| 05 | Purchasing Operations (Stores, Credit/Debit & Costing)       | 03    | [05-purchasing-operations.md](docs/features/05-purchasing-operations.md)       |
| 06 | Light Manufacturing & Assembly (BOM & Ad-Hoc Builds)         | 03    | [06-manufacturing-assembly.md](docs/features/06-manufacturing-assembly.md)     |
| 07 | Sales Operations & Bilingual Printable PDF Invoices          | 04    | [07-sales-and-pdf-invoices.md](docs/features/07-sales-and-pdf-invoices.md)     |
| 08 | Store/Client Payments & Immutable Debit/Credit Ledger        | 04    | [08-payments-and-ledger.md](docs/features/08-payments-and-ledger.md)           |
| 09 | Financial Reports & Executive Dashboard                      | 05    | [09-financial-reports-dashboard.md](docs/features/09-financial-reports-dashboard.md) |
| 10 | Modern Windows 11 Fluent UI, Theming (Light/Dark/System) & Icons | 02 | [10-modern-fluent-ui-theming.md](docs/features/10-modern-fluent-ui-theming.md) |
