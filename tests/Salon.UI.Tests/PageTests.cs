using AngleSharp.Dom;
using Bunit;
using Microsoft.Extensions.DependencyInjection;
using Salon.Core;
using Salon.UI.Components;
using Salon.UI.Pages;

namespace Salon.UI.Tests;

public class TasksPageTests : BunitContext
{
    private readonly FakeFeed _feed = new();

    public TasksPageTests()
    {
        Services.AddSingleton<ITaskFeed>(_feed);
        Services.AddWorld(_feed);
        JSInterop.Mode = JSRuntimeMode.Loose;
    }

    private static IReadOnlyList<AngleSharp.Dom.IElement> TaskRows(IRenderedComponent<TasksPage> page) => page.FindAll(".row.is-task");

    [Fact]
    public void A_task_whose_log_cannot_be_read_is_marked_in_the_list_and_says_so_when_selected()
    {
        _feed.With(Samples.Running() with { Problem = "line 4 cannot be read" }, Samples.AtGate());

        var page = Render<TasksPage>();
        var marked = TaskRows(page).Where(r => r.GetAttribute("aria-label")!.EndsWith("has a problem", StringComparison.Ordinal)).ToList();

        Assert.Single(marked);
        Assert.Contains("Fix the importer", marked[0].TextContent);
        marked[0].Click();
        Assert.Contains("line 4 cannot be read", page.Find("aside.column").TextContent);
    }

    [Fact]
    public void With_no_tasks_the_empty_state_is_shown()
    {
        var page = Render<TasksPage>();

        Assert.Single(page.FindAll(".empty"));
        Assert.Empty(TaskRows(page));
        Assert.Empty(page.FindAll(".group-name"));
    }

    [Fact]
    public void Tasks_at_a_gate_escalated_or_over_budget_are_listed_as_waiting_on_you_before_the_rest()
    {
        _feed.With(Samples.AtGate(), Samples.Running() with { DrivenBy = 4242 }, Samples.Approved(), Samples.Rejected(), Samples.Escalated(), Samples.OverBudget());

        var page = Render<TasksPage>();

        Assert.Equal(["Waiting on you", "Running", "Finished"], page.FindAll(".group-name").Select(g => g.TextContent));
        Assert.Equal(
            [
                "r/demo/tasks/20261125-0900-reviewed",
                "r/demo/tasks/20261125-0600-reviewed",
                "r/demo/tasks/20261125-0500-reviewed",
                "r/demo/tasks/20261125-0930-reviewed",
                "r/demo/tasks/20261125-0800-reviewed",
                "r/demo/tasks/20261125-0700-reviewed",
            ],
            TaskRows(page).Select(r => r.QuerySelector("a.open")!.GetAttribute("href")));
        Assert.Equal(["", "escalated", "escalated", "", "passed", "failed"], TaskRows(page).Select(r => r.QuerySelector(".badge")?.ClassList.Last() ?? ""));
        Assert.Equal(["", "Escalated", "Over budget", "", "Approved", "Declined"], TaskRows(page).Select(r => r.QuerySelector(".badge")?.TextContent ?? ""));
        // Every task is listed once, with what it is to do and its address.
        var rows = TaskRows(page);
        Assert.Equal(6, rows.Select(r => r.GetAttribute("id")).Distinct().Count());
        Assert.Equal(["Add a greeting", "Fix the importer"], new[] { rows[0], rows[3] }.Select(r => r.QuerySelector(".what")!.TextContent));
        Assert.Equal("20261125-0930-reviewed", rows[3].QuerySelector("code.address")!.TextContent);
        Assert.Empty(page.FindAll("table"));
    }

    [Fact]
    public void A_task_waiting_on_you_says_how_to_decide_it_in_a_terminal_when_it_is_selected()
    {
        _feed.With(Samples.AtGate(), Samples.Escalated());

        var page = Render<TasksPage>();
        TaskRows(page)[0].Click();

        var column = page.Find("aside.column");
        Assert.Contains("salon decide 20261125-0900-reviewed approve", column.TextContent);
        Assert.Contains("salon decide 20261125-0900-reviewed decline --reason \"<why>\"", column.TextContent);
    }

    [Fact]
    public void With_nothing_waiting_on_you_there_is_no_such_group()
    {
        _feed.With(Samples.Running() with { DrivenBy = 4242 }, Samples.Approved(), Samples.Rejected());

        var page = Render<TasksPage>();

        Assert.Equal(["Running", "Finished"], page.FindAll(".group-name").Select(g => g.TextContent));
        Assert.Equal(3, TaskRows(page).Count);
    }

    [Fact]
    public void A_task_is_listed_by_the_first_line_of_its_description_or_by_its_id_when_it_has_none()
    {
        _feed.With(
            Samples.AtGate("many-lines", "  First line\nSecond line"),
            Samples.AtGate("long", new string('x', 200)),
            Samples.AtGate("no-description", " \n "));

        var page = Render<TasksPage>();

        Assert.Equal(["First line", new string('x', 200), "no-description"], TaskRows(page).Select(r => r.QuerySelector(".what")!.TextContent));
    }

    [Fact]
    public async Task A_change_in_the_feed_shows_without_a_reload_and_a_disposed_page_stops_listening()
    {
        _feed.With(Samples.Running());
        var page = Render<TasksPage>();
        Assert.DoesNotContain(page.FindAll(".group-name"), g => g.TextContent == "Waiting on you");
        Assert.Equal(1, _feed.Listeners);

        _feed.Publish(Samples.AtGate("20261125-0930-reviewed"));

        page.WaitForAssertion(() => Assert.Single(page.FindAll(".group-name"), g => g.TextContent == "Waiting on you"));
        Assert.Null(TaskRows(page).Single().QuerySelector(".badge"));

        await DisposeComponentsAsync();
        Assert.Equal(0, _feed.Listeners);
    }

    [Fact]
    public void A_description_is_text_whatever_it_contains()
    {
        _feed.With(Samples.AtGate(description: $"Greet {Samples.Markup}"));

        var page = Render<TasksPage>();

        Assert.Empty(page.FindAll("script"));
        Assert.DoesNotContain(page.FindAll("b"), b => b.Closest(".skins") is null);
        Assert.Equal($"Greet {Samples.Markup}", page.Find(".row.is-task .what").TextContent);
        Assert.Contains("&lt;script&gt;alert(1)&lt;/script&gt;", page.Markup);
    }
}


public class TaskPageTests : BunitContext
{
    private readonly FakeFeed _feed = new();

    public TaskPageTests()
    {
        JSInterop.Mode = JSRuntimeMode.Loose;
        Services.AddSingleton<ITaskFeed>(_feed);
        Services.AddWorld(_feed);
    }

    private IRenderedComponent<TaskPage> Open(TaskView task)
    {
        _feed.With(task);
        return Render<TaskPage>(parameters => parameters.Add(p => p.Repository, FakeFeed.Demo).Add(p => p.TaskId, task.TaskId));
    }

    [Fact]
    public void A_task_in_progress_names_the_process_driving_it_and_one_at_its_gate_names_none()
    {
        var page = Open(Samples.Running() with { DrivenBy = 4242 });

        Assert.Contains("<dt>Process</dt><dd><code>4242</code></dd>", page.Markup);
        Assert.DoesNotContain("salon resume", page.Markup);
        Assert.DoesNotContain("<dt>Process</dt>", Open(Samples.AtGate()).Markup);
    }

    [Fact]
    public void A_stalled_task_says_whether_its_step_had_finished_and_what_its_process_last_wrote()
    {
        var during = Open(Samples.Running()).Find(".banner.failed b").TextContent;
        var between = Open(Samples.StoppedBetweenSteps("20261125-0931-reviewed") with { LastWords = "Access to the path 'a.dll' is denied." }).Find(".banner.failed");

        Assert.Equal("Stalled at implement", during);
        Assert.Equal("Stalled after implement", between.QuerySelector("b")!.TextContent);
        Assert.Contains("Access to the path 'a.dll' is denied.", between.TextContent);
    }

    private static void Tab(IRenderedComponent<TaskPage> page, string label) =>
        page.FindAll(".tabs:not(.small) button").Single(b => b.TextContent == label).Click();

    [Fact]
    public void An_unknown_task_says_so_and_links_back()
    {
        var page = Render<TaskPage>(parameters => parameters.Add(p => p.Repository, FakeFeed.Demo).Add(p => p.TaskId, "no-such-task"));

        Assert.Contains("no-such-task", page.Find("code").TextContent);
        Assert.Equal("", page.Find("p a").GetAttribute("href"));
        Assert.Empty(page.FindAll("svg"));
    }

    [Fact]
    public void The_header_shows_the_description_state_branch_commits_and_tokens()
    {
        var page = Open(Samples.AtGate());

        Assert.Equal("Add a greeting", page.Find("h1").TextContent);
        Assert.Equal("Waiting on you", page.Find(".task-head .badge").TextContent);
        Assert.Equal("r/demo", page.Find(".crumbs a[data-tip]").GetAttribute("href"));
        Assert.False(page.Find("details.task-facts").HasAttribute("open"));
        var facts = page.FindAll("details.task-facts dl.wide > div").ToDictionary(d => d.QuerySelector("dt")!.TextContent, d => d.QuerySelector("dd")!.TextContent.Trim());
        Assert.Equal("reviewed", facts["Workflow"]);
        Assert.Equal("salon/20261125-0900-reviewed", facts["Branch"]);
        Assert.Equal("aaaaaaaa to dddddddd", facts["Commits"]);
        Assert.StartsWith("29 ", facts["Events"]);
        Assert.Contains("salon decide 20261125-0900-reviewed approve", page.Find(".commands").TextContent);
        Tab(page, "Budget");
        Assert.Matches(@"800\s+tokens used\s+of 1,000", page.Find(".panel p").TextContent);
    }

    [Fact]
    public void The_facts_of_a_task_that_searched_say_how_many_searches_it_sent()
    {
        var search = new ToolCallStarted { StepId = "implement", Attempt = 1, Tool = Rights.SearchTool, Select = ["a query"] };

        var page = Open(Samples.RunningThen(search, search));

        var facts = page.FindAll("details.task-facts dl.wide > div").ToDictionary(d => d.QuerySelector("dt")!.TextContent, d => d.QuerySelector("dd")!.TextContent.Trim());
        Assert.Equal("2", facts["Searches"]);
    }

    [Fact]
    public void The_facts_of_a_task_that_sent_no_search_have_no_line_for_searches()
    {
        var page = Open(Samples.AtGate());

        Assert.DoesNotContain(page.FindAll("details.task-facts dt"), term => term.TextContent == "Searches");
    }

    [Fact]
    public void The_graph_has_a_node_per_step_with_kind_model_status_and_attempts_and_each_loop_with_its_count()
    {
        var page = Open(Samples.AtGate());
        Tab(page, "Workflow");

        var nodes = page.FindAll("svg g.node");
        Assert.Equal(["implement", "check", "review", "approve"], nodes.Select(n => n.QuerySelector("text.id")!.TextContent));
        Assert.Equal(["Author", "Check", "Review", "Gate"], nodes.Select(n => n.QuerySelector("text.kind")!.TextContent));
        Assert.Equal(["model-strong", "build, test", "model-verifier", ""], nodes.Select(n => n.QuerySelector("text.model")!.TextContent));
        Assert.Equal(["Passed", "Passed", "Passed", "Waiting on you"], nodes.Select(n => n.QuerySelector("text.status")!.TextContent));
        Assert.Equal(["×3", "×2", "×1", "×1"], nodes.Select(n => n.QuerySelector("text.times")!.TextContent));
        Assert.Equal(
            ["implement, Passed, 3 attempts", "check, Passed, 2 attempts", "review, Passed, 1 attempt", "approve, Waiting on you, 1 attempt"],
            nodes.Select(n => n.GetAttribute("aria-label")));
        // The stylesheet colours a node by its state's class and marks a loop that was used by its own.
        Assert.Equal(["passed", "passed", "passed", "awaiting"], nodes.Select(n => n.ClassList.First(c => c is not ("node" or "selected"))));
        Assert.Equal(["back 1 of 2", "back 0 of 3"], page.FindAll("svg g.loop text").Select(t => t.ChildNodes.Last().TextContent.Trim()));
        Assert.Equal([true, false], page.FindAll("svg g.loop").Select(l => l.ClassList.Contains("used")));
        Assert.Equal(3, page.FindAll("svg line.edge").Count);
    }

    [Fact]
    public void The_step_the_task_is_at_is_shown_until_another_is_selected()
    {
        var page = Open(Samples.AtGate());
        Assert.Equal("approve", page.Find("#step-heading").TextContent);
        Tab(page, "Workflow");
        Assert.Equal("approve", page.Find("g.node.selected text.id").TextContent);

        page.FindAll("svg g.node")[1].Click();

        Assert.Equal("check", page.Find("#step-heading").TextContent);
        Assert.Equal("Step", page.Find("[role=tab][aria-selected=true]").TextContent);

        _feed.Publish(Samples.Approved("20261125-0900-reviewed"));

        page.WaitForAssertion(() => Assert.Equal("Approved", page.Find(".task-head .badge").TextContent));
        Assert.Equal("check", page.Find("#step-heading").TextContent);
    }

    [Fact]
    public void A_step_that_has_not_started_shows_no_count()
    {
        var page = Open(Samples.Running());
        Tab(page, "Workflow");

        Assert.Equal(["×1", "", "", ""], page.FindAll("svg g.node text.times").Select(t => t.TextContent));
        Assert.Contains("Not started", page.FindAll("svg g.node")[1].GetAttribute("aria-label"));
    }

    [Fact]
    public void A_description_of_nothing_but_space_is_headed_by_the_task_id()
    {
        var page = Open(Samples.AtGate(description: "  \n  "));

        Assert.Equal("20261125-0900-reviewed", page.Find("h1").TextContent);
        Assert.Empty(page.FindAll(".task-description .long-open"));
    }

    [Fact]
    public void Text_is_never_cut_in_the_middle_of_a_character()
    {
        var page = Open(Samples.AtGate(description: "x" + string.Concat(Enumerable.Repeat("\U0001F600", 130))));

        var heading = page.Find("h1").TextContent;
        Assert.EndsWith("\U0001F600…", heading);
        Assert.DoesNotContain('\uFFFD', heading);
        Assert.Equal(heading.Count(char.IsHighSurrogate), heading.Count(char.IsLowSurrogate));
    }

    [Fact]
    public void Opening_another_task_in_the_same_page_starts_from_that_tasks_own_state()
    {
        _feed.Changes["20261125-0900-reviewed"] = "+first";
        _feed.With(Samples.AtGate(), Samples.Running());
        var page = Render<TaskPage>(parameters => parameters.Add(p => p.Repository, FakeFeed.Demo).Add(p => p.TaskId, "20261125-0900-reviewed"));
        Tab(page, "Change");
        page.WaitForAssertion(() => Assert.Contains("+first", page.Markup));

        page.Render(parameters => parameters.Add(p => p.TaskId, "20261125-0930-reviewed"));

        Assert.Equal("Fix the importer", page.Find("h1").TextContent);
        Assert.Equal("implement", page.Find("#step-heading").TextContent);
        Assert.DoesNotContain("+first", page.Markup);
    }

    [Fact]
    public void Opening_another_task_at_the_same_step_does_not_keep_the_attempt_chosen_in_the_first()
    {
        _feed.With(Samples.GateOpenedTwice("first"), Samples.GateOpenedTwice("second"));
        var page = Render<TaskPage>(parameters => parameters.Add(p => p.Repository, FakeFeed.Demo).Add(p => p.TaskId, "first"));
        page.FindAll(".tabs.small button")[0].Click();
        Assert.Equal("Attempt 1 Replaced", page.Find(".tabs.small button[aria-selected=true]").TextContent);

        page.Render(parameters => parameters.Add(p => p.TaskId, "second"));

        Assert.Equal("Attempt 2 Waiting on you", page.Find(".tabs.small button[aria-selected=true]").TextContent);
        Assert.Contains("salon decide second approve", page.Find(".commands").TextContent);
    }

    [Fact]
    public void A_node_is_selected_from_the_keyboard()
    {
        var page = Open(Samples.AtGate());
        Tab(page, "Workflow");
        Assert.All(page.FindAll("svg g.node"), n => Assert.Equal("0", n.GetAttribute("tabindex")));

        page.FindAll("svg g.node")[2].KeyDown("Enter");

        Assert.Equal("review", page.Find("#step-heading").TextContent);
    }

    [Fact]
    public void The_arrows_move_among_the_tabs_and_the_panel_is_named_by_the_one_chosen()
    {
        var page = Open(Samples.AtGate());
        IElement Chosen() => page.Find(".tabs:not(.small) [role=tab][aria-selected=true]");

        Chosen().KeyDown("ArrowRight");
        Assert.Equal("Workflow", Chosen().TextContent);
        Chosen().KeyDown("End");
        Assert.Equal("Records", Chosen().TextContent);
        Chosen().KeyDown("ArrowRight");
        Assert.Equal("Step", Chosen().TextContent);
        Chosen().KeyDown("ArrowLeft");
        Assert.Equal("Records", Chosen().TextContent);

        var panel = page.Find("[role=tabpanel].tab-panel");
        Assert.Equal(Chosen().Id, panel.GetAttribute("aria-labelledby"));
        Assert.Equal(panel.Id, Chosen().GetAttribute("aria-controls"));
        Assert.Equal(["0"], page.FindAll(".tabs:not(.small) [role=tab]").Select(t => t.GetAttribute("tabindex")).Where(i => i == "0"));
    }

    [Fact]
    public void Coming_back_from_the_budget_during_an_update_shows_the_same_attempt_with_its_search_and_open_calls()
    {
        var page = Open(Samples.Running(said: 2));
        page.Find(".transcript-search").Input("saying 2");

        Tab(page, "Budget");
        _feed.Publish(Samples.Running(said: 5));
        page.WaitForAssertion(() => Assert.Equal("Budget", page.Find("[role=tab][aria-selected=true]").TextContent));
        Tab(page, "Step");

        Assert.Equal("saying 2", page.Find(".transcript-search").GetAttribute("value"));
        Assert.Single(page.FindAll(".transcript li"));
    }

    [Fact]
    public async Task A_running_task_follows_the_feed()
    {
        var page = Open(Samples.Running(said: 2));
        Assert.Contains("Stalled", page.Find(".step-detail .panel-head").TextContent);
        Assert.Equal(2, page.FindAll(".transcript li").Count);
        Assert.Contains("salon resume 20261125-0930-reviewed", page.Find(".commands").TextContent);

        _feed.Publish(Samples.Running(said: 5));

        page.WaitForAssertion(() => Assert.Equal(5, page.FindAll(".transcript li").Count));
        Assert.Equal("saying 5", page.FindAll(".transcript li .text").Last().TextContent);

        await DisposeComponentsAsync();
        Assert.Equal(0, _feed.Listeners);
    }

    [Fact]
    public void Escalated_over_budget_and_unreadable_tasks_say_why()
    {
        Assert.Contains("Loop limit of 3 used up", Open(Samples.Escalated()).Find(".banner.escalated").TextContent);
        Assert.Contains("575 of 500", Open(Samples.OverBudget()).Find(".banner.escalated").TextContent);
        Assert.Contains("line 9 is damaged", Open(Samples.Running() with { Problem = "line 9 is damaged" }).Find(".banner.failed").TextContent);
    }

    [Fact]
    public void A_long_or_many_lined_description_is_shown_whole_on_request()
    {
        var page = Open(Samples.AtGate(description: "First line\nSecond line"));

        Assert.Equal("First line", page.Find("h1").TextContent);
        Assert.Empty(page.FindAll(".task-description"));
        Tab(page, "Brief");
        Assert.Contains("Second line", page.Find(".task-description").TextContent);
    }

    [Fact]
    public void The_budget_tab_shows_used_of_limit_and_the_split_by_step_and_by_model()
    {
        var page = Open(Samples.AtGate());

        Tab(page, "Budget");

        Assert.Contains("800 tokens used", page.Find(".panel p").TextContent);
        Assert.Contains("of 1,000", page.Find(".panel p").TextContent);
        Assert.Equal("width: 80%", page.Find(".panel > .meter span").GetAttribute("style"));
        var tables = page.FindAll("table.split");
        string[][] Rows(int table) => [.. tables[table].QuerySelectorAll("tbody tr").Select(r => r.QuerySelectorAll("td").Take(5).Select(c => c.TextContent.Trim()).ToArray())];
        Assert.Equal([["implement", "3", "500", "75", "575"], ["review", "1", "200", "25", "225"]], Rows(0));
        Assert.Equal([["model-strong", "575", ""], ["model-verifier", "225", ""]], Rows(1));
        Assert.Equal("width: 71.9%", tables[0].QuerySelector(".meter span")!.GetAttribute("style"));
    }

    [Fact]
    public void A_task_with_no_limit_and_no_tokens_shows_a_note_in_place_of_the_meter_and_the_split_by_model()
    {
        var page = Open(Samples.Running());

        Tab(page, "Budget");

        Assert.Single(page.FindAll(".panel p .muted"));
        Assert.Empty(page.FindAll(".panel > .meter"));
        Assert.Single(page.FindAll(".panel table.split"));
        Assert.NotEmpty(page.FindAll(".panel > p.muted"));
    }

    [Fact]
    public void The_change_tab_shows_the_diff_as_text_with_added_and_removed_lines_marked()
    {
        _feed.Changes["20261125-0900-reviewed"] = $"diff --git a/src/a.cs b/src/a.cs\n--- a/src/a.cs\n+++ b/src/a.cs\n@@ -1 +1 @@\n-old\n+new {Samples.Markup}\n same\n";
        var page = Open(Samples.AtGate());

        Tab(page, "Change");

        page.WaitForAssertion(() => Assert.NotEmpty(page.FindAll("pre.diff")));
        // The stylesheet colours each line of a diff by its class.
        Assert.Equal(["file start", "file", "file", "hunk", "del", "add", "", ""], page.FindAll("pre.diff span").Select(s => s.ClassName ?? ""));
        Assert.Equal($"+new {Samples.Markup}", page.Find("pre.diff .add").TextContent);
        Assert.Empty(page.FindAll("pre.diff script, pre.diff b"));
        Assert.Contains("aaaaaaaa", page.Find(".panel-head").TextContent);
        Assert.Contains("cccccccc", page.Find(".panel-head").TextContent);
    }

    [Fact]
    public void The_change_tab_says_when_there_is_no_change_or_it_cannot_be_read()
    {
        var page = Open(Samples.Running());
        Tab(page, "Change");
        page.WaitForAssertion(() => Assert.Single(page.FindAll(".panel p.muted[data-tip]")));
        var unreadable = page.Find(".panel p.muted").TextContent;

        _feed.Changes["20261125-0930-reviewed"] = "";
        var empty = Open(Samples.Running());
        Tab(empty, "Change");
        empty.WaitForAssertion(() => Assert.NotEqual(unreadable, empty.Find(".panel p.muted").TextContent));
        Assert.Empty(empty.FindAll("pre.diff"));
    }

    [Fact]
    public void The_records_tab_shows_the_summary_and_outcome_as_text_and_says_where_they_are()
    {
        _feed.Records[("20261125-0700-reviewed", ITaskFeed.Summary)] = $"# Task\n{Samples.Markup}";
        _feed.Records[("20261125-0700-reviewed", ITaskFeed.Outcome)] = "decision: rejected";
        var page = Open(Samples.Rejected());

        Tab(page, "Records");

        page.WaitForAssertion(() => Assert.Equal(2, page.FindAll(".record").Count));
        Assert.Equal("Task", page.FindAll(".record")[0].QuerySelector(".first-line")!.TextContent);
        Assert.Equal("decision: rejected", page.FindAll(".record")[1].TextContent.Trim());
        page.Find(".record .long-open").Click();
        Assert.Contains(Samples.Markup, page.Find("[role=dialog] .markdown").TextContent);
        Assert.Empty(page.FindAll(".record script, .record b"));
        Assert.Contains("Commit dddddddd", page.FindAll(".panel-head")[0].TextContent);
        Assert.Contains("Not committed", page.FindAll(".panel-head")[1].TextContent);
    }

    [Fact]
    public void The_records_tab_says_when_a_record_has_not_been_written()
    {
        var page = Open(Samples.Running());

        Tab(page, "Records");

        page.WaitForAssertion(() => Assert.Equal(2, page.FindAll(".panel p.muted").Count));
        Assert.Empty(page.FindAll(".record"));
    }
}

public class StepDetailTests : BunitContext
{
    public StepDetailTests()
    {
        JSInterop.Mode = JSRuntimeMode.Loose;
        Services.AddSingleton<ITaskFeed>(new FakeFeed());
    }

    private IRenderedComponent<StepDetail> Open(TaskView task, string stepId) =>
        Render<StepDetail>(parameters => parameters.Add(p => p.Step, task.FindStep(stepId)!));

    private static Dictionary<string, string> Facts(IRenderedComponent<StepDetail> detail, string selector) =>
        detail.FindAll($"{selector} > div").ToDictionary(d => d.QuerySelector("dt")!.TextContent, d => d.QuerySelector("dd")!.TextContent.Trim());

    [Fact]
    public void An_author_step_shows_its_role_model_scope_and_its_latest_attempt()
    {
        var detail = Open(Samples.AtGate(), "implement");

        var step = Facts(detail, "section > dl.facts");
        Assert.Equal("Author", step["Kind"]);
        Assert.Equal("model-strong (strong)", step["Model"]);
        // A step with no title says its kind and still shows its role.
        Assert.StartsWith("Author", step["Role"]);
        Assert.EndsWith("Implement the task.", step["Role"]);
        Assert.Equal(["**", "**"], detail.FindAll(".file-tree .scope-pattern code").Select(c => c.TextContent));
        Assert.Equal(["Attempt 1 Failed", "Attempt 2 Passed", "Attempt 3 Passed"], detail.FindAll(".tabs.small button").Select(b => b.TextContent));
        Assert.Equal(["Failed", "Passed", "Passed"], detail.FindAll(".tabs.small button .state").Select(b => b.TextContent));
        // The stylesheet colours a tab's state by the button's class.
        Assert.Equal(["failed", "passed", "passed"], detail.FindAll(".tabs.small button").Select(b => b.ClassName));
        Assert.Equal("Attempt 3 Passed", detail.Find(".tabs.small button[aria-selected=true]").TextContent);
        Assert.Equal("cccccccc", Facts(detail, ".attempt > dl.facts")["Commit"]);
        Assert.Equal("Fixed the test.", detail.Find(".result.passed .markdown").TextContent.Trim());
    }

    [Fact]
    public void A_step_taken_from_the_library_shows_its_title_and_opens_its_role_from_it()
    {
        var workflow = SalonJson.ParseWorkflow("""{ "id": "w", "steps": [ { "id": "implement", "step": "implement", "model": "strong" } ] }""");
        var detail = Open(TaskView.Build("t", workflow, []), "implement");

        Assert.Equal("Implementer", Facts(detail, "section > dl.facts")["Role"]);

        detail.Find("dl.facts .long-open").Click();

        Assert.Contains(StepLibrary.Find("implement")!.Role, detail.Find("[role=dialog]").TextContent);
    }

    [Fact]
    public void Calls_to_salons_tools_show_what_was_called_how_it_ended_and_the_output_as_text()
    {
        var workflow = Samples.Reviewed;
        TaskEvent[] events =
        [
            new TaskStarted { TaskId = "r", WorkflowId = "direct", BaseCommit = "c0", TaskBranch = "salon/r", Seq = 1 },
            new StepStarted { StepId = "implement", Attempt = 1, BaseCommit = "c0", Model = "m", Seq = 2 },
            new ToolCallStarted { StepId = "implement", Attempt = 1, Tool = "test", Select = ["HostTests"], Seq = 3 },
            new ToolCallFinished { StepId = "implement", Attempt = 1, Call = 3, ExitCode = 1, Output = "<b>1 failed</b>", DurationMs = 12_340, ChangedPaths = ["TestResults/a.trx"], Seq = 4 },
            new ToolCallRefused { StepId = "implement", Attempt = 1, Tool = "build", Reason = "These files are outside where this step may write: README.md.", Seq = 5 },
            new ToolCallStarted { StepId = "implement", Attempt = 1, Tool = "build", Seq = 6 },
        ];

        var detail = Open(TaskView.Build("r", workflow, events), "implement");

        var calls = detail.FindAll(".transcript li.salon-tool");
        Assert.Equal(["test HostTests", "build", "build"], calls.Select(c => c.QuerySelector("code")!.TextContent));
        Assert.Equal(["Exit 1 · 12s", "Refused", "Running"], calls.Select(c => c.QuerySelector(".call-state")!.TextContent));
        Assert.Equal("Left changed TestResults/a.trx", calls[0].QuerySelector(".left-behind")!.TextContent);
        Assert.Equal("<b>1 failed</b>", calls[0].QuerySelector(".call-body pre")!.TextContent);
        Assert.Contains("outside where this step may write", calls[1].QuerySelector(".call-body pre")!.TextContent);
        // A failure and a file left changed are seen on the line, without opening it.
        Assert.Equal("Left files changed", calls[0].QuerySelector("summary .left-flag")!.TextContent);
        Assert.Equal([true, true, false], calls.Select(c => c.ClassList.Contains("bad")));
        Assert.Null(calls[2].QuerySelector("details"));
        Assert.DoesNotContain("<b>1 failed</b>", detail.Markup);
    }

    [Fact]
    public void A_running_attempt_shows_its_file_count_as_a_count_and_no_tokens_before_any_are_reported()
    {
        TaskEvent[] events =
        [
            new TaskStarted { TaskId = "r", WorkflowId = "direct", BaseCommit = "c0", TaskBranch = "salon/r", Seq = 1 },
            new StepStarted { StepId = "implement", Attempt = 1, BaseCommit = "c0", Model = "m", Seq = 2 },
            new FileChanged { StepId = "implement", Attempt = 1, Path = "a.txt", Seq = 3 },
        ];

        var detail = Open(TaskView.Build("r", Samples.Reviewed, events), "implement");

        Assert.DoesNotContain("@if", detail.Markup);
        Assert.Equal("1", detail.Find("h3 .count").TextContent);
        Assert.DoesNotContain("0 in", detail.Markup);
        Assert.False(Facts(detail, ".attempt > dl.facts").ContainsKey("Tokens"));
    }

    [Fact]
    public void A_chosen_attempt_shows_transcript_files_tokens_violations_compressions_and_result()
    {
        var detail = Open(Samples.AtGate(), "implement");

        detail.FindAll(".tabs.small button")[0].Click();

        var attempt = Facts(detail, ".attempt > dl.facts");
        Assert.Equal("Attempt 1 Failed", detail.Find(".tabs.small button[aria-selected=true]").TextContent);
        Assert.Equal(Samples.Start.AddSeconds(10).ToLocalTime().ToString("HH:mm:ss"), attempt["Started"]);
        Assert.Equal(Samples.Start.AddSeconds(80).ToLocalTime().ToString("HH:mm:ss"), attempt["Finished"]);
        // The time and tokens of a finished agent's attempt are its report's.
        var figures = detail.Find(".report-figures").TextContent;
        Assert.Contains("1m 10s", figures);
        Assert.Contains("400 in · 50 out", figures);

        var items = detail.FindAll(".transcript li");
        // The stylesheet sets what was said apart from a tool's input by the class of the item.
        Assert.Equal(["said", "tool"], items.Select(i => i.ClassName));
        Assert.Equal($"I will add it. {Samples.Markup}", items[0].QuerySelector(".text")!.TextContent.Trim());
        Assert.Equal("Edit", items[1].QuerySelector("summary code")!.TextContent);
        Assert.Equal("{\"file_path\":\"src/a.cs\"}", items[1].QuerySelector("details > pre")!.TextContent);
        Assert.Empty(detail.FindAll(".transcript script, .transcript b"));

        Assert.Equal("scope violation: docs/notes.md", detail.Find(".result.failed .markdown").TextContent.Trim());
        Assert.Equal(["docs/notes.md", "src/a.cs"], detail.FindAll("li.tree-file > code").Select(f => f.GetAttribute("data-tip")));
        Assert.Contains("Out of scope", detail.Find("li.tree-file > code[data-tip='docs/notes.md']").ParentElement!.TextContent);
        Assert.Contains("auto · 71,234 tokens before", detail.Find(".attempt > ul.files").TextContent);
    }

    [Fact]
    public void A_check_step_shows_each_check_with_its_exit_code_and_output_and_opens_the_failed_one()
    {
        var detail = Open(Samples.AtGate(), "check");

        detail.FindAll(".tabs.small button")[0].Click();

        var checks = detail.FindAll("details.check");
        Assert.Equal(["passed", "failed"], checks.Select(c => c.ClassList.Last()));
        Assert.Contains("build exit 0", checks[0].QuerySelector("summary")!.TextContent);
        Assert.Contains("test exit 3", checks[1].QuerySelector("summary")!.TextContent);
        Assert.False(checks[0].HasAttribute("open"));
        Assert.True(checks[1].HasAttribute("open"));
        Assert.Equal("built", checks[0].QuerySelector("pre")!.TextContent);
        Assert.Equal($"1 test failed {Samples.Markup}", checks[1].QuerySelector("pre")!.TextContent);
        Assert.Empty(detail.FindAll("details script, details b:not(summary b)"));
        Assert.Equal("check failed: test", detail.Find(".result.failed .markdown").TextContent.Trim());
        Assert.Equal("build, test", Facts(detail, "section > dl.facts")["Checks"]);
        Assert.Empty(detail.FindAll(".transcript"));
    }

    [Fact]
    public void A_check_with_no_output_is_not_left_blank()
    {
        var detail = Open(Samples.AtGate(), "check");

        Assert.NotEmpty(detail.Find("details.check pre").TextContent);
    }

    [Fact]
    public void A_verify_step_shows_what_it_verifies_and_is_given()
    {
        var detail = Open(Samples.AtGate(), "review");

        var step = Facts(detail, "section > dl.facts");
        Assert.Equal("implement", step["Reviews"]);
        Assert.Equal("implement", step["Inputs"]);
        Assert.Contains("May write nothing", detail.Markup);
        Assert.Equal("Correct and complete.", detail.Find(".result.passed .markdown").TextContent.Trim());
        Assert.Empty(detail.FindAll(".transcript"));
        Assert.Empty(detail.FindAll(".tabs.small"));
    }

    [Fact]
    public void An_open_gate_shows_since_when_without_the_decision_and_a_decided_one_shows_who_and_why()
    {
        var open = Open(Samples.AtGate(), "approve");
        Assert.Equal("Waiting on you", open.Find(".panel-head .badge").TextContent);
        Assert.StartsWith("Since ", open.Find(".result.awaiting h3").TextContent);
        Assert.Empty(open.FindAll(".commands, button:not([role=tab])"));

        var approved = Open(Samples.Approved(), "approve");
        Assert.StartsWith("Approved by Sean at ", approved.Find(".result.passed h3").TextContent);
        Assert.Equal("Looks right.", approved.Find(".result.passed .markdown").TextContent.Trim());
        Assert.Equal("Approved", approved.Find(".panel-head .badge").TextContent);

        var rejected = Open(Samples.Rejected(), "approve");
        Assert.StartsWith("Declined by Sean at ", rejected.Find(".result.failed h3").TextContent);
        Assert.DoesNotContain("Sent back", rejected.Find(".result.failed h3").TextContent);
        Assert.Equal($"Not wanted. {Samples.Markup}", rejected.Find(".result.failed .markdown").TextContent.Trim());
        Assert.Empty(rejected.FindAll("script, .result b"));
        Assert.Equal("Declined", rejected.Find(".panel-head .badge").TextContent);
    }

    [Fact]
    public void A_gate_opening_the_work_was_sent_back_from_is_headed_sent_back()
    {
        var back = Samples.Build("20261125-0300-reviewed", [.. Samples.ToTheGate("20261125-0300-reviewed"), new GateSentBack { StepId = "approve", BackTo = "implement", Note = $"smaller {Samples.Markup}", By = "Sean" }]);
        var sent = Open(back, "approve");

        Assert.StartsWith("Sent back by Sean at ", sent.Find(".result.failed h3").TextContent);
        Assert.DoesNotContain("Declined", sent.Find(".result.failed h3").TextContent);
        Assert.Contains("Sent back to implement: smaller", sent.Find(".result.failed").TextContent);
    }

    [Fact]
    public void A_gate_opening_replaced_by_a_later_one_is_not_shown_as_open()
    {
        var detail = Open(Samples.GateOpenedTwice(), "approve");
        Assert.Equal(["Attempt 1 Replaced", "Attempt 2 Waiting on you"], detail.FindAll(".tabs.small button").Select(b => b.TextContent));
        // The stylesheet colours a tab's state by the button's class.
        Assert.Equal(["waiting", "awaiting"], detail.FindAll(".tabs.small button").Select(b => b.ClassName));
        Assert.Equal("Attempt 2 Waiting on you", detail.Find(".tabs.small button[aria-selected=true]").TextContent);
        Assert.NotEmpty(detail.FindAll(".result.awaiting"));

        detail.FindAll(".tabs.small button")[0].Click();

        Assert.Equal("Attempt 1 Replaced", detail.Find(".tabs.small button[aria-selected=true]").TextContent);
        Assert.Empty(detail.FindAll(".commands"));
        Assert.Empty(detail.FindAll(".result"));
    }

    [Fact]
    public void A_step_that_has_not_started_shows_that_state_and_no_attempt()
    {
        var detail = Open(Samples.Running(), "review");

        Assert.Equal("Not started", detail.Find(".panel-head .badge").TextContent.Trim());
        Assert.Empty(detail.FindAll(".attempt"));
    }

    [Fact]
    public void A_long_transcript_shows_its_latest_500_items_and_all_of_them_on_request()
    {
        var detail = Open(Samples.Running(said: 620), "implement");

        Assert.Equal(500, detail.FindAll(".transcript li").Count);
        Assert.Equal("saying 121", detail.Find(".transcript li .text").TextContent.Trim());
        Assert.Equal("saying 620", detail.FindAll(".transcript li .text").Last().TextContent.Trim());
        Assert.Contains("Latest 500 of 620", detail.Find("p.muted").TextContent);

        detail.Find("button.link").Click();

        Assert.Equal(620, detail.FindAll(".transcript li").Count);
        Assert.Equal("saying 1", detail.Find(".transcript li .text").TextContent.Trim());
        Assert.Empty(detail.FindAll("button.link"));
    }

    [Fact]
    public void A_search_finds_an_entry_from_before_the_latest_500_and_says_when_nothing_matches()
    {
        var detail = Open(Samples.Running(said: 620), "implement");

        detail.Find(".transcript-search").Input("SAYING 7");

        // 7, 70 to 79: all of them older than what is shown without a search.
        Assert.Equal(11, detail.FindAll(".transcript li").Count);
        Assert.Equal("saying 7", detail.Find(".transcript li .text").TextContent.Trim());

        detail.Find(".transcript-search").Input("no such words");

        Assert.Empty(detail.FindAll(".transcript li"));
        Assert.Equal("No entry matches.", detail.Find("[role=status]").TextContent);
    }

    [Fact]
    public void A_search_keeps_a_tool_call_whose_input_matches()
    {
        var detail = Open(Samples.AtGate(), "implement");
        detail.FindAll(".tabs.small button")[0].Click();

        detail.Find(".transcript-search").Input("src/a.cs");

        Assert.Equal("Edit", Assert.Single(detail.FindAll(".transcript li")).QuerySelector("code")!.TextContent);
    }

    [Fact]
    public void Moving_to_another_step_goes_back_to_its_latest_attempt()
    {
        var task = Samples.AtGate();
        var detail = Open(task, "implement");
        detail.FindAll(".tabs.small button")[0].Click();
        Assert.Equal("Attempt 1 Failed", detail.Find(".tabs.small button[aria-selected=true]").TextContent);

        detail.Render(parameters => parameters.Add(p => p.Step, task.FindStep("check")!));

        Assert.Equal("Attempt 2 Passed", detail.Find(".tabs.small button[aria-selected=true]").TextContent);
    }
}

public class ArchitectureTests
{
    private static string Source(string project)
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (!File.Exists(Path.Combine(directory!.FullName, "Salon.slnx")))
        {
            directory = directory.Parent;
        }

        return Path.Combine(directory.FullName, "src", project);
    }

    [Fact]
    public void The_pages_reference_only_the_core()
    {
        var references = typeof(ITaskFeed).Assembly.GetReferencedAssemblies().Select(a => a.Name!).Where(n => n.StartsWith("Salon", StringComparison.Ordinal));

        Assert.Equal(["Salon.Core"], references);
    }

    [Fact]
    public void The_pages_touch_no_file_process_network_or_clock()
    {
        Assert.Empty(Salon.Core.Tests.ForbiddenApiScanner.Scan(typeof(ITaskFeed).Assembly.Location));
    }

    [Theory]
    [InlineData("Salon.UI")]
    [InlineData("Salon.Host")]
    public void Nothing_is_rendered_as_markup(string project)
    {
        var files = Directory.EnumerateFiles(Source(project), "*", SearchOption.AllDirectories)
            .Where(f => Path.GetExtension(f) is ".razor" or ".cs" && !f.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}") && !f.Contains($"{Path.DirectorySeparatorChar}bin{Path.DirectorySeparatorChar}"))
            .ToList();

        Assert.NotEmpty(files);
        Assert.All(files, f => Assert.DoesNotContain("MarkupString", File.ReadAllText(f)));
        Assert.All(files, f => Assert.DoesNotContain("AddMarkupContent", File.ReadAllText(f)));
    }
}
