using Bunit;
using Salon.UI.World;

namespace Salon.UI.Tests;

public class DeskNotesPanelTests : BunitContext
{
    private const string Heading = "The Desk's own notes (kept by the Desk across tasks; they belong to no task):";
    private static readonly DateTimeOffset At = new(2026, 11, 29, 10, 30, 0, TimeSpan.Zero);

    private IRenderedComponent<DeskNotesPanel> Render(DeskNotesView view) => Render<DeskNotesPanel>(p => p.Add(x => x.Notes, view));

    [Fact]
    public void Entries_show_by_section_with_id_and_time_and_the_heading_says_whose_words_they_are()
    {
        var view = new DeskNotesView(Heading,
            [
                new DeskNoteEntry("f1", "facts", "a fact", At),
                new DeskNoteEntry("r1", "rules", "a rule", At.AddHours(1)),
                new DeskNoteEntry("i1", "incidents", "an incident", At.AddHours(2)),
            ],
            [new DeskNoteChange(At.AddHours(2), "added", "i1")]);

        var cut = Render(view);

        // The heading is written for the Desk, so the person's panel leaves it out.
        Assert.DoesNotContain(Heading, cut.Markup);
        Assert.Equal(["rules", "incidents", "facts"], cut.FindAll("h4").Take(3).Select(h => h.TextContent));
        var rule = cut.FindAll("ul.notes-list")[0].QuerySelector("li")!;
        Assert.Equal("r1", rule.QuerySelector("code.note-id")!.TextContent);
        Assert.Equal("a rule", rule.QuerySelector(".note-text")!.TextContent);
        Assert.Equal(Format.Day(At.AddHours(1)), rule.QuerySelector("time")!.TextContent);
        var change = cut.Find("ul.notes-changes li");
        Assert.Contains("added", change.TextContent);
        Assert.Contains("i1", change.TextContent);
        Assert.Contains(Format.Day(At.AddHours(2)), change.TextContent);
    }

    [Fact]
    public void No_notes_say_so()
    {
        var cut = Render(new DeskNotesView(Heading, [], []));

        Assert.Single(cut.FindAll("p"));
        Assert.Empty(cut.FindAll("ul"));
    }

    [Fact]
    public void A_file_that_cannot_be_understood_shows_its_message_in_an_alert()
    {
        var cut = Render(new DeskNotesView(Heading, [], [], "The Desk's notes at x cannot be understood. Mend it or delete it."));

        Assert.Equal("The Desk's notes at x cannot be understood. Mend it or delete it.", cut.Find("div.banner.failed[role=alert]").TextContent);
        // A file that cannot be read is not shown as one with no notes.
        Assert.Empty(cut.FindAll("p"));
    }

    [Fact]
    public void Markup_in_a_note_is_shown_as_text_and_runs_nothing()
    {
        const string Evil = "<script>alert(1)</script><b onclick=\"x()\">bold</b>";
        var cut = Render(new DeskNotesView(Heading, [new DeskNoteEntry("r1", "rules", Evil, At)], [], null));

        Assert.Equal(Evil, cut.Find(".note-text").TextContent);
        Assert.Empty(cut.FindAll("script"));
        Assert.Empty(cut.FindAll(".note-text b"));
    }

    [Fact]
    public void Markup_in_a_problem_is_shown_as_text()
    {
        var cut = Render(new DeskNotesView(Heading, [], [], "<img src=x onerror=y>"));

        Assert.Empty(cut.FindAll("img"));
        Assert.Equal("<img src=x onerror=y>", cut.Find("div.banner").TextContent);
    }
}
