using System.Text.Json;
using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using Salon.UI.Layout;

namespace Salon.UI.Tests;

public class TipTests : BunitContext
{
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("  \n")]
    public void No_words_make_no_tip_and_put_nothing_on_the_element(string? words)
    {
        Tip? tip = words;

        Assert.Null(tip);
        Assert.Null(Tip.On(tip));
    }

    [Fact]
    public void Plain_words_are_one_attribute_holding_them_as_written()
    {
        var attributes = Tip.On("Send \"it\" <now>")!;

        var only = Assert.Single(attributes);
        Assert.Equal(("data-tip", "Send \"it\" <now>"), (only.Key, (string)only.Value));
    }

    [Fact]
    public void A_title_with_rows_arrives_as_written_whatever_its_names_and_values_hold()
    {
        TipRow[] rows =
        [
            new("\"quoted\"", "two\nlines"),
            new("a: b. c, d; e|f", "[\"x\",\"y\"]"),
            new("<b>", "</div><img src=x onerror=alert(1)> & 'so' \\"),
        ];

        var cut = Rendered("div", Tip.Titled("A <title>", rows));

        var element = cut.Find("div");
        Assert.Equal("A <title>", element.GetAttribute("data-tip"));
        var arrived = JsonSerializer.Deserialize<string[][]>(element.GetAttribute("data-tip-rows")!)!;
        Assert.Equal(rows, arrived.Select(pair => new TipRow(pair[0], pair[1])));
        Assert.Empty(element.Children);
    }

    [Fact]
    public void Six_rows_are_the_most_a_tip_can_be_made_with()
    {
        static TipRow[] Rows(int count) => [.. Enumerable.Range(1, count).Select(n => new TipRow($"n{n}", $"v{n}"))];

        Assert.Equal(6, Tip.Titled("t", Rows(6)).Rows.Count);
        Assert.Throws<ArgumentOutOfRangeException>(() => Tip.Titled("t", Rows(7)));
    }

    [Fact]
    public void Rows_cannot_be_changed_once_the_tip_is_made()
    {
        TipRow[] rows = [new("a", "1")];
        var tip = Tip.Titled("t", rows);

        rows[0] = new("b", "2");

        Assert.Equal(new TipRow("a", "1"), Assert.Single(tip.Rows));
    }

    [Fact]
    public void A_tip_is_spoken_with_a_break_after_the_title_and_each_row()
    {
        Assert.Equal("Usage", ((Tip?)"Usage")!.Spoken);
        Assert.Equal("Usage. Spent: 3. Left: 4", Tip.Titled("Usage", new("Spent", "3"), new("Left", "4")).Spoken);
    }

    [Theory]
    [InlineData("button")]
    [InlineData("circle")]
    public void The_helper_puts_the_tip_beside_other_attributes_on_html_and_svg_elements(string name)
    {
        var cut = Rendered(name, Tip.Titled("t", new TipRow("a", "1")));

        var element = cut.Find(name);
        Assert.Equal("kept", element.GetAttribute("class"));
        Assert.Equal("also", element.GetAttribute("data-other"));
        Assert.Equal("t", element.GetAttribute("data-tip"));
        Assert.True(element.HasAttribute("data-tip-rows"));
    }

    private IRenderedComponent<IComponent> Rendered(string name, Tip? tip) => Render(builder =>
    {
        builder.OpenElement(0, name);
        builder.AddAttribute(1, "class", "kept");
        builder.AddMultipleAttributes(2, new Dictionary<string, object> { ["data-other"] = "also" });
        builder.AddMultipleAttributes(3, Tip.On(tip));
        builder.CloseElement();
    });
}

public class TooltipComponentTests : BunitContext
{
    private readonly FakeFeed _feed = new();

    public TooltipComponentTests()
    {
        Services.AddSingleton<ITaskFeed>(_feed);
        Services.AddSingleton(new WorldSession());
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
        Assert.Equal("Hide sidebar", toggle.GetAttribute("data-tip"));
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

public class NoHandWrittenTipTests
{
    [Fact]
    public void Only_the_helper_names_the_attribute_a_tip_is_carried_in()
    {
        var files = Source.Files(".razor", ".cs").ToList();

        Assert.Contains(files, f => Path.GetExtension(f) == ".razor");
        var byHand = files
            .Where(f => Path.GetRelativePath(Source.UI, f) != "Tip.cs")
            .Where(f => File.ReadAllText(f).Contains("data-tip", StringComparison.OrdinalIgnoreCase))
            .Select(f => Path.GetRelativePath(Source.UI, f))
            .ToList();

        Assert.Empty(byHand);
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
