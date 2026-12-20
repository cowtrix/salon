using Salon.Core;

namespace Salon.Engine.Tests;

public class DeskEvidenceTests
{
    [Fact]
    public async Task The_desk_is_given_an_attempt_and_told_what_is_wrong_with_a_call()
    {
        using var desk = new DeskFixture();
        using var elsewhere = new DeskFixture();
        await desk.Start("t1", SimulatedTestRepo.Passing);
        await elsewhere.Start("t9", SimulatedTestRepo.Passing);

        var given = await desk.Result(Desk.StepEvidence, "t1", "implement", "", "");

        Assert.False(given.Refused, given.Text);
        Assert.Contains("Attempt 1, the last started", given.Text);
        foreach (var (select, said) in new (string[], string)[]
        {
            (["t9", "implement", "", ""], "There is no task 't9' in this repository."),
            (["t1", "nowhere", "", ""], "has no step 'nowhere'. Its steps are: implement"),
            (["t1", "implement", "7", ""], "has no attempt 7"),
            (["t1", "implement", "0", ""], "numbered from 1"),
            (["t1", "implement", "first", ""], "'first' is not a number"),
            (["t1", "implement", "", "9"], "There is no part 9. This answer has 1 part(s)"),
            (["t1", "implement", "", "x"], "'x' is not a number"),
        })
        {
            var refused = await desk.Result(Desk.StepEvidence, select);
            Assert.True(refused.Refused, refused.Text);
            Assert.Contains(said, refused.Text);
        }
    }

    [Theory]
    [InlineData(true, "it has no events.jsonl")]
    [InlineData(false, "events.jsonl")]
    public async Task A_log_that_is_missing_or_cannot_be_read_is_said_to_be(bool missing, string said)
    {
        using var desk = new DeskFixture();
        await desk.Start("t1", SimulatedTestRepo.Passing);
        var log = new TaskArchive(desk.Repo.Root, desk.Repo.Source).Events("t1").Path;
        if (missing)
        {
            File.Delete(log);
        }
        else
        {
            File.AppendAllText(log, "not a record\n");
        }

        var refused = await desk.Result(Desk.StepEvidence, "t1", "implement", "", "");

        Assert.True(refused.Refused, refused.Text);
        Assert.Contains(said, refused.Text);
        Assert.Contains("nothing is known", refused.Text);
    }
}
