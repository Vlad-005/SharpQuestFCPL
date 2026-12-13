namespace Capstone.Core.Models;

public sealed class Armor(
    string id,
    string displayName,
    int requiredLevel = 0,
    EquipmentSlot equipmentSlot = EquipmentSlot.Body)
    : Item(id, displayName, ItemCategory.Armor, requiredLevel, ValidateSlot(equipmentSlot))
{
    public override string Describe() => $"Armor: {DisplayName}, requires level {RequiredLevel}.";

    private static EquipmentSlot ValidateSlot(EquipmentSlot slot)
        => slot is EquipmentSlot.Head or EquipmentSlot.Body or EquipmentSlot.Shield
            ? slot
            : throw new ArgumentOutOfRangeException(nameof(slot), "Armor can occupy the head, body, or shield slot.");
}