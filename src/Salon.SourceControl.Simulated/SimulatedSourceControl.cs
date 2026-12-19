namespace Salon.SourceControl.Simulated;

/// <summary>
/// Source control held in memory, for tests: commits, trees, branches and tags are objects; the main checkout and every
/// working copy are real folders. No process is started and no socket is opened. See <see cref="IgnoreRules"/> for the
/// ignore rules it knows; a merge is by whole file. Dispose removes the shared folders it made, and nothing else.
/// </summary>
public sealed partial class SimulatedSourceControl: ISourceControl, IDisposable
{
    /// <summary>The branch a repository is made with.</summary>
    public const string FirstBranch = "main";

    private readonly List<Store> _stores = [];

    /// <summary>What dates a commit when it is made: its local time and that zone's offset.</summary>
    public TimeProvider Clock { get; set; } = TimeProvider.System;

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
        var store = new Store(root, shared, () => Clock.GetLocalNow());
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

    /// <summary>Makes every merge in the main checkout make a commit, as git does with <c>merge.ff=false</c>.</summary>
    public void NeverFastForwardOnMerge(string folder) => Locate(folder).Store.MergesMakeACommit = true;

    /// <summary>Deletes a tag, as a person does.</summary>
    public void DeleteTag(string folder, string name)
    {
        var store = Locate(folder).Store;
        lock (store.Gate)
        {
            store.Tags.Remove(name);
        }
    }

    /// <summary>
    /// Makes the repository that holds <paramref name="folder"/> one that cannot be opened, as a damaged one could not.
    /// The folder still belongs to it.
    /// </summary>
    public void Break(string folder) => Locate(folder).Store.Broken = true;

    // What the contract does not offer and a test of salon wants to ask: listings, and a commit in the main checkout.

    /// <summary>The names of every branch of the repository the folder is in, in order.</summary>
    public IReadOnlyList<string> BranchNames(string folder)
    {
        var store = Locate(folder).Store;
        lock (store.Gate)
        {
            return [.. store.Branches.Keys.Order(StringComparer.Ordinal)];
        }
    }

    /// <summary>The names of every tag of the repository the folder is in, in order.</summary>
    public IReadOnlyList<string> TagNames(string folder)
    {
        var store = Locate(folder).Store;
        lock (store.Gate)
        {
            return [.. store.Tags.Keys.Order(StringComparer.Ordinal)];
        }
    }

    /// <summary>The folders of the working copies added apart from the main checkout, which is not counted.</summary>
    public IReadOnlyList<string> WorkingCopyFolders(string folder)
    {
        var store = Locate(folder).Store;
        lock (store.Gate)
        {
            return [.. store.Copies.Keys];
        }
    }

    /// <summary>The paths of the main checkout that are changed, deleted or new against its head, ignored files left out.</summary>
    public IReadOnlyList<string> ChangedInMainCheckout(string folder)
    {
        var store = Locate(folder).Store;
        lock (store.Gate)
        {
            return Store.Changed(store.MainRoot, store.Find(store.HeadId).Tree);
        }
    }

    /// <summary>
    /// Commits everything changed in the main checkout (ignored files left out) onto the checked-out branch and returns
    /// the commit's id. Throws when nothing is changed.
    /// </summary>
    public string CommitMainCheckout(string folder, string message, Signature author)
    {
        var store = Locate(folder).Store;
        lock (store.Gate)
        {
            var parent = store.Find(store.HeadId);
            if (Store.Changed(store.MainRoot, parent.Tree).Count == 0)
            {
                throw new SourceControlException("Nothing to commit.");
            }

            var disk = Store.Scan(store.MainRoot);
            var ignore = new IgnoreRules(disk.GetValueOrDefault(".gitignore"));
            var tree = disk.Where(e => parent.Tree.ContainsKey(e.Key) || !ignore.Covers(e.Key)).ToDictionary(e => e.Key, e => e.Value);
            var made = store.Make([parent.Id], author, message, tree);
            store.MoveHead(made.Id);
            store.MainIndex.Staged.Clear();
            return made.Id;
        }
    }

    public IRepository Open(string folder, Signature author)
    {
        var (store, root) = Locate(folder);
        return store.Broken
            ? throw new SourceControlException($"The repository at '{root}' cannot be read.")
            : new SimulatedRepository(store, root, author);
    }

    public bool BelongsToRepository(string folder) => Directory.Exists(folder) && Holding(Store.Full(folder)) is not null;

    // No command finds a repository held in memory, so no variable points one elsewhere.
    public IReadOnlyList<string> RepositoryVariables => [];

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

        return Holding(full) ?? throw new SourceControlException($"The folder '{folder}' is in no repository.");
    }

    // The working copy or main checkout whose folder holds this one, the innermost first.
    private (Store Store, string Root)? Holding(string full)
    {
        lock (_stores)
        {
            return _stores
                .SelectMany(s => s.Copies.Values.Select(c => (Store: s, Root: c.Folder)).Append((Store: s, Root: s.MainRoot)))
                .Where(e => Store.Within(full, e.Root))
                .OrderByDescending(e => e.Root.Length)
                .Cast<(Store Store, string Root)?>()
                .FirstOrDefault();
        }
    }
}
