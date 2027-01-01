using System.Text.Json;
using Salon.Core;
using Salon.Engine;
using Salon.SourceControl;

namespace Salon.Engine.Tests;

public sealed class MergeQueueTests : IDisposable
{
    private const string Main = "main";
    private const int Gone = int.MaxValue;
    private static readonly TimeSpan Soon = TimeSpan.FromSeconds(30);

    private readonly SimulatedTestRepo _repo = new();
    private readonly string _data = TempFolder.Make();

    public void Dispose()
    {
        _repo.Dispose();
        TempFolder.Remove(_data);
    }

    private IRepository Repository => _repo.Source.Open(_repo.Root, new("test", "test@localhost"));

    /// <summary>A new one each time, standing in for a new process over the same data folder.</summary>
    private MergeQueueFile Queues => new(_data);

    private string Kept => Path.Combine(_data, MergeQueueFile.FileName);

    private int Join(string holder, string branch = Main) => Queues.Join(Repository, branch, holder, gate: null).Position;

    private string[] Holders(string branch = Main) =>
        [.. Queues.Read(Repository).Where(q => q.Branch == branch).SelectMany(q => q.Places).Select(p => p.Holder)];

    private int JoinPlan(string holder, bool approved, string branch = Main, bool mending = false) =>
        Queues.Join(Repository, branch, holder, new MergeGate("a", approved) { Mending = mending }).Position;

    /// <summary>Writes the queue of <see cref="Main"/> as other processes left it.</summary>
    private void Left(params (string Holder, int ProcessId)[] places) =>
        Left([.. places.Select(p => (p.Holder, p.ProcessId, (bool?)null))]);

    /// <param name="places">A plan's has <c>Approved</c>; a task's has none.</param>
    private void Left(params (string Holder, int ProcessId, bool? Approved)[] places)
    {
        var root = JsonSerializer.Serialize(Path.GetFullPath(Repository.MainRootFolder));
        var written = places.Select(p =>
        {
            var gate = p.Approved is { } approved ? $$""", "gate": { "gate": "a", "approved": {{(approved ? "true" : "false")}} }""" : "";
            return $$"""{ "repository": {{root}}, "branch": "{{Main}}", "holder": "{{p.Holder}}", "processId": {{p.ProcessId}}{{gate}} }""";
        });
        File.WriteAllText(Kept, $$"""{ "places": [ {{string.Join(", ", written)}} ] }""");
    }

    [Fact]
    public void Behind_the_head_approved_landings_and_tasks_go_ahead_of_unapproved_plans_each_group_as_it_came()
    {
        JoinPlan("head", approved: false);

        Assert.Equal(2, JoinPlan("u1", approved: false));
        Assert.Equal(2, JoinPlan("a1", approved: true));
        Assert.Equal(3, Join("t"));
        Assert.Equal(5, JoinPlan("u2", approved: false));
        Assert.Equal(4, JoinPlan("a2", approved: true));

        // Asking again moves nobody.
        Assert.Equal(5, JoinPlan("u1", approved: false));
        Assert.Equal(2, JoinPlan("a1", approved: true));
        Assert.Equal(1, JoinPlan("head", approved: false));
        Assert.Equal(["head", "a1", "t", "a2", "u1", "u2"], Holders());
    }

    [Fact]
    public void A_waiting_place_whose_approval_changes_goes_to_the_end_of_its_new_group_and_the_head_stays()
    {
        JoinPlan("head", approved: false);
        JoinPlan("p", approved: false);
        JoinPlan("q", approved: false);
        JoinPlan("a", approved: true);
        Join("t");
        Join("other", "release");
        JoinPlan("x", approved: false, "release");

        Assert.Equal(4, JoinPlan("q", approved: true));
        Assert.Equal(["head", "a", "t", "q", "p"], Holders());

        Assert.Equal(5, JoinPlan("a", approved: false));
        Assert.Equal(["head", "t", "q", "p", "a"], Holders());

        Assert.Equal(1, JoinPlan("head", approved: true));
        Assert.Equal(1, JoinPlan("head", approved: false));
        Assert.Equal(["head", "t", "q", "p", "a"], Holders());
        Assert.Equal(["other", "x"], Holders("release"));
    }

    [Fact]
    public void Landings_whose_mend_has_begun_go_directly_behind_the_head_as_they_came_and_never_displace_it()
    {
        JoinPlan("head", approved: false);
        JoinPlan("u", approved: false);
        JoinPlan("a", approved: true);
        Join("t");

        Assert.Equal(2, JoinPlan("m1", approved: true, mending: true));
        Assert.Equal(3, JoinPlan("m2", approved: true, mending: true));

        // Asking again moves nobody.
        Assert.Equal(2, JoinPlan("m1", approved: true, mending: true));
        Assert.Equal(1, JoinPlan("head", approved: false));
        Assert.Equal(["head", "m1", "m2", "a", "t", "u"], Holders());

        // A salon of an older build reads the file: only the places it says something of have the new member.
        Assert.Equal(2, File.ReadAllText(Kept).Split("\"mending\"").Length - 1);
    }

    [Fact]
    public void A_waiting_place_whose_mend_merges_or_whose_approval_is_withdrawn_loses_its_rank_and_the_head_stays()
    {
        JoinPlan("head", approved: true, mending: true);
        JoinPlan("merged", approved: true, mending: true);
        JoinPlan("withdrawn", approved: true, mending: true);
        JoinPlan("a", approved: true);
        JoinPlan("u", approved: false);

        Assert.Equal(4, JoinPlan("merged", approved: true));
        // A plan not approved ranks last, whatever is said of its mend.
        Assert.Equal(5, JoinPlan("withdrawn", approved: false, mending: true));
        Assert.Equal(1, JoinPlan("head", approved: true));

        Assert.Equal(["head", "a", "merged", "u", "withdrawn"], Holders());
    }

    [Fact]
    public void A_head_whose_process_has_gone_is_followed_by_the_begun_mend_behind_it()
    {
        JoinPlan("head", approved: true);
        JoinPlan("a", approved: true);
        JoinPlan("m", approved: true, mending: true);
        Queues.Name(Repository, place => place.Holder == "head", Gone, null);

        Assert.Equal(2, JoinPlan("a", approved: true));

        Assert.Equal(["m", "a"], Holders());
    }

    [Theory]
    [InlineData(true, new[] { "head", "a", "t", "u" })]
    [InlineData(false, new[] { "a", "t", "u" })]
    public void A_file_in_another_order_is_put_right_at_the_next_join(bool headLives, string[] order)
    {
        var here = Environment.ProcessId;
        Left(("head", headLives ? here : Gone, false), ("u", here, false), ("a", here, true), ("t", here, null));

        Assert.Equal(order.Length, JoinPlan("u", approved: false));

        Assert.Equal(order, Holders());
    }

    [Fact]
    public async Task Of_many_who_ask_at_once_one_is_the_head_and_each_has_a_place_of_its_own()
    {
        var repository = Repository;

        var told = await Task.WhenAll(Enumerable.Range(0, 24)
            .Select(i => Task.Run(() => Queues.Join(repository, Main, $"t{i}", gate: null)))).WaitAsync(Soon);

        Assert.Single(told, s => s.Head);
        Assert.Equal(Enumerable.Range(1, 24), told.Select(s => s.Position).Order());
    }

    [Fact]
    public void Holders_are_served_in_the_order_they_joined_however_often_they_ask()
    {
        Assert.Equal([1, 2, 3], [Join("a"), Join("b"), Join("c")]);
        Assert.Equal([3, 2, 1], [Join("c"), Join("b"), Join("a")]);

        Queues.Leave(Repository, Main, "a");

        Assert.Equal([2, 1], [Join("c"), Join("b")]);
        Assert.Equal(3, Join("a"));
    }

    [Fact]
    public void A_plan_has_one_place_whose_gate_and_approval_are_those_it_asked_with_last()
    {
        Join("t");
        Queues.Join(Repository, Main, "TST-PL-1", new MergeGate("a", Approved: false));

        var again = Queues.Join(Repository, Main, "TST-PL-1", new MergeGate("b", Approved: true));

        Assert.Equal(2, again.Position);
        var places = Assert.Single(Queues.Read(Repository)).Places;
        Assert.Equal([null, new MergeGate("b", Approved: true)], places.Select(p => p.Gate));
    }

    [Fact]
    public void Places_whose_process_has_gone_are_removed_when_another_asks_wherever_they_stand()
    {
        Left(("x", Gone), ("a", Environment.ProcessId), ("y", Gone), ("b", Environment.ProcessId));

        Assert.Equal(2, Join("b"));

        Assert.Equal(["a", "b"], Holders());
    }

    [Fact]
    public void A_holder_takes_its_place_up_again_after_a_restart_that_nobody_came_between()
    {
        // The live place behind shows a holder that loses its own place: it would come back second.
        Left(("a", Gone), ("b", Environment.ProcessId));
        var left = File.ReadAllText(Kept);
        Assert.Equal(["a", "b"], Holders());
        Assert.Equal(left, File.ReadAllText(Kept));
        Assert.Equal(1, Join("c", "Main"));
        Assert.Equal(["a", "b"], Holders());

        Assert.Equal(1, Join("a"));

        Assert.Equal(["a", "b"], Holders());
        Assert.Equal(Environment.ProcessId, Queues.Read(Repository).Single(q => q.Branch == Main).Places[0].ProcessId);
        Assert.Equal(["c"], Holders("Main"));
    }

    [Fact]
    public void Each_repository_has_queues_of_its_own_though_their_branches_share_a_name()
    {
        using var other = new SimulatedTestRepo();
        var second = other.Source.Open(other.Root, new("test", "test@localhost"));
        Join("a");

        Assert.Equal(1, Queues.Join(second, Main, "b", gate: null).Position);

        Assert.Equal(["a"], Holders());
        Assert.Equal(["b"], Assert.Single(Queues.Read(second)).Places.Select(p => p.Holder));
    }

    [Theory]
    [InlineData("not json")]
    [InlineData("")]
    [InlineData("\0\0\0\0\0\0\0\0")]
    [InlineData("null")]
    [InlineData("{}")]
    [InlineData("""{ "places": [ null ] }""")]
    [InlineData("""{ "places": [ { "holder": "a", "processId": 1 } ] }""")]
    public void A_damaged_file_counts_as_empty_and_the_next_join_writes_a_good_one(string kept)
    {
        File.WriteAllText(Kept, kept);
        Assert.Empty(Queues.Read(Repository));

        Assert.Equal(1, Join("a"));
        Assert.Equal(2, Join("b"));
    }

    [Theory]
    [InlineData(MergeQueueFile.FileName)]
    [InlineData(MergeQueueFile.LockFileName)]
    public void A_file_or_lock_that_another_holds_is_an_error_and_never_an_empty_queue(string held)
    {
        Join("a");
        var store = new MergeQueueFile(_data, lockWait: TimeSpan.FromMilliseconds(100));

        using (new FileStream(Path.Combine(_data, held), FileMode.Open, FileAccess.ReadWrite, FileShare.None))
        {
            Assert.Throws<MergeQueueUnavailableException>(() => store.Join(Repository, Main, "b", gate: null));
        }

        Assert.Equal(["a"], Holders());
    }

    [Fact]
    public void The_head_is_the_first_of_any_queue_whose_process_lives_and_no_one_while_the_queues_cannot_be_read()
    {
        Left(("gone", Gone), ("TST-PL-1", Environment.ProcessId), ("behind", Environment.ProcessId));
        Join("elsewhere", "Main");
        bool Head(string? holder) => Queues.HeadsAQueue(Repository, holder);

        Assert.True(Head("tst-pl-1"));
        Assert.True(Head("elsewhere"));
        Assert.False(Head("behind"));
        Assert.False(Head("gone"));
        Assert.False(Head(null));

        using (new FileStream(Kept, FileMode.Open, FileAccess.ReadWrite, FileShare.None))
        {
            Assert.False(Head("TST-PL-1"));
        }
    }

    [Fact]
    public async Task A_leave_waits_for_a_busy_lock_and_is_not_lost()
    {
        Join("a");
        var repository = Repository;
        var store = new MergeQueueFile(_data, lockWait: TimeSpan.FromMilliseconds(50));
        Task left;

        using (new FileStream(Path.Combine(_data, MergeQueueFile.LockFileName), FileMode.Open, FileAccess.ReadWrite, FileShare.None))
        {
            left = Task.Run(() => store.Leave(repository, Main, "a"));
            await Task.Delay(300);
            Assert.False(left.IsCompleted);
        }

        await left.WaitAsync(Soon);
        Assert.Empty(Holders());
    }
}
