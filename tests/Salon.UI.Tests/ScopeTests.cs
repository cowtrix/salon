using Salon.Core;

namespace Salon.UI.Tests;

public class ScopeTests
{
    private const string Desk = "demo/@desk";
    private const string Plan = "demo/@plan/TST-PL-1";
    private const string Bare = "demo/@plan/TST-PL-2";
    private const string StepA = Plan + "/a";
    private const string StepB = Plan + "/b";
    private const string Gate = Plan + "/c";
    private const string Task = "demo/t1";
    private const string Other = "demo/t2";
    private const string Agent = Task + "/implement";
    private const string Check = Task + "/check";
    private const string Board = Task + "/@board/notes";
    private const string Attempt = Agent + "/2";
    private const string Solo = "demo/solo";
    private const string Loose = "demo/loose";

    private static readonly WorldLink Hands = new(Agent, Check, LinkKind.HandsOverTo, LinkState.Done);
    private static readonly WorldLink Talks = new(Agent, Desk, LinkKind.TalksTo, LinkState.Live);
    private static readonly WorldLink Before = new(StepA, StepB, LinkKind.ComesBefore, LinkState.Waiting);
    private static readonly WorldLink Spawned = new(Loose, Solo, LinkKind.Spawned, LinkState.Done);

    private static WorldNode Node(string id, NodeKind kind, string? parent) =>
        new() { Id = id, Kind = kind, Label = id[(id.LastIndexOf('/') + 1)..], Parent = parent, Repository = "demo" };

    /// <summary>
    /// A plan of three steps, the first with two tasks: one of an agent with two attempts, a check and a board, the
    /// other of nothing. A plan of no steps. Two tasks of no plan, one of them holding nothing.
    /// </summary>
    private static WorldSession Session()
    {
        var session = new WorldSession();
        session.Show(new WorldView(
            [
                Node("demo", NodeKind.Repository, null),
                Node(Desk, NodeKind.Desk, "demo"),
                Node(Plan, NodeKind.Plan, Desk),
                Node(Bare, NodeKind.Plan, Desk),
                Node(StepA, NodeKind.PlanStep, Plan),
                Node(StepB, NodeKind.PlanStep, Plan),
                Node(Gate, NodeKind.PlanStep, Plan) with { Marks = ["gate"] },
                Node(Task, NodeKind.Task, StepA),
                Node(Other, NodeKind.Task, StepA),
                Node(Agent, NodeKind.Agent, Task),
                Node(Check, NodeKind.Check, Task),
                Node(Board, NodeKind.Board, Task),
                Node(Agent + "/1", NodeKind.Attempt, Agent),
                Node(Attempt, NodeKind.Attempt, Agent),
                Node(Solo, NodeKind.Task, "demo"),
                Node(Loose, NodeKind.Task, "demo"),
                Node(Loose + "/implement", NodeKind.Agent, Loose),
            ],
            [Hands, Talks, Before, Spawned]));
        return session;
    }

    public static TheoryData<string?, string?> Selections() => new()
    {
        { Plan, Plan },
        { StepA, StepA },
        { StepB, Plan },
        { Gate, Plan },
        { Task, Task },
        { Other, StepA },
        { Check, Task },
        { Board, Task },
        { Agent, Task },
        { Attempt, Task },
        { Hands.Id, Task },
        { Talks.Id, Task },
        { Before.Id, Plan },
        { Loose, Loose },
        { Loose + "/implement", Loose },
        { Solo, null },
        { Spawned.Id, null },
        { Bare, null },
        { Desk, null },
        { "demo", null },
        { "no/such", null },
        { null, null },
    };

    [Theory]
    [MemberData(nameof(Selections))]
    public void The_scope_is_the_nearest_plan_step_or_task_that_holds_something_at_or_above_what_is_selected(string? selected, string? scope)
    {
        var session = Session();

        session.Select(selected);

        Assert.Equal(scope, session.Scope);
    }

    [Fact]
    public void A_thing_holds_a_scene_when_it_is_a_plan_a_step_or_a_task_with_something_in_it()
    {
        var session = Session();

        Assert.Equal(
            [Plan, StepA, Task, Loose],
            session.World.Nodes.Where(n => session.HoldsScene(n.Id)).Select(n => n.Id));
        Assert.False(session.HoldsScene("no/such"));
        Assert.False(session.HoldsScene(Hands.Id));
    }

    [Fact]
    public void An_agent_with_attempts_holds_no_scene_and_neither_does_a_repository_or_a_Desk_that_holds_things()
    {
        var session = Session();

        Assert.All(new[] { Agent, "demo", Desk }, id =>
        {
            Assert.NotEmpty(session.World.Children(id));
            Assert.False(session.HoldsScene(id));
        });
    }

    [Fact]
    public void The_scope_follows_the_selection_and_not_the_focus()
    {
        var session = Session();
        session.Select(Check);

        session.ClearTo(Check);
        Assert.Null(session.Scope);

        session.Select(StepA);
        session.Move(FocusMove.In);
        Assert.Equal(Task, session.Focus);
        Assert.Equal(StepA, session.Scope);
    }

    [Fact]
    public void Leaving_goes_up_one_scope_at_a_time_with_focus_left_on_what_was_come_out_of()
    {
        var session = Session();
        var changes = 0;
        session.Changed += () => changes++;
        session.Select(Attempt);
        Assert.Equal((Attempt, Attempt, Task, 1), (session.Selected, session.Focus, session.Scope, changes));

        session.Leave();
        Assert.Equal((StepA, Task, StepA, 2), (session.Selected, session.Focus, session.Scope, changes));

        session.Leave();
        Assert.Equal((Plan, StepA, Plan, 3), (session.Selected, session.Focus, session.Scope, changes));

        session.Leave();
        Assert.Equal(((string?)null, Plan, (string?)null, 4), (session.Selected, session.Focus, session.Scope, changes));

        session.Leave();
        Assert.Equal(((string?)null, Plan, (string?)null), (session.Selected, session.Focus, session.Scope));
    }

    [Fact]
    public void Leaving_the_scene_of_a_task_of_no_plan_selects_nothing_and_leaves_focus_on_the_task()
    {
        var session = Session();
        session.Select(Loose + "/implement");

        session.Leave();

        Assert.Equal(((string?)null, Loose, (string?)null), (session.Selected, session.Focus, session.Scope));
    }

    [Fact]
    public void Leaving_with_a_link_selected_goes_up_from_the_scope_the_link_starts_in()
    {
        var session = Session();
        session.Select(Hands.Id);

        session.Leave();
        Assert.Equal((StepA, Task), (session.Selected, session.Focus));

        session.Select(Before.Id);
        session.Leave();
        Assert.Equal(((string?)null, Plan), (session.Selected, session.Focus));
    }

    [Fact]
    public void Leaving_with_something_selected_at_the_top_clears_the_selection_and_keeps_the_focus()
    {
        var session = Session();
        session.Select(Solo);

        session.Leave();

        Assert.Equal(((string?)null, Solo), (session.Selected, session.Focus));
    }

    [Fact]
    public void A_link_between_steps_is_spoken_and_named_as_one_coming_before_the_other()
    {
        var session = Session();

        Assert.Equal("Comes before", WorldSession.KindName(LinkKind.ComesBefore));
        Assert.Contains("comes before", session.SpokenName(Before));
    }
}
