using System.Reflection;
using Salon.Engine;
using Salon.Engine.Tests;
using Salon.SourceControl;

namespace Salon.Host.Tests;

public sealed class ReadingRepositoryTests : IDisposable
{
    private static readonly Signature Author = new("salon", "salon@localhost");

    private readonly SimulatedTestRepo _repo = new();
    private readonly Dictionary<string, int> _calls = [];

    public void Dispose() => _repo.Dispose();

    [Fact]
    public void The_same_ancestry_is_asked_of_git_once_however_many_read_it()
    {
        var older = _repo.Head();
        var newer = Commit("a.txt");
        var readers = new ReadingRepositoryFactory(CountingSource.Over(_repo.Source, _calls));
        var first = readers.Reader().Open(_repo.Root, Author);
        var second = readers.Reader().Open(_repo.Root, Author);

        Assert.True(first.IsAncestor(older, newer));
        Assert.True(second.IsAncestor(older, newer));
        Assert.False(first.IsAncestor(newer, older));
        Assert.False(second.IsAncestor(newer, older));

        Assert.Equal(1, SimulatedFeeds.Count(_calls, $"IsAncestor {older} {newer}"));
        Assert.Equal(1, SimulatedFeeds.Count(_calls, $"IsAncestor {newer} {older}"));
    }

    [Fact]
    public void A_commit_that_arrives_after_a_question_about_it_is_not_still_answered_as_missing()
    {
        var older = _repo.Head();
        var newer = Commit("a.txt");
        var source = new LateSource(_repo.Source, newer);
        var repository = new ReadingRepositoryFactory(source).Reader().Open(_repo.Root, Author);

        // It arrives as soon as the first question has been answered without it, so before anything asks whether it is there.
        source.ArrivesAfterNextQuestion();
        Assert.Null(repository.ReadFileAt(newer, "a.txt"));
        Assert.Equal("a.txt\n", repository.ReadFileAt(newer, "a.txt"));

        source.Gone();
        source.ArrivesAfterNextQuestion();
        var other = new ReadingRepositoryFactory(source).Reader().Open(_repo.Root, Author);
        Assert.False(other.IsAncestor(older, newer));
        Assert.True(other.IsAncestor(older, newer));
    }

    [Fact]
    public void A_commit_that_arrives_after_many_files_were_read_at_it_is_not_still_answered_as_missing()
    {
        var older = _repo.Head();
        var newer = Commit("a.txt");
        var source = new LateSource(_repo.Source, newer);
        var repository = new ReadingRepositoryFactory(source).Reader().Open(_repo.Root, Author);
        (string, string)[] files = [(newer, "a.txt"), (older, "a.txt")];

        source.ArrivesAfterNextQuestion();
        Assert.Equal([null, null], repository.ReadFilesAt(files));

        Assert.Equal(["a.txt\n", null], repository.ReadFilesAt(files));
    }

    [Fact]
    public void A_file_read_alone_or_with_others_is_asked_of_git_once()
    {
        var first = Commit("a.txt");
        var second = Commit("b.txt");
        var repository = new ReadingRepositoryFactory(CountingSource.Over(_repo.Source, _calls)).Reader().Open(_repo.Root, Author);
        // Which tells the reader that the newer commit is there, so that a missing file of it is kept.
        Assert.Equal(second, repository.Head());

        Assert.Equal("a.txt\n", repository.ReadFileAt(first, "a.txt"));
        Assert.Equal(["a.txt\n", "b.txt\n", null], repository.ReadFilesAt([(first, "a.txt"), (second, "b.txt"), (second, "c.txt")]));
        Assert.Equal("b.txt\n", repository.ReadFileAt(second, "b.txt"));
        Assert.Null(repository.ReadFileAt(second, "c.txt"));

        Assert.All([$"{first} a.txt", $"{second} b.txt", $"{second} c.txt"], file => Assert.Equal(1, SimulatedFeeds.Count(_calls, $"ReadFileAt {file}")));
    }

    [Fact]
    public void A_branch_moved_by_git_is_seen_once_the_reader_forgets()
    {
        var reader = new ReadingRepositoryFactory(_repo.Source).Reader();
        var repository = reader.Open(_repo.Root, Author);
        var branch = repository.CheckedOutBranch()!;
        Assert.Equal(_repo.Head(), repository.ResolveBranch(branch));
        Assert.Equal(_repo.Head(), repository.Head());

        var moved = Commit("a.txt");
        reader.Forget();

        Assert.Equal(moved, repository.ResolveBranch(branch));
        Assert.Equal(moved, repository.Head());
    }

    [Theory]
    [InlineData(nameof(IRepository.BranchTips))]
    [InlineData(nameof(IRepository.Head))]
    public async Task What_was_being_asked_when_the_reader_forgot_is_asked_again(string call)
    {
        using var held = new HeldSource(_repo.Source, call);
        var reader = new ReadingRepositoryFactory(held).Reader();
        var repository = reader.Open(_repo.Root, Author);
        var branch = _repo.Source.Open(_repo.Root, Author).CheckedOutBranch()!;
        string Read() => call == nameof(IRepository.Head) ? repository.Head() : repository.ResolveBranch(branch);
        var before = _repo.Head();

        // git has answered but the answer has not come back when the branch moves and the reader forgets.
        var under = Task.Run(Read);
        held.WaitUntilAsked();
        var moved = Commit("a.txt");
        reader.Forget();
        // Something else is read after the forgetting and before the late answer is in, as in a plan round.
        _ = call == nameof(IRepository.Head) ? repository.BranchExists(branch).ToString() : repository.Head();
        held.Answer();

        Assert.Equal(before, await under);
        Assert.Equal(moved, Read());
    }

    [Fact]
    public async Task A_reader_does_not_wait_on_another_readers_call_to_git()
    {
        var older = _repo.Head();
        var newer = Commit("a.txt");
        using var held = new HeldSource(_repo.Source, nameof(IRepository.IsAncestor));
        var readers = new ReadingRepositoryFactory(held);
        var reader = readers.Reader();
        var repository = reader.Open(_repo.Root, Author);

        var under = Task.Run(() => repository.IsAncestor(older, newer));
        held.WaitUntilAsked();

        // Both come back while the call above is still held: the same repository, and another reader's.
        Assert.Equal("a.txt\n", repository.ReadFileAt(newer, "a.txt"));
        Assert.Equal(newer, readers.Reader().Open(_repo.Root, Author).Head());
        Assert.False(under.IsCompleted);

        held.Answer();
        Assert.True(await under);
    }

    [Fact]
    public async Task Two_who_open_a_folder_at_once_are_given_one_repository()
    {
        using var source = new TogetherSource(_repo.Source);
        var reader = new ReadingRepositoryFactory(source).Reader();

        var first = Task.Run(() => reader.Open(_repo.Root, Author));
        var second = Task.Run(() => reader.Open(_repo.Root, Author));

        Assert.Same(await first, await second);
    }

    [Fact]
    public void Kept_ancestry_is_asked_again_once_its_records_change_or_a_commit_of_it_is_gone()
    {
        var older = _repo.Head();
        var newer = Commit("a.txt");
        var (records, gone, asked) = ("", false, 0);
        var source = new Standing(_repo.Source, (method, _, call) =>
        {
            asked += method.Name is nameof(IRepository.IsAncestor) or nameof(IRepository.Behind) ? 1 : 0;
            return method.Name == nameof(IRepository.AncestryRecords) ? records
                : gone && method.Name is nameof(IRepository.Present) or nameof(IRepository.Behind) ? new HashSet<string>()
                : call();
        });
        var reader = new ReadingRepositoryFactory(source).Reader();
        IReadOnlySet<string> Ask()
        {
            reader.Forget();
            var repository = reader.Open(_repo.Root, Author);
            Assert.True(repository.IsAncestor(older, newer));
            return repository.Behind([newer]);
        }

        Ask();
        Assert.Contains(older, Ask());
        Assert.Equal(2, asked);

        records = "a graft";
        Ask();
        Assert.Equal(4, asked);

        gone = true;
        Assert.Empty(Ask());
    }

    [Fact]
    public void Kept_reads_of_files_are_asked_again_only_once_the_records_of_ancestry_change()
    {
        var commit = Commit("src/a.txt");
        var (records, asked) = ("", 0);
        var source = new Standing(_repo.Source, (method, _, call) =>
        {
            asked += method.Name is nameof(IRepository.ReadFileAt) or nameof(IRepository.ReadFilesAt) or nameof(IRepository.ListFilesAt) ? 1 : 0;
            return method.Name == nameof(IRepository.AncestryRecords) ? records : call();
        });
        var reader = new ReadingRepositoryFactory(source).Reader();
        void Ask()
        {
            reader.Forget();
            var repository = reader.Open(_repo.Root, Author);
            Assert.Equal(["src/a.txt\n"], repository.ReadFilesAt([(commit, "src/a.txt")]));
            Assert.Equal("src/a.txt\n", repository.ReadFileAt(commit, "src/a.txt"));
            Assert.Contains("src/a.txt", repository.ListFilesAt(commit, "src"));
        }

        Ask();
        Ask();
        Assert.Equal(2, asked);

        records = "a replaced commit";
        Ask();
        Assert.Equal(4, asked);
    }

    private string Commit(string file)
    {
        _repo.Write(file, file + "\n");
        _repo.Commit(file);
        return _repo.Head();
    }

    /// <summary>A source control whose <c>Open</c> answers only once two are in it.</summary>
    private sealed class TogetherSource(ISourceControl inner) : ISourceControl, IDisposable
    {
        private readonly Barrier _both = new(2);

        public IReadOnlyList<string> RepositoryVariables => inner.RepositoryVariables;

        public bool BelongsToRepository(string folder) => inner.BelongsToRepository(folder);

        public IRepository Open(string folder, Signature author)
        {
            Assert.True(_both.SignalAndWait(TimeSpan.FromMinutes(1)), "Only one opened.");
            return inner.Open(folder, author);
        }

        public void Dispose() => _both.Dispose();
    }

    /// <summary>A source control to which one commit is not there until it arrives.</summary>
    private sealed class LateSource(ISourceControl inner, string late) : ISourceControl
    {
        private bool _there;
        private bool _arriving;

        public IReadOnlyList<string> RepositoryVariables => inner.RepositoryVariables;

        public bool BelongsToRepository(string folder) => inner.BelongsToRepository(folder);

        public void ArrivesAfterNextQuestion() => _arriving = true;

        public void Gone() => _there = false;

        public IRepository Open(string folder, Signature author) => Stand.Over(inner.Open(folder, author), (method, args, call) =>
        {
            var files = args is [IReadOnlyList<(string Commit, string Path)> many] ? many : null;
            var about = args.Any(arg => arg is string id && id == late) || files?.Any(file => file.Commit == late) == true;
            var answer = _there || !about ? call()
                : files is not null ? ((IReadOnlyList<string?>)call()!).Zip(files, (text, file) => file.Commit == late ? null : text).ToArray()
                : method.ReturnType == typeof(bool) ? false
                : (object?)null;
            if (about && _arriving)
            {
                (_there, _arriving) = (true, false);
            }

            return answer;
        });
    }

    /// <summary>A source control whose first call of one name is answered and then held until <see cref="Answer"/>.</summary>
    private sealed class HeldSource(ISourceControl inner, string name) : ISourceControl, IDisposable
    {
        private readonly ManualResetEventSlim _asked = new();
        private readonly ManualResetEventSlim _answer = new();
        private int _calls;

        public IReadOnlyList<string> RepositoryVariables => inner.RepositoryVariables;

        public bool BelongsToRepository(string folder) => inner.BelongsToRepository(folder);

        // The waits end by a signal. Their limit only keeps a failure from hanging the run.
        public void WaitUntilAsked() => Assert.True(_asked.Wait(TimeSpan.FromMinutes(1)), $"{name} was not asked.");

        public void Answer() => _answer.Set();

        public IRepository Open(string folder, Signature author) => Stand.Over(inner.Open(folder, author), (method, _, call) =>
        {
            var answer = call();
            if (method.Name == name && Interlocked.Increment(ref _calls) == 1)
            {
                _asked.Set();
                Assert.True(_answer.Wait(TimeSpan.FromMinutes(1)), $"{name} was not let go.");
            }

            return answer;
        });

        public void Dispose()
        {
            _answer.Set();
            _asked.Dispose();
        }
    }
}

/// <summary>A repository whose every call is made by <c>stand</c>, which may make the real one.</summary>
public class Stand : DispatchProxy
{
    private IRepository _inner = null!;
    private Func<MethodInfo, object?[], Func<object?>, object?> _stand = null!;

    internal static IRepository Over(IRepository inner, Func<MethodInfo, object?[], Func<object?>, object?> stand)
    {
        var proxy = Create<IRepository, Stand>();
        var made = (Stand)(object)proxy;
        (made._inner, made._stand) = (inner, stand);
        return proxy;
    }

    protected override object? Invoke(MethodInfo? method, object?[]? args) =>
        _stand(method!, args ?? [], () => method!.Invoke(_inner, args));
}
