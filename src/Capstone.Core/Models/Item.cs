using SharpQuest.Contracts;

namespace Capstone.Core.Models;

public abstract class Item : IItem
{
    protected Item(
        string id,
        string displayName,
        ItemCategory category,
        int requiredLevel = 0,
        EquipmentSlot? equipmentSlot = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(id);
        ArgumentException.ThrowIfNullOrWhiteSpace(displayName);
        if (!Enum.IsDefined(category))
            throw new ArgumentOutOfRangeException(nameof(category));
        ArgumentOutOfRangeException.ThrowIfNegative(requiredLevel);

        Id = id;
        DisplayName = displayName;
        Category = category;
        RequiredLevel = requiredLevel;
        Slot = equipmentSlot;
    }

    [Show("Id")]
    public string Id { get; }

    [Show("Name")]
    public string DisplayName { get; }

    [Show("Category")]
    public ItemCategory Category { get; }

    [Show("Required level")]
    public int RequiredLevel { get; }

    [Show("Equipment slot")]
    public EquipmentSlot? Slot { get; }

    public abstract string Describe();
}