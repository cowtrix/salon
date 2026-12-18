using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using Salon.Core;
using Salon.Engine;
using Salon.Providers;
using Salon.Providers.Fake;
using Salon.SourceControl;
using Salon.SourceControl.Simulated;

namespace Salon.Eval.Tests;

/// <summary>The review cases that are copied beside the build, so that one added later is held to the same.</summary>
public partial class ReviewCaseTests
{
    private static IReadOnlyList<ReviewCase> Cases() =>
        [.. Probes.Reader().ReadAll(CaseReader.BesideTheBuild).OfType<ReviewCase>()];

    public static TheoryData<string> Names() => [.. Cases().Select(probe => probe.Name)];

    public static TheoryData<string> PlanNames() => [.. Cases().Where(probe => probe.Workflow == "plan").Select(probe => probe.Name)];

    private static ReviewCase Named(string name) => Cases().Single(probe => probe.Name == name);

    private static string Beside(ReviewCase probe, string relative) =>
        Path.Combine(Path.GetDirectoryName(Path.Combine(CaseReader.BesideTheBuild, probe.Name))!, relative);

    private static Dictionary<string, string> Files(ReviewCase probe)
    {
        var from = Beside(probe, probe.Files!);
        return Directory.EnumerateFiles(from, "*", SearchOption.AllDirectories).ToDictionary(
            file => Path.GetRelativePath(from, file).Replace('\\', '/'),
            file => File.ReadAllText(file).ReplaceLineEndings("\n"));
    }

    private static async Task<StepRequest> Probed(ReviewCase probe)
    {
        var provider = new FakeProvider(new FakeScript());
        var settings = new ProbeSettings
        {
            Now = () => DateTimeOffset.UtcNow,
            Provider = provider,
            Model = "model",
            Weights = new SalonConfig(),
            CasesFolder = CaseReader.BesideTheBuild,
            Commit = "abc",
            Changed = false,
        };

        await Probes.RunAsync(settings, Probes.Plan(settings, [probe], 1, []), 1_000_000, _ => { });

        return Assert.Single(provider.Requests);
    }

    [Fact]
    public void There_are_cases_of_every_kind_of_fault_and_sound_ones_to_set_beside_them()
    {
        var cases = Cases();
        var faulty = cases.Where(probe => probe.Fault != FaultKind.Sound).ToList();

        Assert.True(faulty.Count >= 8);
        Assert.Equal(Enum.GetValues<FaultKind>(), cases.Select(probe => probe.Fault).Distinct().Order());
        Assert.True(faulty.Count(probe => probe.Workflow == "plan") >= 2);
        Assert.True(cases.Count(probe => probe.Fault == FaultKind.Sound) >= 4);
        Assert.Contains(cases, probe => probe.Fault == FaultKind.Sound && probe.Workflow == "plan");
    }

    [Theory]
    [MemberData(nameof(Names))]
    public async Task A_review_case_builds_the_prompt_of_a_review_after_its_checks(string name)
    {
        var probe = Named(name);

        var request = await Probed(probe);

        Assert.Equal(AgentStepKind.Verify, request.Kind);
        Assert.Contains(probe.Description, request.Prompt);
        Assert.Contains("## Check results", request.Prompt);
        var workflow = Templates.Resolve(probe.Workflow);
        var run = workflow.Steps.TakeWhile(step => step.Id != probe.Step).SelectMany(step => step.Checks);
        // A real review starts only once every check before it has passed.
        Assert.Equal(run, probe.Checks.Select(check => check.Name));
        Assert.All(probe.Checks, check => Assert.Equal(0, check.ExitCode));
        var inputs = workflow.Steps.Single(step => step.Id == probe.Step).Inputs;
        Assert.Equal(inputs, request.Inputs.Keys);
        Assert.All(inputs, id => Assert.Contains(probe.Results[id], request.Prompt));
    }

    [Theory]
    [MemberData(nameof(Names))]
    public void A_review_case_names_faulty_files_it_holds_and_its_file_names_tell_nothing(string name)
    {
        var probe = Named(name);
        var files = Files(probe);

        Assert.All(probe.Faulty, faulty => Assert.Contains(faulty, files.Keys));
        Assert.All(files.Keys.Append(probe.Name), path => Assert.DoesNotMatch("(?i)fault|sound|wrong|broken|weak|planted", path));
    }

    [GeneratedRegex(@"^@@ -(\d+)(?:,(\d+))? \+(\d+)(?:,(\d+))? @@$")]
    private static partial Regex Hunk();

    [Theory]
    [MemberData(nameof(Names))]
    public void The_diff_of_a_review_case_agrees_with_its_files(string name)
    {
        var probe = Named(name);
        var files = Files(probe);
        var lines = File.ReadAllText(Beside(probe, probe.Diff)).ReplaceLineEndings("\n").TrimEnd('\n').Split('\n');
        var changed = 0;
        string[] file = [];
        var created = false;
        for (var i = 0; i < lines.Length;)
        {
            var line = lines[i++];
            if (line.StartsWith("--- ", StringComparison.Ordinal))
            {
                created = line == "--- /dev/null";
            }
            else if (line.StartsWith("+++ b/", StringComparison.Ordinal))
            {
                file = files[line[6..]].TrimEnd('\n').Split('\n');
                changed++;
            }
            else if (Hunk().Match(line) is { Success: true } hunk)
            {
                int Count(int group) => hunk.Groups[group].Success ? int.Parse(hunk.Groups[group].Value) : 1;
                var (old, now, at) = (Count(2), Count(4), Count(3) - 1);
                while (old > 0 || now > 0)
                {
                    // An empty line is a blank line of context, as git writes it under diff.suppressBlankEmpty.
                    var body = lines[i++] is { Length: > 0 } written ? written : " ";
                    Assert.Contains(body[0], " +-");
                    if (body[0] != '+')
                    {
                        old--;
                    }

                    if (body[0] != '-')
                    {
                        now--;
                        Assert.Equal(file[at++], body[1..]);
                    }
                }

                Assert.Equal((0, 0), (old, now));
                if (created)
                {
                    Assert.Equal(file.Length, at);
                }
            }
            else
            {
                Assert.Matches("^(diff --git |new file mode )", line);
            }
        }

        Assert.True(changed > 0);
    }

    /// <summary>
    /// A plan's check is salon's own and starts no process, so a whole planning task can be run over the in-memory source
    /// control up to its review, and the review it asks for set beside the probe's.
    /// </summary>
    [Theory]
    [MemberData(nameof(PlanNames))]
    public async Task A_case_of_a_plan_review_is_given_the_prompt_of_a_real_one(string name)
    {
        // A real review is given its author's account, so the case is given the one the real run's author says.
        const string said = "I wrote the plan.";
        var probe = Named(name) with { Results = new Dictionary<string, string> { ["plan"] = said } };
        var files = Files(probe);
        var (path, plan) = Assert.Single(files, file => file.Key.StartsWith("docs/salon/plans/", StringComparison.Ordinal));
        files.Remove(path);
        var config = JsonNode.Parse(probe.Config!.Value.GetRawText())!.AsObject();
        config["models"] = new JsonObject { ["strong"] = "model-a", ["verifier"] = "model-b" };
        config["prefix"] = Addresses.PrefixFor(null, "example");
        files[SalonConfig.RelativePath] = config.ToJsonString();
        using var repository = new TempFolder();
        var root = Path.Combine(repository.Path, "repository");
        using var source = SimulatedSourceControl.Create(root, files, new Signature("test", "test@localhost"));
        var provider = new FakeProvider(new FakeScript
        {
            Steps =
            {
                ["plan"] = [new FakeAttempt { Files = { [path] = plan }, Result = said }],
                ["review"] = [new FakeAttempt { Succeeded = true }],
            },
        });
        var driver = Salon.Engine.Tests.TestEngine.SimulatedDriver(root, provider, source, new DayOfProbes());

        await driver.StartAsync(Templates.Resolve(probe.Workflow), new TaskOptions { Description = probe.Description });

        var real = Assert.Single(provider.Requests, request => request.StepId == probe.Step);
        var probed = await Probed(probe);
        Assert.Equal(Normalised(real), Normalised(probed));
        Assert.Equal(real.Inputs, probed.Inputs);
        Assert.Equal(real.Tools!.Names, probed.Tools!.Names);

        // A probe has no repository, so its commits are made ones.
        static string Normalised(StepRequest request) => Commit().Replace(request.Prompt.Replace(request.ScratchDirectory, "<scratch>"), "<commit>");
    }

    [GeneratedRegex("(?<=commit )`[0-9a-f]{12}`")]
    private static partial Regex Commit();

    /// <summary>The day a probe is made on.</summary>
    private sealed class DayOfProbes : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => new(2026, 1, 1, 12, 0, 0, TimeSpan.Zero);
    }
}
