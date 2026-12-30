using System.Text.Json;
using Salon.Core;
using Salon.SourceControl;

namespace Salon.Engine;

/// <summary>Why no turn is coming that would give an agent the answer to a fork.</summary>
public enum ForkStall
{
    Paused,

    /// <summary>The Specialist that put the fork is not active.</summary>
    NotActive,

    /// <summary>The turn that was to give the answer failed or was refused.</summary>
    Failed,

    AtLimit,
    BudgetSpent,
}

/// <summary>What the person reads of a fork's hold. Said here alone, so that every page and command says it in the same words.</summary>
public static class ForkHoldWords
{
    /// <summary>Why no turn is coming.</summary>
    public static string Why(ForkStall stall) => stall switch
    {
        ForkStall.Paused => "it is paused",
        ForkStall.NotActive => "the Specialist is not active",
        ForkStall.Failed => "its turn failed",
        ForkStall.AtLimit => "it is at its usage limit",
        ForkStall.BudgetSpent => "its budget is used up",
        _ => "",
    };

    /// <summary>Of an answered fork, that the agent has still to act on the answer, with why no turn is coming where known; nothing of an open one.</summary>
    public static string Still(ForkHold hold) => hold.Fork.Open ? ""
        : $"answered; the agent has still to act on the answer{(hold.Stall is { } stall ? $", and no turn is coming: {Why(stall)}" : "")}";

    /// <summary>A fork's address, followed for an answered one by <see cref="Still"/>.</summary>
    public static string Of(ForkHold hold) => hold.Fork.Open ? hold.Fork.Put.Id : $"{hold.Fork.Put.Id} ({Still(hold)})";

    public static string Of(IReadOnlyList<ForkHold> holds) => string.Join(", ", holds.Select(Of));

    /// <summary>The sentence of a refusal, and of what a command says of a held task.</summary>
    public static string HeldBy(IReadOnlyList<ForkHold> holds) => $"Held by {Of(holds)}.";

    /// <summary>The same words for what a page already read of a hold.</summary>
    public static string HeldBy(IReadOnlyList<ForkWait> holds) =>
        $"Held by {string.Join(", ", holds.Select(hold => hold.Still.Length == 0 ? hold.Fork : $"{hold.Fork} ({hold.Still})"))}.";

    /// <param name="repository">The key the pages' nodes are under.</param>
    public static IReadOnlyList<ForkWait> Waits(string repository, IReadOnlyList<ForkHold> holds) => [.. holds.Select(hold => new ForkWait(
        hold.Fork.Put.Id,
        hold.Specialist is { } specialist ? WorldView.SpecialistNodeId(repository, specialist) : WorldView.DeskNodeId(repository),
        Still(hold)))];
}

/// <summary>A fork that holds work.</summary>
/// <param name="Specialist">The Specialist that put it; null for the Desk.</param>
/// <param name="Fork">Once answered, it waits for the agent to act on the answer.</param>
public sealed record ForkHold(string? Specialist, Fork Fork)
{
    /// <summary>Set on an answered fork alone, and there only where the reason is known.</summary>
    public ForkStall? Stall { get; init; }

    /// <summary>
    /// Of an answered fork, that its turn failed or was refused, or that its Specialist is not active: no turn comes
    /// without the person, so the fork waits on them. A pause, the usage limit and the budget do not make it so.
    /// </summary>
    public bool Stuck { get; init; }
}

/// <summary>
/// What one reading of the conversations says is held. Where they cannot be read, everything is, and so is a task
/// whose log cannot be read.
/// </summary>
public sealed class ForkLook(Func<string, IReadOnlyList<ForkHold>?> read, Func<bool> conversationsRead)
{
    public bool Holds(string address) => read(address) is not { Count: 0 };

    /// <summary>The forks that hold an address; none where what holds it cannot be read.</summary>
    public IReadOnlyList<ForkHold> On(string address) => read(address) ?? [];

    /// <summary>Whether the conversations could be read, without which nothing is known of any work.</summary>
    public bool ConversationsRead => conversationsRead();
}

/// <summary>
/// The forks of one checkout's Desk and Specialists that hold work. A fork holds while it is open and, once answered,
/// until a turn that was given the answer has ended well. One that was withdrawn or released holds nothing.
/// </summary>
public sealed class ForkHolds(
    string dataFolder, string repository, string repositoryRoot, TaskArchiveFactory archives, PauseChecksFactory pauses,
    SpendingLimitFactory spending, ISourceControl sourceControl, TimeProvider time, HeardConversations heard)
{
    /// <summary>What the record of an answer said a second time is kept under, before the fork's id.</summary>
    internal static string SaidAgain(string fork) => $"{Escalations.HeldKeys}{fork}";

    /// <summary>The number of the line that tells an answered fork's agent the answer.</summary>
    internal static long AnswerLine(ConversationState conversation, Fork fork) =>
        conversation.Told.TryGetValue(SaidAgain(fork.Put.Id), out var again) ? again : fork.Answer!.Seq + 1;

    /// <summary>
    /// The forks that hold what an address names: a task, plan, plan step or proposal. A plan covers its steps and
    /// their tasks, and a proposal the task started from it.
    /// </summary>
    public IReadOnlyList<ForkHold> On(string address)
    {
        if (Addresses.ParseAfter(address) is not { } asked)
        {
            return [];
        }

        if (asked.Thing.Kind == Addresses.Task && archives.For(repositoryRoot).TaskIdOf(asked.Thing) is { } taskId)
        {
            return OnTask(taskId);
        }

        return On(Conversations(), address, asked, stalls: true);
    }

    /// <summary>
    /// What is held, from one reading of the conversations, made at the first question: for what asks of many plans,
    /// steps or proposals at once. No task's address is asked of it: <see cref="TaskLook"/> is for tasks.
    /// </summary>
    /// <param name="stalls">Whether to say why no turn is coming, which only what shows a hold needs.</param>
    public ForkLook Look(bool stalls = false)
    {
        var read = Lazily();
        return new ForkLook(address => read.Value is not { } conversations ? null
            : Addresses.ParseAfter(address) is { } asked ? On(conversations, address, asked, stalls) : [],
            () => read.Value is not null);
    }

    /// <summary>Moves whenever something is recorded in one of the conversations, so that a page knows to look again.</summary>
    public string Stamp() => string.Join('|', SpecialistRoom.Folders(dataFolder, repository).Prepend(DeskRoom.Folder(dataFolder, repository)).Select(folder =>
    {
        var log = new FileInfo(Path.Combine(folder, ConversationHost.LogFile));
        return log.Exists ? $"{log.Length}:{log.LastWriteTimeUtc.Ticks}" : "";
    }));

    /// <summary>Of every fork that holds anything, whether it is still open: the same while no hold has changed.</summary>
    public string Standing() => string.Join(',', Conversations().SelectMany(one => one.Scoped.Forks
        .Where(fork => StillHolds(one, fork))
        .Select(fork => $"{one.Specialist}/{fork.Put.Id}:{fork.Open}")));

    /// <summary>The answered forks that still hold work; none where the conversations cannot be read.</summary>
    public IReadOnlyList<ForkHold> Answered() => Lazily().Value is not { } conversations ? []
        : [.. from conversation in conversations
              from fork in conversation.Scoped.Forks
              where !fork.Open && StillHolds(conversation, fork)
              select Held(conversation, fork, stalls: true)];

    private List<ForkHold> On(List<Read> conversations, string address, After asked, bool stalls)
    {
        var builds = asked.Thing.Kind != Addresses.Proposal
            ? []
            : conversations.SelectMany(one => one.Scoped.Proposals)
                .Where(p => Addresses.Parse(p.Asked.Id) == asked.Thing)
                .SelectMany(p => p.Asked.Builds ?? []);
        return Holding(conversations, [address, .. builds], stalls);
    }

    /// <summary>The forks that hold a task, by its address, its plan and steps, and the proposal it was started from.</summary>
    public IReadOnlyList<ForkHold> OnTask(string taskId) => StoppingTask(taskId, stalls: true);

    /// <summary><see cref="OnTask(string)"/> for what would go on: what cannot be read is refused, never taken to hold nothing.</summary>
    /// <param name="stalls">Whether to say why no turn is coming, which only what shows a hold needs.</param>
    /// <exception cref="SalonSetupException">The conversations or the task's log cannot be read.</exception>
    public IReadOnlyList<ForkHold> StoppingTask(string taskId, bool stalls = false) => Refusing(taskId,
        conversations => OnTask(conversations, taskId, stalls) ?? throw Unread(taskId, "its log cannot be read."));

    /// <summary>
    /// As <see cref="StoppingTask(string, bool)"/>, for the process that drives the task and so has its state: its
    /// log is not read again at each question.
    /// </summary>
    internal IReadOnlyList<ForkHold> StoppingTask(string taskId, TaskState state, bool stalls) =>
        Refusing(taskId, conversations => OnTask(conversations, taskId, state, stalls));

    private List<ForkHold> Refusing(string taskId, Func<List<Read>, List<ForkHold>> ask)
    {
        try
        {
            return ask(Conversations());
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or JsonException)
        {
            throw Unread(taskId, e.Message);
        }
    }

    private static SalonSetupException Unread(string taskId, string why) =>
        new(SetupError.NothingToActOn, $"Whether a fork holds task {taskId} cannot be read: {why}");

    /// <summary><see cref="Look"/> for tasks, asked by their ids.</summary>
    public ForkLook TaskLook(bool stalls = false)
    {
        var read = Lazily();
        return new ForkLook(taskId => read.Value is { } conversations ? OnTask(conversations, taskId, stalls) : null,
            () => read.Value is not null);
    }

    // Kept, so that a later question reads of each log only what was added to it. It is not safe for two threads.
    private TaskStates? _tasks;
    private readonly Lock _reading = new();

    private TaskStates Tasks => _tasks ??= new TaskStates(repositoryRoot, archives);

    private TaskState? StateOf(string taskId)
    {
        lock (_reading)
        {
            return Tasks.Read(taskId);
        }
    }

    /// <summary>
    /// The tasks that forks alone paused and that none holds now, which may go on by themselves. The conversations
    /// are read only where there is such a task, and none is one where they cannot be read.
    /// </summary>
    public IReadOnlyList<string> Released()
    {
        IReadOnlyList<string> ids;
        lock (_reading)
        {
            ids = Tasks.Archive.TaskIds();
        }

        var paused = ids
            .Where(id => StateOf(id) is { Outcome: TaskOutcome.Paused, PausedForForks: true, Finished: false, GivenUp: false } task
                && (task.Plan is not { } plan || StalledTasks.PlanWaitsFor(repositoryRoot, plan, id)))
            .ToList();
        if (paused.Count == 0)
        {
            return [];
        }

        var look = TaskLook();
        return [.. paused.Where(id => !look.Holds(id))];
    }

    /// <returns>Null where the task's log cannot be read: its plan and steps are not known, so it is not held by nothing.</returns>
    private List<ForkHold>? OnTask(List<Read> conversations, string taskId, bool stalls) =>
        StateOf(taskId) is { } state ? OnTask(conversations, taskId, state, stalls) : null;

    private List<ForkHold> OnTask(List<Read> conversations, string taskId, TaskState state, bool stalls)
    {
        var proposals = conversations.SelectMany(one => one.Scoped.Proposals)
            .Where(p => p.Decided?.TaskId == taskId)
            .Select(p => p.Asked.Id);
        var address = archives.For(repositoryRoot).AddressOf(taskId)?.ToString();
        return Holding(conversations, [address, state.Plan, .. state.PlanSteps ?? [], .. proposals], stalls);
    }

    private Lazy<List<Read>?> Lazily() => new(() =>
    {
        try
        {
            return Conversations();
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or JsonException)
        {
            return null;
        }
    });

    private sealed record Read(string? Specialist, ConversationState Whole, ConversationState Scoped);

    private List<Read> Conversations()
    {
        var checkout = GateSources.CheckoutOf(repositoryRoot);
        Read Of(string folder, string? specialist)
        {
            var conversation = heard.Read(folder);
            return new Read(specialist, conversation, conversation.ToldTo(checkout));
        }

        return
        [
            Of(DeskRoom.Folder(dataFolder, repository), null),
            .. SpecialistRoom.Folders(dataFolder, repository).Select(folder => Of(folder, Path.GetFileName(folder))),
        ];
    }

    /// <param name="names">Everything the work asked of goes by.</param>
    private List<ForkHold> Holding(List<Read> conversations, IReadOnlyList<string?> names, bool stalls)
    {
        var work = names.Select(Addresses.ParseAfter).OfType<After>().ToList();
        bool Covers(string held) => Addresses.ParseAfter(held) is { } hold && work.Any(one =>
            one.Thing == hold.Thing
            && (hold.Letter is null
                || (one.Letter is { } letter && PlanChange.Holds([], [hold.Letter], StepLetters.StepOf(letter) ?? letter))));

        return [.. from conversation in conversations
                   from fork in conversation.Scoped.Forks
                   where StillHolds(conversation, fork) && fork.Put.Holds.Any(Covers)
                   select Held(conversation, fork, stalls)];
    }

    private static bool StillHolds(Read read, Fork fork) =>
        !fork.Withdrawn && !fork.Released && fork.Put.Holds.Count > 0 && (fork.Open || !Given(read.Whole, fork));

    private ForkHold Held(Read read, Fork fork, bool stalls)
    {
        if (fork.Open || !stalls)
        {
            return new ForkHold(read.Specialist, fork);
        }

        var (stall, stuck) = Stall(read, fork);
        return new ForkHold(read.Specialist, fork) { Stall = stall, Stuck = stuck };
    }

    /// <summary>Whether a turn that was given an answered fork's answer has ended well.</summary>
    internal static bool Given(ConversationState conversation, Fork fork)
    {
        var line = AnswerLine(conversation, fork);
        return line <= conversation.AnsweredUpTo && !conversation.Untold.Contains(line);
    }

    /// <returns>The reason to say, and whether the fork waits on the person, which a pause does not hide.</returns>
    private (ForkStall? Stall, bool Stuck) Stall(Read read, Fork fork)
    {
        var (specialist, conversation) = (read.Specialist, read.Whole);

        // The server gives a Desk the turn for a newer answer whatever failed before it. A Specialist it gives none
        // while anything that failed is pending.
        ForkStall? stuck = specialist is not null
            && Known(() => new SpecialistActivations(dataFolder).Look(SourceRepositories.Open(sourceControl, repositoryRoot), specialist)) is { Active: false }
                ? ForkStall.NotActive
                : (specialist is null ? AnswerLine(conversation, fork) <= conversation.FailedUpTo : SpecialistTurns.Stopped(conversation))
                    ? ForkStall.Failed
                    : null;

        var subject = specialist is null ? PauseSubject.Desk : PauseSubject.Specialist(specialist);
        if (Known(() => pauses.For(dataFolder, repositoryRoot).On(subject)) is not null)
        {
            return (ForkStall.Paused, stuck is not null);
        }

        if (stuck is not null)
        {
            return (stuck, true);
        }

        if (conversation.HeldAtLimit(time.GetUtcNow()))
        {
            return (ForkStall.AtLimit, false);
        }

        var spent = Known(() => spending.Listed(dataFolder, repository, repositoryRoot).Refusal(ConfigLoader.Load(repositoryRoot), specialist));
        return (spent is null ? null : ForkStall.BudgetSpent, false);
    }

    /// <summary>A reason that cannot be read is not known.</summary>
    private static T? Known<T>(Func<T?> read)
        where T : class
    {
        try
        {
            return read();
        }
        catch (Exception e) when (e is SalonSetupException or CatalogueException or SourceControlException or IOException or UnauthorizedAccessException or JsonException or ArgumentException)
        {
            return null;
        }
    }
}
