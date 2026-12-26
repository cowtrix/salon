using Salon.Core;
using Salon.Engine;
using Salon.Providers.Fake;
using Salon.SourceControl;
using static Salon.Engine.Tests.SimulatedTestRepo;

namespace Salon.Engine.Tests;

/// <summary>What a run of the checks of a plan's branch keeps of one that the server's end cut short.</summary>
public class PlanChecksKeptTests
{
    private static readonly Workflow Direct = Templates.Load("direct");
    private static readonly Address One = new("TST", "PL", 1);
    private static readonly TimeSpan Soon = TimeSpan.FromSeconds(30);

    private const string Document = "docs/salon/plans/TST-PL-1-a-plan.md";
    private const string Text = "# A plan\n\n- [ ] [[a]] One.\n- [ ] [[b]] {after a; gate} Land.\n";
    private const string Build = "echo ok";
    private const string Lint = "run lint";
    private const string Process = "run the process tier";

    private static readonly SalonConfig Config = DefaultConfig with
    {
        Checks = new Dictionary<string, string> { ["build"] = Build, ["test"] = PassingTest, ["lint"] = Lint },
        Landing = ["build", "test", "lint"],
    };

    private static readonly SalonConfig Advising = Config with
    {
        Checks = new Dictionary<string, string> { ["build"] = Build, ["test"] = PassingTest, ["process"] = Process },
        LandingOnly = new HashSet<string> { "process" },
        Landing = ["process", "build"],
        Advisory = new Dictionary<string, int> { ["process"] = 20 },
    };

    private static PlanLog Log(SimulatedTestRepo repo) => new(repo.Root, One);

    private static IRepository Opened(SimulatedTestRepo repo) => repo.Source.Open(repo.Root, new("test", "test@localhost"));

    private static PlanBranches Runner(SimulatedTestRepo repo, ICommandRunner commands) => TestEngine.Branches(Opened(repo), repo.Source, commands);

    private static Driver Driving(SimulatedTestRepo repo, ICommandRunner commands)
    {
        var driver = repo.Driver(new FakeProvider(Script(Passing)));
        driver.Commands = commands;
        return driver;
    }

    private static void TookIn(SimulatedTestRepo repo)
    {
        var path = $"notes/{Guid.NewGuid():N}.md";
        repo.Write(path, "moved\n");
        repo.CommitPath(path, "Move main");
        Runner(repo, new Checks()).TakeIn(Log(repo));
    }

    /// <summary>A plan about to check its branch for that reason.</summary>
    private static async Task<SimulatedTestRepo> Owing(BranchFailure why, SalonConfig config)
    {
        var repo = new SimulatedTestRepo(config);
        repo.ConfigureUserName("test");
        repo.Write(Document, Text);
        repo.CommitPath(Document, "A plan");
        PlanApprovals.Approve(repo.Root, repo.Source, One, 1000, ["src/**", "tests/**"], TimeProvider.System);
        if (why != BranchFailure.AfterTask)
        {
            await Run(repo, BranchFailure.AfterTask, new Checks());
            if (why == BranchFailure.AfterTakingIn)
            {
                TookIn(repo);
            }
        }

        return repo;
    }

    private static Task Run(SimulatedTestRepo repo, BranchFailure why, Checks commands, CancellationToken cancellationToken = default) => why switch
    {
        BranchFailure.AfterTakingIn => Runner(repo, commands).CheckAsync(Log(repo), cancellationToken),
        BranchFailure.ForLanding => Runner(repo, commands).CheckLandingAsync(Log(repo), "b", Opened(repo).ResolveBranch("tst/pl-1"), cancellationToken),
        _ when Log(repo).Read().OfType<TaskMerged>().Any() => Driving(repo, commands).ResumeAsync("t", cancellationToken),
        _ => Driving(repo, commands).StartAsync(Direct, new TaskOptions { TaskId = "t", Steps = ["TST-PL-1a"] }, cancellationToken),
    };

    /// <summary>Ends a run where <paramref name="commands"/> holds a check, as a server stopping in order does.</summary>
    private static async Task CutOff(Checks commands, Func<CancellationToken, Task> run)
    {
        using var stopping = new CancellationTokenSource();
        var running = run(stopping.Token);
        await commands.Arrived.WaitAsync(Soon);
        await stopping.CancelAsync();
        await Record.ExceptionAsync(() => running.WaitAsync(Soon));
    }

    private static Task CutOff(SimulatedTestRepo repo, BranchFailure why, Checks commands) => CutOff(commands, stopping => Run(repo, why, commands, stopping));

    /// <summary>The last begin again with no cut-off after it and its runner gone: what a killed server leaves.</summary>
    private static void Killed(SimulatedTestRepo repo, Func<ChecksBegun, ChecksBegun>? changed = null)
    {
        var begun = Log(repo).Read().OfType<ChecksBegun>().Last() with { Runner = new ChecksRunner(int.MaxValue, null) };
        Log(repo).Append(TimeProvider.System, _ => changed?.Invoke(begun) ?? begun);
    }

    private static (IReadOnlyList<string> Passed, IReadOnlyList<string>? Kept, IReadOnlyList<CheckTook>? Took) Result(SimulatedTestRepo repo, BranchFailure why)
    {
        if (why == BranchFailure.ForLanding)
        {
            var landing = Log(repo).Read().OfType<LandingChecked>().Last();
            return (landing.Passed, landing.Kept, landing.Took);
        }

        var branch = Log(repo).Read().OfType<BranchChecked>().Last();
        return (branch.Passed, branch.Kept, branch.Took);
    }

    [Theory]
    [InlineData(BranchFailure.AfterTakingIn, "lint", false)]
    [InlineData(BranchFailure.AfterTakingIn, "lint", true)]
    [InlineData(BranchFailure.AfterTask, "test", false)]
    [InlineData(BranchFailure.AfterTask, "test", true)]
    [InlineData(BranchFailure.ForLanding, "lint", false)]
    [InlineData(BranchFailure.ForLanding, "lint", true)]
    public async Task A_run_cut_short_goes_on_from_the_check_that_was_running(BranchFailure why, string running, bool killed)
    {
        using var repo = await Owing(why, Config);
        await CutOff(repo, why, new Checks(Config.Checks[running]));
        if (killed)
        {
            Killed(repo);
        }

        var before = Log(repo).Read().OfType<ChecksBegun>().Count();
        var commands = new Checks();

        await Run(repo, why, commands);

        // A task's merge runs the two checks of its workflow.
        string[] all = why == BranchFailure.AfterTask ? ["build", "test"] : ["build", "test", "lint"];
        var kept = all[..^1];
        Assert.Equal([Config.Checks[running]], commands.OnBranch);
        var first = Log(repo).Read().OfType<ChecksBegun>().Skip(before).First();
        Assert.Equal(kept, first.Passed);
        Assert.Equal(kept, first.Kept);
        var (passed, named, took) = Result(repo, why);
        Assert.Equal(all, passed);
        Assert.Equal(kept, named);
        Assert.Equal(all, took!.Select(t => t.Check));
    }

    [Fact]
    public async Task Two_restarts_in_a_row_keep_what_both_runs_passed()
    {
        using var repo = await Owing(BranchFailure.AfterTakingIn, Config);
        await CutOff(repo, BranchFailure.AfterTakingIn, new Checks(PassingTest));
        var second = new Checks(Lint);
        await CutOff(repo, BranchFailure.AfterTakingIn, second);
        var third = new Checks();

        await Run(repo, BranchFailure.AfterTakingIn, third);

        Assert.Equal([PassingTest, Lint], second.OnBranch);
        Assert.Equal([Lint], third.OnBranch);
        Assert.Equal(["build", "test"], Result(repo, BranchFailure.AfterTakingIn).Kept);
    }

    [Theory]
    [InlineData("passed", true)]
    [InlineData("failed", false)]
    [InlineData("timed out", false)]
    public async Task An_advisory_check_is_kept_only_where_it_passed(string ended, bool kept)
    {
        using var repo = await Owing(BranchFailure.ForLanding, Advising);
        var first = new Checks(Build);
        if (ended == "timed out")
        {
            first.Table.TimesOut(Process);
        }
        else
        {
            first.Table.Answers(Process, ended == "passed" ? 0 : 1, "said");
        }

        await CutOff(repo, BranchFailure.ForLanding, first);
        var commands = new Checks();
        commands.Table.Answers(Process, 0, "said");

        await Run(repo, BranchFailure.ForLanding, commands);

        Assert.Equal(kept ? [Build] : [Process, Build], commands.OnBranch);
        var made = Log(repo).Read().OfType<LandingChecked>().Last();
        Assert.Equal(AdvisedOutcome.Passed, Assert.Single(made.Advised!).Outcome);
        Assert.Equal(kept ? ["process"] : null, made.Kept);
    }

    [Theory]
    [InlineData("another command", "test")]
    [InlineData("another time limit", "")]
    [InlineData("another commit", "")]
    [InlineData("a log without the mark", "")]
    public async Task A_pass_is_not_kept_where_it_may_not_be_the_same_check_of_the_same_work(string changed, string kept)
    {
        using var repo = await Owing(BranchFailure.AfterTakingIn, Config);
        await CutOff(repo, BranchFailure.AfterTakingIn, new Checks(Lint));
        var commands = new Checks();
        switch (changed)
        {
            case "another command":
                var checks = new Dictionary<string, string>(Config.Checks) { ["build"] = "echo other" };
                repo.Write(SalonConfig.RelativePath, SalonJson.Serialize(Config with { Checks = checks }));
                commands.Table.Answers("echo other");
                break;
            case "another time limit":
                repo.Write(SalonConfig.RelativePath, SalonJson.Serialize(Config with { CheckTimeoutMinutes = 7 }));
                break;
            case "another commit":
                TookIn(repo);
                break;
            default:
                Killed(repo, begun => begun with { Marks = null });
                break;
        }

        await Run(repo, BranchFailure.AfterTakingIn, commands);

        var named = Result(repo, BranchFailure.AfterTakingIn).Kept ?? [];
        Assert.Equal(kept, string.Join(",", named));
        Assert.Equal(3 - named.Count, commands.OnBranch.Count);
    }

    [Fact]
    public async Task A_recheck_keeps_nothing_of_one_cut_short()
    {
        using var repo = await Owing(BranchFailure.AfterTakingIn, Config);
        var failing = new Checks();
        failing.Table.Answers(Build, 1, "broke");
        await Run(repo, BranchFailure.AfterTakingIn, failing);
        var cut = new Checks(Lint);
        using (var recheck = Runner(repo, cut).BeginRecheck(Log(repo)))
        {
            await CutOff(cut, recheck.RunAsync);
        }

        var commands = new Checks();

        using (var recheck = Runner(repo, commands).BeginRecheck(Log(repo)))
        {
            await recheck.RunAsync();
        }

        Assert.Equal([Build, PassingTest, Lint], commands.OnBranch);
    }

    [Fact]
    public async Task Salons_own_check_of_the_plans_is_never_kept()
    {
        using var repo = await Owing(BranchFailure.AfterTask, Config);
        var naming = Direct with
        {
            Steps = [.. Direct.Steps.Select(step => step.Kind == StepKind.Check ? step with { Checks = [Plans.CheckName, .. step.Checks] } : step)],
        };
        var cut = new Checks(PassingTest);
        await CutOff(cut, stopping => Driving(repo, cut).StartAsync(naming, new TaskOptions { TaskId = "t", Steps = ["TST-PL-1a"] }, stopping));
        var before = Log(repo).Read().OfType<ChecksBegun>().ToList();
        Assert.Equal([Plans.CheckName, "build"], before[^1].Passed);

        await Run(repo, BranchFailure.AfterTask, new Checks());

        Assert.Equal(["build"], Log(repo).Read().OfType<ChecksBegun>().Skip(before.Count).First().Passed);
        Assert.Equal(["build"], Result(repo, BranchFailure.AfterTask).Kept);
    }

    [Theory]
    [InlineData(BranchFailure.AfterTakingIn)]
    [InlineData(BranchFailure.AfterTask)]
    [InlineData(BranchFailure.ForLanding)]
    public async Task With_every_check_kept_the_result_is_recorded_and_no_worktree_is_made(BranchFailure why)
    {
        using var repo = await Owing(why, Config);
        await CutOff(repo, why, new Checks(why == BranchFailure.AfterTask ? PassingTest : Lint));
        Killed(repo, begun => begun with { Passed = begun.Checks });
        var all = Log(repo).Read().OfType<ChecksBegun>().Last().Checks;
        // A file where the checks would have their worktrees, so that none can be made. A task's merge checks in the task's own folder.
        var folder = Driver.WorktreeRootOf(repo.Root, why == BranchFailure.AfterTask ? "t" : One.ToString());
        if (Directory.Exists(folder))
        {
            Directory.Delete(folder, recursive: true);
        }

        Directory.CreateDirectory(Path.GetDirectoryName(folder)!);
        File.WriteAllText(folder, "");
        var commands = new Checks();

        await Run(repo, why, commands);

        Assert.Empty(commands.OnBranch);
        var (passed, kept, _) = Result(repo, why);
        Assert.Equal(all, passed);
        Assert.Equal(all, kept);
    }

    [Fact]
    public async Task Plan_show_and_the_summary_name_the_kept_checks_as_kept_from_before_the_restart()
    {
        using var repo = await Owing(BranchFailure.AfterTakingIn, Config);
        await CutOff(repo, BranchFailure.AfterTakingIn, new Checks(Lint));
        await Run(repo, BranchFailure.AfterTakingIn, new Checks());
        var shown = new StringWriter();

        TestEngine.PlanCheck(repo.Root, shown, repo.Source).Show("TST-PL-1", TestEngine.Counting(repo.Root, repo.Source), dataFolder: null);

        var lines = shown.ToString().ReplaceLineEndings("\n").Split('\n');
        Assert.Equal(["build", "test"], lines.Where(line => line.Contains("kept from before the restart", StringComparison.Ordinal)).Select(line => line.Split(':')[0].Trim()));
        var summary = PlanSummary.Write(One, Log(repo).Read(), null, null, new Dictionary<string, long>(), new Dictionary<string, IReadOnlyList<FrictionItem>>());
        Assert.Contains("Kept from before the restart, not run again: 'build', 'test'.", summary);
    }

    /// <summary>Answers as <see cref="SimulatedChecks"/>, notes what ran on the plan's branch and never answers the line held there.</summary>
    private sealed class Checks(string? held = null) : ICommandRunner
    {
        private readonly SimulatedChecks _answers = Answering();
        private readonly TaskCompletionSource _arrived = new(TaskCreationOptions.RunContinuationsAsynchronously);

        private static SimulatedChecks Answering()
        {
            var checks = new SimulatedChecks();
            checks.Table.Answers(Lint);
            return checks;
        }

        public TableCommandRunner Table => _answers.Table;

        public List<string> OnBranch { get; } = [];

        public Task Arrived => _arrived.Task;

        public async Task<ToolProcessResult> RunAsync(CommandRequest request, CancellationToken cancellationToken)
        {
            if (Path.GetFileName(request.WorkingDirectory).StartsWith("plan-", StringComparison.Ordinal))
            {
                OnBranch.Add(request.CommandLine);
                if (request.CommandLine == held)
                {
                    _arrived.TrySetResult();
                    await Task.Delay(Timeout.Infinite, cancellationToken);
                }
            }

            return await _answers.RunAsync(request, cancellationToken);
        }
    }
}
