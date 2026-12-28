using Bunit;
using Microsoft.Extensions.DependencyInjection;
using Salon.Core;
using Salon.UI.Components;
using Salon.UI.World;

namespace Salon.UI.Tests;

public class PauseActsTests
{
    private static readonly PauseSubject Task = PauseSubject.Task("t", "TST-PL-1", null);

    private static PauseHolds Holds(PauseSubject subject, bool own, bool parent) =>
        PauseHolds.Of(subject, node => node == subject.Node ? own : parent && node == PauseNode.Repository);

    private static string Shown(IReadOnlyList<Act> acts) =>
        string.Join("|", acts.Select(a => a.Label + (a.Main ? "*" : "") + (a.Withheld ? "?" : "") + (a.InMenu ? "+" : "")));

    [Theory]
    [InlineData(false, false, "Approve*|Send back|Message|Pause|Abort|Decline")]
    [InlineData(true, false, "Resume*|Approve|Send back|Message|Abort|Decline")]
    [InlineData(false, true, "Approve*|Send back|Message|Resume?|Pause|Abort|Decline")]
    [InlineData(true, true, "Approve*|Send back|Message|Resume?|Abort|Decline")]
    public void A_task_is_offered_the_pause_acts_its_holds_allow(bool own, bool parent, string expected) =>
        Assert.Equal(expected, Shown(Acts.For(new ActState(Stands.Gate) { Message = "Message", Pause = Holds(Task, own, parent) })));

    [Theory]
    [InlineData(false, false, "Message*|Pause|Abort")]
    [InlineData(true, false, "Resume*|Message|Abort")]
    [InlineData(false, true, "Message*|Resume?|Pause|Abort")]
    [InlineData(true, true, "Message*|Resume?|Abort")]
    public void A_desk_is_offered_the_pause_acts_its_holds_allow(bool own, bool parent, string expected) =>
        Assert.Equal(expected, Shown(Acts.For(new ActState(Stands.Idle) { Message = "Message", Pause = Holds(PauseSubject.Desk, own, parent) })));

    [Theory]
    [InlineData(false, "Message*|Pause|Abort")]
    [InlineData(true, "Resume*|Message|Abort")]
    public void A_repository_is_offered_the_pause_acts_its_pause_allows(bool own, string expected) =>
        Assert.Equal(expected, Shown(Acts.For(new ActState(Stands.Idle) { Message = "Message", Pause = Holds(PauseSubject.Repository, own, false) })));

    [Theory]
    [InlineData(false, false, "Message*|Pause|Abort|Pause owner+|Abort owner+|Decline")]
    [InlineData(true, false, "Resume*|Message|Abort|Resume owner?|Pause owner+|Abort owner+|Decline")]
    [InlineData(false, true, "Message*|Resume?|Pause|Abort|Resume owner?|Pause owner+|Abort owner+|Decline")]
    [InlineData(true, true, "Message*|Resume?|Abort|Resume owner?|Pause owner+|Abort owner+|Decline")]
    public void A_plan_is_offered_its_own_and_its_owners_pause_acts(bool own, bool parent, string expected) =>
        Assert.Equal(expected, Shown(Acts.For(new PlanActState
        {
            Message = "Message",
            Decline = true,
            Pause = Holds(PauseSubject.Plan("TST-PL-1"), own, parent),
            // The plan's pause and the repository's hold its owner too.
            OwnerPause = PauseHolds.Of(PauseSubject.Owner("TST-PL-1"),
                node => (own && node == PauseNode.Plan("TST-PL-1")) || (parent && node == PauseNode.Repository)),
        })));

    [Fact]
    public void An_owner_with_its_own_pause_has_Resume_owner_in_the_row_and_Abort_owner_in_the_menu() =>
        Assert.Equal("Message*|Resume owner|Abort owner+", Shown(Acts.For(new PlanActState
        {
            Message = "Message",
            OwnerPause = PauseHolds.Of(PauseSubject.Owner("TST-PL-1"), node => node == PauseNode.Owner("TST-PL-1")),
        })));

    [Fact]
    public void A_task_stopped_with_no_pause_keeps_its_Resume() =>
        Assert.Equal("Resume*|Message|Pause|Abort|Decline",
            Shown(Acts.For(new ActState(Stands.Stopped) { Resume = true, Message = "Message", Pause = Holds(Task, false, false) })));
}

public class PauseToolbarTests : BunitContext
{
    private readonly FakeFeed _feed = new();
    private readonly RecordingPauses _pauses = new();

    public PauseToolbarTests()
    {
        Services.AddSingleton<ITaskFeed>(_feed);
        Services.AddSingleton<ITaskCommands>(new FakeCommands());
        Services.AddSingleton<IPauseCommands>(_pauses);
        JSInterop.Mode = JSRuntimeMode.Loose;
    }

    private IRenderedComponent<Toolbar> Desk(params PauseNode[] paused)
    {
        _feed.Repositories = [new(FakeFeed.Demo, FakeFeed.DemoPath) { Paused = paused }];
        return Render<Toolbar>(p => p.Add(x => x.Repository, FakeFeed.Demo).Add(x => x.Subject, PauseSubject.Desk));
    }

    [Fact]
    public void A_desk_held_by_its_repository_has_Resume_withheld_and_names_it()
    {
        var withheld = Desk(PauseNode.Repository).Find(".withheld");

        Assert.Equal("Resume", withheld.TextContent);
        Assert.Contains("held by the repository", withheld.OuterHtml);
    }

    [Fact]
    public void Abort_does_nothing_until_it_is_confirmed_and_nothing_when_cancelled()
    {
        var cut = Desk();

        cut.Button("Abort").Click();
        Assert.Empty(_pauses.Asked);
        cut.Button("Cancel").Click();
        Assert.Empty(_pauses.Asked);

        cut.Button("Abort").Click();
        cut.Button("Abort").Click();

        Assert.Equal(["abort demo the Desk"], _pauses.Asked);
    }

    [Fact]
    public void A_move_that_could_not_do_all_it_was_asked_is_shown_as_failed_with_its_lines()
    {
        _pauses.Answer = new CommandOutcome(false, "The Desk is paused. The Desk's turn: process 7 could not be ended.");
        var cut = Desk();

        cut.Button("Pause").Click();

        Assert.Contains("process 7 could not be ended", cut.Find(".banner.failed").TextContent);
    }

    [Fact]
    public void A_held_gate_has_Approve_off_and_a_task_paused_by_a_fork_has_no_Resume()
    {
        ForkWait[] forks = [new ForkWait("DEM-FK-1", "demo/@desk", "")];
        var gate = Samples.Running() with { Outcome = TaskOutcome.AwaitingGate, Forks = forks };
        var paused = Samples.Running() with { Outcome = TaskOutcome.Paused, PausedForForks = true, Forks = forks };
        _feed.With(gate);

        Assert.True(Render<Toolbar>(p => p.Add(x => x.Task, gate)).Button("Approve").HasAttribute("disabled"));
        _feed.With(paused);
        Assert.DoesNotContain(Render<Toolbar>(p => p.Add(x => x.Task, paused)).FindAll("button"), b => b.TextContent == "Resume");
    }

    [Fact]
    public void A_task_resumed_after_a_pause_is_no_longer_told_it_is_paused()
    {
        var task = Samples.Running();
        _feed.With(task);
        _pauses.Answer = new CommandOutcome(true, "The task is paused.");
        var cut = Render<Toolbar>(p => p.Add(x => x.Task, task));
        cut.Button("Pause").Click();
        Assert.Contains("is paused", cut.Markup);

        _feed.Repositories = [new(FakeFeed.Demo, FakeFeed.DemoPath) { Paused = [PauseNode.Task(task.TaskId)] }];
        _feed.Publish(task with { Outcome = TaskOutcome.Paused });
        cut.WaitForAssertion(() => cut.Button("Resume"));
        cut.Button("Resume").Click();

        Assert.DoesNotContain("is paused", cut.Markup);
    }

    [Theory]
    [InlineData("finished")]
    [InlineData("given up")]
    [InlineData("archived")]
    public void A_task_that_is_over_is_offered_no_pause_act(string how)
    {
        var task = how switch
        {
            "finished" => Samples.AtGate() with { Finished = true },
            "given up" => Samples.AtGate() with { GivenUpBy = "sean" },
            _ => Samples.AtGate(),
        };
        _feed.With(task);
        _feed.Archived = how == "archived" ? [task] : [];
        _feed.Repositories = [new(FakeFeed.Demo, FakeFeed.DemoPath) { Paused = [PauseNode.Task(task.TaskId)] }];

        var cut = Render<Toolbar>(p => p.Add(x => x.Task, task));

        AssertNoPauseAct(cut);
    }

    [Theory]
    [InlineData("finished")]
    [InlineData("declined")]
    [InlineData("not approved")]
    public void A_plan_the_commands_refuse_is_offered_no_pause_act(string how)
    {
        var view = new PlanView
        {
            Address = new("TST", "PL", 1),
            Title = "T",
            Finished = how == "finished",
            Declined = how == "declined",
            Unapproved = how == "not approved",
        };
        _feed.Repositories = [new(FakeFeed.Demo, FakeFeed.DemoPath) { Paused = [PauseNode.Plan("TST-PL-1")] }];

        var cut = Render<Toolbar>(p => p.Add(x => x.Plan, new RepositoryPlan(FakeFeed.Demo, view)).Add(x => x.Moves, new NoMoves())
            .Add(x => x.MoveState, new PlanMoveState(new SentMoves(), "plan")).Add(x => x.Message, "Message owner"));

        AssertNoPauseAct(cut);
    }

    private static void AssertNoPauseAct(IRenderedComponent<Toolbar> cut) =>
        Assert.DoesNotContain(cut.FindAll("button, .withheld"), one => new[] { "Pause", "Resume", "Abort" }.Any(act => one.TextContent.StartsWith(act, StringComparison.Ordinal)));

    [Theory]
    [InlineData(null, true)]
    [InlineData("a", false)]
    public void A_plans_step_is_offered_no_pause_act(string? step, bool offered)
    {
        var plan = new RepositoryPlan(FakeFeed.Demo, new PlanView { Address = new("TST", "PL", 1), Title = "T", Runs = true });

        var cut = Render<Toolbar>(p => p.Add(x => x.Plan, plan).Add(x => x.Moves, new NoMoves())
            .Add(x => x.MoveState, new PlanMoveState(new SentMoves(), "plan")).Add(x => x.Step, step));

        Assert.Equal(offered, cut.FindAll("button").Any(b => b.TextContent is "Pause" or "Abort"));
        // With no owner to speak to, there is none to pause.
        Assert.DoesNotContain("owner", cut.Markup);
    }

    private sealed class NoMoves : IPlanMoves;
}

internal sealed class RecordingPauses : IPauseCommands
{
    public List<string> Asked { get; } = [];

    public CommandOutcome Answer { get; set; } = new(true, "Done.");

    public Task<CommandOutcome> PauseAsync(string repository, PauseNode node) => Ask("pause", repository, node);

    public Task<CommandOutcome> ResumeAsync(string repository, PauseNode node) => Ask("resume", repository, node);

    public Task<CommandOutcome> AbortAsync(string repository, PauseNode node) => Ask("abort", repository, node);

    private Task<CommandOutcome> Ask(string what, string repository, PauseNode node)
    {
        Asked.Add($"{what} {repository} {node.Describe()}");
        return Task.FromResult(Answer);
    }
}
