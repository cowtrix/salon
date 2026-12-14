using System.ComponentModel;
using Microsoft.Extensions.Logging.Abstractions;
using Salon.Engine;
using Salon.Engine.Tests;

namespace Salon.Host.Tests;

public sealed class FrictionHostTests : IDisposable
{
    private readonly SimulatedTestRepo _repo = new();
    private readonly FolderTaskFeed _tasks;
    private readonly string _key;
    private int _opened;

    public FrictionHostTests()
    {
        _tasks = _repo.Source.FeedOf(FixedRepositories.Of(_repo.Root, _repo.Source));
        _tasks.Refresh();
        _key = _tasks.Repositories.Single().Key;
    }

    public void Dispose()
    {
        _tasks.Dispose();
        _repo.Dispose();
    }

    private FrictionFeed Feed(Func<Exception?> failure) =>
        new(_tasks, new UsageFeed(_tasks, null, TimeProvider.System, TestEngine.Of<SpendingLimitFactory>(_repo.Source), dataFolder: null), NullLogger<FrictionFeed>.Instance, _repo.Source, _ =>
        {
            _opened++;
            return failure() is { } e ? throw e : _repo.Archive();
        });

    [Fact]
    public void A_repository_is_opened_once_however_often_its_friction_is_read()
    {
        var feed = Feed(() => null);

        Assert.NotNull(feed.OfRepository(_key));
        Assert.NotNull(feed.OfRepository(_key));
        Assert.NotNull(feed.OfTask(_key, "none"));

        Assert.Equal(1, _opened);
    }

    [Fact]
    public void A_repository_that_cannot_be_opened_gives_no_reading_and_is_tried_again()
    {
        Exception? failure = new GitException("not inside a git repository");
        var feed = Feed(() => failure);

        Assert.Null(feed.OfRepository(_key));
        failure = new Win32Exception("git was not found");
        Assert.Null(feed.OfTask(_key, "none"));
        failure = null;
        Assert.NotNull(feed.OfRepository(_key));

        Assert.Equal(3, _opened);
    }
}
