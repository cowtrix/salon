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

    /// <summary>Writes the queue of <see cref="Main"/> as other processes left it.</summary>
    private void Left(params (string Holder, int ProcessId)[] places)
    {
        var root = JsonSerializer.Serialize(Path.GetFullPath(Repository.MainRootFolder));
        var written = places.Select(p => $$"""{ "repository": {{root}}, "branch": "{{Main}}", "holder": "{{p.Holder}}", "processId": {{p.ProcessId}} }""");
        File.WriteAllText(Kept, $$"""{ "places": [ {{string.Join(", ", written)}} ] }""");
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
