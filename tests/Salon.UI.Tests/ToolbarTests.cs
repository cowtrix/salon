using Bunit;
using Microsoft.Extensions.DependencyInjection;
using Salon.Core;
using Salon.UI.Components;

namespace Salon.UI.Tests;

public class ActsTests
{
    [Theory]
    [InlineData(Stands.Gate, "Approve*|Send back|Message|Archive|Decline")]
    [InlineData(Stands.Escalated, "Retry*|Retry with a note|Message|Archive|Decline")]
    [InlineData(Stands.OverBudget, "Add 500*|Other amount|Message|Archive|Decline")]
    [InlineData(Stands.HeldMerge, "Merge*|Message|Archive|Decline")]
    [InlineData(Stands.Stopped, "Resume*|Message|Archive|Decline")]
    [InlineData(Stands.UnderWay, "Message*|Archive|Decline")]
    [InlineData(Stands.Finished, "Archive*|Message")]
    [InlineData(Stands.Archived, "Unarchive*")]
    [InlineData(Stands.Idle, "Message*")]
    public void Each_state_offers_its_acts_with_the_main_one_first_and_the_ending_one_last(Stands stands, string expected)
    {
        var state = new ActState(stands)
        {
            Amount = "500",
            Archive = stands is not (Stands.Idle or Stands.Archived),
            Message = stands == Stands.Archived ? null : "Message",
            Resume = stands == Stands.Stopped,
        };

        Assert.Equal(expected, string.Join("|", Acts.For(state).Select(a => a.Main ? $"{a.Label}*" : a.Label)));
    }
}

public class ToolbarAskingTests : BunitContext
{
    private readonly FakeFeed _feed = new();
    private readonly FakeCommands _commands = new();

    public ToolbarAskingTests()
    {
        Services.AddSingleton<ITaskFeed>(_feed);
        Services.AddSingleton<ITaskCommands>(_commands);
        JSInterop.Mode = JSRuntimeMode.Loose;
    }

    [Theory]
    [InlineData("", "Decline?")]
    [InlineData("diff --git a/a b/a\n--- a/a\n+++ b/a\n@@ -1 +1 @@\n-x\n+y\n", "Decline? 1 changed file will not be merged")]
    public void The_question_before_declining_counts_the_files_that_will_not_be_merged(string change, string question)
    {
        var task = Samples.Escalated() with { Repository = FakeFeed.Demo };
        _feed.Changes[task.TaskId] = change;
        var cut = Render<Toolbar>(p => p.Add(x => x.Task, task));

        cut.FindAll("button").Single(b => b.TextContent == "Decline").Click();

        Assert.Empty(_commands.Intervened);
        Assert.Equal(question, string.Join(" ", cut.Find("[role=alertdialog] > span").TextContent.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries)));
    }
}
