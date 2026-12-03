using Bunit;
using Microsoft.Extensions.DependencyInjection;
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

    private static IEnumerable<string?> Levels<T>(IRenderedComponent<T> shown) where T : Microsoft.AspNetCore.Components.IComponent =>
        shown.FindAll(".machine .meter").Select(m => m.GetAttribute("class")?.Replace("meter", "").Trim());

    private static IEnumerable<string?> Tips<T>(IRenderedComponent<T> shown) where T : Microsoft.AspNetCore.Components.IComponent =>
        shown.FindAll(".machine .meter").Select(m => m.GetAttribute("data-tip"));

    [Fact]
    public void An_idle_machine_shows_two_empty_bars_and_no_lists()
    {
        _machine.Machine = new(6144, 8, 0, 0, [], []);

        var block = Render<MachineBlock>();

        Assert.Equal("Machine", block.Find("section.machine").GetAttribute("aria-label"));
        Assert.Equal(["Memory", "Processors"], block.FindAll(".machine-label").Select(l => l.TextContent));
        Assert.Equal(["", ""], Levels(block));
        Assert.All(block.FindAll(".meter span"), s => Assert.Equal("width: 0%", s.GetAttribute("style")));
        Assert.Empty(block.FindAll("ul, ol, [role=alert]"));
    }

    [Fact]
    public void An_idle_machine_is_in_the_sidebar()
    {
        Services.AddSingleton<ITaskFeed>(new FakeFeed());
        _machine.Machine = new(6144, 8, 0, 0, [], []);

        var side = Render<Salon.UI.Layout.Sidebar>();

        Assert.Equal(2, side.FindAll(".machine .meter").Count);
    }

    [Theory]
    [InlineData(4095, 3, false, "", "")]
    [InlineData(4608, 5, false, "near", "")]
    [InlineData(4607, 6, false, "", "near")]
    [InlineData(6144, 8, false, "near", "near")]
    [InlineData(1024, 1, true, "over", "over")]
    [InlineData(6144, 8, true, "over", "over")]
    [InlineData(0, 0, true, "over", "over")]
    public void A_bar_is_amber_from_three_quarters_and_both_are_red_while_anything_waits(int memory, int cpus, bool waits, string memoryLevel, string processorLevel)
    {
        _machine.Machine = new(6144, 8, memory, cpus, [], waits ? [Entry("t-9", "check", 1, 1)] : []);

        var block = Render<MachineBlock>();

        Assert.Equal([memoryLevel, processorLevel], Levels(block));
    }

    [Fact]
    public void The_figures_are_each_bars_tip_and_its_label_for_a_screen_reader_and_not_on_its_face()
    {
        _machine.Machine = new(6144, 8, 4096, 4, [Entry("t-1", "check", 2048, 2), Entry("t-2", "build", 2048, 2)], []);

        var block = Render<MachineBlock>();

        Assert.Equal(["4096 of 6144 MB of memory held", "4 of 8 processors held"], Tips(block));
        Assert.All(block.FindAll(".meter"), m => Assert.Equal(("img", m.GetAttribute("data-tip")), (m.GetAttribute("role"), m.GetAttribute("aria-label"))));
        Assert.DoesNotContain("6144", block.Find("section.machine").TextContent);
    }

    [Fact]
    public void A_tip_says_how_many_wait()
    {
        _machine.Machine = new(6144, 1, 0, 1, [], [Entry("t-9", "check", 1, 1), Entry("t-8", "check", 1, 1)]);

        var block = Render<MachineBlock>();

        Assert.Equal(["0 of 6144 MB of memory held, 2 waiting", "1 of 1 processor held, 2 waiting"], Tips(block));
    }

    [Fact]
    public void An_unknown_total_leaves_the_bar_empty_and_the_tip_says_so()
    {
        _machine.Machine = new(0, 0, 2048, 1, [Entry("t-1", "check", 2048, 1)], [], "The budget cannot be understood.");

        var block = Render<MachineBlock>();

        Assert.Equal(["", ""], Levels(block));
        Assert.Equal(["2048 MB of memory held, budget unknown", "1 processor held, budget unknown"], Tips(block));
    }

    [Fact]
    public void The_collapsed_sidebar_keeps_the_two_bars_with_their_colours_and_tips_and_no_lists()
    {
        Services.AddSingleton<ITaskFeed>(new FakeFeed());
        _machine.Machine = new(6144, 8, 6144, 2, [Entry("t-1", "check", 6144, 2)], [Entry("t-9", "check", 1, 1)], "Something is wrong.");
        var side = Render<Salon.UI.Layout.Sidebar>();

        side.Find(".side-toggle").Click();

        Assert.Single(side.FindAll(".side.collapsed .machine.thin"));
        Assert.Equal(["over", "over"], Levels(side));
        Assert.Equal(["6144 of 6144 MB of memory held, 1 waiting", "2 of 8 processors held, 1 waiting"], Tips(side));
        Assert.Empty(side.FindAll(".machine ul, .machine ol, .machine h2, .machine h3, .machine p, .machine-label"));

        side.Find(".side-toggle").Click();
        Assert.Single(side.FindAll(".machine-claims li"));
    }

    [Fact]
    public void With_no_feed_the_sidebar_shows_no_machine()
    {
        using var context = new BunitContext();
        context.JSInterop.Mode = JSRuntimeMode.Loose;
        context.Services.AddSingleton<ITaskFeed>(new FakeFeed());

        var side = context.Render<Salon.UI.Layout.Sidebar>();

        Assert.Empty(side.FindAll(".machine"));
    }

    [Fact]
    public void It_lists_holders_and_waiters_in_order_with_text()
    {
        _machine.Machine = new(6144, 8, 2048, 2, [Entry("t-1", "check", 2048, 2, address: "SAL-TK-1", name: "First")],
            [Entry("t-9", "check", 4096, 4, address: "SAL-TK-9"), Entry("t-8", "test", 512, 1), Entry("t-7", "x", 1, 1), Entry("t-6", "y", 1, 1)]);

        var block = Render<MachineBlock>();

        var holder = Assert.Single(block.FindAll(".machine-claims li"));
        Assert.Contains("SAL-TK-1", holder.TextContent);
        Assert.Contains("First", holder.TextContent);
        Assert.Contains("check", holder.TextContent);
        Assert.Contains("2048 MB, 2 processors", holder.TextContent);
        Assert.Contains("since", holder.TextContent);
        var waiters = block.FindAll(".machine-waiters li");
        Assert.StartsWith("1st: SAL-TK-9 check", waiters[0].TextContent);
        Assert.StartsWith("2nd: t-8 test", waiters[1].TextContent);
        Assert.StartsWith("3rd:", waiters[2].TextContent);
        Assert.StartsWith("4th:", waiters[3].TextContent);
        Assert.Contains("4096 MB, 4 processors", waiters[0].TextContent);
    }

    [Fact]
    public void A_holder_whose_command_was_read_shows_what_it_holds_of_its_claim_with_a_tip()
    {
        _machine.Machine = new(6144, 8, 3072, 3,
            [Entry("t-1", "check", 2048, 2) with { HoldsMb = 700 }, Entry("t-2", "build", 1024, 1)], []);

        var block = Render<MachineBlock>();

        var sizes = block.FindAll(".machine-claims .machine-size");
        Assert.Equal("700 of 2048 MB, 2 processors", sizes[0].TextContent);
        Assert.Equal("Held now, of the claim", sizes[0].GetAttribute("data-tip"));
        Assert.Equal("1024 MB, 1 processor", sizes[1].TextContent);
        Assert.Null(sizes[1].GetAttribute("data-tip"));
    }

    [Fact]
    public void A_known_task_links_to_its_page_and_an_unknown_one_does_not()
    {
        _machine.Machine = new(6144, 8, 0, 0, [], [Entry("t-9", "check", 1, 1, address: "SAL-TK-9"), Entry("t-8", "check", 1, 1, repository: null)]);

        var block = Render<MachineBlock>();

        var link = Assert.Single(block.FindAll(".machine-waiters a"));
        Assert.Equal("r/demo/tasks/t-9", link.GetAttribute("href"));
        Assert.Equal("SAL-TK-9", link.TextContent);
    }

    [Fact]
    public void A_problem_is_shown_as_an_alert()
    {
        _machine.Machine = new(0, 0, 0, 0, [], [], "The resource queue at x/resource-queue.json cannot be understood.");

        var block = Render<MachineBlock>();

        Assert.Contains("resource-queue.json", block.Find("[role=alert]").TextContent);
    }

    [Fact]
    public void It_follows_the_feed_and_stops_listening_when_disposed()
    {
        var block = Render<MachineBlock>();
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
