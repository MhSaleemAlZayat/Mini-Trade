# Feature 01 — Foundation, Authentication, Settings & Local Diagnostics

## 1. Goal & Scope
Establish the Clean Architecture `.NET 11` solution (`MiniTrade.Domain`, `MiniTrade.Application`, `MiniTrade.Infrastructure`, `MiniTrade.App`, and test projects), SQLite + EF Core persistence, username/password authentication, application settings (single currency, optional Tax/VAT defaults, Arabic RTL / English LTR UI switching), structured Serilog logging, and local health/metrics diagnostics.

---

## 2. User Workflows
1. **First-Run Bootstrap:** When zero users exist in SQLite, launch a "Create Admin Account" setup screen before any main module is accessible.
2. **Sign In / Sign Out:** User enters username and password; authenticated session stores `CurrentUser` (`Id`, `Username`, `Role`) and stamps `CreatedByUserId` on subsequent transactions.
3. **User Management (Admin):** Create additional users, reset passwords, or deactivate/reactivate user accounts.
4. **Settings:** Configure Business Profile (name, address, phone for PDF headers), Currency Code & Symbol (single currency), Optional Tax/VAT (`TaxEnabled`, `DefaultTaxRatePercent`), and `UiLanguage` (`en` / `ar`).
5. **Runtime Language & RTL Switching:** Switching `UiLanguage` immediately applies `CultureInfo` + `FlowDirection.RightToLeft` (`ar`) or `FlowDirection.LeftToRight` (`en`) without restarting.
6. **System Diagnostics:** View SQLite health (`PRAGMA integrity_check`), migration version, DB size, backup folder status, PDF font availability, and open `logs/`.

---

## 3. Domain & Application Contracts

### Entities & Enums (`MiniTrade.Domain`)
- `User`: `Id`, `Username`, `PasswordHash`, `Salt`, `Role` (`Admin` | `Staff`), `IsActive`, `CreatedAtUtc`
- `AppSettings`: `Id`, `BusinessName`, `Address`, `Phone`, `CurrencyCode`, `CurrencySymbol`, `TaxEnabled`, `DefaultTaxRatePercent`, `UiLanguage` (`En` | `Ar`), `AutoBackupOnExit`, `BackupFolderPath`, `LastBackupAtUtc`

### Use Cases (`MiniTrade.Application/Features/Auth` & `Settings`)
- `HasAnyUsersQuery` -> `bool`
- `CreateInitialAdminCommand(Username, Password, BusinessName, CurrencyCode, CurrencySymbol, UiLanguage)` -> `Result<UserDto>`
- `LoginCommand(Username, Password)` -> `Result<AuthSessionDto>`
- `ChangePasswordCommand(UserId, CurrentPassword, NewPassword)` -> `Result`
- `CreateUserCommand` / `ToggleUserActiveCommand` (Admin only)
- `GetAppSettingsQuery` / `UpdateAppSettingsCommand`
- `GetSystemHealthQuery` -> `SystemHealthDto` (via `IAppHealthService`)

### Validation Rules & Constraints
- `Username`: Required, trimmed, `3–32` chars, `[a-zA-Z0-9_.-]+`, unique (case-insensitive).
- `Password`: Minimum `8` characters. Hashed via salted PBKDF2-SHA256 (`>= 100,000` iterations) or Argon2id (`IPasswordHasher`). Never logged or returned in DTOs.
- `CurrencyCode` (`1–10` chars) and `CurrencySymbol` (`1–5` chars) required.
- `DefaultTaxRatePercent`: `0 <= rate <= 100`.
- Disabled users (`IsActive == false`) cannot log in. Cannot deactivate the last active `Admin`.

---

## 4. Infrastructure, Logging & Monitoring
- **EF Core + SQLite:** `AppDbContext` with automatic startup migration (`Database.MigrateAsync`) and WAL journal mode enabled.
- **Serilog:** Rolling local log files in `logs/minitrade-.log` (14-day retention); privacy-safe structured templates only.
- **Native Metrics (`Meter("MiniTrade.App")`):** `minitrade.auth.login_attempts` (`success` / `failure`), `minitrade.app.unhandled_exceptions`.
- **Health Checks (`SqliteHealthService`):** SQLite connection + `PRAGMA integrity_check`, pending migration status, backup directory writability, and Arabic/English PDF font verification.

---

## 5. Bilingual (Arabic RTL / English LTR) UI Requirements
- Provide complete `Strings.en.xaml` and `Strings.ar.xaml` keys for Login, Setup, Navigation Shell, User Management, Settings, and Diagnostics.
- Root `MainWindow` and `LoginWindow` bind `FlowDirection` dynamically via `ILocalizationService`.

---

## 6. PR Slice Breakdown
1. **Slice 1 (`Domain` + `Application`):** Solution scaffold, `.gitignore`, `Result<T>`, `Money`, `User`, `AppSettings`, auth/settings handlers, validators, and unit tests.
2. **Slice 2 (`Infrastructure`):** EF Core `AppDbContext`, initial migration, `Pbkdf2PasswordHasher`, `SqliteHealthService`, `AppMetrics`, and integration tests.
3. **Slice 3 (`App` / WPF):** `WPF-UI` shell, Serilog bootstrap, `ILocalizationService` (`en`/`ar` RTL), Login/First-Run Setup, Settings, and Diagnostics views.

---

## 7. Acceptance Criteria
- Fresh launch with no DB creates SQLite file, runs migrations, and opens First-Run Admin Setup.
- Invalid login fails cleanly with localized error and increments `minitrade.auth.login_attempts{outcome=failure}`.
- Switching language between English and Arabic flips `FlowDirection` and all visible labels immediately.
- `dotnet build` (`TreatWarningsAsErrors`) and `dotnet test` pass with 0 errors.
