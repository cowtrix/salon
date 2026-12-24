using Salon.Core;
using Salon.Engine;
using Salon.SourceControl;

namespace Salon.Engine.Tests;

public sealed class SpecialistActivationsTests : IDisposable
{
    private const string Name = "migration";
    private const string File = "docs/salon/specialists/migration.json";

    private readonly SimulatedTestRepo _repo = new(Config(["notes/concepts/**"]));
    private readonly string _data = Directory.CreateTempSubdirectory("salon-specialists").FullName;

    public void Dispose()
    {
        _repo.Dispose();
        Directory.Delete(_data, recursive: true);
    }

    private static SalonConfig Config(string[] concepts) => SimulatedTestRepo.DefaultConfig with
    {
        Scopes = new Dictionary<string, ScopeConfig> { ["concepts"] = new() { Paths = concepts } },
    };

    private void Define(int cap = 800, string goal = "Document.", string workflows = "\"docs\"")
    {
        _repo.Write(File, $$"""
            { "name": "migration", "parent": "desk", "goal": "{{goal}}", "progress": "Covered.", "territory": "concepts",
              "workflows": [{{workflows}}], "cap": {{cap}} }
            """);
        _repo.Commit("define");
    }

    private IRepository Repository => _repo.Source.Open(_repo.Root, new("test", "test@localhost"));

    /// <summary>A new one each time, so nothing is remembered but what the data folder holds.</summary>
    private SpecialistActivations Machine(string name = "one") => new(Path.Combine(_data, name));

    private SpecialistStanding Look(string machine = "one") => Machine(machine).Look(Repository, Name);

    private void Activate()
    {
        var shown = Look().Difference!;
        Assert.Null(Machine().Activate(Repository, Name, shown).Refusal);
    }

    [Fact]
    public void A_definition_is_inactive_until_activated_and_activation_is_of_one_machine_and_outlasts_a_restart()
    {
        Define();
        var found = Look();
        Assert.False(found.Active);
        Assert.Null(found.Effective);
        Assert.Null(found.Pending);

        Activate();

        Assert.Equal(800, Look().Effective!.Definition.Cap);
        Assert.False(Look("two").Active);
        Assert.Null(Look("two").Effective);
    }

    [Fact]
    public void A_mixed_change_applies_its_reductions_while_the_rest_waits()
    {
        Define(workflows: "\"docs\"");
        Activate();

        Define(cap: 500, goal: "Rewrite.", workflows: "\"reviewed\"");
        var standing = Look();

        Assert.Equal(500, standing.Effective!.Definition.Cap);
        Assert.Empty(standing.Effective.Definition.Workflows);
        Assert.Equal("Document.", standing.Effective.Definition.Goal);
        Assert.Equal(["reviewed"], standing.Pending!.To.Definition.Workflows);

        Assert.Null(Machine().Confirm(Repository, Name, standing.Pending).Refusal);
        Assert.Equal("Rewrite.", Look().Effective!.Definition.Goal);
        Assert.Equal(["reviewed"], Look().Effective!.Definition.Workflows);
        Assert.Null(Look().Pending);
    }

    [Fact]
    public void A_declined_expansion_gives_nothing_and_a_withdrawn_permission_restored_waits_again()
    {
        Define();
        Activate();
        Define(cap: 900, workflows: "\"reviewed\"");

        var declined = Machine().Decline(Repository, Name, Look().Pending!);

        Assert.Null(declined.Refusal);
        Assert.Null(Look().Pending);
        Assert.Equal(800, Look().Effective!.Definition.Cap);
        Assert.Empty(Look().Effective!.Definition.Workflows);

        Define();
        Assert.Empty(Look().Effective!.Definition.Workflows);
        Assert.Equal(["docs"], Look().Pending!.To.Definition.Workflows);
    }

    [Fact]
    public void A_scope_that_covers_more_waits_and_one_that_covers_less_applies_at_once()
    {
        Define();
        Activate();

        _repo.WriteConfig(Config(["notes/concepts/**", "src/**"]));
        _repo.Commit("widen");

        Assert.Equal(["notes/concepts/**"], Look().Effective!.Writes);
        Assert.Equal(["notes/concepts/**", "src/**"], Look().Pending!.To.Writes);

        _repo.WriteConfig(Config(["notes/concepts/a/**"]));
        _repo.Commit("narrow");

        Assert.Equal(["notes/concepts/a/**"], Look().Effective!.Writes);
        Assert.Null(Look().Pending);
    }

    [Fact]
    public void A_removed_definition_runs_on_nothing_and_its_return_or_replacement_waits_for_confirmation()
    {
        Define();
        Activate();

        System.IO.File.Delete(Path.Combine(_repo.Root, File));
        _repo.Commit("remove");

        var removed = Assert.Single(Machine().Look(Repository));
        Assert.Null(removed.Effective);
        Assert.Null(removed.Difference);

        Define(cap: 2000, goal: "Something else.");
        var replaced = Look();
        Assert.Null(replaced.Effective);
        Assert.Equal("Something else.", replaced.Pending!.To.Definition.Goal);
    }

    [Fact]
    public void A_definition_that_no_longer_holds_runs_on_nothing_and_says_why()
    {
        Define();
        Activate();

        Define(workflows: "\"nothing.json\"");
        var standing = Look();

        Assert.Null(standing.Effective);
        Assert.Contains("does not exist", Assert.Single(standing.Problems));
        Assert.Contains(standing.Problems[0], SpecialistRoom.NothingRuns(standing));

        Define();
        Assert.Null(Look().Effective);
        Assert.NotNull(Look().Pending);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void A_definition_changed_since_it_was_shown_is_not_accepted(bool active)
    {
        Define();
        if (active)
        {
            Activate();
            Define(cap: 900);
        }

        var shown = Look().Difference!;
        Define(cap: 5000);
        var move = active ? Machine().Confirm(Repository, Name, shown) : Machine().Activate(Repository, Name, shown);

        Assert.NotNull(move.Refusal);
        Assert.Equal(5000, move.Standing.Difference!.To.Definition.Cap);
        Assert.Equal(active, move.Standing.Active);
        Assert.Equal(active ? 800 : null, move.Standing.Effective?.Definition.Cap);
    }
}
