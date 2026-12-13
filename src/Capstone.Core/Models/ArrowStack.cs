namespace Capstone.Core.Models;

public sealed class ArrowStack(string id, string displayName, int requiredLevel = 0)
    : Item(id, displayName, ItemCategory.Ammunition, requiredLevel, EquipmentSlot.Arrows)
{
    public override string Describe() => $"Arrows: {DisplayName}, requires level {RequiredLevel}.";
}
