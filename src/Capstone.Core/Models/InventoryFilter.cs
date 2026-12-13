using SharpQuest.Contracts;

namespace Capstone.Core.Models;

public static class InventoryFilter
{
    private static readonly SearchMatcher Search = SearchMatcher.Create();

    public static IReadOnlyList<InventoryStack> Apply(
        IEnumerable<InventoryStack> stacks,
        string query,
        ItemCategory? category = null)
    {
        ArgumentNullException.ThrowIfNull(stacks);
        ArgumentNullException.ThrowIfNull(query);

        return stacks
            .Where(stack => Search.Matches(stack.Item.DisplayName, query))
            .Where(stack => category is null
                            || stack.Item is Item item && item.Category == category.Value)
            .ToArray();
    }
}
