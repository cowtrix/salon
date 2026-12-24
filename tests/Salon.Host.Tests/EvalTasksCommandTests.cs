using System.Text.Json;
using Salon.Cli;
using Salon.Engine.Tests;
using Salon.Eval;
using Salon.Providers;
using Salon.Providers.Fake;
using Salon.SourceControl;
using Salon.SourceControl.Simulated;

namespace Salon.Host.Tests;

/// <summary>A folder with one task case, and <c>salon eval</c> run on it.</summary>
public abstract class EvalTasksCase : IDisposable
{
    protected readonly string Root = Directory.CreateTempSubdirectory("salon-eval-tasks-").FullName;
    protected readonly StringWriter Out = new();
    protected readonly StringWriter Error = new();
    protected readonly Dictionary<string, string> Environment = [];
    protected FakeProvider? Fake;
    protected FakeAttempt Implement = new() { Files = { ["src/answer.txt"] = "fixed\n" }, InputTokens = 60 };

    protected EvalTasksCase(string check, params string[] known)
    {
        Write("docs/salon/salon.json", """{ "models": { "strong": "one", "verifier": "two" } }""");
        Write("cases/repository/salon-config.json", JsonSerializer.Serialize(new { checks = new { build = new { run = check }, test = new { run = check } } }));
        Write("cases/repository/README.md", "readme\n");
        Write("cases/answer/unused.txt", "");
        Write("cases/one.case.json", $$"""
            { "kind": "task", "tag": "regression", "tokens": 100, "description": "Fix it.", "repository": "repository", "answer": "answer",
              "uses": ["repository", "answer"], "run": {{JsonSerializer.Serialize(known)}} }
            """);
    }

    public virtual void Dispose()
    {
        Directory.Delete(Root, recursive: true);
        GC.SuppressFinalize(this);
    }

    protected void Write(string relative, string text)
    {
        var path = Path.Combine(Root, relative);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, text);
    }

    private protected abstract ISourceControl SourceControl { get; }

    private protected abstract IFixtureRepositories Fixtures { get; }

    protected Task<int> Eval(params string[] args) => new EvalCommand(SourceControl, TestEngine.Evals(SourceControl), new EvalWorld
    {
        Root = () => Root,
        Out = Out,
        Error = Error,
        Variable = Environment.GetValueOrDefault,
        Providers = ProviderRegistrations.Shipped,
        Provider = (_, _) => Fake = new FakeProvider(new FakeScript { Steps = { ["implement"] = [Implement] } }),
        Serving = () => throw new InvalidOperationException("The fake needs nothing served."),
        Salon = _ => ("abc", false),
        CasesFolder = Path.Combine(Root, "cases"),
        Fixtures = Fixtures,
        // The machine's local time, which is not UTC.
        Now = () => new DateTimeOffset(2026, 12, 5, 12, 0, 0, TimeSpan.FromHours(2)),
    }).RunAsync(args);

    protected IReadOnlyList<EvalResult> Saved() => new RunResults(Root, "20261205-120000").Read();
}

public sealed class EvalTasksCommandTests : EvalTasksCase
{
    private readonly SimulatedSourceControl _simulation = new();

    // The simulation is in this process's memory, so neither the checks nor the known answer may be git's.
    public EvalTasksCommandTests()
        : base("exit 0", OperatingSystem.IsWindows() ? ["findstr", "fixed", @"src\answer.txt"] : ["grep", "-q", "fixed", "src/answer.txt"])
    {
    }

    public override void Dispose()
    {
        _simulation.Dispose();
        base.Dispose();
    }

    private protected override ISourceControl SourceControl => _simulation;

    private protected override IFixtureRepositories Fixtures => new Simulated(_simulation);

    // The checks and the known answer are processes.
    [Fact]
    [Trait("Tier", "process")]
    public async Task No_task_is_started_past_the_cap_and_a_resumed_run_makes_only_what_is_missing()
    {
        Assert.Equal(Program.BudgetExceeded, await Eval("tasks", "--provider", "fake", "--budget", "10", "--repeats", "2"));
        Assert.Single(Saved());

        Assert.Equal(Program.Ok, await Eval("tasks", "--provider", "fake", "--budget", "1000", "--repeats", "2", "--resume", "20261205-120000"));
        Assert.Equal([1, 2], Saved().Select(r => r.Repeat));
        Assert.All(Saved(), r => Assert.True(r.Outcome == EvalOutcome.Pass, r.Detail));
        Assert.Contains("1 repeat(s) to run; 1 held by saved results.", Out.ToString());
    }

    [Fact]
    public async Task A_task_eval_charges_the_model_of_the_named_provider()
    {
        Write("docs/salon/salon.json", """
            { "providers": { "fake": { "models": { "strong": { "id": "one", "weight": 0.5 }, "verifier": "two" } } } }
            """);
        Implement = new FakeAttempt { NoAnswer = true, InputTokens = 60 };

        await Eval("tasks", "--provider", "fake", "--budget", "1000", "--repeats", "1");

        Assert.Equal(30, Assert.Single(Saved()).Tokens);
    }

    [Fact]
    public async Task A_task_eval_on_a_model_with_an_effort_sends_it_and_saves_it()
    {
        Write("docs/salon/salon.json", """{ "models": { "strong": { "id": "one", "effort": "high" }, "verifier": "two" } }""");
        Implement = new FakeAttempt { NoAnswer = true, InputTokens = 60 };

        await Eval("tasks", "--provider", "fake", "--budget", "1000", "--repeats", "1");

        Assert.Equal("strong=high", Assert.Single(Saved()).Source.Effort);
        Assert.Equal("high", Assert.Single(Fake!.Requests, r => r.StepId == "implement").Effort);
        Assert.Contains("on strong=one, verifier=two at strong=high (fake).", Out.ToString());
    }

    [Fact]
    public async Task A_task_whose_agent_gives_no_answer_is_blocked()
    {
        Implement = new FakeAttempt { NoAnswer = true };

        await Eval("tasks", "--provider", "fake", "--budget", "1000", "--repeats", "1");

        var saved = Assert.Single(Saved());
        Assert.Equal(EvalOutcome.Blocked, saved.Outcome);
        Assert.Equal(TimeSpan.Zero, saved.At.Offset);
    }

    [Fact]
    public async Task No_further_task_is_started_at_the_providers_limit()
    {
        Implement = new FakeAttempt { Limit = new FakeLimit() };

        Assert.Equal(Program.ProviderLimit, await Eval("tasks", "--provider", "fake", "--budget", "1000", "--repeats", "2"));

        Assert.Equal(EvalOutcome.Blocked, Assert.Single(Saved()).Outcome);
    }

    [Fact]
    public async Task Tasks_need_a_cap()
    {
        Assert.Equal(Program.Invalid, await Eval("tasks", "--provider", "fake"));
        Assert.Contains("--budget", Error.ToString());
    }

    [Fact]
    public async Task Tasks_are_refused_inside_a_tasks_step()
    {
        Environment[StepMark.Variable] = StepMark.Value;

        Assert.Equal(Program.SetupFailed, await Eval("tasks", "--provider", "fake", "--budget", "1000"));
        Assert.False(Directory.Exists(Path.Combine(Root, "evals")));
    }

    private sealed class Simulated(SimulatedSourceControl simulation) : IFixtureRepositories
    {
        public void Make(string folder) => simulation.AddRepository(
            folder,
            Directory.EnumerateFiles(folder, "*", SearchOption.AllDirectories)
                .ToDictionary(file => Path.GetRelativePath(folder, file), File.ReadAllText),
            new Signature("salon eval", "eval@salon.invalid"));
    }
}

// What `salon eval` runs on: the fixture made a repository by git, and the known answer checked out of it.
public sealed class EvalTasksOnGitCommandTests() : EvalTasksCase("git --version", "git", "grep", "-q", "fixed", "--", "src")
{
    private protected override ISourceControl SourceControl => RealGit.Source;

    private protected override IFixtureRepositories Fixtures => new GitFixtureRepositories();

    [Fact]
    [Trait("Tier", "process")]
    public async Task A_task_run_to_its_gate_is_saved_with_its_columns_and_the_models_that_ran()
    {
        Assert.Equal(Program.Ok, await Eval("tasks", "--provider", "fake", "--budget", "1000", "--repeats", "1"));

        var result = Assert.Single(Saved());
        Assert.True(result.Outcome == EvalOutcome.Pass, result.Detail);
        Assert.Equal("strong=one, verifier=two", result.Source.Model);
        Assert.True(result.Columns!.KnownAnswer);
        Assert.Equal(["build pass", "test pass"], result.Columns.Checks);
        Assert.Equal(["review pass"], result.Columns.Reviews);
        Assert.Contains("known answer: pass", Out.ToString());
    }
}
