using Capstone.Core.Models;
using Capstone.Core.Wiring;
using SharpQuest.Contracts;

namespace Capstone.Tests;

public sealed class Lab11Tests
{
    private readonly Lab11Wiring _wiring = new();

    [Fact]
    public void Items_groups_and_assignments_persist_across_reopening()
    {
        var path = NewPath();
        try
        {
            string itemId;
            using (var database = _wiring.Open(path))
            {
                var first = _wiring.CreateSample(1);
                var second = _wiring.CreateSample(2);
                database.Add(first);
                database.Add(second);
                itemId = first.Id;
                database.AddGroup("Adventurers");
                database.Assign(itemId, "Adventurers");

                Assert.Equal(new[] { first.Id, second.Id }, database.All().Select(item => item.Id));
            }

            using var reopened = _wiring.Open(path);
            Assert.Equal(2, reopened.Count);
            Assert.Equal("Adventurers", reopened.GroupOf(itemId));
            Assert.Equal(itemId, Assert.Single(reopened.ItemsIn("Adventurers")).Id);
        }
        finally
        {
            DeleteDatabase(path);
        }
    }

    [Fact]
    public void Removing_a_group_keeps_items_and_unassigns_them()
    {
        var path = NewPath();
        try
        {
            using var database = _wiring.Open(path);
            var item = _wiring.CreateSample(3);
            database.Add(item);
            database.AddGroup("Guild");
            database.Assign(item.Id, "Guild");

            Assert.True(database.RemoveGroup("Guild"));
            Assert.False(database.RemoveGroup("Guild"));
            Assert.Equal(1, database.Count);
            Assert.Null(database.GroupOf(item.Id));
            Assert.Empty(database.ItemsIn("Guild"));
        }
        finally
        {
            DeleteDatabase(path);
        }
    }

    [Fact]
    public void Stack_quantities_persist_and_partial_removal_updates_them()
    {
        var path = NewPath();
        try
        {
            var item = _wiring.CreateSample(4);
            using (var database = _wiring.Open(path))
            {
                var inventory = Assert.IsAssignableFrom<IInventory>(database);
                database.AddGroup("Chest");
                database.AddGroup("Inventory");
                inventory.AddToStack((Item)item, 5);
                database.Assign(item.Id, "Chest");
                Assert.True(inventory.RemoveFromStack(item.Id, 2));
                Assert.Equal(3, Assert.Single(inventory.Stacks).Quantity);
            }

            using var reopened = _wiring.Open(path);
            var reopenedInventory = Assert.IsAssignableFrom<IInventory>(reopened);
            Assert.Equal(3, Assert.Single(reopenedInventory.Stacks).Quantity);
            Assert.Equal("Chest", reopened.GroupOf(item.Id));
            reopened.Assign(item.Id, "Inventory");
            Assert.Equal(3, Assert.Single(reopenedInventory.Stacks).Quantity);
            Assert.Equal("Inventory", reopened.GroupOf(item.Id));
            Assert.True(reopenedInventory.RemoveFromStack(item.Id, 3));
            Assert.Empty(reopenedInventory.Stacks);
        }
        finally
        {
            DeleteDatabase(path);
        }
    }

    [Fact]
    public void Blank_database_paths_and_non_database_files_are_rejected()
    {
        Assert.Throws<ArgumentException>(() => _wiring.Open(" "));

        var path = NewPath();
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            File.WriteAllText(path, "not a SQLite database");
            Assert.Throws<InvalidDataException>(() => _wiring.Open(path));
        }
        finally
        {
            DeleteDatabase(path);
        }
    }

    private static string NewPath()
        => Path.Combine(Path.GetTempPath(), "capstone-lab11-tests", Guid.NewGuid().ToString("N"), "inventory.db");

    private static void DeleteDatabase(string path)
    {
        var directory = Path.GetDirectoryName(path);
        if (directory is not null && Directory.Exists(directory))
            Directory.Delete(directory, recursive: true);
    }
}
