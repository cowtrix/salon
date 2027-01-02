using Microsoft.Extensions.DependencyInjection;
using Salon.Cli;
using Salon.Core;
using Salon.Engine;
using Salon.Engine.Tests;
using Salon.Providers.Fake;
using Salon.SourceControl;

namespace Salon.Host.Tests;

// The approval here starts the stand-in; every command is run inside the test.
[Trait("Tier", "process")]
public sealed class ReshapedPlanTests : IDisposable
{
    private const string Specialist = "docs";
    private const string Document = "docs/salon/plans/TST-PL-1-a-plan.md";

    private readonly DataFolder _data = new();
    private readonly DataFolder _outside = new();
    private readonly StandIn _standIn = new();
    private readonly SimulatedTestRepo _repo;
    private readonly string _key;

    public ReshapedPlanTests()
    {
        Directory.CreateDirectory(_outside.Path);
        var script = Path.Combine(_outside.Path, "fake-script.json");
        File.WriteAllText(script, (SimulatedTestRepo.Script(SimulatedTestRepo.Passing) with { Sessions = Path.Combine(_outside.Path, "tasks") }).ToJson());
        _repo = new SimulatedTestRepo(SimulatedTestRepo.DefaultConfig with
        {
            Provider = "fake",
            ProviderOptions = new Dictionary<string, string> { ["script"] = script },
            Scopes = new Dictionary<string, ScopeConfig> { ["given"] = new() { Paths = ["src/**"] } },
        });
        _repo.ConfigureUserName("test");
        _repo.Write($"docs/salon/specialists/{Specialist}.json", $$"""
            { "name": "{{Specialist}}", "parent": "desk", "goal": "Document.", "progress": "Covered.", "territory": "given",
              "workflows": ["direct"], "cap": 100 }
            """);
        _repo.Write(Document, $"# A plan\n\nSpecialist: {Specialist}\n\n- [ ] [[a]] One.\n- [ ] [[b]] {{after a; gate}} Land.\n");
        _repo.Commit("A plan");
        _key = new RepositoryList(_data.Path, _repo.Source).Add(_repo.Root).Key;
        var activations = new SpecialistActivations(_data.Path);
        Assert.Null(activations.Activate(Source(), Specialist, activations.Look(Source(), Specialist).Difference!).Refusal);
        // Approved without a board, so that the only post the Specialist has to be told is the split's.
        TestEngine.Of<PlanApprovals>(_repo.Source).Approve(Source(), new Address("TST", "PL", 1), 1000, ["src/**", "tests/**"]);
        _standIn.Says("driving asked\n");
    }

    public void Dispose()
    {
        _standIn.Dispose();
        _repo.Dispose();
        _data.Dispose();
        _outside.Dispose();
    }

    private IRepository Source() => _repo.Source.Open(_repo.Root, new("test", "test@localhost"));

    private IReadOnlyList<BoardPost> Posts() => new ProjectBoard(_data.Path, _key, new BoardConfig(), TimeProvider.System).Active();

    /// <summary>The command line's commands, made of what <c>salon</c> itself is made of.</summary>
    private MachineCommands Commands(IServiceProvider salon) => new(
        new RepositoryList(_data.Path, _repo.Source), null, salon.GetRequiredService<ISourceControl>(), salon.GetRequiredService<OwnerRoomFactory>(), salon.GetRequiredService<DeskRoomFactory>(), salon.GetRequiredService<SpecialistRoomFactory>(),
        salon.GetRequiredService<SpendingLimitFactory>(), _standIn.FileName, _standIn.Leading, null, salon.GetRequiredService<Salon.Host.DataFolder>().Path, null, TimeProvider.System);

    [Fact]
    public async Task A_specialist_is_told_of_the_split_of_its_plan_before_it_starts_a_task()
    {
        var proposed = await TestEngine.DeskRoom(_data.Path, _key, _repo.Root, ["direct"], "model-a", _repo.Source)
            .Tools(TestEngine.Conversations())
            .CallAsync(Desk.ProposeTask, [new ProposalArguments { Name = "Split the plan", Description = "Split TST-PL-1 in two.", Workflow = "direct", Budget = "0", Why = "nothing else is near", Writes = "src/fix.cs", Reshapes = "TST-PL-1" }.ToJson()], CancellationToken.None);
        Assert.False(proposed.Refused, proposed.Text);
        var proposal = Assert.Single(ConversationHost.Read(DeskRoom.Folder(_data.Path, _key)).Proposals).Asked;

        await using var salon = Composition.Inside(_repo.Root, _data.Path, TextWriter.Null, TextWriter.Null)
            .AddSingleton<ISourceControl>(_repo.Source)
            .BuildServiceProvider();
        var approved = await Commands(salon).AnswerAsync(WorldView.DeskNodeId(_key), proposal.Id, "approve", null);

        Assert.True(approved.Done, approved.Message);
        var split = Assert.Single(Posts());
        Assert.Equal(BoardAgent.Salon, split.Author);
        Assert.Equal(["TST-PL-1"], split.Plans);
        Assert.Equal(["asked"], split.Tasks);
        Assert.Equal([BoardAgent.Owner("TST-PL-1"), BoardAgent.Specialist(Specialist)], split.Tags);

        var starts = 0;
        var launching = new SpecialistLaunching(
            (_, _) =>
            {
                starts++;
                return Task.FromResult((false, "The test starts no task."));
            },
            (_, _) => Task.FromResult((false, "no")),
            (_, _, _) => Task.FromResult((false, "no")));
        SpecialistRoom Room() => TestEngine.SpecialistRoom(_data.Path, _key, _repo.Root, Specialist, "model-a", _repo.Source, launching);
        string[] start = ["first", "Write the page.", "direct", ""];

        var early = await Room().Tools(TestEngine.Conversations()).CallAsync(SpecialistAgent.StartTask, start, CancellationToken.None);

        Assert.True(early.Refused, early.Text);
        Assert.Contains("being split or rewritten", early.Text, StringComparison.Ordinal);
        Assert.Equal(0, starts);

        var provider = new FakeProvider(new FakeScript
        {
            Sessions = Path.Combine(_outside.Path, "specialist"),
            Replies = [new FakeReply { When = "Carry on", Say = "Starting.", ToolCalls = [new FakeToolCall { Tool = SpecialistAgent.StartTask, Select = [.. start] }] }],
        });
        var host = TestEngine.Conversations(provider);
        host.Say(Room().Settings, ConversationState.Human, "Carry on.");
        Assert.True(await Room().RunTurnAsync(host));

        var told = provider.Turns[^1].Message;
        Assert.Contains("Plan TST-PL-1 is being split or rewritten by task", told, StringComparison.Ordinal);
        Assert.Contains("Tagged for you.", told, StringComparison.Ordinal);
        Assert.Equal(1, starts);

        // The task then lands, through the program as it is composed, and that is posted once.
        var asked = _standIn.Launches[^1];
        var (_, driven) = await _standIn.RunAsync(asked with { Arguments = [.. asked.Arguments, "--task-id", "asked"] }, _data.Path, _repo.Source);
        Assert.Equal("asked", SimulatedLaunch.Driven(driven));
        var (exit, output) = await InProcessSalon.RunAsync(_repo.Root, _data.Path, _repo.Source, "decide", "asked", "approve", "--wait");

        Assert.True(exit == Program.Ok, output);
        Assert.Equal(2, Posts().Count);
        Assert.Contains("has landed", Posts()[1].Text, StringComparison.Ordinal);
        Assert.Equal(split.Tags, Posts()[1].Tags);
    }
}
