using Salon.Cli;
using Salon.Core;
using Salon.Engine;
using Salon.Engine.Tests;
using Salon.SourceControl;
using Salon.SourceControl.Simulated;
using Salon.UI;

namespace Salon.Host.Tests;

/// <summary>Approval of a proposal for a named workflow whose file changed since it was shown. Nothing is started.</summary>
public sealed class ProposalApprovalRightsTests : IDisposable
{
    private const string Name = "mine.json";
    private const string Key = "repo";

    private readonly string _root = Directory.CreateTempSubdirectory("salon-approval-").FullName;

    public void Dispose() => Directory.Delete(_root, recursive: true);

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

    [Fact]
    public async Task A_changed_weight_on_a_model_chosen_by_the_Desk_needs_a_new_proposal()
    {
        Save(With());
        var workflow = With() with { StepModels = new Dictionary<string, string> { ["implement"] = "cheap" } };
        var shown = ModelSelection.Bind(workflow, SimulatedTestRepo.DefaultConfig, out _);
        var config = SimulatedTestRepo.DefaultConfig with { Weights = new Dictionary<string, double> { ["cheap"] = 4 } };
        File.WriteAllText(Path.Combine(_root, SalonConfig.RelativePath), SalonJson.Serialize(config));

        var (now, refusal) = Launcher().AsShown(Name, shown);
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
        using var source = SimulatedSourceControl.Create(_root, new Dictionary<string, string> { ["README.md"] = "readme\n" }, new Signature("test", "test@localhost"));
        Save(With(Web("other.example.com")));
        var data = Path.Combine(_root, "data");
        var settings = new ConversationSettings(DeskRoom.Folder(data, Key), _root, "", "");
        new ConversationHost(provider: null, TimeProvider.System).Record(settings, new TaskProposed
        {
            Id = "P1",
            Name = "Fix it",
            Description = "Do the thing",
            Workflow = Name,
            Named = shownHost is null ? null : With(Web(shownHost)),
        });
        var commands = new MachineCommands(new FixedRepositories(new ListedRepository(Key, _root)), null, source, TestEngine.Of<OwnerRoomFactory>(source), TestEngine.Of<SpendingLimitFactory>(source), "no-such-salon", [], archive: null, dataFolder: data, new PauseFile(data), TimeProvider.System);

        var outcome = await commands.AnswerAsync(WorldView.DeskNodeId(Key), "P1", "approve", null);

        Assert.False(outcome.Done);
        Assert.Contains("changed since it was shown", outcome.Message);
        Assert.True(Assert.Single(ConversationHost.Read(settings.Directory).Proposals).Open);
    }

    [Fact]
    public void The_workflow_to_be_started_is_the_one_compared_where_its_rights_are_those_shown()
    {
        Save(With(Web("docs.example.com")));

        var (now, refusal) = Launcher().AsShown(Name, With(Web("docs.example.com")));

        Assert.Null(refusal);
        Assert.Equal("docs.example.com", Assert.Single(now!.Steps.Single(s => s.Id == "implement").Rights!).Hosts!.Single());
    }

    [Fact]
    public void A_workflow_that_lost_a_shown_right_or_cannot_be_read_is_refused()
    {
        Save(With());
        Assert.Contains("changed since it was shown", Launcher().AsShown(Name, With(Web("docs.example.com"))).Refusal);
        Assert.Null(Launcher().AsShown(Name, null).Refusal);

        File.WriteAllText(Path.Combine(_root, "docs", "salon", "workflows", Name), "{ not json");
        Assert.Contains("could not be read", Launcher().AsShown(Name, null).Refusal);
    }
}
