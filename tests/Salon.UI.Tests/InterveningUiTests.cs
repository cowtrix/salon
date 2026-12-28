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

    private IRenderedComponent<Toolbar> Open(TaskView task) =>
        Render<Toolbar>(p => p.Add(x => x.Task, task).Add(x => x.Folder, FakeFeed.DemoPath));

    private static TaskView Task(TaskView view) => view with { Repository = "other" };

    [Theory]
    [InlineData("the other one is in")]
    [InlineData("")]
    public void Retrying_with_a_task_named_sends_the_wait_with_the_note_and_keeps_the_controls(string note)
    {
        var task = Task(Samples.Escalated());
        var cut = Open(task);
        cut.Button("Retry with a note").Click();
        cut.Find("input[type=text]").Change(note);
        cut.Find("input.after").Change("  SAL-TK-7 ");

        cut.Button("Retry").Click();

        Assert.Equal([("other", task.TaskId, "SAL-TK-7", note)], _commands.Waited);
        Assert.Empty(_commands.Intervened);
        Assert.DoesNotContain("Retrying", cut.Markup);
        Assert.Contains("Retry", cut.Labels());
    }

    [Fact]
    public void Retrying_with_only_spaces_for_a_task_retries_at_once()
    {
        var task = Task(Samples.Escalated());
        var cut = Open(task);
        cut.Button("Retry with a note").Click();
        cut.Find("input.after").Change("   ");

        cut.Button("Retry").Click();

        Assert.Empty(_commands.Waited);
        Assert.Equal([("other", task.TaskId, Intervention.Retry, "", 0L)], _commands.Intervened);
        Assert.Contains("Retrying", cut.Markup);
    }

    [Fact]
    public void A_refused_wait_is_shown_as_the_command_gave_it_and_what_was_typed_stays()
    {
        const string refusal = "No task of this repository has the address SAL-TK-99.";
        _commands.Answer = new CommandOutcome(false, refusal);
        var cut = Open(Task(Samples.Escalated()));
        cut.Button("Retry with a note").Click();
        cut.Find("input.after").Change("SAL-TK-99");

        cut.Button("Retry").Click();

        Assert.Equal(refusal, cut.Find(".banner.failed[role=alert]").TextContent);
        Assert.Equal("SAL-TK-99", cut.Find("input.after").GetAttribute("value"));
    }

    [Fact]
    public void A_task_of_a_plan_is_not_offered_a_task_to_wait_for()
    {
        var task = Task(Samples.Escalated()) with { Plan = "SAL-PL-1" };
        var cut = Open(task);
        cut.Button("Retry with a note").Click();
        Assert.Empty(cut.FindAll("input.after"));

        cut.Button("Retry").Click();

        Assert.Empty(_commands.Waited);
        Assert.Equal([("other", task.TaskId, Intervention.Retry, "", 0L)], _commands.Intervened);
    }

    [Theory]
    [InlineData(Samples.Markup)]
    [InlineData("")]
    public void Retrying_sends_the_note_once_and_then_says_so(string note)
    {
        var task = Task(Samples.Escalated());
        var cut = Open(task);
        if (note.Length > 0)
        {
            cut.Button("Retry with a note").Click();
            cut.Find("input[type=text]").Change(note);
        }

        cut.Button("Retry").Click();

        Assert.Equal([("other", task.TaskId, Intervention.Retry, note, 0L)], _commands.Intervened);
        Assert.Contains("Retrying", cut.Markup);
        Assert.DoesNotContain("Retry", cut.Labels());
        Assert.DoesNotContain("Decline", cut.Labels());
    }

    [Fact]
    public void Declining_sends_that_move_with_the_note_typed_and_no_tokens()
    {
        var task = Task(Samples.Escalated());
        var cut = Open(task);
        cut.Button("Decline").Click();
        cut.Find("input[type=text]").Change("not worth it");

        cut.Button("Decline").Click();

        Assert.Equal([("other", task.TaskId, Intervention.GiveUp, "not worth it", 0L)], _commands.Intervened);
        Assert.Contains("Declined", cut.Markup);
    }

    [Fact]
    public void Adding_the_offered_amount_sends_as_much_again_as_the_budget()
    {
        var cut = Open(Task(Samples.OverBudget()));

        cut.Button("Add 500").Click();

        Assert.Equal((Intervention.RaiseBudget, 500L), (_commands.Intervened.Single().What, _commands.Intervened.Single().Tokens));
        Assert.Contains("Budget raised", cut.Markup);
    }

    [Fact]
    public void The_default_is_what_clears_the_overrun_when_that_is_more_than_the_budget()
    {
        var cut = Open(Task(Samples.OverBudget() with { Budget = 100, WeightedTokens = 1000 }));
        cut.Button("Other amount").Click();

        Assert.Equal("901", cut.Find("input[type=number]").GetAttribute("value"));
    }

    [Fact]
    public void Another_amount_sends_the_number_in_the_box()
    {
        var task = Task(Samples.OverBudget());
        var cut = Open(task);
        cut.Button("Other amount").Click();
        cut.Find("input[type=number]").Change("750");

        cut.Button("Add and resume").Click();

        Assert.Equal([("other", task.TaskId, Intervention.RaiseBudget, "", 750L)], _commands.Intervened);
    }

    [Fact]
    public void Before_a_stop_budget_is_added_beside_the_gates_acts_which_stay()
    {
        var task = Task(Samples.AtGate());
        var cut = Open(task);
        Assert.Contains("primary", cut.Button("Approve").ClassList);
        Assert.DoesNotContain("primary", cut.Button("Add budget").ClassList);

        cut.Button("Add budget").Click();
        cut.Find("input[type=number]").Change("750");
        cut.Button("Add").Click();

        Assert.Equal([("other", task.TaskId, Intervention.RaiseBudget, "", 750L)], _commands.Intervened);
        Assert.Empty(cut.FindAll("input[type=number]"));
        Assert.Contains("Budget raised", cut.Markup);
        Assert.Contains("Approve", cut.Labels());
        Assert.DoesNotContain("resume", cut.Markup);
    }

    [Fact]
    public void A_decision_sent_after_a_raise_takes_the_gates_acts_away()
    {
        var cut = Open(Task(Samples.AtGate()));
        cut.Button("Add budget").Click();
        cut.Button("Add").Click();

        cut.Button("Approve").Click();

        Assert.Contains("Decision sent", cut.Markup);
        Assert.DoesNotContain("Approve", cut.Labels());
        Assert.DoesNotContain("Send back", cut.Labels());
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Budget_is_not_offered_for_a_task_with_none_or_one_that_has_ended(bool ended)
    {
        var task = ended ? Samples.Approved() : Samples.AtGate() with { Budget = 0 };

        var cut = Open(Task(task));

        Assert.DoesNotContain("Add budget", cut.Labels());
    }

    [Fact]
    public void A_raise_that_is_kept_shows_the_new_bound_and_says_it_is_not_yet_recorded()
    {
        var task = Task(Samples.Running() with { DrivenBy = 4242, Budget = 1000 })
            .WithKept([new BudgetAdded { Tokens = 750, By = "Sean", KeptAs = "kept" }]);

        var cut = Open(task);

        Assert.Equal(1750, task.Budget);
        Assert.Contains("Raise kept until the task records it", cut.Markup);
    }

    [Fact]
    public void Declining_a_task_over_budget_sends_no_tokens()
    {
        var cut = Open(Task(Samples.OverBudget()));

        cut.Decline();

        var sent = Assert.Single(_commands.Intervened);
        Assert.Equal((Intervention.GiveUp, 0L), (sent.What, sent.Tokens));
    }

    [Fact]
    public void A_task_that_stalled_offers_to_resume_and_sends_that()
    {
        var task = Task(Samples.Running());
        var cut = Open(task);

        cut.Button("Resume").Click();

        Assert.Equal([("other", task.TaskId, Intervention.Resume, "", 0L)], _commands.Intervened);
        Assert.Contains("Resumed", cut.Markup);
    }

    [Fact]
    public void A_refused_move_shows_its_message_keeps_the_controls_and_does_not_say_it_was_sent()
    {
        _commands.Answer = new CommandOutcome(false, "Task 'x' is not waiting after escalating.");
        var cut = Open(Task(Samples.Escalated()));

        cut.Button("Retry").Click();

        Assert.Equal("Task 'x' is not waiting after escalating.", cut.Find(".banner.failed[role=alert]").TextContent);
        Assert.DoesNotContain("Retrying", cut.Markup);
        Assert.All(cut.FindAll("button"), b => Assert.False(b.HasAttribute("disabled")));

        // The message goes when the next try is taken.
        _commands.Answer = new CommandOutcome(true, "");
        cut.Button("Retry").Click();

        Assert.Empty(cut.FindAll(".banner.failed"));
        Assert.Contains("Retrying", cut.Markup);
    }

    [Fact]
    public void A_second_press_while_a_move_is_under_way_sends_nothing_and_the_controls_are_off()
    {
        _commands.Pending = new TaskCompletionSource<CommandOutcome>();
        var cut = Open(Task(Samples.Escalated()));

        cut.Button("Retry").Click();
        cut.Button("Retry").Click();
        cut.Button("Decline").Click();

        Assert.Single(_commands.Intervened);
        Assert.All(cut.FindAll("button"), b => Assert.True(b.HasAttribute("disabled")));
        _commands.Pending.SetResult(_commands.Answer);
        cut.WaitForAssertion(() => Assert.Contains("Retrying", cut.Markup));
    }
}

public class InterveneWithoutCommandsTests : BunitContext
{
    public InterveneWithoutCommandsTests()
    {
        Services.AddSingleton<ITaskFeed>(new FakeFeed());
        JSInterop.Mode = JSRuntimeMode.Loose;
    }

    private IRenderedComponent<Toolbar> Open(TaskView task) =>
        Render<Toolbar>(p => p.Add(x => x.Task, task).Add(x => x.Folder, FakeFeed.DemoPath));

    // The person types these at the salon command line, which reads them word for word.
    [Theory]
    [InlineData("escalated", "salon retry {task} --note \"<what to do differently>\"", "salon budget {task} <tokens to add>", "salon decline {task}")]
    [InlineData("over its budget", "salon budget {task} <tokens to add>", "salon decline {task}")]
    [InlineData("stalled", "salon resume {task}", "salon decline {task}")]
    [InlineData("at the limit", "salon resume {task}", "salon allow <tokens>", "salon budget {task} <tokens to add>", "salon decline {task}")]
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

    private static IEnumerable<string> Acts(IRenderedComponent<TaskPage> page) =>
        page.FindAll(".toolbar button:not(.message)").Select(b => b.TextContent);

    [Fact]
    public void An_escalated_task_that_waits_is_retried_from_the_toolbar()
    {
        var task = Samples.Escalated();
        var page = Open(task);

        Assert.Contains("At check", page.Find(".banner.escalated").TextContent);
        Assert.Empty(page.FindAll(".waits-on"));

        page.Button("Retry").Click();
        Assert.Equal([(FakeFeed.Demo, task.TaskId, Intervention.Retry, "", 0L)], _commands.Intervened);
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
            Assert.Contains("Retry", Acts(page));
        }
        else
        {
            Assert.Contains("salon retry", page.Find(".commands").TextContent);
        }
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
        Assert.DoesNotContain("Retry", Acts(page));
        Assert.DoesNotContain("Decline", Acts(page));
        Assert.Equal(["check"], banner.QuerySelectorAll("code").Select(code => code.TextContent));
        Assert.DoesNotContain("terminal", page.Markup);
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
        Assert.DoesNotContain("Decline", Acts(page));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void A_task_that_waits_on_answers_is_shown_waiting_on_the_person_not_stalled_and_offers_no_resume(bool commands)
    {
        var page = Open(Samples.Running() with { EndedAsking = true }, commands);

        Assert.Empty(page.FindAll(".banner.failed"));
        Assert.Contains("Questions at", page.Find(".banner.awaiting").TextContent);
        Assert.DoesNotContain("Stalled", page.Markup);
        if (commands)
        {
            Assert.Equal(["Archive", "Decline"], Acts(page));
        }
        else
        {
            Assert.DoesNotContain("salon resume", page.Markup);
            Assert.Contains("salon decline", page.Markup);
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
        Assert.Contains("Questions at implement", page.Find(".banner.awaiting").TextContent);
        Assert.Equal(["Decline"], Acts(page));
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

        Assert.Contains("Stalled", page.Find(".banner.failed").TextContent);
        Assert.Contains("Resume", Acts(page));
    }

    [Fact]
    public void The_toolbar_offers_what_the_new_state_allows_when_the_task_moves_on()
    {
        var task = Samples.Escalated();
        var page = Open(task);
        page.Button("Retry").Click();
        Assert.Contains("Retrying", page.Markup);

        _feed.Publish(Samples.OverBudget(task.TaskId));

        page.WaitForAssertion(() =>
        {
            Assert.DoesNotContain("Retrying", page.Markup);
            Assert.Contains("Other amount", Acts(page));
        });
    }

    [Fact]
    public void The_heading_is_the_name_with_its_icon_when_the_task_has_a_name()
    {
        Assert.Equal("\U0001F527 Fix the login", Open(Samples.AtGate() with { Name = "Fix the login", Icon = "\U0001F527" }).Find("h1").TextContent);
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
        _feed.With(Samples.Escalated(), Samples.OverBudget(), Samples.EscalatedAndEnded(), Samples.OverBudgetAndEnded(), Samples.Approved(), Samples.Running() with { DrivenBy = 7 });

        var detail = Render<Salon.UI.World.RepositoryDetail>(p => p.Add(x => x.Repository, FakeFeed.Demo));

        var counts = detail.FindAll(".by-state div").ToDictionary(d => d.QuerySelector("dt")!.TextContent, d => d.QuerySelector("dd")!.TextContent);
        Assert.Equal(("2", "1", "3"), (counts["Waiting on you"], counts["Running"], counts["Finished"]));
    }

    [Fact]
    public void A_task_left_stalled_is_counted_as_waiting_on_the_person_and_not_as_running()
    {
        _feed.With(Samples.StalledTwice());

        var detail = Render<Salon.UI.World.RepositoryDetail>(p => p.Add(x => x.Repository, FakeFeed.Demo));

        var counts = detail.FindAll(".by-state div").ToDictionary(d => d.QuerySelector("dt")!.TextContent, d => d.QuerySelector("dd")!.TextContent);
        Assert.Equal(("1", "0"), (counts["Waiting on you"], counts["Running"]));
    }
}
