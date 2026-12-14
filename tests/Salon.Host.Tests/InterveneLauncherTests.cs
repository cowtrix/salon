using Salon.Cli;
using Salon.Core;
using Salon.Engine;
using Salon.Engine.Tests;
using Salon.UI;
using static Salon.Engine.Tests.TestRepo;

namespace Salon.Host.Tests;

// On git: the launcher starts `salon`, which opens the repository with git.
[Trait("Tier", "process")]
public class InterveneLauncherTests
{
    private static readonly Workflow Direct = Templates.Load("direct");

    private static string Written(LaunchRepo launch, string name, Workflow workflow)
    {
        launch.Repo.Write($"docs/salon/workflows/{name}.json", SalonJson.Serialize(workflow));
        return name + ".json";
    }

    private static async Task<string> Escalated(LaunchRepo launch)
    {
        var started = await launch.Launcher.StartAsync("Do it", "direct", null);
        Assert.True(started.Done, started.Message);
        launch.WaitUntilAtRest(started.TaskId!);
        Assert.Contains(launch.Repo.Events(started.TaskId!), e => e is Escalated);
        return started.TaskId!;
    }

    [Theory]
    [InlineData("")]
    [InlineData("say \"hi\" & echo %PATH% ^ | $(whoami) `id` ; 'quoted' <tag>\nsecond line")]
    public async Task Trying_again_reaches_the_log_with_its_note_and_runs_the_step(string note)
    {
        using var launch = new LaunchRepo(fake: Script(Failing));
        var taskId = await Escalated(launch);

        var outcome = await launch.Launcher.InterveneAsync(taskId, Intervention.Retry, note, 0);

        Assert.True(outcome.Done, outcome.Message);
        Assert.Equal(taskId, outcome.TaskId);
        launch.WaitUntilAtRest(taskId);
        var retried = Assert.Single(launch.Repo.Events(taskId).OfType<Retried>());
        Assert.Equal(note.Trim(), retried.Note);
        Assert.Equal(2, launch.Repo.Events(taskId).OfType<Escalated>().Count());
    }

    [Theory]
    [InlineData("")]
    [InlineData("not worth it")]
    public async Task Giving_up_reaches_the_log_and_finishes_the_task(string reason)
    {
        using var launch = new LaunchRepo(fake: Script(Failing));
        var taskId = await Escalated(launch);

        var outcome = await launch.Launcher.InterveneAsync(taskId, Intervention.GiveUp, reason, 0);

        Assert.True(outcome.Done, outcome.Message);
        launch.WaitUntilAtRest(taskId);
        Assert.Equal(reason, Assert.Single(launch.Repo.Events(taskId).OfType<GivenUp>()).Reason);
        Assert.Single(launch.Repo.Events(taskId).OfType<TaskFinished>());
        Assert.Single(launch.Repo.Events(taskId).OfType<SummaryRecorded>());
    }

    [Fact]
    public async Task Raising_the_budget_reaches_the_log_with_the_number_and_the_task_goes_on()
    {
        using var launch = new LaunchRepo(fake: Script(Passing with { InputTokens = 100 }));
        var started = await launch.Launcher.StartAsync("Do it", "direct", 50);
        launch.WaitUntilAtRest(started.TaskId!);
        Assert.Contains(launch.Repo.Events(started.TaskId!), e => e is BudgetExceeded);

        var outcome = await launch.Launcher.InterveneAsync(started.TaskId!, Intervention.RaiseBudget, "", 5000);

        Assert.True(outcome.Done, outcome.Message);
        launch.WaitUntilAtRest(started.TaskId!);
        Assert.Equal(5000, Assert.Single(launch.Repo.Events(started.TaskId!).OfType<BudgetRaised>()).Tokens);
        Assert.Contains(launch.Repo.Events(started.TaskId!), e => e is GateOpened);
    }

    [Fact]
    public async Task Sending_back_reaches_the_log_with_the_note_and_the_gate_opens_again()
    {
        using var launch = new LaunchRepo();
        var late = Direct with { Id = "late", Steps = [.. Direct.Steps.Take(3), new Step { Id = "mid", Kind = StepKind.HumanGate }, new Step { Id = "late", Kind = StepKind.Check, Checks = ["build"] }, Direct.Steps[3]] };
        var started = await launch.Launcher.StartAsync("Do it", Written(launch, "late", late), null);
        Assert.True(started.Done, started.Message);
        launch.WaitUntilAtRest(started.TaskId!);

        var outcome = await launch.Launcher.InterveneAsync(started.TaskId!, Intervention.SendBack, "  make it smaller  ", 0);

        Assert.True(outcome.Done, outcome.Message);
        launch.WaitUntilAtRest(started.TaskId!);
        var events = launch.Repo.Events(started.TaskId!);
        Assert.Equal("make it smaller", Assert.Single(events.OfType<GateSentBack>()).Note);
        Assert.Equal(2, events.OfType<GateOpened>().Count());
    }

    [Fact]
    public async Task Sending_back_with_no_note_is_refused_with_the_reason_and_changes_nothing()
    {
        using var launch = new LaunchRepo();
        var started = await launch.Launcher.StartAsync("Do it", "direct", null);
        launch.WaitUntilAtRest(started.TaskId!);
        var before = launch.Repo.Events(started.TaskId!).Count;

        var outcome = await launch.Launcher.InterveneAsync(started.TaskId!, Intervention.SendBack, "   ", 0);

        Assert.False(outcome.Done);
        Assert.Contains("note", outcome.Message);
        Assert.Equal(before, launch.Repo.Events(started.TaskId!).Count);
    }

    [Fact]
    public async Task Resuming_a_task_with_nothing_driving_it_reaches_its_gate()
    {
        using var launch = new LaunchRepo();
        var started = await launch.Launcher.StartAsync("Do it", "direct", null);
        launch.WaitUntilAtRest(started.TaskId!);
        var log = Path.Combine(launch.Folder(started.TaskId!), "events.jsonl");
        var lines = File.ReadAllLines(log);
        File.WriteAllLines(log, lines[..^2]);
        var before = launch.Repo.Events(started.TaskId!).Count(e => e is GateOpened);

        var outcome = await launch.Launcher.InterveneAsync(started.TaskId!, Intervention.Resume, "", 0);

        Assert.True(outcome.Done, outcome.Message);
        launch.WaitUntilAtRest(started.TaskId!);
        HeldTask.WaitFor(() => launch.LiveEvents(started.TaskId!).Count(e => e is GateOpened) > before, "the resumed task to reach its gate");
    }

    [Theory]
    [InlineData(Intervention.Retry)]
    [InlineData(Intervention.RaiseBudget)]
    public async Task A_move_on_a_task_at_its_gate_is_refused_with_the_reason_and_changes_nothing(Intervention what)
    {
        using var launch = new LaunchRepo();
        var started = await launch.Launcher.StartAsync("Do it", "direct", null);
        launch.WaitUntilAtRest(started.TaskId!);
        var before = launch.Repo.Events(started.TaskId!).Count;

        var outcome = await launch.Launcher.InterveneAsync(started.TaskId!, what, "x", 1_000_000);

        Assert.False(outcome.Done);
        Assert.True(outcome.Message.Contains("is not waiting after", StringComparison.Ordinal), outcome.Message);
        Assert.Equal(before, launch.Repo.Events(started.TaskId!).Count);
    }

    [Fact]
    public async Task Declining_a_task_at_its_gate_ends_it_declined()
    {
        using var launch = new LaunchRepo();
        var started = await launch.Launcher.StartAsync("Do it", "direct", null);
        launch.WaitUntilAtRest(started.TaskId!);

        var outcome = await launch.Launcher.InterveneAsync(started.TaskId!, Intervention.GiveUp, "no", 0);

        Assert.True(outcome.Done, outcome.Message);
        launch.WaitUntilAtRest(started.TaskId!);
        var state = TaskState.Fold(launch.Repo.Events(started.TaskId!));
        Assert.True(state.Finished);
        Assert.True(state.GivenUp);
    }

    [Theory]
    [InlineData("")]
    [InlineData("..")]
    [InlineData("a b")]
    [InlineData("a/b")]
    public async Task A_name_that_is_not_a_task_id_is_refused_without_starting_anything(string id)
    {
        using var launch = new LaunchRepo();

        var outcome = await launch.Launcher.InterveneAsync(id, Intervention.Retry, "", 0);

        Assert.False(outcome.Done);
        Assert.Equal($"'{id}' is not a task id.", outcome.Message);
    }

    [Fact]
    public async Task A_move_on_a_task_that_is_being_driven_gives_the_locks_message_and_changes_nothing()
    {
        using var launch = new LaunchRepo(held: true);
        var started = await launch.Launcher.StartAsync("Hold on", "direct", null);
        HeldTask.WaitFor(() => launch.Waiting, "the task to reach its test check");
        var before = launch.LiveEvents(started.TaskId!).Count;

        var outcome = await launch.Launcher.InterveneAsync(started.TaskId!, Intervention.Retry, "n", 0);

        Assert.False(outcome.Done);
        Assert.Matches($@"^Task '{started.TaskId}' is being driven by process \d+ since ", outcome.Message);
        Assert.Equal(before, launch.LiveEvents(started.TaskId!).Count);
    }

    private static async Task<string> ApprovedUnmerged(LaunchRepo launch)
    {
        var started = await launch.Launcher.StartAsync("Do it", "direct", null);
        Assert.True(started.Done, started.Message);
        launch.WaitUntilAtRest(started.TaskId!);
        launch.Repo.Git("checkout", "--quiet", "--detach");
        var decided = await launch.Launcher.DecideAsync(started.TaskId!, approve: true, "");
        Assert.True(decided.Done, decided.Message);
        launch.WaitUntilAtRest(started.TaskId!);
        Assert.Single(launch.Repo.Events(started.TaskId!).OfType<MergeHeld>());
        launch.Repo.Git("checkout", "--quiet", "main");
        return started.TaskId!;
    }

    [Fact]
    public async Task The_merge_move_reaches_the_log_and_merges_the_held_branch()
    {
        using var launch = new LaunchRepo();
        var taskId = await ApprovedUnmerged(launch);

        var outcome = await launch.Launcher.InterveneAsync(taskId, Intervention.Merge, "", 0);

        Assert.True(outcome.Done, outcome.Message);
        launch.WaitUntilAtRest(taskId);
        var merged = Assert.Single(launch.Repo.Events(taskId).OfType<Merged>());
        Assert.Equal("main", merged.Into);
        Assert.Equal(launch.Repo.Git("rev-parse", "main"), merged.Commit);
    }

}

public class MergeCommandTests
{
    private static async Task<string> ApprovedUnmerged(CommandedRepo commanded)
    {
        var (_, _, taskId) = await commanded.Start(SimulatedTestRepo.Script(CommandedRepo.Passing));
        commanded.Repo.DetachHead();
        await commanded.Salon("decide", taskId, "approve");
        Assert.Single(commanded.Repo.Events(taskId).OfType<MergeHeld>());
        commanded.Repo.CheckOutBranch("main");
        return taskId;
    }

    [Fact]
    public async Task Salon_merge_resolves_a_task_by_its_address()
    {
        using var commanded = new CommandedRepo();
        var taskId = await ApprovedUnmerged(commanded);
        var address = Assert.IsType<TaskStarted>(commanded.Repo.Events(taskId)[0]).Address!;

        var (exitCode, output) = await commanded.Salon("merge", address);

        Assert.True(exitCode == 0, output);
        Assert.Contains("merged into main", output);
        var merged = Assert.Single(commanded.Repo.Events(taskId).OfType<Merged>());
        Assert.Equal(commanded.Repo.Rev("main"), merged.Commit);
    }

    [Fact]
    public async Task Salon_merge_held_again_exits_non_zero_and_says_not_merged()
    {
        using var commanded = new CommandedRepo();
        var taskId = await ApprovedUnmerged(commanded);
        commanded.Repo.DetachHead();
        var events = commanded.Repo.Events(taskId).Count;

        var (exitCode, output) = await commanded.Salon("merge", taskId);

        Assert.NotEqual(0, exitCode);
        Assert.Contains("not merged:", output);
        Assert.Empty(commanded.Repo.Events(taskId).OfType<Merged>());
        Assert.Equal(events + 1, commanded.Repo.Events(taskId).Count);
    }

    [Fact]
    public async Task Salon_abandon_on_a_task_whose_merge_was_held_declines_it_and_salon_merge_then_refuses()
    {
        using var commanded = new CommandedRepo();
        var taskId = await ApprovedUnmerged(commanded);

        var (abandoned, abandonOutput) = await commanded.Salon("abandon", taskId);
        var (merged, mergeOutput) = await commanded.Salon("merge", taskId);

        Assert.True(abandoned == 0, abandonOutput);
        Assert.NotEqual(0, merged);
        Assert.Contains("declined", mergeOutput);
        var state = TaskState.Fold(commanded.Repo.Events(taskId));
        Assert.True(state.GivenUp);
        Assert.Equal(TaskOutcome.Approved, state.Outcome);
        Assert.Empty(commanded.Repo.Events(taskId).OfType<Merged>());
    }
}
