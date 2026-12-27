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

    // A dash marks an act that is shown and cannot be pressed.
    [Theory]
    [InlineData("unapproved", "Approve*|Other budget")]
    [InlineData("at a gate", "Approve*|Send back|Message|Add budget|Revert…|Decline")]
    [InlineData("one choice unanswered", "-1 choice to answer*|Send back|Message|Add budget|Revert…|Decline")]
    [InlineData("two choices unanswered", "-2 choices to answer*|Send back|Message|Add budget|Revert…|Decline")]
    [InlineData("out of budget", "Add 500*|Other amount|Message|Decline")]
    [InlineData("running", "Message*|Add budget|Decline")]
    [InlineData("failed checks", "Rerun failed checks*|Message|Add budget|Decline")]
    [InlineData("none failed", "Message*|Add budget|Rerun all checks|Decline")]
    [InlineData("failed checks and none", "Rerun failed checks*|Message|Add budget|Rerun all checks|Decline")]
    [InlineData("out of budget and none failed", "Add 500*|Other amount|Message|Rerun all checks|Decline")]
    [InlineData("the person's step and none failed", "Complete step*|Fail step|Rerun all checks")]
    [InlineData("approved and not merged", "Approve again*|Message|Add budget|Decline")]
    [InlineData("the person's step", "Complete step*|Fail step")]
    [InlineData("a failed step", "Complete step*|Fail step|Message|Decline|Drop step")]
    [InlineData("two failed parts", "Complete c.1*|Fail c.1|Complete c.2|Fail c.2|Drop c.1|Drop c.2")]
    [InlineData("ended with tasks under way", "Decline*")]
    public void Each_state_of_a_plan_offers_its_acts(string stands, string expected)
    {
        var running = new PlanActState { Message = "Message", MayAddBudget = true, Decline = true };
        var gate = running with { Landing = true };
        var state = stands switch
        {
            "unapproved" => new PlanActState { Unapproved = true, Budgeted = true },
            "at a gate" => gate,
            "one choice unanswered" => gate with { Unanswered = 1 },
            "two choices unanswered" => gate with { Unanswered = 2 },
            "out of budget" => running with { Amount = "500" },
            "running" => running,
            "failed checks" => running with { FailedChecks = true },
            "none failed" => running with { MayCheckAll = true },
            "failed checks and none" => running with { FailedChecks = true, MayCheckAll = true },
            "out of budget and none failed" => running with { Amount = "500", MayCheckAll = true },
            "the person's step and none failed" => new PlanActState { Step = "b", Yours = ["b"], MayCheckAll = true },
            "approved and not merged" => running with { ApproveAgain = true },
            "the person's step" => new PlanActState { Step = "b", Yours = ["b"] },
            "a failed step" => new PlanActState { Step = "b", Yours = ["b"], Droppable = ["b"], Message = "Message", Decline = true },
            "two failed parts" => new PlanActState { Step = "c", Yours = ["c.1", "c.2"], Droppable = ["c.1", "c.2"] },
            _ => new PlanActState { Decline = true },
        };

        Assert.Equal(expected, string.Join("|", Acts.For(state).Select(a => $"{(a.Disabled ? "-" : "")}{a.Label}{(a.Main ? "*" : "")}")));
    }

    [Fact]
    public void Both_reruns_of_checks_have_a_tip_and_the_tips_differ()
    {
        var tips = Acts.For(new PlanActState { FailedChecks = true, MayCheckAll = true }).Select(a => a.Tip).ToList();

        Assert.Equal(2, tips.Count);
        Assert.All(tips, tip => Assert.False(string.IsNullOrWhiteSpace(tip)));
        Assert.NotEqual(tips[0], tips[1]);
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
