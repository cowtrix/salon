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

    private readonly SimulatedTestRepo _repo = new(SimulatedTestRepo.DefaultConfig with
    {
        Scopes = new Dictionary<string, ScopeConfig> { ["concepts"] = new() { Paths = ["notes/concepts/**"] } },
    });

    private readonly TempFolder _data = new();

    public SpecialistEventsTests()
    {
        _repo.Write("docs/salon/specialists/writer.json", """
            { "name": "writer", "parent": "desk", "goal": "Document.", "progress": "Covered.", "territory": "concepts",
              "workflows": ["direct"], "cap": 1000000,
              "listeners": [ { "name": "watched", "paths": ["src/watched/**"] } ] }
            """);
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
    private SpecialistEvents Events => new(_data.Path);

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

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Its_own_tasks_end_is_told_once_and_what_it_landed_is_not_heard_as_a_change(bool approve)
    {
        Settled();
        var script = Script(Passing with { Files = new Dictionary<string, string> { ["src/watched/made.txt"] = "made\n", ["src/ok.txt"] = "pass\n" } });
        var driver = _repo.Driver(new FakeProvider(script));
        driver.Commands = new SimulatedChecks();
        driver.Limit = new SpendingLimit(
            _repo.Root, _repo.Source, TimeProvider.System, null, Path.Combine(_data.Path, SpendingLimit.AllowedFileName), plansFolder: null,
            new SpecialistFolders(_data.Path, "writer-tests"));
        await driver.StartAsync(Templates.Load("direct"), new TaskOptions { TaskId = "t", Specialist = Name });
        // Someone else commits while the task waits, so that its landing is a merge.
        Change("meanwhile", ("src/watched/other.txt", "other\n"));
        await driver.DecideAsync("t", approve);

        var scan = Events.Rescan(Repository, Name);

        Assert.Equal(["src/watched/other.txt"], Paths(scan.Reasons));
        Assert.Equal(["task-started", approve ? "task-landed" : "task-declined"], Told(scan.Reasons));
        Assert.Equal(approve, Repository.FileExistsAt(_repo.Head(), "src/watched/made.txt"));
        Assert.Equal(scan.Reasons.Count, Events.Rescan(Repository, Name).Reasons.Count);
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
