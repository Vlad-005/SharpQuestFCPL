using Capstone.Core.Models;
using Capstone.Core.Wiring;

namespace Capstone.Tests;

public sealed class EquipmentStoreTests
{
    [Fact]
    public void Armor_and_weapons_reject_slots_for_the_wrong_item_type()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            new Armor("wrong-armor", "Helmet", equipmentSlot: EquipmentSlot.MainHand));
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            new Weapon("wrong-weapon", "Sword", equipmentSlot: EquipmentSlot.Head));

        Assert.Equal(EquipmentSlot.Head,
            new Armor("head", "Helmet", equipmentSlot: EquipmentSlot.Head).Slot);
        Assert.Equal(EquipmentSlot.Ranged,
            new Weapon("bow", "Bow", equipmentSlot: EquipmentSlot.Ranged).Slot);
        Assert.Equal(EquipmentSlot.Arrows, new ArrowStack("arrows", "Arrows").Slot);
        Assert.Null(new Consumable("potion", "Potion").Slot);
    }

    [Fact]
    public void Mapper_preserves_equipment_slot_and_ammunition_kind()
    {
        var mapper = new InventoryMapper();
        var gear = new Item[]
        {
            new Armor("head", "Helmet", equipmentSlot: EquipmentSlot.Head),
            new Armor("shield", "Shield", equipmentSlot: EquipmentSlot.Shield),
            new Weapon("bow", "Bow", equipmentSlot: EquipmentSlot.Ranged),
            new ArrowStack("arrows", "Arrows")
        };

        foreach (var item in gear)
        {
            var restored = mapper.FromJson(mapper.ToJson(item));
            Assert.NotNull(restored);
            Assert.Equal(item.GetType(), restored!.GetType());
            Assert.Equal(item.Slot, Assert.IsAssignableFrom<Item>(restored).Slot);
        }
    }

    [Fact]
    public void Equipped_items_persist_and_replacing_a_slot_unequips_the_previous_item()
    {
        var path = Path.Combine(
            Path.GetTempPath(), "capstone-equipment-tests", Guid.NewGuid().ToString("N"), "inventory.db");
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            var firstHelmet = new Armor("helmet-1", "Cloth Hood", equipmentSlot: EquipmentSlot.Head);
            var secondHelmet = new Armor("helmet-2", "Iron Helm", equipmentSlot: EquipmentSlot.Head);
            using (var database = new InventoryDatabase(path))
            {
                database.AddGroup("Inventory");
                database.AddGroup("Chest");
                database.Add(firstHelmet);
                database.Add(secondHelmet);
                database.Add(new ArrowStack("arrows", "Arrows"));
                database.Add(new Consumable("potion", "Potion"));
                database.Assign(firstHelmet.Id, "Inventory");
                database.Assign(secondHelmet.Id, "Inventory");
                database.Assign("arrows", "Inventory");
                database.Assign("potion", "Inventory");

                var equipment = Assert.IsAssignableFrom<IEquipmentStore>(database);
                Assert.True(equipment.Equip(firstHelmet.Id));
                Assert.True(equipment.Equip(secondHelmet.Id));
                Assert.False(equipment.IsEquipped(firstHelmet.Id));
                Assert.True(equipment.IsEquipped(secondHelmet.Id));
                Assert.True(equipment.Equip("arrows"));
                Assert.Throws<ArgumentException>(() => equipment.Equip("potion"));
            }

            using var reopened = new InventoryDatabase(path);
            var restoredEquipment = Assert.IsAssignableFrom<IEquipmentStore>(reopened);
            var equipped = Assert.IsType<Armor>(restoredEquipment.EquippedIn(EquipmentSlot.Head));
            Assert.Equal(secondHelmet.Id, equipped.Id);
            Assert.Equal(EquipmentSlot.Head, equipped.Slot);
            Assert.IsType<ArrowStack>(restoredEquipment.EquippedIn(EquipmentSlot.Arrows));
            Assert.True(restoredEquipment.Unequip(EquipmentSlot.Head));
            Assert.Null(restoredEquipment.EquippedIn(EquipmentSlot.Head));
        }
        finally
        {
            var directory = Path.GetDirectoryName(path);
            if (directory is not null && Directory.Exists(directory))
                Directory.Delete(directory, recursive: true);
        }
    }
}
