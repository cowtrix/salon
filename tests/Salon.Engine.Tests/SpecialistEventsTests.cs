using System.Text.Json.Nodes;
using Salon.Core;
using Salon.Engine;
using Salon.Providers.Fake;
using Salon.SourceControl;
using Salon.SourceControl.Simulated;
using static Salon.Engine.Tests.SimulatedTestRepo;

namespace Salon.Engine.Tests;

public sealed class SpecialistEventsTests : IDisposable
{
    private const string Name = "writer";
    private const string Definition = """
        { "name": "writer", "parent": "desk", "goal": "Document.", "progress": "Covered.", "territory": "code",
          "workflows": ["direct"], "cap": 1000000,
          "listeners": [ { "name": "watched", "paths": ["src/watched/**"] } ] }
        """;

    private readonly SimulatedTestRepo _repo = new(SimulatedTestRepo.DefaultConfig with
    {
        Scopes = new Dictionary<string, ScopeConfig> { ["code"] = new() { Paths = ["src/**"] } },
    });

    private readonly TempFolder _data = new();

    public SpecialistEventsTests()
    {
        _repo.Write("docs/salon/specialists/writer.json", Definition);
        Change("define", ("src/watched/a.txt", "a\n"));
    }

    public void Dispose()
    {
        _repo.Dispose();
        _data.Dispose();
    }

    private IRepository Repository => _repo.Source.Open(_repo.Root, new("test", "test@localhost"));

    private SimulatedSourceControl Simulation => (SimulatedSourceControl)_repo.Source;

    /// <summary>A new one each time, as after a restart.</summary>
    private SpecialistEvents Events => new(_data.Path, TestEngine.Of<LandedWork>(_repo.Source, null));

    private string Change(string message, params (string Path, string Content)[] files)
    {
        foreach (var (path, content) in files)
        {
            _repo.Write(path, content);
        }

        _repo.Commit(message);
        return _repo.Head();
    }

    private void Activate()
    {
        var activations = new SpecialistActivations(_data.Path);
        Assert.Null(activations.Activate(Repository, Name, activations.Look(Repository, Name).Difference!).Refusal);
    }

    /// <summary>Activated, with the activation's own turn over.</summary>
    private void Settled()
    {
        Activate();
        Events.Handled(Repository, Name, Events.Take(Repository, Name)!.Number);
    }

    private static string[] Paths(IEnumerable<SpecialistReason> reasons) => [.. reasons.SelectMany(r => r.Matches).SelectMany(m => m.Paths)];

    private static string[] Told(IEnumerable<SpecialistReason> reasons) => [.. reasons.SelectMany(r => r.Matches).Select(m => m.Assignment).OfType<string>()];

    [Fact]
    public void Activating_gives_a_turn_and_nothing_committed_before_it_is_an_event()
    {
        Activate();

        var scan = Events.Rescan(Repository, Name);

        Assert.Equal(["activated"], Told(scan.Reasons));
        Assert.Empty(Paths(scan.Reasons));
    }

    [Fact]
    public void Each_commit_since_the_last_look_is_heard_once_with_its_rule_and_revision()
    {
        Settled();
        var first = Change("one", ("src/watched/b.txt", "b\n"));
        var second = Change("two", ("src/watched/c.txt", "c\n"), ("src/unwatched.txt", "u\n"));
        Change("three", ("src/unwatched.txt", "v\n"));

        var scan = Events.Rescan(Repository, Name);
        var again = Events.Rescan(Repository, Name);

        Assert.Equal(["src/watched/b.txt", "src/watched/c.txt"], Paths(scan.Reasons));
        var matches = scan.Reasons.SelectMany(r => r.Matches).ToList();
        Assert.Equal([first, second], matches.Select(m => m.Revision));
        Assert.All(matches, m => Assert.Equal("watched", m.Rule.Listener.Name));
        Assert.Equal(Paths(scan.Reasons), Paths(again.Reasons));
    }

    [Fact]
    public void A_rename_out_of_the_watched_paths_is_heard()
    {
        Settled();
        File.Delete(Path.Combine(_repo.Root, "src/watched/a.txt"));
        Change("move away", ("src/elsewhere/a.txt", "a\n"));

        Assert.Equal(["src/watched/a.txt"], Paths(Events.Rescan(Repository, Name).Reasons));
    }

    [Fact]
    public void Uncommitted_edits_are_not_heard()
    {
        Settled();
        _repo.Write("src/watched/a.txt", "edited\n");
        _repo.Write("src/watched/new.txt", "new\n");

        Assert.Empty(Events.Rescan(Repository, Name).Reasons);
    }

    /// <summary>A driver of a task that writes one file, its Specialist's spending bounded.</summary>
    private Driver Writing(string file)
    {
        var script = Script(Passing with { Files = new Dictionary<string, string> { [file] = "made\n", ["src/ok.txt"] = "pass\n" } });
        var driver = _repo.Driver(new FakeProvider(script));
        driver.Commands = new SimulatedChecks();
        driver.Limit = new SpendingLimit(
            _repo.Root, _repo.Source, TimeProvider.System, null, Path.Combine(_data.Path, SpendingLimit.AllowedFileName), plansFolder: null,
            new SpecialistFolders(_data.Path, "writer-tests"));
        return driver;
    }

    [Theory]
    [InlineData(true, false)]
    [InlineData(true, true)]
    [InlineData(false, false)]
    public async Task Its_own_tasks_end_is_told_once_and_what_it_landed_is_not_heard_as_a_change(bool approve, bool squashed)
    {
        if (squashed)
        {
            _repo.WriteConfig(ConfigLoader.Load(_repo.Root) with { LandAs = SalonConfig.Squash });
            _repo.Commit("land as one commit");
        }

        Settled();
        var driver = Writing("src/watched/made.txt");
        await driver.StartAsync(Templates.Load("direct"), new TaskOptions { TaskId = "t", Specialist = Name });
        // Someone else commits while the task waits, so that its landing is a merge or a squash onto their work.
        Change("meanwhile", ("src/watched/other.txt", "other\n"));
        await driver.DecideAsync("t", approve);

        var scan = Events.Rescan(Repository, Name);

        Assert.Equal(["src/watched/other.txt"], Paths(scan.Reasons));
        Assert.Equal(["task-started", approve ? "task-landed" : "task-declined"], Told(scan.Reasons));
        Assert.Equal(approve, Repository.FileExistsAt(_repo.Head(), "src/watched/made.txt"));
        Assert.Equal(scan.Reasons.Count, Events.Rescan(Repository, Name).Reasons.Count);
    }

    private EventStore LogOf(string taskId) => TaskArchive.OfMain(Repository).Events(taskId);

    private string AddressOf(string taskId) => TaskState.Fold(LogOf(taskId).ReadFrom(0).Events).Address!;

    private static readonly string[] Ends = ["merged", "declined", "given up", "nothing approved"];

    /// <summary>What the next turn is told has a line that names the task and says this end, and no other.</summary>
    private void AssertTold(string task, string end)
    {
        var told = SpecialistTurns.Say(Events.Take(Repository, Name)!, []);
        var line = Assert.Single(told.Split('\n'),
            l => l.Contains(task, StringComparison.Ordinal) && Ends.Any(e => l.Contains(e, StringComparison.Ordinal)));
        Assert.Equal([end], Ends.Where(e => line.Contains(e, StringComparison.Ordinal)));
    }

    [Theory]
    [InlineData(SpecialistListening.WaitMerged, "merged")]
    [InlineData(SpecialistListening.WaitDeclined, "declined")]
    [InlineData(SpecialistListening.WaitGivenUp, "given up")]
    public async Task A_wait_on_anothers_task_gives_one_turn_that_says_how_it_ended(string assignment, string said)
    {
        Settled();
        var driver = Writing("src/made.txt");
        await driver.StartAsync(Templates.Load("direct"), new TaskOptions { TaskId = "t" });
        // Looked at before the wait, so that the task is already marked as not its own.
        Events.Rescan(Repository, Name);
        var task = AddressOf("t");
        Assert.True(Events.Wait(Repository, Name, task, drop: false).Done);

        if (assignment == SpecialistListening.WaitGivenUp)
        {
            await driver.GiveUpAsync("t");
        }
        else
        {
            await driver.DecideAsync("t", approve: assignment == SpecialistListening.WaitMerged);
        }

        var scan = Events.Rescan(Repository, Name);

        var reason = Assert.Single(scan.Reasons);
        Assert.True(reason.Turn);
        var match = Assert.Single(reason.Matches);
        Assert.Equal((assignment, task, "salon:waits"), (match.Assignment, match.Task, match.Rule.Listener.Name));
        Assert.Single(Events.Rescan(Repository, Name).Reasons);
        Assert.False(Events.Wait(Repository, Name, task, drop: false).Done);
        AssertTold(task, said);
    }

    /// <summary>Puts an open fork of the Specialist's about a task, and gives what tells the news of it.</summary>
    private ForkNews OpenForkAbout(string task)
    {
        var folder = SpecialistRoom.Folder(_data.Path, "writer-tests", Name);
        new ConversationHost(provider: null, TimeProvider.System).Record(
            new ConversationSettings(folder, _repo.Root, "model-a", ""), new ForkPut { Id = "TST-PR-1", Fork = "Which?", Options = [], About = [task] });
        return TestEngine.Of<ProposalWaitsFactory>(_repo.Source).Forks(_data.Path, "writer-tests", _repo.Root, _repo.Source, TimeProvider.System);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task The_news_of_an_open_fork_leaves_a_merge_to_the_wait_on_it_looked_at_yet_or_not(bool looked)
    {
        Settled();
        var driver = Writing("src/made.txt");
        await driver.StartAsync(Templates.Load("direct"), new TaskOptions { TaskId = "t" });
        Events.Rescan(Repository, Name);
        var task = AddressOf("t");
        Assert.True(Events.Wait(Repository, Name, task, drop: false).Done);
        var forks = OpenForkAbout(task);
        Assert.Equal(0, forks.Tell());

        await driver.DecideAsync("t", approve: true);
        if (looked)
        {
            Events.Rescan(Repository, Name);
        }

        var told = forks.Tell() + forks.Tell();

        Assert.Equal(1, told + Events.Rescan(Repository, Name).Reasons.Count);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task An_end_the_news_of_an_open_fork_told_first_is_not_told_again_by_a_wait_or_its_own_task(bool own)
    {
        Settled();
        var driver = Writing("src/made.txt");
        await driver.StartAsync(Templates.Load("direct"), new TaskOptions { TaskId = "t", Specialist = own ? Name : null });
        Events.Rescan(Repository, Name);
        var task = AddressOf("t");
        if (!own)
        {
            Assert.True(Events.Wait(Repository, Name, task, drop: false).Done);
        }

        var forks = OpenForkAbout(task);
        await driver.DecideAsync("t", approve: true);
        // While its definition cannot be used no look keeps anything, so the fork's news is first.
        Change("break", ("docs/salon/specialists/writer.json", "{ nonsense"));
        Assert.Equal(1, forks.Tell());
        Change("mend", ("docs/salon/specialists/writer.json", Definition));
        var activations = new SpecialistActivations(_data.Path);
        Assert.Null(activations.Confirm(Repository, Name, activations.Look(Repository, Name).Difference!).Refusal);

        var scan = Events.Rescan(Repository, Name);

        Assert.Null(scan.Unable);
        Assert.DoesNotContain(Told(scan.Reasons), told => told is "task-landed" or SpecialistListening.WaitMerged);
        Assert.Equal(0, forks.Tell());
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task A_wait_on_its_own_task_adds_nothing_to_what_its_outcome_tells(bool approve)
    {
        Settled();
        var driver = Writing("src/made.txt");
        await driver.StartAsync(Templates.Load("direct"), new TaskOptions { TaskId = "t", Specialist = Name });
        Assert.True(Events.Wait(Repository, Name, AddressOf("t"), drop: false).Done);

        await driver.DecideAsync("t", approve);
        var scan = Events.Rescan(Repository, Name);

        Assert.Equal(["task-started", approve ? "task-landed" : "task-declined"], Told(scan.Reasons));
        // A wait still kept would give a reason now that the outcome is no longer heard beside it.
        Assert.Equal(scan.Reasons.Count, Events.Rescan(Repository, Name).Reasons.Count);
    }

    [Fact]
    public async Task A_wait_on_its_own_task_that_finishes_with_nothing_approved_gives_a_turn()
    {
        Settled();
        await Writing("src/made.txt").StartAsync(Templates.Load("direct"), new TaskOptions { TaskId = "t", Specialist = Name });
        Events.Wait(Repository, Name, AddressOf("t"), drop: false);
        Events.Rescan(Repository, Name);
        var log = LogOf("t");
        var last = log.ReadFrom(0).Events[^1];

        // As the log of such a task ends.
        log.Append(new TaskFinished { Outcome = TaskOutcome.Escalated, Seq = last.Seq + 1, At = last.At });

        Assert.Equal(["task-started", SpecialistListening.WaitUnapproved], Told(Events.Rescan(Repository, Name).Reasons));
        AssertTold(AddressOf("t"), "nothing approved");
    }

    [Fact]
    public async Task A_wait_taken_back_gives_no_turn()
    {
        Settled();
        var driver = Writing("src/made.txt");
        await driver.StartAsync(Templates.Load("direct"), new TaskOptions { TaskId = "t" });
        Events.Wait(Repository, Name, AddressOf("t"), drop: false);

        Assert.True(Events.Wait(Repository, Name, AddressOf("t"), drop: true).Done);
        await driver.DecideAsync("t", approve: true);

        Assert.Empty(Events.Rescan(Repository, Name).Reasons);
    }

    [Fact]
    public async Task A_wait_ends_for_a_paused_specialist_and_its_turn_waits()
    {
        Settled();
        var driver = Writing("src/made.txt");
        await driver.StartAsync(Templates.Load("direct"), new TaskOptions { TaskId = "t" });
        Events.Wait(Repository, Name, AddressOf("t"), drop: false);
        var file = Path.Combine(_data.Path, SpecialistActivations.FileName);
        File.WriteAllText(file, File.ReadAllText(file).Replace("\"paused\": false", "\"paused\": true", StringComparison.Ordinal));

        await driver.GiveUpAsync("t");

        Assert.Equal([SpecialistListening.WaitGivenUp], Told(Events.Rescan(Repository, Name).Reasons));
        Assert.Null(Events.Take(Repository, Name));
    }

    [Fact]
    public void What_was_kept_before_waits_were_recorded_is_still_read()
    {
        Settled();
        var file = Path.Combine(_data.Path, SpecialistActivations.FileName);
        var kept = JsonNode.Parse(File.ReadAllText(file))!;
        kept["specialists"]![0]!["activation"]!["inbox"]!.AsObject().Remove("waits");
        File.WriteAllText(file, kept.ToJsonString());
        Change("one", ("src/watched/b.txt", "b\n"));

        Assert.Equal(["src/watched/b.txt"], Paths(Events.Rescan(Repository, Name).Reasons));
    }

    [Fact]
    public void A_wait_on_no_task_is_refused()
    {
        Settled();

        var (done, answer) = Events.Wait(Repository, Name, "TST-TK-99", drop: false);

        Assert.False(done);
        Assert.Contains("names no task", answer, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Its_own_squash_written_during_a_look_is_not_heard_as_a_change()
    {
        _repo.WriteConfig(ConfigLoader.Load(_repo.Root) with { LandAs = SalonConfig.Squash });
        _repo.Commit("land as one commit");
        Settled();
        var driver = Writing("src/watched/made.txt");
        await driver.StartAsync(Templates.Load("direct"), new TaskOptions { TaskId = "t", Specialist = Name });
        Change("meanwhile", ("src/watched/other.txt", "other\n"));
        using var look = TaskListing.Open();
        // A commit that is not there sends the look to the logs, before the squash is in them.
        TestEngine.Of<LandedWork>(_repo.Source).In(Repository)(new string('0', 40), _repo.Head());

        // As by another process: the look is told nothing.
        await TaskListing.Apart(() => driver.DecideAsync("t", approve: true));

        Assert.Equal(["src/watched/other.txt"], Paths(Events.Rescan(Repository, Name).Reasons));
    }

    [Fact]
    public async Task A_squashed_plan_landing_is_heard_for_anothers_work_in_it_and_not_for_its_own()
    {
        const string branch = "tst/pl-1";
        Settled();
        Repository.CreateBranch(branch, _repo.Head());
        Simulation.CheckOutBranch(_repo.Root, branch);
        foreach (var (id, specialist, file) in new[] { ("own", Name, "src/watched/made.txt"), ("others", null, "src/watched/other.txt") })
        {
            var driver = Writing(file);
            await driver.StartAsync(Templates.Load("direct"), new TaskOptions { TaskId = id, Specialist = specialist });
            await driver.DecideAsync(id, approve: true);
        }

        Simulation.CheckOutBranch(_repo.Root, "main");
        var landing = SquashedLanding.Of(_repo, new Address("TST", "PL", 1), "b");

        var scan = Events.Rescan(Repository, Name);

        Assert.Equal(["src/watched/other.txt"], Paths(scan.Reasons));
        Assert.Equal([landing.Squash], scan.Reasons.SelectMany(r => r.Matches).Where(m => m.Paths.Count > 0).Select(m => m.Revision));
    }

    [Fact]
    public void On_another_branch_a_fresh_baseline_is_asked_for_and_the_tree_is_not_new()
    {
        Settled();
        Repository.CreateBranch("other", _repo.Head());
        Simulation.CheckOutBranch(_repo.Root, "other");
        Change("there", ("src/watched/b.txt", "b\n"));

        var scan = Events.Rescan(Repository, Name);

        Assert.NotNull(scan.NeedsBaseline);
        Assert.Empty(scan.Reasons);
        Assert.Null(Events.Rebaseline(Repository, Name).NeedsBaseline);
        Assert.Empty(Events.Rescan(Repository, Name).Reasons);
        Change("after", ("src/watched/c.txt", "c\n"));
        Assert.Equal(["src/watched/c.txt"], Paths(Events.Rescan(Repository, Name).Reasons));
    }

    [Fact]
    public void A_baseline_that_left_the_history_is_asked_for_afresh()
    {
        var before = _repo.Head();
        Change("to be dropped", ("src/watched/b.txt", "b\n"));
        Settled();
        Simulation.MoveBranch(_repo.Root, "main", before);

        var scan = Events.Rescan(Repository, Name);

        Assert.NotNull(scan.NeedsBaseline);
        Assert.Empty(scan.Reasons);
    }

    [Fact]
    public void With_no_baseline_kept_one_is_asked_for_and_nothing_is_heard_until_it_is_taken()
    {
        Settled();
        var file = Path.Combine(_data.Path, SpecialistActivations.FileName);
        var kept = JsonNode.Parse(File.ReadAllText(file))!;
        kept["specialists"]![0]!["activation"]!.AsObject().Remove("inbox");
        File.WriteAllText(file, kept.ToJsonString());
        Change("unseen", ("src/watched/b.txt", "b\n"));

        var scan = Events.Rescan(Repository, Name);
        Events.Rebaseline(Repository, Name);

        Assert.NotNull(scan.NeedsBaseline);
        Assert.Empty(Events.Rescan(Repository, Name).Reasons);
    }

    [Fact]
    public void A_preview_before_activation_shows_the_matches_and_consumes_nothing()
    {
        var since = _repo.Head();
        Change("one", ("src/watched/b.txt", "b\n"));

        var preview = Events.Preview(Repository, Name, since);

        Assert.Equal(["src/watched/b.txt"], Paths(preview.Reasons));
        Assert.False(new SpecialistActivations(_data.Path).Look(Repository, Name).Active);
        Assert.False(File.Exists(Path.Combine(_data.Path, SpecialistActivations.FileName)));
    }

    [Fact]
    public void A_preview_of_an_active_specialist_leaves_the_change_for_the_rescan()
    {
        Settled();
        Change("one", ("src/watched/b.txt", "b\n"));

        Assert.Equal(["src/watched/b.txt"], Paths(Events.Preview(Repository, Name).Reasons));
        Assert.Null(Events.Take(Repository, Name));
        Assert.Equal(["src/watched/b.txt"], Paths(Events.Rescan(Repository, Name).Reasons));
    }

    [Fact]
    public void A_batch_is_taken_whole_given_again_until_handled_and_later_arrivals_wait_for_the_next()
    {
        Settled();
        Change("one", ("src/watched/b.txt", "b\n"));
        Change("two", ("src/watched/c.txt", "c\n"));
        Events.Rescan(Repository, Name);
        var taken = Events.Take(Repository, Name)!;
        Change("three", ("src/watched/d.txt", "d\n"));
        Events.Rescan(Repository, Name);

        // As after a crash, before the batch was marked.
        var again = Events.Take(Repository, Name)!;
        Events.Handled(Repository, Name, again.Number);
        Events.Handled(Repository, Name, again.Number);
        var next = Events.Take(Repository, Name)!;

        Assert.Equal(["src/watched/b.txt", "src/watched/c.txt"], Paths(taken.Reasons));
        Assert.Equal((taken.Number, Paths(taken.Reasons).Length), (again.Number, Paths(again.Reasons).Length));
        Assert.NotEqual(taken.Number, next.Number);
        Assert.Equal(["src/watched/d.txt"], Paths(next.Reasons));
    }

    [Fact]
    public void A_paused_specialist_collects_and_keeps_what_it_hears()
    {
        Settled();
        var file = Path.Combine(_data.Path, SpecialistActivations.FileName);
        File.WriteAllText(file, File.ReadAllText(file).Replace("\"paused\": false", "\"paused\": true", StringComparison.Ordinal));
        Change("one", ("src/watched/b.txt", "b\n"));

        var scan = Events.Rescan(Repository, Name);

        Assert.Equal(["src/watched/b.txt"], Paths(scan.Reasons));
        Assert.Null(Events.Take(Repository, Name));
        Assert.Single(Events.Rescan(Repository, Name).Reasons);
    }
}
