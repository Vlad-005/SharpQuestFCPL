using SharpQuest.Contracts;

namespace Capstone.Core.Models;

public interface IEquipmentStore
{
    IItem? EquippedIn(EquipmentSlot slot);

    bool IsEquipped(string itemId);

    bool Equip(string itemId);

    bool Unequip(EquipmentSlot slot);
}
