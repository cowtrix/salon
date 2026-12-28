using System.Text.Json.Nodes;
using Salon.Core;
using Salon.Engine;
using Salon.SourceControl;

namespace Salon.Engine.Tests;

public sealed class SpecialistDefinitionNewsTests : IDisposable
{
    private const string Name = "writer";
    private const string File = "docs/salon/specialists/writer.json";

    private readonly SimulatedTestRepo _repo = new(SimulatedTestRepo.DefaultConfig with
    {
        Scopes = new Dictionary<string, ScopeConfig> { ["code"] = new() { Paths = ["src/**"] } },
    });

    private readonly TempFolder _data = new();

    public SpecialistDefinitionNewsTests() => Define();

    public void Dispose()
    {
        _repo.Dispose();
        _data.Dispose();
    }

    private IRepository Repository => _repo.Source.Open(_repo.Root, new("test", "test@localhost"));

    /// <summary>A new one each time, as after a restart.</summary>
    private SpecialistEvents Events => new(_data.Path, TestEngine.Of<LandedWork>(_repo.Source, null));

    private SpecialistActivations Activations => new(_data.Path);

    private SpecialistStanding Look() => Activations.Look(Repository, Name);

    private void Define(string goal = "Document.", string workflows = "\"direct\"", string listeners = "")
    {
        _repo.Write(File, $$"""
            { "name": "writer", "parent": "desk", "goal": "{{goal}}", "progress": "Covered.", "territory": "code",
              "workflows": [{{workflows}}], "cap": 1000000, "listeners": [{{listeners}}] }
            """);
        _repo.Commit("define");
    }

    private void Activate() => Assert.Null(Activations.Activate(Repository, Name, Look().Difference!).Refusal);

    /// <summary>Activated, with the activation's own turn over.</summary>
    private void Settled()
    {
        Activate();
        Told();
    }

    private void Confirm() => Assert.Null(Activations.Confirm(Repository, Name, Look().Pending!).Refusal);

    /// <summary>What the next turn is told, that turn then over; null where no turn is due.</summary>
    private string? Told()
    {
        Events.Rescan(Repository, Name);
        if (Events.Take(Repository, Name) is not { } batch)
        {
            return null;
        }

        Events.Handled(Repository, Name, batch.Number);
        return SpecialistTurns.Say(batch, []);
    }

    private static void AssertNames(string told, string field, string was, string now)
    {
        var line = Assert.Single(told.Split('\n'), l => l.Contains(field, StringComparison.Ordinal));
        Assert.True(line.IndexOf(was, StringComparison.Ordinal) is var at and >= 0 && line.IndexOf(now, StringComparison.Ordinal) > at, line);
    }

    [Fact]
    public void A_confirmed_change_gives_a_turn_that_names_what_changed()
    {
        Settled();
        Define(goal: "Rewrite.");
        Assert.Null(Told());

        Confirm();
        var told = Told();

        Assert.NotNull(told);
        AssertNames(told, "Goal", "Document.", "Rewrite.");
        Assert.DoesNotContain("Workflows", told);
        Assert.Null(Told());
    }

    [Fact]
    public void A_withdrawal_gives_one_turn_that_names_it_however_often_salon_looks()
    {
        Settled();
        Define(workflows: "");

        Look();
        Events.Rescan(Repository, Name);
        Look();
        var told = Told();

        Assert.NotNull(told);
        AssertNames(told, "Workflows", "direct", "None");
        Look();
        Assert.Null(Told());
    }

    [Fact]
    public void Events_of_a_listener_in_another_order_give_no_turn()
    {
        Define(listeners: """{ "name": "outcomes", "assignment": ["task-landed", "task-declined"] }""");
        Settled();

        Define(listeners: """{ "name": "outcomes", "assignment": ["task-declined", "task-landed"] }""");

        Assert.Null(Told());
    }

    [Fact]
    public void A_declined_change_gives_no_turn()
    {
        Settled();
        Define(goal: "Rewrite.");

        Assert.Null(Activations.Decline(Repository, Name, Look().Pending!).Refusal);

        Assert.Null(Told());
    }

    [Fact]
    public void A_definition_that_is_gone_is_not_news_and_confirming_its_return_is()
    {
        Settled();
        System.IO.File.Delete(Path.Combine(_repo.Root, File));
        _repo.Commit("remove");
        Assert.Null(Told());

        Define();
        Assert.Null(Told());
        Confirm();
        var told = Told();

        Assert.NotNull(told);
        AssertNames(told, "Goal", "None", "Document.");
    }

    [Fact]
    public void An_archived_specialist_is_told_nothing()
    {
        Settled();
        var controls = new SpecialistControls(_data.Path, "writer-tests", TestEngine.Of<LandedWork>(_repo.Source, null));
        Assert.Null(controls.Archive(Repository, Name).Refusal);

        Define(workflows: "");
        Look();

        Assert.Empty(Events.Rescan(Repository, Name).Reasons);
    }

    [Fact]
    public void Reasons_kept_before_changes_were_recorded_are_still_read()
    {
        Activate();
        var path = Path.Combine(_data.Path, SpecialistActivations.FileName);
        var kept = JsonNode.Parse(System.IO.File.ReadAllText(path))!;
        foreach (var reason in kept["specialists"]![0]!["activation"]!["inbox"]!["reasons"]!.AsArray())
        {
            foreach (var match in reason!["matches"]!.AsArray())
            {
                Assert.True(match!.AsObject().Remove("changed"));
            }
        }

        System.IO.File.WriteAllText(path, kept.ToJsonString());

        Assert.Contains("activated", Told());
    }
}
