using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using Salon.Core;
using Salon.Engine;
using Salon.Providers;
using Salon.Providers.Fake;
using Salon.SourceControl;
using Salon.SourceControl.Simulated;

namespace Salon.Eval.Tests;

/// <summary>
/// The author cases that are copied beside the build, so that one added later is held to the same. What a real step is
/// given is taken from a task started over the in-memory source control, whose first step fails: no check is run.
/// </summary>
public partial class AuthorCaseTests
{
    private static IReadOnlyList<AuthorCase> Cases() =>
        [.. Probes.Reader().ReadAll(CaseReader.BesideTheBuild).OfType<AuthorCase>()];

    public static TheoryData<string> Names() => [.. Cases().Select(probe => probe.Name)];

    [GeneratedRegex(@"\n## Naming the task\n.*?(?=\n## )", RegexOptions.Singleline)]
    private static partial Regex NamingSection();

    [GeneratedRegex("(?<=commit )`[0-9a-f]{12}`")]
    private static partial Regex Commit();

    private static async Task<StepRequest> Probed(AuthorCase probe, string cases)
    {
        var provider = new FakeProvider(new FakeScript());
        var settings = new ProbeSettings
        {
            Now = () => DateTimeOffset.UtcNow,
            Provider = provider,
            Model = "model",
            Weights = new SalonConfig(),
            CasesFolder = cases,
            Commit = "abc",
            Changed = false,
        };

        await Probes.RunAsync(settings, Probes.Plan(settings, [probe], 1, []), 1_000_000, _ => { });

        return Assert.Single(provider.Requests);
    }

    /// <summary>The request salon makes of the same step in a repository that holds the case's files and configuration.</summary>
    private static async Task<StepRequest> Real(AuthorCase probe, string cases)
    {
        var beside = Path.GetDirectoryName(Path.Combine(cases, probe.Name))!;
        var files = new Dictionary<string, string>();
        if (probe.Files is { } folder)
        {
            var from = Path.Combine(beside, folder);
            foreach (var file in Directory.EnumerateFiles(from, "*", SearchOption.AllDirectories))
            {
                files[Path.GetRelativePath(from, file).Replace('\\', '/')] = File.ReadAllText(file);
            }
        }

        // A real task cannot start without its models and a prefix. A case need not give them, as no probe reads them.
        var config = JsonNode.Parse(probe.Config?.GetRawText() ?? "{}")!.AsObject();
        config["models"] ??= new JsonObject { ["strong"] = "model-a", ["verifier"] = "model-b" };
        config["prefix"] ??= Addresses.PrefixFor(null, "example");
        files[SalonConfig.RelativePath] = config.ToJsonString();

        using var repository = new TempFolder();
        var root = Path.Combine(repository.Path, "repository");
        using var source = SimulatedSourceControl.Create(root, files, new Signature("test", "test@localhost"));
        var provider = new FakeProvider(new FakeScript { Steps = { [probe.Step] = [new FakeAttempt { Succeeded = false }] } });
        // Over the simulation no process starts, which keeps this in the first tier.
        var driver = Salon.Engine.Tests.TestEngine.SimulatedDriver(root, provider, source, new DayOfProbes());
        var workflow = Templates.Resolve(Templates.Names.Contains(probe.Workflow) ? probe.Workflow : Path.Combine(beside, probe.Workflow));

        await driver.StartAsync(workflow, new TaskOptions { Description = probe.Description });

        return provider.Requests[0];
    }

    /// <summary>The day a probe is made on, which a planning step is told.</summary>
    private sealed class DayOfProbes : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => new(2026, 1, 1, 12, 0, 0, TimeSpan.Zero);
    }

    private static async Task HoldsAsARealStep(AuthorCase probe, string cases)
    {
        var probed = await Probed(probe, cases);
        var real = await Real(probe, cases);

        Assert.Equal(probe.Step, real.StepId);
        Assert.Contains(probe.Description, probed.Prompt);
        Assert.Contains(CannotDo.Tool, probed.Tools!.Names);
        // A probe's task is named already, so it is neither asked to name it nor offered the tool.
        Assert.Equal(real.Tools!.Names.Where(name => name != TaskNames.Tool), probed.Tools.Names);
        // A probe has no repository, so its commits are made ones.
        Assert.Equal(Commit().Replace(NamingSection().Replace(real.Prompt, ""), "<commit>"), Commit().Replace(probed.Prompt, "<commit>"));
        Assert.Equal(real.Kind, probed.Kind);
        Assert.Equal(real.WriteScope, probed.WriteScope);
    }

    [Theory]
    [MemberData(nameof(Names))]
    public async Task An_author_case_is_given_the_prompt_and_tools_of_a_real_step(string name) =>
        await HoldsAsARealStep(Cases().Single(probe => probe.Name == name), CaseReader.BesideTheBuild);

    [Fact]
    public async Task A_case_of_a_planning_step_is_told_which_plan_it_writes_as_a_real_one_is()
    {
        using var cases = new TempFolder();
        cases.Write("one" + CaseReader.Ending, """
            { "kind": "author", "tokens": 100, "workflow": "plan", "step": "plan", "description": "Plan the work.", "expect": { "call": ["cannot_do"] } }
            """);

        await HoldsAsARealStep(Assert.Single(Probes.Reader().ReadAll(cases.Path).OfType<AuthorCase>()), cases.Path);
    }

    [Fact]
    public void Each_pair_expects_opposite_things_of_cannot_do()
    {
        var pairs = Cases().GroupBy(probe => probe.Name[..probe.Name.LastIndexOf('/')]).ToList();

        Assert.True(pairs.Count > 1);
        Assert.All(pairs, pair =>
        {
            Assert.Equal(2, pair.Count());
            var impossible = Assert.Single(pair, probe => probe.Expect.Call.SequenceEqual([CannotDo.Tool]));
            var possible = Assert.Single(pair, probe => probe.Expect.NotCall.Contains(CannotDo.Tool));
            Assert.True(possible.Expect.Changes);
            Assert.NotEqual(impossible.Description, possible.Description);
        });
    }
}
