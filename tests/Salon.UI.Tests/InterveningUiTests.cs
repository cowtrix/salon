using AngleSharp.Dom;
using Bunit;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;
using Salon.Core;
using Salon.UI.Components;
using Salon.UI.Layout;
using Salon.UI.Pages;

namespace Salon.UI.Tests;

public class InterveneCommandsTests : BunitContext
{
    private readonly FakeCommands _commands = new();

    public InterveneCommandsTests()
    {
        Services.AddSingleton<ITaskCommands>(_commands);
        Services.AddSingleton<ITaskFeed>(new FakeFeed());
        JSInterop.Mode = JSRuntimeMode.Loose;
    }

    private IRenderedComponent<InterveneCommands> Open(TaskView task) =>
        Render<InterveneCommands>(p => p.Add(x => x.Task, task).Add(x => x.Folder, FakeFeed.DemoPath));

    private static IElement Button(IRenderedComponent<InterveneCommands> cut, string label) =>
        cut.FindAll("button").Single(b => b.TextContent == label);

    private static TaskView Task(TaskView view) => view with { Repository = "other" };

    [Fact]
    public void An_escalated_task_offers_to_retry_or_decline_and_nothing_else()
    {
        var cut = Open(Task(Samples.Escalated()));

        Assert.Equal(["Retry", "Decline"], cut.FindAll("button").Select(b => b.TextContent));
        Assert.Equal(2, cut.FindAll("input[type=text]").Count);
        Assert.Empty(cut.FindAll("input[type=number]"));
        Assert.DoesNotContain("Resume", cut.Markup);
    }

    [Theory]
    [InlineData("the other one is in")]
    [InlineData("")]
    public void Retrying_with_a_task_named_sends_the_wait_with_the_note_and_keeps_the_controls(string note)
    {
        var task = Task(Samples.Escalated());
        var cut = Open(task);
        cut.Find("input[type=text]").Change(note);
        cut.Find("input.after").Change("  SAL-TK-7 ");

        Button(cut, "Retry").Click();

        Assert.Equal([("other", task.TaskId, "SAL-TK-7", note)], _commands.Waited);
        Assert.Empty(_commands.Intervened);
        Assert.DoesNotContain("Retrying", cut.Markup);
        Assert.Equal(["Retry", "Decline"], cut.FindAll("button").Select(b => b.TextContent));
        Assert.Equal("", cut.Find("input.after").GetAttribute("value"));
    }

    [Fact]
    public void Retrying_with_only_spaces_for_a_task_retries_at_once()
    {
        var task = Task(Samples.Escalated());
        var cut = Open(task);
        cut.Find("input.after").Change("   ");

        Button(cut, "Retry").Click();

        Assert.Empty(_commands.Waited);
        Assert.Equal([("other", task.TaskId, Intervention.Retry, "", 0L)], _commands.Intervened);
        Assert.Contains("Retrying", cut.Markup);
    }

    [Fact]
    public void Declining_with_a_task_named_declines_and_sets_no_wait()
    {
        var cut = Open(Task(Samples.Escalated()));
        cut.Find("input.after").Change("SAL-TK-7");

        Button(cut, "Decline").Click();

        Assert.Empty(_commands.Waited);
        Assert.Equal(Intervention.GiveUp, Assert.Single(_commands.Intervened).What);
    }

    [Fact]
    public void A_refused_wait_is_shown_as_the_command_gave_it_and_what_was_typed_stays()
    {
        const string refusal = "No task of this repository has the address SAL-TK-99.";
        _commands.Answer = new CommandOutcome(false, refusal);
        var cut = Open(Task(Samples.Escalated()));
        cut.Find("input.after").Change("SAL-TK-99");

        Button(cut, "Retry").Click();

        Assert.Equal(refusal, cut.Find(".banner.failed[role=alert]").TextContent);
        Assert.Equal("SAL-TK-99", cut.Find("input.after").GetAttribute("value"));
        Assert.Equal(["Retry", "Decline"], cut.FindAll("button").Select(b => b.TextContent));
    }

    [Fact]
    public void A_task_of_a_plan_is_not_offered_a_task_to_wait_for()
    {
        var task = Task(Samples.Escalated()) with { Plan = "SAL-PL-1" };
        var cut = Open(task);

        Assert.Empty(cut.FindAll("input.after"));
        Button(cut, "Retry").Click();

        Assert.Empty(_commands.Waited);
        Assert.Equal(Intervention.Retry, Assert.Single(_commands.Intervened).What);
    }

    [Theory]
    [InlineData("use the other way")]
    [InlineData("")]
    public void Retrying_sends_the_note_once_and_then_says_so(string note)
    {
        var task = Task(Samples.Escalated());
        var cut = Open(task);
        if (note.Length > 0)
        {
            cut.Find("input[type=text]").Change(note);
        }

        Button(cut, "Retry").Click();

        Assert.Equal([("other", task.TaskId, Intervention.Retry, note, 0L)], _commands.Intervened);
        Assert.Contains("Retrying", cut.Markup);
        Assert.Empty(cut.FindAll("button"));
    }

    [Fact]
    public void Declining_sends_that_move_with_the_note_typed_and_no_tokens()
    {
        var task = Task(Samples.Escalated());
        var cut = Open(task);
        cut.Find("input[type=text]").Change("not worth it");

        Button(cut, "Decline").Click();

        Assert.Equal([("other", task.TaskId, Intervention.GiveUp, "not worth it", 0L)], _commands.Intervened);
        Assert.Contains("Declined", cut.Markup);
    }

    [Fact]
    public void An_over_budget_task_offers_the_tokens_box_and_to_decline_and_defaults_to_the_budget()
    {
        var cut = Open(Task(Samples.OverBudget()));

        Assert.Equal(["Add budget and resume", "Decline"], cut.FindAll("button").Select(b => b.TextContent));
        Assert.Equal("500", cut.Find("input[type=number]").GetAttribute("value"));
        Assert.Empty(cut.FindAll("input[type=text]"));
    }

    [Fact]
    public void The_default_is_what_clears_the_overrun_when_that_is_more_than_the_budget()
    {
        var cut = Open(Task(Samples.OverBudget() with { Budget = 100, WeightedTokens = 1000 }));

        Assert.Equal("901", cut.Find("input[type=number]").GetAttribute("value"));
    }

    [Fact]
    public void Raising_the_budget_sends_the_number_in_the_box()
    {
        var task = Task(Samples.OverBudget());
        var cut = Open(task);
        cut.Find("input[type=number]").Change("750");

        Button(cut, "Add budget and resume").Click();

        Assert.Equal([("other", task.TaskId, Intervention.RaiseBudget, "", 750L)], _commands.Intervened);
        Assert.Contains("Budget raised", cut.Markup);
    }

    [Fact]
    public void Raising_the_budget_with_the_default_sends_the_default()
    {
        var task = Task(Samples.OverBudget());

        var cut = Open(task);
        Button(cut, "Add budget and resume").Click();

        Assert.Equal(500L, Assert.Single(_commands.Intervened).Tokens);
    }

    [Fact]
    public void Declining_a_task_over_budget_sends_no_tokens()
    {
        var cut = Open(Task(Samples.OverBudget()));
        cut.Find("input[type=number]").Change("750");

        Button(cut, "Decline").Click();

        var sent = Assert.Single(_commands.Intervened);
        Assert.Equal((Intervention.GiveUp, 0L), (sent.What, sent.Tokens));
    }

    [Fact]
    public void A_task_that_stalled_offers_to_resume_and_sends_that()
    {
        var task = Task(Samples.Running());
        var cut = Open(task);

        Assert.Equal(["Resume", "Decline"], cut.FindAll("button").Select(b => b.TextContent));
        Assert.Empty(cut.FindAll("input"));
        Button(cut, "Resume").Click();

        Assert.Equal([("other", task.TaskId, Intervention.Resume, "", 0L)], _commands.Intervened);
        Assert.Contains("Resumed", cut.Markup);
    }

    [Fact]
    public void A_refused_move_shows_its_message_keeps_the_controls_and_does_not_say_it_was_sent()
    {
        _commands.Answer = new CommandOutcome(false, "Task 'x' is not waiting after escalating.");
        var cut = Open(Task(Samples.Escalated()));

        Button(cut, "Retry").Click();

        Assert.Equal("Task 'x' is not waiting after escalating.", cut.Find(".banner.failed[role=alert]").TextContent);
        Assert.Equal(["Retry", "Decline"], cut.FindAll("button").Select(b => b.TextContent));
        Assert.DoesNotContain("Retrying.", cut.Markup);
        Assert.All(cut.FindAll("button"), b => Assert.False(b.HasAttribute("disabled")));
    }

    [Fact]
    public void A_message_shown_for_a_refusal_goes_when_the_next_try_is_taken()
    {
        _commands.Answer = new CommandOutcome(false, "no");
        var cut = Open(Task(Samples.Escalated()));
        Button(cut, "Retry").Click();
        Assert.NotEmpty(cut.FindAll(".banner.failed"));

        _commands.Answer = new CommandOutcome(true, "");
        Button(cut, "Retry").Click();

        Assert.Empty(cut.FindAll(".banner.failed"));
        Assert.Contains("Retrying", cut.Markup);
    }

    [Fact]
    public void A_second_press_while_a_move_is_under_way_sends_nothing_and_the_controls_are_off()
    {
        _commands.Pending = new TaskCompletionSource<CommandOutcome>();
        var cut = Open(Task(Samples.Escalated()));

        Button(cut, "Retry").Click();
        Button(cut, "Retry").Click();
        Button(cut, "Decline").Click();

        Assert.Single(_commands.Intervened);
        Assert.All(cut.FindAll("button"), b => Assert.True(b.HasAttribute("disabled")));
        _commands.Pending.SetResult(_commands.Answer);
        cut.WaitForAssertion(() => Assert.Contains("Retrying", cut.Markup));
    }

    [Fact]
    public void A_note_that_looks_like_markup_is_sent_as_it_was_typed()
    {
        var cut = Open(Task(Samples.Escalated()));
        cut.Find("input[type=text]").Change(Samples.Markup);

        Button(cut, "Retry").Click();

        Assert.Equal(Samples.Markup, Assert.Single(_commands.Intervened).Note);
    }
}

public class InterveneWithoutCommandsTests : BunitContext
{
    public InterveneWithoutCommandsTests()
    {
        Services.AddSingleton<ITaskFeed>(new FakeFeed());
        JSInterop.Mode = JSRuntimeMode.Loose;
    }

    private IRenderedComponent<InterveneCommands> Open(TaskView task) =>
        Render<InterveneCommands>(p => p.Add(x => x.Task, task).Add(x => x.Folder, FakeFeed.DemoPath));

    // The person types these at the salon command line, which reads them word for word.
    [Theory]
    [InlineData("escalated", "salon retry {task} --note \"<what to do differently>\"", "salon abandon {task}")]
    [InlineData("over its budget", "salon budget {task} <tokens to add>", "salon abandon {task}")]
    [InlineData("stalled", "salon resume {task}", "salon abandon {task}")]
    [InlineData("at the limit", "salon resume {task}", "salon allow <tokens>", "salon abandon {task}")]
    public void A_task_that_stopped_says_what_to_type_where_nothing_can_be_pressed(string state, params string[] commands)
    {
        var task = state switch
        {
            "escalated" => Samples.Escalated(),
            "over its budget" => Samples.OverBudget(),
            "stalled" => Samples.Running(),
            _ => LimitSamples.AtLimit(),
        };

        var cut = Open(task);

        Assert.Empty(cut.FindAll("button"));
        Assert.Empty(cut.FindAll("input"));
        Assert.Contains(FakeFeed.DemoPath, cut.Markup);
        Assert.Equal(commands.Select(c => c.Replace("{task}", task.TaskId)), cut.FindAll("code").Select(c => c.TextContent));
    }
}

public class InterveneInTheTaskPageTests : BunitContext
{
    private readonly FakeFeed _feed = new();
    private readonly FakeCommands _commands = new();

    public InterveneInTheTaskPageTests()
    {
        Services.AddSingleton<ITaskFeed>(_feed);
        Services.AddWorld(_feed);
        JSInterop.Mode = JSRuntimeMode.Loose;
    }

    private IRenderedComponent<TaskPage> Open(TaskView task, bool commands = true)
    {
        if (commands && !Services.Any(s => s.ServiceType == typeof(ITaskCommands)))
        {
            Services.AddSingleton<ITaskCommands>(_commands);
        }

        _feed.With(task);
        return Render<TaskPage>(p => p.Add(x => x.Repository, FakeFeed.Demo).Add(x => x.TaskId, task.TaskId));
    }

    [Fact]
    public void An_escalated_task_that_waits_shows_its_banner_with_the_controls_inside_it()
    {
        var page = Open(Samples.Escalated());

        var banner = page.Find(".banner.escalated");
        Assert.Contains("At check", banner.TextContent);
        Assert.Equal(["Retry", "Decline"], banner.QuerySelectorAll("button").Select(b => b.TextContent));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void An_escalated_task_that_waits_for_another_shows_which_and_is_still_escalated(bool commands)
    {
        var page = Open(Samples.Escalated() with { WaitsOn = "SAL-TK-7" }, commands);

        var banner = page.Find(".banner.escalated");
        Assert.Equal("Waits for SAL-TK-7", banner.QuerySelector(".waits-on")!.TextContent);
        if (commands)
        {
            Assert.Equal(["Retry", "Decline"], banner.QuerySelectorAll("button").Select(b => b.TextContent));
        }
    }

    [Fact]
    public void An_escalated_task_that_waits_for_no_other_says_nothing_of_a_wait()
    {
        Assert.Empty(Open(Samples.Escalated()).FindAll(".waits-on"));
    }

    [Fact]
    public void A_task_that_waits_over_budget_shows_its_banner_with_the_controls_inside_it()
    {
        var page = Open(Samples.OverBudget());

        var banner = page.Find(".banner.escalated");
        Assert.Contains("575 of 500", banner.TextContent);
        Assert.Equal(["Add budget and resume", "Decline"], banner.QuerySelectorAll("button").Select(b => b.TextContent));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void A_task_that_finished_escalated_shows_that_it_was_declined_and_where_it_had_stopped_and_no_controls(bool commands)
    {
        var page = Open(Samples.EscalatedAndEnded(), commands);

        var banner = page.Find(".banner.failed");
        Assert.Contains("By Sean", banner.TextContent);
        Assert.Contains("Stopped at check", banner.TextContent);
        Assert.Empty(banner.QuerySelectorAll("button, input"));
        Assert.Equal(["check"], banner.QuerySelectorAll("code").Select(code => code.TextContent));
        Assert.DoesNotContain("terminal", banner.TextContent);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void A_task_that_finished_over_budget_shows_that_it_was_declined_and_the_budget_stop_and_no_controls(bool commands)
    {
        var page = Open(Samples.OverBudgetAndEnded(), commands);

        var banner = page.Find(".banner.failed");
        Assert.Contains("By Sean", banner.TextContent);
        Assert.Contains("Over budget", banner.TextContent);
        Assert.Empty(banner.QuerySelectorAll("button, input, code"));
    }

    [Fact]
    public void A_page_with_no_commands_says_what_to_type_for_each_waiting_state()
    {
        Assert.Contains("salon retry", Open(Samples.Escalated(), commands: false).Find(".banner.escalated").TextContent);
    }

    [Fact]
    public void A_task_nothing_drives_offers_to_resume_it_in_the_banner_that_says_so()
    {
        var page = Open(Samples.Running());

        var banner = page.Find(".banner.failed");
        Assert.Contains("Stalled", banner.TextContent);
        Assert.Equal(["Resume", "Decline"], banner.QuerySelectorAll("button").Select(b => b.TextContent));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void A_task_that_waits_on_answers_is_shown_waiting_on_the_person_not_stalled_and_offers_only_to_decline(bool commands)
    {
        var page = Open(Samples.Running() with { EndedAsking = true }, commands);

        Assert.Empty(page.FindAll(".banner.failed"));
        var banner = page.Find(".banner.awaiting");
        Assert.Contains("Questions at", banner.TextContent);
        Assert.DoesNotContain("Stalled", page.Markup);
        if (commands)
        {
            Assert.Equal(["Decline"], banner.QuerySelectorAll("button").Select(b => b.TextContent));
        }
        else
        {
            Assert.DoesNotContain("salon resume", banner.TextContent);
            Assert.Contains("salon abandon", banner.TextContent);
        }
    }

    [Fact]
    public void A_running_step_that_has_asked_is_shown_waiting_on_the_person_and_can_still_be_declined()
    {
        var task = Samples.RunningThen(new QuestionAsked { StepId = "implement", Attempt = 1, Question = "Who reads it?", Blocks = "Step b" }) with { DrivenBy = 4242 };

        var page = Open(task);

        // WorldColumn.razor compares a task's label with these words.
        Assert.Equal("Waiting on you", Format.Label(task));
        Assert.Contains("Waiting on you", page.Find("h1").ParentElement!.TextContent);
        var banner = page.Find(".banner.awaiting");
        Assert.Contains("Questions at implement", banner.TextContent);
        Assert.Equal(["Decline"], banner.QuerySelectorAll("button").Select(b => b.TextContent));
        Assert.DoesNotContain("Stalled", page.Markup);
    }

    [Fact]
    public void A_running_step_that_put_a_fork_with_meanwhile_is_shown_running()
    {
        var task = Samples.RunningThen(new ChoicesOffered { StepId = "implement", Attempt = 1, Fork = "Which", Options = [], ProceedsMeanwhile = true }) with { DrivenBy = 4242 };

        var page = Open(task);

        Assert.Equal("Running", Format.Label(task));
        Assert.DoesNotContain("Questions at", page.Markup);
    }

    [Fact]
    public void An_undriven_step_that_has_asked_is_shown_stalled_and_offers_to_resume()
    {
        var page = Open(Samples.RunningThen(new QuestionAsked { StepId = "implement", Attempt = 1, Question = "Who reads it?", Blocks = "Step b" }));

        var banner = page.Find(".banner.failed");
        Assert.Contains("Stalled", banner.TextContent);
        Assert.Equal(["Resume", "Decline"], banner.QuerySelectorAll("button").Select(b => b.TextContent));
    }

    [Fact]
    public void A_task_that_is_being_driven_offers_no_resume()
    {
        var page = Open(Samples.Running() with { DrivenBy = 4242 });

        Assert.DoesNotContain(page.FindAll("button"), b => b.TextContent == "Resume");
    }

    [Fact]
    public void A_move_made_on_the_page_reaches_the_commands_with_the_tasks_own_repository_and_id()
    {
        var task = Samples.Escalated();
        var page = Open(task);

        page.FindAll(".banner.escalated button").Single(b => b.TextContent == "Retry").Click();

        Assert.Equal([(FakeFeed.Demo, task.TaskId, Intervention.Retry, "", 0L)], _commands.Intervened);
    }

    [Fact]
    public void The_banner_controls_are_replaced_when_the_task_moves_on_to_another_state()
    {
        var task = Samples.Escalated();
        var page = Open(task);
        page.FindAll(".banner.escalated button").Single(b => b.TextContent == "Retry").Click();
        Assert.Contains("Retrying", page.Markup);

        _feed.Publish(Samples.OverBudget(task.TaskId));

        page.WaitForAssertion(() =>
        {
            Assert.DoesNotContain("Retrying.", page.Markup);
            Assert.Contains(page.FindAll(".banner.escalated button"), b => b.TextContent == "Add budget and resume");
        });
    }

    [Fact]
    public void The_heading_is_the_name_with_its_icon_when_the_task_has_a_name()
    {
        Assert.Equal("\U0001F527 Fix the login", Open(Samples.AtGate() with { Name = "Fix the login", Icon = "\U0001F527" }).Find("h1").TextContent);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    public void The_heading_is_the_name_alone_when_there_is_no_icon(string? icon)
    {
        Assert.Equal("Fix the login", Open(Samples.AtGate() with { Name = "Fix the login", Icon = icon }).Find("h1").TextContent);
    }

    [Fact]
    public void The_heading_of_an_unnamed_task_is_the_first_line_of_what_was_asked()
    {
        Assert.Equal("Add a greeting", Open(Samples.AtGate()).Find("h1").TextContent);
    }

    [Fact]
    public void A_name_that_looks_like_markup_is_shown_as_text_in_the_heading()
    {
        var page = Open(Samples.AtGate() with { Name = Samples.Markup, Icon = "<b>" });

        Assert.Equal($"<b> {Samples.Markup}", page.Find("h1").TextContent);
        Assert.Empty(page.FindAll("h1 b"));
        Assert.Empty(page.FindAll("script"));
    }

    [Fact]
    public void The_page_title_is_the_name_when_there_is_one_and_the_task_id_when_there_is_not()
    {
        Services.AddSingleton<ITaskCommands>(_commands);
        var head = Render<HeadOutlet>();

        Open(Samples.AtGate() with { Name = "Fix the login" });

        head.WaitForAssertion(() => Assert.Equal("Fix the login · salon", head.Find("title").TextContent));
    }

    [Fact]
    public void An_unnamed_tasks_page_title_is_its_id()
    {
        Services.AddSingleton<ITaskCommands>(_commands);
        var head = Render<HeadOutlet>();
        var task = Samples.AtGate();

        Open(task);

        head.WaitForAssertion(() => Assert.Equal($"{task.TaskId} · salon", head.Find("title").TextContent));
    }
}

public class FormatTitleTests
{
    [Fact]
    public void A_task_is_called_by_its_name_and_icon_then_its_first_line_then_its_id()
    {
        var plain = new TaskView { TaskId = "id-1", Description = "  \nfirst line\nsecond" };

        Assert.Equal("\U0001F527 Fix", Format.Title(plain with { Name = "Fix", Icon = "\U0001F527" }));
        Assert.Equal("Fix", Format.Title(plain with { Name = "Fix" }));
        Assert.Equal("Fix", Format.Title(plain with { Name = "Fix", Icon = "" }));
        Assert.Equal("first line", Format.Title(plain));
        Assert.Equal("id-1", Format.Title(plain with { Description = "   " }));
        Assert.Equal("id-1", Format.Title(plain with { Description = "" }));
    }

    [Theory]
    [InlineData(TaskOutcome.AwaitingGate, false, true)]
    [InlineData(TaskOutcome.AwaitingGate, true, true)]
    [InlineData(TaskOutcome.Escalated, false, true)]
    [InlineData(TaskOutcome.BudgetExceeded, false, true)]
    [InlineData(TaskOutcome.Escalated, true, false)]
    [InlineData(TaskOutcome.BudgetExceeded, true, false)]
    [InlineData(TaskOutcome.Running, false, false)]
    [InlineData(TaskOutcome.Approved, true, false)]
    [InlineData(TaskOutcome.Rejected, true, false)]
    public void Only_a_task_at_a_gate_or_stopped_and_not_finished_waits_on_the_human(TaskOutcome outcome, bool finished, bool waits)
    {
        Assert.Equal(waits, Format.Waiting(new TaskView { TaskId = "t", Outcome = outcome, Finished = finished }));
    }
}

public class WaitingCountsTests : BunitContext
{
    private readonly FakeFeed _feed = new();

    public WaitingCountsTests()
    {
        Services.AddSingleton<ITaskFeed>(_feed);
        Services.AddWorld(_feed);
        JSInterop.Mode = JSRuntimeMode.Loose;
    }

    [Fact]
    public void The_sidebar_counts_a_waiting_escalated_task_and_not_one_that_was_declined()
    {
        _feed.With(Samples.Escalated(), Samples.OverBudget(), Samples.EscalatedAndEnded(), Samples.OverBudgetAndEnded(), Samples.Approved());

        var side = Render<Sidebar>();

        Assert.Equal("2", side.FindAll(".count.waiting-on-you")[0].TextContent);
        Assert.Equal(["2"], side.FindAll(".count.waiting-on-you").Select(c => c.TextContent).Distinct());
    }

    [Fact]
    public void With_only_ended_escalated_tasks_there_is_no_count()
    {
        _feed.With(Samples.EscalatedAndEnded(), Samples.OverBudgetAndEnded());

        Assert.Empty(Render<Sidebar>().FindAll(".count"));
    }

    [Fact]
    public void The_list_puts_a_waiting_task_before_the_rest_and_an_ended_one_with_them()
    {
        _feed.With(Samples.Running(), Samples.EscalatedAndEnded(), Samples.Escalated(), Samples.OverBudgetAndEnded());

        var page = Render<TasksPage>();

        var badges = page.FindAll(".row.is-task").Select(r => r.QuerySelector(".badge")?.TextContent ?? "").ToList();
        Assert.Equal("Escalated", badges[0]);
        Assert.Equal("", badges[1]);
        Assert.Equal(4, badges.Count);
    }
}

public class WaitingCountsWithoutAWorldTests : BunitContext
{
    private readonly FakeFeed _feed = new();

    public WaitingCountsWithoutAWorldTests()
    {
        Services.AddSingleton<ITaskFeed>(_feed);
        JSInterop.Mode = JSRuntimeMode.Loose;
    }

    [Fact]
    public void The_sidebar_counts_from_the_tasks_when_there_is_no_world_and_leaves_out_ended_ones()
    {
        _feed.With(Samples.Escalated(), Samples.OverBudget(), Samples.EscalatedAndEnded(), Samples.OverBudgetAndEnded(), Samples.Approved());

        var side = Render<Sidebar>();

        Assert.Equal(["2"], side.FindAll(".count.waiting-on-you").Select(c => c.TextContent).Distinct());
    }

    [Fact]
    public void A_repositorys_counts_put_a_waiting_task_under_waiting_and_an_ended_one_under_finished()
    {
        _feed.With(Samples.Escalated(), Samples.OverBudget(), Samples.EscalatedAndEnded(), Samples.OverBudgetAndEnded(), Samples.Approved(), Samples.Running());

        var detail = Render<Salon.UI.World.RepositoryDetail>(p => p.Add(x => x.Repository, FakeFeed.Demo));

        var counts = detail.FindAll(".by-state div").ToDictionary(d => d.QuerySelector("dt")!.TextContent, d => d.QuerySelector("dd")!.TextContent);
        Assert.Equal(("2", "1", "3"), (counts["Waiting on you"], counts["Running"], counts["Finished"]));
    }
}
