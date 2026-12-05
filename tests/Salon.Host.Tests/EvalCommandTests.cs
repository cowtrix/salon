using Salon.Cli;
using Salon.Eval;
using Salon.Providers;
using Salon.Providers.Fake;

namespace Salon.Host.Tests;

public sealed class EvalCommandTests : IDisposable
{
    private readonly string _root = Directory.CreateTempSubdirectory("salon-eval-command-").FullName;
    private readonly StringWriter _out = new();
    private readonly StringWriter _error = new();
    private readonly Dictionary<string, string> _environment = [];
    private int _providers;

    public EvalCommandTests()
    {
        Write("docs/salon/salon.json", "{}");
        Write("cases/example.case.json", """
            { "kind": "owner", "tokens": 100, "said": [{ "from": "salon", "text": "Step EXA-PL-1a is ready." }], "expect": { "call": ["brief"] } }
            """);
    }

    public void Dispose() => Directory.Delete(_root, recursive: true);

    private void Write(string relative, string text)
    {
        var path = Path.Combine(_root, relative);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, text);
    }

    private Task<int> Eval(params string[] args) => EvalCommand.RunAsync(args, new EvalWorld
    {
        Root = () => _root,
        Out = _out,
        Error = _error,
        Variable = _environment.GetValueOrDefault,
        Provider = (_, _) =>
        {
            _providers++;
            return new FakeProvider(new FakeScript { Replies = [new FakeReply { ToolCalls = [new FakeToolCall { Tool = "brief" }], InputTokens = 60 }] });
        },
        Serving = () => throw new InvalidOperationException("The fake needs nothing served."),
        Salon = _ => ("abc", false),
        CasesFolder = Path.Combine(_root, "cases"),
        Now = () => new DateTimeOffset(2026, 12, 5, 12, 0, 0, TimeSpan.Zero),
    });

    private const string Run = "20261205-120000";

    private static string[] Probe(params string[] more) => ["probes", "--provider", "fake", "--model", "model", .. more];

    private bool Wrote => Directory.Exists(Path.Combine(_root, "evals"));

    [Fact]
    public async Task Probes_print_the_estimate_save_each_result_and_stop_at_the_cap()
    {
        Assert.Equal(Program.BudgetExceeded, await Eval(Probe("--budget", "100")));

        Assert.Equal(2, new RunResults(_root, Run).Read().Count);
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

    [Fact]
    public async Task Both_commands_are_refused_inside_a_tasks_step()
    {
        await Eval(Probe("--budget", "1000"));
        var providers = _providers;
        _environment[StepMark.Variable] = StepMark.Value;

        Assert.Equal(Program.SetupFailed, await Eval(Probe("--budget", "1000")));
        Assert.Equal(Program.SetupFailed, await Eval("pin", Run));

        Assert.Contains(StepMark.Variable, _error.ToString());
        Assert.Equal(providers, _providers);
        Assert.Single(Directory.GetFiles(Path.Combine(_root, "evals", "results")));
        Assert.Null(Baseline.Read(_root));
    }

    [Fact]
    public void The_cases_are_beside_the_build_of_what_references_the_command() =>
        Assert.True(File.Exists(Path.Combine(CaseReader.BesideTheBuild, "README.md")));
}
