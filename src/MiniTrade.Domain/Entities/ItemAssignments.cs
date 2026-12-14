namespace MiniTrade.Domain.Entities;

public sealed class ItemCategory
{
    private ItemCategory()
    {
    }

    public ItemCategory(Guid itemId, Guid categoryId)
    {
        ItemId = itemId;
        CategoryId = categoryId;
    }

    public Guid ItemId { get; private set; }
    public Guid CategoryId { get; private set; }
    public Category? Category { get; private set; }
}

public sealed class ItemTypeAssignment
{
    private ItemTypeAssignment()
    {
    }

    public ItemTypeAssignment(Guid itemId, Guid itemTypeId)
    {
        ItemId = itemId;
        ItemTypeId = itemTypeId;
    }

    public Guid ItemId { get; private set; }
    public Guid ItemTypeId { get; private set; }
    public ItemType? ItemType { get; private set; }
}
