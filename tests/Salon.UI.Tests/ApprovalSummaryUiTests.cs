using Bunit;
using Microsoft.Extensions.DependencyInjection;
using Salon.Core;
using Salon.UI.Components;

namespace Salon.UI.Tests;

public class ApprovalSummaryUiTests : BunitContext
{
    /// <summary>Lists hold the task stripped; only <see cref="WholeAsync"/> gives it whole.</summary>
    private sealed class GateFeed(TaskView whole) : ITaskFeed
    {
        public TaskView Held { get; set; } = whole;

        public TaskView Light => Held.WithoutLogs();

        public IReadOnlyList<RepositoryView> Repositories => [new(FakeFeed.Demo, FakeFeed.DemoPath) { Prefix = "DEM" }];

        public string? Problem => null;

        public IReadOnlyList<TaskView> Tasks => [Light];

        public TaskView? Find(string repository, string taskId) => Light;

        public Task<TaskView?> WholeAsync(string repository, string taskId) => Task.FromResult<TaskView?>(Held);

        public Task<string?> ChangeAsync(string repository, string taskId) => Task.FromResult<string?>(null);

        public Task<IReadOnlyList<LandingTask>?> LandingTasksAsync(string repository, Address plan, PlanLanding landing) =>
            Task.FromResult<IReadOnlyList<LandingTask>?>([new("DEM-PL-1a", "DEM-TK-1", Held.TaskId)]);

        public Task<ChangeSize?> ChangeSizeAsync(string repository, string taskId) => Task.FromResult<ChangeSize?>(new ChangeSize(3, 40, 5));

        public Task<string?> RecordAsync(string repository, string taskId, string fileName) => Task.FromResult<string?>(null);

        public WrittenPlan? Plan { get; set; }

        public Task<WrittenPlan?> PlanAsync(string repository, string taskId) => Task.FromResult(Plan);

        public event Action? Changed
        {
            add { }
            remove { }
        }
    }

    private IRenderedComponent<TaskDetail> Open(TaskView whole) => Open(new GateFeed(whole));

    private IRenderedComponent<TaskDetail> Open(GateFeed feed)
    {
        Services.AddSingleton<ITaskFeed>(feed);
        Services.AddWorld(feed);
        JSInterop.Mode = JSRuntimeMode.Loose;
        return Render<TaskDetail>(p => p.Add(x => x.Task, feed.Light).Add(x => x.Folder, FakeFeed.DemoPath));
    }

    [Fact]
    public void A_task_freshly_opened_at_its_gate_shows_the_summary_and_its_size_opens_the_change()
    {
        var detail = Open(Samples.AtGate());

        var summary = detail.Find(".approval-summary");
        Assert.Contains("Fixed the test.", summary.TextContent);
        Assert.Contains("Correct and complete.", summary.TextContent);

        detail.Find(".change-size").Click();

        Assert.Empty(detail.FindAll(".approval-summary"));
        Assert.Contains("Change", detail.Find("[role=tab][aria-selected=true]").TextContent);
    }

    [Fact]
    public void The_follow_up_is_on_the_gates_step_tab_beside_the_summary_and_in_no_other_tab()
    {
        const string task = "20261125-0900-reviewed";
        var events = Samples.ToTheGate(task).ToList();
        events.Insert(2, new FollowUpLeft { StepId = "implement", Attempt = 1, Title = "Watch the import", Try = "Read the log.", Judge = "No row is skipped.", Days = 3 });

        var detail = Open(Samples.Build(task, [.. events]));

        var shown = detail.Find(".gate-follow-up").TextContent;
        Assert.All(["Watch the import", "Read the log.", "No row is skipped.", "3 days after the work lands"], part => Assert.Contains(part, shown));
        Assert.Empty(detail.FindAll(".approval-summary .gate-follow-up"));
        string[] others = [.. detail.FindAll("[role=tab]").Select(tab => tab.TextContent.Trim()).Where(name => name != "Step")];
        Assert.NotEmpty(others);
        Assert.All(others, name =>
        {
            var tab = detail.FindAll("[role=tab]").FirstOrDefault(one => one.TextContent.Trim() == name);
            if (tab is not null)
            {
                tab.Click();
                Assert.DoesNotContain("Watch the import", detail.Markup);
            }
        });
    }

    [Fact]
    public void A_picture_the_author_chose_is_shown_with_its_caption_and_that_the_work_changed_since()
    {
        const string task = "20261125-0900-reviewed";
        var events = Samples.ToTheGate(task).ToList();
        var at = events.FindIndex(e => e is StepFinished { StepId: "implement", Attempt: 3 });
        events.InsertRange(at,
        [
            new ToolCallStarted { StepId = "implement", Attempt = 3, Tool = "look" },
            new ToolCallFinished { StepId = "implement", Attempt = 3, Call = at + 1, ExitCode = 0, End = ToolCallFinished.Completed, Pictures = [new("a.png", "/", "", 390, 844, false)] },
            new ReportSent { StepId = "implement", Attempt = 3, Verdict = ReportVerdict.Done, Findings = [], Shown = [new("a.png", "The greeting")] },
        ]);
        // The work moved on before the review.
        events = [.. events.Select(e => e is StepStarted { StepId: "review" } start ? start with { BaseCommit = "eeeeeeee44444444" } : e)];

        var picture = Open(Samples.Build(task, [.. events])).Find(".approval-summary .pictures li");

        Assert.Contains("The greeting", picture.TextContent);
        Assert.Contains("Work changed since", picture.TextContent);
    }

    [Fact]
    public void A_text_of_the_summary_stays_open_though_the_gate_is_decided_elsewhere()
    {
        const string task = "20261125-0900-reviewed";
        var events = Samples.ToTheGate(task, "Add a greeting.\nIn full.");
        var feed = new GateFeed(Samples.Build(task, events));
        var detail = Open(feed);
        detail.Find(".approval-summary .long-open").Click();

        feed.Held = Samples.Build(task, [.. events, new GateDecided { StepId = "approve", Approved = true, By = "a person" }]);
        detail.Render(p => p.Add(x => x.Task, feed.Light));

        Assert.Contains("In full.", detail.Find("[role=dialog]").TextContent);

        detail.Find(".long-close").Click();

        Assert.Empty(detail.FindAll(".approval-summary, [role=dialog]"));
        Assert.Contains("Approved by a person", detail.Markup);

        detail.FindAll("[role=tab]").Single(tab => tab.TextContent == "Workflow").Click();
        detail.Find("g[aria-label^='implement,']").Click();

        Assert.Equal("implement", detail.Find(".step-detail").GetAttribute("aria-label"));
    }

    private static TaskView PlanningAtGate() => Samples.AtGate() with { WritesPlan = "DEM-PL-1" };

    [Fact]
    public void A_planning_tasks_long_plan_is_drawn_whole_as_markdown()
    {
        var text = "# A plan\n\n" + string.Concat(Enumerable.Range(0, 900).Select(i => $"- [ ] [[s{i}]] Step number {i} of the plan.\n"))
            + "\n## The **last** part\n";

        var detail = Open(new GateFeed(PlanningAtGate()) { Plan = new("docs/salon/plans/DEM-PL-1-a.md", text, "abcdef0123456789") });

        var plan = detail.Find(".approval-summary .plan-document");
        Assert.Empty(plan.QuerySelectorAll("p.plain"));
        Assert.Equal("last", plan.QuerySelector("h4 strong")!.TextContent);
        Assert.Contains("Step number 899 of the plan.", plan.TextContent);
    }

    [Fact]
    public void An_address_in_the_plan_or_a_text_of_the_summary_is_a_link()
    {
        var whole = Samples.AtGate(description: "Follows DEM-TK-1.") with { Address = "DEM-TK-1", WritesPlan = "DEM-PL-1" };

        var detail = Open(new GateFeed(whole) { Plan = new("docs/salon/plans/DEM-PL-1-a.md", "After TK-1.", "abcdef0123456789") });

        var links = detail.FindAll(".approval-summary .work-link").Select(link => link.TextContent);
        Assert.Equal(["TK-1", "DEM-TK-1"], links);
    }

    [Fact]
    public void An_address_in_an_unsettled_findings_detail_is_a_link_at_a_tasks_gate_and_a_landing()
    {
        const string task = "20261125-0900-reviewed";
        var events = Samples.ToTheGate(task).ToList();
        events.InsertRange(events.FindIndex(e => e is StepFinished { StepId: "implement", Attempt: 3 }),
            [new ReportSent { StepId = "implement", Attempt = 3, Verdict = ReportVerdict.Done, Findings = [new(FindingKind.FollowUp, "More to do", "After TK-1.")] }]);
        var detail = Open(Samples.Build(task, [.. events]) with { Address = "DEM-TK-1" });
        var landing = Render<LandingWork>(p => p.Add(x => x.Repository, FakeFeed.Demo)
            .Add(x => x.Plan, new Address("DEM", Addresses.Plan, 1)).Add(x => x.Landing, new PlanLanding("b", "abcdef0123456789")));

        foreach (var findings in new[] { detail.Find(".approval-summary .findings"), landing.Find(".findings") })
        {
            findings.QuerySelector(".long-open")!.Click();
        }

        Assert.Equal("TK-1", detail.Find("[role=dialog] .work-link").TextContent);
        Assert.Equal("TK-1", landing.Find("[role=dialog] .work-link").TextContent);
    }

    [Fact]
    public void A_plan_that_cannot_be_read_says_so_and_leaves_the_rest_of_the_summary()
    {
        var summary = Open(PlanningAtGate()).Find(".approval-summary");

        Assert.Contains("The plan cannot be read", summary.TextContent);
        Assert.Contains("Fixed the test.", summary.TextContent);
        Assert.Contains("Correct and complete.", summary.TextContent);
    }

    [Fact]
    public void A_plan_open_at_its_gate_is_read_again_when_the_commit_to_approve_moves()
    {
        var feed = new GateFeed(PlanningAtGate()) { Plan = new("docs/salon/plans/DEM-PL-1-a.md", "As written.", "aaaaaaaa11111111") };
        var detail = Open(feed);

        feed.Plan = new(feed.Plan.Path, "With the reply.", "bbbbbbbb22222222");
        feed.Held = feed.Held with { WorkHead = feed.Plan.Commit };
        detail.Render(p => p.Add(x => x.Task, feed.Light));

        Assert.Contains("With the reply.", detail.Find(".plan-document").TextContent);
    }

    [Fact]
    public void A_decided_gate_shows_no_summary()
    {
        const string task = "20261125-0900-reviewed";
        var decided = Samples.Build(task, [.. Samples.ToTheGate(task), new GateDecided { StepId = "approve", Approved = true, By = "a person" }]);

        var detail = Open(decided);
        detail.Render(p => p.Add(x => x.Step, "approve"));

        Assert.Contains("Approved by a person", detail.Markup);
        Assert.Empty(detail.FindAll(".approval-summary"));
    }
}
