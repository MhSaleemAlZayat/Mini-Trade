# Feature 03 — Inventory Catalog, Multi-Categories & Multi-Types

## 1. Goal & Scope
Build the unified **Items** catalog where every product or material (whether purchased raw like *Lamp*, *Battery*, *Wood*, assembled like *Vase*, or sold *as-is*) is tracked with exact stock quantities, weighted-average unit cost, reorder thresholds, and **many-to-many user-defined Categories and Types** that can be managed separately or created and assigned on the fly.

---

## 2. User Workflows
1. **View & Filter Inventory:** Browse items with `SKU`, `Name`, `Unit`, `Categories`, `Types`, `Qty On Hand`, `Avg Unit Cost`, `Default Sale Price`, and low-stock badge (`Qty <= ReorderLevel`). Filter by text search, low-stock toggle, capability flags (`CanPurchase`, `CanManufacture`, `CanSell`), and **multiple Categories / multiple Types**.
2. **Create / Edit Product (Item):** Enter product details and assign zero, one, or multiple Categories and Types using multi-select chips/pickers.
3. **Create Categories & Types On the Fly:** Directly inside the Create/Edit Product form, type a new Category or Type name and click `+ Add` (or press Enter) to create it immediately and check/assign it to the product without leaving the form.
4. **Manage Categories & Types Separately:** Open dedicated **Categories** and **Item Types** management tabs/dialogs to create, rename, describe, or archive (`IsActive = false`) tags independently.
5. **Stock Movement History:** Inspect an item's chronological stock ledger (Purchases, Assembly consumptions, Assembly outputs, Sales, Manual adjustments).

---

## 3. Domain & Application Contracts

### Entities (`MiniTrade.Domain`)
- `Item`: `Id`, `Sku`, `Name`, `Unit`, `Description?`, `CanPurchase`, `CanManufacture`, `CanSell`, `QuantityOnHand` (`decimal`), `AvgUnitCost` (`Money`), `DefaultSalePrice` (`Money`), `ReorderLevel` (`decimal`), `IsActive`
- `Category`: `Id`, `Name`, `Description?`, `IsActive`, `CreatedAtUtc`
- `ItemType`: `Id`, `Name`, `Description?`, `IsActive`, `CreatedAtUtc`
- `ItemCategory` (join): `ItemId`, `CategoryId`
- `ItemTypeAssignment` (join): `ItemId`, `ItemTypeId`
- `StockMovement` (audit view/table): `Id`, `ItemId`, `MovementType`, `QuantityDelta`, `BalanceAfter`, `UnitCost`, `ReferenceType`, `ReferenceId`, `OccurredAtUtc`, `CreatedByUserId`

### Use Cases (`MiniTrade.Application/Features/Items`)
- Items: `CreateItemCommand`, `UpdateItemCommand`, `ArchiveItemCommand`, `ListItemsQuery` (supports `CategoryIds[]`, `ItemTypeIds[]`, `Search`, `LowStockOnly`), `GetItemDetailQuery`, `GetItemStockMovementsQuery`
- Categories: `CreateCategoryCommand` (and `GetOrCreateCategoryByNameCommand` for on-the-fly assignment), `UpdateCategoryCommand`, `ArchiveCategoryCommand`, `DeleteCategoryCommand`, `ListCategoriesQuery`
- Item Types: `CreateItemTypeCommand` (and `GetOrCreateItemTypeByNameCommand`), `UpdateItemTypeCommand`, `ArchiveItemTypeCommand`, `DeleteItemTypeCommand`, `ListItemTypesQuery`

### Validation Rules & Constraints
- `Item.Name`: Required (`1–120` chars). `Sku`: Required (`1–40` chars), unique (case-insensitive). `Unit`: Required (`1–20` chars).
- `QuantityOnHand`, `AvgUnitCost`, `DefaultSalePrice`, `ReorderLevel` MUST be `>= 0`.
- At least one capability (`CanPurchase`, `CanManufacture`, or `CanSell`) must be `true`.
- **No Negative Stock:** Direct stock modifications or future transactions cannot reduce `QuantityOnHand < 0`.
- **Categories & Types:**
  - `Name`: Required, trimmed, `1–80` chars, unique (case-insensitive).
  - Standalone `CreateCategory` / `CreateItemType` rejects duplicate names; on-the-fly creation from the Product form reuses an existing active match (and reactivates or warns cleanly if archived).
  - Hard deletion of a Category or ItemType is blocked if assigned to any `Item` (user can archive `IsActive = false` or unassign first).
  - Cannot delete an `Item` with existing purchases, sales, BOMs, or production history (archive via `IsActive = false`).

---

## 4. Bilingual (Arabic RTL / English LTR) UI Requirements
- Localized labels, unit examples, low-stock badges, and multi-select chip wrap panels that flow cleanly right-to-left in Arabic and left-to-right in English.
- SKU and numeric columns remain clean and legible in both directions.

---

## 5. PR Slice Breakdown
1. **Slice 1 (`Domain` + `Application`):** `Item`, `Category`, `ItemType`, join entities, use-case handlers, validators, and unit tests (uniqueness, on-the-fly reuse, delete guards).
2. **Slice 2 (`Infrastructure`):** EF Core configurations (composite keys `(ItemId, CategoryId)` & `(ItemId, ItemTypeId)`), migration, repositories with multi-tag filtering, and SQLite integration tests.
3. **Slice 3 (`App` / WPF):** Inventory list with multi-category/type filter bar, Create/Edit Product form with inline `+ Add Category` / `+ Add Type` controls, and standalone Category/Type management view.

---

## 6. Acceptance Criteria
- User can create Categories and Item Types in standalone management AND directly inside the Add/Edit Product dialog.
- A single product can hold multiple Categories and multiple Types simultaneously and appears when filtering by any of its assigned Categories or Types.
- Duplicate Category/Type names (differing only by case/whitespace) are handled cleanly without DB errors.
