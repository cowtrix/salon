using Salon.Core;
using Salon.Engine;
using Salon.SourceControl;

namespace Salon.Engine.Tests;

public sealed class PausesTests : IDisposable
{
    private const string Name = "migration";
    private const string Plan = "TST-PL-1";

    private readonly SimulatedTestRepo _repo = new(SimulatedTestRepo.DefaultConfig with
    {
        Scopes = new Dictionary<string, ScopeConfig> { ["concepts"] = new() { Paths = ["notes/**"] } },
    });
    private readonly string _data = Directory.CreateTempSubdirectory("salon-pauses").FullName;

    public void Dispose()
    {
        _repo.Dispose();
        Directory.Delete(_data, recursive: true);
    }

    private IRepository Repository => _repo.Source.Open(_repo.Root, new("test", "test@localhost"));

    /// <summary>A new one each time, standing in for a new process over the same data folder.</summary>
    private PauseFile Pauses => new(_data);

    private PauseHolds Look(PauseSubject subject) => Pauses.Look(Repository, subject);

    [Fact]
    public void Resuming_a_parent_leaves_a_childs_own_pause()
    {
        IPauses Store() => Pauses;
        var task = PauseSubject.Task("t", Plan, specialist: null);
        Store().Pause(Repository, PauseNode.Plan(Plan));
        Store().Pause(Repository, PauseNode.Task("t"));
        Assert.Equal([PauseNode.Plan(Plan)], Store().Look(Repository, task).Parents);

        Assert.True(Store().Resume(Repository, PauseNode.Plan(Plan)));

        var holds = Store().Look(Repository, task);
        Assert.True(holds.Own);
        Assert.Empty(holds.Parents);
    }

    [Fact]
    public void A_paused_specialist_holds_the_task_it_delegated()
    {
        _repo.Write("docs/salon/specialists/migration.json", """
            { "name": "migration", "parent": "desk", "goal": "Document.", "progress": "Covered.", "territory": "concepts",
              "workflows": ["docs"], "cap": 800 }
            """);
        _repo.Commit("define");
        var activations = new SpecialistActivations(_data);
        Assert.Null(activations.Activate(Repository, Name, activations.Look(Repository, Name).Difference!).Refusal);
        var task = PauseSubject.Task("t", plan: null, Name);
        Assert.False(Look(task).Held);

        Assert.Null(new SpecialistControls(_data, "key", TestEngine.Of<LandedWork>(_repo.Source)).Pause(Repository, Name).Refusal);

        Assert.Equal([PauseNode.Specialist(Name)], Look(task).Parents);
    }

    [Theory]
    [InlineData("not json")]
    [InlineData("""{ "specialists": [ { "repository": "r" } ] }""")]
    public void Damaged_activations_are_a_setup_error_and_still_hold_a_delegated_task(string kept)
    {
        File.WriteAllText(Path.Combine(_data, SpecialistActivations.FileName), kept);

        var failed = Assert.Throws<SalonSetupException>(() => Look(PauseSubject.Task("t", plan: null, Name)));
        var checks = TestEngine.Of<PauseChecksFactory>(_repo.Source).For(_data, _repo.Root);
        var hold = checks.On(PauseSubject.Task("t", plan: null, Name));

        Assert.Contains("Mend", failed.Message);
        Assert.Equal(failed.Message, hold?.Why);
    }

    [Theory]
    [InlineData("not json")]
    [InlineData("")]
    [InlineData("{}")]
    [InlineData("""{ "paused": [ { "repository": "r", "kind": "everything", "name": "" } ] }""")]
    [InlineData("""{ "paused": [ { "repository": "r", "name": "" } ] }""")]
    [InlineData("""{ "paused": [ { "repository": "r", "kind": "task", "name": "" } ] }""")]
    public void A_file_that_cannot_be_understood_is_an_error_that_names_it_and_never_nothing_paused(string kept)
    {
        var path = Path.Combine(_data, PauseFile.FileName);
        File.WriteAllText(path, kept);

        var read = Assert.Throws<SalonSetupException>(() => Look(PauseSubject.Repository));
        var written = Assert.Throws<SalonSetupException>(() => Pauses.Pause(Repository, PauseNode.Desk));

        Assert.All(new[] { read, written }, e => Assert.True(e.Message.Contains(path) && e.Message.Contains("Mend"), e.Message));
        Assert.Equal(kept, File.ReadAllText(path));
    }
}
