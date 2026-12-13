namespace Capstone.Core.Models;

[AttributeUsage(AttributeTargets.Method, AllowMultiple = false, Inherited = true)]
public sealed class InventoryCheckAttribute : Attribute
{
    public string? Skip { get; set; }
}
