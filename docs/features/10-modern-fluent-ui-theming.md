# Feature 10 — Modern Windows 11 Fluent UI, Theming (Light / Dark / System) & Iconography

## 1. Goal & Scope
Upgrade the WPF desktop presentation layer to look and feel like a native, modern **Windows 11 Fluent** application with full **Light**, **Dark**, and **System** (OS-synced) theming, crisp Fluent icons (`ui:SymbolIcon`) across navigation and actions, Mica window chrome (`ui:FluentWindow` + `ui:TitleBar`), and theme-aware surfaces/tables that mirror cleanly in both **English (LTR)** and **Arabic (RTL)**.

---

## 2. User Workflows
1. **System / Light / Dark Theme Switching:**
   - Default to **`System`** so the app automatically matches Windows 11 Light or Dark mode on launch and reacts when the OS theme changes.
   - Switch between **System**, **Light**, and **Dark** instantly from:
     - **Settings** (persisted to `AppSettings.ThemeMode` in SQLite), AND
     - **Quick Theme Icon Button** in the sidebar / login screen (`Desktop24` for System, `WeatherSunny24` for Light, `WeatherMoon24` for Dark).
2. **Modern Windows 11 Window Chrome & Cards:**
   - All top-level windows (`MainWindow`, `LoginWindow`, `SetupWindow`) use `ui:FluentWindow` with `WindowBackdropType="Mica"` and custom `ui:TitleBar` (matching active Light/Dark theme and RTL/LTR direction).
   - Structured card containers (`CardBackgroundFillColorDefaultBrush`, rounded corners, subtle 1px borders), clear typography hierarchy, and theme-aware `DataGrid` / `TabControl` / `PasswordBox` styling so there are zero low-contrast or jarring white panels in Dark mode.
3. **Fluent System Icons:**
   - Every sidebar navigation item, quick action, theme toggle, language switch, and page header uses consistent `WPF-UI` `SymbolRegular` icons (`Home24`, `Box24`, `Wrench24`, `Cart24`, `Receipt24`, `Wallet24`, `DataBarVertical24`, `People24`, `Settings24`, `HeartPulse24`, `SignOut24`, `LocalLanguage24`, etc.).

---

## 3. Domain, Application & Persistence Contracts
- **`MiniTrade.Domain`:**
  - `AppThemeMode` enum: `System = 0`, `Light = 1`, `Dark = 2`.
  - `AppSettings.ThemeMode` (defaults to `AppThemeMode.System`), updated via `AppSettings.Update(...)`.
- **`MiniTrade.Application`:**
  - `AppSettingsDto` and `UpdateAppSettingsCommand` include `AppThemeMode ThemeMode`.
- **`MiniTrade.Infrastructure`:**
  - `AppSettingsConfiguration` persists `ThemeMode` as string (`max 16`, default `"System"`).
  - EF Core migration `AddThemeMode` adds `ThemeMode` column to `app_settings` with default `'System'`.
- **`MiniTrade.App`:**
  - `IThemeService` / `ThemeService`: applies `ApplicationThemeManager.Apply(...)`, watches Windows OS theme changes via `SystemThemeWatcher` when in `AppThemeMode.System`, and exposes `CurrentTheme`, `CurrentIcon`, `SetTheme(AppThemeMode)`, and `CycleTheme()`.

---

## 4. Design & Accessibility Constraints
- **Zero Hardcoded Light/Dark Colors:** Always bind surfaces, borders, and text to Fluent theme brushes (`ApplicationBackgroundBrush`, `CardBackgroundFillColorDefaultBrush`, `ControlStrokeColorDefaultBrush`, `TextFillColorPrimaryBrush`, `TextFillColorSecondaryBrush`, `SystemFillColorCriticalBrush`).
- **Dark-Mode DataGrid Readability:** Style `DataGrid`, `DataGridColumnHeader`, `DataGridRow`, and `DataGridCell` using dynamic Fluent brushes so alternating rows, selections, headers, and text remain crisp in both Light and Dark modes.
- **RTL & LTR Mirroring:** Icons alongside labels and `ui:TitleBar` controls inherit `FlowDirection` cleanly in Arabic and English.

---

## 5. Acceptance Criteria
- Launching the app applies saved `AppSettings.ThemeMode` (defaulting to `System`).
- Cycling Light -> Dark -> System updates all open windows, cards, title bars, icons, and DataGrids immediately without restart.
- `Strings.en.xaml` and `Strings.ar.xaml` maintain 100% key parity for all theme labels.
- `dotnet test MiniTrade.slnx` passes with 0 warnings and 0 errors.
