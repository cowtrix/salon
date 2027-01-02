using Salon.Cli;
using Salon.Core;
using Salon.Engine;
using Salon.Engine.Tests;
using Salon.SourceControl;
using Salon.SourceControl.Simulated;
using Salon.UI;

namespace Salon.Host.Tests;

/// <summary>
/// Approval of a proposal for a named workflow: the rights the task starts with, and a file that changed since it was
/// shown.
/// </summary>
public sealed class ProposalApprovalRightsTests : IDisposable
{
    private const string Name = "mine.json";
    private const string Key = "repo";

    private readonly string _root = TempFolder.Make();

    public void Dispose() => TempFolder.Remove(_root);

    private static Workflow With(params StepRight[] rights)
    {
        var flow = Templates.Load("direct");
        return flow with { Steps = [.. flow.Steps.Select(s => s.Id == "implement" && rights.Length > 0 ? s with { Rights = rights } : s)] };
    }

    private static StepRight Web(string host) => new() { Name = Rights.WebRead, Hosts = [host] };

    private void Save(Workflow flow)
    {
        var folder = Directory.CreateDirectory(Path.Combine(_root, "docs", "salon", "workflows")).FullName;
        File.WriteAllText(Path.Combine(folder, Name), SalonJson.Serialize(flow));
    }

    private TaskLauncher Launcher() => new(_root, "no-such-salon", []);

    private static readonly StepRight Search = new() { Name = Rights.Search };

    private static Dictionary<string, IReadOnlyList<StepRight>> Added(params StepRight[] rights) => new() { ["implement"] = rights };

    // The approval here starts the stand-in; every command is run inside the test.
    [Trait("Tier", "process")]
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task A_task_starts_with_the_right_the_Desk_added_to_a_named_workflow(bool waited)
    {
        using var world = new DeskWorld();
        var config = ConfigLoader.Load(world.Repo.Root) with { Rights = new RightsConfig { Search = new SearchConfig { Provider = "tavily" } } };
        world.Repo.WriteConfig(config);
        var after = "";
        if (waited)
        {
            var (_, output) = await world.RunAsync("task", "direct", "--provider", "fake", "--script", world.Script, "--task-id", "other", "--wait");
            after = Driver.ReadTaskInfo(world.Repo.Root, "other", world.Repo.Source).Address?.ToString() ?? throw new Xunit.Sdk.XunitException(output);
        }

        var desk = TestEngine.DeskRoom(world.Home, world.Key, world.Repo.Root, ["direct"], "model-a", world.Repo.Source, config);
        var proposed = await desk.Tools(TestEngine.Conversations()).CallAsync(Desk.ProposeTask,
            [new ProposalArguments { Name = "Fix it", Description = "Do the thing", Workflow = "direct", Budget = "0", Writes = "src/fix.cs", After = after, Rights = """{"implement":[{"name":"search"}]}""" }.ToJson()], CancellationToken.None);
        Assert.False(proposed.Refused, proposed.Text);
        var id = Assert.Single(world.State.Proposals).Asked.Id;

        var outcome = await world.Machine.AnswerAsync(world.NodeId, id, Widgets.Approve, null);
        if (waited)
        {
            Assert.True(outcome.Done, outcome.Message);
            outcome = await world.Machine.AnswerAsync(world.NodeId, id, Widgets.StartNow, null);
        }

        Assert.True(outcome.Done, outcome.Message);
        var task = await world.DoAsAskedAsync("done");
        var started = new TaskArchive(world.Repo.Root, world.Repo.Source).Workflow(task);
        Assert.Equal(Rights.Search, Assert.Single(started.FindStep("implement")!.Rights!).Name);
    }

    [Fact]
    public void An_added_right_is_added_to_the_rights_the_file_has_now()
    {
        Save(With(Web("docs.example.com")));

        var (now, refusal) = Launcher().AsShown(Name, With(Web("docs.example.com"), Search), Added(Search));

        Assert.Null(refusal);
        Assert.Equal([Rights.WebRead, Rights.Search], now!.FindStep("implement")!.Rights!.Select(r => r.Name));
    }

    [Fact]
    public void An_added_right_whose_step_the_file_has_lost_is_refused()
    {
        var flow = With();
        Save(flow with { Steps = [.. flow.Steps.Select(s => s.Id == "implement" ? s with { Id = "write" } : s)] });

        Assert.Contains("changed since it was shown", Launcher().AsShown(Name, With(Search), Added(Search)).Refusal);
    }

    [Fact]
    public async Task A_changed_weight_on_a_model_chosen_by_the_Desk_needs_a_new_proposal()
    {
        Save(With());
        var workflow = With() with { StepModels = new Dictionary<string, string> { ["implement"] = "cheap" } };
        var shown = ModelSelection.Bind(workflow, SimulatedTestRepo.DefaultConfig, out _);
        var config = SimulatedTestRepo.DefaultConfig with { Weights = new Dictionary<string, double> { ["cheap"] = 4 } };
        File.WriteAllText(Path.Combine(_root, SalonConfig.RelativePath), SalonJson.Serialize(config));

        var (now, refusal) = Launcher().AsShown(Name, shown, added: null);
        Assert.Null(refusal);
        var result = await Launcher().StartAsync("Fix it", Name, null, Desk.Dispatcher, now);

        Assert.False(result.Done);
        Assert.Contains("implement", result.Message);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("docs.example.com")]
    public async Task Approval_is_refused_where_the_workflow_carries_rights_the_proposal_did_not_show(string? shownHost)
    {
        Save(With(Web("other.example.com")));

        await AssertApprovalRefusedAsync(shownHost is null ? null : With(Web(shownHost)), added: null);
    }

    [Fact]
    public async Task Approval_is_refused_where_the_file_has_come_to_grant_the_right_the_Desk_added()
    {
        Save(With(Search));

        await AssertApprovalRefusedAsync(With(Search), Added(Search));
    }

    private async Task AssertApprovalRefusedAsync(Workflow? shown, IReadOnlyDictionary<string, IReadOnlyList<StepRight>>? added)
    {
        using var source = SimulatedSourceControl.Create(_root, new Dictionary<string, string> { ["README.md"] = "readme\n" }, new Signature("test", "test@localhost"));
        var data = Path.Combine(_root, "data");
        var settings = new ConversationSettings(DeskRoom.Folder(data, Key), _root, "", "");
        new ConversationHost(provider: null, TimeProvider.System).Record(settings, new TaskProposed
        {
            Id = "P1",
            Name = "Fix it",
            Description = "Do the thing",
            Workflow = Name,
            Named = shown,
            AddedRights = added,
        });
        var commands = new MachineCommands(new FixedRepositories(new ListedRepository(Key, _root)), null, source, TestEngine.Of<OwnerRoomFactory>(source), TestEngine.Of<DeskRoomFactory>(source), TestEngine.Of<SpecialistRoomFactory>(source), TestEngine.Of<SpendingLimitFactory>(source), "no-such-salon", [], archive: null, dataFolder: data, new PauseFile(data), TimeProvider.System);

        var outcome = await commands.AnswerAsync(WorldView.DeskNodeId(Key), "P1", "approve", null);

        Assert.False(outcome.Done);
        Assert.Contains("changed since it was shown", outcome.Message);
        Assert.True(Assert.Single(ConversationHost.Read(settings.Directory).Proposals).Open);
    }

    [Fact]
    public void The_workflow_to_be_started_is_the_one_compared_where_its_rights_are_those_shown()
    {
        Save(With(Web("docs.example.com")));

        var (now, refusal) = Launcher().AsShown(Name, With(Web("docs.example.com")), added: null);

        Assert.Null(refusal);
        Assert.Equal("docs.example.com", Assert.Single(now!.Steps.Single(s => s.Id == "implement").Rights!).Hosts!.Single());
    }

    [Fact]
    public void A_workflow_that_lost_a_shown_right_or_cannot_be_read_is_refused()
    {
        Save(With());
        Assert.Contains("changed since it was shown", Launcher().AsShown(Name, With(Web("docs.example.com")), added: null).Refusal);
        Assert.Null(Launcher().AsShown(Name, null, added: null).Refusal);

        File.WriteAllText(Path.Combine(_root, "docs", "salon", "workflows", Name), "{ not json");
        Assert.Contains("could not be read", Launcher().AsShown(Name, null, added: null).Refusal);
    }
}
