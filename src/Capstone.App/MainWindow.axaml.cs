using Avalonia.Controls;
using Avalonia.Interactivity;
using Capstone.Core.Models;
using Capstone.Core.Wiring;
using SharpQuest.Contracts;

namespace Capstone.App;

public sealed partial class MainWindow : Window
{
    private const string InventoryGroup = "Inventory";
    private const string ChestGroup = "Chest";

    private readonly InventoryDatabase _inventory;
    private readonly Lab12Wiring _details = new();

    public MainWindow()
    {
        InitializeComponent();

        var dataDirectory = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "SharpQuestFCPL");
        Directory.CreateDirectory(dataDirectory);
        _inventory = new InventoryDatabase(Path.Combine(dataDirectory, "inventory.db"));

        EnsureGroup(InventoryGroup);
        EnsureGroup(ChestGroup);
        NormalizeGroups();

        if (_inventory.Count == 0)
            AddStartingStack(new Consumable("potion-1", "Healing Potion", 1), 3);
        EnsureEquipmentStarter(new Weapon("sword-1", "Iron Sword", 3));
        EnsureEquipmentStarter(new Armor("head-1", "Leather Cap", 1, EquipmentSlot.Head));
        EnsureEquipmentStarter(new Armor("armor-1", "Leather Armor", 2));
        EnsureEquipmentStarter(new Armor("shield-1", "Wooden Shield", 1, EquipmentSlot.Shield));
        EnsureEquipmentStarter(new Weapon("bow-1", "Hunting Bow", 2, EquipmentSlot.Ranged));
        EnsureEquipmentStarter(new ArrowStack("arrows-1", "Wooden Arrows"), 20);

        SetCategoryOptions(InventoryCategoryFilter);
        SetCategoryOptions(ChestCategoryFilter);
        SetCategoryOptions(TransferInventoryCategoryFilter);
        RefreshLists();

        Closed += (_, _) => _inventory.Dispose();
        InventorySearchBox.TextChanged += (_, _) => RefreshLists();
        InventoryCategoryFilter.SelectionChanged += (_, _) => RefreshLists();
        ChestSearchBox.TextChanged += (_, _) => RefreshLists();
        ChestCategoryFilter.SelectionChanged += (_, _) => RefreshLists();
        TransferInventorySearchBox.TextChanged += (_, _) => RefreshLists();
        TransferInventoryCategoryFilter.SelectionChanged += (_, _) => RefreshLists();

        InventoryList.SelectionChanged += (_, _) => RefreshDetails(InventoryList, InventoryDetailsText);
        ChestItemsList.SelectionChanged += (_, _) => RefreshDetails(ChestItemsList, ChestDetailsText);
        TransferInventoryList.SelectionChanged += (_, _) =>
            RefreshDetails(TransferInventoryList, TransferInventoryDetailsText);

        WithdrawButton.Click += WithdrawClicked;
        DepositButton.Click += DepositClicked;
        EquipSelectedButton.Click += EquipSelectedClicked;
        HeadSlotButton.Click += (_, _) => UnequipSlot(EquipmentSlot.Head);
        BodySlotButton.Click += (_, _) => UnequipSlot(EquipmentSlot.Body);
        ShieldSlotButton.Click += (_, _) => UnequipSlot(EquipmentSlot.Shield);
        MainHandSlotButton.Click += (_, _) => UnequipSlot(EquipmentSlot.MainHand);
        RangedSlotButton.Click += (_, _) => UnequipSlot(EquipmentSlot.Ranged);
        ArrowsSlotButton.Click += (_, _) => UnequipSlot(EquipmentSlot.Arrows);
        InventoryButton.Click += (_, _) =>
        {
            var visible = !InventoryPanel.IsVisible;
            InventoryPanel.IsVisible = visible;
            CharacterPanel.IsVisible = visible;
            ChestPanel.IsVisible = false;
        };
        ChestButton.Click += (_, _) =>
        {
            InventoryPanel.IsVisible = false;
            CharacterPanel.IsVisible = false;
            ChestPanel.IsVisible = !ChestPanel.IsVisible;
        };
        CloseInventoryButton.Click += (_, _) => InventoryPanel.IsVisible = false;
    }

    private void EnsureGroup(string name)
    {
        if (!_inventory.Groups().Contains(name, StringComparer.Ordinal))
            _inventory.AddGroup(name);
    }

    private void NormalizeGroups()
    {
        var allowed = new HashSet<string>([InventoryGroup, ChestGroup], StringComparer.Ordinal);
        foreach (var item in _inventory.All())
        {
            var group = _inventory.GroupOf(item.Id);
            if (group is null || !allowed.Contains(group))
                _inventory.Assign(item.Id, InventoryGroup);
        }

        foreach (var group in _inventory.Groups().Where(group => !allowed.Contains(group)))
            _inventory.RemoveGroup(group);
    }

    private void AddStartingStack(Item item, int quantity = 1)
    {
        _inventory.AddToStack(item, quantity);
        _inventory.Assign(item.Id, InventoryGroup);
    }

    private void EnsureEquipmentStarter(Item item, int quantity = 1)
    {
        var hasItemForSlot = _inventory.Stacks.Any(stack =>
            _inventory.GroupOf(stack.Item.Id) == InventoryGroup &&
            stack.Item is Item inventoryItem &&
            inventoryItem.Slot == item.Slot);
        if (hasItemForSlot || _inventory.FindById(item.Id) is not null)
            return;

        AddStartingStack(item, quantity);
    }

    private static void SetCategoryOptions(ComboBox comboBox)
    {
        comboBox.ItemsSource = new[] { "All categories" }
            .Concat(Enum.GetNames<ItemCategory>())
            .ToArray();
        comboBox.SelectedIndex = 0;
    }

    private void WithdrawClicked(object? sender, RoutedEventArgs e)
    {
        if (ChestItemsList.SelectedItem is not StorageEntry entry)
            return;

        _inventory.Assign(entry.Item.Id, InventoryGroup);
        RefreshLists();
    }

    private void DepositClicked(object? sender, RoutedEventArgs e)
    {
        if (TransferInventoryList.SelectedItem is not InventoryEntry entry)
            return;

        _inventory.Assign(entry.Item.Id, ChestGroup);
        RefreshLists();
    }

    private void EquipSelectedClicked(object? sender, RoutedEventArgs e)
    {
        if (InventoryList.SelectedItem is not InventoryEntry entry)
            return;

        if (entry.Item is not Item { Slot: not null })
        {
            InventoryStatusText.Text = "This item has no equipment slot.";
            return;
        }

        if (!_inventory.Equip(entry.Item.Id))
        {
            InventoryStatusText.Text = "That item is no longer in the inventory.";
            return;
        }

        InventoryStatusText.Text = $"Equipped {entry.Item.DisplayName}.";
        RefreshLists();
    }

    private void UnequipSlot(EquipmentSlot slot)
    {
        if (_inventory.Unequip(slot))
            RefreshLists();
    }

    private void RefreshLists()
    {
        InventoryList.ItemsSource = FilteredStacks(
                InventoryGroup,
                InventorySearchBox.Text,
                InventoryCategoryFilter.SelectedItem as string)
            .Select(stack => new InventoryEntry(stack.Item, stack.Quantity))
            .ToArray();

        ChestItemsList.ItemsSource = FilteredStacks(
                ChestGroup,
                ChestSearchBox.Text,
                ChestCategoryFilter.SelectedItem as string)
            .Select(stack => new StorageEntry(stack.Item, stack.Quantity))
            .ToArray();

        TransferInventoryList.ItemsSource = FilteredStacks(
                InventoryGroup,
                TransferInventorySearchBox.Text,
                TransferInventoryCategoryFilter.SelectedItem as string)
            .Select(stack => new InventoryEntry(stack.Item, stack.Quantity))
            .ToArray();

        RefreshDetails(InventoryList, InventoryDetailsText);
        RefreshDetails(ChestItemsList, ChestDetailsText);
        RefreshDetails(TransferInventoryList, TransferInventoryDetailsText);
        RefreshChestCount();
        RefreshEquipmentSlots();
    }

    private IReadOnlyList<InventoryStack> FilteredStacks(string group, string? query, string? selectedCategory)
    {
        var category = Enum.TryParse<ItemCategory>(selectedCategory, out var parsedCategory)
            ? parsedCategory
            : (ItemCategory?)null;

        return InventoryFilter.Apply(_inventory.Stacks, query ?? "", category)
            .Where(stack => _inventory.GroupOf(stack.Item.Id) == group)
            .Where(stack => group != InventoryGroup || !_inventory.IsEquipped(stack.Item.Id))
            .ToArray();
    }

    private void RefreshDetails(ListBox list, TextBlock target)
    {
        if (list.SelectedItem is not InventoryEntry and not StorageEntry)
        {
            target.Text = "Select an item to see its details.";
            return;
        }

        var item = list.SelectedItem is InventoryEntry inventoryEntry
            ? inventoryEntry.Item
            : ((StorageEntry)list.SelectedItem).Item;
        var quantity = list.SelectedItem is InventoryEntry inventoryStack
            ? inventoryStack.Quantity
            : ((StorageEntry)list.SelectedItem).Quantity;
        var details = _details.Describe(item)
            .Select(row => $"{row.Label}: {row.Value}")
            .ToList();
        details.Add($"Quantity: {quantity}");
        target.Text = string.Join("  |  ", details);
    }

    private void RefreshChestCount()
    {
        var quantity = _inventory.Stacks
            .Where(stack => _inventory.GroupOf(stack.Item.Id) == ChestGroup)
            .Sum(stack => stack.Quantity);
        ChestCountText.Text = quantity == 0
            ? "Chest is empty"
            : $"{quantity} item{(quantity == 1 ? "" : "s")} stored";
    }

    private void RefreshEquipmentSlots()
    {
        SetEquipmentSlot(HeadSlotButton, HeadSlotImage, HeadSlotText, EquipmentSlot.Head, "HEAD");
        SetEquipmentSlot(BodySlotButton, BodySlotImage, BodySlotText, EquipmentSlot.Body, "BODY");
        SetEquipmentSlot(ShieldSlotButton, ShieldSlotImage, ShieldSlotText, EquipmentSlot.Shield,
            "SHIELD - LEFT HAND");
        SetEquipmentSlot(MainHandSlotButton, MainHandSlotImage, MainHandSlotText, EquipmentSlot.MainHand,
            "MAIN WEAPON - RIGHT HAND");
        SetEquipmentSlot(RangedSlotButton, RangedSlotImage, RangedSlotText, EquipmentSlot.Ranged, "RANGED");
        SetEquipmentSlot(ArrowsSlotButton, ArrowsSlotImage, ArrowsSlotText, EquipmentSlot.Arrows, "ARROWS");
    }

    private void SetEquipmentSlot(
        Button button,
        Image image,
        TextBlock text,
        EquipmentSlot slot,
        string label)
    {
        var item = _inventory.EquippedIn(slot);
        var stack = item is null
            ? null
            : _inventory.Stacks.FirstOrDefault(candidate => candidate.Item.Id == item.Id);
        var quantity = stack is { Quantity: > 1 } ? $" x{stack.Quantity}" : "";
        text.Text = $"{label}\n{item?.DisplayName ?? "Empty"}{quantity}";
        image.IsVisible = item is not null;
        button.IsEnabled = item is not null;
    }

    private sealed record InventoryEntry(IItem Item, int Quantity)
    {
        public override string ToString() => $"{Item.DisplayName} ({Item.GetType().Name}) x{Quantity}";
    }

    private sealed record StorageEntry(IItem Item, int Quantity)
    {
        public override string ToString() => $"{Item.DisplayName} ({Item.GetType().Name}) x{Quantity}";
    }
}
