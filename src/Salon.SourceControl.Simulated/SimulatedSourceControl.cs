namespace Salon.SourceControl.Simulated;

/// <summary>
/// Source control held in memory, for tests: commits, trees, branches and tags are objects; the main checkout and every
/// working copy are real folders. No process is started and no socket is opened. See <see cref="IgnoreRules"/> for the
/// ignore rules it knows; a merge is by whole file. Dispose removes the shared folders it made, and nothing else.
/// </summary>
public sealed class SimulatedSourceControl : ISourceControl, IDisposable
{
    /// <summary>The branch a repository is made with.</summary>
    public const string FirstBranch = "main";

    private readonly List<Store> _stores = [];

    /// <summary>A simulation holding one repository made in <paramref name="folder"/>.</summary>
    public static SimulatedSourceControl Create(string folder, IReadOnlyDictionary<string, string> files, Signature author)
    {
        var simulation = new SimulatedSourceControl();
        simulation.AddRepository(folder, files, author);
        return simulation;
    }

    /// <summary>
    /// Makes a repository in <paramref name="folder"/> (made if missing): the files are written there and committed as the
    /// first commit of <see cref="FirstBranch"/>, which is checked out. Returns the folder as a full path.
    /// </summary>
    public string AddRepository(string folder, IReadOnlyDictionary<string, string> files, Signature author)
    {
        var root = Store.Full(folder);
        var shared = Path.Combine(Path.GetTempPath(), "salon-simulated-shared", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(shared);
        var store = new Store(root, shared);
        var tree = files.ToDictionary(e => e.Key.Replace('\\', '/'), e => e.Value, StringComparer.Ordinal);
        Store.WriteTree(root, tree);
        var first = store.Make([], author, "First commit", tree);
        store.Branches[FirstBranch] = first.Id;
        store.CheckedOutBranch = FirstBranch;
        lock (_stores)
        {
            _stores.Add(store);
        }

        return root;
    }

    /// <summary>Sets what <see cref="IRepository.UserName"/> says for the repository whose main checkout holds <paramref name="folder"/>.</summary>
    public void ConfigureUserName(string folder, string name) => Locate(folder).Store.UserName = name;

    /// <summary>
    /// Leaves the main checkout of the repository in the middle of something, as a merge that stopped would. The simulation
    /// never does so itself; this is for a test of what is refused while it is so.
    /// </summary>
    public void MarkUnderWay(string folder, string what) => Locate(folder).Store.UnderWay = what;

    public IRepository Open(string folder, Signature author)
    {
        var (store, root) = Locate(folder);
        return new SimulatedRepository(store, root, author);
    }

    public void Dispose()
    {
        lock (_stores)
        {
            foreach (var store in _stores)
            {
                try
                {
                    Directory.Delete(store.SharedFolder, true);
                }
                catch (IOException)
                {
                }
            }
        }
    }

    private (Store Store, string Root) Locate(string folder)
    {
        var full = Store.Full(folder);
        if (!Directory.Exists(full))
        {
            throw new SourceControlException($"The folder '{folder}' does not exist.");
        }

        // The working copy or main checkout whose folder holds this one, the innermost first.
        lock (_stores)
        {
            var found = _stores
                .SelectMany(s => s.Copies.Values.Select(c => (Store: s, Root: c.Folder)).Append((Store: s, Root: s.MainRoot)))
                .Where(e => Store.Within(full, e.Root))
                .OrderByDescending(e => e.Root.Length)
                .Cast<(Store Store, string Root)?>()
                .FirstOrDefault();
            return found ?? throw new SourceControlException($"The folder '{folder}' is in no repository.");
        }
    }
}
