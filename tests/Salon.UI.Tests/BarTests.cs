using Salon.Core;

namespace Salon.UI.Tests;

public class BarFindRoomTests
{
    private static WorldNode Node(int i) => BarWorld.Node($"r/t{i}", NodeKind.Task, "r", label: $"hit {i}");

    private static WorldView World(int count) => new(Enumerable.Range(0, count).Select(Node), []);

    private static TaskView Old(int i) => new() { TaskId = $"old-{i}", Description = $"hit old {i}", Repository = "r" };

    [Fact]
    public void A_word_that_most_nodes_hold_still_leaves_room_for_archived_tasks_that_match()
    {
        TaskView[] archived = [.. Enumerable.Range(0, 6).Select(Old)];

        var found = Bar.Find(World(30), archived, "hit");

        Assert.True(found.Count <= 12);
        Assert.True(found.Count(f => f.Archived) >= 3);
        Assert.Contains(found, f => f.NodeId is not null);
    }

    [Fact]
    public void One_archived_match_is_kept_among_a_full_list_of_nodes()
    {
        var found = Bar.Find(World(30), [Old(1)], "hit");

        Assert.Equal(12, found.Count);
        Assert.Single(found, f => f.Archived);
    }

    [Fact]
    public void A_small_limit_is_still_kept_and_nodes_stay_before_archived_tasks()
    {
        var found = Bar.Find(World(30), [.. Enumerable.Range(0, 6).Select(Old)], "hit", 4);

        Assert.True(found.Count <= 4);
        Assert.True(found.Count(f => f.Archived) >= 1);
        var firstArchived = found.ToList().FindIndex(f => f.Archived);
        Assert.All(found.Skip(firstArchived), f => Assert.True(f.Archived));
    }
}

internal static class BarWorld
{
    public static WorldNode Node(string id, NodeKind kind, string? parent, string? repository = null, bool talk = false, string? label = null, string? address = null) =>
        new()
        {
            Id = id,
            Kind = kind,
            Label = label ?? id[(id.LastIndexOf('/') + 1)..],
            Parent = parent,
            Repository = repository ?? id.Split('/')[0],
            MayBeTalkedTo = talk,
            Address = address,
            TaskId = kind is NodeKind.Repository or NodeKind.Desk ? null : id.Split('/')[1],
        };

    /// <summary>
    /// r has a Desk, t1 with a talkable agent a, an agent b that may not be talked to with an attempt, and a check c;
    /// t2 with nothing to talk to; q has no Desk and a task; d has a Desk that may not be talked to.
    /// </summary>
    public static WorldView Of() => new(
        [
            Node("r", NodeKind.Repository, null),
            Node("r/@desk", NodeKind.Desk, "r", talk: true, label: "Desk"),
            Node("r/t1", NodeKind.Task, "r"),
            Node("r/t1/a", NodeKind.Agent, "r/t1", talk: true),
            Node("r/t1/b", NodeKind.Agent, "r/t1"),
            Node("r/t1/b/1", NodeKind.Attempt, "r/t1/b"),
            Node("r/t1/c", NodeKind.Check, "r/t1"),
            Node("r/t2", NodeKind.Task, "r"),
            Node("r/t2/x", NodeKind.Agent, "r/t2"),
            Node("q", NodeKind.Repository, null),
            Node("q/t", NodeKind.Task, "q"),
            Node("q/t/x", NodeKind.Agent, "q/t"),
            Node("d", NodeKind.Repository, null),
            Node("d/@desk", NodeKind.Desk, "d", label: "Desk"),
        ],
        [
            new WorldLink("r/t1/c", "r/t1/b", LinkKind.HandsOverTo, LinkState.Done),
            new WorldLink("r/t1/a", "q/t/x", LinkKind.HandsOverTo, LinkState.Done),
            new WorldLink("q/t/x", "r/t1/a", LinkKind.HandsOverTo, LinkState.Done),
        ]);

    public static WorldSession Session(WorldView? world = null)
    {
        var session = new WorldSession();
        session.Show(world ?? Of());
        return session;
    }
}

public class BarParseTests
{
    [Theory]
    [InlineData(null, "")]
    [InlineData("", "")]
    [InlineData("   ", "")]
    [InlineData("hello there", "hello there")]
    [InlineData("   hello there   ", "hello there")]
    [InlineData("find me", "find me")]
    [InlineData("a / b", "a / b")]
    public void Text_that_does_not_begin_with_a_stroke_is_a_message_given_back_trimmed(string? text, string message)
    {
        var line = Bar.Parse(text);

        Assert.False(line.IsCommand);
        Assert.Null(line.Command);
        Assert.Equal("", line.Name);
        Assert.Equal(message, line.Argument);
    }

    [Fact]
    public void A_stroke_alone_is_a_command_with_no_name_and_not_a_known_one()
    {
        var line = Bar.Parse("/");

        Assert.True(line.IsCommand);
        Assert.Equal("", line.Name);
        Assert.Equal("", line.Argument);
        Assert.Null(line.Command);
    }

    [Theory]
    [InlineData("/find x y", Bar.Names.Find, "x y")]
    [InlineData("/FIND x", Bar.Names.Find, "x")]
    [InlineData("/Find   spaced   out  ", Bar.Names.Find, "spaced   out")]
    [InlineData("   /find lead", Bar.Names.Find, "lead")]
    [InlineData("/find", Bar.Names.Find, "")]
    [InlineData("/archive", Bar.Names.Archive, "")]
    [InlineData("/unarchive old one", Bar.Names.Unarchive, "old one")]
    [InlineData("/view plane", Bar.Names.View, "plane")]
    [InlineData("/close", Bar.Names.Close, "")]
    [InlineData("/help", Bar.Names.Help, "")]
    public void A_known_command_is_told_by_its_name_whatever_its_case_and_takes_the_rest_as_its_argument(string text, string name, string argument)
    {
        var line = Bar.Parse(text);

        Assert.True(line.IsCommand);
        Assert.Equal(name, line.Name);
        Assert.Equal(name, line.Command!.Name);
        Assert.Equal(argument, line.Argument);
    }

    [Theory]
    [InlineData("/nothing", "nothing", "")]
    [InlineData("/Nope with words", "nope", "with words")]
    [InlineData("/fin x", "fin", "x")]
    [InlineData("/findx", "findx", "")]
    public void An_unknown_command_is_still_a_command_and_keeps_its_name(string text, string name, string argument)
    {
        var line = Bar.Parse(text);

        Assert.True(line.IsCommand);
        Assert.Null(line.Command);
        Assert.Equal(name, line.Name);
        Assert.Equal(argument, line.Argument);
    }

    // The page tells the person to type each command as its usage writes it.
    [Fact]
    public void Every_command_is_written_with_a_stroke_and_has_a_name_that_parses_to_itself() =>
        Assert.All(Bar.Commands, c =>
        {
            Assert.StartsWith("/" + c.Name, c.Usage, StringComparison.Ordinal);
            Assert.Same(c, Bar.Parse(c.Usage.Split(' ')[0]).Command);
        });

    [Theory]
    [InlineData("/", "find,archive,unarchive,view,close,help")]
    [InlineData("   /", "find,archive,unarchive,view,close,help")]
    [InlineData("/f", "find")]
    [InlineData("/F", "find")]
    [InlineData("/a", "archive")]
    [InlineData("/ar", "archive")]
    [InlineData("/u", "unarchive")]
    [InlineData("/v", "view")]
    [InlineData("/c", "close")]
    [InlineData("/h", "help")]
    [InlineData("/find", "find")]
    [InlineData("/find some words", "find")]
    [InlineData("/archive", "archive")]
    [InlineData("/unarchive", "unarchive")]
    [InlineData("/z", "")]
    [InlineData("/findings", "")]
    [InlineData("hello", "")]
    [InlineData("", "")]
    [InlineData(null, "")]
    public void The_commands_matching_what_is_typed_are_those_whose_names_it_begins(string? text, string names) =>
        Assert.Equal(names.Length == 0 ? [] : names.Split(','), Bar.Matching(text).Select(c => c.Name));
}

public class BarFindTests
{
    private static WorldNode Node(string id, string label, string? address = null, NodeKind kind = NodeKind.Task, string? repository = "demo") =>
        new() { Id = id, Kind = kind, Label = label, Address = address, Repository = repository };

    private static TaskView Task(string id, string description, string repository = "demo") =>
        new() { TaskId = id, Description = description, Repository = repository };

    private static WorldView World(params WorldNode[] nodes) => new(nodes, []);

    [Fact]
    public void No_words_find_nothing_however_much_there_is()
    {
        var world = World(Node("a", "alpha"));

        Assert.Empty(Bar.Find(world, [Task("t", "x")], ""));
        Assert.Empty(Bar.Find(world, [Task("t", "x")], "   "));
    }

    [Theory]
    [InlineData("alpha", 1)]
    [InlineData("ALPHA", 1)]
    [InlineData("alp", 1)]
    [InlineData("demo/alpha-1", 1)]
    [InlineData("DEMO/ALPHA", 1)]
    [InlineData("task-1", 1)]
    [InlineData("alpha gamma", 0)]
    [InlineData("gamma alpha", 0)]
    [InlineData("alpha nothing", 0)]
    [InlineData("nothing", 0)]
    public void Every_word_must_be_held_by_the_label_the_address_or_the_id_in_any_case(string words, int count)
    {
        var world = World(Node("task-1", "alpha", "demo/alpha-1"), Node("other", "beta", "demo/gamma"));

        var found = Bar.Find(world, [], words);

        Assert.Equal(count, found.Count(f => f.NodeId == "task-1"));
        Assert.Equal(count, found.Count);
    }

    [Fact]
    public void The_words_may_each_be_in_a_different_one_of_label_address_and_id()
    {
        var world = World(Node("the-id", "the label", "the/address"));

        Assert.Single(Bar.Find(world, [], "label address id"));
        Assert.Empty(Bar.Find(world, [], "label address nope"));
    }

    [Fact]
    public void A_found_node_says_its_kind_its_repository_and_its_id_and_is_not_archived()
    {
        var world = World(Node("demo/t", "Add it", kind: NodeKind.Agent));

        var one = Assert.Single(Bar.Find(world, [], "add"));

        Assert.Equal(new Found("Add it", "Agent", "demo", "demo/t"), one);
        Assert.False(one.Archived);
    }

    [Fact]
    public void A_node_with_no_label_is_called_by_its_id()
    {
        var world = World(Node("demo/unlabelled", ""));

        Assert.Equal("demo/unlabelled", Assert.Single(Bar.Find(world, [], "unlabelled")).Label);
    }

    [Fact]
    public void Archived_tasks_come_after_nodes_and_are_told_by_their_repository_and_task_id()
    {
        var world = World(Node("n1", "the first match"), Node("n2", "the second match"));
        TaskView[] archived = [Task("old-1", "an old match\nwith a second line", "other"), Task("old-2", "no")];

        var found = Bar.Find(world, archived, "match");

        Assert.Equal(["n1", "n2", null], found.Select(f => f.NodeId));
        var task = found[2];
        Assert.True(task.Archived);
        Assert.Equal(("an old match", "Archived task", "other", "other", "old-1"), (task.Label, task.Kind, task.Where, task.Repository, task.TaskId));
    }

    [Fact]
    public void An_archived_task_is_found_by_its_id_as_well_as_its_description()
    {
        TaskView[] archived = [Task("20261101-1200-direct", "described otherwise")];

        Assert.Single(Bar.Find(World(), archived, "1200-DIRECT"));
        Assert.Single(Bar.Find(World(), archived, "described otherwise"));
        Assert.Empty(Bar.Find(World(), archived, "1200 nothing"));
    }

    [Fact]
    public void The_limit_cuts_the_list_with_nodes_kept_before_archived_tasks()
    {
        var world = World(Enumerable.Range(0, 5).Select(i => Node($"n{i}", $"hit {i}")).ToArray());
        TaskView[] archived = [Task("a1", "hit"), Task("a2", "hit")];

        Assert.Equal(["n0", "n1", "n2"], Bar.Find(world, archived, "hit", 3).Select(f => f.NodeId));
        Assert.Equal([4, 5], [Bar.Find(world, archived, "hit", 5).Count(f => f.NodeId is not null), Bar.Find(world, archived, "hit", 5).Count]);
        Assert.Equal(["n0", "n1", "n2", "n3", "n4", null, null], Bar.Find(world, archived, "hit", 7).Select(f => f.NodeId));
        Assert.Equal(7, Bar.Find(world, archived, "hit").Count);
        Assert.Equal(12, Bar.Find(World(Enumerable.Range(0, 30).Select(i => Node($"n{i}", "hit")).ToArray()), [], "hit").Count);
    }

    [Fact]
    public void A_task_with_no_description_is_called_by_its_id_and_a_long_one_is_cut()
    {
        TaskView[] archived = [Task("bare", ""), Task("long", new string('x', 300))];

        var found = Bar.Archived(archived, "").ToList();

        Assert.Equal("bare", found[0].Label);
        Assert.True(found[1].Label.Length <= 81, found[1].Label);
        Assert.StartsWith("xxx", found[1].Label, StringComparison.Ordinal);
    }

    [Fact]
    public void Archived_with_no_words_gives_every_archived_task_and_with_words_only_those_that_hold_them()
    {
        TaskView[] archived = [Task("a", "red apple"), Task("b", "green apple"), Task("c", "pear")];

        Assert.Equal(["a", "b", "c"], Bar.Archived(archived, "").Select(f => f.TaskId));
        Assert.Equal(["a", "b"], Bar.Archived(archived, "APPLE").Select(f => f.TaskId));
        Assert.Equal(["b"], Bar.Archived(archived, "apple green").Select(f => f.TaskId));
        Assert.Empty(Bar.Archived(archived, "grape"));
    }
}

public class WorldSessionListenerTests
{
    private static string? Of(string? select, WorldView? world = null)
    {
        var session = BarWorld.Session(world);
        if (select is not null)
        {
            session.Select(select);
        }

        return session.Listener?.Id;
    }

    [Fact]
    public void With_nothing_selected_it_is_the_desk_of_the_current_repository()
    {
        Assert.Equal("r/@desk", Of(null));
    }

    [Fact]
    public void With_nothing_selected_and_nothing_to_show_it_is_no_one()
    {
        Assert.Null(BarWorld.Session(WorldView.Empty).Listener);
    }

    [Fact]
    public void With_nothing_selected_in_a_repository_whose_desk_may_not_be_talked_to_it_is_no_one()
    {
        var session = BarWorld.Session();
        session.LookAt("d");

        Assert.Null(session.Listener);
    }

    [Fact]
    public void A_selected_thing_that_may_be_talked_to_is_itself()
    {
        Assert.Equal("r/t1/a", Of("r/t1/a"));
        Assert.Equal("r/@desk", Of("r/@desk"));
    }

    [Fact]
    public void A_selected_task_is_listened_for_by_its_own_agent()
    {
        Assert.Equal("r/t1/a", Of("r/t1"));
    }

    [Fact]
    public void A_part_that_may_not_be_talked_to_falls_to_the_agent_of_its_task()
    {
        Assert.Equal("r/t1/a", Of("r/t1/c"));
        Assert.Equal("r/t1/a", Of("r/t1/b"));
    }

    [Fact]
    public void An_attempt_goes_up_through_its_agent_to_the_agent_of_its_task()
    {
        Assert.Equal("r/t1/a", Of("r/t1/b/1"));
    }

    [Fact]
    public void A_task_with_nothing_to_talk_to_falls_to_the_desk_of_its_repository()
    {
        Assert.Equal("r/@desk", Of("r/t2"));
        Assert.Equal("r/@desk", Of("r/t2/x"));
    }

    [Fact]
    public void A_selected_repository_is_listened_for_by_its_desk()
    {
        Assert.Equal("r/@desk", Of("r"));
    }

    [Fact]
    public void Where_nothing_up_the_way_may_be_talked_to_there_is_no_one()
    {
        Assert.Null(Of("q/t"));
        Assert.Null(Of("q/t/x"));
        Assert.Null(Of("q"));
        Assert.Null(Of("d"));
        Assert.Null(Of("d/@desk"));
    }

    [Fact]
    public void A_selected_link_counts_as_the_thing_it_starts_from()
    {
        var world = BarWorld.Of();

        Assert.Equal("r/t1/a", Of(world.Links[0].Id, world));
        Assert.Equal("r/t1/a", Of(world.Links[1].Id, world));
        Assert.Null(Of(world.Links[2].Id, world));
    }
}

public class WorldSessionPathTests
{
    [Fact]
    public void The_way_down_has_the_repository_first_and_the_thing_itself_last()
    {
        var session = BarWorld.Session();

        Assert.Equal(["r", "r/t1", "r/t1/b", "r/t1/b/1"], session.PathTo("r/t1/b/1").Select(n => n.Id));
        Assert.Equal(["r", "r/t1"], session.PathTo("r/t1").Select(n => n.Id));
        Assert.Equal(["r"], session.PathTo("r").Select(n => n.Id));
        Assert.Equal(["r", "r/@desk"], session.PathTo("r/@desk").Select(n => n.Id));
    }

    [Fact]
    public void An_id_of_nothing_has_no_way_down()
    {
        Assert.Empty(BarWorld.Session().PathTo("nothing"));
        Assert.Empty(BarWorld.Session().PathTo(""));
    }
}
