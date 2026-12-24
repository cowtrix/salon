using System.Reflection;
using Salon.SourceControl;

namespace Salon.Host;

/// <summary>
/// A repository that answers <c>ResolveBranch</c> and <c>BranchExists</c> from one <c>BranchTips</c> call, and <c>Head</c>
/// once, until <see cref="Forget"/> is called, so that what a reading asks of it in several places costs one call. What
/// a commit holds never changes, so an answer of <c>ReadFileAt</c>, <c>FileExistsAt</c>, <c>ListFilesAt</c> or
/// <c>ListFilesUnder</c> for a full commit id is kept past <see cref="Forget"/>, up to <see cref="MostKept"/> answers.
/// Every other call goes through.
/// </summary>
// Public because DispatchProxy cannot build a proxy over a type it cannot see.
public class ReadingRepository : DispatchProxy
{
    private static readonly HashSet<string> ReadsOfCommit =
        [nameof(IRepository.ReadFileAt), nameof(IRepository.FileExistsAt), nameof(IRepository.ListFilesAt), nameof(IRepository.ListFilesUnder)];

    /// <summary>
    /// Most answers of reads of a commit that are kept, oldest out first. A plan costs two (its document at its tip and at
    /// the branch it lands into) and a refresh also lists the plan folder, so 512 holds the plans of a large repository
    /// several times over.
    /// </summary>
    internal const int MostKept = 512;

    private readonly object _lock = new();
    private readonly Dictionary<string, object?> _answers = [];
    private readonly Dictionary<string, object?> _commits = [];
    private readonly Queue<string> _order = new();
    private IReadOnlyDictionary<string, string>? _tips;
    private IRepository _inner = null!;

    internal static IRepository Over(IRepository inner)
    {
        var proxy = Create<IRepository, ReadingRepository>();
        ((ReadingRepository)(object)proxy)._inner = inner;
        return proxy;
    }

    /// <summary>Makes the next call of each kind go to the repository.</summary>
    internal static void Forget(IRepository repository)
    {
        if (repository is ReadingRepository reading)
        {
            lock (reading._lock)
            {
                reading._answers.Clear();
                reading._tips = null;
            }
        }
    }

    protected override object? Invoke(MethodInfo? method, object?[]? args)
    {
        switch (method!.Name)
        {
            case nameof(IRepository.ResolveBranch) or nameof(IRepository.BranchExists):
                var tips = Tips();
                var branch = (string)args![0]!;
                if (method.Name == nameof(IRepository.BranchExists))
                {
                    return tips.ContainsKey(branch);
                }

                return tips.TryGetValue(branch, out var tip) ? tip : throw new SourceControlException($"There is no branch '{branch}'.");
            case nameof(IRepository.Head):
                lock (_lock)
                {
                    if (_answers.TryGetValue(nameof(IRepository.Head), out var head))
                    {
                        return head;
                    }

                    return _answers[nameof(IRepository.Head)] = Call(method, args);
                }

            case var read when ReadsOfCommit.Contains(read) && IsCommitId((string)args![0]!):
                var asked = $"{read}:{string.Join('|', args)}";
                lock (_lock)
                {
                    if (_commits.TryGetValue(asked, out var kept))
                    {
                        return kept;
                    }

                    var answer = Call(method, args);
                    if (_order.Count >= MostKept)
                    {
                        _commits.Remove(_order.Dequeue());
                    }

                    _order.Enqueue(asked);
                    return _commits[asked] = answer;
                }

            default:
                return Call(method, args);
        }
    }

    /// <summary>A full commit id, which names the same commit for good, as a branch name or <c>HEAD</c> does not.</summary>
    private static bool IsCommitId(string name) => name.Length == 40 && name.All(char.IsAsciiHexDigit);

    private IReadOnlyDictionary<string, string> Tips()
    {
        lock (_lock)
        {
            return _tips ??= (IReadOnlyDictionary<string, string>)Call(typeof(IRepository).GetMethod(nameof(IRepository.BranchTips))!, null)!;
        }
    }

    private object? Call(MethodInfo method, object?[]? args)
    {
        try
        {
            return method.Invoke(_inner, args);
        }
        catch (TargetInvocationException e) when (e.InnerException is not null)
        {
            System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(e.InnerException).Throw();
            throw;
        }
    }
}
