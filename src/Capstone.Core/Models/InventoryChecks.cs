using SharpQuest.Contracts;

namespace Capstone.Core.Models;

public sealed class InventoryChecks
{
    [InventoryCheck]
    public void Adding_an_item_finds_it_by_id()
    {
        var store = new Inventory();
        var item = new Weapon("check-weapon", "Test Sword", 3);
        store.Add(item);
        if (store.FindById(item.Id) != item)
            throw new InvalidOperationException("The store did not return the added item.");
    }

    [InventoryCheck]
    public void Duplicate_ids_are_rejected()
    {
        var store = new Inventory();
        store.Add(new Weapon("check-duplicate", "First", 1));
        try
        {
            store.Add(new Armor("check-duplicate", "Second", 2));
            throw new InvalidOperationException("A duplicate Id was accepted.");
        }
        catch (ArgumentException)
        {
        }
    }

    [InventoryCheck]
    public void All_returns_a_snapshot()
    {
        var store = new Inventory();
        store.Add(new Consumable("check-snapshot", "Potion", 1));
        var snapshot = store.All();
        store.Add(new Armor("check-snapshot-2", "Shield", 2));
        if (snapshot.Count != 1)
            throw new InvalidOperationException("All() did not return a snapshot.");
    }
}
