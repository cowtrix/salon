using Salon.Core;

namespace Salon.UI.Tests;

/// <summary>A feed a test fills by hand.</summary>
internal sealed class FakeFeed : IRunFeed
{
    public event Action? Changed;

    public const string Demo = "demo";

    public const string DemoPath = @"C:\work\demo";

    public IReadOnlyList<RepositoryView> Repositories { get; set; } = [new(Demo, DemoPath)];

    public string? Problem { get; set; }

    public IReadOnlyList<RunView> Runs { get; private set; } = [];

    /// <summary>By run id, for the runs of <see cref="Demo"/>.</summary>
    public Dictionary<string, string?> Changes { get; } = [];

    public Dictionary<(string RunId, string FileName), string> Records { get; } = [];

    public int Listeners => Changed?.GetInvocationList().Length ?? 0;

    public RunView? Find(string repository, string runId) => Runs.FirstOrDefault(r => r.Repository == repository && r.RunId == runId);

    public Task<string?> ChangeAsync(string repository, string runId) =>
        Task.FromResult(repository == Demo ? Changes.GetValueOrDefault(runId) : null);

    public Task<string?> RecordAsync(string repository, string runId, string fileName) =>
        Task.FromResult(repository == Demo ? Records.GetValueOrDefault((runId, fileName)) : null);

    public FakeFeed With(params RunView[] runs)
    {
        Runs = runs;
        return this;
    }

    public void Publish(params RunView[] runs)
    {
        Runs = runs;
        Changed?.Invoke();
    }
}

internal static class Samples
{
    public const string Markup = "<script>alert(1)</script><b>bold</b>";

    public static readonly DateTimeOffset Start = new(2026, 11, 25, 9, 0, 0, TimeSpan.Zero);

    public static readonly Workflow Reviewed = new()
    {
        Id = "reviewed",
        Steps =
        [
            new Step { Id = "implement", Kind = StepKind.Author, Role = "Implement the task.", Model = "strong", WriteScope = ["src/**", "tests/**"] },
            new Step { Id = "check", Kind = StepKind.Check, Checks = ["build", "test"] },
            new Step { Id = "review", Kind = StepKind.Verify, Role = "Review the change.", Model = "verifier", Verifies = ["implement"], Inputs = ["implement"] },
            new Step { Id = "approve", Kind = StepKind.HumanGate },
        ],
        Loops = [new Loop("check", "implement", 2), new Loop("review", "implement", 3)],
    };

    private static RunStarted Started(string runId, string task, long budget) => new()
    {
        RunId = runId,
        WorkflowId = "reviewed",
        BaseCommit = "aaaaaaaa00000000",
        RunBranch = $"salon/{runId}",
        Task = task,
        Budget = budget,
        Models = new Dictionary<string, string> { ["strong"] = "model-strong", ["verifier"] = "model-verifier" },
    };

    /// <summary>A failed check, a second attempt that wrote outside its scope and was compressed, then a clean pass to the gate.</summary>
    private static RunEvent[] ToTheGate(string runId, string task = "Add a greeting", long budget = 1000) =>
    [
        Started(runId, task, budget),
        new StepStarted { StepId = "implement", Attempt = 1, BaseCommit = "aaaaaaaa00000000", Model = "model-strong" },
        new AgentOutput { StepId = "implement", Attempt = 1, Kind = "text", Text = $"I will add it. {Markup}" },
        new AgentOutput { StepId = "implement", Attempt = 1, Kind = "toolCall", Text = "Edit {\"file_path\":\"src/a.cs\"}" },
        new FileChanged { StepId = "implement", Attempt = 1, Path = "src/a.cs" },
        new SessionCompressed { StepId = "implement", Attempt = 1, Trigger = "auto", TokensBefore = 71234 },
        new UsageReported { StepId = "implement", Attempt = 1, InputTokens = 400, OutputTokens = 50 },
        new ScopeViolation { StepId = "implement", Attempt = 1, Paths = ["docs/notes.md"] },
        new StepFinished { StepId = "implement", Attempt = 1, Succeeded = false, Result = "scope violation: docs/notes.md" },
        new StepStarted { StepId = "implement", Attempt = 2, BaseCommit = "aaaaaaaa00000000", Model = "model-strong" },
        new AgentOutput { StepId = "implement", Attempt = 2, Kind = "text", Text = "Second go." },
        new UsageReported { StepId = "implement", Attempt = 2, InputTokens = 100, OutputTokens = 25 },
        new StepFinished { StepId = "implement", Attempt = 2, Succeeded = true, Commit = "bbbbbbbb11111111", Result = "Added the greeting." },
        new StepStarted { StepId = "check", Attempt = 1, BaseCommit = "bbbbbbbb11111111" },
        new CheckResult { StepId = "check", Attempt = 1, Name = "build", ExitCode = 0, Output = "built" },
        new CheckResult { StepId = "check", Attempt = 1, Name = "test", ExitCode = 3, Output = $"1 test failed {Markup}" },
        new StepFinished { StepId = "check", Attempt = 1, Succeeded = false, Result = "check failed: test" },
        new LoopIteration { From = "check", BackTo = "implement", Count = 1 },
        new StepStarted { StepId = "implement", Attempt = 3, BaseCommit = "bbbbbbbb11111111", Model = "model-strong" },
        new StepFinished { StepId = "implement", Attempt = 3, Succeeded = true, Commit = "cccccccc22222222", Result = "Fixed the test." },
        new StepStarted { StepId = "check", Attempt = 2, BaseCommit = "cccccccc22222222" },
        new CheckResult { StepId = "check", Attempt = 2, Name = "build", ExitCode = 0 },
        new CheckResult { StepId = "check", Attempt = 2, Name = "test", ExitCode = 0 },
        new StepFinished { StepId = "check", Attempt = 2, Succeeded = true, Result = "checks passed" },
        new StepStarted { StepId = "review", Attempt = 1, BaseCommit = "cccccccc22222222", Model = "model-verifier" },
        new UsageReported { StepId = "review", Attempt = 1, InputTokens = 200, OutputTokens = 25 },
        new StepFinished { StepId = "review", Attempt = 1, Succeeded = true, Result = "Correct and complete." },
        new GateOpened { StepId = "approve" },
        new SummaryRecorded { Commit = "dddddddd33333333" },
    ];

    public static RunView Build(string runId, params RunEvent[] events) =>
        RunView.Build(runId, Reviewed, [.. events.Select((e, i) => e with { Seq = i + 1, At = Start.AddSeconds(i * 10) })]) with { Repository = FakeFeed.Demo };

    public static RunView AtGate(string runId = "20261125-0900-reviewed", string task = "Add a greeting") => Build(runId, ToTheGate(runId, task));

    public static RunView Running(string runId = "20261125-0930-reviewed", int said = 2) => Build(runId,
    [
        Started(runId, "Fix the importer", 0),
        new StepStarted { StepId = "implement", Attempt = 1, BaseCommit = "aaaaaaaa00000000", Model = "model-strong" },
        .. Enumerable.Range(1, said).Select(i => new AgentOutput { StepId = "implement", Attempt = 1, Kind = "text", Text = $"saying {i}" }),
    ]);

    public static RunView Approved(string runId = "20261125-0800-reviewed") => Build(runId,
    [
        .. ToTheGate(runId),
        new GateDecided { StepId = "approve", Approved = true, By = "Sean", Reason = "Looks right." },
        new RunFinished { Outcome = RunOutcome.Approved },
        new OutcomeRecorded { Commit = "eeeeeeee44444444" },
    ]);

    public static RunView Rejected(string runId = "20261125-0700-reviewed") => Build(runId,
    [
        .. ToTheGate(runId),
        new GateDecided { StepId = "approve", Approved = false, By = "Sean", Reason = $"Not wanted. {Markup}" },
        new RunFinished { Outcome = RunOutcome.Rejected },
        new OutcomeRecorded(),
    ]);

    public static RunView GateOpenedTwice(string runId = "20261125-0400-reviewed") => Build(runId, [.. ToTheGate(runId), new GateOpened { StepId = "approve" }]);

    public static RunView Escalated(string runId = "20261125-0600-reviewed") => Build(runId,
    [
        .. ToTheGate(runId)[..17],
        new Escalated { StepId = "check", Reason = "Step 'check' failed and its loop limit is used up." },
        new RunFinished { Outcome = RunOutcome.Escalated },
    ]);

    public static RunView OverBudget(string runId = "20261125-0500-reviewed") => Build(runId,
    [
        .. ToTheGate(runId, budget: 500)[..18],
        new BudgetExceeded { Used = 575, Budget = 500 },
        new RunFinished { Outcome = RunOutcome.BudgetExceeded },
    ]);
}
