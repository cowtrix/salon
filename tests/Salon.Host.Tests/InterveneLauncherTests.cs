using System.Globalization;
using Salon.Cli;
using Salon.Core;
using Salon.Engine;
using Salon.Engine.Tests;
using Salon.UI;

namespace Salon.Host.Tests;

// Each test here starts the stand-in; what was asked of it is then done on the simulation.
[Trait("Tier", "process")]
public class InterveneLauncherTests
{
    private static readonly Workflow Direct = Templates.Load("direct");

    private static string Written(SimulatedLaunch launch, string name, Workflow workflow)
    {
        launch.Repo.Write($"docs/salon/workflows/{name}.json", SalonJson.Serialize(workflow));
        return name + ".json";
    }

    private static async Task<string> Escalated(SimulatedLaunch launch)
    {
        var taskId = await launch.TaskAsync();
        Assert.Contains(launch.Repo.Events(taskId), e => e is Escalated);
        return taskId;
    }

    /// <summary>Makes a move, holds what was asked to be started to what is expected, and does it.</summary>
    private static async Task<(int ExitCode, string Output)> Move(SimulatedLaunch launch, string taskId, Intervention what, string note, long tokens, params string[] asked)
    {
        var outcome = await launch.Launcher.InterveneAsync(taskId, what, note, tokens);
        Assert.True(outcome.Done, outcome.Message);
        Assert.Equal([TaskLauncher.Detached, .. asked], launch.StandIn.Launches[^1].Arguments);
        return await launch.RunLastAsync();
    }

    [Theory]
    [InlineData("")]
    [InlineData("say \"hi\" & echo %PATH% ^ | $(whoami) `id` ; 'quoted' <tag>\nsecond line")]
    public async Task Trying_again_reaches_the_log_with_its_note_and_runs_the_step(string note)
    {
        using var launch = new SimulatedLaunch(SimulatedTestRepo.Script(SimulatedTestRepo.Failing));
        var taskId = await Escalated(launch);

        await Move(launch, taskId, Intervention.Retry, note, 0, note.Length > 0 ? ["retry", taskId, "--note", note] : ["retry", taskId]);

        var retried = Assert.Single(launch.Repo.Events(taskId).OfType<Retried>());
        Assert.Equal(note.Trim(), retried.Note);
        Assert.Equal(2, launch.Repo.Events(taskId).OfType<Escalated>().Count());
    }

    [Theory]
    [InlineData("")]
    [InlineData("not worth it")]
    public async Task Giving_up_reaches_the_log_and_finishes_the_task(string reason)
    {
        using var launch = new SimulatedLaunch(SimulatedTestRepo.Script(SimulatedTestRepo.Failing));
        var taskId = await Escalated(launch);

        await Move(launch, taskId, Intervention.GiveUp, reason, 0, reason.Length > 0 ? ["decline", taskId, "--reason", reason, "--yes"] : ["decline", taskId, "--yes"]);

        Assert.Equal(reason, Assert.Single(launch.Repo.Events(taskId).OfType<GivenUp>()).Reason);
        Assert.Single(launch.Repo.Events(taskId).OfType<TaskFinished>());
        Assert.Single(launch.Repo.Events(taskId).OfType<SummaryRecorded>());
    }

    [Fact]
    public async Task Raising_the_budget_reaches_the_log_with_the_number_and_the_task_goes_on()
    {
        using var launch = new SimulatedLaunch(SimulatedTestRepo.Script(SimulatedTestRepo.Passing with { InputTokens = 100 }));
        var taskId = await launch.TaskAsync(budget: 50);
        Assert.Contains(launch.Repo.Events(taskId), e => e is BudgetExceeded);

        await Move(launch, taskId, Intervention.RaiseBudget, "", 5000, "budget", taskId, "5000");

        Assert.Equal(5000, Assert.Single(launch.Repo.Events(taskId).OfType<BudgetRaised>()).Tokens);
        Assert.Contains(launch.Repo.Events(taskId), e => e is GateOpened);
    }

    [Fact]
    public async Task Raising_the_budget_of_a_task_at_its_gate_adds_to_it_and_the_gate_stays_open()
    {
        using var launch = new SimulatedLaunch();
        var taskId = await launch.TaskAsync(budget: 1_000_000);

        var (exitCode, output) = await Move(launch, taskId, Intervention.RaiseBudget, "", 500, "budget", taskId, "500");

        Assert.True(exitCode == 0, output);
        Assert.Equal(500, Assert.Single(launch.Repo.Events(taskId).OfType<BudgetAdded>()).Tokens);
        Assert.Equal(TaskOutcome.AwaitingGate, TaskState.Fold(launch.Repo.Events(taskId)).Outcome);
        Assert.Single(launch.Repo.Events(taskId).OfType<GateOpened>());
    }

    [Fact]
    public async Task Sending_back_reaches_the_log_with_the_note_and_the_gate_opens_again()
    {
        using var launch = new SimulatedLaunch();
        var late = Direct with { Id = "late", Steps = [.. Direct.Steps.Take(3), new Step { Id = "mid", Kind = StepKind.HumanGate }, new Step { Id = "late", Kind = StepKind.Check, Checks = ["build"] }, Direct.Steps[3]] };
        var taskId = await launch.TaskAsync(workflow: Written(launch, "late", late));

        await Move(launch, taskId, Intervention.SendBack, "  make it smaller  ", 0, "decide", taskId, "revise", "--reason", "make it smaller");

        var events = launch.Repo.Events(taskId);
        Assert.Equal("make it smaller", Assert.Single(events.OfType<GateSentBack>()).Note);
        Assert.Equal(2, events.OfType<GateOpened>().Count());
    }

    private static DraftActs.Send Draft(SimulatedLaunch launch, string taskId, bool edited, bool escalation = false)
    {
        var events = launch.Repo.Events(taskId);
        var gate = TaskState.Fold(events).CurrentStep!;
        return new(escalation ? DraftActs.EscalationSubject(events.OfType<Escalated>().Last().Seq) : DraftActs.GateSubject(gate, events.OfType<GateOpened>().Last(g => g.StepId == gate).Seq), "TST-DR-1", edited);
    }

    [Fact]
    public async Task A_send_back_from_a_draft_passes_its_subject_and_id_and_reaches_the_log_with_them()
    {
        using var launch = new SimulatedLaunch();
        var taskId = await launch.TaskAsync();
        var send = Draft(launch, taskId, edited: true);

        var outcome = await launch.Launcher.InterveneAsync(taskId, Intervention.SendBack, "First line.\nSecond line.", 0, send);

        Assert.True(outcome.Done, outcome.Message);
        Assert.Equal([TaskLauncher.Detached, "decide", taskId, "revise", "--reason", "First line.\nSecond line.", "--subject", send.Subject, "--draft", "TST-DR-1", "--edited"], launch.StandIn.Launches[^1].Arguments);
        await launch.RunLastAsync();
        var sent = Assert.Single(launch.Repo.Events(taskId).OfType<GateSentBack>());
        Assert.Equal(("First line.\nSecond line.", "TST-DR-1", true), (sent.Note, sent.Draft, sent.Edited));
    }

    [Fact]
    public async Task A_retry_from_a_draft_passes_its_subject_and_id_without_the_edited_option_where_the_text_is_the_desks_and_reaches_the_log()
    {
        using var launch = new SimulatedLaunch(SimulatedTestRepo.Script(SimulatedTestRepo.Failing));
        var taskId = await Escalated(launch);
        var send = Draft(launch, taskId, edited: false, escalation: true);

        var outcome = await launch.Launcher.InterveneAsync(taskId, Intervention.Retry, "Try the other way.\nThen the first.", 0, send);

        Assert.True(outcome.Done, outcome.Message);
        Assert.Equal([TaskLauncher.Detached, "retry", taskId, "--note", "Try the other way.\nThen the first.", "--subject", send.Subject, "--draft", "TST-DR-1"], launch.StandIn.Launches[^1].Arguments);
        await launch.RunLastAsync();
        var retried = Assert.Single(launch.Repo.Events(taskId).OfType<Retried>());
        Assert.Equal(("TST-DR-1", false), (retried.Draft, retried.Edited));
    }

    [Fact]
    public async Task A_send_back_from_a_draft_of_an_earlier_gate_opening_is_refused_by_the_launched_command_and_nothing_is_recorded()
    {
        using var launch = new SimulatedLaunch();
        var late = Direct with { Id = "late", Steps = [.. Direct.Steps.Take(3), new Step { Id = "mid", Kind = StepKind.HumanGate }, new Step { Id = "late", Kind = StepKind.Check, Checks = ["build"] }, Direct.Steps[3]] };
        var taskId = await launch.TaskAsync(workflow: Written(launch, "late", late));
        var old = Draft(launch, taskId, edited: false);
        await Move(launch, taskId, Intervention.SendBack, "toolbar", 0, "decide", taskId, "revise", "--reason", "toolbar");
        var before = launch.Repo.Events(taskId).Count;

        var outcome = await launch.Launcher.InterveneAsync(taskId, Intervention.SendBack, "Draft's words.", 0, old);
        var (exit, output) = await launch.RunLastAsync();

        Assert.True(outcome.Done, outcome.Message);
        Assert.NotEqual(0, exit);
        Assert.Contains("gate was opened again", output);
        Assert.Equal(before, launch.Repo.Events(taskId).Count);
    }

    [Fact]
    public async Task A_decision_naming_an_earlier_gate_opening_is_refused_by_the_launched_command_and_one_naming_the_opening_that_waits_goes_through()
    {
        using var launch = new SimulatedLaunch();
        var late = Direct with { Id = "late", Steps = [.. Direct.Steps.Take(3), new Step { Id = "mid", Kind = StepKind.HumanGate }, new Step { Id = "late", Kind = StepKind.Check, Checks = ["build"] }, Direct.Steps[3]] };
        var taskId = await launch.TaskAsync(workflow: Written(launch, "late", late));
        long Opened() => launch.Repo.Events(taskId).OfType<GateOpened>().Last().Seq;
        var shown = Opened();
        var named = shown.ToString(CultureInfo.InvariantCulture);
        await Move(launch, taskId, Intervention.SendBack, "toolbar", 0, "decide", taskId, "revise", "--reason", "toolbar");
        var before = launch.Repo.Events(taskId).Count;

        var decisions = new (Func<Task<CommandOutcome>> Ask, string[] Arguments)[]
        {
            (() => launch.Launcher.DecideAsync(taskId, approve: true, "", shown), ["decide", taskId, "approve", "--subject", named]),
            (() => launch.Launcher.DecideAsync(taskId, approve: false, "", shown), ["decide", taskId, "decline", "--subject", named]),
            (() => launch.Launcher.DecideAsync(taskId, approve: false, "no", shown), ["decide", taskId, "decline", "--reason", "no", "--subject", named]),
            (() => launch.Launcher.InterveneAsync(taskId, Intervention.SendBack, "again", 0, gate: shown), ["decide", taskId, "revise", "--reason", "again", "--subject", named]),
        };
        foreach (var (ask, arguments) in decisions)
        {
            await ask();
            Assert.Equal([TaskLauncher.Detached, .. arguments], launch.StandIn.Launches[^1].Arguments);
            var (exit, output) = await launch.RunLastAsync();

            Assert.NotEqual(0, exit);
            Assert.Contains(SalonSetupException.WorkChanged, output);
            StandIn.NeverDriving(output);
        }

        Assert.Equal(before, launch.Repo.Events(taskId).Count);

        await launch.Launcher.DecideAsync(taskId, approve: true, "", Opened());
        var (approved, said) = await launch.RunLastAsync();

        Assert.True(approved == 0, said);
        Assert.Single(launch.Repo.Events(taskId).OfType<GateDecided>());
    }

    [Fact]
    public async Task A_landings_send_back_from_a_draft_passes_the_subject_and_id_to_plan_decide()
    {
        using var launch = new SimulatedLaunch();
        var plan = new Address("TST", "PL", 1);

        await launch.Launcher.SendBackLandingAsync(plan, "One.\nTwo.", new DraftActs.Send("landing at gate b, commit abc", "TST-DR-3", true));

        Assert.Equal([TaskLauncher.Detached, "plan", "decide", "TST-PL-1", "revise", "--reason", "One.\nTwo.", "--subject", "landing at gate b, commit abc", "--draft", "TST-DR-3", "--edited"], launch.StandIn.Launches[^1].Arguments);
    }

    [Fact]
    public async Task Sending_back_with_no_note_is_refused_with_the_reason_and_changes_nothing()
    {
        using var launch = new SimulatedLaunch();
        var taskId = await launch.TaskAsync();
        var before = launch.Repo.Events(taskId).Count;

        var (exitCode, output) = await Move(launch, taskId, Intervention.SendBack, "   ", 0, "decide", taskId, "revise", "--reason", "");

        Assert.NotEqual(0, exitCode);
        Assert.Contains("note", output);
        StandIn.NeverDriving(output);
        Assert.Equal(before, launch.Repo.Events(taskId).Count);
    }

    [Fact]
    public async Task Resuming_a_task_with_nothing_driving_it_reaches_its_gate()
    {
        using var launch = new SimulatedLaunch();
        var taskId = await launch.TaskAsync();
        var log = Path.Combine(launch.Folder(taskId), "events.jsonl");
        var lines = File.ReadAllLines(log);
        File.WriteAllLines(log, lines[..^2]);
        var before = launch.Repo.Events(taskId).Count(e => e is GateOpened);

        var (_, output) = await Move(launch, taskId, Intervention.Resume, "", 0, "resume", taskId);

        Assert.True(launch.Repo.Events(taskId).Count(e => e is GateOpened) > before, output);
    }

    [Theory]
    [InlineData(Intervention.Retry, "is not waiting after")]
    [InlineData(Intervention.RaiseBudget, "has no budget to add to")]
    public async Task A_move_on_a_task_at_its_gate_is_refused_with_the_reason_and_changes_nothing(Intervention what, string reason)
    {
        using var launch = new SimulatedLaunch();
        var taskId = await launch.TaskAsync();
        var before = launch.Repo.Events(taskId).Count;

        var (exitCode, output) = await Move(
            launch, taskId, what, "x", 1_000_000, what == Intervention.Retry ? ["retry", taskId, "--note", "x"] : ["budget", taskId, "1000000"]);

        Assert.NotEqual(0, exitCode);
        Assert.True(output.Contains(reason, StringComparison.Ordinal), output);
        StandIn.NeverDriving(output);
        Assert.Equal(before, launch.Repo.Events(taskId).Count);
    }

    [Fact]
    public async Task Declining_a_task_at_its_gate_ends_it_declined()
    {
        using var launch = new SimulatedLaunch();
        var taskId = await launch.TaskAsync();

        await Move(launch, taskId, Intervention.GiveUp, "no", 0, "decline", taskId, "--reason", "no", "--yes");

        var state = TaskState.Fold(launch.Repo.Events(taskId));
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
        using var launch = new SimulatedLaunch();

        var outcome = await launch.Launcher.InterveneAsync(id, Intervention.Retry, "", 0);

        Assert.False(outcome.Done);
        Assert.Equal($"'{id}' is not a task id.", outcome.Message);
        Assert.Empty(launch.StandIn.Launches);
    }

    [Fact]
    public async Task A_move_on_a_task_that_is_being_driven_gives_the_locks_message_and_changes_nothing()
    {
        using var launch = new SimulatedLaunch();
        var taskId = await launch.TaskAsync();
        var before = launch.Repo.Events(taskId).Count;

        using (TaskLock.Take(launch.Folder(taskId), taskId))
        {
            var (exitCode, output) = await Move(launch, taskId, Intervention.Retry, "n", 0, "retry", taskId, "--note", "n");

            Assert.Equal(4, exitCode);
            Assert.Matches($@"Task '{taskId}' is being driven by process \d+ since ", output);
            StandIn.NeverDriving(output);
        }

        Assert.Equal(before, launch.Repo.Events(taskId).Count);
    }

    private static async Task<string> ApprovedUnmerged(SimulatedLaunch launch)
    {
        var taskId = await launch.TaskAsync();
        launch.Repo.DetachHead();
        Assert.True((await launch.Launcher.DecideAsync(taskId, approve: true, "")).Done);
        await launch.RunLastAsync();
        Assert.Single(launch.Repo.Events(taskId).OfType<MergeHeld>());
        launch.Repo.CheckOutBranch("main");
        return taskId;
    }

    [Fact]
    public async Task The_merge_move_reaches_the_log_and_merges_the_held_branch()
    {
        using var launch = new SimulatedLaunch();
        var taskId = await ApprovedUnmerged(launch);

        await Move(launch, taskId, Intervention.Merge, "", 0, "merge", taskId);

        var merged = Assert.Single(launch.Repo.Events(taskId).OfType<Merged>());
        Assert.Equal("main", merged.Into);
        Assert.Equal(launch.Repo.Resolve("main"), merged.Commit);
    }

    [Theory]
    [InlineData("merged into main\n", 0, "", true)]
    [InlineData("not merged: no branch is checked out\n", 4, "", true)]
    [InlineData("", 4, "Task 't' is not approved.", false)]
    public async Task A_merge_move_that_drives_nothing_is_done_unless_it_was_refused(string says, int exitCode, string complains, bool done)
    {
        using var launch = new SimulatedLaunch();
        launch.StandIn.Says(says, exitCode, complains);

        var outcome = await launch.Launcher.InterveneAsync("t", Intervention.Merge, "", 0);

        Assert.Equal(done, outcome.Done);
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
    public async Task A_detached_merge_says_it_drives_the_task_where_it_meets_a_conflict()
    {
        using var commanded = new CommandedRepo();
        var taskId = await ApprovedUnmerged(commanded);
        commanded.Repo.Write(CommandedRepo.Written, "their way\n");
        commanded.Repo.CommitPath(CommandedRepo.Written, "the other ok.txt");

        var (_, output) = await commanded.Salon("--detached", "merge", taskId);

        Assert.Contains($"driving {taskId}", output);
        Assert.Single(commanded.Repo.Events(taskId).OfType<MergeReopened>());
    }

    [Fact]
    public async Task A_detached_merge_with_nothing_to_resolve_says_how_it_ended()
    {
        using var commanded = new CommandedRepo();
        var taskId = await ApprovedUnmerged(commanded);

        var (exitCode, output) = await commanded.Salon("--detached", "merge", taskId);

        Assert.True(exitCode == 0, output);
        Assert.Contains("merged into main", output);
        Assert.DoesNotContain("driving ", output);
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
    public async Task Salon_decline_on_a_task_whose_merge_was_held_declines_it_and_salon_merge_then_refuses()
    {
        using var commanded = new CommandedRepo();
        var taskId = await ApprovedUnmerged(commanded);

        var (declined, declineOutput) = await commanded.Salon("decline", taskId);
        var (merged, mergeOutput) = await commanded.Salon("merge", taskId);

        Assert.True(declined == 0, declineOutput);
        Assert.NotEqual(0, merged);
        Assert.Contains("declined", mergeOutput);
        var state = TaskState.Fold(commanded.Repo.Events(taskId));
        Assert.True(state.GivenUp);
        Assert.Equal(TaskOutcome.Approved, state.Outcome);
        Assert.Empty(commanded.Repo.Events(taskId).OfType<Merged>());
    }
}
