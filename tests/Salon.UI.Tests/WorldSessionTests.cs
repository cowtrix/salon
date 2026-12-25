using Salon.Core;

namespace Salon.UI.Tests;

public class SelectionFallsToWhatSurvivesTests
{
    private static WorldView Without(WorldView world, Func<string, bool> gone, bool keepLinks = true) =>
        new(world.Nodes.Where(n => !gone(n.Id)), keepLinks ? world.Links.Where(l => !gone(l.From) && !gone(l.To)) : []);

    private static WorldSession Selecting(string id)
    {
        var session = BarWorld.Session();
        session.Select(id);
        return session;
    }

    [Fact]
    public void A_link_that_goes_with_the_node_it_started_from_leaves_what_that_node_sat_inside()
    {
        var link = new WorldLink("r/t1/c", "r/t1/b", LinkKind.HandsOverTo, LinkState.Done);
        var session = Selecting(link.Id);
        Assert.Equal(link.Id, session.Selected);

        session.Show(Without(session.World, id => id == "r/t1/c"));

        Assert.Equal("r/t1", session.Selected);
    }

    [Theory]
    [InlineData("q/t/x")]
    [InlineData("q")]
    public void A_whole_repository_that_goes_leaves_nothing_selected(string selected)
    {
        var session = Selecting(selected);

        session.Show(Without(session.World, id => id == "q" || id.StartsWith("q/", StringComparison.Ordinal)));

        Assert.Null(session.Selected);
    }
}

public class HeldWordsTests
{
    private static WorldNode Desk(string repository) =>
        new() { Id = WorldView.DeskNodeId(repository), Kind = NodeKind.Desk, Label = "Desk", Repository = repository, MayBeTalkedTo = true };

    private static WorldSession Session()
    {
        var session = new WorldSession();
        session.Show(new WorldView(
            [new() { Id = "a", Kind = NodeKind.Repository, Label = "a", Repository = "a" }, Desk("a"), new() { Id = "b", Kind = NodeKind.Repository, Label = "b", Repository = "b" }, Desk("b")],
            []));
        return session;
    }

    [Fact]
    public void Words_left_unsent_wait_for_the_Desk_they_were_typed_to_and_no_other()
    {
        var session = Session();
        session.HoldOnDesk("a");
        session.HeldText = "about a";
        session.ReleaseHold();

        session.HoldOnDesk("b");
        Assert.Equal("", session.HeldText);
        session.HeldText = "about b";
        session.ReleaseHold();

        session.HoldOnDesk("a");
        Assert.Equal("about a", session.HeldText);
    }

    [Fact]
    public void A_line_kept_after_its_hold_ended_comes_back_at_the_next_hold_on_that_Desk()
    {
        var session = Session();
        session.HoldOnDesk("a");
        session.ReleaseHold();

        session.Keep(WorldView.DeskNodeId("a"), "lost on its way");
        session.HoldOnDesk("a");

        Assert.Equal("lost on its way", session.HeldText);
    }
}

public class SurvivingSelectionTests
{
    private static WorldNode Node(string id, string? parent, NodeKind kind = NodeKind.Task) =>
        new() { Id = id, Kind = kind, Label = id, Parent = parent, Repository = "r" };

    [Fact]
    public async Task A_world_whose_parents_form_a_cycle_does_not_hold_the_walk_to_a_survivor_for_ever()
    {
        var session = new WorldSession();
        session.Show(new WorldView([Node("r", null, NodeKind.Repository), Node("a", "b"), Node("b", "a")], []));
        session.Select("a");

        var walk = Task.Run(() => session.Show(new WorldView([Node("r", null, NodeKind.Repository)], [])));

        Assert.Same(walk, await Task.WhenAny(walk, Task.Delay(TimeSpan.FromSeconds(10))));
        Assert.Null(session.Selected);
        Assert.Null(session.Focus);
    }

    [Fact]
    public void A_selection_and_a_focus_that_have_gone_fall_to_the_nearest_ancestor_that_is_left()
    {
        var session = new WorldSession();
        session.Show(new WorldView([Node("r", null, NodeKind.Repository), Node("t", "r"), Node("s", "t")], []));
        session.Select("s");

        session.Show(new WorldView([Node("r", null, NodeKind.Repository)], []));

        Assert.Equal(("r", "r"), (session.Selected, session.Focus));
    }
}

public class DeskSubjectTests
{
    [Fact]
    public void With_nothing_selected_the_subject_is_the_desk_of_a_repository_with_no_tasks_and_no_one_is_listening()
    {
        var session = new WorldSession();
        session.Show(WorldView.Of([new("a"), new("b")], []));

        Assert.Equal(WorldView.DeskNodeId("a"), session.Subject!.Id);
        Assert.Equal(NodeKind.Desk, session.Subject.Kind);
        Assert.Null(session.Listener);

        session.LookAt("b");
        Assert.Equal(WorldView.DeskNodeId("b"), session.Subject!.Id);
        Assert.Null(session.Listener);
    }

    [Fact]
    public void The_desk_of_a_missing_repository_is_still_its_subject()
    {
        var session = new WorldSession();
        session.Show(WorldView.Of([new("gone", Missing: true)], []));

        Assert.Equal(WorldView.DeskNodeId("gone"), session.Subject!.Id);
        Assert.Null(session.Listener);
    }
}

public class WorldSessionTests
{
    private static WorldNode Node(string id, NodeKind kind, string? parent = null, string repository = "demo") =>
        new() { Id = id, Kind = kind, Label = id[(id.LastIndexOf('/') + 1)..], Parent = parent, Repository = repository };

    private static WorldNode Task(string id, string repository = "demo", bool live = false, bool waits = false) =>
        Node($"{repository}/{id}", NodeKind.Task, repository, repository) with { Live = live, WaitsOnHuman = waits, TaskId = id };

    /// <summary>Two repositories. demo has a Desk, a board and four tasks given finished first; t-live has three parts, a board and an agent with two attempts.</summary>
    private static WorldView World(params string[] without)
    {
        WorldNode[] nodes =
        [
            Node("demo", NodeKind.Repository),
            Node("other", NodeKind.Repository, repository: "other"),
            Task("t-done"),
            Task("t-live", live: true),
            Task("t-waits", live: true, waits: true),
            Task("t-live2", live: true),
            Node("demo/@board/notes", NodeKind.Board, "demo"),
            Node("demo/@desk", NodeKind.Desk, "demo") with { MayBeTalkedTo = true },
            Node("demo/t-live/@board/swarm", NodeKind.Board, "demo/t-live"),
            Node("demo/t-live/implement", NodeKind.Agent, "demo/t-live"),
            Node("demo/t-live/check", NodeKind.Check, "demo/t-live"),
            Node("demo/t-live/approve", NodeKind.Gate, "demo/t-live"),
            Node("demo/t-live/implement/1", NodeKind.Attempt, "demo/t-live/implement"),
            Node("demo/t-live/implement/2", NodeKind.Attempt, "demo/t-live/implement"),
            Task("o-1", "other", live: true),
        ];
        WorldLink[] links =
        [
            new("demo/t-live/implement", "demo/t-live/check", LinkKind.HandsOverTo, LinkState.Done),
            new("demo/t-live/approve", "demo/t-live/implement", LinkKind.SendsBack, LinkState.Live, 2, 3),
        ];
        return new WorldView(nodes.Where(n => !without.Contains(n.Id)), links.Where(l => !without.Contains(l.From) && !without.Contains(l.To)));
    }

    private static WorldSession Session(params string[] without)
    {
        var session = new WorldSession();
        session.Show(World(without));
        return session;
    }

    private static string[] Ids(IEnumerable<WorldNode> nodes) => [.. nodes.Select(n => n.Id)];

    private static WorldSession Waiting(string id)
    {
        var world = World();
        var session = new WorldSession();
        session.Show(new WorldView(world.Nodes.Select(n => n.Id == id ? n with { WaitsOnHuman = true } : n), world.Links));
        return session;
    }

    [Theory]
    [InlineData("demo/t-live2", null, false)]
    [InlineData("demo/t-live/approve", "demo/t-live/approve", true)]
    [InlineData("demo/t-live", "demo/t-live", false)]
    public void Selecting_in_place_leaves_the_column_closed_but_over_what_waits_and_has_no_inside(string id, string? waits, bool open)
    {
        var session = Waiting(waits ?? "");
        session.Select("demo");

        session.SelectInPlace(id);

        Assert.Equal((id, open), (session.Selected, session.ColumnOpen));
    }

    [Fact]
    public void Selecting_a_step_in_place_goes_by_the_task_it_selects()
    {
        var session = new WorldSession();
        session.Show(new WorldView(
            [
                Node("demo", NodeKind.Repository),
                Node("demo/step", NodeKind.PlanStep, "demo"),
                Node("demo/step/t", NodeKind.Task, "demo/step") with { WaitsOnHuman = true },
            ],
            []));

        session.SelectInPlace("demo/step");

        Assert.Equal(("demo/step/t", true), (session.Selected, session.ColumnOpen));
    }

    [Fact]
    public void Selecting_what_is_selected_opens_its_column_and_closing_keeps_it_selected()
    {
        var session = Session();
        var changes = 0;
        session.SelectInPlace("demo/t-live");
        session.Changed += () => changes++;

        session.Select("demo/t-live");
        Assert.True(session.ColumnOpen);

        session.CloseColumn();
        Assert.Equal(("demo/t-live", false), (session.Selected, session.ColumnOpen));
        Assert.Equal(2, changes);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Leaving_a_scene_keeps_the_column_open_or_closed_as_it_was(bool open)
    {
        var session = Session();
        session.Select("demo/t-live/implement", open);

        session.Leave();

        Assert.Equal((null, open), (session.Selected, session.ColumnOpen));
    }

    [Theory]
    [InlineData("ArrowRight")]
    [InlineData("ArrowDown")]
    public void Right_and_down_move_focus_to_the_next_sibling(string key)
    {
        var session = Session();
        session.Move(FocusMove.Next);
        Assert.Equal("demo", session.Focus);

        Assert.True(session.Press(key));

        Assert.Equal("other", session.Focus);
        Assert.Equal("other", session.Repository);
        Assert.Null(session.Selected);
    }

    [Theory]
    [InlineData("ArrowLeft")]
    [InlineData("ArrowUp")]
    public void Left_and_up_move_focus_to_the_previous_sibling(string key)
    {
        var session = Session();
        session.Select("other");

        Assert.True(session.Press(key));

        Assert.Equal("demo", session.Focus);
        Assert.Equal("other", session.Selected);
    }

    [Fact]
    public void With_no_focus_an_arrow_lands_on_the_first_repository()
    {
        var session = Session();

        Assert.True(session.Press("ArrowLeft"));

        Assert.Equal("demo", session.Focus);
    }

    [Fact]
    public void Enter_goes_into_what_a_node_holds_and_selects_a_node_that_holds_nothing()
    {
        var session = Session();
        session.Move(FocusMove.Next);

        Assert.True(session.Press("Enter"));
        Assert.Equal("demo/@desk", session.Focus);
        Assert.Null(session.Selected);

        Assert.True(session.Press("Enter"));
        Assert.Equal("demo/@desk", session.Selected);
        Assert.Equal("demo/@desk", session.Focus);
    }

    [Fact]
    public void Space_selects_what_has_focus_and_with_no_focus_is_not_a_key_of_the_session()
    {
        var session = Session();
        var changes = 0;
        session.Changed += () => changes++;

        Assert.False(session.Press(" "));
        Assert.Equal(0, changes);

        session.Move(FocusMove.Next);
        // A node that holds things is selected, where Enter would go into it.
        session.Press(" ");
        Assert.Equal(("demo", "demo"), (session.Selected, session.Focus));

        session.Move(FocusMove.In);
        changes = 0;

        Assert.True(session.Press(" "));
        Assert.Equal("demo/@desk", session.Selected);
        Assert.Equal(1, changes);
    }

    [Fact]
    public void Escape_clears_a_selection_and_keeps_focus_and_otherwise_comes_out_to_the_parent()
    {
        var session = Session();
        session.Select("demo/t-live");

        Assert.True(session.Press("Escape"));
        Assert.Null(session.Selected);
        Assert.Equal("demo/t-live", session.Focus);

        Assert.True(session.Press("Escape"));
        Assert.Equal("demo", session.Focus);
        Assert.Null(session.Selected);

        Assert.True(session.Press("Escape"));
        Assert.Equal("demo", session.Focus);
    }

    [Theory]
    [InlineData("a")]
    [InlineData("enter")]
    [InlineData("")]
    public void A_key_it_does_not_know_answers_false_and_changes_nothing(string key)
    {
        var session = Session();
        session.Select("demo/t-live");
        var changes = 0;
        session.Changed += () => changes++;

        Assert.False(session.Press(key));

        Assert.Equal(0, changes);
        Assert.Equal(("demo/t-live", "demo/t-live"), (session.Selected, session.Focus));
    }

    [Fact]
    public void Going_to_a_node_raises_wanted_with_its_id_and_makes_its_repository_current()
    {
        var session = Session();
        var wanted = new List<string>();
        var changes = 0;
        session.Wanted += wanted.Add;
        session.Changed += () => changes++;
        Assert.Equal("demo", session.Repository);

        session.GoTo("other/o-1");

        Assert.Equal(["other/o-1"], wanted);
        Assert.Equal("other", session.Repository);
        Assert.Equal(1, changes);
        Assert.Null(session.Selected);
        Assert.Null(session.Focus);

        session.GoTo("demo");

        Assert.Equal(["other/o-1", "demo"], wanted);
        Assert.Equal("demo", session.Repository);
    }

    [Fact]
    public void Going_to_something_that_is_not_in_the_world_does_nothing()
    {
        var session = Session();
        var wanted = new List<string>();
        var changes = 0;
        session.Wanted += wanted.Add;
        session.Changed += () => changes++;

        session.GoTo("nowhere");
        session.GoTo("demo/t-live/implement>HandsOverTo>demo/t-live/check");

        Assert.Empty(wanted);
        Assert.Equal(0, changes);
        Assert.Equal("demo", session.Repository);
    }

    [Fact]
    public void A_repository_gives_its_desk_then_boards_then_tasks_waiting_live_and_finished()
    {
        var session = Session();

        Assert.Equal(["demo", "other"], Ids(session.Children(null)));
        Assert.Equal(
            ["demo/@desk", "demo/@board/notes", "demo/t-waits", "demo/t-live", "demo/t-live2", "demo/t-done"],
            Ids(session.Children("demo")));
    }

    [Fact]
    public void A_task_gives_its_parts_in_the_order_given_and_its_boards_after()
    {
        var session = Session();

        Assert.Equal(
            ["demo/t-live/implement", "demo/t-live/check", "demo/t-live/approve", "demo/t-live/@board/swarm"],
            Ids(session.Children("demo/t-live")));
        Assert.Equal(["demo/t-live/implement/1", "demo/t-live/implement/2"], Ids(session.Children("demo/t-live/implement")));
    }

    [Fact]
    public void Siblings_and_parent_follow_what_sits_inside_what()
    {
        var session = Session();

        Assert.Equal(Ids(session.Children("demo/t-live")), Ids(session.Siblings("demo/t-live/check")));
        Assert.Equal(["demo", "other"], Ids(session.Siblings("other")));
        Assert.Equal("demo/t-live", session.Parent("demo/t-live/check")!.Id);
        Assert.Null(session.Parent("demo"));
        Assert.Empty(session.Siblings("no-such"));
    }

    [Fact]
    public void The_first_repository_is_current_until_the_person_goes_elsewhere()
    {
        var session = Session();
        Assert.Equal("demo", session.Repository);

        session.LookAt("other");
        Assert.Equal("other", session.Repository);

        session.LookAt("no-such");
        session.LookAt("demo/t-live");
        Assert.Equal("other", session.Repository);

        session.Select("demo/t-live/check");
        Assert.Equal("demo", session.Repository);
    }

    [Fact]
    public void Selecting_a_node_focuses_it_and_an_unknown_id_selects_nothing()
    {
        var session = Session();
        var changes = 0;
        session.Changed += () => changes++;

        session.Select("demo/t-live/check");
        Assert.Equal(("demo/t-live/check", "demo/t-live/check"), (session.Selected, session.Focus));
        Assert.Equal(NodeKind.Check, session.SelectedNode!.Kind);
        Assert.Equal(1, changes);

        session.Select("demo/no-such");
        Assert.Null(session.Selected);
        Assert.Equal("demo/t-live/check", session.Focus);

        session.Select("demo/t-live");
        session.Clear();
        Assert.Null(session.Selected);
    }

    [Fact]
    public void A_link_is_selected_by_its_id_and_is_no_node()
    {
        var session = Session();
        var link = session.World.Links[0];

        session.Select(link.Id);

        Assert.Equal(link, session.SelectedLink);
        Assert.Null(session.SelectedNode);
        Assert.Null(session.Subject);
        Assert.Null(session.Focus);
    }

    [Fact]
    public void With_nothing_selected_the_subject_is_the_desk_of_the_current_repository_or_the_repository()
    {
        var session = Session();
        Assert.Equal("demo/@desk", session.Subject!.Id);

        session.LookAt("other");
        Assert.Equal("other", session.Subject!.Id);

        session.Select("demo/t-live");
        Assert.Equal("demo/t-live", session.Subject!.Id);

        Assert.Null(new WorldSession().Subject);
    }

    [Fact]
    public void Focus_starts_on_the_selection_or_the_first_repository()
    {
        var fresh = Session();
        Assert.True(fresh.Move(FocusMove.Next));
        Assert.Equal("demo", fresh.Focus);

        var selected = Session();
        selected.Select("demo/t-live");
        Assert.True(selected.Move(FocusMove.In));
        Assert.Equal("demo/t-live/implement", selected.Focus);

        Assert.False(new WorldSession().Move(FocusMove.Next));
    }

    [Fact]
    public void Focus_moves_by_sibling_child_and_parent_and_stops_at_the_ends()
    {
        var session = Session();
        session.Move(FocusMove.Next);

        Assert.False(session.Move(FocusMove.Previous));
        Assert.False(session.Move(FocusMove.Out));
        Assert.True(session.Move(FocusMove.In));
        Assert.Equal("demo/@desk", session.Focus);
        Assert.False(session.Move(FocusMove.In));

        string[] expected = ["demo/@board/notes", "demo/t-waits", "demo/t-live"];
        foreach (var id in expected)
        {
            Assert.True(session.Move(FocusMove.Next));
            Assert.Equal(id, session.Focus);
        }

        Assert.True(session.Move(FocusMove.Previous));
        Assert.Equal("demo/t-waits", session.Focus);
        Assert.True(session.Move(FocusMove.Out));
        Assert.Equal("demo", session.Focus);
        Assert.True(session.Move(FocusMove.Next));
        Assert.Equal(("other", "other"), (session.Focus, session.Repository));
        Assert.False(session.Move(FocusMove.Next));
        Assert.Null(session.Selected);
    }

    [Fact]
    public void What_the_reader_closes_about_the_selection_stays_closed_in_the_list_until_it_is_selected_anew()
    {
        var session = Session();
        session.Select("demo/t-live/implement/1");

        session.Open("demo/t-live", false);
        session.Show(World());

        Assert.False(session.IsListOpen("demo/t-live"));
        // The plane still opens what the selection is in.
        Assert.True(session.IsOpened("demo/t-live"));
        Assert.Equal(("demo/t-live/implement/1", "demo/t-live"), (session.Selected, session.Focus));

        session.PressListed("Enter");
        Assert.True(session.IsListOpen("demo/t-live"));
        Assert.Equal("demo/t-live/implement", session.Focus);

        session.Open("demo/t-live", false);
        session.Select("demo/t-live/implement/2");
        Assert.True(session.IsListOpen("demo/t-live"));
    }

    [Fact]
    public void A_plan_that_finishes_under_the_keyboard_leaves_folded_history_folded()
    {
        WorldView With(bool live) => new(
            [
                Node("demo", NodeKind.Repository),
                Node("demo/done", NodeKind.Plan, "demo"),
                Node("demo/plan", NodeKind.Plan, "demo") with { Live = live },
            ],
            []);
        var session = new WorldSession();
        session.Show(With(live: true));
        session.ToggleHistory("demo");
        session.ToggleHistory("demo");
        session.Select("demo/plan");

        session.Show(With(live: false));

        Assert.False(session.HistoryShown("demo"));
        Assert.Equal(("demo", true), session.ListRow);
    }

    [Fact]
    public void The_planes_keys_reach_a_finished_plan_the_list_has_folded_and_the_list_stands_on_its_heading()
    {
        var session = new WorldSession();
        session.Show(new WorldView(
            [
                Node("demo", NodeKind.Repository),
                Node("demo/done", NodeKind.Plan, "demo"),
                Node("demo/plan", NodeKind.Plan, "demo") with { Live = true },
            ],
            []));
        session.ToggleHistory("demo");
        session.ToggleHistory("demo");
        session.Select("demo/plan");

        session.Press("ArrowLeft");

        Assert.Equal("demo/done", session.Focus);
        Assert.False(session.HistoryShown("demo"));
        Assert.Equal(("demo", true), session.ListRow);

        session.PressListed("Enter");
        Assert.True(session.HistoryShown("demo"));
    }

    [Fact]
    public void A_node_is_opened_when_asked_when_selected_and_while_selection_or_focus_is_inside_it()
    {
        var session = Session();
        Assert.False(session.IsOpened("demo/t-live"));

        session.Open("demo/t-live");
        Assert.True(session.IsOpened("demo/t-live"));
        session.Open("demo/t-live", false);
        Assert.False(session.IsOpened("demo/t-live"));

        session.Select("demo/t-live/implement");
        Assert.True(session.IsOpened("demo/t-live/implement"));
        Assert.True(session.IsOpened("demo/t-live"));
        Assert.True(session.IsOpened("demo"));
        Assert.False(session.IsOpened("demo/t-live/check"));
        Assert.False(session.IsOpened("demo/t-waits"));

        session.Clear();
        session.Move(FocusMove.In);
        Assert.Equal("demo/t-live/implement/1", session.Focus);
        Assert.True(session.IsOpened("demo/t-live/implement"));

        session.Open("no-such");
        Assert.False(session.IsOpened("no-such"));
    }

    [Fact]
    public void A_selected_link_opens_the_node_it_starts_from_and_what_that_is_inside_while_it_is_selected()
    {
        var session = Session();
        var link = session.World.Links[1];
        Assert.Equal("demo/t-live/approve", link.From);
        Assert.False(session.IsOpened(link.From));
        Assert.False(session.IsOpened("demo/t-live"));

        session.Select(link.Id);

        Assert.True(session.IsOpened(link.From));
        Assert.True(session.IsOpened("demo/t-live"));
        Assert.True(session.IsOpened("demo"));
        Assert.False(session.IsOpened(link.To));
        Assert.False(session.IsOpened("demo/t-live/check"));
        Assert.False(session.IsOpened("demo/t-waits"));

        session.Clear();

        Assert.False(session.IsOpened(link.From));
        Assert.False(session.IsOpened("demo/t-live"));
    }

    [Fact]
    public void A_newer_world_keeps_what_is_still_there_and_lets_what_is_not_fall_to_what_it_sat_inside()
    {
        var session = Session();
        session.Open("demo/t-live2");
        session.Open("demo/t-live");
        session.Select("demo/t-live/implement/2");
        session.Select("demo/t-live/implement");
        session.Move(FocusMove.In);
        session.Move(FocusMove.Next);
        Assert.Equal("demo/t-live/implement/2", session.Focus);

        session.Show(World());
        Assert.Equal(("demo/t-live/implement", "demo/t-live/implement/2"), (session.Selected, session.Focus));

        session.Show(World("demo/t-live/implement", "demo/t-live/implement/1", "demo/t-live/implement/2", "demo/t-live2"));
        Assert.Equal("demo/t-live", session.Selected);
        Assert.Equal("demo/t-live", session.Focus);
        Assert.True(session.IsOpened("demo/t-live"));

        session.Show(World());
        Assert.False(session.IsOpened("demo/t-live2"));
    }

    [Fact]
    public void A_selected_link_lasts_while_the_link_does_and_a_lost_repository_gives_way_to_the_first()
    {
        var session = Session();
        var link = session.World.Links[0].Id;
        session.Select(link);
        session.LookAt("other");

        session.Show(World("other", "other/o-1"));
        Assert.Equal((link, "demo"), (session.Selected, session.Repository));

        session.Show(World("demo/t-live/check"));
        Assert.Equal("demo/t-live/implement", session.Selected);
    }

    [Theory]
    [InlineData(NodeKind.Task, NodeState.Running, false, false, null, "Task fix it, running")]
    [InlineData(NodeKind.Task, NodeState.Running, false, true, null, "Task fix it, stalled")]
    [InlineData(NodeKind.Gate, NodeState.AwaitingHuman, true, false, null, "Gate fix it, waiting on you")]
    [InlineData(NodeKind.Task, NodeState.Escalated, true, false, null, "Task fix it, escalated, waiting on you")]
    [InlineData(NodeKind.Task, NodeState.Failed, false, false, "line 1", "Task fix it, failed, has a problem")]
    [InlineData(NodeKind.Agent, NodeState.Passed, false, false, null, "Agent fix it, passed")]
    [InlineData(NodeKind.Attempt, NodeState.Waiting, false, false, null, "Attempt fix it, not started")]
    [InlineData(NodeKind.Repository, NodeState.Waiting, false, false, null, "Repository fix it")]
    [InlineData(NodeKind.Repository, NodeState.Failed, false, false, null, "Repository fix it, folder missing")]
    public void A_node_is_spoken_as_its_kind_label_and_state(NodeKind kind, NodeState state, bool waits, bool stalled, string? problem, string expected)
    {
        var node = new WorldNode { Id = "x", Kind = kind, Label = "fix it", State = state, WaitsOnHuman = waits, Stalled = stalled, Problem = problem };

        Assert.Equal(expected, WorldSession.SpokenName(node));
    }

    private static WorldView DeskWorld(bool withRepository, NodeState state = NodeState.Waiting, bool waits = false, bool stalled = false, string? problem = null)
    {
        var desk = new WorldNode { Id = "salon/@desk", Kind = NodeKind.Desk, Label = "Desk", State = state, Repository = "salon", Parent = "salon", WaitsOnHuman = waits, Stalled = stalled, Problem = problem };
        var nodes = new List<WorldNode> { desk };
        if (withRepository)
        {
            nodes.Add(new WorldNode { Id = "salon", Kind = NodeKind.Repository, Label = "The Salon", State = NodeState.Waiting, Repository = "salon" });
        }

        return new WorldView(nodes, []);
    }

    [Fact]
    public void A_desk_is_spoken_as_the_desk_of_its_repository_and_keeps_the_suffixes_of_one_awaiting_stalled_or_troubled()
    {
        var idle = DeskWorld(true);
        Assert.Equal("Desk of The Salon, idle", WorldSession.SpokenName(idle.Find("salon/@desk")!, idle));

        var awaiting = DeskWorld(true, NodeState.AwaitingHuman);
        Assert.Equal("Desk of The Salon, waiting on you", WorldSession.SpokenName(awaiting.Find("salon/@desk")!, awaiting));

        var waits = DeskWorld(true, waits: true, stalled: true, problem: "x");
        Assert.Equal("Desk of The Salon, idle, waiting on you, stalled, has a problem", WorldSession.SpokenName(waits.Find("salon/@desk")!, waits));
    }

    [Fact]
    public void A_desk_whose_repository_is_not_known_is_spoken_with_the_repository_key()
    {
        var world = DeskWorld(false);
        Assert.Equal("Desk of salon, idle", WorldSession.SpokenName(world.Find("salon/@desk")!, world));
        Assert.Equal("Desk of salon, idle", WorldSession.SpokenName(world.Find("salon/@desk")!));
    }

    [Fact]
    public void Every_kind_and_state_has_a_spoken_word_of_its_own()
    {
        Assert.Distinct(Enum.GetValues<NodeKind>().Select(WorldSession.KindName));
        Assert.Distinct(Enum.GetValues<NodeState>().Select(WorldSession.StateName));
    }

    [Fact]
    public void A_link_is_spoken_by_the_labels_of_its_ends()
    {
        var session = Session();

        Assert.Equal("implement hands over to check, done", session.SpokenName(session.World.Links[0]));
        Assert.Equal("approve sends work back to implement, 2 of 3, running", session.SpokenName(session.World.Links[1]));
    }
}
