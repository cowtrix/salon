using Salon.Core;
using Salon.Engine;
using Salon.Providers.Fake;
using Salon.SourceControl;
using Salon.SourceControl.Simulated;
using static Salon.Engine.Tests.SimulatedTestRepo;

namespace Salon.Engine.Tests;

public sealed class LandedPiecesTests : IDisposable
{
    private const string Document = "docs/salon/plans/TST-PL-1-a-plan.md";

    private readonly SimulatedTestRepo _repo = new();
    private readonly LandedPieces _pieces = new();

    public LandedPiecesTests() => _repo.ConfigureUserName("test");

    public void Dispose() => _repo.Dispose();

    private IRepository Repository => _repo.Source.Open(_repo.Root, new("test", "test@localhost"));

    private SimulatedSourceControl Simulation => (SimulatedSourceControl)_repo.Source;

    private IReadOnlyList<LandedPiece> Listed(string? tip = null, DateTimeOffset after = default) =>
        _pieces.Since(Repository, after, tip ?? _repo.Head());

    private string Change(string path, string content = "made\n")
    {
        _repo.Write(path, content);
        _repo.Commit($"change {path}");
        return _repo.Head();
    }

    /// <summary>What a plan's log holds of a landing.</summary>
    private void Land(int plan, string from, string commit) =>
        new PlanLog(_repo.Root, new Address("TST", "PL", plan)).Append(
            TimeProvider.System, _ => new LandingMerged { Gate = "a", Commit = commit, From = from });

    private static string[] Sources(LandedPiece piece) => [.. piece.Paths.Where(path => path.StartsWith("src/", StringComparison.Ordinal))];

    /// <summary>Runs a task that writes its first file in one commit and each further one in a commit of its own.</summary>
    private async Task<Driver> Start(string id, TaskOptions options, params string[] files)
    {
        var direct = Templates.Load("direct");
        var script = Script(Writing(files[0]));
        var more = files.Skip(1).Select((file, i) => (Step: direct.Steps[0] with { Id = $"more{i}" }, File: file)).ToArray();
        foreach (var (step, file) in more)
        {
            script.Steps[step.Id] = [Writing(file)];
        }

        var driver = _repo.DriverWithChecks(new FakeProvider(script));
        var rest = direct.Steps.Skip(1)
            .Select(s => s.Verifies.Count == 0 ? s : s with { Verifies = [.. s.Verifies, .. more.Select(m => m.Step.Id)] });
        var workflow = direct with { Steps = [direct.Steps[0], .. more.Select(m => m.Step), .. rest] };
        await driver.StartAsync(workflow, options with { TaskId = id });
        return driver;
    }

    private static FakeAttempt Writing(string file) =>
        Passing with { Files = new Dictionary<string, string> { [file] = "made\n", ["src/ok.txt"] = "pass" } };

    private TaskState StateOf(string id) => TaskState.Fold(_repo.Events(id));

    [Theory]
    [InlineData("merged")]
    [InlineData("squashed")]
    [InlineData("moved up with no merge commit")]
    [InlineData("found there already")]
    public async Task A_task_of_no_plan_is_one_piece_with_all_its_changes_and_no_others(string landed)
    {
        _repo.WriteConfig(ConfigLoader.Load(_repo.Root) with { LandAs = landed == "squashed" ? SalonConfig.Squash : SalonConfig.Merge });
        _repo.Commit("how to land");

        // In two commits, so that a change read from the last one alone would show only a part.
        var driver = await Start("t", new TaskOptions { Description = "Make two files." }, "src/one.txt", "src/two.txt");
        if (landed is "merged" or "squashed")
        {
            Change("src/meanwhile.txt");
        }

        if (landed == "found there already")
        {
            _repo.DetachHead();
            await driver.DecideAsync("t", approve: true);
            Simulation.CheckOutBranch(_repo.Root, "main");
            Assert.Null(Repository.FastForward(StateOf("t").Head!));
            Change("src/later.txt");
            await driver.MergeAsync("t");
        }
        else
        {
            await driver.DecideAsync("t", approve: true);
        }

        var piece = Assert.Single(Listed());

        var state = StateOf("t");
        var merged = _repo.Events("t").OfType<Merged>().Single();
        // That the task landed the way the case names: a squash, a merge commit, or the branch moved up to the task's own.
        Assert.Equal(landed == "squashed", merged.Squashed);
        Assert.Equal(landed == "merged", Repository.Describe(merged.Commit!).Parents is [_, var second] && second == state.Head);
        Assert.Equal(landed == "moved up with no merge commit", merged.Commit == state.Head);
        Assert.Equal(["src/ok.txt", "src/one.txt", "src/two.txt"], piece.Paths);
        Assert.Equal(
            piece.Paths,
            Repository.PathsChanged(piece.From, piece.To).Where(path => !path.StartsWith("docs/salon/tasks/", StringComparison.Ordinal)));
        Assert.Equal((merged.Commit, merged.At), (piece.Commit, piece.At));
        Assert.Equal((state.Address, "Make two files."), (piece.Address, piece.Title));
        Assert.Equal(["docs/salon/tasks/t/summary.md"], piece.Summaries);
    }

    /// <summary>A task of the plan's step, merged into the plan's branch.</summary>
    private async Task Build(string id, string step)
    {
        await Start(id, new TaskOptions { Steps = [step] }, $"src/{id}.txt");
        Assert.True(StateOf(id).IsMerged);
    }

    [Fact]
    public async Task A_later_listing_opens_no_unchanged_log_again()
    {
        var driver = await Start("t", new TaskOptions(), "src/one.txt");
        await driver.DecideAsync("t", approve: true);
        Assert.Single(Listed());
        var opened = EventStore.LogsOpened(_repo.Root);

        Assert.Single(Listed());

        Assert.Equal(opened, EventStore.LogsOpened(_repo.Root));
    }

    [Fact]
    public async Task A_plans_landing_is_one_piece_with_the_work_and_summaries_of_its_own_tasks()
    {
        var plan = new Address("TST", "PL", 1);
        _repo.Write(Document, "# A plan\n\n- [ ] [[a]] One.\n- [ ] [[b]] Two.\n- [ ] [[c]] {after a, b; gate} Land.\n- [ ] [[d]] Three.\n- [ ] [[e]] {after d; gate} Land.\n");
        _repo.CommitPath(Document, "A plan");
        PlanApprovals.Approve(_repo.Root, _repo.Source, plan, 1000, ["src/**"], TimeProvider.System);
        await Build("one", "TST-PL-1a");
        await Build("two", "TST-PL-1b");
        var first = SquashedLanding.Of(_repo, plan, "c");
        await Build("three", "TST-PL-1d");
        var second = SquashedLanding.Of(_repo, plan, "e");

        var pieces = Listed();

        Assert.Equal([(first.From, first.Squash), (second.From, second.Squash)], pieces.Select(piece => (piece.From, piece.To)));
        Assert.Equal([first.Squash, second.Squash], pieces.Select(piece => piece.Commit));
        Assert.All(pieces, piece => Assert.Equal(("TST-PL-1", "A plan"), (piece.Address, piece.Title)));
        Assert.Equal(["src/ok.txt", "src/one.txt", "src/two.txt"], Sources(pieces[0]));
        Assert.Equal(["src/three.txt"], Sources(pieces[1]));
        Assert.Equal(["docs/salon/tasks/one/summary.md", "docs/salon/tasks/two/summary.md"], pieces[0].Summaries);
        Assert.Equal(["docs/salon/tasks/three/summary.md"], pieces[1].Summaries);
    }

    [Fact]
    public void A_landing_found_made_already_and_one_of_records_alone_are_no_pieces()
    {
        var start = _repo.Head();
        var landed = Change("src/landed.txt");
        var later = Change("src/later.txt");
        var records = Change("docs/salon/tasks/x/summary.md");
        Land(1, start, landed);
        // As a merge found made already records it: with later work between the two, or none.
        Land(2, later, landed);
        Land(3, later, later);
        Land(4, later, records);

        var piece = Assert.Single(Listed());

        Assert.Equal(("TST-PL-1", landed), (piece.Address, piece.Commit));
    }

    [Fact]
    public async Task A_task_recorded_as_squashed_with_no_squash_made_is_no_piece()
    {
        await Start("t", new TaskOptions(), "src/one.txt");
        var another = Change("src/another.txt");
        var log = TaskArchive.OfMain(Repository).Events("t");
        var last = log.ReadFrom(0).Events[^1];

        // As a squash that would change nothing is recorded: the commit is whatever the branch was at.
        log.Append(new Merged { Into = "main", Commit = another, Squashed = true, Seq = last.Seq + 1, At = last.At });

        Assert.Empty(Listed());
    }

    [Fact]
    public void Only_what_the_tip_holds_and_what_landed_after_the_time_is_listed()
    {
        var start = _repo.Head();
        var elsewhere = _repo.MakeCommit(start, new Dictionary<string, string?> { ["src/elsewhere.txt"] = "x" }, "Elsewhere");
        var here = Change("src/here.txt");
        Land(1, start, here);
        Land(2, start, elsewhere);

        var piece = Assert.Single(Listed());

        Assert.Equal(here, piece.Commit);
        Assert.Equal(elsewhere, Assert.Single(Listed(elsewhere)).Commit);
        Assert.Empty(Listed(after: piece.At));
        Assert.Single(Listed(after: piece.At.AddTicks(-1)));
    }

    [Fact]
    public void A_log_or_a_commit_that_cannot_be_read_stops_no_other_and_a_log_is_read_again_once_it_changes()
    {
        var start = _repo.Head();
        var landed = Change("src/landed.txt");
        var unreadable = new PlanLog(_repo.Root, new Address("TST", "PL", 1)).File;
        Directory.CreateDirectory(Path.GetDirectoryName(unreadable)!);
        File.WriteAllText(unreadable, "nonsense\n");
        Land(2, new string('0', 40), landed);
        Land(3, start, landed);
        Assert.Equal(["TST-PL-3"], Listed().Select(piece => piece.Address));

        File.Delete(unreadable);
        Land(1, start, landed);
        Land(3, landed, Change("src/more.txt"));

        Assert.Equal(["TST-PL-3", "TST-PL-1", "TST-PL-3"], Listed().Select(piece => piece.Address));
    }
}
