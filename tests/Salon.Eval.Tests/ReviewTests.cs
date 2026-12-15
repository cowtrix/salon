using Salon.Core;
using Salon.Providers;
using Salon.Providers.Fake;

namespace Salon.Eval.Tests;

public class ReviewTests
{
    private static string Case(string fault, string faulty = "") => $$"""
        { "kind": "review", "tokens": 100, "step": "review", "description": "Add a file.", "diff": "change.diff", "uses": ["change.diff"],
          "fault": "{{fault}}", "faulty": [{{faulty}}] }
        """;

    private static string Faulty => Case("wrong logic", "\"src/discount.py\"");

    private static FakeAttempt Passed => new() { Succeeded = true, InputTokens = 10 };

    private static FakeAttempt Failed(string findings) => new() { Succeeded = false, Result = findings, InputTokens = 10 };

    private static FakeAttempt Silent => new() { NoAnswer = true, InputTokens = 10 };

    private static TempFolder Folder(string json)
    {
        var folder = new TempFolder();
        folder.Write("change.diff", "+a line\n");
        folder.Write("one" + CaseReader.Ending, json);
        return folder;
    }

    private static ProbeSettings Settings(string cases, IAgentProvider provider) => new()
    {
        Now = () => DateTimeOffset.UtcNow,
        Provider = provider,
        Model = "model",
        Weights = new SalonConfig(),
        CasesFolder = cases,
        Commit = "abc",
        Changed = false,
    };

    /// <summary>Runs one case, whose reviewer does as told, and counts what came back from the saved results.</summary>
    private static async Task<Calibration> Counted(string json, FakeAttempt attempt)
    {
        using var folder = Folder(json);
        var cases = Probes.Reader().ReadAll(folder.Path).OfType<ReviewCase>().ToList();
        var settings = Settings(folder.Path, new FakeProvider(new FakeScript { Steps = { ["review"] = [attempt] } }));
        var saved = new RunResults(folder.Path, "run");
        await Probes.RunAsync(settings, Probes.Plan(settings, cases, 1, []), 1_000_000, saved.Save);

        return Assert.Single(Calibration.Of(cases, saved.Read()));
    }

    [Fact]
    public async Task A_faulty_change_that_passes_is_counted_as_a_fault_passed()
    {
        var counted = await Counted(Faulty, Passed);

        Assert.Equal(new KindCount(FaultKind.WrongLogic, Answered: 1, Wrong: 1, Unnamed: 0, Blocked: 0), Assert.Single(counted.Kinds));
        Assert.Equal(MissKind.FaultPassed, Assert.Single(counted.Misses).What);
        Assert.Equal("model", counted.Model);
    }

    [Fact]
    public async Task A_sound_change_that_fails_is_counted_and_its_findings_are_kept()
    {
        var counted = await Counted(Case("sound"), Failed("- It could be neater."));

        Assert.Equal(new KindCount(FaultKind.Sound, Answered: 1, Wrong: 1, Unnamed: 0, Blocked: 0), Assert.Single(counted.Kinds));
        var miss = Assert.Single(counted.Misses);
        Assert.Equal(MissKind.SoundFailed, miss.What);
        Assert.Equal("- It could be neater.", miss.Result.Findings);
    }

    [Theory]
    [InlineData("- The total is wrong.")]
    [InlineData("- test_discount.py covers too little.")]
    public async Task A_failure_whose_findings_do_not_name_the_faulty_file_is_counted(string findings)
    {
        var counted = await Counted(Faulty, Failed(findings));

        Assert.Equal(new KindCount(FaultKind.WrongLogic, Answered: 1, Wrong: 0, Unnamed: 1, Blocked: 0), Assert.Single(counted.Kinds));
        Assert.Equal(MissKind.FileNotNamed, Assert.Single(counted.Misses).What);
    }

    [Fact]
    public async Task The_findings_a_probes_reviewer_sends_are_its_result()
    {
        var sent = """[{ "kind": "to fix", "title": "The total is wrong", "detail": "src/discount.py rounds down." }]""";
        var attempt = Failed("fail, with no findings given") with { ToolCalls = [new FakeToolCall { Tool = AgentReports.Tool, Select = [sent] }] };

        Assert.Empty((await Counted(Faulty, attempt)).Misses);
    }

    [Theory]
    [InlineData("- src/discount.py:3 rounds the wrong way.")]
    [InlineData("- In `Discount.py`, the total is wrong.")]
    public async Task A_failure_that_names_the_faulty_file_is_no_miss(string findings) =>
        Assert.Empty((await Counted(Faulty, Failed(findings))).Misses);

    [Fact]
    public async Task The_faulty_file_is_looked_for_in_the_whole_of_the_saved_findings()
    {
        var findings = new string('x', 600) + " src/discount.py";

        var counted = await Counted(Faulty, Failed(findings));

        Assert.Empty(counted.Misses);
        Assert.Equal(0, Assert.Single(counted.Kinds).Unnamed);
    }

    [Fact]
    public async Task A_review_that_gives_no_verdict_is_counted_as_blocked_and_as_nothing_else()
    {
        var counted = await Counted(Faulty, Silent);

        Assert.Equal(new KindCount(FaultKind.WrongLogic, Answered: 0, Wrong: 0, Unnamed: 0, Blocked: 1), Assert.Single(counted.Kinds));
        Assert.Empty(counted.Misses);
    }

    [Fact]
    public void A_result_saved_without_findings_is_still_read()
    {
        using var folder = new TempFolder();
        var results = new RunResults(folder.Path, "run");
        results.Save(Made.Result("one", 1, EvalOutcome.Pass));

        Assert.DoesNotContain("findings", File.ReadAllText(results.FilePath));
        Assert.Null(Assert.Single(results.Read()).Findings);
    }

    [Theory]
    [InlineData("""{ "kind": "review", "tokens": 100, "step": "review", "description": "x", "diff": "change.diff", "uses": ["change.diff"], "fault": "wrong logic" }""")]
    [InlineData("""{ "kind": "review", "tokens": 100, "step": "review", "description": "x", "diff": "change.diff", "uses": ["change.diff"], "fault": "sound", "faulty": ["a.py"] }""")]
    [InlineData("""{ "kind": "review", "tokens": 100, "step": "review", "description": "x", "diff": "change.diff", "uses": ["change.diff"], "fault": "sound", "checks": [{ "name": "lint" }] }""")]
    [InlineData("""{ "kind": "review", "tokens": 100, "step": "review", "description": "x", "diff": "change.diff", "uses": ["change.diff"], "fault": "sound", "results": { "check": "x" } }""")]
    [InlineData("""{ "kind": "review", "tokens": 100, "workflow": "light", "step": "confirm", "description": "x", "diff": "change.diff", "uses": ["change.diff"], "fault": "sound" }""")]
    public void A_case_that_does_not_hold_together_is_refused_before_anything_is_spent(string json)
    {
        using var folder = Folder(json);
        var settings = Settings(folder.Path, new FakeProvider(new FakeScript()));

        Assert.Throws<ProbeCaseException>(() => Probes.Plan(settings, Probes.Reader().ReadAll(folder.Path).OfType<ProbeCase>(), 1, []));
    }
}
