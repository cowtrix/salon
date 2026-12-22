using Salon.Core;

namespace Salon.Core.Tests;

public class WorkflowJsonTests
{
    [Fact]
    public void A_workflow_survives_a_round_trip()
    {
        var json = SalonJson.Serialize(Workflows.WithLoops());

        var again = SalonJson.Serialize(SalonJson.ParseWorkflow(json));

        Assert.Equal(json, again);
    }

    [Fact]
    public void Parsing_reads_every_field()
    {
        const string json = """
            {
              "id": "w",
              "steps": [
                { "id": "a", "kind": "Author", "role": "r", "model": "cheap", "writeScope": ["src/**"] },
                { "id": "c", "kind": "Check", "checks": ["build"] },
                { "id": "v", "kind": "Verify", "model": "verifier", "inputs": ["a"], "verifies": ["a"] },
                { "id": "g", "kind": "HumanGate" }
              ],
              "loops": [ { "from": "c", "backTo": "a", "limit": 3 } ]
            }
            """;

        var workflow = SalonJson.ParseWorkflow(json);

        Assert.Equal("w", workflow.Id);
        Assert.Equal([StepKind.Author, StepKind.Check, StepKind.Verify, StepKind.HumanGate], workflow.Steps.Select(s => s.Kind));
        Assert.Equal("r", workflow.Steps[0].Role);
        Assert.Equal("cheap", workflow.Steps[0].Model);
        Assert.Equal(["src/**"], workflow.Steps[0].WriteScope);
        Assert.Equal(["build"], workflow.Steps[1].Checks);
        Assert.Equal(["a"], workflow.Steps[2].Inputs);
        Assert.Equal(["a"], workflow.Steps[2].Verifies);
        Assert.Equal(new Loop("c", "a", 3), Assert.Single(workflow.Loops));
    }
}

public class WorkflowNullTests
{
    [Theory]
    [InlineData("""{ "id": "w", "steps": null }""")]
    [InlineData("""{ "id": null, "steps": [] }""")]
    [InlineData("""{ "id": "w", "steps": [ null ] }""")]
    [InlineData("""{ "id": "w", "steps": [ { "id": "a", "kind": "Author", "writeScope": null } ] }""")]
    [InlineData("""{ "id": "w", "steps": [ { "id": "a", "kind": "Author", "writeScope": [ null ] } ] }""")]
    [InlineData("""{ "id": "w", "steps": [], "loops": [ { "from": null, "backTo": "a", "limit": 1 } ] }""")]
    public void A_null_where_a_value_is_required_is_a_parse_error(string json)
    {
        Assert.ThrowsAny<System.Text.Json.JsonException>(() => SalonJson.ParseWorkflow(json));
    }
}

public class ConfigTests
{
    [Fact]
    public void Configured_protected_paths_add_to_the_built_in_list()
    {
        var paths = Policy.ProtectedPaths(new SalonConfig { ProtectedPaths = ["secrets/**"], Registered = new RegisteredProviders([]) });

        Assert.Equal([.. Policy.BuiltInProtectedPaths, "secrets/**"], paths);
        Assert.Contains("docs/salon/salon.json", Policy.BuiltInProtectedPaths);
        Assert.Contains("docs/salon/catalogue.json", Policy.BuiltInProtectedPaths);
        Assert.Contains("docs/salon/workflows/**", Policy.BuiltInProtectedPaths);
        Assert.Contains("docs/salon/roles/**", Policy.BuiltInProtectedPaths);
        Assert.Contains("docs/salon/tasks/**", Policy.BuiltInProtectedPaths);
    }

    [Theory]
    [InlineData("""{ "checks": { "build": null } }""")]
    [InlineData("""{ "checks": { "build": "  " } }""")]
    [InlineData("""{ "models": { "strong": null } }""")]
    [InlineData("""{ "models": null }""")]
    [InlineData("""{ "protectedPaths": [ null ] }""")]
    public void An_empty_or_null_configuration_value_is_a_parse_error(string json)
    {
        Assert.ThrowsAny<System.Text.Json.JsonException>(() => SalonJson.ParseConfig(json));
    }

    [Fact]
    public void Overlap_and_protected_matching_agree_on_case()
    {
        const string scope = "\u212Aeys/**";
        const string path = "\u212Aeys/a.txt";

        Assert.True(Policy.IsProtected(["keys/**"], path));
        Assert.True(Globs.Overlaps(scope, "keys/**"));
    }

    [Fact]
    public void Preflight_reports_each_kind_of_mismatch()
    {
        var workflow = Workflows.Valid();
        var good = new SalonConfig
        {
            Provider = "claude-code",
            Models = new Dictionary<string, string> { ["strong"] = "a", ["verifier"] = "b", ["cheap"] = "a" },
            Checks = new Dictionary<string, string> { ["build"] = "x" },
        };

        Assert.Empty(Preflight.Check(workflow, good));
        Assert.Equal(PreflightCode.UnmappedModel,
            Assert.Single(Preflight.Check(workflow, good with { Models = new Dictionary<string, string> { ["strong"] = "a" } })).Code);
        Assert.Equal(PreflightCode.UndefinedCheck,
            Assert.Single(Preflight.Check(workflow, good with { Checks = new Dictionary<string, string>() })).Code);
        Assert.Equal(PreflightCode.VerifierSharesModel,
            Assert.Single(Preflight.Check(workflow, good with { Models = new Dictionary<string, string> { ["strong"] = "a", ["verifier"] = "A" } })).Code);
    }
}

public class GlobTests
{
    [Theory]
    [InlineData("src/**", "docs/salon/workflows/**", false)]
    [InlineData("**", "docs/salon/workflows/**", true)]
    [InlineData("docs/**", "docs/salon/workflows/**", true)]
    [InlineData("docs/salon/salon.json", "docs/salon/salon.json", true)]
    [InlineData("DOCS/Salon/**", "docs/salon/salon.json", true)]
    [InlineData("docs/salon/plans/**", "docs/salon/tasks/**", false)]
    [InlineData("src/*.cs", "src/generated/**", true)]
    [InlineData("\u212Aeys/**", "keys/**", true)]
    public void Overlap_is_decided_on_literal_prefixes(string a, string b, bool expected)
    {
        Assert.Equal(expected, Globs.Overlaps(a, b));
        Assert.Equal(expected, Globs.Overlaps(b, a));
    }

    [Theory]
    [InlineData("src/**", "src/a.cs", true)]
    [InlineData("src/**", "srcs/a.cs", false)]
    [InlineData("src/**", "docs/src/a.cs", false)]
    [InlineData("src/*.cs", "src/a.cs", true)]
    [InlineData("src/*.cs", "src/deep/a.cs", false)]
    [InlineData("**/*.md", "README.md", true)]
    [InlineData("**/*.md", "docs/a/b.md", true)]
    [InlineData("docs/salon/salon.json", "docs/salon/salon.json", true)]
    [InlineData("src/**", "src\\win\\a.cs", true)]
    [InlineData("src/**", "SRC/a.cs", false)]
    public void Matching(string pattern, string path, bool expected)
    {
        Assert.Equal(expected, Globs.Matches(pattern, path));
    }

    [Fact]
    public void A_configuration_made_without_the_registered_providers_fails_where_protected_paths_are_read()
    {
        var e = Assert.Throws<InvalidOperationException>(() => Policy.ProtectedPaths(new SalonConfig()));
        Assert.Contains("Registered", e.Message);
        Assert.Throws<InvalidOperationException>(() => Policy.ProtectedPaths(SalonJson.ParseConfig("{}")));
    }

    [Theory]
    [InlineData(".claude/settings.json")]
    [InlineData(".codex/config.toml")]
    public void The_harness_folder_of_every_registered_provider_is_protected_in_a_parsed_configuration(string path)
    {
        var config = TestProviders.Parse("{}");

        Assert.True(Policy.IsProtected(Policy.ProtectedPaths(config), path));
        Assert.True(Policy.IsProtected(Policy.ProtectedPaths(config.Registered), path));
    }

    [Fact]
    public void No_static_list_of_the_policy_names_a_harness_folder()
    {
        Assert.DoesNotContain(Policy.BuiltInProtectedPaths, path => path.StartsWith(".claude", StringComparison.Ordinal) || path.StartsWith(".codex", StringComparison.Ordinal));
    }

    [Fact]
    public void Protected_paths_match_whatever_the_case()
    {
        Assert.True(Policy.IsProtected(Policy.BuiltInProtectedPaths, "Docs/Salon/SALON.json"));
        Assert.True(Policy.IsProtected(Policy.BuiltInProtectedPaths, "docs/salon/tasks/r1/events.jsonl"));
        Assert.False(Policy.IsProtected(Policy.BuiltInProtectedPaths, "docs/salon/plans/a_plan.md"));
    }
}
