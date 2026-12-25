using Salon.Core;
using Salon.Engine;
using Salon.Providers;
using Salon.Providers.Fake;
using Salon.SourceControl;

namespace Salon.Engine.Tests;

public sealed class SpecialistListenersTests : IDisposable
{
    private const string Name = "writer";
    private const string Path = "docs/salon/specialists/writer.json";
    private const string Sources = """{ "name": "sources", "paths": ["notes/plan/**"], "origin": "others" }""";

    private readonly SimulatedTestRepo _repo = new(SimulatedTestRepo.DefaultConfig with
    {
        Scopes = new Dictionary<string, ScopeConfig> { ["concepts"] = new() { Paths = ["notes/concepts/**"] } },
    });

    private readonly TempFolder _data = new();
    private readonly TempFolder _other = new();

    public void Dispose()
    {
        _repo.Dispose();
        _data.Dispose();
        _other.Dispose();
    }

    private IRepository Repository => _repo.Source.Open(_repo.Root, new("test", "test@localhost"));

    private static string Definition(int cap, params string[] listeners) =>
        $$"""
        { "name": "writer", "parent": "desk", "goal": "Document.", "progress": "Covered.", "territory": "concepts",
          "workflows": ["direct"], "cap": {{cap}}, "listeners": [{{string.Join(", ", listeners)}}] }
        """;

    private void Define(int cap, params string[] listeners)
    {
        _repo.Write(Path, Definition(cap, listeners));
        _repo.Commit("define");
    }

    private void Accept(string data)
    {
        var activations = new SpecialistActivations(data);
        var standing = activations.Look(Repository, Name);
        var move = standing.Active
            ? activations.Confirm(Repository, Name, standing.Difference!)
            : activations.Activate(Repository, Name, standing.Difference!);
        Assert.Null(move.Refusal);
    }

    private SpecialistListeners On(string data) => new(data, TimeProvider.System);

    private static SpecialistListener Watch(string name, string path, string origin = "any") => new() { Name = name, Paths = [path], Origin = origin };

    private static SpecialistEvent Commit(string path) => new(null, [path], Own: false, Revision: "abc");

    private string[] Heard(string data, SpecialistEvent happened) =>
        [.. On(data).Match(Repository, Name, happened).Matches.Select(m => m.Rule.Listener.Name)];

    [Theory]
    [InlineData("activated", false, true)]
    [InlineData("message", false, true)]
    [InlineData("task-landed", true, true)]
    [InlineData("task-declined", true, true)]
    [InlineData("task-needs-help", true, true)]
    [InlineData("task-started", true, false)]
    public void A_specialist_without_listeners_of_its_own_is_told_what_every_one_needs(string assignment, bool own, bool turn)
    {
        Define(800);
        Accept(_data.Path);

        var heard = On(_data.Path).Match(Repository, Name, new(assignment, [], own, Task: "TST-TK-1"));

        Assert.Equal(assignment, Assert.Single(heard.Matches).Assignment);
        Assert.Equal(turn, heard.Turn);
    }

    [Fact]
    public void A_waiting_gate_and_an_unrelated_commit_are_heard_by_none_and_a_watched_change_names_its_paths()
    {
        Define(800, Sources);
        Accept(_data.Path);

        Assert.Empty(Heard(_data.Path, new(SpecialistEvent.GateWaiting, [], Own: true)));
        Assert.Empty(Heard(_data.Path, Commit("src/unrelated.cs")));
        var heard = On(_data.Path).Match(Repository, Name, new(null, ["notes/plan/a.md", "src/b.cs"], Own: false));

        Assert.True(heard.Turn);
        Assert.Equal(["notes/plan/a.md"], Assert.Single(heard.Matches).Paths);
    }

    [Fact]
    public void A_landing_of_its_own_task_counts_through_the_outcome_alone_where_paths_match_too()
    {
        Define(800, """{ "name": "concepts", "paths": ["notes/concepts/**"] }""");
        Accept(_data.Path);

        var heard = On(_data.Path).Match(Repository, Name, new("task-landed", ["notes/concepts/a.md"], Own: true));

        var match = Assert.Single(heard.Matches);
        Assert.Equal(SpecialistListening.Intrinsic, match.Rule.From);
        Assert.Empty(match.Paths);
    }

    [Fact]
    public void A_local_edit_holds_at_once_on_its_own_machine_alone_and_is_not_committed()
    {
        Define(800, Sources);
        Accept(_data.Path);
        Accept(_other.Path);
        var head = _repo.Head();

        Assert.Null(On(_data.Path).Set(Repository, Name, SpecialistListening.Desk, Watch("mine", "notes/concepts/a.md")).Refusal);

        Assert.Equal(["mine"], Heard(_data.Path, Commit("notes/concepts/a.md")));
        Assert.Empty(Heard(_other.Path, Commit("notes/concepts/a.md")));
        var rule = Assert.Single(On(_data.Path).Inspect(Repository, Name).Rules, r => r.From == SpecialistListening.Local);
        Assert.Equal(SpecialistListening.Desk, rule.By);
        Assert.Equal(head, _repo.Head());
        Assert.Empty(_repo.StatusBesidesCatalogue());
    }

    [Fact]
    public void An_intrinsic_listener_can_be_neither_removed_nor_changed()
    {
        Define(800);
        Accept(_data.Path);
        var listeners = On(_data.Path);
        var intrinsic = listeners.Inspect(Repository, Name).Rules.Select(r => r.Listener).ToList();

        foreach (var listener in intrinsic)
        {
            Assert.Contains("intrinsic", listeners.Remove(Repository, Name, SpecialistListening.Person, listener.Name).Refusal);
            Assert.Contains("intrinsic", listeners.Set(Repository, Name, SpecialistListening.Person, listener with { Assignment = ["message"] }).Refusal);
        }

        Assert.Equal(intrinsic.Select(l => l.Name), listeners.Inspect(Repository, Name).Rules.Select(r => r.Listener.Name));
    }

    [Theory]
    [InlineData("src/**")]
    [InlineData("notes/**")]
    [InlineData("../elsewhere/**")]
    public void A_watch_outside_what_the_specialist_concerns_is_refused(string path)
    {
        Define(800, Sources);
        Accept(_data.Path);

        var move = On(_data.Path).Set(Repository, Name, SpecialistListening.Person, Watch("wide", path));

        Assert.NotNull(move.Refusal);
        Assert.Empty(move.View.Edits);
    }

    [Fact]
    public void A_local_edit_survives_a_default_update()
    {
        Define(800, Sources);
        Accept(_data.Path);
        Assert.Null(On(_data.Path).Set(Repository, Name, SpecialistListening.Person, Watch("sources", "notes/plan/a.md")).Refusal);
        Assert.Null(On(_data.Path).Set(Repository, Name, SpecialistListening.Person, Watch("mine", "notes/concepts/a.md")).Refusal);

        Define(700, Sources.Replace("others", "any"), """{ "name": "more", "assignment": ["message"] }""");
        Accept(_data.Path);

        Assert.Equal(["sources"], Heard(_data.Path, Commit("notes/plan/a.md")));
        Assert.Empty(Heard(_data.Path, Commit("notes/plan/b.md")));
        Assert.Equal(["mine"], Heard(_data.Path, Commit("notes/concepts/a.md")));
    }

    [Fact]
    public void A_kept_watch_is_withdrawn_when_the_grant_narrows_and_stays_so_when_the_grant_returns()
    {
        Define(800, Sources);
        Accept(_data.Path);
        Assert.Null(On(_data.Path).Set(Repository, Name, SpecialistListening.Person, Watch("mine", "notes/plan/a.md")).Refusal);

        Define(800);
        Assert.Empty(Heard(_data.Path, Commit("notes/plan/a.md")));
        Define(800, Sources);
        Accept(_data.Path);

        Assert.Equal(["sources"], Heard(_data.Path, Commit("notes/plan/a.md")));
        Assert.Equal(["notes/plan/a.md"], Assert.Single(On(_data.Path).Inspect(Repository, Name).Edits).Withdrawn);
    }

    [Fact]
    public void A_promotion_names_the_file_the_definition_is_kept_in_whatever_the_case_of_its_name()
    {
        _repo.Write(Path, Definition(800).Replace("\"writer\"", "\"Writer\""));
        _repo.Commit("define");
        Accept(_data.Path);
        Assert.Null(On(_data.Path).Set(Repository, Name, SpecialistListening.Person, Watch("mine", "notes/concepts/a.md")).Refusal);

        var (description, refusal) = On(_data.Path).Promotion(Repository, "WRITER", ["mine"]);

        Assert.Null(refusal);
        Assert.Contains($"`{Path}`", description);
    }

    [Fact]
    public async Task A_promoted_listener_is_heard_once_after_it_lands()
    {
        Define(800, Sources);
        Accept(_data.Path);
        var added = Watch("mine", "notes/concepts/a.md");
        Assert.Null(On(_data.Path).Set(Repository, Name, SpecialistListening.Person, added).Refusal);
        var (description, refusal) = On(_data.Path).Promotion(Repository, Name, ["mine"]);
        Assert.Null(refusal);
        Assert.Contains("notes/concepts/a.md", description);

        var drafted = Definition(800, Sources, """{ "name": "mine", "paths": ["notes/concepts/a.md"] }""");
        var driver = _repo.Driver(new FakeProvider(new FakeScript
        {
            Steps = { ["write"] = [new FakeAttempt { Files = new Dictionary<string, string> { [Path] = drafted } }], ["review"] = [new FakeAttempt()] },
        }));
        await driver.StartAsync(Templates.Load(SpecialistDrafting.Workflow), new TaskOptions { TaskId = "t", Description = description!, DispatchedBy = Desk.Dispatcher });

        // At the gate, and so also where the person declines there, the edit stands.
        Assert.Equal(["mine"], Heard(_data.Path, Commit("notes/concepts/a.md")));
        await driver.DecideAsync("t", approve: true);
        Assert.Equal(["mine"], Heard(_data.Path, Commit("notes/concepts/a.md")));
        Accept(_data.Path);

        Assert.Equal(["mine"], Heard(_data.Path, Commit("notes/concepts/a.md")));
        var view = On(_data.Path).Inspect(Repository, Name);
        Assert.Empty(view.Edits);
        Assert.Empty(view.Promotion);
    }

    [Fact]
    public async Task A_specialist_edits_its_own_listeners_alone_and_the_desk_proposes_promoting_them_by_a_draft()
    {
        Define(800, Sources);
        Accept(_data.Path);
        var room = TestEngine.SpecialistRoom(_data.Path, "atlas", _repo.Root, Name, "model-a", _repo.Source);
        var tools = room.Tools(TestEngine.Conversations());
        Task<ToolCallResult> Set(string specialist) =>
            tools.CallAsync(SpecialistListening.Tool, ["set", specialist, "mine", "", "notes/concepts/**", ""], CancellationToken.None);
        var desk = TestEngine.DeskRoom(_data.Path, "atlas", _repo.Root, [SpecialistDrafting.Workflow], "model-a", _repo.Source);

        Assert.True((await Set("other")).Refused);
        Assert.False((await Set("")).Refused);
        var promoted = await desk.Tools(TestEngine.Conversations()).CallAsync(
            SpecialistListening.Tool, ["promote", Name, "mine", "", "", ""], CancellationToken.None);

        Assert.False(promoted.Refused);
        var proposal = Assert.Single(ConversationHost.Read(desk.Settings.Directory).Proposals);
        Assert.True(proposal.Open);
        Assert.Contains("notes/concepts/**", proposal.Asked.Description);
        Assert.Equal([$"{SpecialistDefinition.Folder}/{Name}.json"], proposal.Asked.Writes);
        Assert.Empty(desk.Tasks());
    }
}
