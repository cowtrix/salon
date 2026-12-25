using System.Security.Cryptography;
using System.Text;
using Salon.Core;
using Salon.Engine;
using Salon.Providers;
using Salon.SourceControl;
using Salon.SourceControl.Simulated;

namespace Salon.Engine.Tests;

/// <summary>
/// A Driver given the simulation as its source control. An extension in a type of its own, so that the tests of the
/// repository alone stay in the first tier: TestTierTests treats a whole type that starts a Driver as a process starter.
/// </summary>
internal static class SimulatedTestRepoDrivers
{
    public static Driver Driver(
        this SimulatedTestRepo repo, IAgentProvider provider, TimeProvider? time = null, ISourceControl? sourceControl = null,
        IToolServer? toolServer = null, string? searchKey = null) =>
        TestEngine.SimulatedDriver(repo.Root, provider, sourceControl ?? repo.Source, time, toolServer, searchKey);
}

/// <summary>
/// The counterpart of the git-based test repository over the in-memory source control: a repository in a temporary
/// folder with the same first commit on <c>main</c>, and the same questions, answered through the contract (and the few
/// listings the simulation adds, for what the contract does not offer: branch names, tag names, working copy folders,
/// changed paths in the main checkout, a commit there). No member takes or returns a git argument.
/// This type does not name the git-based helper, because TestTierTests would then count it as a process starter and
/// every test that uses it as one; its default configuration is written out, and a process-tier test checks it
/// against the git-based one.
/// </summary>
internal sealed partial class SimulatedTestRepo : IDisposable
{
    /// <summary>The check run by a test, as the git-based helper has it.</summary>
    public static readonly string PassingTest = OperatingSystem.IsWindows() ? "findstr /c:pass src\\ok.txt" : "grep -q pass src/ok.txt";

    private static readonly Signature Author = new("test", "test@localhost");

    private readonly SimulatedSourceControl _source;
    private readonly IRepository _repository;
    private readonly bool _ownsSource;

    /// <param name="beside">
    /// A repository whose simulation this one is made in, so that one source control opens both. It must outlive this one.
    /// </param>
    public SimulatedTestRepo(SalonConfig? config = null, SimulatedTestRepo? beside = null)
    {
        Root = Path.Combine(Path.GetTempPath(), "salon-tests-sim", Guid.NewGuid().ToString("N")[..12]);
        var files = new Dictionary<string, string>
        {
            ["README.md"] = "readme\n",
            ["src/existing.txt"] = "existing\n",
            [SalonConfig.RelativePath] = SalonJson.Serialize(config ?? DefaultConfig),
        };
        _ownsSource = beside is null;
        _source = beside?._source ?? SimulatedSourceControl.Create(Root, files, Author);
        if (beside is not null)
        {
            _source.AddRepository(Root, files, Author);
        }

        _repository = _source.Open(Root, Author);
    }

    /// <summary>
    /// The git-based default configuration with a build check that needs no git on the machine (<c>echo ok</c> in place
    /// of <c>git --version</c>), and with the provider named.
    /// </summary>
    public static SalonConfig DefaultConfig { get; } = new()
    {
        Registered = Salon.Cli.ProviderRegistrations.Shipped.ForCore,
        Provider = "claude-code",
        Models = new Dictionary<string, string> { ["cheap"] = "model-a", ["strong"] = "model-b", ["verifier"] = "model-c" },
        Checks = new Dictionary<string, string> { ["build"] = "echo ok", ["test"] = PassingTest },
        Prefix = "TST",
    };

    public string Root { get; }

    public string TasksDirectory => Path.Combine(Root, "docs", "salon", "tasks");

    /// <summary>The simulation, to give to anything that takes an <see cref="ISourceControl"/>.</summary>
    public ISourceControl Source => _source;

    /// <summary>What dates the commits made from now on.</summary>
    public TimeProvider Clock { set => _source.Clock = value; }

    public void WriteConfig(SalonConfig config) => Write(SalonConfig.RelativePath, SalonJson.Serialize(config));

    public void Write(string relative, string content)
    {
        var full = Path.Combine(Root, relative);
        Directory.CreateDirectory(Path.GetDirectoryName(full)!);
        File.WriteAllText(full, content);
    }

    /// <summary>Commits everything changed in the main checkout. Throws when nothing is, as a commit of nothing does.</summary>
    public void Commit(string message) => _source.CommitMainCheckout(Root, message, Author);

    /// <summary>The id of the commit checked out in the main checkout.</summary>
    public string Head() => _repository.Head();

    public bool BranchHas(string branch, string path) =>
        _repository.BranchExists(branch) && _repository.FileExistsAt(_repository.ResolveBranch(branch), path);

    /// <summary>The text of a file on a branch, trimmed as the git-based helper trims it. Throws when it is not there.</summary>
    public string Show(string branch, string path) =>
        (_repository.ReadFileAt(_repository.ResolveBranch(branch), path)
            ?? throw new InvalidOperationException($"{branch} has no file {path}")).Trim();

    /// <summary>
    /// A stable id of the tree a branch or other revision holds: the SHA-1 of every path and content, in path order. Two
    /// branches holding the same files give the same id whatever their history. Not git's tree id.
    /// </summary>
    public string Tree(string rev) => TreeOfCommit(Resolve(rev));

    private string TreeOfCommit(string commit)
    {
        var folder = Path.Combine(Path.GetTempPath(), "salon-tests-sim-tree", Guid.NewGuid().ToString("N")[..12]);
        try
        {
            _repository.Export(commit, folder);
            var text = new StringBuilder();
            foreach (var file in Directory.EnumerateFiles(folder, "*", SearchOption.AllDirectories)
                .Select(f => Path.GetRelativePath(folder, f).Replace('\\', '/')).Order(StringComparer.Ordinal))
            {
                text.Append(file).Append('\0').Append(File.ReadAllText(Path.Combine(folder, file))).Append('\n');
            }

            return Convert.ToHexString(SHA1.HashData(Encoding.UTF8.GetBytes(text.ToString()))).ToLowerInvariant();
        }
        finally
        {
            if (Directory.Exists(folder))
            {
                Directory.Delete(folder, recursive: true);
            }
        }
    }

    /// <summary>The working copies added apart from the main checkout, which is not counted: zero when a task has cleaned up.</summary>
    public int WorkingCopyCount() => _source.WorkingCopyFolders(Root).Count;

    /// <summary>Every branch but main: the ones salon made, and any a test made by hand.</summary>
    public string[] SalonBranches() => [.. _source.BranchNames(Root).Where(b => b != SimulatedSourceControl.FirstBranch)];

    /// <summary>The branch a started task was given, as its log records it.</summary>
    public string Branch(string taskId) => Events(taskId).OfType<TaskStarted>().Single().TaskBranch;

    public string[] Tags() => [.. _source.TagNames(Root)];

    /// <summary>
    /// What changed in the main checkout, as git's short lines the tests read: <c>?? path</c> for a new file,
    /// <c> M path</c> for a changed one, <c> D path</c> for a deleted one; in path order.
    /// </summary>
    public string[] Status()
    {
        var head = _repository.Head();
        return [.. _source.ChangedInMainCheckout(Root).Select(path =>
            _repository.ReadFileAt(head, path) is null ? $"?? {path}"
            : File.Exists(Path.Combine(Root, path)) ? $" M {path}"
            : $" D {path}")];
    }

    /// <summary>What changed, without the catalogue, which is left uncommitted where it could not be committed.</summary>
    public string[] StatusBesidesCatalogue() =>
        [.. Status().Where(l => !l.EndsWith("docs/salon/catalogue.json", StringComparison.Ordinal))];

    public IReadOnlyList<TaskEvent> Events(string taskId) =>
        new EventStore(Path.Combine(TasksDirectory, taskId, "events.jsonl")).ReadAll();

    public void Dispose()
    {
        if (_ownsSource)
        {
            _source.Dispose();
        }

        try
        {
            foreach (var file in Directory.EnumerateFiles(Root, "*", SearchOption.AllDirectories))
            {
                File.SetAttributes(file, FileAttributes.Normal);
            }

            Directory.Delete(Root, recursive: true);
        }
        catch (DirectoryNotFoundException)
        {
        }
        catch (IOException)
        {
        }
        catch (UnauthorizedAccessException)
        {
        }
    }
}
