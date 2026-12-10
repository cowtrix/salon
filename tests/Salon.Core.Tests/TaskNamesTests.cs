using Salon.Core;

namespace Salon.Core.Tests;

public class TaskNamesTests
{
    public static TheoryData<string, string, bool> Cases() => new()
    {
        { "Fix the login", "🔧", true },
        { "x", "🔧", true },
        { new string('a', 40), "🔧", true },
        { new string('a', 41), "🔧", false },
        { "", "🔧", false },
        { "   ", "🔧", false },
        { "two\nlines", "🔧", false },
        { "tab\there", "🔧", false },
        { "Fix the login", "❤️", true },
        { "Fix the login", "❤", true },
        { "Fix the login", "🇳🇿", true },
        { "Fix the login", "👨‍👩‍👧", true },
        { "Fix the login", "👍🏽", true },
        { "Fix the login", "🔧🔧", false },
        { "Fix the login", "🔧 🔧", false },
        { "Fix the login", "a", false },
        { "Fix the login", "7", false },
        { "Fix the login", "fix", false },
        { "Fix the login", "", false },
        { "Fix the login", " ", false },
        { "Fix the login", string.Concat(Enumerable.Repeat("🔧", 9)), false },
    };

    [Theory]
    [MemberData(nameof(Cases))]
    public void A_name_and_an_icon_are_taken_or_refused(string name, string icon, bool taken) =>
        Assert.Equal(taken, TaskNames.Refusal(name, icon) is null);

    [Fact]
    public void One_symbol_with_so_many_marks_that_it_is_long_is_refused() =>
        Assert.NotNull(TaskNames.Refusal("a", "🔧" + new string('́', 20)));

    [Fact]
    public void A_refusal_says_why()
    {
        Assert.Contains("empty", TaskNames.Refusal("", "🔧"));
        Assert.Contains("41", TaskNames.Refusal(new string('a', 41), "🔧"));
        Assert.Contains("one line", TaskNames.Refusal("a\nb", "🔧"));
        Assert.Contains("one emoji", TaskNames.Refusal("a", "ab"));
    }

    [Fact]
    public void The_tool_is_called_name_task_and_the_name_may_be_forty_characters()
    {
        Assert.Equal("name_task", TaskNames.Tool);
        Assert.Equal(40, TaskNames.Longest);
    }

    [Fact]
    public void Keycap_emoji_are_icons_though_they_begin_with_a_digit() =>
        Assert.Null(TaskNames.Refusal("a", "1️⃣"));

    [Fact]
    public void A_naming_event_survives_a_round_trip_and_the_last_one_wins()
    {
        var named = new TaskNamed { Name = "Fix the login", Icon = "🔧", Seq = 2 };
        var parsed = Assert.IsType<TaskNamed>(SalonJson.ParseEvent(SalonJson.SerializeEvent(named)));
        Assert.Contains("\"taskNamed\"", SalonJson.SerializeEvent(named));
        Assert.Equal(("Fix the login", "🔧"), (parsed.Name, parsed.Icon));

        var state = TaskState.Fold([
            new TaskStarted { TaskId = "r", WorkflowId = "w", BaseCommit = "c", TaskBranch = "b", Seq = 1 },
            named,
            new TaskNamed { Name = "Fix sign-in", Icon = "🔑", Seq = 3 },
        ]);

        Assert.Equal(("Fix sign-in", "🔑"), (state.Name, state.Icon));
    }

    [Fact]
    public void A_task_never_named_has_neither()
    {
        var state = TaskState.Fold([new TaskStarted { TaskId = "r", WorkflowId = "w", BaseCommit = "c", TaskBranch = "b", Seq = 1 }]);
        var view = TaskViewTests.View("at the gate");

        Assert.Equal((null, null), (state.Name, state.Icon));
        Assert.Equal((null, null), (view.Name, view.Icon));
    }

    [Fact]
    public void A_view_carries_the_last_name_and_icon()
    {
        var view = TaskViewTests.ViewOf(
            TaskViewTests.ToTheGate[0],
            new TaskNamed { Name = "First", Icon = "1 " == "" ? "" : "🥇" },
            new TaskNamed { Name = "Second", Icon = "🥈" });

        Assert.Equal(("Second", "🥈"), (view.Name, view.Icon));
    }

    [Fact]
    public void A_named_task_node_has_the_name_for_its_label_and_the_icon()
    {
        var named = TaskViewTests.View("at the gate") with { Repository = "demo", Name = "Fix the login", Icon = "🔧" };
        var plain = TaskViewTests.View("at the gate") with { Repository = "demo", TaskId = "q", Description = "first line\nsecond" };

        var world = WorldView.Of([new("demo")], [named, plain]);

        var a = world.Find("demo/r")!;
        var b = world.Find("demo/q")!;
        Assert.Equal(("Fix the login", "🔧"), (a.Label, a.Icon));
        Assert.Equal(("first line", null), (b.Label, b.Icon));
    }

    [Fact]
    public void The_desk_of_a_missing_repository_has_failed_with_the_reason_and_a_present_ones_has_not()
    {
        var world = WorldView.Of([new("demo"), new("gone", Missing: true)], []);

        var gone = world.Find(WorldView.DeskNodeId("gone"))!;
        var demo = world.Find(WorldView.DeskNodeId("demo"))!;
        Assert.Equal(NodeState.Failed, gone.State);
        Assert.Contains("missing", gone.Problem);
        Assert.Null(demo.Problem);
        Assert.NotEqual(NodeState.Failed, demo.State);
    }
}

public class NamingPromptTests
{
    private static readonly Step Implement = new() { Id = "implement", Kind = StepKind.Author, Role = "Implement the task.", Model = "strong" };

    private static readonly TaskState State = TaskState.Fold([new TaskStarted { TaskId = "r", WorkflowId = "w", BaseCommit = "abc", TaskBranch = "salon/r", Description = "d", Seq = 1 }]);

    private static string Prompt(IReadOnlyList<string>? tools) => PromptBuilder.Build(Implement, 1, State, [], null, tools);

    [Fact]
    public void The_section_is_there_exactly_when_the_tool_is_offered()
    {
        Assert.Contains("## Naming the task", Prompt(["build", "name_task"]));
        Assert.Contains("## Naming the task", Prompt(["name_task"]));
        Assert.DoesNotContain("## Naming the task", Prompt(["build", "test"]));
        Assert.DoesNotContain("## Naming the task", Prompt([]));
        Assert.DoesNotContain("## Naming the task", Prompt(null));
    }

    [Fact]
    public void The_section_says_how_to_name_it()
    {
        var prompt = Prompt(["name_task"]);

        // The tool and its parameters, which an agent calls by these names.
        Assert.Contains("`name_task`", prompt);
        Assert.Contains("`name`", prompt);
        Assert.Contains("`icon`", prompt);
        Assert.Contains($"{TaskNames.Longest} characters", prompt);
    }

    [Fact]
    public void The_naming_tool_is_never_listed_among_the_things_to_build_and_test_with()
    {
        var both = Prompt(["build", "test", "name_task"]);
        var only = Prompt(["name_task"]);

        Assert.DoesNotContain("- `name_task`", both);
        Assert.Contains("- `build`", both);
        Assert.DoesNotContain("- `name_task`", only);
        Assert.Contains("## Running things", only);
    }

    [Fact]
    public void With_no_tools_given_the_prompt_says_nothing_of_tools_or_naming()
    {
        var prompt = Prompt(null);

        Assert.DoesNotContain("name_task", prompt);
        Assert.DoesNotContain("Running things", prompt);
    }
}
