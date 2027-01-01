using Bunit;
using Microsoft.Extensions.DependencyInjection;
using Salon.Core;
using Salon.UI.Components;

namespace Salon.UI.Tests;

public class MachineBlockTests : BunitContext
{
    private readonly FakeMachine _machine = new();

    public MachineBlockTests()
    {
        Services.AddSingleton<IMachineFeed>(_machine);
        JSInterop.Mode = JSRuntimeMode.Loose;
    }

    private static readonly DateTimeOffset Since = new(2026, 11, 29, 10, 0, 0, TimeSpan.Zero);

    private static MachineEntry Entry(string id, string step, int memory, int cpus, string? repository = "demo", string? address = null, string? name = null) =>
        new(id, step, memory, cpus, Since, repository, address, name);

    /// <summary>Each bar's segments and mark, as their class and style. The stylesheet draws them only inside <c>.machine-bar</c>.</summary>
    private static IEnumerable<string> Bars<T>(IRenderedComponent<T> shown) where T : Microsoft.AspNetCore.Components.IComponent =>
        shown.FindAll(".machine .machine-bar").Select(m => string.Join("; ", m.QuerySelectorAll("i").Select(i => $"{i.ClassName} {i.GetAttribute("style")}")));

    private IRenderedComponent<MachineBlock> Opened()
    {
        var block = Render<MachineBlock>();
        block.Find(".machine-toggle").Click();
        return block;
    }

    private static IEnumerable<string?> Tips<T>(IRenderedComponent<T> shown) where T : Microsoft.AspNetCore.Components.IComponent =>
        shown.FindAll(".machine .meter").Select(m => m.GetAttribute("aria-label"));

    private static IEnumerable<(string Name, string Value)> Rows(AngleSharp.Dom.IElement element) =>
        System.Text.Json.JsonSerializer.Deserialize<string[][]>(element.GetAttribute("data-tip-rows") ?? "[]")!.Select(r => (r[0], r[1]));

    [Fact]
    public void An_idle_machine_shows_two_empty_bars_and_no_lists()
    {
        _machine.Machine = new(6144, 8, 0, 0, [], []);

        var block = Render<MachineBlock>();

        Assert.Equal(["Memory", "Processors"], block.FindAll(".machine-label").Select(l => l.TextContent));
        Assert.Equal(["salon width: 0%", "salon width: 0%"], Bars(block));
        Assert.Empty(block.FindAll("ul, ol, [role=alert], .machine-waiting, .machine-flag"));
        // A screen reader names the landmark by its aria-label.
        Assert.NotEmpty(block.Find("section.machine").GetAttribute("aria-label") ?? "");

        block.Find(".machine-toggle").Click();

        Assert.Contains("Idle", block.Find(".machine-panel").TextContent);
    }

    [Fact]
    public void The_header_draws_the_machine_and_the_left_bar_draws_none_open_or_collapsed()
    {
        Services.AddSingleton<ITaskFeed>(new FakeFeed());
        Services.AddSingleton(new WorldSession());
        _machine.Machine = new(6144, 8, 0, 0, [], []);

        var layout = Render<Salon.UI.Layout.MainLayout>();

        Assert.Single(layout.FindAll("header.top .machine"));
        Assert.Empty(layout.FindAll("aside.side .meter"));
        layout.Find(".side-toggle").Click();
        Assert.Empty(layout.FindAll("aside.side .meter"));
    }

    [Theory]
    [InlineData(Salon.Core.Lack.MachineMemory, 0, "memory free on the machine")]
    [InlineData(Salon.Core.Lack.BudgetMemory, 0, "memory budget")]
    [InlineData(Salon.Core.Lack.Processors, 1, "processors")]
    public void The_meter_of_what_holds_the_line_is_marked_with_a_tip_while_anything_waits(Salon.Core.Lack lack, int marked, string said)
    {
        _machine.Machine = new(8192, 8, 4096, 2, [], [Entry("t-1", "check", 1024, 1)]) { Lacks = lack };

        var block = Render<MachineBlock>();

        var meters = block.FindAll(".machine-meter");
        Assert.Equal(marked, meters.ToList().FindIndex(m => m.ClassList.Contains("holds-line")));
        Assert.Single(block.FindAll(".machine-meter.holds-line"));
        Assert.Contains(("Holding the line", said), Rows(meters[marked].QuerySelector(".meter")!));
    }

    [Fact]
    public void No_meter_is_marked_where_nothing_waits()
    {
        _machine.Machine = new(8192, 8, 4096, 2, [], []) { Lacks = Salon.Core.Lack.Processors };

        Assert.Empty(Render<MachineBlock>().FindAll(".holds-line"));
    }

    [Fact]
    public void A_branch_check_reads_Branch_check_where_a_task_gives_its_step()
    {
        _machine.Machine = new(8192, 8, 0, 0, [], [new("SAL-PL-3", "branch check", 512, 1, Since, BranchCheck: true), Entry("t-1", "check", 512, 1)]);

        var block = Opened();

        Assert.Equal(["Branch check", "check"], block.FindAll(".machine-waiters .machine-step").Select(s => s.TextContent));
        // Its plan is not known, so there is nothing to press.
        Assert.Empty(block.FindAll(".machine-waiters .machine-entry")[0].QuerySelectorAll("a, button"));
        Assert.Contains(("Step", "Branch check"), Rows(block.FindAll(".machine-waiters .machine-entry")[0]));
    }

    [Fact]
    public void The_branch_check_of_a_tasks_merge_links_to_the_task()
    {
        _machine.Machine = new(8192, 8, 512, 1, [new("20261129-0001-one", "branch check", 512, 1, Since, "demo", "SAL-TK-1", "First", BranchCheck: true)], []);

        var link = Assert.Single(Opened().FindAll(".machine-entry a"));

        Assert.Equal(("r/demo/tasks/20261129-0001-one", "SAL-TK-1"), (link.GetAttribute("href"), link.TextContent));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void A_branch_checks_plan_address_opens_the_plan_and_closes_the_panel(bool holds)
    {
        var address = new Address("SAL", "PL", 3);
        var plan = new PlanView { Address = address, Title = "A plan" };
        var world = new ChattyFeed { World = WorldView.Of([new("demo")], [], [new RepositoryPlan("demo", plan)]) };
        var session = new WorldSession();
        session.Show(world.World);
        Services.AddSingleton<ITaskFeed>(new ArchiveFeed());
        Services.AddSingleton<IWorldFeed>(world);
        Services.AddSingleton(session);
        MachineEntry[] entries = [new("SAL-PL-3", "branch check", 512, 1, Since, "demo", BranchCheck: true)];
        _machine.Machine = holds ? new(8192, 8, 512, 1, entries, []) : new(8192, 8, 0, 0, [], entries);
        var block = Opened();

        var link = block.Find(".machine-entry button.work-link");
        Assert.Equal("SAL-PL-3", link.TextContent);
        link.Click();

        Assert.Equal((WorldView.PlanNodeId("demo", address), true), (session.Selected, session.ColumnOpen));
        Assert.Empty(block.FindAll(".machine-panel"));
    }

    [Fact]
    public void A_bar_shows_salons_hold_and_the_rest_of_the_machine_with_a_mark_where_the_budget_ends()
    {
        _machine.Machine = new(8192, 8, 4096, 2, [], []) { MemoryLoad = new(16384, 6144, 4096), CpuLoad = new(16, 5, 3.5) };

        var block = Render<MachineBlock>();

        Assert.Equal(
            ["salon width: 25%; other width: 25%; budget-mark left: 50%", "salon width: 12.5%; other width: 21.9%; budget-mark left: 50%"],
            Bars(block));
        Assert.Equal(
            ["4096 of 8192 MB of memory reserved; other use 4096 MB; machine 16384 MB", "2 of 8 processors reserved; other use 3.5; machine 16"],
            Tips(block));
    }

    /// <summary>The panel's rows: each resource's name, then its texts in the order they are read.</summary>
    private static string[][] Figures(IRenderedComponent<MachineBlock> block) =>
        [.. block.FindAll(".machine-use dt").Zip(block.FindAll(".machine-use dd"), (name, value) =>
            (string[])[name.TextContent, .. value.QuerySelectorAll("*").Where(e => e.ChildElementCount == 0).Select(e => e.TextContent)])];

    [Fact]
    public void The_open_panel_gives_the_whole_machines_measured_use_and_apart_from_it_what_is_reserved_and_follows_the_feed()
    {
        // The budget is half the machine, and what is reserved is not what salon's commands use.
        _machine.Machine = new(8192, 8, 4096, 2, [], []) { MemoryLoad = new(32768, 11776, 8192), CpuLoad = new(16, 6.7, 3.5) };

        var block = Opened();

        Assert.Equal(
            [
                ["Memory", "11.5 of 32 GB, 36%", "Salon 3.5 GB", "Other 8 GB", "4 of 8 GB reserved"],
                ["Processors", "6.7 of 16 processors, 42%", "Salon 3.2", "Other 3.5", "2 of 8 processors reserved"],
            ],
            Figures(block));
        // The stylesheet colours whose the use is by these classes.
        Assert.Equal(["salon", "other", "salon", "other"], block.FindAll(".machine-split span").Select(s => s.ClassName));

        _machine.Machine = new(8192, 8, 0, 0, [], []) { MemoryLoad = new(32768, 8192, 8192), CpuLoad = new(16, 0, 0) };
        _machine.Raise();

        block.WaitForAssertion(() => Assert.Equal(
            [
                ["Memory", "8 of 32 GB, 25%", "Salon 0 GB", "Other 8 GB", "0 of 8 GB reserved"],
                ["Processors", "0 of 16 processors, 0%", "Salon 0", "Other 0", "0 of 8 processors reserved"],
            ],
            Figures(block)));
    }

    [Fact]
    public void A_load_that_was_not_read_gives_no_use_and_an_unknown_budget_no_limit()
    {
        _machine.Machine = new(0, 8, 2048, 1, [], []) { MemoryLoad = new(16384, 8192, 4096) };
        var block = Opened();

        Assert.Equal(
            [
                ["Memory", "8 of 16 GB, 50%", "Salon 4 GB", "Other 4 GB", "2 GB reserved"],
                ["Processors", "1 of 8 processors reserved"],
            ],
            Figures(block));

        _machine.Machine = new(8192, 0, 4096, 1, [], []) { CpuLoad = new(16, 4, 1) };
        _machine.Raise();

        block.WaitForAssertion(() => Assert.Equal(
            [
                ["Memory", "4 of 8 GB reserved"],
                ["Processors", "4 of 16 processors, 25%", "Salon 3", "Other 1", "1 processor reserved"],
            ],
            Figures(block)));
    }

    [Fact]
    public void The_two_segments_never_pass_the_whole_machine_and_a_budget_as_large_as_it_has_no_mark()
    {
        _machine.Machine = new(1000, 8, 600, 8, [], []) { MemoryLoad = new(1000, 1000, 900), CpuLoad = new(8, 2, 2) };

        var block = Render<MachineBlock>();

        Assert.Equal(["salon width: 60%; other width: 40%", "salon width: 100%; other width: 0%"], Bars(block));
    }

    [Fact]
    public void With_the_panel_closed_a_count_says_that_something_waits()
    {
        _machine.Machine = new(6144, 8, 0, 0, [], [Entry("t-9", "check", 1, 1), Entry("t-8", "check", 1, 1)]);

        var block = Render<MachineBlock>();

        Assert.Equal("2 waiting", block.Find(".machine-toggle .machine-waiting").TextContent);
    }

    [Theory]
    [InlineData("button")]
    [InlineData("outside")]
    [InlineData("escape")]
    public void The_open_panel_closes_on_its_button_a_press_outside_it_and_Escape(string by)
    {
        _machine.Machine = new(6144, 8, 1, 1, [Entry("t-1", "check", 1, 1)], []);
        var block = Opened();

        switch (by)
        {
            case "button":
                block.Find(".machine-toggle").Click();
                break;
            case "outside":
                block.Find(".machine-backdrop").Click();
                break;
            default:
                block.Find(".machine-panel").KeyDown("Escape");
                break;
        }

        Assert.Empty(block.FindAll(".machine-panel, .machine-backdrop"));
    }

    [Fact]
    public void An_open_panel_closes_when_its_lists_empty_and_opens_again_as_idle()
    {
        MachineView Idle(int load) => new(6144, 8, 0, 0, [], []) { CpuLoad = new(8, load, load) };
        _machine.Machine = new(6144, 8, 1, 1, [Entry("t-1", "check", 1, 1)], []);
        var block = Opened();

        _machine.Machine = Idle(1);
        _machine.Raise();

        block.WaitForAssertion(() => Assert.Empty(block.FindAll(".machine-panel")));

        block.Find(".machine-toggle").Click();
        // A panel opened on an idle machine stays through the changes of its load.
        _machine.Machine = Idle(2);
        _machine.Raise();

        Assert.Contains("Idle", block.Find(".machine-panel").TextContent);
    }

    [Fact]
    public void A_click_opens_active_and_waiting_and_another_closes_them()
    {
        _machine.Machine = new(6144, 8, 1, 1, [Entry("t-1", "check", 1, 1)], [Entry("t-9", "check", 1, 1)]);
        var block = Render<MachineBlock>();
        Assert.Equal("false", block.Find(".machine-toggle").GetAttribute("aria-expanded"));
        Assert.Empty(block.FindAll(".machine-panel, ul, ol"));

        block.Find(".machine-toggle").Click();

        Assert.Equal("true", block.Find(".machine-toggle").GetAttribute("aria-expanded"));
        Assert.Single(block.FindAll(".machine-claims"));
        Assert.Single(block.FindAll(".machine-waiters"));

        block.Find(".machine-toggle").Click();

        Assert.Empty(block.FindAll(".machine-panel, ul, ol"));
    }

    [Fact]
    public void The_figures_are_each_bars_tip_and_its_label_for_a_screen_reader_and_not_on_its_face()
    {
        _machine.Machine = new(6144, 8, 4096, 4, [Entry("t-1", "check", 2048, 2), Entry("t-2", "build", 2048, 2)], []);

        var block = Render<MachineBlock>();

        Assert.Equal(["4096 of 6144 MB of memory reserved", "4 of 8 processors reserved"], Tips(block));
        Assert.All(block.FindAll(".meter"), m => Assert.Equal("img", m.GetAttribute("role")));
        Assert.Equal([("Reserved", "4,096 MB"), ("Limit", "6,144 MB"), ("Left", "2,048 MB")], Rows(block.FindAll(".meter")[0]));
        Assert.Equal([("Reserved", "4"), ("Limit", "8"), ("Left", "4")], Rows(block.FindAll(".meter")[1]));
        Assert.DoesNotContain("6144", block.Find("section.machine").TextContent);
    }

    [Fact]
    public void An_unknown_budget_has_a_reserved_row_and_no_limit_or_left_and_a_known_load_adds_two_rows()
    {
        _machine.Machine = new(0, 8, 2048, 1, [], []) { MemoryLoad = new(16384, 6144, 4096) };

        var meters = Render<MachineBlock>().FindAll(".meter");

        Assert.Equal([("Reserved", "2,048 MB"), ("Other use", "4096 MB"), ("Machine", "16384 MB")], Rows(meters[0]));
        Assert.Equal([("Reserved", "1"), ("Limit", "8"), ("Left", "7")], Rows(meters[1]));
    }

    [Fact]
    public void A_claim_has_a_titled_tip_with_its_task_step_command_memory_processors_and_since_and_a_waiter_has_no_command()
    {
        var command = "dotnet test -m:6 --filter \"Tier!=slow\"\n  --no-build";
        _machine.Machine = new(6144, 8, 2048, 2,
            [Entry("t-1", "check", 2048, 2, address: "SAL-TK-1", name: "First") with { Command = command, HoldsMb = 700 }],
            [Entry("t-9", "build", 0, 0) with { Command = "dotnet build" }]);

        var block = Opened();

        var claim = block.Find(".machine-claims li");
        Assert.Equal("SAL-TK-1", claim.GetAttribute("data-tip"));
        Assert.Equal(
            [("Task", "First"), ("Step", "check"), ("Command", command), ("Memory", "700 of 2,048 MB held"), ("Processors", "2"), ("Since", Since.ToLocalTime().ToString("yyyy-MM-dd HH:mm", System.Globalization.CultureInfo.InvariantCulture))],
            Rows(claim));
        var waiter = block.Find(".machine-waiters li");
        Assert.Equal("t-9", waiter.GetAttribute("data-tip"));
        Assert.Equal(["Step", "Since"], Rows(waiter).Select(r => r.Name));
    }

    [Fact]
    public void An_unknown_total_leaves_the_bar_empty_and_the_tip_says_so()
    {
        _machine.Machine = new(0, 0, 2048, 1, [Entry("t-1", "check", 2048, 1)], [], "The budget cannot be understood.");

        var block = Render<MachineBlock>();

        Assert.Equal(["salon width: 0%", "salon width: 0%"], Bars(block));
        Assert.Equal(["2048 MB of memory reserved, budget unknown", "1 processor reserved, budget unknown"], Tips(block));
    }

    [Fact]
    public void With_no_feed_nothing_is_drawn()
    {
        using var context = new BunitContext();
        context.JSInterop.Mode = JSRuntimeMode.Loose;

        var block = context.Render<MachineBlock>();

        Assert.Empty(block.Markup.Trim());
    }

    [Fact]
    public void It_lists_holders_and_waiters_in_order_with_their_parts()
    {
        _machine.Machine = new(6144, 8, 2048, 2, [Entry("t-1", "check", 2048, 2, address: "SAL-TK-1", name: "First")],
            [Entry("t-9", "check", 4096, 4, address: "SAL-TK-9"), Entry("t-8", "test", 512, 1), Entry("t-7", "x", 1, 1), Entry("t-6", "y", 1, 1)]);

        var block = Opened();

        var holder = Assert.Single(block.FindAll(".machine-claims li"));
        Assert.Equal("SAL-TK-1", holder.QuerySelector(".machine-line > :first-child")!.TextContent);
        Assert.Equal("First", holder.QuerySelector(".machine-name")!.TextContent);
        Assert.Equal("check", holder.QuerySelector(".machine-step")!.TextContent);
        Assert.Equal("2048 MB, 2 processors", holder.QuerySelector(".machine-size")!.TextContent);
        Assert.StartsWith("since ", holder.QuerySelector(".machine-since")!.TextContent);
        var waiters = block.FindAll(".machine-waiters li");
        Assert.Equal(["SAL-TK-9", "t-8", "t-7", "t-6"], waiters.Select(w => w.QuerySelector(".machine-line > :first-child")!.TextContent));
        Assert.Equal(["1st", "2nd", "3rd", "4th"], waiters.Select(w => w.QuerySelector(".machine-place")!.TextContent));
        Assert.Equal("4096 MB, 4 processors", waiters[0].QuerySelector(".machine-size")!.TextContent);
    }

    [Fact]
    public void A_holder_whose_command_was_read_shows_what_it_holds_of_its_claim()
    {
        _machine.Machine = new(6144, 8, 3072, 3,
            [Entry("t-1", "check", 2048, 2) with { HoldsMb = 700 }, Entry("t-2", "build", 1024, 1)], []);

        var block = Opened();

        var sizes = block.FindAll(".machine-claims .machine-size");
        Assert.Equal("700 of 2048 MB, 2 processors", sizes[0].TextContent);
        Assert.Equal("1024 MB, 1 processor", sizes[1].TextContent);
    }

    [Fact]
    public void A_running_claim_shows_its_command_in_its_row_and_whole_in_the_tip_and_a_waiter_or_one_without_shows_none()
    {
        var command = "dotnet test -m:6 --filter \"Tier!=slow\"\n  --no-build";
        _machine.Machine = new(6144, 8, 2, 2,
            [Entry("t-1", "check", 1, 1) with { Command = command }, Entry("t-2", "build", 1, 1)],
            [Entry("t-9", "check", 1, 1) with { Command = "dotnet build" }]);

        var block = Opened();

        var shown = Assert.Single(block.FindAll(".machine-command"));
        Assert.Same(shown.ParentElement, block.FindAll(".machine-claims li")[0]);
        Assert.Equal(command, shown.TextContent);
        Assert.Equal(command, Rows(shown.ParentElement!).Single(r => r.Name == "Command").Value);
        Assert.DoesNotContain("Command", Rows(block.FindAll(".machine-claims li")[1]).Select(r => r.Name));
        Assert.DoesNotContain("Command", Rows(block.Find(".machine-waiters li")).Select(r => r.Name));
    }

    [Fact]
    public void A_changed_command_is_a_changed_view()
    {
        MachineView With(string? command) => new(6144, 8, 1, 1, [Entry("t-1", "check", 1, 1) with { Command = command }], []);

        Assert.True(With("a").SameAs(With("a")));
        Assert.False(With("a").SameAs(With("b")));
        Assert.False(With("a").SameAs(With(null)));
    }

    [Fact]
    public void A_known_task_links_to_its_page_closing_the_panel_and_an_unknown_one_does_not()
    {
        _machine.Machine = new(6144, 8, 0, 0, [], [Entry("t-9", "check", 1, 1, address: "SAL-TK-9"), Entry("t-8", "check", 1, 1, repository: null)]);

        var block = Opened();

        var link = Assert.Single(block.FindAll(".machine-waiters a"));
        Assert.Equal("r/demo/tasks/t-9", link.GetAttribute("href"));
        Assert.Equal("SAL-TK-9", link.TextContent);

        link.Click();

        Assert.Empty(block.FindAll(".machine-panel"));
    }

    [Fact]
    public void A_problem_is_flagged_and_announced_with_the_panel_closed_and_read_whole_in_it()
    {
        const string problem = "The resource queue at x/resource-queue.json cannot be understood.";
        _machine.Machine = new(0, 0, 0, 0, [], [], problem);

        var block = Render<MachineBlock>();

        Assert.Equal(problem, block.Find(".machine-toggle .machine-flag").GetAttribute("data-tip"));
        Assert.Equal(problem, block.Find("[role=alert]").TextContent);

        block.Find(".machine-toggle").Click();

        Assert.Equal(problem, block.Find(".machine-panel .problem").TextContent);
    }

    [Fact]
    public void It_follows_the_feed_and_stops_listening_when_disposed()
    {
        var block = Opened();
        Assert.Equal(1, _machine.Listeners);

        _machine.Machine = new(100, 1, 0, 0, [], [Entry("t-1", "check", 1, 1)]);
        _machine.Raise();
        block.WaitForAssertion(() => Assert.Single(block.FindAll(".machine-waiters li")));

        block.Instance.Dispose();
        Assert.Equal(0, _machine.Listeners);
    }

    private sealed class FakeMachine : IMachineFeed
    {
        private Action? _changed;

        public MachineView Machine { get; set; } = MachineView.Empty;

        public int Listeners => _changed?.GetInvocationList().Length ?? 0;

        public event Action? Changed
        {
            add => _changed += value;
            remove => _changed -= value;
        }

        public void Raise() => _changed?.Invoke();
    }
}
