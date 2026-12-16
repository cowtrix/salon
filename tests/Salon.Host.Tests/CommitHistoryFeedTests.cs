using Microsoft.Extensions.Logging.Abstractions;
using Salon.Core;
using Salon.Engine;
using Salon.Engine.Tests;
using Salon.SourceControl;
using Salon.UI;

namespace Salon.Host.Tests;

/// <summary>The server's feed gives a repository's last commits as they stand at the last refresh.</summary>
public class CommitHistoryFeedTests : IDisposable
{
    private const string Key = "one";
    private readonly string _data = Path.Combine(Path.GetTempPath(), "salon-tests", "history-" + Guid.NewGuid().ToString("N")[..12]);
    private readonly SimulatedTestRepo _repo = new();
    private readonly ChangingList _list = new();

    private static string Node => WorldView.DeskNodeId(Key);

    public void Dispose()
    {
        _repo.Dispose();
        if (Directory.Exists(_data))
        {
            Directory.Delete(_data, recursive: true);
        }
    }

    private DeskFeed Feed(ISourceControl? history = null)
    {
        _list.Add(_repo, Key);
        var tasks = _repo.Source.FeedOf(_list);
        Until.True(() => { tasks.Refresh(); return tasks.LastTimes.Icon > TimeSpan.Zero; }, "the repository to be opened");
        return new DeskFeed(tasks, _data, NullLogger<DeskFeed>.Instance, new NothingHeld(), TestEngine.Of<CommitHistoryReader>(history ?? _repo.Source));
    }

    [Fact]
    public void A_new_commit_shows_first_with_the_address_it_names_and_the_page_is_told_once()
    {
        var feed = Feed();
        var before = feed.CommitHistory(Node)!;
        var raised = 0;
        feed.Changed += () => raised++;
        _repo.Write("src/new.txt", "new");
        _repo.Commit("salon: [SAL-TK-7 implement·1] Add a file");

        Assert.True(feed.Refresh());
        Assert.False(feed.Refresh());

        var history = feed.CommitHistory(Node)!;
        Assert.Equal(("salon: [SAL-TK-7 implement·1] Add a file", "SAL-TK-7"), (history[0].Subject, history[0].Address));
        Assert.Equal(before, history.Skip(1));
        Assert.Null(history[1].Address);
        Assert.Equal(1, raised);
    }

    [Fact]
    public void A_repository_that_cannot_be_read_keeps_what_was_read_and_does_not_stop_the_refresh()
    {
        var source = new Breaking(_repo.Source);
        var feed = Feed(source);
        var before = feed.CommitHistory(Node)!;
        source.Broken = true;

        feed.Refresh();

        Assert.Equal(before, feed.CommitHistory(Node));
    }

    /// <summary>A source control that opens nothing once <see cref="Broken"/>.</summary>
    private sealed class Breaking(ISourceControl inner) : ISourceControl
    {
        public bool Broken { get; set; }

        public IRepository Open(string folder, Signature author) =>
            Broken ? throw new SourceControlException("It cannot be read.") : inner.Open(folder, author);

        public bool BelongsToRepository(string folder) => inner.BelongsToRepository(folder);

        public IReadOnlyList<string> RepositoryVariables => inner.RepositoryVariables;
    }
}
