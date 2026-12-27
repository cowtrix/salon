using Salon.Cli;
using Salon.Core;
using Salon.Engine;
using Salon.Engine.Tests;
using Salon.SourceControl;
using Salon.UI;

namespace Salon.Host.Tests;

/// <summary>The turn a server owes the Desk on a Specialist's gap: asked for though plans cannot be read, and not without end.</summary>
public sealed class DeskTurnOwedTests : IDisposable
{
    private const string Specialist = "migration";
    private const string Document = "docs/salon/plans/TST-PL-1-a-plan.md";
    private static readonly DateTimeOffset Noon = new(2026, 12, 4, 12, 0, 0, TimeSpan.Zero);

    private readonly DataFolder _data = new();
    private readonly SimulatedTestRepo _repo = new();
    private readonly ListedRepository _listed;
    private readonly Asked _commands = new();

    public DeskTurnOwedTests()
    {
        _repo.ConfigureUserName("test");
        _listed = new RepositoryList(_data.Path, _repo.Source).Add(_repo.Root);
        var gap = new ConversationSettings(SpecialistRoom.Folder(_data.Path, _listed.Key, Specialist), _repo.Root, "", "");
        TestEngine.Conversations().Record(gap, new PassedUp { Key = "gap:1", Line = "Is the docs workflow mine?" });
    }

    public void Dispose()
    {
        _repo.Dispose();
        _data.Dispose();
    }

    private ConversationState Desk => ConversationHost.Read(DeskRoom.Folder(_data.Path, _listed.Key));

    private IReadOnlyList<FailedTry> Refusals => Desk.FailedTries;

    private int DeskAsked => _commands.Made.Count(made => made == "desk");

    private PlanRunner Server(TimeProvider time, ISourceControl? schedulers = null, Action<PlanScheduler>? scheduling = null) => new(
        new FixedRepositories(_listed),
        _commands,
        TestEngine.Of<PlanSchedulerFactory>(schedulers ?? _repo.Source),
        TestEngine.Of<RetryWaitsFactory>(_repo.Source),
        TestEngine.Of<LimitResetsFactory>(_repo.Source),
        TestEngine.Of<StalledTasksFactory>(_repo.Source),
        TestEngine.Of<SpendingLimitFactory>(_repo.Source),
        TestEngine.Of<PauseChecksFactory>(_repo.Source),
        time,
        resources: null,
        _data.Path,
        owners: listed => TestEngine.OwnerNews(_data.Path, listed.Key, listed.Path, _repo.Source, time))
    {
        Gone = _ => true,
        Scheduling = scheduling ?? (scheduler => scheduler.AnswerChecks()),
    };

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async System.Threading.Tasks.Task A_gap_gets_a_turn_asked_for_in_a_repository_whose_plans_cannot_be_read(bool theSchedulerAlone)
    {
        _repo.Write(Document, "# A plan\n\n- [ ] [[a]] One.\n- [ ] [[b]] {after a; gate} Land.\n");
        _repo.CommitPath(Document, "A plan");
        PlanApprovals.Approve(_repo.Root, _repo.Source, new Address("TST", "PL", 1), 1000, ["src/**"], TimeProvider.System);
        // What the rounds read a plan's branch through: the scheduler's next steps, and the plans whose news is passed up.
        var unreadable = new Standing(_repo.Source, (method, _, real) => method.Name == nameof(IRepository.ResolveBranch)
            ? throw new InvalidOperationException("The plan's branch cannot be read.")
            : real());
        var server = theSchedulerAlone
            ? Server(TimeProvider.System, scheduling: scheduler => scheduler.Paused = _ => throw new InvalidOperationException("The plans cannot be read."))
            : Server(TimeProvider.System, unreadable);

        await server.RunOnceAsync();

        Assert.Contains(Escalations.GapDeskKey(Specialist, "gap:1"), Desk.Told.Keys);
        Assert.Equal(1, DeskAsked);
        Assert.DoesNotContain(_commands.Made, made => made == "start");
    }

    [Fact]
    public async System.Threading.Tasks.Task A_desk_turn_asked_for_and_never_given_is_recorded_as_refused_after_a_minute_and_asked_for_twice_at_most()
    {
        var clock = new SetTime(Noon);
        var server = Server(clock);
        await server.RunOnceAsync();
        Assert.Equal(1, DeskAsked);

        clock.Now += TimeSpan.FromSeconds(59);
        await server.RunOnceAsync();
        Assert.Empty(Refusals);

        clock.Now += TimeSpan.FromSeconds(1);
        // A turn that is slow still holds the conversation.
        using (TaskLock.Take(DeskRoom.Folder(_data.Path, _listed.Key), "conversation"))
        {
            await server.RunOnceAsync();
        }

        Assert.Empty(Refusals);
        await server.RunOnceAsync();
        Assert.Equal("The Desk was asked for a turn and gave none.", Assert.Single(Refusals).Problem);

        for (var look = 0; look < 4; look++)
        {
            await server.RunOnceAsync();
            clock.Now += TimeSpan.FromMinutes(1);
        }

        Assert.Equal(2, DeskAsked);
        Assert.Equal(2, Refusals.Count);
    }

    /// <summary>Says every command was done, and does none.</summary>
    private sealed class Asked : IPlanCommands
    {
        public List<string> Made { get; } = [];

        private System.Threading.Tasks.Task<CommandOutcome> Make(string what)
        {
            Made.Add(what);
            return System.Threading.Tasks.Task.FromResult(new CommandOutcome(true, ""));
        }

        public System.Threading.Tasks.Task<CommandOutcome> StartStepAsync(string repository, StepToStart step) => Make("start");

        public System.Threading.Tasks.Task<CommandOutcome> DeskTurnAsync(string repository) => Make("desk");

        public System.Threading.Tasks.Task<CommandOutcome> OwnerTurnAsync(string repository, Address plan) => Make("owner");

        public System.Threading.Tasks.Task<CommandOutcome> SpecialistTurnAsync(string repository, string name) => Make("specialist");
    }
}
