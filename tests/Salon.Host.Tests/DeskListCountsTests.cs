using Salon.Core;
using Salon.Engine;
using Salon.Engine.Tests;
using Salon.SourceControl;

namespace Salon.Host.Tests;

/// <summary>What <c>list_tasks</c> asks of git and says of many merged tasks.</summary>
public sealed class DeskListCountsTests : IDisposable
{
    private const string Missing = "0123456789abcdef0123456789abcdef01234567";

    private static readonly Signature Author = new("test", "test@localhost");

    private readonly List<World> _worlds = [];

    public void Dispose() => _worlds.ForEach(world => world.Dispose());

    [Fact]
    public async Task A_list_asks_git_as_much_of_many_tasks_and_squashes_as_of_few()
    {
        var few = Make(direct: 2, landings: 1, tasksEach: 2);
        var many = Make(direct: 12, landings: 6, tasksEach: 5);

        var (fewRoom, manyRoom) = (few.Room(), many.Room());

        // The first list of a new room has nothing kept, the second has.
        for (var call = 0; call < 2; call++)
        {
            await few.List(fewRoom);
            await many.List(manyRoom);
            Assert.Equal(few.TakeCalls(), many.TakeCalls());
        }
    }

    [Fact]
    public async Task Each_merged_task_is_told_as_the_lookup_of_one_commit_judges_it()
    {
        var world = Make(direct: 3, landings: 3, tasksEach: 2);
        var repository = world.Repo.Source.Open(world.Repo.Root, Author);
        var landed = TestEngine.Of<LandedWork>(world.Repo.Source, null);
        var isIn = landed.In(repository);

        var list = await world.List(world.Room());

        var expected = world.Work.Tasks.Select(task => isIn(task.Commit, world.Work.Head)).ToList();
        Assert.Contains(true, expected);
        Assert.Contains(false, expected);
        Assert.Equal(expected.Select(found => (bool?)found), world.Work.Tasks.Select(task => Told(list, task.Address)));

        // Every commit, those that no task merged too.
        var all = world.Work.Ids.Values.ToList();
        var judged = landed.Judge(repository, all, world.Work.Head);
        Assert.Equal(all.Select(commit => (bool?)isIn(commit, world.Work.Head)), all.Select(commit => judged[commit]));
    }

    [Fact]
    public async Task A_missing_commit_is_not_known_for_that_task_alone()
    {
        var world = Make(direct: 1, landings: 1, tasksEach: 1);
        var room = world.Room();
        var before = await world.List(room);
        var missing = LargeWorld.WriteMerged(world.Repo.Write, SimulatedTestRepo.DefaultConfig.Models, 2001, world.Work.Head, Missing, Missing, squashed: false);

        var list = await world.List(room);

        Assert.Null(Told(list, missing));
        Assert.Equal(world.Work.Tasks.Select(task => Told(before, task.Address)), world.Work.Tasks.Select(task => Told(list, task.Address)));
        Assert.DoesNotContain(null, world.Work.Tasks.Select(task => Told(list, task.Address)));
    }

    [Fact]
    public async Task A_reset_and_a_merge_made_by_another_are_seen_by_the_next_call()
    {
        var world = Make(direct: 3, landings: 1, tasksEach: 1);
        var room = world.Room();
        var (address, commit) = world.Work.Tasks[2];
        Assert.True(Told(await world.List(room), address));

        world.Repo.MoveBranch("main", world.Work.Ids["d1"]);
        Assert.False(Told(await world.List(room), address));

        world.Repo.MoveBranch("main", world.Work.Head);
        var merge = world.Repo.Source.Open(world.Repo.Root, Author).CommitAs(world.Work.Head, [world.Work.Head], new CommitMessage(CommitKind.Change, "by another"));
        world.Repo.MoveBranch("main", merge);
        var made = LargeWorld.WriteMerged(world.Repo.Write, SimulatedTestRepo.DefaultConfig.Models, 2001, world.Work.Head, merge, merge, squashed: false);

        var list = await world.List(room);

        Assert.True(Told(list, made));
        Assert.True(Told(list, address));
    }

    /// <param name="settled">The first letters of the commits' names that were found in the last commit before the failure.</param>
    [Theory]
    [InlineData(nameof(IRepository.Head), 1, "")]
    [InlineData(nameof(IRepository.Behind), 1, "")]
    [InlineData(nameof(IRepository.Present), 1, "d")]
    [InlineData(nameof(IRepository.Behind), 2, "d")]
    [InlineData(nameof(IRepository.Behind), 3, "dmsJ")]
    public async Task A_question_that_fails_leaves_unknown_only_what_was_not_yet_settled(string call, int nth, string settled)
    {
        var world = Make(direct: 2, landings: 2, tasksEach: 1);
        var made = 0;
        var failing = new Standing(world.Repo.Source, (method, _, real) =>
            method.Name == call && ++made == nth ? throw new SourceControlException("No.") : real());

        var list = await world.List(world.Room(failing));

        var names = world.Work.Ids.ToDictionary(named => named.Value, named => named.Key);
        Assert.Equal(
            world.Work.Tasks.Select(task => settled.Contains(names[task.Commit][0], StringComparison.Ordinal) ? true : (bool?)null),
            world.Work.Tasks.Select(task => Told(list, task.Address)));
    }

    /// <summary>What the list says of a merged task: in the last commit, not in it, or null where it is not known.</summary>
    private static bool? Told(string list, string address)
    {
        var line = Assert.Single(list.Split('\n'), line => line.StartsWith($"- `{address}`", StringComparison.Ordinal));
        // The line of an unknown one says "whether its work is in the last commit", so it is told apart first.
        if (line.Contains("could not be checked", StringComparison.Ordinal))
        {
            return null;
        }

        if (line.Contains("its work is NOT in the last commit", StringComparison.Ordinal))
        {
            return false;
        }

        Assert.Contains("its work is in the last commit", line);
        return true;
    }

    private World Make(int direct, int landings, int tasksEach)
    {
        var world = new World(direct, landings, tasksEach);
        _worlds.Add(world);
        return world;
    }

    private sealed class World : IDisposable
    {
        private readonly string _data = Directory.CreateTempSubdirectory("salon-desk-list-").FullName;
        private readonly Dictionary<string, int> _calls = [];

        public World(int direct, int landings, int tasksEach)
        {
            Work = LargeWorld.AddMerged(
                Repo.Root, Repo.Write, SimulatedTestRepo.DefaultConfig.Models, Repo.Head(),
                (start, commits) =>
                {
                    var repository = Repo.Source.Open(Repo.Root, Author);
                    var ids = new Dictionary<string, string> { ["start"] = start };
                    foreach (var (name, parents) in commits)
                    {
                        ids[name] = repository.CommitAs(start, [.. parents.Select(parent => ids[parent])], new CommitMessage(CommitKind.Change, name));
                    }

                    return ids;
                },
                direct, landings, tasksEach);
            Repo.MoveBranch("main", Work.Head);
        }

        public SimulatedTestRepo Repo { get; } = new();

        public LargeWorld.MergedWork Work { get; }

        public DeskRoom Room(ISourceControl? source = null) =>
            TestEngine.DeskRoom(_data, "atlas", Repo.Root, ["direct"], "model-a", sourceControl: source ?? CountingSource.Over(Repo.Source, _calls));

        public async Task<string> List(DeskRoom room) =>
            (await room.Tools(TestEngine.Conversations()).CallAsync(Desk.ListTasks, [], CancellationToken.None)).Text;

        /// <summary>The calls made since the last time, without the properties, which start nothing.</summary>
        public int TakeCalls()
        {
            var made = _calls.Where(call => !call.Key.Contains(' ') && !call.Key.StartsWith("get_", StringComparison.Ordinal)).Sum(call => call.Value);
            _calls.Clear();
            return made;
        }

        public void Dispose()
        {
            Repo.Dispose();
            Directory.Delete(_data, recursive: true);
        }
    }
}

/// <summary>A source control whose repositories' calls are each made by <c>stand</c>, as <see cref="Stand"/> has it.</summary>
internal sealed class Standing(ISourceControl inner, Func<System.Reflection.MethodInfo, object?[], Func<object?>, object?> stand) : ISourceControl
{
    public IReadOnlyList<string> RepositoryVariables => inner.RepositoryVariables;

    public bool BelongsToRepository(string folder) => inner.BelongsToRepository(folder);

    public IRepository Open(string folder, Signature author) => Stand.Over(inner.Open(folder, author), stand);
}
