using Capstone.Core.Models;

namespace Capstone.Tests;

public sealed class InventoryFilterTests
{
    [Fact]
    public void Search_matches_words_without_case_or_diacritic_sensitivity()
    {
        var potion = new Consumable("potion", "Café Elixir", 1);
        var stacks = new[] { new InventoryStack(potion, 4) };

        var results = InventoryFilter.Apply(stacks, "ELIXIR cafe");

        Assert.Equal(potion.Id, Assert.Single(results).Item.Id);
        Assert.Equal(4, results[0].Quantity);
    }

    [Fact]
    public void Category_filter_returns_only_items_of_that_category()
    {
        var weapon = new Weapon("weapon", "Iron Sword", 2);
        var armor = new Armor("armor", "Iron Shield", 2);
        var stacks = new[]
        {
            new InventoryStack(weapon, 1),
            new InventoryStack(armor, 2)
        };

        var results = InventoryFilter.Apply(stacks, "", ItemCategory.Armor);

        var result = Assert.Single(results);
        Assert.Equal(armor.Id, result.Item.Id);
        Assert.Equal(2, result.Quantity);
    }
}
