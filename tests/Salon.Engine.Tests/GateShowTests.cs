using Salon.Cli;
using Salon.Core;
using Salon.Engine;
using Salon.Host;
using Salon.Providers.Fake;
using static Salon.Engine.Tests.SimulatedTestRepo;

namespace Salon.Engine.Tests;

public sealed class GateShowTests : IDisposable
{
    private const string Key = "atlas";
    private const string Document = "docs/salon/plans/TST-PL-1-a-plan.md";
    private const string Plan = "# A plan\n\n- [ ] [[a]] One.\n- [ ] [[b]] {after a; gate} Land.\n- [ ] [[c]] {after b} Three.\n- [ ] [[d]] {after c; gate} End.\n";

    private static readonly Address One = new("TST", "PL", 1);
    private static readonly DateTimeOffset Noon = new(2026, 12, 14, 12, 0, 0, TimeSpan.Zero);

    private readonly TempFolder _data = new();
    private readonly TempFolder _sessions = new();

    public void Dispose()
    {
        _data.Dispose();
        _sessions.Dispose();
    }

    /// <summary>A plan whose gate has passed its checks and is held for its owner, who has been told.</summary>
    private async Task<SimulatedTestRepo> Held()
    {
        var repo = new SimulatedTestRepo();
        repo.ConfigureUserName("test");
        repo.Write(Document, Plan);
        repo.CommitPath(Document, "A plan");
        PlanApprovals.Approve(repo.Root, repo.Source, One, 1000, ["src/**", "tests/**"], TimeProvider.System);
        await repo.DriverWithChecks(new FakeProvider(Script(Passing)))
            .StartAsync(Templates.Load("direct"), new TaskOptions { TaskId = "t", Steps = ["TST-PL-1a"] });
        var scheduler = new PlanScheduler(repo.Root, repo.Source) { Commands = new SimulatedChecks(), HoldsGates = true };
        scheduler.Next(Noon);
        Assert.Null(await scheduler.CheckAsync(One));
        News(repo).ShowGates();
        Assert.NotNull(Log(repo).State().HeldGate);
        return repo;
    }

    private static PlanLog Log(SimulatedTestRepo repo) => new(repo.Root, One);

    private OwnerNews News(SimulatedTestRepo repo) => new(_data.Path, Key, repo.Root, repo.Source);

    private async Task Turn(SimulatedTestRepo repo, params FakeReply[] replies)
    {
        var room = new OwnerRoom(_data.Path, Key, repo.Root, One, "model-a", sourceControl: repo.Source);
        await room.RunTurnAsync(new ConversationHost(new FakeProvider(new FakeScript { Sessions = _sessions.Path, Replies = [.. replies] })));
        News(repo).ShowGates();
    }

    private static FakeReply Adds(string findings, string choices) =>
        new() { ToolCalls = [new FakeToolCall { Tool = Owner.ShowAtGate, Select = ["", findings, choices] }] };

    private static string Choice(string waits) =>
        $$"""[{"question":"Keep it?","options":[{"label":"Yes","leadsTo":"kept","costToUndo":"small"},{"label":"No","leadsTo":"gone","costToUndo":"small"}],"waits":["{{waits}}"]}]""";

    private static string Show(SimulatedTestRepo repo)
    {
        var output = new StringWriter();
        Assert.Equal(Program.Ok, PlanCheck.Show(repo.Root, "TST-PL-1", output, repo.Source));
        return output.ToString();
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task A_held_gate_is_shown_only_once_the_owners_turn_has_ended_well_or_not(bool succeeds)
    {
        using var repo = await Held();
        Assert.DoesNotContain("A landing waits at gate b", Show(repo));

        await Turn(repo, new FakeReply { Succeeded = succeeds });

        Assert.Contains("A landing waits at gate b", Show(repo));
    }

    [Fact]
    public async Task A_refused_choice_adds_nothing()
    {
        using var repo = await Held();

        await Turn(repo, Adds("", Choice("a")));

        Assert.Empty(Log(repo).State().Added);
        Assert.DoesNotContain("Keep it?", Show(repo));
    }

    [Fact]
    public async Task An_added_choice_holds_its_step_and_is_in_the_plans_document_once_the_landing_is_merged()
    {
        using var repo = await Held();

        await Turn(repo, Adds("The log is noisy.", Choice("c")));

        var shown = Show(repo);
        Assert.Contains("The owner found: The log is noisy.", shown);
        Assert.Contains("Keep it?", shown);
        Assert.Contains("Holds: TST-PL-1c", shown);
        var choice = Assert.Single(Assert.Single(Log(repo).State().Added).Choices).Letter;

        var output = new StringWriter();
        Assert.Equal(Program.Ok, PlanCheck.Answer(repo.Root, $"TST-PL-1{choice}", ["a"], output, repo.Source));
        Assert.Equal(Program.Ok, PlanCheck.Decide(repo.Root, "TST-PL-1", output, repo.Source));

        var repository = repo.Source.Open(repo.Root, new("test", "test@localhost"));
        var document = Plans.Read(One, repository.ReadFileAt(repository.ResolveBranch(Log(repo).State().Into!), Document)!);
        Assert.Equal("Keep it?", document.Find(choice)!.Text);
        Assert.Contains(document.Find("c")!.After, after => after.ToString()!.Contains(choice, StringComparison.Ordinal));
    }

    [Fact]
    public async Task A_gate_held_while_the_repositorys_branch_moves_is_shown_for_the_commit_that_passed()
    {
        using var repo = await Held();
        var passed = Log(repo).State().HeldGate!.Commit;
        repo.Write("more.txt", "more");
        repo.CommitPath("more.txt", "More");

        new PlanScheduler(repo.Root, repo.Source) { Commands = new SimulatedChecks(), HoldsGates = true }.Next(Noon);
        await Turn(repo, new FakeReply());

        Assert.Equal(passed, Log(repo).State().Landing?.Commit);
    }
}
