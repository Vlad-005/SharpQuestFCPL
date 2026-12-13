using Microsoft.EntityFrameworkCore;
using SharpQuest.Contracts;

namespace Capstone.Core.Models;

public sealed class InventoryDatabase : IItemDatabase, IInventory, IEquipmentStore
{
    private readonly InventoryDbContext _context;

    public InventoryDatabase(string path)
    {
        var options = new DbContextOptionsBuilder<InventoryDbContext>()
            .UseSqlite($"Data Source={path}")
            .Options;
        _context = new InventoryDbContext(options);
        _context.Database.Migrate();
    }

    public int Count => _context.Items.Count();

    public IReadOnlyList<InventoryStack> Stacks
        => _context.Items
            .OrderBy(e => e.StoreOrder)
            .AsEnumerable()
            .Select(e => new InventoryStack(FromEntity(e), e.Quantity))
            .ToArray();

    public void Add(IItem item)
    {
        ArgumentNullException.ThrowIfNull(item);
        if (_context.Items.Any(e => e.Id == item.Id))
            throw new ArgumentException($"An item with Id '{item.Id}' is already in the database.", nameof(item));

        var inventoryItem = item as Item
            ?? throw new ArgumentException("The item must be an inventory item.", nameof(item));
        _context.Items.Add(CreateEntity(inventoryItem, 1));
        _context.SaveChanges();
    }

    public void AddToStack(Item item, int quantity = 1)
    {
        ArgumentNullException.ThrowIfNull(item);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(quantity);

        var existing = _context.Items.Where(e => e.Id == item.Id).FirstOrDefault();
        if (existing is null)
        {
            _context.Items.Add(CreateEntity(item, quantity));
        }
        else
        {
            if (existing.DisplayName != item.DisplayName ||
                existing.Category != item.Category ||
                existing.RequiredLevel != item.RequiredLevel ||
                existing.EquipmentSlot != item.Slot)
            {
                throw new ArgumentException("An item with the same Id but different item data is already in the inventory.",
                    nameof(item));
            }

            existing.Quantity = checked(existing.Quantity + quantity);
        }

        _context.SaveChanges();
    }

    public bool RemoveFromStack(string itemId, int quantity = 1)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(quantity);

        var existing = _context.Items.Where(e => e.Id == itemId).FirstOrDefault();
        if (existing is null || existing.Quantity < quantity)
            return false;

        if (existing.Quantity == quantity)
            _context.Items.Remove(existing);
        else
            existing.Quantity -= quantity;

        _context.SaveChanges();
        return true;
    }

    public IItem? FindById(string id)
    {
        var entity = _context.Items
            .Where(e => e.Id == id)
            .FirstOrDefault();
        return entity is null ? null : FromEntity(entity);
    }

    public IReadOnlyList<IItem> All()
        => _context.Items
            .OrderBy(e => e.StoreOrder)
            .AsEnumerable()
            .Select(FromEntity)
            .ToArray();

    public bool Remove(string id)
    {
        var entity = _context.Items
            .Where(e => e.Id == id)
            .FirstOrDefault();
        if (entity is null)
            return false;

        _context.Items.Remove(entity);
        _context.SaveChanges();
        return true;
    }

    public IItem? EquippedIn(EquipmentSlot slot)
    {
        var entity = _context.Items
            .Where(item => item.IsEquipped && item.EquipmentSlot == slot)
            .FirstOrDefault();
        return entity is null ? null : FromEntity(entity);
    }

    public bool IsEquipped(string itemId)
        => _context.Items.Any(item => item.Id == itemId && item.IsEquipped);

    public bool Equip(string itemId)
    {
        var entity = _context.Items.Where(item => item.Id == itemId).FirstOrDefault();
        if (entity is null)
            return false;
        if (entity.EquipmentSlot is not { } slot)
            throw new ArgumentException("This item does not fit an equipment slot.", nameof(itemId));
        if (entity.GroupId is null ||
            _context.Groups.Where(group => group.Id == entity.GroupId)
                .Select(group => group.Name)
                .FirstOrDefault() != "Inventory")
        {
            throw new ArgumentException("Only items in the player inventory can be equipped.", nameof(itemId));
        }

        var currentlyEquipped = _context.Items
            .Where(item => item.IsEquipped && item.EquipmentSlot == slot)
            .FirstOrDefault();
        if (currentlyEquipped?.Id == entity.Id)
            return true;

        using var transaction = _context.Database.BeginTransaction();
        if (currentlyEquipped is not null)
        {
            currentlyEquipped.IsEquipped = false;
            _context.SaveChanges();
        }

        entity.IsEquipped = true;
        _context.SaveChanges();
        transaction.Commit();
        return true;
    }

    public bool Unequip(EquipmentSlot slot)
    {
        var entity = _context.Items
            .Where(item => item.IsEquipped && item.EquipmentSlot == slot)
            .FirstOrDefault();
        if (entity is null)
            return false;

        entity.IsEquipped = false;
        _context.SaveChanges();
        return true;
    }

    public IReadOnlyList<string> Groups()
        => _context.Groups
            .OrderBy(g => g.CreationOrder)
            .Select(g => g.Name)
            .ToList();

    public void AddGroup(string name)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new ArgumentException("A group name cannot be blank.", nameof(name));
        if (_context.Groups.Where(g => g.Name == name).Any())
            throw new ArgumentException($"A group named '{name}' already exists.", nameof(name));

        var nextOrder = _context.Groups.Any()
            ? _context.Groups.Max(g => g.CreationOrder) + 1
            : 0;
        _context.Groups.Add(new InventoryGroupEntity { Name = name, CreationOrder = nextOrder });
        _context.SaveChanges();
    }

    public bool RemoveGroup(string name)
    {
        var group = _context.Groups
            .Where(g => g.Name == name)
            .FirstOrDefault();
        if (group is null)
            return false;

        foreach (var item in _context.Items.Where(e => e.GroupId == group.Id))
            item.GroupId = null;
        _context.Groups.Remove(group);
        _context.SaveChanges();
        return true;
    }

    public void Assign(string itemId, string group)
    {
        var entity = _context.Items.Where(e => e.Id == itemId).FirstOrDefault();
        if (entity is null)
            throw new ArgumentException("No item has that Id.", nameof(itemId));

        var parent = _context.Groups.Where(g => g.Name == group).FirstOrDefault();
        if (parent is null)
            throw new ArgumentException("No group has that name.", nameof(group));

        entity.GroupId = parent.Id;
        if (parent.Name != "Inventory")
            entity.IsEquipped = false;
        _context.SaveChanges();
    }

    public string? GroupOf(string itemId)
        => _context.Items
            .Where(e => e.Id == itemId)
            .Select(e => e.Group == null ? null : e.Group.Name)
            .FirstOrDefault();

    public IReadOnlyList<IItem> ItemsIn(string group)
    {
        var parent = _context.Groups.Where(g => g.Name == group).FirstOrDefault();
        if (parent is null)
            return [];

        return _context.Items
            .Where(e => e.GroupId == parent.Id)
            .OrderBy(e => e.StoreOrder)
            .AsEnumerable()
            .Select(FromEntity)
            .ToArray();
    }

    private static IItem FromEntity(InventoryItemEntity entity)
        => entity.Category switch
        {
            ItemCategory.Weapon => new Weapon(entity.Id, entity.DisplayName, entity.RequiredLevel,
                entity.EquipmentSlot ?? EquipmentSlot.MainHand),
            ItemCategory.Armor => new Armor(entity.Id, entity.DisplayName, entity.RequiredLevel,
                entity.EquipmentSlot ?? EquipmentSlot.Body),
            ItemCategory.Consumable => new Consumable(entity.Id, entity.DisplayName, entity.RequiredLevel),
            ItemCategory.Ammunition => new ArrowStack(entity.Id, entity.DisplayName, entity.RequiredLevel),
            _ => throw new InvalidDataException("The database contains an unknown item category.")
        };

    private InventoryItemEntity CreateEntity(Item item, int quantity)
    {
        var nextOrder = _context.Items.Any()
            ? _context.Items.Max(e => e.StoreOrder) + 1
            : 0;
        return new InventoryItemEntity
        {
            Id = item.Id,
            DisplayName = item.DisplayName,
            Category = item.Category,
            EquipmentSlot = item.Slot,
            RequiredLevel = item.RequiredLevel,
            Quantity = quantity,
            StoreOrder = nextOrder
        };
    }

    public void Dispose() => _context.Dispose();
}
