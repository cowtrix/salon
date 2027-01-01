using Salon.Core;
using Salon.Engine;
using Salon.Providers.Fake;
using Salon.SourceControl;
using static Salon.Engine.Tests.SimulatedTestRepo;

namespace Salon.Engine.Tests;

/// <summary>Whose place in a merge queue each command names when it asks for the machine or for a check's turn.</summary>
public sealed class HeadCommandTests : IDisposable
{
    private static readonly Workflow Direct = Templates.Load("direct");
    private static readonly Address One = new("TST", "PL", 1);
    private const string Plan = "TST-PL-1";
    private const string PlanBranch = "tst/pl-1";
    private const string Main = "main";
    private const string Document = "docs/salon/plans/TST-PL-1-a-plan.md";

    // Long enough for a whole task on a loaded machine: it only ends a test that would hang.
    private static readonly TimeSpan Hung = TimeSpan.FromMinutes(5);

    private SimulatedTestRepo _repo = new(DefaultConfig with { Alone = new HashSet<string> { "build" } });
    private readonly TempFolder _data = new();
    private readonly CheckQueueTests.FakeQueue _queue = new();

    public void Dispose()
    {
        _repo.Dispose();
        _data.Dispose();
    }

    private IRepository Opened => _repo.Source.Open(_repo.Root, new("test", "test@localhost"));

    private PlanLog Log => new(_repo.Root, One);

    private void Join(string holder, string branch = Main) => new MergeQueueFile(_data.Path).Join(Opened, branch, holder, gate: null);

    private Driver Driving(FakeToolCall? call = null, SimulatedChecks? checks = null)
    {
        var driver = _repo.DriverWithChecks(new FakeProvider(Script(Passing with { ToolCalls = [call ?? new FakeToolCall { Tool = "build" }] })), checks);
        driver.Resources = _queue;
        driver.MergeQueues = new MergeQueueFile(_data.Path);
        return driver;
    }

    private void Approve()
    {
        _repo.ConfigureUserName("test");
        _repo.Write(Document, "# A plan\n\n- [ ] [[a]] One.\n- [ ] [[b]] {after a; gate} Land.\n");
        _repo.CommitPath(Document, "A plan");
        PlanApprovals.Approve(_repo.Root, _repo.Source, One, 1000, ["src/**", "tests/**"], TimeProvider.System);
    }

    private Task StartStep() => Driving().StartAsync(Direct, new TaskOptions { TaskId = "t", Steps = [Plan + "a"] });

    [Fact]
    public async Task A_task_of_no_plan_names_itself_for_its_agents_calls_and_its_checks()
    {
        await Driving().StartAsync(Direct, new TaskOptions { TaskId = "t" });
        Assert.All(_queue.Requests, r => Assert.False(r.Head()));

        Join("t");

        Assert.Contains(_queue.Requests, r => r.Step == "implement");
        Assert.Contains(_queue.Requests, r => r.Step == "check");
        Assert.All(_queue.Requests, r => Assert.True(r.Head()));
    }

    [Fact]
    public async Task A_plan_task_that_is_no_mend_names_no_one_and_the_check_of_the_branch_it_merged_into_names_the_plan()
    {
        Approve();
        await StartStep();

        Join(Plan);
        Join("t", PlanBranch);

        var own = _queue.Requests.Where(r => r.Step != CheckRuns.BranchCheckStep).ToList();
        var branch = _queue.Requests.Where(r => r.Step == CheckRuns.BranchCheckStep).ToList();
        Assert.Contains(own, r => r.Step == "implement");
        Assert.Contains(own, r => r.Step == "check");
        Assert.All(own, r => Assert.False(r.Head()));
        Assert.NotEmpty(branch);
        Assert.All(branch, r => Assert.True(r.Head()));
    }

    [Fact]
    public async Task The_checks_a_plans_branch_runs_of_its_own_name_the_plan_and_follow_it_up_the_queue()
    {
        Approve();
        await StartStep();
        _repo.Write("notes.md", "moved\n");
        _repo.CommitPath("notes.md", "Move main");
        var branches = TestEngine.Branches(Opened, _repo.Source, new SimulatedChecks(), _queue, _data.Path);
        branches.TakeIn(Log);
        _queue.Requests.Clear();
        Join("other");
        Join(Plan);

        await branches.CheckAsync(Log);

        Assert.NotEmpty(_queue.Requests);
        Assert.All(_queue.Requests, r => Assert.False(r.Head()));
        new MergeQueueFile(_data.Path).Leave(Opened, Main, "other");
        Assert.All(_queue.Requests, r => Assert.True(r.Head()));
    }

    /// <summary>Starts <paramref name="run"/> behind a held turn and a run of no head, and lets it have the turn once it is marked ahead of that one.</summary>
    private async Task AsksForItsTurnAsAHead(string check, Func<Task> run)
    {
        using var holder = new CheckTurn(_data.Path);
        await holder.TakeAsync(_repo.Root, check, () => false, default);
        var waits = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        using var other = new CheckTurn(_data.Path, () => waits.TrySetResult());
        using var leaving = new CancellationTokenSource();
        var waiting = other.TakeAsync(_repo.Root, check, () => false, leaving.Token);
        await waits.Task.WaitAsync(Hung);

        var running = run();
        await CheckTurnTests.Until(() => CheckTurnTests.Marks(_data.Path) is [false, true, false], Hung);

        await leaving.CancelAsync();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => waiting);
        holder.Dispose();
        await running.WaitAsync(Hung);
    }

    [Fact]
    public async Task A_check_of_a_plans_branch_asks_for_its_turn_as_the_plan()
    {
        Approve();
        await StartStep();
        _repo.Write("notes.md", "moved\n");
        _repo.CommitPath("notes.md", "Move main");
        var branches = TestEngine.Branches(Opened, _repo.Source, new SimulatedChecks(), _queue, _data.Path);
        branches.TakeIn(Log);
        Join(Plan);

        await AsksForItsTurnAsAHead("build", () => branches.CheckAsync(Log));
    }

    [Fact]
    public async Task An_agents_run_check_call_asks_for_its_turn_as_the_task()
    {
        _repo.Dispose();
        _repo = new(DefaultConfig with
        {
            Checks = new Dictionary<string, string> { ["build"] = "echo ok", ["test"] = PassingTest, ["web"] = "echo web" },
            Alone = new HashSet<string> { "web" },
        });
        var checks = new SimulatedChecks();
        checks.Table.Answers("echo web", 0, "ok");
        var driver = Driving(new FakeToolCall { Tool = ToolCommands.RunCheck, Select = ["web"] }, checks);
        driver.DataFolder = _data.Path;
        var workflow = Direct with
        {
            Steps = [.. Direct.Steps.Select(step => step.Kind == StepKind.Check ? step with { Checks = [.. step.Checks, "web"] } : step)],
        };
        Join("t");

        await AsksForItsTurnAsAHead("web", () => driver.StartAsync(workflow, new TaskOptions { TaskId = "t" }));
    }
}
