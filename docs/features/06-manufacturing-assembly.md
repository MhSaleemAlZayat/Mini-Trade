# Feature 06 — Light Manufacturing & Assembly (BOM & Ad-Hoc Builds)

## 1. Goal & Scope
Enable combining stocked raw materials (e.g., *1 Lamp + 1 Battery + 2 Wood*) into finished products (e.g., *1 Vase*) via either saved **Bills of Materials (BOM Recipes)** or **Ad-hoc Production Orders**, automatically validating component stock, deducting consumed items, adding finished stock, calculating true manufactured unit cost, and posting ledger entries.

---

## 2. User Workflows
1. **Manage BOM Recipes:** Create reusable assembly templates (`OutputItem`, `DefaultOutputQuantity`, `DefaultLaborCost`, and `BomRecipeLines[]`).
2. **Build / Assemble Product:**
   - Pick a finished item (`CanManufacture == true`)—if a BOM recipe exists, pre-fill components scaled by the requested batch quantity; user can still adjust component quantities or add/remove components **ad-hoc** for that run.
   - Enter optional `LaborOrOverheadCost`.
   - Preview live component availability (highlighting any short stock) and projected **Unit Cost** before confirming.
3. **Post Production Order:** Inside one atomic transaction:
   - Deduct each component's `QuantityUsed` from `Items.QuantityOnHand`.
   - Calculate `TotalCost = Sum(ComponentQty * ComponentAvgCost) + LaborOrOverheadCost`.
   - Add `OutputQuantity` to the finished item's stock and blend `FinishedUnitCost = TotalCost / OutputQuantity` into its `AvgUnitCost`.
   - Write `ProductionOrder`, `ProductionConsumptions`, stock movements, and ledger entries.

---

## 3. Domain & Application Contracts

### Entities (`MiniTrade.Domain`)
- `BomRecipe`: `Id`, `Name`, `OutputItemId`, `DefaultOutputQuantity`, `DefaultLaborCost`, `IsActive`, `Lines[]`
- `BomRecipeLine`: `Id`, `BomRecipeId`, `ComponentItemId`, `QuantityRequired`
- `ProductionOrder`: `Id`, `OrderNumber` (`PRD-00001`), `BomRecipeId?`, `OutputItemId`, `OutputQuantity`, `ComponentsTotalCost`, `LaborOrOverheadCost`, `TotalCost`, `UnitCost`, `ProducedAtUtc`, `Notes?`, `CreatedByUserId`, `Consumptions[]`
- `ProductionConsumption`: `Id`, `ProductionOrderId`, `ComponentItemId`, `QuantityUsed`, `UnitCostAtConsumption`, `LineTotalCost`

### Use Cases (`MiniTrade.Application/Features/Manufacturing`)
- `CreateOrUpdateBomRecipeCommand`, `ListBomRecipesQuery`, `ArchiveBomRecipeCommand`
- `PreviewProductionOrderQuery(OutputItemId, OutputQuantity, LaborCost, Components[])` -> shows current stock vs required and estimated unit cost
- `ExecuteProductionOrderCommand(OutputItemId, OutputQuantity, LaborCost, BomRecipeId?, Notes?, Components[])` -> `Result<ProductionOrderDto>`
- `ListProductionOrdersQuery(FromDate?, ToDate?, OutputItemId?)`

### Validation & Accounting Rules
- `OutputItem` must be active and have `CanManufacture == true`; `OutputQuantity > 0`; `LaborOrOverheadCost >= 0`.
- Must have `>= 1` component line with `QuantityUsed > 0`; duplicate component IDs in one order should be merged or rejected cleanly.
- **No Circular Self-Consumption:** `OutputItemId` MUST NOT appear in `Components[]` (and BOM recipes must disallow direct self-reference).
- **Strict Stock Check:** Every component must satisfy `Item.QuantityOnHand >= QuantityUsed`; otherwise abort with `InsufficientStock` listing each short component and missing quantity.
- **Balanced Ledger Entries (`Debit == Credit`):**
  - Debit `Inventory` (Finished Good added = `TotalCost`)
  - Credit `Inventory` (Components consumed = `ComponentsTotalCost`) + Credit `LaborOverheadApplied` or `Cash` (if `LaborOrOverheadCost > 0`, mapped cleanly to configured manufacturing/expense offset account).

---

## 4. Logging & Metrics
- Record `minitrade.transactions.posted{type="assembly"}` and `minitrade.transactions.duration{type="assembly"}`.
- Log `Warning` on `InsufficientStock` attempts with `{OutputItemId}` and short component IDs.

---

## 5. PR Slice Breakdown
1. **Slice 1 (`Domain` + `Application`):** `BomRecipe`, `ProductionOrder`, costing/cycle/stock invariants, handlers, validators, and unit tests.
2. **Slice 2 (`Infrastructure`):** EF Core configurations, migration, atomic `ProductionOrder` persistence + SQLite rollback/costing integration tests.
3. **Slice 3 (`App` / WPF):** BOM Recipe manager + "Assemble / Build Product" screen with live stock & cost preview + Production History list.

---

## 6. Acceptance Criteria
- Building 2 Vases (each consuming 1 Lamp @ \$3 + 1 Battery @ \$1 + 2 Wood @ \$2 = \$8/vase) deducts 2 Lamps, 2 Batteries, 4 Wood, adds 2 Vases at \$8.00 `AvgUnitCost`.
- Attempting to build when any component is short fails cleanly with zero stock changes.
