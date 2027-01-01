using Microsoft.Extensions.DependencyInjection;
using Salon.Core;

namespace Salon.UI.Tests;

/// <summary>A feed a test fills by hand.</summary>
internal sealed class FakeFeed : ITaskFeed
{
    public event Action? Changed;

    public const string Demo = "demo";

    public const string DemoPath = @"C:\work\demo";

    public IReadOnlyList<RepositoryPlan> Plans { get; set; } = [];

    public IReadOnlyList<RepositoryView> Repositories { get; set; } = [new(Demo, DemoPath)];

    public string? Problem { get; set; }

    public IReadOnlyList<TaskView> Tasks { get; private set; } = [];

    public IReadOnlyList<TaskView> Archived { get; set; } = [];

    /// <summary>By task id, for the tasks of <see cref="Demo"/>.</summary>
    public Dictionary<string, string?> Changes { get; } = [];

    public Dictionary<(string TaskId, string FileName), string> Records { get; } = [];

    public int Listeners => Changed?.GetInvocationList().Length ?? 0;

    public TaskView? Find(string repository, string taskId) => Tasks.FirstOrDefault(r => r.Repository == repository && r.TaskId == taskId);

    public Task<TaskView?> WholeAsync(string repository, string taskId) => Task.FromResult(Find(repository, taskId));

    public Task<string?> ChangeAsync(string repository, string taskId) =>
        Task.FromResult(repository == Demo ? Changes.GetValueOrDefault(taskId) : null);

    public Task<string?> RecordAsync(string repository, string taskId, string fileName) =>
        Task.FromResult(repository == Demo ? Records.GetValueOrDefault((taskId, fileName)) : null);

    public FakeFeed With(params TaskView[] tasks)
    {
        Tasks = tasks;
        return this;
    }

    public void Publish(params TaskView[] tasks)
    {
        Tasks = tasks;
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

    private static TaskStarted Started(string taskId, string description, long budget) => new()
    {
        TaskId = taskId,
        WorkflowId = "reviewed",
        BaseCommit = "aaaaaaaa00000000",
        TaskBranch = $"salon/{taskId}",
        Description = description,
        Budget = budget,
        Models = new Dictionary<string, string> { ["strong"] = "model-strong", ["verifier"] = "model-verifier" },
    };

    /// <summary>A failed check, a second attempt that wrote outside its scope and was compressed, then a clean pass to the gate.</summary>
    internal static TaskEvent[] ToTheGate(string taskId, string description = "Add a greeting", long budget = 1000) =>
    [
        Started(taskId, description, budget),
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

    public static TaskView Build(string taskId, params TaskEvent[] events) =>
        TaskView.Build(taskId, Reviewed, [.. events.Select((e, i) => e with { Seq = i + 1, At = Start.AddSeconds(i * 10) })], weights: new SalonConfig()) with { Repository = FakeFeed.Demo };

    public static TaskView AtGate(string taskId = "20261125-0900-reviewed", string description = "Add a greeting") => Build(taskId, ToTheGate(taskId, description));

    public static TaskView Running(string taskId = "20261125-0930-reviewed", int said = 2) => Build(taskId,
    [
        Started(taskId, "Fix the importer", 0),
        new StepStarted { StepId = "implement", Attempt = 1, BaseCommit = "aaaaaaaa00000000", Model = "model-strong" },
        .. Enumerable.Range(1, said).Select(i => new AgentOutput { StepId = "implement", Attempt = 1, Kind = "text", Text = $"saying {i}" }),
    ]);

    /// <summary>A task whose first step is under way, with what happened in it since it started.</summary>
    public static TaskView RunningThen(params TaskEvent[] since) => Build("20261125-0930-reviewed",
    [
        Started("20261125-0930-reviewed", "Fix the importer", 0),
        new StepStarted { StepId = "implement", Attempt = 1, BaseCommit = "aaaaaaaa00000000", Model = "model-strong" },
        .. since,
    ]);

    /// <summary>A task whose process died, was taken up, and died again during its first step.</summary>
    public static TaskView StalledTwice() => Build("20261125-0930-reviewed",
    [
        Started("20261125-0930-reviewed", "Fix the importer", 0),
        new StepStarted { StepId = "implement", Attempt = 1, BaseCommit = "aaaaaaaa00000000", Model = "model-strong" },
        new DriverDied(),
    ]);

    public static TaskView StoppedBetweenSteps(string taskId = "20261125-0930-reviewed") => Build(taskId,
    [
        Started(taskId, "Fix the importer", 0),
        new StepStarted { StepId = "implement", Attempt = 1, BaseCommit = "aaaaaaaa00000000", Model = "model-strong" },
        new StepFinished { StepId = "implement", Attempt = 1, Succeeded = true, Commit = "bbbbbbbb11111111", Result = "Done." },
    ]);

    public static TaskView Approved(string taskId = "20261125-0800-reviewed") => Build(taskId,
    [
        .. ToTheGate(taskId),
        new GateDecided { StepId = "approve", Approved = true, By = "Sean", Reason = "Looks right." },
        new TaskFinished { Outcome = TaskOutcome.Approved },
        new OutcomeRecorded { Commit = "eeeeeeee44444444" },
    ]);

    public static TaskView Rejected(string taskId = "20261125-0700-reviewed") => Build(taskId,
    [
        .. ToTheGate(taskId),
        new GateDecided { StepId = "approve", Approved = false, By = "Sean", Reason = $"Not wanted. {Markup}" },
        new TaskFinished { Outcome = TaskOutcome.Rejected },
        new OutcomeRecorded(),
    ]);

    public static TaskView GateOpenedTwice(string taskId = "20261125-0400-reviewed") => Build(taskId, [.. ToTheGate(taskId), new GateOpened { StepId = "approve" }]);

    public static TaskView Escalated(string taskId = "20261125-0600-reviewed") => Build(taskId,
    [
        .. ToTheGate(taskId)[..17],
        new Escalated { StepId = "check", Reason = "Loop limit of 3 used up" },
    ]);

    public static TaskView EscalatedAndEnded(string taskId = "20261125-0610-reviewed") => Build(taskId,
    [
        .. ToTheGate(taskId)[..17],
        new Escalated { StepId = "check", Reason = "Loop limit of 3 used up" },
        new GivenUp { By = "Sean" },
        new TaskFinished { Outcome = TaskOutcome.Escalated },
    ]);

    public static TaskView OverBudget(string taskId = "20261125-0500-reviewed") => Build(taskId,
    [
        .. ToTheGate(taskId, budget: 500)[..18],
        new BudgetExceeded { Used = 575, Budget = 500 },
    ]);

    public static TaskView OverBudgetAndEnded(string taskId = "20261125-0510-reviewed") => Build(taskId,
    [
        .. ToTheGate(taskId, budget: 500)[..18],
        new BudgetExceeded { Used = 575, Budget = 500 },
        new GivenUp { By = "Sean" },
        new TaskFinished { Outcome = TaskOutcome.BudgetExceeded },
    ]);
}

internal static class WorldServices
{
    /// <summary>The world as tasks give it, and the session of one person, over a task feed.</summary>
    public static void AddWorld(this IServiceCollection services, ITaskFeed feed)
    {
        services.AddSingleton<IWorldFeed>(new TaskWorldFeed(feed));
        services.AddSingleton<WorldSession>();
    }
}
