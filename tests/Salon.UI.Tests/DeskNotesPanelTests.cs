using Bunit;
using Microsoft.AspNetCore.Components;
using Salon.UI.World;

namespace Salon.UI.Tests;

public class DeskNotesPanelTests : BunitContext
{
    private const string Heading = "The Desk's own notes (kept by the Desk across tasks; they belong to no task):";
    private static readonly DateTimeOffset At = new(2026, 11, 29, 10, 30, 0, TimeSpan.Zero);

    public DeskNotesPanelTests() => JSInterop.Mode = JSRuntimeMode.Loose;

    private IRenderedComponent<DeskNotesPanel> Render(DeskNotesView view, bool open = true) =>
        Render<DeskNotesPanel>(p => p.Add(x => x.Notes, view).Add(x => x.Open, open).Add(x => x.OnToggle, () => { }));

    [Fact]
    public void Closed_notes_say_how_many_entries_there_are_and_show_none()
    {
        var cut = Render(new DeskNotesView(Heading, [new DeskNoteEntry("r1", "rules", "a rule", At), new DeskNoteEntry("f1", "facts", "a fact", At)]), open: false);

        Assert.Equal("Notes 2", cut.Find("button[aria-expanded=false]").TextContent);
        Assert.Empty(cut.FindAll("li"));
    }

    [Fact]
    public void Entries_show_by_section_with_id_and_time_and_the_heading_says_whose_words_they_are()
    {
        var view = new DeskNotesView(Heading,
            [
                new DeskNoteEntry("f1", "facts", "a fact", At),
                new DeskNoteEntry("r1", "rules", "a rule", At.AddHours(1)),
                new DeskNoteEntry("i1", "incidents", "an incident", At.AddHours(2)),
            ]);

        var cut = Render(view);

        // The heading is written for the Desk, so the person's panel leaves it out.
        Assert.DoesNotContain(Heading, cut.Markup);
        Assert.Equal(["rules", "incidents", "facts"], cut.FindAll("h4").Select(h => h.TextContent));
        var rule = cut.FindAll("ul.notes-list")[0].QuerySelector("li")!;
        Assert.Equal("r1", rule.QuerySelector("code.note-id")!.TextContent);
        Assert.Equal("a rule", rule.QuerySelector(".markdown")!.TextContent);
        Assert.Equal(Format.Day(At.AddHours(1)), rule.QuerySelector("time")!.TextContent);
    }

    [Fact]
    public void No_notes_say_so()
    {
        var cut = Render(new DeskNotesView(Heading, []));

        Assert.Single(cut.FindAll("p"));
        Assert.Empty(cut.FindAll("ul"));
    }

    [Fact]
    public void A_file_that_cannot_be_understood_shows_its_message_in_an_alert()
    {
        // Nothing has to be opened to see it.
        var cut = Render(new DeskNotesView(Heading, [], "The Desk's notes at x cannot be understood. Mend it or delete it."), open: false);

        Assert.Equal("The Desk's notes at x cannot be understood. Mend it or delete it.", cut.Find("div.banner.failed[role=alert]").TextContent);
        // A file that cannot be read is not shown as one with no notes.
        Assert.Empty(cut.FindAll("p"));
    }

    [Fact]
    public void Markup_in_a_note_is_shown_as_text_and_runs_nothing()
    {
        const string Evil = "<script>alert(1)</script><b onclick=\"x()\">bold</b>";
        var cut = Render(new DeskNotesView(Heading, [new DeskNoteEntry("r1", "rules", Evil, At)]));

        Assert.Equal(Evil, cut.Find("li .markdown").TextContent);
        Assert.Empty(cut.FindAll("script, li b"));

        var longNote = Render(new DeskNotesView(Heading, [new DeskNoteEntry("r1", "rules", Evil + "\nmore", At)]));
        longNote.Find(".long-open").Click();

        Assert.Contains(Evil, longNote.Find("[role=dialog]").TextContent);
        Assert.Empty(longNote.FindAll("script, b"));
    }

    [Fact]
    public void A_short_note_stays_in_place_and_a_long_one_is_a_preview_that_opens_it_whole_as_Markdown()
    {
        var view = new DeskNotesView(Heading,
            [
                new DeskNoteEntry("r1", "rules", "A **short** rule.", At),
                new DeskNoteEntry("r2", "rules", "# Check the exporter\n\n- other item", At.AddHours(1)),
                new DeskNoteEntry("r3", "rules", "# Check the exporter\n\n- first *item*\n- second item\n\n<b>not bold</b>", At.AddHours(2)),
            ]);
        var cut = Render(view);

        Assert.Equal("short", cut.FindAll("li")[0].QuerySelector(".markdown strong")!.TextContent);
        Assert.Empty(cut.FindAll("li")[0].QuerySelectorAll("button"));
        Assert.Equal(["Check the exporter", "Check the exporter"], cut.FindAll("li .first-line").Select(l => l.TextContent));

        cut.FindAll("li")[2].QuerySelector("button.long-open")!.Click();

        var dialog = Assert.Single(cut.FindAll("[role=dialog]"));
        Assert.Equal($"Desk note r3 · rules · {Format.Day(At.AddHours(2))}", dialog.GetAttribute("aria-label"));
        Assert.Equal(dialog.GetAttribute("aria-label"), dialog.QuerySelector("h2")!.TextContent);
        Assert.Equal("Check the exporter", dialog.QuerySelector(".markdown h4")!.TextContent);
        Assert.Equal(["first item", "second item"], dialog.QuerySelectorAll(".markdown li").Select(l => l.TextContent));
        Assert.Equal("item", dialog.QuerySelector(".markdown li em")!.TextContent);
        Assert.Contains("<b>not bold</b>", dialog.TextContent);
        Assert.Empty(dialog.QuerySelectorAll("b"));
        Assert.DoesNotContain("other item", dialog.TextContent);

        cut.Find(".long-close").Click();

        Assert.Empty(cut.FindAll("[role=dialog]"));
        Assert.Equal(3, cut.FindAll("li").Count);
        Assert.Equal("true", cut.Find(".fold-head, button[aria-expanded]").GetAttribute("aria-expanded"));
        // bUnit gives a button no element id to compare with, so the preview that gets the focus is told by closing each note twice:
        // the same note's preview is focused again, and another note's is not.
        var third = LastFocused();
        OpenAndClose(cut, 1);
        var second = LastFocused();
        OpenAndClose(cut, 2);

        Assert.NotEqual(third, second);
        Assert.Equal(third, LastFocused());
        Assert.Equal(3, cut.FindAll("li").Count);
    }

    private string LastFocused() =>
        ((ElementReference)JSInterop.Invocations.Last(i => i.Identifier == "Blazor._internal.domWrapper.focus").Arguments[0]!).Id;

    private static void OpenAndClose(IRenderedComponent<DeskNotesPanel> cut, int note)
    {
        cut.FindAll("li")[note].QuerySelector("button.long-open")!.Click();
        cut.Find(".long-close").Click();
    }

    [Fact]
    public void Markup_in_a_problem_is_shown_as_text()
    {
        var cut = Render(new DeskNotesView(Heading, [], "<img src=x onerror=y>"));

        Assert.Empty(cut.FindAll("img"));
        Assert.Equal("<img src=x onerror=y>", cut.Find("div.banner").TextContent);
    }
}
