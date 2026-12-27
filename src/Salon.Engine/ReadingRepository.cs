using System.Reflection;
using System.Runtime.ExceptionServices;
using Salon.SourceControl;

namespace Salon.Engine;

/// <summary>
/// The source control of one reader, made by <see cref="ReadingRepositoryFactory"/>. <see cref="Open"/> gives the same
/// repository for a folder and an author until <see cref="Forget"/>. That repository answers <c>BranchTips</c>,
/// <c>ResolveBranch</c> and <c>BranchExists</c> from one <c>BranchTips</c> call, and <c>Head</c> and
/// <c>AncestryRecords</c> once, until the reader forgets, and what commits answer from what all readers of the repository
/// share: see <see cref="ReadingRepository"/>.
/// </summary>
public sealed class RepositoryReader : ISourceControl
{
    private readonly ISourceControl _sourceControl;
    private readonly Func<string, CommitAnswers> _shared;
    private readonly Lock _lock = new();
    private readonly Dictionary<(string Folder, Signature Author), IRepository> _opened = [];
    private long _forgotten;

    internal RepositoryReader(ISourceControl sourceControl, Func<string, CommitAnswers> shared) =>
        (_sourceControl, _shared) = (sourceControl, shared);

    public IReadOnlyList<string> RepositoryVariables => _sourceControl.RepositoryVariables;

    /// <summary>How often this reader has forgotten: what was asked before the last time is not fresh.</summary>
    internal long Forgotten => Interlocked.Read(ref _forgotten);

    public bool BelongsToRepository(string folder) => _sourceControl.BelongsToRepository(folder);

    public IRepository Open(string folder, Signature author)
    {
        IRepository? held;
        long asked;
        lock (_lock)
        {
            asked = _forgotten;
            _opened.TryGetValue((folder, author), out held);
        }

        // A folder that is gone, or is in no repository any more, is opened again so that it throws as it would.
        if (held is not null && _sourceControl.BelongsToRepository(folder))
        {
            return held;
        }

        var inner = _sourceControl.Open(folder, author);
        var opened = ReadingRepository.Over(inner, _shared(inner.MainRootFolder), this);
        lock (_lock)
        {
            if (_forgotten == asked)
            {
                // Another may have opened it meanwhile: both are given that one.
                if (_opened.TryGetValue((folder, author), out var first) && !ReferenceEquals(first, held))
                {
                    return first;
                }

                _opened[(folder, author)] = opened;
            }
        }

        return opened;
    }

    /// <summary>
    /// Forgets the branch tips and the head of every repository this reader opened, those still held too, and the
    /// repositories themselves. It asks git nothing, and leaves the commit answers and other readers alone.
    /// </summary>
    public void Forget()
    {
        lock (_lock)
        {
            Interlocked.Increment(ref _forgotten);
            _opened.Clear();
        }
    }
}

/// <summary>
/// A repository as one reader reads it. A commit's id stands for what it holds, so an answer of <c>ReadFileAt</c>,
/// which <c>ReadFilesAt</c> gives and keeps for many files at once, <c>FileExistsAt</c>, <c>ListFilesAt</c>, <c>ListFilesUnder</c>, <c>IsAncestor</c> or <c>PathsChanged</c> for full
/// commit ids is kept past the reader's forgetting and shared (<see cref="CommitAnswers"/>). An answer of null, false or
/// empty says as much of a commit that is not there yet, so it is kept only where every commit asked about was known to
/// be there before the question. An answer of <c>Behind</c> is kept by the ids asked about, a few at most and only where
/// all of them were there, and is given again only while they are. git can be told to put another commit in the place of
/// one, so all these answers are dropped when <c>AncestryRecords</c> differs. Every other call goes through. git is never
/// called under a lock.
/// </summary>
// Public because DispatchProxy cannot build a proxy over a type it cannot see.
public class ReadingRepository : DispatchProxy
{
    private readonly Lock _lock = new();
    private IRepository _inner = null!;
    private CommitAnswers _commits = null!;
    private RepositoryReader _reader = null!;
    private long _fresh;
    private string? _head;
    private IReadOnlyDictionary<string, string>? _tips;
    private RecordedAnswers? _recorded;

    /// <summary>The commits git has said are there since the reader last forgot.</summary>
    private readonly HashSet<string> _seen = new(StringComparer.OrdinalIgnoreCase);

    internal static IRepository Over(IRepository inner, CommitAnswers commits, RepositoryReader reader)
    {
        var proxy = Create<IRepository, ReadingRepository>();
        var reading = (ReadingRepository)(object)proxy;
        (reading._inner, reading._commits, reading._reader) = (inner, commits, reader);
        return proxy;
    }

    protected override object? Invoke(MethodInfo? targetMethod, object?[]? args)
    {
        var method = targetMethod!;
        switch (method.Name)
        {
            case nameof(IRepository.ResolveBranch):
                var branch = (string)args![0]!;
                return Tips().TryGetValue(branch, out var tip) ? tip : throw new SourceControlException($"There is no branch '{branch}'.");
            case nameof(IRepository.BranchExists):
                return Tips().ContainsKey((string)args![0]!);
            case nameof(IRepository.BranchTips):
                return Tips();
            case nameof(IRepository.Head):
                return Head();
            case nameof(IRepository.AncestryRecords):
                return Recorded().Records;
            case nameof(IRepository.ReadFileAt):
            case nameof(IRepository.FileExistsAt):
            case nameof(IRepository.ListFilesAt):
            case nameof(IRepository.ListFilesUnder):
                return IsCommitId(args![0]) ? OfCommits(method, args, [(string)args[0]!], Recorded().Documents) : Call(method, args);
            case nameof(IRepository.IsAncestor):
            case nameof(IRepository.PathsChanged):
                return IsCommitId(args![0]) && IsCommitId(args[1])
                    ? OfCommits(method, args, [(string)args[0]!, (string)args[1]!], Recorded().Pairs)
                    : Call(method, args);
            case nameof(IRepository.ReadFilesAt):
                return ReadFilesAt((IReadOnlyList<(string Commit, string Path)>)args![0]!);
            case nameof(IRepository.Present):
                return Present((IReadOnlyCollection<string>)args![0]!);
            case nameof(IRepository.Behind):
                return Behind((IReadOnlyCollection<string>)args![0]!);
            default:
                return Call(method, args);
        }
    }

    private static bool IsCommitId(object? name) => name is string { Length: 40 } id && id.All(char.IsAsciiHexDigit);

    private object? OfCommits(MethodInfo method, object?[] args, string[] commits, KeptAnswers kept)
    {
        var question = (method.Name, (string)args[0]!, (string)args[1]!);
        if (kept.TryGet(question, out var answer))
        {
            return answer;
        }

        // Seen before the question, not after: a commit that arrives in between would have the "no" of its absence kept.
        var unknown = commits.Where(commit => !_commits.IsThere(commit)).ToArray();
        answer = Call(method, args);

        // PathsChanged throws for a commit that is not there, so whatever it answers is of commits that are.
        if (method.Name == nameof(IRepository.PathsChanged) || answer is not (null or false or IReadOnlyCollection<string> { Count: 0 }))
        {
            _commits.There(commits);
            kept.Keep(question, answer);
        }
        else if (unknown.Length == 0)
        {
            kept.Keep(question, answer);
        }
        else
        {
            // Not kept this time: the next time it is asked, what is there now is known to be there.
            _commits.There(unknown.Where(_inner.HasCommit));
        }

        return answer;
    }

    // Kept as ReadFileAt's answers are, under its name, so that either finds what the other asked.
    private IReadOnlyList<string?> ReadFilesAt(IReadOnlyList<(string Commit, string Path)> files)
    {
        var answers = new string?[files.Count];
        if (files.Count == 0)
        {
            return answers;
        }

        var kept = Recorded().Documents;
        var rest = new List<int>();
        for (var index = 0; index < files.Count; index++)
        {
            var (commit, path) = files[index];
            if (IsCommitId(commit) && kept.TryGet((nameof(IRepository.ReadFileAt), commit, path), out var held))
            {
                answers[index] = (string?)held;
            }
            else
            {
                rest.Add(index);
            }
        }

        if (rest.Count == 0)
        {
            return answers;
        }

        // Seen before the question, as in OfCommits.
        var unknown = rest.Select(index => files[index].Commit).Where(commit => IsCommitId(commit) && !_commits.IsThere(commit))
            .ToHashSet(StringComparer.OrdinalIgnoreCase);
        var read = _inner.ReadFilesAt([.. rest.Select(index => files[index])]);
        var absent = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var (index, text) in rest.Zip(read))
        {
            var (commit, path) = files[index];
            answers[index] = text;
            if (!IsCommitId(commit))
            {
                continue;
            }

            if (text is not null)
            {
                _commits.There([commit]);
            }
            else if (unknown.Contains(commit))
            {
                absent.Add(commit);
                continue;
            }

            kept.Keep((nameof(IRepository.ReadFileAt), commit, path), text);
        }

        // Asked of all at once: HasCommit would start git for each. A commit another of its files was read at is known.
        absent.RemoveWhere(_commits.IsThere);
        if (absent.Count > 0)
        {
            Present(absent);
        }

        return answers;
    }

    private IReadOnlySet<string> Present(IReadOnlyCollection<string> commits)
    {
        long asked;
        lock (_lock)
        {
            asked = Fresh();
        }

        var present = _inner.Present(commits);
        _commits.There(present);
        lock (_lock)
        {
            if (Fresh() == asked)
            {
                _seen.UnionWith(present);
            }
        }

        return present;
    }

    private IReadOnlySet<string> Behind(IReadOnlyCollection<string> commits)
    {
        if (commits.Count == 0 || !commits.All(IsCommitId))
        {
            return _inner.Behind(commits);
        }

        var ids = commits.Select(id => id.ToLowerInvariant()).Distinct().Order(StringComparer.Ordinal).ToArray();
        var question = (nameof(IRepository.Behind), string.Join(' ', ids), "");
        var histories = Recorded().Histories;
        if (histories.TryGet(question, out var kept))
        {
            string[] unseen;
            lock (_lock)
            {
                Fresh();
                unseen = [.. ids.Where(id => !_seen.Contains(id))];
            }

            // A commit pruned since is passed over now, and what lay behind it alone with it.
            if (unseen.Length == 0 || Present(unseen).Count == unseen.Length)
            {
                return (IReadOnlySet<string>)kept!;
            }
        }

        var behind = _inner.Behind(ids);

        // A commit is behind itself, so one that was passed over is not in the answer.
        if (ids.All(behind.Contains))
        {
            _commits.There(ids);
            histories.Keep(question, behind);
        }

        return behind;
    }

    private RecordedAnswers Recorded()
    {
        long asked;
        lock (_lock)
        {
            asked = Fresh();
            if (_recorded is not null)
            {
                return _recorded;
            }
        }

        // Read before anything is asked under it: what changes after this is found the next time.
        var recorded = _commits.Under(_inner.AncestryRecords());
        lock (_lock)
        {
            if (Fresh() == asked)
            {
                _recorded = recorded;
            }
        }

        return recorded;
    }

    private string Head()
    {
        long asked;
        lock (_lock)
        {
            asked = Fresh();
            if (_head is not null)
            {
                return _head;
            }
        }

        var head = _inner.Head();
        _commits.There([head]);
        lock (_lock)
        {
            // Not kept where the reader forgot while git was answering.
            if (Fresh() == asked)
            {
                _head = head;
                _seen.Add(head);
            }
        }

        return head;
    }

    private IReadOnlyDictionary<string, string> Tips()
    {
        long asked;
        lock (_lock)
        {
            asked = Fresh();
            if (_tips is not null)
            {
                return _tips;
            }
        }

        var tips = _inner.BranchTips();
        _commits.There(tips.Values);
        lock (_lock)
        {
            if (Fresh() == asked)
            {
                _tips = tips;
            }
        }

        return tips;
    }

    // Under _lock: drops what was asked before the reader last forgot.
    private long Fresh()
    {
        var forgotten = _reader.Forgotten;
        if (forgotten != _fresh)
        {
            (_fresh, _head, _tips, _recorded) = (forgotten, null, null, null);
            _seen.Clear();
        }

        return forgotten;
    }

    private object? Call(MethodInfo method, object?[]? args)
    {
        try
        {
            return method.Invoke(_inner, args);
        }
        catch (TargetInvocationException e) when (e.InnerException is not null)
        {
            ExceptionDispatchInfo.Capture(e.InnerException).Throw();
            throw;
        }
    }
}

/// <summary>The answers about the commits of one repository, shared by all who read it, and in no file.</summary>
internal sealed class CommitAnswers
{
    /// <summary>
    /// Most answers of reads of a commit's files that are kept, oldest out first. A plan costs up to four (its document
    /// at its tip and at the branch it lands into, in either place it may be) and a refresh also lists the plan folder.
    /// More plans than 512 holds cost no more in a first refresh, which judges them from what it was answered and not
    /// from what is kept.
    /// </summary>
    internal const int MostDocuments = 512;

    /// <summary>
    /// Most answers of <c>IsAncestor</c> and <c>PathsChanged</c> that are kept. What has landed is asked for each squash
    /// ever made against each commit in question, so these run far past the documents.
    /// </summary>
    internal const int MostHistory = 100_000;

    /// <summary>
    /// Most answers of <c>Behind</c> that are kept, each as long as a history. What has landed asks three at each head:
    /// of the head, and of what two sets of squashes carried.
    /// </summary>
    internal const int MostHistories = 8;

    private const int MostThere = 200_000;

    private readonly Lock _lock = new();
    private readonly HashSet<string> _there = new(StringComparer.OrdinalIgnoreCase);
    private RecordedAnswers? _recorded;

    /// <summary>
    /// What is kept under these records. Under others it starts empty, and who still holds the old one keeps its late
    /// answers there.
    /// </summary>
    public RecordedAnswers Under(string records)
    {
        lock (_lock)
        {
            if (_recorded?.Records != records)
            {
                _recorded = new(records, new(MostDocuments), new(MostHistory), new(MostHistories));
            }

            return _recorded;
        }
    }

    public bool IsThere(string commit)
    {
        lock (_lock)
        {
            return _there.Contains(commit);
        }
    }

    public void There(IEnumerable<string> commits)
    {
        // Enumerated before the lock: it may ask git.
        var found = commits.ToArray();
        lock (_lock)
        {
            if (_there.Count + found.Length > MostThere)
            {
                _there.Clear();
            }

            _there.UnionWith(found);
        }
    }
}

/// <param name="Records">What <c>AncestryRecords</c> said when these were begun.</param>
/// <param name="Documents">The answers of reads of a commit's files.</param>
/// <param name="Pairs">The answers of <c>IsAncestor</c> and <c>PathsChanged</c>.</param>
/// <param name="Histories">The answers of <c>Behind</c>.</param>
internal sealed record RecordedAnswers(string Records, KeptAnswers Documents, KeptAnswers Pairs, KeptAnswers Histories);

/// <summary>A number of answers, the oldest dropped first.</summary>
internal sealed class KeptAnswers(int most)
{
    private readonly Lock _lock = new();
    private readonly Dictionary<(string Read, string First, string Second), object?> _answers = [];
    private readonly Queue<(string Read, string First, string Second)> _order = new();

    public bool TryGet((string Read, string First, string Second) question, out object? answer)
    {
        lock (_lock)
        {
            return _answers.TryGetValue(question, out answer);
        }
    }

    public void Keep((string Read, string First, string Second) question, object? answer)
    {
        lock (_lock)
        {
            // Two who asked at once both come here; the question is in the order once.
            if (!_answers.TryAdd(question, answer))
            {
                return;
            }

            _order.Enqueue(question);
            while (_answers.Count > most)
            {
                _answers.Remove(_order.Dequeue());
            }
        }
    }
}
