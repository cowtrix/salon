namespace Salon.Core.Tests;

public sealed class SpecialistObservationRulesTests
{
    private static readonly SpecialistMarks Read = new("head", "records", "10@1");
    private static readonly DateTimeOffset At = new(2026, 1, 1, 12, 0, 0, TimeSpan.Zero);

    private static readonly SpecialistInbox Held = new(
        new("main", "one"), new Dictionary<string, long> { ["t"] = 3 },
        [new(1, false, [new(new(new SpecialistListener { Name = "n", Assignment = ["activated"] }, "definition", null, null), "activated", [], null, "one")])])
    {
        Waits = ["TST-TK-1"],
        FeedbackHeard = 2,
        LastReason = 1,
    };

    [Theory]
    [InlineData("head", "records", "10@1", true)]
    [InlineData("other", "records", "10@1", false)]
    [InlineData("head", "other", "10@1", false)]
    [InlineData("head", "records", "10@2", false)]
    public void A_kept_observation_holds_only_while_no_input_has_moved(string head, string records, string stamp, bool holds) =>
        Assert.Equal(holds, SpecialistObservationRules.Holds(Read, At, new(head, records, stamp), At));

    [Theory]
    [InlineData(59, true)]
    [InlineData(60, false)]
    // A clock set back says nothing of how old the observation is.
    [InlineData(-1, false)]
    public void Marks_that_have_not_moved_are_believed_for_a_minute(int seconds, bool holds) =>
        Assert.Equal(holds, SpecialistObservationRules.Holds(Read, At, Read, At.AddSeconds(seconds)));

    [Fact]
    public void A_scan_that_finds_what_is_held_changes_nothing_though_its_collections_are_other_objects()
    {
        var found = Held with
        {
            Tasks = new Dictionary<string, long>(Held.Tasks),
            Waits = [.. Held.Waits],
            Reasons = [.. Held.Reasons.Select(r => r with { Matches = [.. r.Matches.Select(m => m with { Paths = [.. m.Paths] })] })],
        };

        Assert.Equal(SpecialistScanOutcome.Unchanged, SpecialistObservationRules.Came(Held, found));
    }

    public static TheoryData<string, SpecialistInbox> Moves => new()
    {
        { "the cursor", Held with { Cursor = new("main", "two") } },
        { "a task's mark", Held with { Tasks = new Dictionary<string, long> { ["t"] = 4 } } },
        { "a task seen for the first time", Held with { Tasks = new Dictionary<string, long> { ["t"] = 3, ["u"] = SpecialistInbox.NotItsOwn } } },
        { "a wait", Held with { Waits = [] } },
        { "the feedback mark", Held with { FeedbackHeard = 3 } },
    };

    [Theory]
    [MemberData(nameof(Moves))]
    public void A_scan_that_moves_something_and_adds_no_reason_is_kept_and_tells_nothing(string moved, SpecialistInbox found) =>
        Assert.True(SpecialistObservationRules.Came(Held, found) == SpecialistScanOutcome.Moved, moved);

    [Fact]
    public void A_scan_that_adds_a_reason_has_something_to_tell()
    {
        var found = Held.Add([new([.. Held.Reasons[0].Matches], Turn: true)]);

        Assert.Equal(SpecialistScanOutcome.ToTell, SpecialistObservationRules.Came(Held, found));
    }
}
