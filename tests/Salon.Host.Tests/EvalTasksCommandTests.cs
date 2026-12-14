using Salon.Cli;
using Salon.Eval;
using Salon.Providers;
using Salon.Providers.Fake;

namespace Salon.Host.Tests;

public sealed class EvalTasksCommandTests : IDisposable
{
    private readonly string _root = Directory.CreateTempSubdirectory("salon-eval-tasks-").FullName;
    private readonly StringWriter _out = new();
    private readonly StringWriter _error = new();
    private readonly Dictionary<string, string> _environment = [];
    private FakeAttempt _implement = new() { Files = { ["src/answer.txt"] = "fixed\n" }, InputTokens = 60 };

    public EvalTasksCommandTests()
    {
        Write("docs/salon/salon.json", """{ "models": { "strong": "one", "verifier": "two" } }""");
        Write("cases/repository/salon-config.json", """{ "checks": { "build": { "run": "git --version" }, "test": { "run": "git --version" } } }""");
        Write("cases/repository/README.md", "readme\n");
        Write("cases/answer/unused.txt", "");
        Write("cases/one.case.json", """
            { "kind": "task", "tag": "regression", "tokens": 100, "description": "Fix it.", "repository": "repository", "answer": "answer",
              "uses": ["repository", "answer"], "run": ["git", "grep", "-q", "fixed", "--", "src"] }
            """);
    }

    public void Dispose() => Directory.Delete(_root, recursive: true);

    private void Write(string relative, string text)
    {
        var path = Path.Combine(_root, relative);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, text);
    }

    private Task<int> Eval(params string[] args) => new EvalCommand(RealGit.Source, new EvalWorld
    {
        Root = () => _root,
        Out = _out,
        Error = _error,
        Variable = _environment.GetValueOrDefault,
        Provider = (_, _) => new FakeProvider(new FakeScript { Steps = { ["implement"] = [_implement] } }),
        Serving = () => throw new InvalidOperationException("The fake needs nothing served."),
        Salon = _ => ("abc", false),
        CasesFolder = Path.Combine(_root, "cases"),
        Now = () => new DateTimeOffset(2026, 12, 5, 12, 0, 0, TimeSpan.Zero),
    }).RunAsync(args);

    private IReadOnlyList<EvalResult> Saved() => new RunResults(_root, "20261205-120000").Read();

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
        Assert.Contains("known answer: pass", _out.ToString());
    }

    [Fact]
    [Trait("Tier", "process")]
    public async Task No_task_is_started_past_the_cap_and_a_resumed_run_makes_only_what_is_missing()
    {
        Assert.Equal(Program.BudgetExceeded, await Eval("tasks", "--provider", "fake", "--budget", "10", "--repeats", "2"));
        Assert.Single(Saved());

        Assert.Equal(Program.Ok, await Eval("tasks", "--provider", "fake", "--budget", "1000", "--repeats", "2", "--resume", "20261205-120000"));
        Assert.Equal([1, 2], Saved().Select(r => r.Repeat));
        Assert.Contains("1 repeat(s) to run; 1 held by saved results.", _out.ToString());
    }

    [Fact]
    [Trait("Tier", "process")]
    public async Task A_task_whose_agent_gives_no_answer_is_blocked()
    {
        _implement = new FakeAttempt { NoAnswer = true };

        await Eval("tasks", "--provider", "fake", "--budget", "1000", "--repeats", "1");

        Assert.Equal(EvalOutcome.Blocked, Assert.Single(Saved()).Outcome);
    }

    [Fact]
    [Trait("Tier", "process")]
    public async Task No_further_task_is_started_at_the_providers_limit()
    {
        _implement = new FakeAttempt { Limit = new FakeLimit() };

        Assert.Equal(Program.ProviderLimit, await Eval("tasks", "--provider", "fake", "--budget", "1000", "--repeats", "2"));

        Assert.Equal(EvalOutcome.Blocked, Assert.Single(Saved()).Outcome);
    }

    [Fact]
    public async Task Tasks_need_a_cap()
    {
        Assert.Equal(Program.Invalid, await Eval("tasks", "--provider", "fake"));
        Assert.Contains("--budget", _error.ToString());
    }

    [Fact]
    public async Task Tasks_are_refused_inside_a_tasks_step()
    {
        _environment[StepMark.Variable] = StepMark.Value;

        Assert.Equal(Program.SetupFailed, await Eval("tasks", "--provider", "fake", "--budget", "1000"));
        Assert.False(Directory.Exists(Path.Combine(_root, "evals")));
    }
}
