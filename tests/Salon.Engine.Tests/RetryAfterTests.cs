using System.Diagnostics;
using Salon.Core;
using Salon.Engine;
using Salon.Providers.Fake;
using static Salon.Engine.Tests.SimulatedTestRepo;

namespace Salon.Engine.Tests;

public class RetryAfterTests
{
    private static readonly Workflow Reviewed = Templates.Load("reviewed");

    private static TaskState State(SimulatedTestRepo repo, string id) => TaskState.Fold(repo.Events(id));

    private static TaskView View(SimulatedTestRepo repo, string id) => TaskView.Build(id, Reviewed, repo.Events(id), DefaultConfig);

    private static async Task<SimulatedTestRepo> TwoEscalated()
    {
        var repo = new SimulatedTestRepo();
        repo.ConfigureUserName("test");
        var driver = repo.DriverWithChecks(new FakeProvider(Script(new FakeAttempt())));
        await driver.StartAsync(Reviewed, new TaskOptions { TaskId = "r" });
        await driver.StartAsync(Reviewed, new TaskOptions { TaskId = "other" });
        return repo;
    }

    private static Driver DriverOf(SimulatedTestRepo repo, FakeScript? script = null) =>
        repo.DriverWithChecks(new FakeProvider(script ?? Script(new FakeAttempt())));

    /// <summary>The move is refused before it returns a task.</summary>
    private static string Refusal(Func<Task<TaskResult>> move)
    {
        Action act = () => move();
        return Assert.Throws<SalonSetupException>(act).Message;
    }

    [Fact]
    public async Task Retry_after_records_the_address_and_leaves_the_task_escalated_with_nothing_run()
    {
        using var repo = await TwoEscalated();
        var before = repo.Events("r").Count;
        var address = State(repo, "other").Address!;

        var result = await DriverOf(repo).RetryAfterAsync("r", address, " wait for it ");

        var set = Assert.Single(repo.Events("r").OfType<WaitSet>());
        Assert.Equal((address, "wait for it", "test"), (set.Address, set.Note, set.By));
        Assert.Equal(before + 1, repo.Events("r").Count);
        Assert.Equal(TaskOutcome.Escalated, result.Outcome);
        Assert.Equal(address, State(repo, "r").WaitsOn);
        Assert.Empty(repo.Events("r").OfType<Retried>());
    }

    [Fact]
    public async Task An_address_written_with_leading_zeroes_is_recorded_as_the_address_it_names()
    {
        using var repo = await TwoEscalated();

        await DriverOf(repo).RetryAfterAsync("r", "TST-TK-0002");

        Assert.Equal("TST-TK-2", State(repo, "r").WaitsOn);
    }

    [Fact]
    public async Task A_wait_is_replaced_by_another_address()
    {
        using var repo = await TwoEscalated();
        var driver = DriverOf(repo);
        await driver.StartAsync(Reviewed, new TaskOptions { TaskId = "third" });
        await driver.RetryAfterAsync("r", "TST-TK-2");

        await driver.RetryAfterAsync("r", "TST-TK-3");

        Assert.Equal("TST-TK-3", State(repo, "r").WaitsOn);
    }

    [Fact]
    public async Task A_later_retry_without_after_runs_the_task_and_clears_the_wait()
    {
        using var repo = await TwoEscalated();
        var driver = DriverOf(repo, Script(Passing));
        await driver.RetryAfterAsync("r", "TST-TK-2");

        await driver.RetryAsync("r");

        Assert.Single(repo.Events("r").OfType<Retried>());
        Assert.Null(State(repo, "r").WaitsOn);
        Assert.Null(View(repo, "r").WaitsOn);
    }

    [Fact]
    public async Task Giving_up_clears_the_wait()
    {
        using var repo = await TwoEscalated();
        var driver = DriverOf(repo);
        await driver.RetryAfterAsync("r", "TST-TK-2");

        await driver.GiveUpAsync("r");

        Assert.Null(State(repo, "r").WaitsOn);
    }

    [Theory]
    [InlineData(typeof(Retried))]
    [InlineData(typeof(BudgetRaised))]
    [InlineData(typeof(GivenUp))]
    [InlineData(typeof(TaskFinished))]
    [InlineData(typeof(GateSentBack))]
    [InlineData(typeof(GateDecided))]
    public void Every_move_out_of_escalation_clears_the_wait(Type move)
    {
        var after = TaskState.Initial
            .Apply(new Escalated { StepId = "check", Reason = "limit", Seq = 1 })
            .Apply(new WaitSet { Address = "TST-TK-2", Seq = 2 });
        Assert.Equal("TST-TK-2", after.WaitsOn);

        TaskEvent made = move.Name switch
        {
            nameof(Retried) => new Retried { StepId = "check", From = "check", Seq = 3 },
            nameof(BudgetRaised) => new BudgetRaised { Tokens = 10, Seq = 3 },
            nameof(GivenUp) => new GivenUp { Seq = 3 },
            nameof(TaskFinished) => new TaskFinished { Outcome = TaskOutcome.Escalated, Seq = 3 },
            nameof(GateSentBack) => new GateSentBack { StepId = "approve", BackTo = "implement", Seq = 3 },
            _ => new GateDecided { StepId = "approve", Approved = true, Seq = 3 },
        };

        Assert.Null(after.Apply(made).WaitsOn);
    }

    [Fact]
    public async Task The_task_view_carries_the_address_and_the_Desk_says_what_the_task_waits_on()
    {
        using var repo = await TwoEscalated();
        Assert.DoesNotContain("TST-TK-2", Desk.Status(View(repo, "r"), Reviewed));
        await DriverOf(repo).RetryAfterAsync("r", "TST-TK-2");

        var view = View(repo, "r");

        Assert.Equal("TST-TK-2", view.WaitsOn);
        Assert.Contains("waiting on the user, who has it wait for TST-TK-2 to be merged before it is retried", Desk.Status(view, Reviewed));
    }

    [Fact]
    public async Task The_summary_lists_the_wait_with_its_note()
    {
        using var repo = await TwoEscalated();
        await DriverOf(repo).RetryAfterAsync("r", "TST-TK-2", "after\nthe other");

        var summary = SummaryWriter.Write(repo.Events("r"), Templates.Load("reviewed"), new SalonConfig());

        Assert.Contains("- had the task wait for TST-TK-2 to be merged before it is retried: after the other", summary);
    }

    [Fact]
    public async Task A_task_that_is_not_waiting_after_escalating_is_refused_as_retry_refuses_it()
    {
        using var repo = new SimulatedTestRepo();
        var driver = DriverOf(repo, Script(Passing));
        await driver.StartAsync(Reviewed, new TaskOptions { TaskId = "r" });
        await driver.StartAsync(Reviewed, new TaskOptions { TaskId = "other" });

        var message = Refusal(() => driver.RetryAfterAsync("r", "TST-TK-2"));

        Assert.Equal("Task 'r' is not waiting after escalating.", message);
    }

    [Fact]
    public async Task A_task_given_up_is_not_waited_for()
    {
        using var repo = await TwoEscalated();
        var driver = DriverOf(repo);
        await driver.GiveUpAsync("other");
        var before = repo.Events("r").Count;

        var message = Refusal(() => driver.RetryAfterAsync("r", "TST-TK-2"));

        Assert.Contains("TST-TK-2", message);
        Assert.Equal(before, repo.Events("r").Count);
    }

    [Fact]
    public async Task A_task_rejected_is_not_waited_for()
    {
        using var repo = new SimulatedTestRepo();
        var driver = DriverOf(repo, Script(Passing));
        await driver.StartAsync(Reviewed, new TaskOptions { TaskId = "gone" });
        await driver.DecideAsync("gone", approve: false);
        var failing = DriverOf(repo);
        await failing.StartAsync(Reviewed, new TaskOptions { TaskId = "r" });

        var message = Refusal(() => failing.RetryAfterAsync("r", "TST-TK-1"));

        Assert.Contains("TST-TK-1", message);
        Assert.Empty(repo.Events("r").OfType<WaitSet>());
    }

    [Fact]
    public async Task A_task_already_merged_is_waited_for()
    {
        using var repo = new SimulatedTestRepo();
        var driver = DriverOf(repo, Script(Passing));
        await driver.StartAsync(Reviewed, new TaskOptions { TaskId = "done" });
        await driver.DecideAsync("done", approve: true);
        Assert.True(State(repo, "done").Merge is { Done: true });
        var failing = DriverOf(repo);
        await failing.StartAsync(Reviewed, new TaskOptions { TaskId = "r" });

        await failing.RetryAfterAsync("r", "TST-TK-1");

        Assert.Equal("TST-TK-1", State(repo, "r").WaitsOn);
    }

    [Theory]
    [InlineData("TST-TK-9", "No task of this repository has the address TST-TK-9.")]
    [InlineData("TST-TK-1", "cannot wait on itself")]
    [InlineData("TST-PL-1", "not the address of a task")]
    [InlineData("TST-TK-1a", "not the address of a task")]
    [InlineData("nonsense", "not the address of a task")]
    public async Task An_address_that_names_no_other_task_is_refused_naming_it(string given, string said)
    {
        using var repo = await TwoEscalated();
        var before = repo.Events("r").Count;

        var driver = DriverOf(repo);

        var message = Refusal(() => driver.RetryAfterAsync("r", given));

        Assert.Contains(said, message);
        Assert.Contains(given.Length > 8 ? given[..8] : given, message);
        Assert.Equal(before, repo.Events("r").Count);
    }
}

[Trait("Tier", "process")]
public class RetryAfterCliTests
{
    private static string CliPath()
    {
        var beside = Path.Combine(AppContext.BaseDirectory, "salon.dll");
        if (File.Exists(Path.ChangeExtension(beside, ".runtimeconfig.json")))
        {
            return beside;
        }

        var output = new DirectoryInfo(AppContext.BaseDirectory.TrimEnd(Path.DirectorySeparatorChar));
        var root = output.Parent!.Parent!.Parent!.Parent!.Parent!.FullName;
        return Path.Combine(root, "src", "Salon.Cli", "bin", output.Parent.Name, output.Name, "salon.dll");
    }

    private static (int ExitCode, string Output) Salon(TestRepo repo, params string[] arguments)
    {
        var info = new ProcessStartInfo("dotnet") { WorkingDirectory = repo.Root, RedirectStandardOutput = true, RedirectStandardError = true, UseShellExecute = false };
        info.ArgumentList.Add(CliPath());
        foreach (var argument in (string[])[.. arguments, "--wait"])
        {
            info.ArgumentList.Add(argument);
        }

        using var process = Process.Start(info)!;
        var error = process.StandardError.ReadToEndAsync();
        var output = process.StandardOutput.ReadToEnd();
        process.WaitForExit();
        return (process.ExitCode, output + error.Result);
    }

    private static string Start(TestRepo repo)
    {
        var script = Path.Combine(repo.Root, ".git", "fake-script.json");
        File.WriteAllText(script, TestRepo.Script(TestRepo.Failing).ToJson());
        var started = Salon(repo, "task", "reviewed", "--provider", "fake", "--script", script);
        return started.Output.Split('\n').First(l => l.StartsWith("task ", StringComparison.Ordinal)).Split(' ')[1].TrimEnd(':');
    }

    [Theory]
    [InlineData(false, false)]
    [InlineData(true, false)]
    [InlineData(true, true)]
    public void Retry_after_records_the_wait_in_either_order_of_its_options_and_runs_nothing(bool withNote, bool noteFirst)
    {
        using var repo = new TestRepo();
        var first = Start(repo);
        var second = Start(repo);
        var before = repo.Events(second).Count;
        string[] options = !withNote ? ["--after", "TST-TK-1"]
            : noteFirst ? ["--note", "later", "--after", "TST-TK-1"]
            : ["--after", "TST-TK-1", "--note", "later"];

        var result = Salon(repo, ["retry", "TST-TK-2", .. options]);

        Assert.Equal(0, result.ExitCode);
        var set = Assert.Single(repo.Events(second).OfType<WaitSet>());
        Assert.Equal(("TST-TK-1", withNote ? "later" : ""), (set.Address, set.Note));
        Assert.Equal(before + 1, repo.Events(second).Count);
        Assert.Empty(repo.Events(second).OfType<Retried>());
        Assert.Empty(repo.Events(first).OfType<WaitSet>());
    }

    [Fact]
    public void Retry_after_an_address_that_names_no_task_is_refused_naming_it()
    {
        using var repo = new TestRepo();
        var id = Start(repo);

        var result = Salon(repo, "retry", id, "--after", "TST-TK-9");

        Assert.Equal(4, result.ExitCode);
        Assert.Contains("TST-TK-9", result.Output);
        Assert.Empty(repo.Events(id).OfType<WaitSet>());
    }
}
