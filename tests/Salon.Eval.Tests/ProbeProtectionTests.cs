using Salon.Core;
using Salon.Providers.Fake;

namespace Salon.Eval.Tests;

/// <summary>What a probe of a step tells its agent could never be changed, whatever the case's own configuration holds.</summary>
public class ProbeProtectionTests
{
    [Theory]
    [InlineData("")]
    [InlineData(""", "config": { "protectedPaths": ["docs/**"] }""")]
    public void A_probe_of_a_step_tells_its_author_that_both_harness_folders_could_never_be_changed(string config)
    {
        using var cases = new TempFolder();
        cases.Write("one" + CaseReader.Ending, $$"""
            { "kind": "author", "tokens": 100, "step": "implement", "description": "Add a file.", "expect": { "notCall": ["cannot_do"] }{{config}} }
            """);
        var settings = new ProbeSettings
        {
            Now = () => DateTimeOffset.UtcNow,
            Provider = new FakeProvider(new FakeScript()),
            Model = "model",
            Weights = new SalonConfig(),
            CasesFolder = cases.Path,
            Commit = "abc",
            Changed = false,
        };
        var probe = Assert.Single(Probes.Reader().ReadAll(cases.Path).OfType<ProbeCase>());

        using var prepared = PreparedProbe.Of(probe, settings);

        var line = Assert.Single(prepared.Text.ReplaceLineEndings("\n").Split('\n'), l => l.StartsWith("These may never be changed:", StringComparison.Ordinal));
        Assert.Contains(".claude/**", line);
        Assert.Contains(".codex/**", line);
    }
}
