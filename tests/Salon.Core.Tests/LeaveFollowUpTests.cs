using Salon.Core;

namespace Salon.Core.Tests;

public class LeaveFollowUpTests
{
    [Fact]
    public void A_follow_up_is_read_as_given_and_without_days_is_due_when_the_work_lands()
    {
        var (followUp, refusal) = LeaveFollowUp.Read(" Watch the import ", "Read the log.\r\nTwice.\n", "No row is skipped.", "");

        Assert.Null(refusal);
        Assert.Equal(new GivenFollowUp("Watch the import", "Read the log.\nTwice.", "No row is skipped.", 0), followUp);
        Assert.Equal(LeaveFollowUp.MostDays, LeaveFollowUp.Read("T", "Try.", "Judge.", $"{LeaveFollowUp.MostDays}").FollowUp!.Days);
    }

    [Theory]
    [InlineData("", "Try.", "Judge.", "")]
    [InlineData("Two\nlines", "Try.", "Judge.", "")]
    [InlineData("T", " ", "Judge.", "")]
    [InlineData("T", "Try.", "", "")]
    [InlineData("T", "Try.", "Judge.", "-1")]
    [InlineData("T", "Try.", "Judge.", "3651")]
    [InlineData("T", "Try.", "Judge.", "99999999999")]
    public void A_follow_up_that_lacks_a_part_or_is_out_of_bounds_is_refused(string title, string toTry, string tell, string days)
    {
        var (followUp, refusal) = LeaveFollowUp.Read(title, toTry, tell, days);

        Assert.Null(followUp);
        Assert.NotEmpty(refusal!);
    }

    [Fact]
    public void A_title_or_text_over_its_limit_is_refused()
    {
        var title = new string('t', LeaveFollowUp.LongestTitle + 1);
        var text = new string('x', LeaveFollowUp.Longest + 1);

        Assert.NotNull(LeaveFollowUp.Read(title, "Try.", "Judge.", "").Refusal);
        Assert.NotNull(LeaveFollowUp.Read("T", text, "Judge.", "").Refusal);
        Assert.NotNull(LeaveFollowUp.Read("T", "Try.", text, "").Refusal);
    }

    [Fact]
    public void A_record_written_with_a_huge_number_of_days_is_one_that_cannot_be_read()
    {
        var address = new Address("TST", "FU", 1);
        var record = new FollowUpRecord
        {
            Address = address, Title = "Watch the import", Follows = new Address("TST", "TK", 1), Commits = [],
            Try = "Read the log.", Judge = "No row is skipped.", Days = 2_000_000_000,
        };

        Assert.Null(FollowUpRecord.Read(address, record.Write()));
        Assert.NotNull(FollowUpRecord.Read(address, (record with { Days = LeaveFollowUp.MostDays }).Write()));
    }
}
