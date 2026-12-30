using System.Reflection;
using Microsoft.Extensions.Logging.Abstractions;
using Salon.Core;
using Salon.Engine;
using Salon.Engine.Tests;
using Salon.SourceControl;

namespace Salon.Host.Tests;

/// <summary>A source control whose repositories count each call made to them by name, in <c>calls</c>.</summary>
/// <param name="calling">Told the name of each call to a repository before it is made, for a test that acts between two.</param>
internal sealed class CountingSource(ISourceControl inner, Dictionary<string, int> calls, Action<string>? calling) : ISourceControl
{
    public static ISourceControl Over(ISourceControl inner, Dictionary<string, int> calls, Action<string>? calling = null) => new CountingSource(inner, calls, calling);

    public IRepository Open(string folder, Signature author)
    {
        lock (calls)
        {
            calls[nameof(Open)] = calls.GetValueOrDefault(nameof(Open)) + 1;
        }

        var proxy = DispatchProxy.Create<IRepository, CountingRepository>();
        ((CountingRepository)(object)proxy).Set(inner.Open(folder, author), calls, calling);
        return proxy;
    }

    public bool BelongsToRepository(string folder) => inner.BelongsToRepository(folder);

    public IReadOnlyList<string> RepositoryVariables => inner.RepositoryVariables;
}

public class CountingRepository : DispatchProxy
{
    private IRepository _inner = null!;
    private Dictionary<string, int> _calls = null!;
    private Action<string>? _calling;

    internal void Set(IRepository inner, Dictionary<string, int> calls, Action<string>? calling) => (_inner, _calls, _calling) = (inner, calls, calling);

    private void Count(string call) => _calls[call] = _calls.GetValueOrDefault(call) + 1;

    protected override object? Invoke(MethodInfo? method, object?[]? args)
    {
        _calling?.Invoke(method!.Name);
        lock (_calls)
        {
            Count(method!.Name);
            if (method.Name is nameof(IRepository.ReadFileAt) or nameof(IRepository.IsAncestor))
            {
                Count($"{method.Name} {args![0]} {args[1]}");
            }
            else if (method.Name == nameof(IRepository.ReadFilesAt))
            {
                // Each file asked for, under one name whichever question asked.
                foreach (var (commit, path) in (IReadOnlyList<(string Commit, string Path)>)args![0]!)
                {
                    Count($"{nameof(IRepository.ReadFileAt)} {commit} {path}");
                }
            }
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

/// <summary>A feed over a simulated repository holding one approved plan.</summary>
internal static class SimulatedFeeds
{
    public const string Document = "docs/salon/plans/TST-PL-1-first.md";

    public static readonly Address Plan = new("TST", "PL", 1);

    public const string PlanText = "# First\n\nTerritory: src/**\n\n- [ ] [[a]] One.\n- [ ] [[b]] Two.\n- [ ] [[c]] {after a, b; gate} Land.\n";

    public static FolderTaskFeed Feed(SimulatedTestRepo repo, ISourceControl source, TimeProvider? time = null) => new(
        new FixedRepositories(new ListedRepository("sim", repo.Root)),
        NullLogger<FolderTaskFeed>.Instance,
        source,
        TestEngine.Of<OutsideMet>(source),
        TestEngine.Of<PlanActivityReading>(source),
        time ?? TimeProvider.System,
        dataFolder: null,
        TestEngine.Of<SpendingLimitFactory>(source, time),
        pauses: data => new PauseFile(data),
        queues: data => new MergeQueueFile(data),
        readers: TestEngine.Of<ReadingRepositoryFactory>(source),
        TestEngine.Of<TaskRecordsFactory>(source),
        open: source.ArchiveAt,
        isRepository: Directory.Exists);

    public static void Approved(SimulatedTestRepo repo)
    {
        repo.Write(Document, PlanText);
        repo.Commit("A plan");
        PlanApprovals.Approve(repo.Root, repo.Source, Plan, 1000, ["src/**"], TimeProvider.System);
    }

    public static int Count(Dictionary<string, int> calls, string call) => calls.GetValueOrDefault(call);
}
