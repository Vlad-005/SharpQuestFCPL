namespace Capstone.Core.Models;

public sealed class Weapon(
    string id,
    string displayName,
    int requiredLevel = 0,
    EquipmentSlot equipmentSlot = EquipmentSlot.MainHand)
    : Item(id, displayName, ItemCategory.Weapon, requiredLevel, ValidateSlot(equipmentSlot))
{
    public override string Describe() => $"Weapon: {DisplayName}, requires level {RequiredLevel}.";

    private static EquipmentSlot ValidateSlot(EquipmentSlot slot)
        => slot is EquipmentSlot.MainHand or EquipmentSlot.Ranged
            ? slot
            : throw new ArgumentOutOfRangeException(nameof(slot), "Weapons can occupy the main-hand or ranged slot.");
}