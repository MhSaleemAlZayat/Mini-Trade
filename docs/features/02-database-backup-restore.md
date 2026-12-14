# Feature 02 — Safe SQLite Database Backup & Restore

## 1. Goal & Scope
Provide reliable, corruption-proof local backup and restore for the single-file SQLite database, ensuring committed and WAL-journaled transactions are safely captured and restores never leave the database half-written or inconsistent.

---

## 2. User Workflows
1. **Manual Backup:** In Settings -> Backup & Restore, click **Backup Now**, choose destination folder/filename (default `minitrade-backup-YYYYMMDD-HHmmss.db`), and receive confirmation + updated `LastBackupAtUtc`.
2. **Auto-Backup on Exit:** When `AppSettings.AutoBackupOnExit` is enabled and `BackupFolderPath` is configured, automatically write a clean backup on graceful application shutdown (pruning old auto-backups if retention is configured).
3. **Restore Database:** Select a `.db` backup file, review confirmation warning (explicitly noting current unsaved work/session will reload to Login), execute restore, and sign back in using credentials from the restored database.

---

## 3. Domain & Application Contracts

### Ports (`MiniTrade.Application/Abstractions/Backup`)
- `IDatabaseBackupService`:
  - `Task<Result<BackupResultDto>> CreateBackupAsync(string destinationPath, CancellationToken ct)`
  - `Task<Result<RestorePreviewDto>> ValidateBackupFileAsync(string sourcePath, CancellationToken ct)`
  - `Task<Result> RestoreDatabaseAsync(string sourcePath, CancellationToken ct)`

### Use Cases (`MiniTrade.Application/Features/Settings`)
- `BackupDatabaseCommand(string? CustomPath)` -> `Result<BackupResultDto>`
- `ValidateBackupQuery(string SourcePath)` -> `Result<RestorePreviewDto>`
- `RestoreDatabaseCommand(string SourcePath)` -> `Result`

### Validation & Safety Rules
- **No Raw File Copy:** Backups MUST use `SqliteConnection.BackupDatabase(...)` so WAL (`-wal`) changes are safely checkpointed into a standalone SQLite database file.
- **Restore Pre-Checks:**
  1. Source file must exist, be non-empty, and start with the 16-byte SQLite header (`SQLite format 3\0`).
  2. Open read-only and verify expected application schema (`__EFMigrationsHistory` / core tables present and compatible).
- **Pre-Restore Safety Snapshot:** Before overwriting the live DB, automatically create an internal safety backup (e.g., `pre-restore-YYYYMMDD-HHmmss.db`) in a recovery folder.
- **Connection Reset & Atomic Swap:** Dispose active EF Core `DbContext` scopes, call `SqliteConnection.ClearAllPools()`, remove stale `-wal` and `-shm` files, atomically replace the active `.db` file, run `Database.MigrateAsync` if restored file is from an older compatible version, and force navigation back to **Login**.

---

## 4. Logging & Metrics
- Emit `minitrade.backup.operations` counter (`operation`: `backup` | `restore`, `outcome`: `success` | `failure`).
- Log `Information` on backup/restore completion with file size and elapsed ms; log `Error` on failure (never silently ignore restore errors).

---

## 5. Bilingual (Arabic RTL / English LTR) UI Requirements
- Clear bilingual confirmation dialog before restore warning that the current database will be replaced (with safety copy created automatically).
- Localized status messages for missing folder permissions, corrupt SQLite file, or incompatible schema.

---

## 6. PR Slice Breakdown
1. **Slice 1 (`Application`):** `IDatabaseBackupService`, DTOs, commands/validators, and unit tests.
2. **Slice 2 (`Infrastructure`):** `SqliteBackupService` using `Microsoft.Data.Sqlite` online backup API + integration tests (create data -> backup -> mutate data -> restore -> verify original data intact, plus corrupt-file rejection test).
3. **Slice 3 (`App` / WPF):** Settings Backup & Restore UI, file picker dialogs, shutdown hook for `AutoBackupOnExit`, and session reset to Login on restore.

---

## 7. Acceptance Criteria
- Backup succeeds while the app is open with active data in WAL mode and produces a valid standalone `.db`.
- Restoring an invalid/non-SQLite file fails safely without modifying the active database.
- Restoring a valid backup restores historical records and resets the UI cleanly to the Login screen.
