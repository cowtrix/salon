using AngleSharp.Dom;
using Bunit;
using Microsoft.Extensions.DependencyInjection;
using Salon.Core;
using Salon.UI.Components;

namespace Salon.UI.Tests;

public class SendBackTests : BunitContext
{
    private readonly FakeCommands _commands = new();

    public SendBackTests()
    {
        Services.AddSingleton<ITaskCommands>(_commands);
        Services.AddSingleton<ITaskFeed>(new FakeFeed());
        JSInterop.Mode = JSRuntimeMode.Loose;
    }

    private static TaskView AtGate() => Samples.AtGate() with { Repository = "other", TaskId = "r1" };

    private IRenderedComponent<Toolbar> Open(TaskView? task = null) =>
        Render<Toolbar>(p => p.Add(x => x.Task, task ?? AtGate()));

    [Fact]
    public void A_gate_with_an_open_question_of_the_plan_names_it_in_place_of_approval()
    {
        var gate = Open(AtGate() with { QuestionsOpenForPlan = [4L, 9L], QuestionsNotInPlan = [2L] });

        var label = gate.Find("span.withheld");
        Assert.Equal(("Questions unanswered", "Questions 4, 9"), (label.TextContent, label.GetAttribute("data-tip")));
        Assert.DoesNotContain("approve", gate.Markup, StringComparison.OrdinalIgnoreCase);
    }

    private static IElement Button(IRenderedComponent<Toolbar> gate, string label) => gate.Button(label);

    /// <summary>Opens the note's field, types in it and presses Send back again.</summary>
    private static void SendBack(IRenderedComponent<Toolbar> gate, string note)
    {
        Button(gate, "Send back").Click();
        gate.Find("input").Change(note);
        Button(gate, "Send back").Click();
    }

    [Fact]
    public void Send_back_sends_the_reason_as_the_note_once_and_decides_nothing()
    {
        var gate = Open();

        SendBack(gate, "make it smaller");

        Assert.Equal([("other", "r1", Intervention.SendBack, "make it smaller", 0L)], _commands.Intervened);
        Assert.Empty(_commands.Decided);
        Assert.Single(gate.FindAll("span.muted"));
        Assert.Equal(["Archive"], gate.Labels());
    }

    [Theory]
    [InlineData("Question 4", 4L)]
    [InlineData("Questions 4, 9", 4L, 9L)]
    public void A_gate_with_an_answer_not_in_the_plan_says_so_in_place_of_approve_and_names_the_questions(string tip, params long[] questions)
    {
        var gate = Open(AtGate() with { QuestionsNotInPlan = questions });

        Assert.Equal(["Send back", "Add budget", "Archive", "Decline"], gate.Labels());
        Assert.Equal(tip, gate.Find("span.withheld").GetAttribute("data-tip"));
    }

    [Fact]
    public void A_gate_with_an_answer_not_in_the_plan_still_sends_back_and_declines()
    {
        var gate = Open(AtGate() with { QuestionsNotInPlan = [4L] });

        Button(gate, "Decline").Click();
        Button(gate, "Cancel").Click();
        SendBack(gate, "fold it in");

        Assert.Equal([("other", "r1", Intervention.SendBack, "fold it in", 0L)], _commands.Intervened);
    }

    [Fact]
    public void With_no_commands_a_gate_with_an_answer_not_in_the_plan_gives_no_way_to_approve()
    {
        var context = new BunitContext();
        context.Services.AddSingleton<ITaskFeed>(new FakeFeed());
        context.JSInterop.Mode = JSRuntimeMode.Loose;

        var gate = context.Render<Toolbar>(p => p.Add(x => x.Task, AtGate() with { QuestionsNotInPlan = [4L] }));

        // The person types these.
        Assert.Equal(["salon decide r1 decline --reason \"<why>\"", "salon decide r1 revise --reason \"<what to change>\"", "salon budget r1 <tokens to add>"], gate.FindAll("code").Select(c => c.TextContent));
        Assert.Single(gate.FindAll("span[data-tip]"));
    }

    [Theory]
    [InlineData("   ")]
    public void Send_back_with_no_reason_asks_for_one_without_calling(string reason)
    {
        var gate = Open();
        SendBack(gate, reason);

        Assert.Empty(_commands.Intervened);
        Assert.NotEmpty(gate.Find(".banner.failed[role=alert]").TextContent);
        Assert.Equal(["Send back", "Cancel"], gate.Labels());

        // The message goes once a move is made.
        gate.Find("input").Change("now a reason");
        Button(gate, "Send back").Click();

        Assert.Empty(gate.FindAll(".banner.failed"));
        Assert.Single(_commands.Intervened);
    }

    [Fact]
    public void A_refused_send_back_shows_its_message_and_leaves_the_gate_open()
    {
        _commands.Answer = new CommandOutcome(false, "Task 'r1' has no open gate.");
        var gate = Open();

        SendBack(gate, "again");

        Assert.Equal("Task 'r1' has no open gate.", gate.Find(".banner.failed[role=alert]").TextContent);
        Assert.Empty(gate.FindAll("span.muted"));
        Assert.Equal(["Send back", "Cancel"], gate.Labels());
        Assert.Equal("again", gate.Find("input").GetAttribute("value"));
    }

    [Fact]
    public void A_second_press_while_a_send_back_is_under_way_sends_nothing()
    {
        _commands.Pending = new TaskCompletionSource<CommandOutcome>();
        var gate = Open();

        SendBack(gate, "again");
        Button(gate, "Send back").Click();

        Assert.Single(_commands.Intervened);
        Assert.Empty(_commands.Decided);
        Assert.All(gate.FindAll("button"), b => Assert.True(b.HasAttribute("disabled")));
        _commands.Pending.SetResult(_commands.Answer);
    }

    [Fact]
    public void Approve_takes_one_press_and_carries_nothing_typed_for_sending_back()
    {
        var gate = Open();
        Button(gate, "Send back").Click();
        gate.Find("input").Change("not yet");
        Button(gate, "Cancel").Click();

        Button(gate, "Approve").Click();

        Assert.Empty(_commands.Intervened);
        Assert.Equal([("other", "r1", true, "")], _commands.Decided);
    }

    [Fact]
    public void With_no_commands_the_gate_says_how_to_send_back_in_a_terminal()
    {
        var context = new BunitContext();
        context.Services.AddSingleton<ITaskFeed>(new FakeFeed());
        context.JSInterop.Mode = JSRuntimeMode.Loose;

        var gate = context.Render<Toolbar>(p => p.Add(x => x.Task, AtGate()));

        Assert.Empty(gate.FindAll("button"));
        // The person types these.
        Assert.Equal(["salon decide r1 approve", "salon decide r1 decline --reason \"<why>\"", "salon decide r1 revise --reason \"<what to change>\"", "salon budget r1 <tokens to add>"], gate.FindAll("code").Select(c => c.TextContent));
    }
}

public class FindNamedTasksTests
{
    private static (TaskView Named, TaskView Plain) Tasks() =>
        (Samples.AtGate("named-1") with { Repository = "demo", Name = "Login fix", Icon = "\U0001F527", Description = "Repair the sign-in page\nit loops forever" },
         Samples.AtGate("plain-1") with { Repository = "demo", Description = "Update the readme" });

    private static WorldView World(params TaskView[] tasks) => WorldView.Of([new("demo")], tasks);

    [Theory]
    [InlineData("LOGIN FIX")]
    [InlineData("sign-in")]
    [InlineData("login loops")]
    public void A_named_task_is_found_by_words_of_its_name_and_of_what_was_asked(string words)
    {
        var (named, plain) = Tasks();

        var found = Bar.Find(World(named, plain), [], words);

        var hit = Assert.Single(found, f => f.NodeId == "demo/named-1");
        Assert.Equal("Login fix", hit.Label);
        Assert.DoesNotContain(found, f => f.NodeId == "demo/plain-1");
    }

    [Fact]
    public void A_word_that_is_in_neither_finds_nothing_of_it()
    {
        var (named, plain) = Tasks();

        Assert.DoesNotContain(Bar.Find(World(named, plain), [], "banana"), f => f.NodeId is "demo/named-1" or "demo/plain-1");
    }

    [Fact]
    public void An_unnamed_task_is_still_found_by_its_description_and_labelled_by_its_first_line()
    {
        var (named, plain) = Tasks();

        var hit = Assert.Single(Bar.Find(World(named, plain), [], "readme"), f => f.NodeId == "demo/plain-1");

        Assert.Equal("Update the readme", hit.Label);
    }

    [Fact]
    public void A_name_is_found_as_a_substring_of_a_word_and_by_the_task_id()
    {
        var (named, _) = Tasks();

        Assert.Contains(Bar.Find(World(named), [], "ogin"), f => f.NodeId == "demo/named-1");
        Assert.Contains(Bar.Find(World(named), [], "named-1"), f => f.NodeId == "demo/named-1");
    }

    [Fact]
    public void An_archived_task_is_found_by_its_name_and_listed_by_its_icon_and_name()
    {
        var (named, plain) = Tasks();

        var found = Bar.Archived([named with { Description = "Repair the thing" }, plain], "login").ToList();

        var hit = Assert.Single(found);
        Assert.Equal("\U0001F527 Login fix", hit.Label);
        Assert.Equal(("Archived task", "demo", "named-1", true), (hit.Kind, hit.Repository, hit.TaskId, hit.Archived));
    }

    [Fact]
    public void An_archived_task_is_still_found_by_its_description_and_listed_by_its_first_line_when_unnamed()
    {
        var (named, plain) = Tasks();

        var byDescription = Bar.Archived([named, plain], "sign-in").Single();
        var unnamed = Bar.Archived([named, plain], "readme").Single();

        Assert.Equal("\U0001F527 Login fix", byDescription.Label);
        Assert.Equal("Update the readme", unnamed.Label);
    }

    [Fact]
    public void An_archived_name_without_an_icon_is_listed_by_the_name_alone_and_a_long_name_is_cut()
    {
        var (named, _) = Tasks();
        var longName = new string('n', 120);

        Assert.Equal("Login fix", Bar.Archived([named with { Icon = null }], "login").Single().Label);
        Assert.Equal(80, Bar.Archived([named with { Name = longName, Icon = null }], "nnn").Single().Label.Length);
    }

    [Fact]
    public void Archived_tasks_found_by_name_are_listed_after_the_nodes_of_the_world()
    {
        var (named, plain) = Tasks();
        var archived = named with { TaskId = "old-1", Description = "something else" };

        var found = Bar.Find(World(plain), [archived], "login");

        Assert.Equal([("Archived task", "old-1")], found.Select(f => (f.Kind, f.TaskId!)));
    }
}
