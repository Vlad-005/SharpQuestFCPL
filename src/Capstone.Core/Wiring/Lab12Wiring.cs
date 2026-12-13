using System.Reflection;
using Capstone.Core.Models;
using SharpQuest.Contracts;

namespace Capstone.Core.Wiring;

public sealed class Lab12Wiring : ILab12Wiring
{
    private readonly Lab04Wiring _lab04 = new();

    public Type LabelAttribute => typeof(ShowAttribute);
    public IReadOnlyList<Type> KindTypes => _lab04.KindTypes;
    public IItem CreateOfKind(int kindIndex, int seed) => _lab04.CreateOfKind(kindIndex, seed);

    public IReadOnlyList<DetailRow> Describe(object item)
    {
        ArgumentNullException.ThrowIfNull(item);

        var rows = new List<DetailRow>();
        foreach (var property in item.GetType().GetProperties(BindingFlags.Public | BindingFlags.Instance))
        {
            if (property.GetIndexParameters().Length != 0)
                continue;

            var attribute = property.GetCustomAttributes(LabelAttribute, inherit: true).FirstOrDefault();
            if (attribute is null)
                continue;

            var labelProperty = LabelAttribute.GetProperty("Label");
            var label = labelProperty?.GetValue(attribute) as string ?? "";
            var value = property.GetValue(item);
            rows.Add(new DetailRow(label, value is null ? "" : value.ToString() ?? ""));
        }
        return rows;
    }

    public Type CheckAttribute => typeof(InventoryCheckAttribute);

    public IReadOnlyList<CheckResult> Run(Type fixture, Type marker)
    {
        ArgumentNullException.ThrowIfNull(fixture);
        ArgumentNullException.ThrowIfNull(marker);
        if (!typeof(Attribute).IsAssignableFrom(marker))
            throw new ArgumentException("The marker must be an attribute type.", nameof(marker));

        var results = new List<CheckResult>();
        var methods = fixture.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static)
            .Where(method => method.IsDefined(marker, inherit: true))
            .ToArray();

        foreach (var method in methods)
        {
            var attribute = method.GetCustomAttributes(marker, inherit: true).FirstOrDefault();
            if (attribute is not null)
            {
                var skipProperty = marker.GetProperty("Skip", BindingFlags.Public | BindingFlags.Instance);
                var skip = skipProperty?.GetValue(attribute) as string;
                if (!string.IsNullOrEmpty(skip))
                {
                    results.Add(new CheckResult(fixture.Name, method.Name, CheckOutcome.Skipped, skip));
                    continue;
                }
            }

            if (method.GetParameters().Length != 0)
            {
                results.Add(new CheckResult(fixture.Name, method.Name, CheckOutcome.Failed,
                    "This check needs arguments and cannot be run."));
                continue;
            }

            object? instance = null;
            if (!method.IsStatic)
            {
                try
                {
                    instance = Activator.CreateInstance(fixture)
                        ?? throw new InvalidOperationException("The fixture has no public parameterless constructor.");
                }
                catch (Exception ex)
                {
                    var message = ex is TargetInvocationException tie && tie.InnerException is not null
                        ? tie.InnerException.Message
                        : ex.Message;
                    results.Add(new CheckResult(fixture.Name, method.Name, CheckOutcome.Failed, message));
                    continue;
                }
            }

            try
            {
                var returned = method.Invoke(instance, null);
                if (returned is Task task)
                    task.GetAwaiter().GetResult();
                results.Add(new CheckResult(fixture.Name, method.Name, CheckOutcome.Passed, null));
            }
            catch (Exception ex)
            {
                var real = ex is TargetInvocationException tie && tie.InnerException is not null
                    ? tie.InnerException
                    : ex;
                results.Add(new CheckResult(fixture.Name, method.Name, CheckOutcome.Failed, real.Message));
            }
        }
        return results;
    }

    public IReadOnlyList<CheckResult> RunAll(Assembly assembly, Type marker)
    {
        ArgumentNullException.ThrowIfNull(assembly);
        ArgumentNullException.ThrowIfNull(marker);
        if (!typeof(Attribute).IsAssignableFrom(marker))
            throw new ArgumentException("The marker must be an attribute type.", nameof(marker));

        var results = new List<CheckResult>();
        foreach (var type in assembly.GetTypes())
        {
            if (type.IsAbstract)
                continue;

            var hasCheck = type.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static)
                .Any(method => method.IsDefined(marker, inherit: true));
            if (hasCheck)
                results.AddRange(Run(type, marker));
        }
        return results;
    }
}
