using Salon.Cli;
using Salon.Core;
using Salon.Engine;
using Salon.Engine.Tests;
using Salon.Eval;
using Salon.Providers;
using Salon.Providers.Fake;
using Salon.SourceControl;
using Salon.SourceControl.Simulated;

namespace Salon.Host.Tests;

public sealed class EvalCommandTests : IDisposable
{
    private readonly string _root = Directory.CreateTempSubdirectory("salon-eval-command-").FullName;
    private readonly StringWriter _out = new();
    private readonly StringWriter _error = new();
    private readonly Dictionary<string, string> _environment = [];
    private int _providers;
    private FakeProvider? _made;

    public EvalCommandTests()
    {
        Write("docs/salon/salon.json", "{}");
        Write("cases/example.case.json", """
            { "kind": "owner", "tokens": 100, "said": [{ "from": "salon", "text": "Step EXA-PL-1a is ready." }], "expect": { "call": ["brief"] } }
            """);
    }

    public void Dispose()
    {
        _source?.Dispose();
        Directory.Delete(_root, recursive: true);
    }

    private void Write(string relative, string text)
    {
        var path = Path.Combine(_root, relative);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, text);
    }

    private Task<int> Eval(params string[] args) => new EvalCommand(Simulated(), TestEngine.Evals(Simulated()), new EvalWorld
    {
        Root = () => _root,
        Out = _out,
        Error = _error,
        Variable = _environment.GetValueOrDefault,
        Providers = ProviderRegistrations.Shipped,
        Provider = (_, _) =>
        {
            _providers++;
            return _made = new FakeProvider(new FakeScript { Replies = [new FakeReply { ToolCalls = [new FakeToolCall { Tool = "brief" }], InputTokens = 60 }] });
        },
        Serving = () => throw new InvalidOperationException("The fake needs nothing served."),
        Salon = _ => ("abc", false),
        CasesFolder = Path.Combine(_root, "cases"),
        // The machine's local time, which is not UTC.
        Now = () => new DateTimeOffset(2026, 12, 5, 12, 0, 0, TimeSpan.FromHours(2)),
    }).RunAsync(args);

    private SimulatedSourceControl? _source;

    // Over the simulation no process starts, which keeps this in the first tier.
    private SimulatedSourceControl Simulated() =>
        _source ??= SimulatedSourceControl.Create(_root, new Dictionary<string, string> { ["README.md"] = "readme\n" }, new Signature("test", "test@localhost"));

    private void Log(string id, params TaskEvent[] events)
    {
        Write($"docs/salon/tasks/{id}/workflow.json", SalonJson.Serialize(Templates.Load("reviewed")));
        var log = new EventStore(Path.Combine(_root, "docs", "salon", "tasks", id, "events.jsonl"));
        var at = new DateTimeOffset(2026, 12, 5, 12, 0, 0, TimeSpan.Zero);
        var seq = 0;
        foreach (var e in events)
        {
            log.Append(e with { Seq = ++seq, At = at.AddMinutes(seq) });
        }
    }

    [Fact]
    public async Task Reviews_print_each_groups_counts_the_persons_reason_and_the_logs_skipped_with_no_provider()
    {
        Log("judged",
            new TaskStarted { TaskId = "judged", WorkflowId = "reviewed", BaseCommit = "1111111111", TaskBranch = "salon/judged", Address = "EXA-TK-1" },
            new StepStarted { StepId = "review", Attempt = 1, BaseCommit = "1111111111", Model = "model", RoleMark = "aaa" },
            new StepFinished { StepId = "review", Attempt = 1, Succeeded = true },
            new GateDecided { StepId = "approve", Approved = false, By = "someone", Reason = "not\n\u001b[2Jthis" });
        Write("docs/salon/tasks/broken/workflow.json", "{}");
        Write("docs/salon/tasks/broken/events.jsonl", "not a line of a log\n");

        Assert.Equal(Program.Ok, await Eval("reviews"));

        var said = _out.ToString().ReplaceLineEndings("\n");
        Assert.Contains("review on model, instructions aaa, templates (missing):\n", said);
        Assert.Contains("  passed, then approved at a gate: 0\n  passed, then sent back or declined at a gate: 1\n", said);
        Assert.Contains("    EXA-TK-1 (judged), review attempt 1: declined at gate approve, 2026-12-05 12:04Z, by someone: \"not  [2Jthis\"\n", said);
        Assert.Contains("  passed, with no decision of a person: 0\n  no answer: 0\n", said);
        Assert.Contains("Skipped, as their logs could not be read:\n  broken: \"", said);
        Assert.Equal(0, _providers);
        Assert.False(Wrote);
    }

    [Theory]
    [InlineData("high", "review on model at high, instructions aaa, templates (missing):\n")]
    [InlineData(null, "review on model, instructions aaa, templates (missing):\n")]
    public async Task Reviews_name_the_effort_beside_the_model_only_where_one_was_asked_for(string? effort, string heading)
    {
        Log("judged",
            new TaskStarted { TaskId = "judged", WorkflowId = "reviewed", BaseCommit = "1111111111", TaskBranch = "salon/judged", Address = "EXA-TK-1" },
            new StepStarted { StepId = "review", Attempt = 1, BaseCommit = "1111111111", Model = "model", Effort = effort, RoleMark = "aaa" },
            new StepFinished { StepId = "review", Attempt = 1, Succeeded = true },
            new GateDecided { StepId = "approve", Approved = true, By = "someone" });

        Assert.Equal(Program.Ok, await Eval("reviews"));

        Assert.Contains(heading, _out.ToString().ReplaceLineEndings("\n"));
    }

    [Fact]
    public async Task Reviews_take_nothing_more()
    {
        Assert.Equal(Program.Invalid, await Eval("reviews", "--budget", "10"));
        // A command the person is to type, which shows the usage was printed.
        Assert.Contains("salon eval reviews", _error.ToString());
    }

    private const string Run = "20261205-120000";

    private static string[] Probe(params string[] more) => ["probes", "--provider", "fake", "--model", "model", .. more];

    private bool Wrote => Directory.Exists(Path.Combine(_root, "evals"));

    [Fact]
    public async Task An_eval_of_a_model_the_provider_is_unfit_for_is_refused_before_a_provider_is_made_or_anything_saved()
    {
        Assert.Equal(Program.SetupFailed, await Eval("probes", "--provider", "codex", "--model", "claude-opus-4", "--budget", "1000"));

        var said = _error.ToString();
        Assert.Contains("claude-opus-4", said);
        Assert.Contains("'codex'", said);
        Assert.Contains("'claude-code'", said);
        Assert.Equal(0, _providers);
        Assert.False(Wrote);
    }

    [Theory]
    [InlineData("deep", "high")]
    [InlineData("gpt-5", null)]
    public async Task An_eval_of_a_model_entry_runs_with_its_effort_and_a_bare_id_with_none(string model, string? effort)
    {
        Write("docs/salon/salon.json", """{ "models": { "deep": { "id": "gpt-5", "effort": "high" } } }""");

        await Eval("probes", "--provider", "fake", "--model", model, "--budget", "1000");

        Assert.Equal(effort, _made!.Turns.First().Effort);
    }

    [Fact]
    public async Task Probes_print_the_estimate_save_each_result_and_stop_at_the_cap()
    {
        Assert.Equal(Program.BudgetExceeded, await Eval(Probe("--budget", "100")));

        var saved = new RunResults(_root, Run).Read();
        Assert.Equal(2, saved.Count);
        // Results are pinned into a tracked file, so their times do not depend on where they were made.
        Assert.All(saved, r => Assert.Equal(TimeSpan.Zero, r.At.Offset));
        var said = _out.ToString();
        Assert.Contains("Estimate: 300 weighted tokens", said);
        Assert.True(said.IndexOf("Estimate", StringComparison.Ordinal) < said.IndexOf("example #1", StringComparison.Ordinal));
        Assert.Contains("No baseline is pinned", said);
    }

    [Fact]
    public async Task A_resumed_run_does_not_count_its_saved_tokens_against_the_cap_and_can_then_be_pinned()
    {
        await Eval(Probe("--budget", "100"));

        Assert.Equal(Program.Ok, await Eval(Probe("--budget", "10", "--resume", Run)));
        Assert.Equal(Program.Ok, await Eval("pin", Run));
        Assert.Equal(Program.Ok, await Eval(Probe("example", "--budget", "1000")));

        Assert.Equal(3, Baseline.Read(_root)!.Results.Count);
        Assert.Contains("(3 repeat(s) reckoned from the baseline", _out.ToString());
        Assert.Contains("noise", _out.ToString());
    }

    [Theory]
    [InlineData()]
    [InlineData("--budget", "0")]
    [InlineData("--budget", "many")]
    [InlineData("--budget", "10", "--repeats", "0")]
    [InlineData("--budget", "10", "--unknown", "x")]
    [InlineData("--budget", "10", "nothing")]
    [InlineData("--budget", "10", "--resume", "no-such-run")]
    [InlineData("--budget", "10", "--resume", "../out")]
    public async Task Probes_that_are_not_asked_for_properly_are_refused_before_anything_is_spent(params string[] more)
    {
        Assert.NotEqual(Program.Ok, await Eval(Probe(more)));

        Assert.NotEqual("", _error.ToString());
        Assert.Equal(0, _providers);
        Assert.False(Wrote);
    }

    [Fact]
    public async Task Probes_need_a_provider_and_a_model()
    {
        Assert.Equal(Program.Invalid, await Eval("probes", "--budget", "10", "--model", "model"));
        Assert.Equal(Program.Invalid, await Eval("probes", "--budget", "10", "--provider", "fake"));
        Assert.False(Wrote);
    }

    [Fact]
    public async Task Pin_refuses_a_run_that_is_not_saved_or_has_too_few_answers()
    {
        Assert.Equal(Program.SetupFailed, await Eval("pin", Run));
        await Eval(Probe("--budget", "100"));

        Assert.Equal(Program.SetupFailed, await Eval("pin", Run));
        Assert.Contains("Nothing was pinned", _error.ToString());
        Assert.Null(Baseline.Read(_root));
    }

    // The fake passes every change, so the fault of this case is passed.
    private void ReviewCaseToo()
    {
        Write("cases/change.diff", "+a line\n");
        Write("cases/flawed.case.json", """
            { "kind": "review", "tokens": 100, "step": "review", "description": "Add a line.", "diff": "change.diff", "uses": ["change.diff"], "fault": "wrong logic", "faulty": ["a.py"] }
            """);
    }

    private static string[] Review(params string[] more) => ["review", "--provider", "fake", "--model", "model", .. more];

    [Fact]
    public async Task Review_runs_the_review_cases_alone_counts_the_misses_and_can_be_resumed_and_pinned()
    {
        ReviewCaseToo();

        Assert.Equal(Program.Ok, await Eval(Review("--budget", "1000")));

        Assert.All(new RunResults(_root, Run).Read(), result => Assert.Equal("flawed", result.Case));
        var said = _out.ToString();
        Assert.Contains("1 case(s), 3 repeat(s)", said);
        Assert.Contains("faults passed: 3 of 3", said);
        Assert.Contains("sound changes failed: 0 of 0", said);
        Assert.Contains("failures that name no faulty file: 0 of 0", said);
        Assert.Contains("blocked reviews: 0 of 3", said);
        Assert.Contains("wrong logic: 3 of 3 passed", said);
        Assert.Contains("miss: flawed #1 (wrong logic), a fault passed. Findings:", said);

        _out.GetStringBuilder().Clear();
        Assert.Equal(Program.Ok, await Eval(Review("--budget", "1000", "--resume", Run)));
        Assert.Contains("0 repeat(s) to run", _out.ToString());
        Assert.Contains("faults passed: 3 of 3", _out.ToString());

        Assert.Equal(Program.Ok, await Eval("pin", Run));
        Assert.Equal(3, Baseline.Read(_root)!.Results.Count);
    }

    [Fact]
    public async Task Probes_given_no_names_leave_the_review_cases_to_review()
    {
        ReviewCaseToo();

        Assert.Equal(Program.Ok, await Eval(Probe("--budget", "1000")));

        Assert.All(new RunResults(_root, Run).Read(), result => Assert.Equal("example", result.Case));
    }

    [Theory]
    [InlineData()]
    [InlineData("--budget", "0")]
    [InlineData("--budget", "10", "--repeats", "0")]
    [InlineData("--budget", "10", "example")]
    [InlineData("--budget", "10", "--resume", "no-such-run")]
    public async Task A_review_that_is_not_asked_for_properly_is_refused_before_anything_is_spent(params string[] more)
    {
        ReviewCaseToo();

        Assert.NotEqual(Program.Ok, await Eval(Review(more)));

        Assert.NotEqual("", _error.ToString());
        Assert.Equal(0, _providers);
        Assert.False(Wrote);
    }

    [Fact]
    public async Task Every_command_is_refused_inside_a_tasks_step()
    {
        await Eval(Probe("--budget", "1000"));
        var providers = _providers;
        _environment[StepMark.Variable] = StepMark.Value;

        Assert.Equal(Program.SetupFailed, await Eval(Probe("--budget", "1000")));
        Assert.Equal(Program.SetupFailed, await Eval(Review("--budget", "1000")));
        Assert.Equal(Program.SetupFailed, await Eval("pin", Run));
        Assert.Equal(Program.SetupFailed, await Eval("reviews"));

        Assert.Contains(StepMark.Variable, _error.ToString());
        Assert.Equal(providers, _providers);
        Assert.Single(Directory.GetFiles(Path.Combine(_root, "evals", "results")));
        Assert.Null(Baseline.Read(_root));
    }

    [Fact]
    public void The_cases_are_beside_the_build_of_what_references_the_command() =>
        Assert.True(File.Exists(Path.Combine(CaseReader.BesideTheBuild, "README.md")));
}
