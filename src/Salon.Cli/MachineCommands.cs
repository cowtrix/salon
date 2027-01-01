using Salon.Core;
using Salon.Engine;
using Salon.Host;
using Salon.SourceControl;
using Salon.UI;

namespace Salon.Cli;

/// <summary>
/// Carries out a page's commands for whichever listed repository it names. A task is started and decided by a
/// <see cref="TaskLauncher"/> for that repository. Without a <paramref name="list"/> the repositories cannot be
/// changed, and without an <paramref name="archive"/> no task can be archived. Without a
/// <paramref name="dataFolder"/>, where Desks, plans' owners and Specialists keep their conversations, none can be talked to.
/// </summary>
internal sealed class MachineCommands(IRepositorySource source, RepositoryList? list, ISourceControl sourceControl, OwnerRoomFactory ownerRooms, DeskRoomFactory deskRooms, SpecialistRoomFactory specialistRooms, SpendingLimitFactory spending, string fileName, IReadOnlyList<string> leading, ArchivedTasks? archive, string? dataFolder, IPauses? pauses, TimeProvider time) : ITaskCommands, IPlanCommands, IPlanTaskEnding
{
    /// <summary>What is paused on this machine; null without a data folder.</summary>
    internal IPauses? Pauses { get; } = pauses;

    private readonly ProposalWaitsFactory _waits = ProposalWaitsFactory.Of(sourceControl, time);

    private readonly ForkHoldsFactory _forks = ForkHoldsFactory.Of(sourceControl, time);

    /// <summary>What a proposal waits on because of forks; null where none holds it.</summary>
    private string? HeldByFork(string repository, string root, string proposalId)
    {
        var look = _forks.For(dataFolder!, repository, root).Look(stalls: true);
        if (!look.Holds(proposalId))
        {
            return null;
        }

        return look.On(proposalId) is { Count: > 0 } holds ? ForkHoldWords.Of(holds) : "any fork in conversations that cannot be read";
    }

    /// <summary>The conversation that put a proposal, a Specialist's or else the Desk's.</summary>
    private (ConversationSettings Settings, string? Specialist) PutBy(ConversationSettings desk, string repository, string proposalId)
    {
        bool Has(string folder) => ConversationHost.Read(folder).Proposals.Any(p => p.Asked.Id == proposalId);
        return !Has(desk.Directory) && SpecialistRoom.Folders(dataFolder!, repository).FirstOrDefault(Has) is { } folder
            ? (new ConversationSettings(folder, desk.WorkingDirectory, "", ""), Path.GetFileName(folder))
            : (desk, null);
    }

    public IReadOnlyList<string> Workflows(string repository) =>
        Launcher(repository, out _) is { } launcher ? launcher.Workflows : [];

    public Task<CommandOutcome> StartAsync(string repository, string description, string workflow, long? budget) =>
        Launcher(repository, out var why) is { } launcher
            ? launcher.StartAsync(description, workflow, budget)
            : Task.FromResult(new CommandOutcome(false, why));

    public Task<CommandOutcome> StartStepAsync(string repository, StepToStart step) =>
        Launcher(repository, out var why) is { } launcher
            ? launcher.StartAsync(step.Description, step.Workflow, null, steps: step.Mend ? null : [step.Step], mend: step.Mend ? step.Plan.ToString() : null)
            : Task.FromResult(new CommandOutcome(false, why));

    public Task<CommandOutcome> RetryTaskAsync(string repository, string taskId, string note) =>
        Launcher(repository, out var why) is { } launcher
            ? launcher.InterveneAsync(taskId, Intervention.Retry, note, 0)
            : Task.FromResult(new CommandOutcome(false, why));

    public Task<CommandOutcome> MergeTaskAsync(string repository, string taskId) =>
        Launcher(repository, out var why) is { } launcher
            ? launcher.InterveneAsync(taskId, Intervention.Merge, "", 0)
            : Task.FromResult(new CommandOutcome(false, why));

    public Task<CommandOutcome> FollowWaitAsync(string repository, string taskId, string after) =>
        Launcher(repository, out var why) is { } launcher
            ? launcher.FollowWaitAsync(taskId, after)
            : Task.FromResult(new CommandOutcome(false, why));

    public async Task<CommandOutcome> StartWaitingProposalAsync(string repository, string proposalId)
    {
        if (DeskOf(WorldView.DeskNodeId(repository), out var launcher) is not { } desk || launcher is null)
        {
            return new CommandOutcome(false, "No Desk is found here.");
        }

        SemaphoreSlim? turn = null;
        try
        {
            var (settings, specialist) = PutBy(desk, repository, proposalId);

            // The gate of approvals, so that the follower and a person's answer cannot both start one proposal.
            var gate = ProposalAnswers.Gate(settings.Directory);
            await gate.WaitAsync();
            turn = gate;
            var host = new ConversationHost(provider: null, time);
            ProposalAnswers.Settle(host, settings, new TaskArchive(launcher.Root, sourceControl), proposalId);
            if (ConversationHost.Read(settings.Directory).Proposals.FirstOrDefault(p => p.Asked.Id == proposalId) is not { Waiting: true, Claimed: false } proposal)
            {
                return new CommandOutcome(false, "That is not a proposal that waits and is free to start.");
            }

            return await StartHeldAsync(repository, settings, specialist, launcher, host, proposal.Asked, proposal.Decided?.Description, anyway: false,
                why => new CommandOutcome(false, why));
        }
        catch (Exception e) when (e is SalonSetupException or IOException or UnauthorizedAccessException or System.Text.Json.JsonException)
        {
            return new CommandOutcome(false, $"The conversation could not be read or written to: {e.Message}");
        }
        finally
        {
            turn?.Release();
        }
    }

    /// <summary>
    /// Starts the task of a waiting proposal that is free. The caller holds <see cref="ProposalAnswers.Gate"/>, which is not reentrant.
    /// Exceptions of reading or writing the proposer's conversation are the caller's. <paramref name="unclaimed"/> makes the refusal where
    /// the proposal can no longer be claimed, from the words to say where no better reason is found.
    /// </summary>
    private async Task<CommandOutcome> StartHeldAsync(string repository, ConversationSettings settings, string? specialist, TaskLauncher launcher,
        ConversationHost host, TaskProposed asked, string? decidedDescription, bool anyway, Func<string, CommandOutcome> unclaimed)
    {
        // Judged here, just before the start, since a fork may have been put since the approval or since the look.
        if (HeldByFork(repository, launcher.Root, asked.Id) is { } held)
        {
            return new CommandOutcome(false, $"Proposal {asked.Id} is held by {held}. It starts by itself once no fork holds it; you may drop its wait.");
        }

        var description = decidedDescription ?? asked.Description;
        description = specialist is null ? description : SpecialistAgent.ProposedBrief(asked.Workflow, description, specialist);
        var assembled = specialist is null ? asked.Assembled : null;
        if (assembled is null)
        {
            // A right the user has not seen is not granted: the file may have changed since the proposal.
            var (now, refusal) = launcher.AsShown(asked.Workflow, asked.Named, specialist is null ? asked.AddedRights : null);
            if (refusal is not null)
            {
                return new CommandOutcome(false, refusal);
            }

            assembled = now;
        }

        if (!ProposalAnswers.ClaimWaiting(host, settings, asked.Id))
        {
            return unclaimed("That is not a proposal that waits and is free to start.");
        }

        CommandOutcome started;
        try
        {
            started = await launcher.StartAsync(description, asked.Workflow, asked.Budget > 0 ? asked.Budget : null,
                specialist is null ? Desk.Dispatcher : $"Specialist {specialist}", assembled, builds: specialist is null ? asked.Builds : null,
                rewrites: specialist is null ? asked.Rewrites : null, reshapes: asked.Reshaped, proposal: asked.Id,
                started: (child, childStarted) => ProposalAnswers.Child(host, settings, asked.Id, child, childStarted));
        }
        catch
        {
            ProposalAnswers.Release(host, settings, asked.Id);
            throw;
        }

        if (!started.Done)
        {
            return ProposalAnswers.Release(host, settings, asked.Id) ? started with { Message = $"{started.Message} The proposal stays claimed while its task's process runs." } : started;
        }

        PostApproved(launcher.Root, asked, started.TaskId!);

        // The task is under way whatever becomes of the record of it.
        try
        {
            host.Record(settings, new WaitingProposalStarted { Id = asked.Id, TaskId = started.TaskId!, Anyway = anyway });
        }
        catch (Exception e) when (e is SalonSetupException or IOException or UnauthorizedAccessException or System.Text.Json.JsonException)
        {
            return new CommandOutcome(true, $"Task {started.TaskId} was started, but the conversation could not be written to, so the proposal still shows as waiting. {e.Message}", started.TaskId);
        }

        try
        {
            var reference = Reference(launcher.Root, started.TaskId!);
            if (specialist is not null)
            {
                // Said as an immediate start says it, as the person's word, which gives the Specialist a turn.
                host.Say(settings, ConversationState.Human, $"The user approved proposal {asked.Id}{(decidedDescription is null ? "" : ", after changing what it asks")}. It is task `{reference}`.", wordedBy: ConversationState.Salon);
            }
            else
            {
                host.Say(settings, ConversationState.Salon, anyway
                    ? $"The user started proposal {asked.Id} now, as task `{reference}`, before what it waited on had merged."
                    : $"Proposal {asked.Id} started as task `{reference}`; {(asked.After is { Count: > 0 } ? "what it waited on has merged" : "no fork holds it any more")}.",
                    tells: asked.Id);
            }
        }
        catch (Exception e) when (e is SalonSetupException or IOException or UnauthorizedAccessException or System.Text.Json.JsonException)
        {
            return new CommandOutcome(true, $"Task {started.TaskId} was started. The conversation could not be told so: {e.Message}", started.TaskId);
        }

        return new CommandOutcome(true, "", started.TaskId);
    }

    public async Task<CommandOutcome> HoldWaitingProposalAsync(string repository, string proposalId, string awaited, string why)
    {
        if (DeskOf(WorldView.DeskNodeId(repository), out var launcher) is not { } desk || launcher is null)
        {
            return new CommandOutcome(false, "No Desk is found here.");
        }

        SemaphoreSlim? turn = null;
        try
        {
            var (settings, _) = PutBy(desk, repository, proposalId);
            var gate = ProposalAnswers.Gate(settings.Directory);
            await gate.WaitAsync();
            turn = gate;
            var host = new ConversationHost(provider: null, time);

            // No start is tried for what is to be held, so a claim whose process has ended is settled here or would refuse the hold for good.
            ProposalAnswers.Settle(host, settings, new TaskArchive(launcher.Root, sourceControl), proposalId);
            var (held, refusal) = ProposalAnswers.Hold(host, settings, proposalId, awaited, why);
            if (!held)
            {
                return new CommandOutcome(false, refusal);
            }

            host.Say(settings, ConversationState.Salon, $"Proposal {proposalId} is held: {why} It waits on the user to start it anyway or drop the wait.", tells: proposalId);
            return new CommandOutcome(true, "");
        }
        catch (Exception e) when (e is SalonSetupException or IOException or UnauthorizedAccessException or System.Text.Json.JsonException)
        {
            return new CommandOutcome(false, $"The conversation could not be read or written to: {e.Message}");
        }
        finally
        {
            turn?.Release();
        }
    }

    public Task<CommandOutcome> UpdateTaskAsync(string repository, string taskId) =>
        Launcher(repository, out var why) is { } launcher
            ? launcher.UpdateAsync(taskId)
            : Task.FromResult(new CommandOutcome(false, why));

    public Task<CommandOutcome> AddBudgetAsync(string repository, string taskId, long tokens) =>
        Launcher(repository, out var why) is { } launcher
            ? launcher.InterveneAsync(taskId, Intervention.RaiseBudget, "", tokens, stoppedOnly: true)
            : Task.FromResult(new CommandOutcome(false, why));

    public Task<CommandOutcome> ResumeTaskAsync(string repository, string taskId) =>
        Launcher(repository, out var why) is { } launcher
            ? launcher.ResumeKeepingPauseAsync(taskId)
            : Task.FromResult(new CommandOutcome(false, why));

    public Task<bool> EndTaskAsync(string repository, string taskId, string reason) =>
        Launcher(repository, out _) is { } launcher
            ? launcher.EndAsync(taskId, reason)
            : Task.FromResult(false);

    public Task<CommandOutcome> OwnerTurnAsync(string repository, Address plan) =>
        Launcher(repository, out var why) is { } launcher
            ? launcher.OwnerTurnAsync(plan)
            : Task.FromResult(new CommandOutcome(false, why));

    public Task<CommandOutcome> SpecialistTurnAsync(string repository, string name) =>
        Launcher(repository, out var why) is { } launcher
            ? launcher.SpecialistTurnAsync(repository, name)
            : Task.FromResult(new CommandOutcome(false, why));

    public Task<CommandOutcome> SpecialistRetryAsync(string repository, string name)
    {
        if (Launcher(repository, out var why) is not { } launcher)
        {
            return Task.FromResult(new CommandOutcome(false, why));
        }

        return Held(launcher.Root, PauseSubject.Specialist(name)) is { } paused
            ? Task.FromResult(new CommandOutcome(false, paused.Why))
            : launcher.SpecialistRetryAsync(repository, name);
    }

    private PauseHold? Held(string root, PauseSubject subject)
    {
        if (Pauses is null)
        {
            return null;
        }

        try
        {
            return PauseHold.At(Pauses, PlanLandings.Open(root, sourceControl), subject);
        }
        catch (SalonSetupException e)
        {
            return new PauseHold(e.Message, Own: false, Parent: true);
        }
    }

    public Task<CommandOutcome> DecideAsync(string repository, string taskId, bool approve, string reason, long? gate = null) =>
        Launcher(repository, out var why) is { } launcher
            ? launcher.DecideAsync(taskId, approve, reason, gate)
            : Task.FromResult(new CommandOutcome(false, why));

    public Task<CommandOutcome> AnswerQuestionAsync(string repository, string taskId, long question, string text, string? option = null, bool withdraw = false) =>
        Launcher(repository, out var why) is { } launcher
            ? launcher.AnswerAsync(taskId, question, text, option, withdraw)
            : Task.FromResult(new CommandOutcome(false, why));

    public Task<CommandOutcome> InterveneAsync(string repository, string taskId, Intervention what, string note = "", long tokens = 0, long? gate = null) =>
        Launcher(repository, out var why) is { } launcher
            ? launcher.InterveneAsync(taskId, what, note, tokens, gate: gate)
            : Task.FromResult(new CommandOutcome(false, why));

    public Task<CommandOutcome> RetryAfterAsync(string repository, string taskId, string after, string note = "") =>
        Launcher(repository, out var why) is { } launcher
            ? launcher.RetryAfterAsync(taskId, after, note)
            : Task.FromResult(new CommandOutcome(false, why));

    public Task<CommandOutcome> AddRepositoryAsync(string path) => Task.FromResult(Change(repositories =>
    {
        path = path.Trim();
        if (!Path.IsPathFullyQualified(path))
        {
            return new CommandOutcome(false, "Give the whole path of a folder in the repository.");
        }

        repositories.Add(path);
        return new CommandOutcome(true, "");
    }));

    public Task<CommandOutcome> RemoveRepositoryAsync(string repository) => Task.FromResult(Change(repositories =>
        repositories.Read().Any(r => r.Key == repository) && repositories.Remove(repository) is not null
            ? new CommandOutcome(true, "")
            : new CommandOutcome(false, $"No repository '{repository}' is listed.")));

    public Task<CommandOutcome> DeskTurnAsync(string repository) => GiveDeskTurnAsync(repository);

    public Task<CommandOutcome> GiveDeskTurnAsync(string repository) =>
        Launcher(repository, out var why) is { } launcher
            ? launcher.DeskTurnAsync(repository)
            : Task.FromResult(new CommandOutcome(false, why));

    /// <summary>Says something to a repository's Desk, a plan's owner or a Specialist, and has it take a turn. Nothing else can be talked to.</summary>
    public async Task<CommandOutcome> SendAsync(string nodeId, string text)
    {
        if (SpecialistOf(nodeId) is var (specialistRepository, specialist))
        {
            return await SayToSpecialistAsync(specialistRepository, specialist, text);
        }

        if (PlanOf(nodeId) is var (repository, plan))
        {
            return await SayToOwnerAsync(repository, plan, text);
        }

        if (DeskOf(nodeId, out var launcher) is not { } desk || launcher is null)
        {
            return new CommandOutcome(false, "That cannot be talked to.");
        }

        if (string.IsNullOrWhiteSpace(text))
        {
            return new CommandOutcome(false, "Say something first.");
        }

        try
        {
            new ConversationHost(provider: null, time).Say(desk, ConversationState.Human, text.Trim());
        }
        catch (Exception e) when (e is SalonSetupException or IOException or UnauthorizedAccessException or System.Text.Json.JsonException)
        {
            return new CommandOutcome(false, $"The Desk's conversation could not be written to: {e.Message}");
        }

        // What was said is kept whatever becomes of the turn: a Desk that is busy answers it with its next one.
        var turn = await launcher.DeskTurnAsync(Key(nodeId));
        return turn.Done ? new CommandOutcome(true, "") : new CommandOutcome(true, $"Said. The Desk has not taken its turn: {turn.Message}");
    }

    /// <summary>
    /// Asks a Desk, a plan's owner or a Specialist to hand over, and has it take the turn that does, as a sent message
    /// starts one. The room refuses, and records the request. Where no turn can be started, the request is closed.
    /// </summary>
    public async Task<CommandOutcome> HandOverAsync(string nodeId, string keep)
    {
        var host = new ConversationHost(provider: null, time);
        ConversationSettings settings;
        Func<Task<CommandOutcome>> give;
        long? asked;
        try
        {
            string? refused;
            if (SpecialistOf(nodeId) is var (specialistRepository, specialist))
            {
                if (dataFolder is null || Launcher(specialistRepository, out _) is not { } launcher)
                {
                    return new CommandOutcome(false, "That cannot be talked to.");
                }

                var standing = new SpecialistActivations(dataFolder).Look(PlanLandings.Open(launcher.Root, sourceControl), specialist);
                if (standing.Effective is null)
                {
                    return new CommandOutcome(false, SpecialistRoom.NothingRuns(standing));
                }

                // A room that only records needs no model: the turn is taken by a process of its own.
                var room = specialistRooms.For(dataFolder, specialistRepository, launcher.Root, specialist, launcher.Workflows, "");
                (settings, refused) = (room.Settings, room.AskHandover(host, keep));
                give = () => GiveSpecialistTurnAsync(launcher, dataFolder, specialistRepository, specialist);
            }
            else if (PlanOf(nodeId) is var (repository, plan))
            {
                if (dataFolder is null || Launcher(repository, out _) is not { } launcher)
                {
                    return new CommandOutcome(false, "That cannot be talked to.");
                }

                var room = ownerRooms.For(dataFolder, repository, launcher.Root, plan, "");
                (settings, refused) = (room.Settings, room.AskHandover(host, keep));
                give = () => launcher.OwnerTurnAsync(plan);
            }
            else if (DeskOf(nodeId, out var launcher) is not null && launcher is not null)
            {
                var key = Key(nodeId);
                var room = deskRooms.For(dataFolder!, key, launcher.Root, launcher.Workflows, "");
                (settings, refused) = (room.Settings, room.AskHandover(host, keep));
                give = () => launcher.DeskTurnAsync(key);
            }
            else
            {
                return new CommandOutcome(false, "That cannot be talked to.");
            }

            if (refused is not null)
            {
                return new CommandOutcome(false, refused);
            }

            asked = ConversationHost.Read(settings.Directory).HandoverRequest?.Seq;
        }
        catch (Exception e)
        {
            return new CommandOutcome(false, $"The hand-over could not be asked for: {e.Message}");
        }

        CommandOutcome turn;
        try
        {
            turn = await give();
        }
        catch (Exception e)
        {
            turn = new CommandOutcome(false, e.Message);
        }

        var taken = false;
        if (!turn.Done)
        {
            // Only the request recorded here, and only while no turn has it: another may have begun since and taken it.
            host.RecordIf(settings, state =>
            {
                var open = state.HandoverRequest is { } request && request.Seq == asked ? request : null;
                taken = open?.Turn is not null;
                return open is { Turn: null };
            }, new HandoverUnmade { Why = turn.Message });
        }

        return turn.Done || taken ? new CommandOutcome(true, "Asked to hand over.") : new CommandOutcome(false, turn.Message);
    }

    public async Task<CommandOutcome> AskDeskAsync(QuoteReference about, string question)
    {
        if (dataFolder is null)
        {
            return new CommandOutcome(false, "That cannot be talked to.");
        }

        // Every check is made under the locks the append takes, so none is made here.
        if (new DeskQuestions(source, sourceControl, time, dataFolder).Accept(about, question) is { } why)
        {
            return new CommandOutcome(false, why);
        }

        if (Launcher(about.Repository, out var unstarted) is not { } launcher)
        {
            return new CommandOutcome(true, $"Said. The Desk has not taken its turn: {unstarted}");
        }

        var turn = await launcher.DeskTurnAsync(about.Repository);
        return turn.Done ? new CommandOutcome(true, "") : new CommandOutcome(true, $"Said. The Desk has not taken its turn: {turn.Message}");
    }

    /// <summary>The repository and plan whose node the id is. Null for any other id.</summary>
    private static (string Repository, Address Plan)? PlanOf(string nodeId) =>
        nodeId.Contains('/', StringComparison.Ordinal)
        && Addresses.Parse(nodeId[(nodeId.LastIndexOf('/') + 1)..]) is { Kind: Addresses.Plan } plan
        && WorldView.PlanNodeId(Key(nodeId), plan) == nodeId
            ? (Key(nodeId), plan)
            : null;

    /// <summary>Says the person's words, marked with the draft's id where they come from a draft. False where the log already holds that id.</summary>
    private static bool SayTo(ConversationHost host, ConversationSettings settings, string text, DraftActs.Send? draft)
    {
        if (draft is null)
        {
            host.Say(settings, ConversationState.Human, text);
            return true;
        }

        return host.SayDrafted(settings, text, draft);
    }

    /// <summary>
    /// Sends a draft of the Desk with the text as it stands: it is claimed in the Desk's log, then sent by the path the
    /// toolbar or the bar uses, which keeps that path's refusals, and recorded as sent.
    /// </summary>
    public async Task<CommandOutcome> SendDraftAsync(string nodeId, string draftId, string text)
    {
        if (DeskOf(nodeId, out var launcher) is not { } desk || launcher is null)
        {
            return new CommandOutcome(false, "That cannot be sent from here.");
        }

        try
        {
            var repository = Key(nodeId);
            var archive = new TaskArchive(launcher.Root, sourceControl);
            var sends = Sends(nodeId, desk, launcher);
            var (done, message) = await sends.SendAsync(draftId, text, async (made, send, sent) =>
            {
                var outcome = await ActAsync(repository, launcher, archive, made, send, sent, (child, childStarted) => sends.Child(draftId, child, childStarted));
                return (outcome.Done, outcome.Message);
            }, made => DraftSends.TargetHolds(dataFolder, repository, launcher.Root, archive, sourceControl, made));
            return new CommandOutcome(done, message);
        }
        catch (Exception e) when (e is SalonSetupException or IOException or UnauthorizedAccessException or System.Text.Json.JsonException)
        {
            return new CommandOutcome(false, $"The Desk's conversation could not be read or written to: {e.Message}");
        }
    }

    /// <summary>Puts a draft aside.</summary>
    public Task<CommandOutcome> DismissDraftAsync(string nodeId, string draftId) => Task.FromResult(Settle(nodeId, sends => sends.Dismiss(draftId)));

    /// <summary>Says the changed text to the Desk, naming the draft, and has the Desk take its turn.</summary>
    public async Task<CommandOutcome> ReturnDraftAsync(string nodeId, string draftId, string text)
    {
        var returned = Settle(nodeId, sends => sends.Return(draftId, text));
        if (!returned.Done || DeskOf(nodeId, out var launcher) is null || launcher is null)
        {
            return returned;
        }

        var turn = await launcher.DeskTurnAsync(Key(nodeId));
        return turn.Done ? returned : new CommandOutcome(true, $"Said. The Desk has not taken its turn: {turn.Message}");
    }

    private CommandOutcome Settle(string nodeId, Func<DraftSends, (bool Done, string Message)> act)
    {
        if (DeskOf(nodeId, out var launcher) is not { } desk || launcher is null)
        {
            return new CommandOutcome(false, "That cannot be done from here.");
        }

        try
        {
            var (done, message) = act(Sends(nodeId, desk, launcher));
            return new CommandOutcome(done, message);
        }
        catch (Exception e) when (e is SalonSetupException or IOException or UnauthorizedAccessException or System.Text.Json.JsonException)
        {
            return new CommandOutcome(false, $"The Desk's conversation could not be read or written to: {e.Message}");
        }
    }

    private DraftSends Sends(string nodeId, ConversationSettings desk, TaskLauncher launcher) =>
        new(new ConversationHost(provider: null, time), desk, new DeskQuestions(source, sourceControl, time, dataFolder!).Holder(Key(nodeId), launcher.Root),
            Environment.ProcessId, ProcessIdentity.StartOf(Environment.ProcessId));

    private async Task<CommandOutcome> ActAsync(string repository, TaskLauncher launcher, TaskArchive archive, DraftMade made, DraftActs.Send send, string text, Action<int, DateTimeOffset?> started)
    {
        switch (made.Act)
        {
            case DraftActs.SendBack or DraftActs.Retry:
                var taskId = Addresses.Parse(made.Target) is { Kind: Addresses.Task } task ? archive.TaskIdOf(task) : made.Target;
                return taskId is null
                    ? new CommandOutcome(false, $"There is no task {made.Target} here.")
                    : await launcher.InterveneAsync(taskId, made.Act == DraftActs.SendBack ? Intervention.SendBack : Intervention.Retry, text, 0, send, started);
            case DraftActs.SendBackLanding when Addresses.Parse(made.Target) is { Kind: Addresses.Plan } plan:
                return await launcher.SendBackLandingAsync(plan, text, send, started);
            case DraftActs.Message when Addresses.Parse(made.Target) is { Kind: Addresses.Plan } plan:
                return await SayToOwnerAsync(repository, plan, text, send);
            case DraftActs.Message:
                return await SayToSpecialistAsync(repository, made.Target, text, send);
            default:
                return new CommandOutcome(false, $"A draft of {made.Act} for {made.Target} cannot be sent.");
        }
    }

    private bool ProblemGone(string repository, string root, Address plan, string problem)
    {
        var main = PlanLandings.Open(root, sourceControl).MainRootFolder;
        var state = new PlanLog(main, plan).State();
        var spent = spending.Listed(dataFolder!, repository, main).TryPlan(plan, state);
        return PlanEscalations.Gone(new TaskArchive(main, sourceControl), state, spent, problem);
    }

    private async Task<CommandOutcome> SayToOwnerAsync(string repository, Address plan, string text, DraftActs.Send? draft = null)
    {
        if (dataFolder is null || Launcher(repository, out _) is not { } launcher)
        {
            return new CommandOutcome(false, "That cannot be talked to.");
        }

        if (string.IsNullOrWhiteSpace(text))
        {
            return new CommandOutcome(false, "Say something first.");
        }

        try
        {
            // The room gives no turn here, so it needs no model: the turn is taken by a process of its own.
            var room = ownerRooms.For(dataFolder, repository, launcher.Root, plan, "");
            if (room.Ended() is { } ended)
            {
                return new CommandOutcome(false, ended);
            }

            if (draft is not null && DraftActs.TiedProblem(draft.Subject) is { } problem && ProblemGone(repository, launcher.Root, plan, problem))
            {
                return new CommandOutcome(false, "The problem that message was written for no longer stands, so it was not sent.");
            }

            if (!SayTo(new ConversationHost(provider: null, time), room.Settings, text.Trim(), draft))
            {
                return new CommandOutcome(false, DraftActs.AlreadySent);
            }
        }
        catch (Exception e) when (e is SalonSetupException { Error: SetupError.NothingToActOn })
        {
            return new CommandOutcome(false, e.Message);
        }
        catch (Exception e) when (e is SalonSetupException or IOException or UnauthorizedAccessException or System.Text.Json.JsonException)
        {
            return new CommandOutcome(false, $"The owner's conversation could not be written to: {e.Message}");
        }

        // What was said is kept whatever becomes of the turn: an owner that is busy answers it with its next one.
        var turn = await launcher.OwnerTurnAsync(plan);
        return turn.Done ? new CommandOutcome(true, "") : new CommandOutcome(true, $"Said. The owner has not taken its turn: {turn.Message}");
    }

    /// <summary>Records the message as <c>salon specialist say</c> does, then has the Specialist take a turn on it.</summary>
    private async Task<CommandOutcome> SayToSpecialistAsync(string repository, string name, string text, DraftActs.Send? draft = null)
    {
        if (dataFolder is null || Launcher(repository, out _) is not { } launcher)
        {
            return new CommandOutcome(false, "That cannot be talked to.");
        }

        if (string.IsNullOrWhiteSpace(text))
        {
            return new CommandOutcome(false, "Say something first.");
        }

        try
        {
            var standing = new SpecialistActivations(dataFolder).Look(PlanLandings.Open(launcher.Root, sourceControl), name);
            if (standing.Effective is null)
            {
                return new CommandOutcome(false, SpecialistRoom.NothingRuns(standing));
            }

            var settings = new ConversationSettings(SpecialistRoom.Folder(dataFolder, repository, name), launcher.Root, "", "");
            if (!SayTo(new ConversationHost(provider: null, time), settings, text.Trim(), draft))
            {
                return new CommandOutcome(false, DraftActs.AlreadySent);
            }
        }
        catch (Exception e)
        {
            return new CommandOutcome(false, $"The conversation of {name} could not be written to: {e.Message}");
        }

        var turn = await GiveSpecialistTurnAsync(launcher, dataFolder, repository, name);
        return turn.Done ? new CommandOutcome(true, "") : new CommandOutcome(true, $"Said. {name} has not taken its turn: {turn.Message}");
    }

    private async Task<CommandOutcome> GiveSpecialistTurnAsync(TaskLauncher launcher, string data, string repository, string name)
    {
        // The detached command answers before it knows whether a turn is given, so what would keep one from it is asked here.
        string? withheld;
        try
        {
            var opened = PlanLandings.Open(launcher.Root, sourceControl);
            var limit = spending.Listed(data, repository, launcher.Root);
            withheld = SpecialistRoom.Withheld(
                data, repository, opened, name,
                () => Held(launcher.Root, PauseSubject.Specialist(name))?.Why ?? limit.NewWorkRefusal(ConfigLoader.Load(opened.MainRootFolder), name), time.GetUtcNow());
        }
        catch (Exception e)
        {
            withheld = e.Message;
        }

        return withheld is null ? await launcher.SpecialistTurnAsync(repository, name) : new CommandOutcome(false, withheld);
    }

    /// <summary>Approves a Desk's proposal, which starts the task as previewed or as the text given, or turns it down.</summary>
    public async Task<CommandOutcome> AnswerAsync(string nodeId, string itemId, string? option, string? text)
    {
        if (SpecialistOf(nodeId) is var (specialistRepository, specialist))
        {
            return await AnswerSpecialistAsync(specialistRepository, specialist, itemId, option, text);
        }

        if (DeskOf(nodeId, out var launcher) is not { } desk || launcher is null)
        {
            return new CommandOutcome(false, "That cannot be answered here.");
        }

        // One answer at a time to a Desk's proposals, so that two approvals of one cannot both start it. Other processes are held off by the log alone.
        var turn = ProposalAnswers.Gate(desk.Directory);
        await turn.WaitAsync();
        try
        {
            ProposalAnswers.Settle(new ConversationHost(provider: null, time), desk, new TaskArchive(launcher.Root, sourceControl), itemId);

            // Asked now, not taken from the page: what another checkout may not see it may not answer.
            // The conversation first: ProposalAnswerRaceTests writes to it when the list is next read, between this read and the answer's write.
            var read = ConversationHost.Read(desk.Directory);
            var checkout = new DeskQuestions(source, sourceControl, time, dataFolder!).Holder(Key(nodeId), launcher.Root);
            var state = read.ToldTo(checkout);
            if (state.Forks.FirstOrDefault(f => f.Put.Id == itemId) is { } fork)
            {
                return option is Widgets.Dismiss or Widgets.Release
                    ? SetAside(desk, fork.Put.Id, option, text)
                    : await AnswerForkAsync(desk, launcher, Key(nodeId), fork, option, text);
            }

            // Why the log no longer takes an answer to it, read afresh: another process may have answered it meanwhile.
            CommandOutcome Refused(string otherwise) => new(false,
                WhyRefused(ConversationHost.Read(desk.Directory).ToldTo(checkout).Proposals.FirstOrDefault(p => p.Asked.Id == itemId), launcher.Root) ?? otherwise);

            if (state.Proposals.FirstOrDefault(p => p.Asked.Id == itemId) is not { } answered || !(answered.Open || answered.Waiting))
            {
                return Refused("That is not a proposal that waits on you.");
            }

            var asked = answered.Asked;
            var host = new ConversationHost(provider: null, time);
            var note = (text ?? "").Trim();
            if (answered.Waiting)
            {
                if (option is Widgets.Approve or Widgets.Decline)
                {
                    return new CommandOutcome(false, "That proposal is approved and waits; start it now or drop its wait.");
                }
            }
            else if (option is Widgets.StartNow or Widgets.DropWait)
            {
                return new CommandOutcome(false, "That proposal does not wait.");
            }

            switch (option)
            {
                case Widgets.StartNow:
                    if (answered.Claimed)
                    {
                        return new CommandOutcome(false, "That proposal is already starting.");
                    }

                    return await StartHeldAsync(Key(nodeId), desk, null, launcher, host, asked, answered.Decided?.Description, anyway: true, Refused);
                case Widgets.DropWait:
                    var (dropped, undropped) = ProposalAnswers.Drop(host, desk, asked.Id);
                    if (!dropped)
                    {
                        return Refused(undropped);
                    }

                    host.Say(desk, ConversationState.Salon, $"The user dropped the wait of proposal {asked.Id}. No task was made; you may propose again.", tells: asked.Id);
                    return new CommandOutcome(true, "");
                case Widgets.Approve:
                    var description = note.Length > 0 ? note : asked.Description;
                    var changed = description != asked.Description;
                    var assembled = asked.Assembled;
                    if (assembled is null)
                    {
                        // A right the user has not seen is not granted: the file may have changed since the proposal.
                        var (now, refusal) = launcher.AsShown(asked.Workflow, asked.Named, asked.AddedRights);
                        if (refusal is not null)
                        {
                            return new CommandOutcome(false, refusal);
                        }

                        assembled = now;
                    }

                    // Read before the claim, so that a failed read leaves the proposal unclaimed.
                    var waits = _waits.For(dataFolder!, Key(nodeId), launcher.Root);
                    var notDone = (asked.After ?? []).Distinct(StringComparer.Ordinal).Where(a => waits.StateOf(a).Standing != AwaitedStanding.Done).ToList();
                    if (HeldByFork(Key(nodeId), launcher.Root, asked.Id) is { } forked)
                    {
                        notDone.Add(forked);
                    }

                    // Marked in the log, which the Desk's turn in its own process reads: it may not withdraw the proposal while the task starts.
                    if (!ProposalAnswers.ClaimOpen(host, desk, asked.Id))
                    {
                        return Refused("That is not a proposal that waits on you.");
                    }

                    if (notDone.Count > 0)
                    {
                        var on = string.Join(", ", notDone);
                        try
                        {
                            host.Record(desk, new ProposalDecided { Id = asked.Id, Approved = true, Waiting = true, TaskId = null, Description = changed ? description : null });
                        }
                        catch (Exception e) when (e is SalonSetupException or IOException or UnauthorizedAccessException or System.Text.Json.JsonException)
                        {
                            ProposalAnswers.Release(host, desk, asked.Id);
                            return new CommandOutcome(false, $"The Desk's conversation could not be written to, so the proposal still shows as waiting on you. {e.Message}");
                        }

                        try
                        {
                            host.Say(desk, ConversationState.Salon, $"The user approved proposal {asked.Id}{(changed ? ", after changing what it asks" : "")}. It waits on {on}.", tells: asked.Id);
                        }
                        catch (Exception e) when (e is SalonSetupException or IOException or UnauthorizedAccessException or System.Text.Json.JsonException)
                        {
                            return new CommandOutcome(true, $"Proposal {asked.Id} waits on {on}. The Desk could not be told so: {e.Message}");
                        }

                        return new CommandOutcome(true, $"Proposal {asked.Id} waits on {on}.");
                    }

                    CommandOutcome started;
                    try
                    {
                        started = await launcher.StartAsync(description, asked.Workflow, asked.Budget > 0 ? asked.Budget : null, Desk.Dispatcher, assembled, builds: asked.Builds, rewrites: asked.Rewrites, reshapes: asked.Reshaped, proposal: asked.Id,
                            started: (child, childStarted) => ProposalAnswers.Child(host, desk, asked.Id, child, childStarted));
                    }
                    catch
                    {
                        ProposalAnswers.Release(host, desk, asked.Id);
                        throw;
                    }

                    if (!started.Done)
                    {
                        return ProposalAnswers.Release(host, desk, asked.Id) ? started with { Message = $"{started.Message} The proposal stays claimed while its task's process runs." } : started;
                    }

                    PostApproved(launcher.Root, asked, started.TaskId!);

                    // The task is under way whatever becomes of the record of it, and the user must not be told it was refused.
                    try
                    {
                        host.Record(desk, new ProposalDecided { Id = asked.Id, Approved = true, TaskId = started.TaskId, Description = changed ? description : null });
                    }
                    catch (Exception e) when (e is SalonSetupException or IOException or UnauthorizedAccessException or System.Text.Json.JsonException)
                    {
                        return new CommandOutcome(true, $"Task {started.TaskId} was started, but the Desk's conversation could not be written to, so the proposal still shows as waiting. Do not approve it again. {e.Message}", started.TaskId);
                    }

                    try
                    {
                        host.Say(desk, ConversationState.Salon, $"The user approved proposal {asked.Id}{(changed ? ", after changing what it asks" : "")}. It is task `{Reference(launcher.Root, started.TaskId!)}`.", tells: asked.Id);
                    }
                    catch (Exception e) when (e is SalonSetupException or IOException or UnauthorizedAccessException or System.Text.Json.JsonException)
                    {
                        return new CommandOutcome(true, $"Task {started.TaskId} was started. The Desk could not be told so: {e.Message}", started.TaskId);
                    }

                    return new CommandOutcome(true, "", started.TaskId);
                case Widgets.Decline:
                    var (declined, undeclined) = ProposalAnswers.Decline(host, desk, asked.Id, note);
                    if (!declined)
                    {
                        return Refused(undeclined);
                    }

                    host.Say(desk, ConversationState.Salon, $"The user turned down proposal {asked.Id}{(note.Length > 0 ? $", saying: {note.ReplaceLineEndings(" ")}" : "")}.", tells: asked.Id);
                    return new CommandOutcome(true, "");
                default:
                    return new CommandOutcome(false, "A proposal is approved or turned down.");
            }
        }
        catch (Exception e) when (e is SalonSetupException or IOException or UnauthorizedAccessException or System.Text.Json.JsonException)
        {
            return new CommandOutcome(false, $"The Desk's conversation could not be read or written to: {e.Message}");
        }
        finally
        {
            turn.Release();
        }
    }

    /// <summary>The repository and name of the Specialist whose node the id is. Null for any other id.</summary>
    private static (string Repository, string Name)? SpecialistOf(string nodeId)
    {
        var marker = nodeId.IndexOf("/@specialist/", StringComparison.Ordinal);
        return marker > 0 && WorldView.SpecialistNodeId(nodeId[..marker], nodeId[(marker + "/@specialist/".Length)..]) == nodeId
            ? (nodeId[..marker], nodeId[(marker + "/@specialist/".Length)..])
            : null;
    }

    /// <summary>
    /// Records the answer to a question or fork a Specialist put, and tells it as the person's word, which gives it a turn.
    /// What was answered is kept whatever becomes of the turn.
    /// </summary>
    private async Task<CommandOutcome> AnswerSpecialistAsync(string repository, string name, string itemId, string? option, string? text)
    {
        if (dataFolder is null || Launcher(repository, out _) is not { } launcher)
        {
            return new CommandOutcome(false, "That cannot be answered here.");
        }

        var settings = new ConversationSettings(SpecialistRoom.Folder(dataFolder, repository, name), launcher.Root, "", "");
        var turn = ProposalAnswers.Gate(settings.Directory);
        await turn.WaitAsync();
        try
        {
            if (option is Widgets.Dismiss or Widgets.Release)
            {
                return SetAside(settings, itemId, option, text);
            }

            var host = new ConversationHost(provider: null, time);
            bool done;
            string message;
            if (ConversationHost.Read(settings.Directory).Proposals.Any(p => p.Asked.Id == itemId))
            {
                ProposalAnswers.Settle(host, settings, new TaskArchive(launcher.Root, sourceControl), itemId);
                var standing = ConversationHost.Read(settings.Directory).Proposals.First(p => p.Asked.Id == itemId);
                if (standing.Waiting && option is Widgets.Approve or Widgets.Decline)
                {
                    return new CommandOutcome(false, "That proposal is approved and waits; start it now or drop its wait.");
                }

                if (option == Widgets.StartNow && standing.Waiting)
                {
                    if (standing.Claimed)
                    {
                        return new CommandOutcome(false, "That proposal is already starting.");
                    }

                    return await StartHeldAsync(repository, settings, name, launcher, host, standing.Asked, standing.Decided?.Description, anyway: true,
                        why => new CommandOutcome(false, why));
                }

                if (option == Widgets.DropWait)
                {
                    var (dropped, undropped) = ProposalAnswers.Drop(host, settings, itemId);
                    if (dropped)
                    {
                        host.Say(settings, ConversationState.Human, $"The user dropped the wait of proposal {itemId}. No task was made; you may propose again.", wordedBy: ConversationState.Salon);
                    }

                    (done, message) = (dropped, undropped);
                }
                else if (option is not (Widgets.Approve or Widgets.Decline))
                {
                    return new CommandOutcome(false, "A proposal is approved or turned down.");
                }
                else
                {
                    (done, message) = await ProposalAnswers.DecideAsync(host, settings, name, itemId, option == Widgets.Approve, text, async (description, asked) =>
                    {
                        // A right the user has not seen is not granted: the file may have changed since the proposal.
                        var (now, refusal) = launcher.AsShown(asked.Workflow, asked.Named, added: null);
                        if (refusal is not null)
                        {
                            return new ProposalStarted(false, refusal, null, null);
                        }

                        if (HeldByFork(repository, launcher.Root, asked.Id) is { } forked)
                        {
                            return new ProposalStarted(true, "", null, null) { WaitsOn = forked };
                        }

                        var started = await launcher.StartAsync(description, asked.Workflow, asked.Budget > 0 ? asked.Budget : null, $"Specialist {name}", now, reshapes: asked.Reshaped, proposal: asked.Id,
                            started: (child, childStarted) => ProposalAnswers.Child(host, settings, asked.Id, child, childStarted));
                        return new ProposalStarted(started.Done, started.Message, started.TaskId, started.TaskId is null ? null : Reference(launcher.Root, started.TaskId));
                    }, new BoardPosts(dataFolder, sourceControl, time));
                }
            }
            else
            {
                (done, message) = ForkAnswers.Record(host, settings, itemId, option, text, ConversationState.Human);
            }

            if (!done)
            {
                return new CommandOutcome(false, message);
            }

            if (message.Length > 0)
            {
                return new CommandOutcome(true, message);
            }
        }
        catch (Exception e) when (e is SalonSetupException or IOException or UnauthorizedAccessException or System.Text.Json.JsonException)
        {
            return new CommandOutcome(false, $"The conversation of {name} could not be read or written to: {e.Message}");
        }
        finally
        {
            turn.Release();
        }

        var given = await GiveSpecialistTurnAsync(launcher, dataFolder, repository, name);
        return given.Done ? new CommandOutcome(true, "") : new CommandOutcome(true, $"Answered. {name} has not taken its turn: {given.Message}");
    }

    /// <summary>Dismisses or releases a fork a Desk or a Specialist put. Neither gives an agent a turn.</summary>
    private CommandOutcome SetAside(ConversationSettings settings, string fork, string move, string? reason)
    {
        var host = new ConversationHost(provider: null, time);
        var (done, message) = move == Widgets.Dismiss ? ForkAnswers.Dismiss(host, settings, fork, reason) : ForkAnswers.Release(host, settings, fork);
        return new CommandOutcome(done, message);
    }

    /// <summary>
    /// Records the answer to a fork the Desk put, and tells it as the person's word, which gives the Desk a turn.
    /// What was answered is kept whatever becomes of the turn.
    /// </summary>
    private async Task<CommandOutcome> AnswerForkAsync(ConversationSettings desk, TaskLauncher launcher, string repository, Fork fork, string? option, string? text)
    {
        var host = new ConversationHost(provider: null, time);
        var (done, message) = ForkAnswers.Record(host, desk, fork.Put.Id, option, text, ConversationState.Human, desk: true);
        if (!done)
        {
            return new CommandOutcome(false, message);
        }

        // The detached command answers before it knows whether a turn is given, so what would keep one from it is asked here.
        string? withheld;
        try
        {
            withheld = DeskWithheld(host, desk, launcher.Root, repository, owed: fork.Put.Holds.Count > 0);
        }
        catch (Exception e)
        {
            withheld = e.Message;
        }

        if (withheld is null)
        {
            var turn = await launcher.DeskTurnAsync(repository);
            withheld = turn.Done ? null : turn.Message;
        }

        return new CommandOutcome(true, withheld is null ? "" : $"Answered. The Desk has not taken its turn: {withheld}");
    }

    /// <summary>Why the Desk would take no turn on what now waits for it, or null. A pause is recorded, so that the server gives the turn once it ends.</summary>
    /// <param name="owed">The server gives a turn on the answer whatever became of an earlier turn, so that one is no cause.</param>
    private string? DeskWithheld(ConversationHost host, ConversationSettings desk, string root, string repository, bool owed)
    {
        if (Held(root, PauseSubject.Desk) is { } paused)
        {
            DeskRoom.Waits(host, desk);
            return $"{paused.Why} Your answer is kept, and answered after Resume.";
        }

        // A turn under way takes up what is said during it, as it does a message.
        if (TaskLock.Driver(desk.Directory) is not null)
        {
            return null;
        }

        var state = ConversationHost.Read(desk.Directory);

        // A turn the provider's limit ended is not held against the Desk once the limit has passed.
        if (!owed && state.Limited is null && state.Pending.Any(l => l.Seq <= state.FailedUpTo))
        {
            return "Its last turn failed or was refused. Send it a message to try again.";
        }

        return spending.Listed(dataFolder!, repository, root).Refusal(ConfigLoader.Load(root))
            ?? (SpecialistTurnLine.HeldUntil(state, time.GetUtcNow()) is { } held ? $"It is held at the provider's usage limit {held}." : null);
    }

    /// <summary>Tells the board of the plans an approved proposal's task reshapes, where the Desk proposed it.</summary>
    private void PostApproved(string root, TaskProposed asked, string taskId) =>
        new BoardPosts(dataFolder, sourceControl, time).Approved(root, asked, taskId, Reference(root, taskId));

    /// <summary>Why a proposal takes no answer, or null where there is none to name: it is open, or is not one that may be told of.</summary>
    private string? WhyRefused(Proposal? proposal, string root) => proposal switch
    {
        null => null,
        { Withdrawn: true } => $"Proposal {proposal.Asked.Id} was withdrawn by the Desk.",
        { Dropped: true } => $"The wait of proposal {proposal.Asked.Id} was dropped, and no task was made.",
        { Decided.TaskId: { } task } => $"Proposal {proposal.Asked.Id} was approved already. It is task {Reference(root, task)}.",
        { Decided.Approved: false } => $"Proposal {proposal.Asked.Id} was turned down already.",
        { Claimed: true } => "That proposal's task is starting.",
        { Waiting: true } => "That proposal is approved and waits; start it now or drop its wait.",
        _ => null,
    };

    /// <summary>How a task that has just started is referred to: its address, or its id where it has none or it cannot be read.</summary>
    internal string Reference(string root, string taskId)
    {
        try
        {
            return Driver.ReadTaskInfo(root, taskId, sourceControl).Address ?? taskId;
        }
        catch (Exception e) when (e is SalonSetupException or IOException or UnauthorizedAccessException or System.Text.Json.JsonException)
        {
            return taskId;
        }
    }

    private static string Key(string deskNodeId) => deskNodeId[..deskNodeId.IndexOf('/', StringComparison.Ordinal)];

    /// <summary>Where the conversation of the Desk a node names is kept, and what starts that repository's work. Null for anything that is not a listed repository's Desk.</summary>
    private ConversationSettings? DeskOf(string nodeId, out TaskLauncher? launcher)
    {
        launcher = null;
        if (dataFolder is null || !nodeId.Contains('/', StringComparison.Ordinal) || WorldView.DeskNodeId(Key(nodeId)) != nodeId
            || Launcher(Key(nodeId), out _) is not { } found)
        {
            return null;
        }

        launcher = found;
        return new ConversationSettings(DeskRoom.Folder(dataFolder, Key(nodeId)), found.Root, "", "");
    }

    public Task<CommandOutcome> ArchiveAsync(string repository, string taskId, bool archived)
    {
        if (archive is null)
        {
            return Task.FromResult(new CommandOutcome(false, "This server keeps no archive."));
        }

        try
        {
            if (source.Read().FirstOrDefault(r => r.Key == repository) is not { } listed)
            {
                return Task.FromResult(new CommandOutcome(false, $"No repository '{repository}' is listed."));
            }

            archive.Set(listed.Path, taskId, archived);
            return Task.FromResult(new CommandOutcome(true, ""));
        }
        catch (Exception e) when (e is RepositoryListException or ArchivedTasksException)
        {
            return Task.FromResult(new CommandOutcome(false, e.Message));
        }
    }

    private CommandOutcome Change(Func<RepositoryList, CommandOutcome> change)
    {
        if (list is null)
        {
            return new CommandOutcome(false, "This server was given its repositories when it started, and they cannot be changed.");
        }

        try
        {
            return change(list);
        }
        catch (RepositoryListException e)
        {
            return new CommandOutcome(false, e.Message);
        }
    }

    private TaskLauncher? Launcher(string repository, out string why)
    {
        try
        {
            if (source.Read().FirstOrDefault(r => r.Key == repository) is { } listed)
            {
                why = "";
                return new TaskLauncher(listed.Path, fileName, leading);
            }

            why = $"No repository '{repository}' is listed.";
        }
        catch (RepositoryListException e)
        {
            why = e.Message;
        }

        return null;
    }
}
