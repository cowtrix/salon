using Salon.Core;
using Salon.Engine;

namespace Salon.Engine.Tests;

/// <summary>The queue's files as a write lost to a sudden stop leaves them: nothing but 0x00 bytes. No process is started.</summary>
public sealed class LostQueueFileTests : IDisposable
{
    private static readonly TimeSpan Soon = TimeSpan.FromSeconds(30);

    private readonly string _data = Path.Combine(Path.GetTempPath(), "salon-tests", "lost-" + Guid.NewGuid().ToString("N")[..12]);
    private readonly string _repository = Path.Combine(Path.GetTempPath(), "salon-tests", "a-repository");

    public LostQueueFileTests() => Directory.CreateDirectory(_data);

    public void Dispose() => Directory.Delete(_data, recursive: true);

    private ResourceQueue Queue => new(_data, ResourceBudget.Of(1000, 4), TimeProvider.System);

    private static ResourceRequest Request => new("a", "t1", "build", new Dictionary<string, int> { [ResourceNames.Memory] = 1, [ResourceNames.Processors] = 1 }, () => false);

    private void Zeroed(string name, int length = 512) => File.WriteAllBytes(Path.Combine(_data, name), new byte[length]);

    [Theory]
    [InlineData(1)]
    [InlineData(100_000)]
    public async Task A_resource_queue_of_only_zero_bytes_is_empty_and_takes_a_claim(int length)
    {
        Zeroed(ResourceQueue.FileName, length);
        var queue = Queue;

        var state = queue.Read();
        Assert.Empty(state.Claims);
        Assert.Empty(state.Waiters);

        using var claim = await queue.ClaimAsync(Request).WaitAsync(Soon);
        Assert.Equal([claim.Id], queue.Read().Claims.Select(c => c.Id));
    }

    [Theory]
    [InlineData("")]
    [InlineData("\0\0\0\0{}")]
    public async Task A_resource_queue_that_is_empty_or_has_text_after_zero_bytes_is_still_refused(string text)
    {
        var queue = Queue;
        File.WriteAllText(queue.FilePath, text);

        Assert.Contains(queue.FilePath, Assert.Throws<ResourceQueueException>(() => queue.Read()).Message);
        Assert.Contains(queue.FilePath, (await Assert.ThrowsAsync<ResourceQueueException>(() => queue.ClaimAsync(Request))).Message);
        Assert.Equal(text, File.ReadAllText(queue.FilePath));
    }

    [Fact]
    public void Runs_of_only_zero_bytes_are_none_and_take_a_run()
    {
        Zeroed(CommandRuns.FileName);
        var runs = new CommandRuns(_data);
        Assert.Empty(runs.Of(_repository, "build"));

        runs.Record(_repository, "build", new MeasuredRun(7, 0, 1));

        Assert.Equal([new MeasuredRun(7, 0, 1)], runs.Of(_repository, "build"));
    }

    [Fact]
    public void A_store_of_passes_of_only_zero_bytes_is_empty_and_takes_a_pass()
    {
        Zeroed(UnchangedPassStore.FileName);
        var store = new UnchangedPassStore(_data);
        var before = store.Of(_repository);
        Assert.NotNull(before);
        Assert.Empty(before);

        UnchangedPassStore.Keep(_data, _repository, "test", ["A.B"], "c1", "t", TimeProvider.System);

        Assert.Equal("A.B", Assert.Single(store.Of(_repository)!).Test);
    }

    [Fact]
    public async Task Turns_of_only_zero_bytes_are_none_and_take_a_turn()
    {
        Zeroed(CheckTurn.FileName);
        var waited = false;
        using var first = new CheckTurn(_data, () => waited = true);
        await first.TakeAsync(_repository, "build", () => false, default).WaitAsync(Soon);
        Assert.False(waited);

        // The next to ask reads the turn that was written.
        var waits = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        using var second = new CheckTurn(_data, () => waits.TrySetResult());
        var taken = second.TakeAsync(_repository, "build", () => false, default);
        await waits.Task.WaitAsync(Soon);
        first.Dispose();
        await taken.WaitAsync(Soon);
    }
}
