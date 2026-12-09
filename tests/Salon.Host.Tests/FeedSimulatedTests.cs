using System.Reflection;
using Microsoft.Extensions.Logging.Abstractions;
using Salon.Core;
using Salon.Engine;
using Salon.Engine.Tests;
using Salon.SourceControl;

namespace Salon.Host.Tests;

/// <summary>
/// A task archive over a given source control, in a type of its own: TestTierTests treats a whole type that holds
/// <c>new TaskArchive(</c> as a process starter, and this one starts none.
/// </summary>
internal static class SimulatedArchives
{
    public static TaskArchive ArchiveAt(this ISourceControl source, string path) => new TaskArchive(path, source);
}

public class FeedSimulatedTests
{
    private const string Document = "docs/salon/plans/TST-PL-1-first.md";

    private static readonly Address Plan = new("TST", "PL", 1);

    private static FolderTaskFeed Feed(SimulatedTestRepo repo, ISourceControl source) => new(
        new FixedRepositories(new ListedRepository("sim", repo.Root)),
        NullLogger<FolderTaskFeed>.Instance,
        open: source.ArchiveAt,
        sourceControl: source,
        isRepository: Directory.Exists);

    private static void Approved(SimulatedTestRepo repo)
    {
        repo.Write(Document, "# First\n\nTerritory: src/**\n\n- [ ] [[a]] One.\n- [ ] [[b]] Two.\n- [ ] [[c]] {after a, b; gate} Land.\n");
        repo.Commit("A plan");
        PlanApprovals.Approve(repo.Root, repo.Source, Plan, 1000, ["src/**"], TimeProvider.System);
    }

    [Fact]
    public void A_feed_reads_an_approved_plan_over_simulated_source_control()
    {
        using var repo = new SimulatedTestRepo();
        Approved(repo);
        var feed = Feed(repo, repo.Source);

        feed.Refresh();

        var plan = Assert.Single(feed.Plans).Plan;
        Assert.Equal(Plan, plan.Address);
        Assert.Equal(["a", "b", "c"], plan.Steps.Select(s => s.Letter));
    }

    /// <summary>
    /// A quiet refresh of one approved plan, after a first one, asks the repository for the plan's branch once
    /// (<c>ResolveBranch</c>) and for the commit checked out once (<c>Head</c>), and not whether a branch exists.
    /// </summary>
    [Fact]
    public void A_quiet_refresh_calls_the_repository_a_known_number_of_times()
    {
        using var repo = new SimulatedTestRepo();
        Approved(repo);
        var calls = new Dictionary<string, int>();
        var feed = Feed(repo, CountingSource.Over(repo.Source, calls));
        feed.Refresh();
        Assert.True(calls.GetValueOrDefault(nameof(IRepository.ResolveBranch)) > 0);
        calls.Clear();

        Assert.False(feed.Refresh());

        Assert.Equal(
            (1, 1, 0),
            (calls.GetValueOrDefault(nameof(IRepository.ResolveBranch)), calls.GetValueOrDefault(nameof(IRepository.Head)), calls.GetValueOrDefault(nameof(IRepository.BranchExists))));
    }

    private sealed class CountingSource(ISourceControl inner, Dictionary<string, int> calls) : ISourceControl
    {
        public static ISourceControl Over(ISourceControl inner, Dictionary<string, int> calls) => new CountingSource(inner, calls);

        public IRepository Open(string folder, Signature author)
        {
            var proxy = DispatchProxy.Create<IRepository, CountingRepository>();
            ((CountingRepository)(object)proxy).Set(inner.Open(folder, author), calls);
            return proxy;
        }
    }

    public class CountingRepository : DispatchProxy
    {
        private IRepository _inner = null!;
        private Dictionary<string, int> _calls = null!;

        internal void Set(IRepository inner, Dictionary<string, int> calls) => (_inner, _calls) = (inner, calls);

        protected override object? Invoke(MethodInfo? method, object?[]? args)
        {
            lock (_calls)
            {
                _calls[method!.Name] = _calls.GetValueOrDefault(method.Name) + 1;
            }

            try
            {
                return method!.Invoke(_inner, args);
            }
            catch (TargetInvocationException e) when (e.InnerException is not null)
            {
                System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(e.InnerException).Throw();
                throw;
            }
        }
    }
}
