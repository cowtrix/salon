using Bunit;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;
using Salon.Core;
using Salon.UI.Components;

namespace Salon.UI.Tests;

public class LongTextTests : BunitContext
{
    private const string Focus = "Blazor._internal.domWrapper.focus";

    public LongTextTests() => JSInterop.Mode = JSRuntimeMode.Loose;

    private IRenderedComponent<LongText> Show(string text) =>
        Render<LongText>(p => p.Add(x => x.Text, text).Add(x => x.Title, "Result"));

    private int Focused => JSInterop.Invocations.Count(i => i.Identifier == Focus);

    [Fact]
    public void A_short_single_line_is_shown_in_place_with_nothing_to_open()
    {
        var cut = Show("All **done**.");

        Assert.Equal("done", cut.Find(".markdown strong").TextContent);
        Assert.Empty(cut.FindAll("button, [role=dialog]"));
    }

    [Theory]
    [InlineData("\n\n# The heading\n\nAnd more.", "The heading")]
    [InlineData("```\ncode\n```", "code")]
    [InlineData("---\n**Bold** words\nmore", "Bold words")]
    public void A_text_of_several_lines_shows_the_first_that_says_something(string text, string first)
    {
        var cut = Show(text);

        Assert.Equal(first, cut.Find(".first-line").TextContent);
        Assert.Single(cut.FindAll("button.long-open"));
        Assert.Empty(cut.FindAll("[role=dialog]"));
    }

    [Fact]
    public void A_very_long_single_line_is_cut()
    {
        var cut = Show(new string('a', 5000));

        Assert.True(cut.Find(".first-line").TextContent.Length <= 121);
        Assert.NotNull(cut.Find("button.long-open"));
    }

    [Fact]
    public void Open_shows_the_whole_in_a_dialog_which_takes_focus_and_close_gives_it_back()
    {
        var cut = Show("One\n\nTwo");

        cut.Find(".long-open").Click();

        var dialog = cut.Find("[role=dialog]");
        Assert.Equal("true", dialog.GetAttribute("aria-modal"));
        Assert.Equal("Result", dialog.GetAttribute("aria-label"));
        Assert.Equal(["One", "Two"], dialog.QuerySelectorAll(".markdown p").Select(p => p.TextContent));
        Assert.Equal(1, Focused);

        cut.Find(".long-close").Click();

        Assert.Empty(cut.FindAll("[role=dialog]"));
        Assert.Equal(2, Focused);
    }

    [Fact]
    public void Escape_closes_the_dialog_and_gives_focus_back_and_other_keys_do_not()
    {
        var cut = Show("One\nTwo");
        cut.Find(".long-open").Click();

        cut.Find(".modal-backdrop").KeyDown(new KeyboardEventArgs { Key = "Enter" });
        Assert.Single(cut.FindAll("[role=dialog]"));

        cut.Find(".modal-backdrop").KeyDown(new KeyboardEventArgs { Key = "Escape" });
        Assert.Empty(cut.FindAll("[role=dialog]"));
        Assert.Equal(2, Focused);
    }

    [Fact]
    public void A_long_preview_is_one_button_that_names_the_text_and_holds_its_first_line_and_an_icon()
    {
        var cut = Show("First line.\nMore.");

        var button = Assert.Single(cut.FindAll("button"));
        Assert.Equal("Result: First line.. Opens the full text", button.GetAttribute("aria-label"));
        Assert.Equal("Open the full text", button.GetAttribute("data-tip"));
        Assert.Equal("dialog", button.GetAttribute("aria-haspopup"));
        Assert.Equal("First line.", button.QuerySelector(".first-line")!.TextContent);
        Assert.Equal("true", button.QuerySelector("svg")!.GetAttribute("aria-hidden"));
        Assert.Empty(cut.FindAll("[tabindex], a, input"));
        Assert.DoesNotContain("Open", button.TextContent);
    }

    [Fact]
    public void Each_of_several_previews_opens_its_own_dialog()
    {
        var cut = Render<LongTextPair>();

        cut.FindAll("button.long-preview")[1].Click();

        var dialog = Assert.Single(cut.FindAll("[role=dialog]"));
        Assert.Equal("Second", dialog.GetAttribute("aria-label"));
        Assert.Contains("Body two", dialog.TextContent);
    }

    [Fact]
    public void A_closed_label_is_one_button_of_that_name_and_shows_none_of_the_text()
    {
        var cut = Render<LongText>(p => p.Add(x => x.Text, "One\nTwo").Add(x => x.Title, "Notes").Add(x => x.ClosedLabel, "Notes for the owner"));

        var button = Assert.Single(cut.FindAll("button"));
        Assert.Equal("Notes for the owner", button.TextContent);
        Assert.Empty(cut.FindAll(".first-line, svg"));
    }

    [Fact]
    public void Tab_past_either_end_is_turned_back_into_the_dialog()
    {
        var cut = Show("One\nTwo");
        cut.Find(".long-open").Click();

        foreach (var turn in cut.FindAll(".focus-turn"))
        {
            turn.Focus();
        }

        Assert.Equal(3, Focused);
    }

    [Fact]
    public void A_newer_text_leaves_the_dialog_open_and_does_not_move_focus()
    {
        var cut = Show("One\nTwo");
        cut.Find(".long-open").Click();

        cut.Render(p => p.Add(x => x.Text, "One\nTwo\nThree"));

        Assert.Contains("Three", cut.Find("[role=dialog]").TextContent);
        Assert.Equal(1, Focused);
    }

    [Fact]
    public void Text_past_the_limit_is_written_as_characters_with_its_lines()
    {
        var text = "# Heading\n" + new string('x', MarkdownText.Longest) + "\nlast";
        var cut = Show(text);

        cut.Find(".long-open").Click();

        Assert.Equal(text, cut.Find("[role=dialog] p.plain").TextContent);
        Assert.Empty(cut.FindAll("[role=dialog] h1, [role=dialog] h3"));
    }

    [Fact]
    public void An_agents_html_stays_characters_in_place_in_the_first_line_and_in_the_dialog()
    {
        Assert.Empty(Show(Samples.Markup).FindAll("script, b"));

        var cut = Show($"{Samples.Markup}\n{Samples.Markup}");
        Assert.Equal(Samples.Markup, cut.Find(".first-line").TextContent);
        cut.Find(".long-open").Click();

        Assert.Empty(cut.FindAll("script, b"));
        Assert.Contains(Samples.Markup, cut.Find("[role=dialog]").TextContent);
    }
}

public class LongTextPair : Microsoft.AspNetCore.Components.ComponentBase
{
    protected override void BuildRenderTree(Microsoft.AspNetCore.Components.Rendering.RenderTreeBuilder builder)
    {
        foreach (var (title, body) in new[] { ("First", "Body one"), ("Second", "Body two") })
        {
            builder.OpenComponent<LongText>(0);
            builder.AddAttribute(1, nameof(LongText.Title), title);
            builder.AddAttribute(2, nameof(LongText.Text), $"Line of {title}\n{body}");
            builder.CloseComponent();
        }
    }
}

public class LongTextInStepDetailTests : BunitContext
{
    public LongTextInStepDetailTests()
    {
        JSInterop.Mode = JSRuntimeMode.Loose;
        Services.AddSingleton<ITaskFeed>(new FakeFeed());
    }

    private static StepView Step(params AttemptView[] attempts)
    {
        var step = Samples.AtGate().Steps[0];
        return step with { Step = step.Step with { Role = "The role.\nIn full." }, Attempts = attempts };
    }

    private static AttemptView Attempt(int number, string result, int said = 0)
    {
        var attempt = Samples.AtGate().Steps[0].Attempts[0];
        var item = attempt.Transcript[0] with { Kind = "text", Call = null };
        return attempt with
        {
            Number = number,
            Result = result,
            Transcript = [.. Enumerable.Range(1, said).Select(i => item with { Text = $"saying {i}\nmore {i}" })],
        };
    }

    private IRenderedComponent<StepDetail> Show(StepView step) =>
        Render<StepDetail>(p => p.Add(x => x.Repository, "r").Add(x => x.TaskId, "t").Add(x => x.Step, step));

    [Fact]
    public void The_role_and_the_result_each_open_whole_and_what_was_said_is_not_folded()
    {
        var cut = Show(Step(Attempt(1, "The result.\nIn full.", said: 1)));

        Assert.Equal(["The role.", "The result."], cut.FindAll(".first-line").Select(l => l.TextContent));
        Assert.Contains("more 1", cut.Find(".transcript .said .text").TextContent);
        Assert.Empty(cut.FindAll("[role=dialog]"));

        cut.Find(".result .long-open").Click();

        Assert.Equal("Result", cut.Find("[role=dialog] h2").TextContent);
        Assert.Contains("In full.", cut.Find("[role=dialog]").TextContent);
    }

    [Fact]
    public void An_open_entry_stays_open_while_the_transcript_grows_past_what_is_shown()
    {
        var cut = Show(Step(Calls(500)));
        cut.Find(".transcript summary").Click();

        cut.Render(p => p.Add(x => x.Step, Step(Calls(520))));

        Assert.Equal("input 1", cut.Find(".transcript details[open] pre").TextContent);

        cut.Find(".transcript-search").Input("input 1");

        Assert.Equal("input 1", cut.Find(".transcript details[open] pre").TextContent);
    }

    private static AttemptView Calls(int count)
    {
        var attempt = Attempt(1, "ok", said: 1);
        var item = attempt.Transcript[0] with { Kind = "toolCall" };
        return attempt with { Transcript = [.. Enumerable.Range(1, count).Select(i => item with { Text = $"Read input {i}" })] };
    }

    [Fact]
    public void A_new_attempt_does_not_take_the_place_of_the_one_being_read()
    {
        var first = Attempt(1, "First result.\nIn full.");
        var cut = Show(Step(first));
        cut.Find(".result .long-open").Click();

        cut.Render(p => p.Add(x => x.Step, Step(first, Attempt(2, "Second result.\nIn full."))));

        Assert.Contains("First result.", cut.Find("[role=dialog]").TextContent);

        cut.Find(".long-close").Click();

        Assert.Equal("Second result.", cut.Find(".result .first-line").TextContent);
    }

    [Fact]
    public void A_gates_long_reason_opens_whole()
    {
        var gate = Samples.Rejected().FindStep("approve")!;
        var attempt = gate.Attempts[^1];
        var decided = attempt with { Decision = attempt.Decision! with { Reason = "Not wanted.\nIn full." } };

        var cut = Show(gate with { Attempts = [decided] });
        cut.Find(".result .long-open").Click();

        Assert.Equal("Reason", cut.Find("[role=dialog] h2").TextContent);
        Assert.Contains("In full.", cut.Find("[role=dialog]").TextContent);
    }

    [Fact]
    public void Another_step_does_not_show_the_text_of_the_last()
    {
        var cut = Show(Step(Attempt(1, "The result.\nIn full.")));
        cut.Find(".result .long-open").Click();
        var other = Step(Attempt(1, "Another.\nIn full."));

        cut.Render(p => p.Add(x => x.Step, other with { Step = other.Step with { Id = "other" } }));

        Assert.Empty(cut.FindAll("[role=dialog]"));
    }
}
