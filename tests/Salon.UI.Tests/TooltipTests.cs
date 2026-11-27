using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using Salon.UI.Layout;

namespace Salon.UI.Tests;

public class TooltipServiceTests
{
    [Fact]
    public void Nothing_is_held_at_first()
    {
        var tips = new TooltipService();

        Assert.Null(tips.TargetId);
        Assert.Null(tips.Text);
        Assert.False(tips.Showing);
    }

    [Fact]
    public void A_tip_is_set_for_an_element_by_its_id_and_cleared()
    {
        var tips = new TooltipService();
        var raised = 0;
        tips.Changed += () => raised++;

        tips.Show("send", "Send it");

        Assert.Equal(("send", "Send it", true), (tips.TargetId, tips.Text, tips.Showing));
        Assert.Equal(1, raised);

        tips.Hide();

        Assert.Equal((null, null, false), (tips.TargetId, tips.Text, tips.Showing));
        Assert.Equal(2, raised);
    }

    [Fact]
    public void Only_one_tip_is_held_and_a_second_replaces_the_first()
    {
        var tips = new TooltipService();

        tips.Show("a", "first");
        tips.Show("b", "second");

        Assert.Equal(("b", "second"), (tips.TargetId, tips.Text));
    }

    [Fact]
    public void Giving_the_same_tip_again_or_clearing_nothing_raises_nothing()
    {
        var tips = new TooltipService();
        var raised = 0;
        tips.Changed += () => raised++;

        tips.Hide();
        tips.Show("a", "first");
        tips.Show("a", "first");

        Assert.Equal(1, raised);
    }

    [Fact]
    public void An_empty_text_clears_the_tip()
    {
        var tips = new TooltipService();
        tips.Show("a", "first");

        tips.Show("a", "");

        Assert.False(tips.Showing);
    }
}

public class TooltipComponentTests : BunitContext
{
    private readonly FakeFeed _feed = new();

    public TooltipComponentTests()
    {
        Services.AddSingleton<ITaskFeed>(_feed);
        Services.AddSingleton(new WorldSession());
        Services.AddSingleton(new TooltipService());
    }

    [Fact]
    public void The_component_is_one_hidden_element_with_the_role_of_a_tooltip()
    {
        JSInterop.Mode = JSRuntimeMode.Loose;

        var cut = Render<Tooltip>();

        var tip = Assert.Single(cut.FindAll("[role=tooltip]"));
        Assert.True(tip.HasAttribute("hidden"));
        Assert.Equal("salon-tooltip", tip.Id);
    }

    [Fact]
    public async Task Its_script_is_started_with_the_element_and_stopped_when_it_goes()
    {
        var module = JSInterop.SetupModule("./_content/Salon.UI/tooltip.js");
        module.Mode = JSRuntimeMode.Loose;
        var cut = Render<Tooltip>();

        cut.WaitForAssertion(() => Assert.Single(module.Invocations["start"]));
        Assert.IsType<ElementReference>(Assert.Single(module.Invocations["start"][0].Arguments));

        await DisposeComponentsAsync();

        Assert.Single(module.Invocations["stop"]);
    }

    [Fact]
    public void A_tip_the_service_holds_is_passed_to_the_script_and_clearing_it_hides_it()
    {
        var module = JSInterop.SetupModule("./_content/Salon.UI/tooltip.js");
        module.Mode = JSRuntimeMode.Loose;
        var tips = Services.GetRequiredService<TooltipService>();
        var cut = Render<Tooltip>();
        cut.WaitForAssertion(() => Assert.Single(module.Invocations["start"]));

        tips.Show("send", "Send it");

        cut.WaitForAssertion(() => Assert.Equal(["send", "Send it"], module.Invocations["show"][0].Arguments));

        tips.Hide();

        cut.WaitForAssertion(() => Assert.Single(module.Invocations["hide"]));
    }

    [Fact]
    public void The_layout_has_the_tooltip_once_outside_the_header_and_starts_the_script()
    {
        var module = JSInterop.SetupModule("./_content/Salon.UI/tooltip.js");
        module.Mode = JSRuntimeMode.Loose;
        JSInterop.Mode = JSRuntimeMode.Loose;

        var layout = Render<MainLayout>(parameters => parameters.Add(p => p.Body, (RenderFragment)(builder => builder.AddContent(0, "page"))));

        Assert.Single(layout.FindAll("[role=tooltip]"));
        Assert.Empty(layout.FindAll("header [role=tooltip]"));
        layout.WaitForAssertion(() => Assert.Single(module.Invocations["start"]));
    }

    [Fact]
    public void A_call_site_gives_its_hint_as_data_and_not_as_a_title()
    {
        JSInterop.Mode = JSRuntimeMode.Loose;

        var side = Render<Sidebar>();

        var toggle = side.Find(".side-toggle");
        Assert.Equal("Hide the sidebar", toggle.GetAttribute("data-tip"));
        Assert.False(toggle.HasAttribute("title"));
        Assert.Empty(side.FindAll("[title]"));
    }

    [Fact]
    public void A_control_whose_label_says_the_same_keeps_it_once_in_the_markup()
    {
        JSInterop.Mode = JSRuntimeMode.Loose;

        var layout = Render<MainLayout>(parameters => parameters.Add(p => p.Body, (RenderFragment)(builder => builder.AddContent(0, "page"))));

        var send = layout.Find("button.bar-send");
        Assert.Equal(send.GetAttribute("aria-label"), send.GetAttribute("data-tip"));
        Assert.False(send.HasAttribute("aria-describedby"));
    }
}

public class NoNativeTitleTests
{
    [Fact]
    public void No_razor_file_keeps_a_title_hint()
    {
        var files = Source.Files(".razor").ToList();

        Assert.NotEmpty(files);
        var kept = files
            .Where(f => System.Text.RegularExpressions.Regex.IsMatch(File.ReadAllText(f), @"\stitle="""))
            .Select(f => Path.GetRelativePath(Source.UI, f))
            .ToList();

        Assert.Empty(kept);
    }

    [Fact]
    public void The_script_and_the_styles_exist_for_the_tooltip()
    {
        Assert.Contains("export function start", Sources.Wwwroot("tooltip.js"));
        Assert.Contains(".tooltip", Sources.Wwwroot("salon.css"));
    }
}
