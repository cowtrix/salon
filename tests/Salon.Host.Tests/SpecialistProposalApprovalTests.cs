using System.Text.Json;
using Salon.Cli;
using Salon.Core;
using Salon.Engine;
using Salon.Engine.Tests;
using Salon.Providers;
using Salon.UI;

namespace Salon.Host.Tests;

/// <summary>Approval, from the command bar, of a task of any workflow that a Specialist proposes.</summary>
public sealed class SpecialistProposalApprovalTests
{
    private const string Key = "repo";
    private const string Name = "migration";

    private const string Steps = """
        { "steps": [
          { "id": "implement", "step": "implement", "model": "strong", "territories": ["code"],
            "rights": [ { "name": "web-read", "hosts": ["docs.example.com"] } ] },
          { "id": "check", "step": "check" },
          { "id": "review", "step": "review", "model": "verifier", "verifies": ["implement"] },
          { "id": "approve", "step": "approve" } ] }
        """;

    /// <summary>The Specialist is granted `docs` alone, and proposes the workflow given, or one of the steps given where it names none.</summary>
    private static Task<ToolCallResult> ProposeAsync(string data, string key, SimulatedTestRepo repo, string workflow, string steps = "")
    {
        var config = ConfigLoader.Load(repo.Root);
        repo.WriteConfig(config with
        {
            Scopes = new Dictionary<string, ScopeConfig>(config.Scopes) { ["given"] = new() { Paths = ["notes/**"] }, ["code"] = new() { Paths = ["src/**"] } },
            Rights = new RightsConfig { WebRead = new WebReadConfig { Hosts = ["docs.example.com"] } },
        });
        repo.Write($"docs/salon/specialists/{Name}.json", $$"""
            { "name": "{{Name}}", "parent": "desk", "goal": "Document.", "progress": "Covered.", "territory": "given",
              "workflows": ["docs"], "cap": 1000000 }
            """);
        repo.Commit("define");
        var repository = repo.Source.Open(repo.Root, new("test", "test@localhost"));
        var activations = new SpecialistActivations(data);
        Assert.Null(activations.Activate(repository, Name, activations.Look(repository, Name).Difference!).Refusal);

        using var assembled = steps.Length == 0 ? null : JsonDocument.Parse(steps);
        var asked = new ProposalArguments
        {
            Name = "Mend the index", Description = "Mend the index.", Workflow = workflow, Why = "It is broken.", Writes = "src/fix.cs",
            Steps = assembled?.RootElement.GetProperty("steps").GetRawText(),
        };
        return TestEngine.SpecialistRoom(data, key, repo.Root, Name, "model-a", repo.Source, config: ConfigLoader.Load(repo.Root), workflows: workflow.Length == 0 ? null : [workflow])
            .Tools(TestEngine.Conversations())
            .CallAsync(Desk.ProposeTask, [asked.ToJson()], CancellationToken.None);
    }

    private static ConversationSettings Conversation(string data, string key, SimulatedTestRepo repo) =>
        new(SpecialistRoom.Folder(data, key, Name), repo.Root, "", "");

    private static void Save(SimulatedTestRepo repo, string host)
    {
        var flow = Templates.Load("direct");
        var right = new StepRight { Name = Rights.WebRead, Hosts = [host] };
        repo.Write("docs/salon/workflows/mine.json", SalonJson.Serialize(flow with { Steps = [.. flow.Steps.Select(s => s.Id == "implement" ? s with { Rights = [right] } : s)] }));
    }

    [Fact]
    public async Task Approval_is_refused_where_the_workflows_rights_are_no_longer_those_the_person_was_shown()
    {
        using var repo = new SimulatedTestRepo();
        var data = TempFolder.Make();
        try
        {
            Save(repo, "docs.example.com");
            var proposed = await ProposeAsync(data, Key, repo, "mine.json");
            Assert.False(proposed.Refused, proposed.Text);
            var settings = Conversation(data, Key, repo);
            var id = Assert.Single(ConversationHost.Read(settings.Directory).Proposals).Asked.Id;
            Save(repo, "other.example.com");
            var commands = new MachineCommands(new FixedRepositories(new ListedRepository(Key, repo.Root)), null, repo.Source, TestEngine.Of<OwnerRoomFactory>(repo.Source), TestEngine.Of<DeskRoomFactory>(repo.Source), TestEngine.Of<SpecialistRoomFactory>(repo.Source), TestEngine.Of<SpendingLimitFactory>(repo.Source), "no-such-salon", [], archive: null, dataFolder: data, new PauseFile(data), TimeProvider.System);

            var outcome = await commands.AnswerAsync(WorldView.SpecialistNodeId(Key, Name), id, Widgets.Approve, null);

            Assert.False(outcome.Done);
            Assert.Contains("changed since it was shown", outcome.Message, StringComparison.Ordinal);
            Assert.True(Assert.Single(ConversationHost.Read(settings.Directory).Proposals).Open);
        }
        finally
        {
            TempFolder.Remove(data);
        }
    }

    // The approval starts `salon`, here the stand-in, and what reaches the task it starts is what this shows.
    [Trait("Tier", "process")]
    [Theory]
    [InlineData("direct", false)]
    [InlineData("direct", true)]
    [InlineData("", false)]
    [InlineData("", true)]
    public async Task An_approved_task_starts_in_the_workflow_shown_without_the_plans_line(string workflow, bool heldByAFork)
    {
        using var world = new DeskWorld();
        var proposed = await ProposeAsync(world.Home, world.Key, world.Repo, workflow, workflow.Length == 0 ? Steps : "");
        Assert.False(proposed.Refused, proposed.Text);
        var settings = Conversation(world.Home, world.Key, world.Repo);
        var shown = Assert.Single(ConversationHost.Read(settings.Directory).Proposals).Asked;
        var id = shown.Id;
        var node = WorldView.SpecialistNodeId(world.Key, Name);
        if (heldByAFork)
        {
            new ConversationHost(provider: null, TimeProvider.System).Record(settings, new ForkPut { Id = "TST-PR-9", Fork = "Which way?", Options = [], Holds = [id] });
        }

        var outcome = await world.Machine.AnswerAsync(node, id, Widgets.Approve, null);
        Assert.True(outcome.Done, outcome.Message);
        if (heldByAFork)
        {
            Assert.True(Assert.Single(ConversationHost.Read(settings.Directory).Proposals).Waiting);
            await world.Machine.AnswerAsync(node, "TST-PR-9", null, "This way.");
            var released = await world.Machine.AnswerAsync(node, "TST-PR-9", Widgets.Release, null);
            Assert.True(released.Done, released.Message);
            outcome = await world.Machine.AnswerAsync(node, id, Widgets.StartNow, null);
            Assert.True(outcome.Done, outcome.Message);
        }

        var asked = Assert.Single(world.StandIn.Launches, l => l.Arguments[1] == "task");
        var (_, output) = await world.StandIn.RunAsync(asked with { Arguments = [.. asked.Arguments, "--task-id", "done"] }, world.Home, world.Repo.Source);
        Assert.Equal("done", SimulatedLaunch.Driven(output));
        var started = Assert.IsType<TaskStarted>(world.Repo.Events("done")[0]);
        Assert.Equal(("Mend the index.", shown.Workflow), (started.Description.Trim(), started.WorkflowId));
        if (workflow.Length == 0)
        {
            var saved = world.Repo.Source.ArchiveAt(world.Repo.Root).Workflow("done");
            Assert.Equal(SalonJson.Serialize(shown.Assembled!), SalonJson.Serialize(saved));
            Assert.Equal(["implement", "check", "review", "approve"], saved.Steps.Select(s => s.Id));
            Assert.Equal(Rights.WebRead, Assert.Single(saved.FindStep("implement")!.Rights!).Name);
        }
    }
}
