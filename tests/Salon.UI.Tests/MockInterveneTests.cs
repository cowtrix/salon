using Salon.Core;
using Salon.Mock;

namespace Salon.UI.Tests;

public class MockInterveneTests
{
    private static MockWorld Load(string name = "thirty-live") => Scenes.Load(name) ?? throw new InvalidOperationException(name);

    private static TaskView Find(MockWorld world, Func<TaskView, bool> which) => world.Tasks.First(which);

    private static TaskView Waiting(MockWorld world, TaskOutcome outcome) => Find(world, t => t.Outcome == outcome && !t.Finished);

    private static TaskView Reload(MockWorld world, TaskView task) => world.Find(task.Repository, task.TaskId)!;

    public static TheoryData<string> SceneNames() => [.. Scenes.All.Select(s => s.Name)];

    [Theory]
    [MemberData(nameof(SceneNames))]
    public void No_scene_has_a_task_that_escalated_or_stopped_for_budget_and_is_finished(string scene)
    {
        var world = Load(scene);

        Assert.All(world.Tasks.Where(t => t.Outcome is TaskOutcome.Escalated or TaskOutcome.BudgetExceeded), t => Assert.False(t.Finished));
    }

    [Fact]
    public void The_thirty_live_scene_has_one_task_escalated_and_one_over_budget_and_both_wait()
    {
        var world = Load();

        var escalated = Waiting(world, TaskOutcome.Escalated);
        var over = Waiting(world, TaskOutcome.BudgetExceeded);
        Assert.True(world.World.Find($"{escalated.Repository}/{escalated.TaskId}")!.WaitsOnHuman);
        Assert.True(world.World.Find($"{over.Repository}/{over.TaskId}")!.WaitsOnHuman);
        Assert.True(world.World.Find($"{escalated.Repository}/{escalated.TaskId}")!.Live);
        Assert.DoesNotContain(world.Tasks.SelectMany(t => new[] { t }), t => t.Finished && t.Outcome is TaskOutcome.Escalated or TaskOutcome.BudgetExceeded);
        Assert.NotNull(escalated.EscalatedStep);
        Assert.NotNull(over.BudgetStop);
    }

    [Fact]
    public async Task Trying_an_escalated_task_again_logs_the_move_starts_the_step_and_clears_the_escalation()
    {
        var world = Load();
        var task = Waiting(world, TaskOutcome.Escalated);
        var others = world.Tasks.Where(t => t.TaskId != task.TaskId).ToList();

        var outcome = await world.InterveneAsync(task.Repository, task.TaskId, Intervention.Retry, "use the other way");

        Assert.True(outcome.Done, outcome.Message);
        Assert.Equal(task.TaskId, outcome.TaskId);
        var after = Reload(world, task);
        Assert.Equal((TaskOutcome.Running, false, null), (after.Outcome, after.Finished, after.EscalatedStep));
        Assert.Equal(task.EventCount + 2, after.EventCount);
        Assert.Equal(StepStatus.Running, after.FindStep(after.CurrentStep!)!.Status);
        Assert.False(world.World.Find($"{task.Repository}/{task.TaskId}")!.WaitsOnHuman);
        Assert.Equal(others, world.Tasks.Where(t => t.TaskId != task.TaskId));

        var twice = await world.InterveneAsync(task.Repository, task.TaskId, Intervention.Retry);
        Assert.Equal((false, $"Task '{task.TaskId}' is not waiting for that."), (twice.Done, twice.Message));
    }

    [Fact]
    public async Task A_wait_set_on_an_escalated_task_is_shown_runs_nothing_and_goes_when_it_is_retried()
    {
        var world = Load();
        var task = Waiting(world, TaskOutcome.Escalated);

        var refused = await world.RetryAfterAsync(task.Repository, task.TaskId, "soon");
        var outcome = await world.RetryAfterAsync(task.Repository, task.TaskId, "SAL-TK-7");

        Assert.False(refused.Done);
        Assert.True(outcome.Done, outcome.Message);
        var after = Reload(world, task);
        Assert.Equal((TaskOutcome.Escalated, "SAL-TK-7"), (after.Outcome, after.WaitsOn));
        Assert.Equal(task.EventCount + 1, after.EventCount);

        await world.InterveneAsync(task.Repository, task.TaskId, Intervention.Retry);

        Assert.Null(Reload(world, task).WaitsOn);
    }

    [Fact]
    public async Task Trying_again_runs_the_step_the_loop_goes_back_to_or_the_failed_step_itself()
    {
        var world = Load();
        var task = Waiting(world, TaskOutcome.Escalated);
        var failed = task.EscalatedStep!;
        var back = task.Loops.FirstOrDefault(l => l.From == failed)?.BackTo ?? failed;

        await world.InterveneAsync(task.Repository, task.TaskId, Intervention.Retry);

        Assert.Equal(back, Reload(world, task).CurrentStep);
        Assert.Equal(StepStatus.Running, Reload(world, task).FindStep(back)!.Status);
    }

    [Fact]
    public async Task Giving_up_an_escalated_task_finishes_it_with_its_outcome_and_it_no_longer_waits_or_lives()
    {
        var world = Load();
        var task = Waiting(world, TaskOutcome.Escalated);

        var outcome = await world.InterveneAsync(task.Repository, task.TaskId, Intervention.GiveUp, "not worth it");

        Assert.True(outcome.Done, outcome.Message);
        var after = Reload(world, task);
        Assert.Equal((TaskOutcome.Escalated, true, true), (after.Outcome, after.Finished, after.SummaryRecorded));
        var node = world.World.Find($"{task.Repository}/{task.TaskId}")!;
        Assert.False(node.WaitsOnHuman);
        Assert.False(node.Live);
        Assert.False((await world.InterveneAsync(task.Repository, task.TaskId, Intervention.GiveUp)).Done);
        Assert.False((await world.InterveneAsync(task.Repository, task.TaskId, Intervention.Retry)).Done);
    }

    [Fact]
    public async Task Giving_up_a_task_over_budget_finishes_it_as_over_budget()
    {
        var world = Load();
        var task = Waiting(world, TaskOutcome.BudgetExceeded);

        var outcome = await world.InterveneAsync(task.Repository, task.TaskId, Intervention.GiveUp);

        Assert.True(outcome.Done, outcome.Message);
        Assert.Equal((TaskOutcome.BudgetExceeded, true), (Reload(world, task).Outcome, Reload(world, task).Finished));
    }

    [Fact]
    public async Task Raising_the_budget_of_a_task_stopped_for_it_grows_it_and_lets_it_go_on()
    {
        var world = Load();
        var task = Waiting(world, TaskOutcome.BudgetExceeded);
        var overrun = task.WeightedTokens!.Value - task.Budget;

        var outcome = await world.InterveneAsync(task.Repository, task.TaskId, Intervention.RaiseBudget, "", overrun + 1);

        Assert.True(outcome.Done, outcome.Message);
        var after = Reload(world, task);
        Assert.Equal((TaskOutcome.Running, null), (after.Outcome, after.BudgetStop));
        Assert.Equal(task.Budget + overrun + 1, after.Budget);
        Assert.False(world.World.Find($"{task.Repository}/{task.TaskId}")!.WaitsOnHuman);
    }

    [Theory]
    [InlineData(0L)]
    [InlineData(-1L)]
    [InlineData(-9_000_000L)]
    public async Task A_raise_that_is_not_positive_is_refused_and_changes_nothing(long tokens)
    {
        var world = Load();
        var task = Waiting(world, TaskOutcome.BudgetExceeded);

        var outcome = await world.InterveneAsync(task.Repository, task.TaskId, Intervention.RaiseBudget, "", tokens);

        Assert.False(outcome.Done);
        Assert.Equal(task, Reload(world, task));
    }

    [Fact]
    public async Task A_raise_that_leaves_the_budget_at_or_under_what_is_used_is_refused_and_one_more_is_taken()
    {
        var world = Load();
        var task = Waiting(world, TaskOutcome.BudgetExceeded);
        var overrun = task.WeightedTokens!.Value - task.Budget;

        var short1 = await world.InterveneAsync(task.Repository, task.TaskId, Intervention.RaiseBudget, "", overrun);
        var short2 = await world.InterveneAsync(task.Repository, task.TaskId, Intervention.RaiseBudget, "", 1);

        Assert.False(short1.Done);
        Assert.False(short2.Done);
        Assert.Contains($"more than {overrun}", short1.Message);
        Assert.Equal(task, Reload(world, task));
        Assert.True((await world.InterveneAsync(task.Repository, task.TaskId, Intervention.RaiseBudget, "", overrun + 1)).Done);
    }

    [Fact]
    public async Task Sending_back_at_a_gate_needs_a_note_then_logs_the_move_and_starts_the_last_author()
    {
        var world = Load("three-repositories");
        var task = world.Tasks.First(t => t.Outcome == TaskOutcome.AwaitingGate);
        var author = task.Steps.Take(task.Steps.ToList().FindIndex(s => s.Status == StepStatus.AwaitingDecision)).Last(s => s.Step.Kind == StepKind.Author).Step.Id;

        var noNote = await world.InterveneAsync(task.Repository, task.TaskId, Intervention.SendBack, "  ");
        Assert.False(noNote.Done);
        Assert.Equal(task, Reload(world, task));

        var outcome = await world.InterveneAsync(task.Repository, task.TaskId, Intervention.SendBack, "smaller");

        Assert.True(outcome.Done, outcome.Message);
        var after = Reload(world, task);
        Assert.Equal((TaskOutcome.Running, false, author), (after.Outcome, after.Finished, after.CurrentStep));
        Assert.Equal(StepStatus.Running, after.FindStep(author)!.Status);
        Assert.Contains("Sent back to", after.Steps.First(s => s.Step.Kind == StepKind.HumanGate).Attempts[0].Decision!.Reason);
        Assert.False(world.World.Find($"{task.Repository}/{task.TaskId}")!.WaitsOnHuman);
    }

    [Fact]
    public async Task A_decision_after_a_send_back_is_refused_because_the_gate_is_no_longer_open()
    {
        var world = Load("three-repositories");
        var task = world.Tasks.First(t => t.Outcome == TaskOutcome.AwaitingGate);
        await world.InterveneAsync(task.Repository, task.TaskId, Intervention.SendBack, "smaller");

        var decided = await world.DecideAsync(task.Repository, task.TaskId, true, "");

        Assert.False(decided.Done);
    }

    [Theory]
    [InlineData(Intervention.SendBack)]
    [InlineData(Intervention.Retry)]
    [InlineData(Intervention.RaiseBudget)]
    [InlineData(Intervention.GiveUp)]
    [InlineData(Intervention.Resume)]
    public async Task A_move_on_a_task_that_is_running_and_driven_is_refused_and_changes_nothing(Intervention what)
    {
        var world = Load();
        var task = Find(world, t => t.Outcome == TaskOutcome.Running && t.DrivenBy is not null);

        var outcome = await world.InterveneAsync(task.Repository, task.TaskId, what, "n", 1_000_000);

        Assert.False(outcome.Done);
        Assert.Equal($"Task '{task.TaskId}' is not waiting for that.", outcome.Message);
        Assert.Equal(task, Reload(world, task));
    }

    [Theory]
    [InlineData(Intervention.Retry)]
    [InlineData(Intervention.RaiseBudget)]
    [InlineData(Intervention.Resume)]
    public async Task A_move_on_a_task_at_its_gate_that_does_not_belong_to_a_gate_is_refused(Intervention what)
    {
        var world = Load("three-repositories");
        var task = world.Tasks.First(t => t.Outcome == TaskOutcome.AwaitingGate);

        var outcome = await world.InterveneAsync(task.Repository, task.TaskId, what, "n", 1_000_000);

        Assert.False(outcome.Done);
        Assert.Equal(task, Reload(world, task));
    }

    [Fact]
    public async Task Declining_a_task_at_its_gate_ends_it_escalated_and_declined_and_it_no_longer_waits()
    {
        var world = Load("three-repositories");
        var task = world.Tasks.First(t => t.Outcome == TaskOutcome.AwaitingGate);

        var outcome = await world.InterveneAsync(task.Repository, task.TaskId, Intervention.GiveUp, "no");

        Assert.True(outcome.Done, outcome.Message);
        var after = Reload(world, task);
        Assert.Equal((TaskOutcome.Escalated, true, true), (after.Outcome, after.Finished, after.GivenUp));
        Assert.False(world.World.Find($"{task.Repository}/{task.TaskId}")!.WaitsOnHuman);
    }

    [Theory]
    [InlineData(Intervention.SendBack)]
    [InlineData(Intervention.Retry)]
    [InlineData(Intervention.RaiseBudget)]
    public async Task A_move_that_belongs_to_the_other_waiting_state_is_refused(Intervention what)
    {
        var world = Load();
        var escalated = Waiting(world, TaskOutcome.Escalated);
        var over = Waiting(world, TaskOutcome.BudgetExceeded);

        var onEscalated = what == Intervention.Retry ? null : await world.InterveneAsync(escalated.Repository, escalated.TaskId, what, "n", 1_000_000);
        var onOver = what == Intervention.RaiseBudget ? null : await world.InterveneAsync(over.Repository, over.TaskId, what, "n", 1_000_000);

        Assert.False(onEscalated?.Done ?? false);
        Assert.False(onOver?.Done ?? false);
        Assert.Equal(escalated, Reload(world, escalated));
        Assert.Equal(over, Reload(world, over));
    }

    [Fact]
    public async Task A_task_that_stalled_is_resumed_and_then_is_driven()
    {
        var world = Load();
        var task = Find(world, t => t.Outcome == TaskOutcome.Running && t.DrivenBy is null);

        var outcome = await world.InterveneAsync(task.Repository, task.TaskId, Intervention.Resume);

        Assert.True(outcome.Done, outcome.Message);
        Assert.NotNull(Reload(world, task).DrivenBy);
        Assert.False((await world.InterveneAsync(task.Repository, task.TaskId, Intervention.Resume)).Done);
    }

    [Fact]
    public async Task A_move_on_a_task_that_is_not_there_is_refused_with_its_name()
    {
        var world = Load();

        var outcome = await world.InterveneAsync("demo", "no-such-task", Intervention.Retry);

        Assert.Equal((false, "There is no task 'no-such-task' in 'demo'."), (outcome.Done, outcome.Message));
        Assert.False((await world.InterveneAsync("elsewhere", world.Tasks[0].TaskId, Intervention.Retry)).Done);
    }

    [Fact]
    public async Task A_move_tells_the_page_the_world_changed_and_a_refusal_does_not()
    {
        var world = Load();
        var task = Waiting(world, TaskOutcome.Escalated);
        var changes = 0;
        ((IWorldFeed)world).Changed += () => changes++;

        await world.InterveneAsync(task.Repository, task.TaskId, Intervention.RaiseBudget, "", 5);
        Assert.Equal(0, changes);

        await world.InterveneAsync(task.Repository, task.TaskId, Intervention.Retry);
        Assert.Equal(1, changes);
    }
}
