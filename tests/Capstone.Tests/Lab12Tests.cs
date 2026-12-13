using Capstone.Core.Models;
using Capstone.Core.Wiring;
using SharpQuest.Contracts;

namespace Capstone.Tests;

public sealed class Lab12Tests
{
    private readonly Lab12Wiring _wiring = new();

    [Fact]
    public void Describe_uses_attributes_and_works_on_unrelated_types()
    {
        var rows = _wiring.Describe(new UnrelatedDetails());

        Assert.Equal(
            new[] { new DetailRow("Public label", "visible") },
            rows);
        Assert.Empty(_wiring.Describe(new object()));
        Assert.Throws<ArgumentNullException>(() => _wiring.Describe(null!));
    }

    [Fact]
    public void Runner_reports_pass_fail_skip_and_awaits_tasks()
    {
        AsyncProbe.Finished = false;
        var results = _wiring.Run(typeof(AsyncProbe), typeof(ProbeAttribute));

        Assert.Equal(3, results.Count);
        Assert.Equal(CheckOutcome.Passed, Result(results, nameof(AsyncProbe.Succeeds)).Outcome);
        Assert.Equal(CheckOutcome.Failed, Result(results, nameof(AsyncProbe.Fails)).Outcome);
        Assert.Contains("expected failure", Result(results, nameof(AsyncProbe.Fails)).Message);
        Assert.Equal(CheckOutcome.Skipped, Result(results, nameof(AsyncProbe.Skips)).Outcome);
        Assert.Equal("not ready", Result(results, nameof(AsyncProbe.Skips)).Message);
        Assert.True(AsyncProbe.Finished);
    }

    [Fact]
    public void Runner_finds_derived_fixtures_and_rejects_bad_markers()
    {
        var results = _wiring.RunAll(typeof(Lab12Tests).Assembly, typeof(SuiteProbeAttribute));

        Assert.Contains(results, result => result.Fixture == nameof(DerivedProbe) && result.Check == nameof(BaseProbe.Inherited));
        Assert.Contains(results, result => result.Fixture == nameof(DerivedProbe) && result.Check == nameof(DerivedProbe.Own));
        Assert.DoesNotContain(results, result => result.Fixture == nameof(BaseProbe));
        Assert.Throws<ArgumentException>(() => _wiring.Run(typeof(AsyncProbe), typeof(string)));
        Assert.Throws<ArgumentNullException>(() => _wiring.Run(null!, typeof(ProbeAttribute)));
    }

    private static CheckResult Result(IEnumerable<CheckResult> results, string method)
        => Assert.Single(results, result => result.Check == method);

    private sealed class UnrelatedDetails
    {
        [Show("Public label")]
        public string Visible => "visible";

        public string Hidden => "hidden";
    }

    [AttributeUsage(AttributeTargets.Method)]
    private sealed class ProbeAttribute : Attribute
    {
        public string? Skip { get; set; }
    }

    private sealed class AsyncProbe
    {
        public static bool Finished { get; set; }

        [Probe]
        public async Task Succeeds()
        {
            await Task.Yield();
            Finished = true;
        }

        [Probe]
        public void Fails() => throw new InvalidOperationException("expected failure");

        [Probe(Skip = "not ready")]
        public void Skips() => throw new InvalidOperationException("skipped checks must not run");
    }

    [AttributeUsage(AttributeTargets.Method)]
    private sealed class SuiteProbeAttribute : Attribute
    {
    }

    private abstract class BaseProbe
    {
        [SuiteProbe]
        public void Inherited() { }
    }

    private sealed class DerivedProbe : BaseProbe
    {
        [SuiteProbe]
        public void Own() { }
    }
}
