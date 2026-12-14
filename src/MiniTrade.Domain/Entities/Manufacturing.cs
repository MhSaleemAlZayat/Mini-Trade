using MiniTrade.Domain.Common;
using MiniTrade.Domain.ValueObjects;

namespace MiniTrade.Domain.Entities;

/// <summary>
/// Reusable Bill of Materials (BOM) recipe defining components needed to manufacture a finished item.
/// </summary>
public sealed class BomRecipe : Entity<Guid>
{
    private readonly List<BomRecipeLine> _lines = [];

    private BomRecipe()
    {
    }

    private BomRecipe(
        Guid id,
        string name,
        string normalizedName,
        Guid outputItemId,
        decimal defaultOutputQuantity,
        Money defaultLaborCost,
        bool isActive,
        DateTimeOffset createdAtUtc,
        IEnumerable<BomRecipeLine> lines) : base(id)
    {
        Name = name;
        NormalizedName = normalizedName;
        OutputItemId = outputItemId;
        DefaultOutputQuantity = defaultOutputQuantity;
        DefaultLaborCost = defaultLaborCost;
        IsActive = isActive;
        CreatedAtUtc = createdAtUtc;
        _lines.AddRange(lines);
    }

    public string Name { get; private set; } = string.Empty;
    public string NormalizedName { get; private set; } = string.Empty;
    public Guid OutputItemId { get; private set; }
    public decimal DefaultOutputQuantity { get; private set; }
    public Money DefaultLaborCost { get; private set; }
    public bool IsActive { get; private set; }
    public DateTimeOffset CreatedAtUtc { get; private set; }

    public IReadOnlyCollection<BomRecipeLine> Lines => _lines.AsReadOnly();

    public static Result<BomRecipe> Create(
        string name,
        Guid outputItemId,
        decimal defaultOutputQuantity,
        Money defaultLaborCost,
        DateTimeOffset createdAtUtc,
        IReadOnlyList<BomLineDraft> draftLines)
    {
        var id = Guid.NewGuid();
        var validated = ValidateRecipe(id, name, outputItemId, defaultOutputQuantity, defaultLaborCost, draftLines);
        if (validated.IsFailure) return validated.Error;

        var v = validated.Value;
        return new BomRecipe(id, v.Name, v.NormalizedName, outputItemId, v.OutputQty, defaultLaborCost, true, createdAtUtc, v.Lines);
    }

    public Result Update(
        string name,
        Guid outputItemId,
        decimal defaultOutputQuantity,
        Money defaultLaborCost,
        IReadOnlyList<BomLineDraft> draftLines)
    {
        var validated = ValidateRecipe(Id, name, outputItemId, defaultOutputQuantity, defaultLaborCost, draftLines);
        if (validated.IsFailure) return validated.Error;

        var v = validated.Value;
        Name = v.Name;
        NormalizedName = v.NormalizedName;
        OutputItemId = outputItemId;
        DefaultOutputQuantity = v.OutputQty;
        DefaultLaborCost = defaultLaborCost;
        _lines.Clear();
        _lines.AddRange(v.Lines);
        return Result.Success();
    }

    public void SetActive(bool isActive) => IsActive = isActive;

    private static Result<(string Name, string NormalizedName, decimal OutputQty, List<BomRecipeLine> Lines)> ValidateRecipe(
        Guid recipeId,
        string name,
        Guid outputItemId,
        decimal outputQty,
        Money laborCost,
        IReadOnlyList<BomLineDraft> draftLines)
    {
        var trimmed = name.Trim();
        if (string.IsNullOrWhiteSpace(trimmed) || trimmed.Length > 120)
        {
            return Error.Validation("Assembly.RecipeNameInvalid", "Recipe name must be between 1 and 120 characters.");
        }

        if (outputQty <= 0m || laborCost.IsNegative)
        {
            return Error.Validation("Assembly.InvalidOutput", "Output quantity must be > 0 and labor cost >= 0.");
        }

        if (draftLines.Count == 0)
        {
            return Error.Validation("Assembly.ComponentsRequired", "At least one component is required.");
        }

        var lines = new List<BomRecipeLine>(draftLines.Count);
        foreach (var group in draftLines.GroupBy(l => l.ComponentItemId))
        {
            if (group.Key == outputItemId)
            {
                return Error.Validation("Assembly.SelfConsumptionNotAllowed", "An item cannot consume itself as a component.");
            }

            var totalQty = group.Sum(x => x.QuantityRequired);
            if (totalQty <= 0m)
            {
                return Error.Validation("Assembly.InvalidComponentQty", "Component quantity must be greater than zero.");
            }

            lines.Add(new BomRecipeLine(
                Guid.NewGuid(),
                recipeId,
                group.Key,
                Math.Round(totalQty, 4, MidpointRounding.AwayFromZero)));
        }

        return (trimmed, trimmed.ToUpperInvariant(), Math.Round(outputQty, 4, MidpointRounding.AwayFromZero), lines);
    }
}

public sealed record BomLineDraft(Guid ComponentItemId, decimal QuantityRequired);

public sealed class BomRecipeLine : Entity<Guid>
{
    private BomRecipeLine()
    {
    }

    internal BomRecipeLine(Guid id, Guid bomRecipeId, Guid componentItemId, decimal quantityRequired) : base(id)
    {
        BomRecipeId = bomRecipeId;
        ComponentItemId = componentItemId;
        QuantityRequired = quantityRequired;
    }

    public Guid BomRecipeId { get; private set; }
    public Guid ComponentItemId { get; private set; }
    public decimal QuantityRequired { get; private set; }
}

/// <summary>
/// Posted manufacturing/assembly order combining stocked components into finished goods.
/// </summary>
public sealed class ProductionOrder : Entity<Guid>
{
    private readonly List<ProductionConsumption> _consumptions = [];

    private ProductionOrder()
    {
    }

    private ProductionOrder(
        Guid id,
        string orderNumber,
        Guid? bomRecipeId,
        Guid outputItemId,
        decimal outputQuantity,
        Money componentsTotalCost,
        Money laborOrOverheadCost,
        Money totalCost,
        Money unitCost,
        DateTimeOffset producedAtUtc,
        string? notes,
        Guid createdByUserId,
        DateTimeOffset createdAtUtc,
        IEnumerable<ProductionConsumption> consumptions) : base(id)
    {
        OrderNumber = orderNumber;
        BomRecipeId = bomRecipeId;
        OutputItemId = outputItemId;
        OutputQuantity = outputQuantity;
        ComponentsTotalCost = componentsTotalCost;
        LaborOrOverheadCost = laborOrOverheadCost;
        TotalCost = totalCost;
        UnitCost = unitCost;
        ProducedAtUtc = producedAtUtc;
        Notes = notes;
        CreatedByUserId = createdByUserId;
        CreatedAtUtc = createdAtUtc;
        _consumptions.AddRange(consumptions);
    }

    public string OrderNumber { get; private set; } = string.Empty;
    public Guid? BomRecipeId { get; private set; }
    public Guid OutputItemId { get; private set; }
    public decimal OutputQuantity { get; private set; }
    public Money ComponentsTotalCost { get; private set; }
    public Money LaborOrOverheadCost { get; private set; }
    public Money TotalCost { get; private set; }
    public Money UnitCost { get; private set; }
    public DateTimeOffset ProducedAtUtc { get; private set; }
    public string? Notes { get; private set; }
    public Guid CreatedByUserId { get; private set; }
    public DateTimeOffset CreatedAtUtc { get; private set; }

    public IReadOnlyCollection<ProductionConsumption> Consumptions => _consumptions.AsReadOnly();

    public static Result<ProductionOrder> Create(
        string orderNumber,
        Guid? bomRecipeId,
        Guid outputItemId,
        decimal outputQuantity,
        Money laborOrOverheadCost,
        DateTimeOffset producedAtUtc,
        string? notes,
        Guid createdByUserId,
        DateTimeOffset createdAtUtc,
        IReadOnlyList<ConsumptionDraft> drafts)
    {
        if (string.IsNullOrWhiteSpace(orderNumber))
        {
            return Error.Validation("Assembly.OrderNumberRequired", "Production order number is required.");
        }

        if (outputQuantity <= 0m || laborOrOverheadCost.IsNegative)
        {
            return Error.Validation("Assembly.InvalidOutput", "Output quantity must be > 0 and labor cost >= 0.");
        }

        if (drafts.Count == 0)
        {
            return Error.Validation("Assembly.ComponentsRequired", "At least one component is required.");
        }

        var orderId = Guid.NewGuid();
        var consumptions = new List<ProductionConsumption>(drafts.Count);
        var componentsTotal = Money.Zero;

        foreach (var draft in drafts)
        {
            if (draft.ComponentItemId == outputItemId)
            {
                return Error.Validation("Assembly.SelfConsumptionNotAllowed", "An item cannot consume itself as a component.");
            }

            if (draft.QuantityUsed <= 0m || draft.UnitCostAtConsumption.IsNegative)
            {
                return Error.Validation("Assembly.InvalidComponentQty", "Component quantity must be > 0 and cost >= 0.");
            }

            var lineTotal = Money.FromDecimal(draft.QuantityUsed * draft.UnitCostAtConsumption.ToDecimal());
            consumptions.Add(new ProductionConsumption(
                Guid.NewGuid(),
                orderId,
                draft.ComponentItemId,
                Math.Round(draft.QuantityUsed, 4, MidpointRounding.AwayFromZero),
                draft.UnitCostAtConsumption,
                lineTotal));

            componentsTotal += lineTotal;
        }

        var roundedOutput = Math.Round(outputQuantity, 4, MidpointRounding.AwayFromZero);
        var totalCost = componentsTotal + laborOrOverheadCost;
        var unitCost = Money.FromDecimal(totalCost.ToDecimal() / roundedOutput);

        return new ProductionOrder(
            orderId,
            orderNumber.Trim(),
            bomRecipeId,
            outputItemId,
            roundedOutput,
            componentsTotal,
            laborOrOverheadCost,
            totalCost,
            unitCost,
            producedAtUtc,
            string.IsNullOrWhiteSpace(notes) ? null : notes.Trim(),
            createdByUserId,
            createdAtUtc,
            consumptions);
    }
}

public sealed record ConsumptionDraft(Guid ComponentItemId, decimal QuantityUsed, Money UnitCostAtConsumption);

public sealed class ProductionConsumption : Entity<Guid>
{
    private ProductionConsumption()
    {
    }

    internal ProductionConsumption(
        Guid id,
        Guid productionOrderId,
        Guid componentItemId,
        decimal quantityUsed,
        Money unitCostAtConsumption,
        Money lineTotalCost) : base(id)
    {
        ProductionOrderId = productionOrderId;
        ComponentItemId = componentItemId;
        QuantityUsed = quantityUsed;
        UnitCostAtConsumption = unitCostAtConsumption;
        LineTotalCost = lineTotalCost;
    }

    public Guid ProductionOrderId { get; private set; }
    public Guid ComponentItemId { get; private set; }
    public decimal QuantityUsed { get; private set; }
    public Money UnitCostAtConsumption { get; private set; }
    public Money LineTotalCost { get; private set; }
}
