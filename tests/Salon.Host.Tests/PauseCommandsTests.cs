using Salon.Core;
using Salon.Engine;
using Salon.Engine.Tests;

namespace Salon.Host.Tests;

/// <summary>The page's pause moves, against the records the commands make.</summary>
public sealed class PauseCommandsTests : IDisposable
{
    private const string Document = "docs/salon/plans/TST-PL-1-a-plan.md";
    private const string Plan = "TST-PL-1";

    private readonly DataFolder _data = new();
    private readonly SimulatedTestRepo _repo = new();
    private readonly ListedRepository _listed;
    private int _read;

    public PauseCommandsTests()
    {
        _repo.ConfigureUserName("test");
        _repo.Write(Document, "# A plan\n\n- [ ] [[a]] One.\n- [ ] [[b]] {after a; gate} Land.\n");
        _repo.CommitPath(Document, "A plan");
        PlanApprovals.Approve(_repo.Root, _repo.Source, new Address("TST", "PL", 1), 1000, ["src/**"], TimeProvider.System);
        _listed = new RepositoryList(_data.Path, _repo.Source).Add(_repo.Root);
    }

    public void Dispose()
    {
        _repo.Dispose();
        _data.Dispose();
    }

    private PauseCommands Page => new(
        new FixedRepositories(_listed), _repo.Source, _data.Path, turns: null, TestEngine.Of<PauseMovesFactory>(_repo.Source), () => _read++);

    private IReadOnlyList<PauseNode> Recorded => new PauseFile(_data.Path).Recorded(PlanLandings.Open(_repo.Root, _repo.Source));

    public static TheoryData<PauseKind> Kinds => [PauseKind.Repository, PauseKind.Desk, PauseKind.Plan, PauseKind.Owner];

    private static PauseNode Node(PauseKind kind) => kind switch
    {
        PauseKind.Repository => PauseNode.Repository,
        PauseKind.Desk => PauseNode.Desk,
        PauseKind.Plan => PauseNode.Plan(Plan),
        _ => PauseNode.Owner(Plan),
    };

    [Theory]
    [MemberData(nameof(Kinds))]
    public async Task Pause_resume_and_abort_record_the_node_itself_and_no_other(PauseKind kind)
    {
        var node = Node(kind);

        var paused = await Page.PauseAsync(_listed.Key, node);
        Assert.True(paused.Done, paused.Message);
        Assert.Equal([node], Recorded);

        var resumed = await Page.ResumeAsync(_listed.Key, node);
        Assert.True(resumed.Done, resumed.Message);
        Assert.Empty(Recorded);

        var aborted = await Page.AbortAsync(_listed.Key, node);
        Assert.True(aborted.Done, aborted.Message);
        Assert.Equal([node], Recorded);
        Assert.Equal(3, _read);
    }

    [Fact]
    public async Task Resuming_a_plan_leaves_the_own_pause_of_one_of_its_tasks_in_place()
    {
        var pauses = new PauseFile(_data.Path);
        var repository = PlanLandings.Open(_repo.Root, _repo.Source);
        pauses.Pause(repository, PauseNode.Task("one"));
        await Page.PauseAsync(_listed.Key, PauseNode.Plan(Plan));

        await Page.ResumeAsync(_listed.Key, PauseNode.Plan(Plan));

        Assert.Equal([PauseNode.Task("one")], Recorded);
    }

    [Fact]
    public async Task A_refusal_reaches_the_page_with_its_reason()
    {
        await Page.PauseAsync(_listed.Key, PauseNode.Repository);

        var held = await Page.ResumeAsync(_listed.Key, PauseNode.Desk);
        var unknown = await Page.PauseAsync(_listed.Key, PauseNode.Plan("TST-PL-9"));

        Assert.False(held.Done);
        Assert.Equal("The Desk is held by the repository. Resume that instead.", held.Message);
        Assert.False(unknown.Done);
        Assert.Contains("TST-PL-9", unknown.Message);
    }

    [Fact]
    public void An_abort_from_the_page_spares_the_server()
    {
        var ender = new Ender();
        var folder = DeskRoom.Folder(_data.Path, _listed.Key);
        Directory.CreateDirectory(folder);
        using var turn = TaskLock.Take(folder, "desk");

        TestEngine.SimulatedPauseMoves(_data.Path, _repo.Root, _repo.Source, ender).AbortInServer(PauseNode.Desk);

        Assert.Contains(ender.Spared, one => one.ProcessId == Environment.ProcessId);
    }

    private sealed class Ender : IProcessEnder
    {
        public List<TaskOwner> Spared { get; } = [];

        public IReadOnlyList<TaskOwner> End(TaskOwner process, IReadOnlyList<TaskOwner> spared)
        {
            Spared.AddRange(spared);
            return [];
        }
    }
}
