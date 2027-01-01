using Bunit;
using Salon.Core;
using Salon.UI.World;

namespace Salon.UI.Tests;

/// <summary>The column of a follow-up record that was marked failed, or is ready to be tried.</summary>
public class FollowUpColumnTests : PlaneContext
{
    private const string Demo = "demo";

    private static readonly Address One = new("TST", "FU", 1);
    private static readonly DateTimeOffset Noon = new(2026, 11, 30, 12, 0, 0, TimeSpan.Zero);
    private static readonly TaskView Mender = Samples.Running() with { Repository = Demo, Address = "TST-TK-9" };

    private static FollowUpRecord Record(params FollowUpMark[] marks) => new()
    {
        Address = One, Title = "Watch the import", Follows = new Address("TST", "TK", 1), Commits = ["3b9c41d0e7a2"],
        Try = "Read the log.", Judge = "No row is skipped.", Days = 0, Marks = marks,
    };

    private static FollowUpRecord Failed() => Record(
        new(FollowUpMarkKind.Failed, "Two rows were skipped.", "Alex", "page", Noon),
        new(FollowUpMarkKind.Failed, "It did not end.", "Alex", "page", Noon.AddDays(1)));

    private static FollowUp Read(FollowUpRecord record) => FollowUps.Of(record, Noon, Noon.AddDays(2))!;

    private IRenderedComponent<WorldColumn> Column(FollowUp followUp)
    {
        // A scene serves what the column reads beside the world, which this follow-up's own then replaces.
        Open("plan-waits-on-you");
        Session.Show(WorldView.Of([new(Demo)], [Mender], followUps: [new RepositoryFollowUp(Demo, followUp)]));
        Session.Select(WorldView.FollowUpNodeId(Demo, $"{One}"));
        return Render<WorldColumn>(p => p.Add(x => x.Session, Session));
    }

    private static List<string> Notes(IRenderedComponent<WorldColumn> column) =>
        [.. column.FindAll(".step-failures .failure-note").Select(note => note.TextContent)];

    [Fact]
    public void A_failed_record_shows_the_task_that_mends_it_while_it_runs_with_the_note_and_the_Desks_line()
    {
        var column = Column(Read(Failed()) with { Mending = Mender.TaskId, Line = "A mend is proposed." });

        Assert.Contains(column.FindAll("h3"), heading => heading.TextContent.Trim() == "Mends 1");
        Assert.Equal("Failed", column.Find(".step-failures h3").TextContent);
        Assert.Equal(["It did not end.", "Two rows were skipped."], Notes(column));
        Assert.Contains("Desk: A mend is proposed.", column.Find(".step-failures").TextContent);

        Assert.Single(column.FindAll(".step-tasks li button")).Click();

        Assert.Equal(WorldView.TaskNodeId(Demo, Mender.TaskId), Session.Selected);
    }

    [Fact]
    public void A_mended_record_shows_what_mended_it_and_keeps_the_earlier_notes()
    {
        var column = Column(Read(Failed() with { Mends = [new(1, Mender.TaskId, "8158ceba3e01f4a2b7c9", Noon.AddDays(2))] }));

        Assert.Equal("Mended, try again", column.Find(".step-failures h3").TextContent);
        Assert.Equal("Task TST-TK-9 · commit 8158ceba3e01", column.Find(".step-mend").TextContent);
        Assert.Equal(["It did not end.", "Two rows were skipped."], Notes(column));
        Assert.Empty(column.FindAll(".step-tasks"));
    }

    [Theory]
    [InlineData(true, "Build 8158ceba3e01 holds this work.", "step-build")]
    [InlineData(false, "Build 8158ceba3e01 lacks this work: install first.", "step-build missing")]
    public void A_record_to_be_tried_says_whether_the_build_holds_its_work(bool holds, string said, string drawn)
    {
        var column = Column(Read(Record()) with { Build = new BuildHolding("8158ceba3e01", holds) });

        var line = column.Find(".step-build");
        Assert.Equal((said, drawn), (line.TextContent, line.ClassName));
    }
}
