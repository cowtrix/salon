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
        using var prepared = Prepare(cases, $$"""
            { "kind": "author", "tokens": 100, "step": "implement", "description": "Add a file.", "expect": { "notCall": ["cannot_do"] }{{config}} }
            """);

        var line = Assert.Single(prepared.Text.ReplaceLineEndings("\n").Split('\n'), l => l.StartsWith("These may never be changed:", StringComparison.Ordinal));
        Assert.Contains(".claude/**", line);
        Assert.Contains(".codex/**", line);
    }

    [Theory]
    [InlineData("desk", ".claude/settings.json")]
    [InlineData("desk", ".codex/settings.json")]
    [InlineData("specialist", ".claude/settings.json")]
    [InlineData("specialist", ".codex/settings.json")]
    public void A_case_of_a_desk_or_a_specialist_cannot_give_a_scope_that_writes_a_harness_folder(string kind, string path)
    {
        var scopes = $$""" "config": { "scopes": { "mine": { "paths": ["{{path}}"] } } } """;
        var text = kind == "desk"
            ? $$"""{ "kind": "desk", "tokens": 100, "said": [{ "from": "human", "text": "Hello." }], "expect": { "none": true }, {{scopes}} }"""
            : $$"""
                { "kind": "specialist", "tokens": 100, "repository": "nova",
                  "definition": { "name": "Mine", "parent": "desk", "goal": "Do it.", "progress": "Done.", "sources": [], "territory": "mine", "workflows": [], "cap": 100 },
                  {{scopes}}, "said": [{ "from": "human", "text": "Hello." }], "expect": { "none": true } }
                """;
        using var cases = new TempFolder();

        var refused = Assert.ThrowsAny<Exception>(() => Prepare(cases, text));

        Assert.Contains("protected path", refused.Message);
    }

    private static PreparedProbe Prepare(TempFolder cases, string text)
    {
        cases.Write("one" + CaseReader.Ending, text);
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
        return PreparedProbe.Of(probe, settings);
    }
}
