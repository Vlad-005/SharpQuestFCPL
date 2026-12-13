namespace Capstone.Core.Models;

[AttributeUsage(AttributeTargets.Property, AllowMultiple = false, Inherited = true)]
public sealed class ShowAttribute(string label) : Attribute
{
    public string Label { get; } = label;
}
