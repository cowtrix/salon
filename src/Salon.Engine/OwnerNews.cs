using System.Text.Json;
using Salon.Core;
using Salon.SourceControl;

namespace Salon.Engine;

/// <summary>A plan whose owner has something to answer, and what tells one such state of its conversation from the next.</summary>
/// <param name="UpTo">The number of the last thing said to the owner that is not answered.</param>
/// <param name="OpenTurn">The turn its log has as under way though no process holds the conversation; null when none is.</param>
public sealed record OwnerDue(Address Plan, long UpTo, int? OpenTurn, long Limited = 0);

/// <summary>A Specialist due a turn, and what tells one such state of it from the next.</summary>
/// <param name="Told">The highest batch its conversation was told. A new activation numbers its reasons from 1 again.</param>
public sealed record SpecialistTurnDue(string Name, long UpTo, long Reason, int? OpenTurn, long Limited, long Told);

/// <summary>
/// What the server tells the owners of one repository's plans, each thing once: salon says it in the owner's
/// conversation and records that it did. It gives no turn; it says which owners are due one.
/// What it only judges by it keeps and reads again where it may have moved: a plan's state by its log
/// (<see cref="PlanStates"/>), branches and documents through a <see cref="RepositoryReader"/>, and what a Specialist
/// was told of outcomes by its conversation's log. What merges, proposes or gives up asks git, and what appends judges
/// the log as read under its lock.
/// </summary>
/// <param name="dataFolder">Salon's data folder on this machine.</param>
/// <param name="repository">The repository's key on the machine's list.</param>
public sealed class OwnerNews(
    string dataFolder, string repository, string repositoryRoot, ISourceControl sourceControl, RepositoryReader reader, TimeProvider time,
    TaskArchiveFactory archives, ConversationHostFactory hosts, SpendingLimitFactory spending, PlanChanges changes, PlanBudgets budgets,
    PauseChecksFactory pauses, LandedWork landedWork, ProposalWaitsFactory waits, SpecialistObservations observations,
    SampleDraws samples, FollowUpMarks followUps)
{
    // The follow-up records, as the commit last looked at holds them.
    private (string Commit, IReadOnlyList<ReadFollowUp> Records)? _records;

    private readonly ConversationHost _host = hosts.For(provider: null);
    private readonly ProposalWaits _waits = waits.For(dataFolder, repository, repositoryRoot);
    private readonly PauseChecks _pauses = pauses.For(dataFolder, repositoryRoot);
    private readonly ISourceControl _sourceControl = sourceControl;
    private readonly TimeProvider _time = time;
    private IRepository? _repository;
    private TaskArchive? _archive;
    private RepositoryReader _reader = reader;
    private PlanStates _states = new();

    /// <summary>The states this reads plans from.</summary>
    internal PlanStates States => _states;
    private bool _forgets = true;
    private IRepository? _reading;
    private long _readingSince;

    // The logs of the tasks that were no matter of a Specialist's outside a plan, each as it stood before that was read.
    private readonly Dictionary<string, (long, DateTime)> _noMatter = new(StringComparer.Ordinal);

    private TaskArchive Archive => _archive ??= archives.For(repositoryRoot);

    private IRepository Git => _repository ??= SourceRepositories.Open(_sourceControl, repositoryRoot);

    /// <summary>How many conversations it has read, for the tests; one read by <see cref="Heard"/> counts only where lines were folded for it.</summary>
    internal int ConversationReads => _conversationReads;

    private int _conversationReads;

    /// <summary>
    /// Has it read as part of a server's rounds: through their <paramref name="rounds"/>, which the server makes forget
    /// as each round begins and after each act, and by the <paramref name="states"/> the repository's scheduler is given.
    /// </summary>
    public void ReadsInRounds(RepositoryReader rounds, PlanStates states) => (_reader, _states, _forgets, _reading) = (rounds, states, false, null);

    // Used alone it is called with changes in between, and each call must see them.
    private void Begin()
    {
        if (_forgets)
        {
            _reader.Forget();
        }
    }

    // The repository for what only judges. It is asked for again only once the reader forgot: each asking has git say
    // whether the folder is still in a repository, and there is one for every plan.
    private IRepository Reading()
    {
        if (_reading is null || _readingSince != _reader.Forgotten)
        {
            (_readingSince, _reading) = (_reader.Forgotten, SourceRepositories.Open(_reader, repositoryRoot));
        }

        return _reading;
    }

    private ConversationState ReadConversation(string directory)
    {
        _conversationReads++;
        return ConversationHost.Read(directory);
    }

    private ConversationState Heard(string directory)
    {
        var conversation = ConversationLogs.Read(directory, out var folded).State;
        _conversationReads += folded ? 1 : 0;
        return conversation;
    }

    private ConversationSettings Desk => new(DeskRoom.Folder(dataFolder, repository), repositoryRoot, "", "");

    /// <summary>What the repository and its plans have spent, the owners' turns counted.</summary>
    public SpendingLimit Spending { get; } = spending.ListedRemembering(dataFolder, repository, repositoryRoot);

    private ConversationSettings Settings(Address plan) => new(OwnerRoom.Folder(dataFolder, repository, plan), repositoryRoot, "", "");

    /// <summary>
    /// Whether a ready step is not to be started with its line yet. One that the owner has asked to change is held
    /// from the asking, briefed or not. Otherwise it is the owner's to brief: it is put to the owner here the first
    /// time, and held until the owner has briefed it or the turn told of it has ended, well or not, or been refused.
    /// No step waits for a turn of an owner paused on its own; under a paused plan or repository the wait is kept.
    /// </summary>
    public bool Holds(StepToStart step)
    {
        Begin();
        if (step.Mend || Live(step.Plan) is not { } state)
        {
            return false;
        }

        var paused = _pauses.On(PauseSubject.Owner(step.Plan.ToString()));
        if (paused is { Alone: false })
        {
            return true;
        }

        var settings = Settings(step.Plan);
        // An owner paused on its own is told nothing, so its conversation is only read.
        var conversation = paused is null ? Begun(step.Plan, settings) : ReadConversation(settings.Directory);
        if (AskedToChange(step, state, conversation))
        {
            return true;
        }

        if (paused is not null)
        {
            return false;
        }

        var key = Owner.ReadyKey(step.Step);
        if (!conversation.Told.ContainsKey(key))
        {
            Tell(settings, key, Owner.ReadyText(step.Step, step.Text, state.Territory, step.Of, ChangedFiles(step, state)));
            return true;
        }

        return !conversation.Briefs.ContainsKey(step.Step) && Owner.Waits(conversation, key);
    }

    /// <summary>
    /// Whether a change the owner asked for and salon has not yet put would hold the step, once it waits. An ask that
    /// cannot be read holds it too: the same round settles or refuses the ask.
    /// </summary>
    private bool AskedToChange(StepToStart step, PlanState state, ConversationState conversation)
    {
        var asks = conversation.Asks.Where(ask => ask.Kind == Owner.ProposeChange && ask.Seq > state.LastAsk).ToList();
        if (asks.Count == 0)
        {
            return false;
        }

        var letter = Addresses.ParseStep(step.Step)!.Value.Letter;
        var whole = StepLetters.StepOf(letter) ?? letter;
        return asks.Any(ask => PlanChanges.ReadAsked(Reading(), step.Plan, state, ask) is not { } read || PlanChange.Holds(read.Touched, read.For, whole));
    }

    /// <summary>
    /// What <see cref="Core.Owner.ChangedFiles"/> gives of a ready step between the commit the plan's branch was cut
    /// at and the branch as it stands, so that merged tasks and what was taken in both count. Null too where that
    /// cannot be told.
    /// </summary>
    private IReadOnlyList<string>? ChangedFiles(StepToStart step, PlanState state)
    {
        if (Addresses.ParseStep(step.Step) is not { } address || state is not { Base: { } from, Branch: { } branch, Document: { } path })
        {
            return null;
        }

        try
        {
            var repository = Reading();
            var tip = repository.ResolveBranch(branch);
            return repository.ReadFileAt(tip, path) is { } text
                ? Core.Owner.ChangedFiles(Plans.Read(step.Plan, state.WithAdded(text)), address.Letter, repository.PathsChanged(from, tip))
                : null;
        }
        catch (SourceControlException)
        {
            return null;
        }
    }

    /// <summary>
    /// Puts each gate held for its plan's owner to that owner, and shows the gate once the turn told of it has
    /// ended, well or not, or been cut off, or where none can be given.
    /// </summary>
    public void ShowGates()
    {
        Begin();
        foreach (var plan in Approved())
        {
            try
            {
                var log = new PlanLog(repositoryRoot, plan);
                if (_states.Of(log) is not { HeldGate: { } held } state)
                {
                    continue;
                }

                if (AwaitsOwner(plan, state, held))
                {
                    continue;
                }

                log.Append(_time, now => now.HeldGate == held ? new GateShown { Gate = held.Gate, Commit = held.Commit } : null);
                PlanLandings.WriteDiff(Git, log);
            }
            catch (Exception e) when (e is JsonException or SourceControlException or IOException or UnauthorizedAccessException or SalonSetupException)
            {
            }
        }
    }

    /// <summary>
    /// Whether a held gate still waits on its owner's turn, telling the owner of it the first time. False too
    /// where the owner cannot be reached: a gate is never kept from the user by a fault.
    /// </summary>
    private bool AwaitsOwner(Address plan, PlanState state, PlanLanding held)
    {
        try
        {
            if (Live(plan) is null)
            {
                return false;
            }

            if (_pauses.On(PauseSubject.Owner(plan.ToString())) is { } paused)
            {
                return !paused.Alone;
            }

            if (Spending.TryPlan(plan, state) is { Out: true })
            {
                return false;
            }

            var settings = Settings(plan);
            var conversation = Begun(plan, settings);
            var key = Owner.GateKey(held.Gate, held.Commit);
            if (conversation.HeldAtLimit(_time.GetUtcNow()))
            {
                return false;
            }

            if (!conversation.Told.ContainsKey(key))
            {
                Tell(settings, key, Owner.GateText(plan, held.Gate, held.Commit));
                return true;
            }

            return Owner.Waits(conversation, key) && (conversation.OpenTurn is null || TaskLock.Driver(settings.Directory) is not null);
        }
        catch (Exception e) when (e is JsonException or SourceControlException or IOException or UnauthorizedAccessException or SalonSetupException)
        {
            return false;
        }
    }

    /// <summary>The step as it is to be started:with the owner's brief before its line where the owner gave one.</summary>
    public StepToStart Briefed(StepToStart step)
    {
        Begin();
        return !step.Mend && Live(step.Plan) is not null && ReadConversation(Settings(step.Plan).Directory).Briefs.TryGetValue(step.Step, out var brief)
            ? step with { Description = Owner.Briefed(brief, step.Text, step.Description, step.Of is not null) }
            : step;
    }

    /// <summary>
    /// Tells the owner of each of the repository's plans what has happened to the plan and it was not told, and
    /// gives the owners that have something to answer and no turn under way.
    /// </summary>
    public IReadOnlyList<OwnerDue> Due()
    {
        Begin();
        var due = new List<OwnerDue>();
        foreach (var plan in Approved())
        {
            try
            {
                if (Live(plan) is not { } state)
                {
                    CloseHandover(plan);
                    continue;
                }

                var settings = Settings(plan);
                var conversation = Begun(plan, settings);
                var waiting = Waiting(state);
                // A task told of is told no more, so its log is not read again.
                IReadOnlyList<Finding>? Untold(PlanTask task) => conversation.Told.ContainsKey(Owner.EndKey(task)) ? [] : ReviewFindings(task.TaskId);
                // A task that ended was looked at for its cost when its end was told.
                TaskView? Uncosted(PlanTask task) => conversation.Told.ContainsKey(Owner.OverEstimateKey(task.TaskId)) || conversation.Told.ContainsKey(Owner.EndKey(task))
                    ? null
                    : Costed(waiting, task);
                // A request that an open ask names is being answered, so one opened again is not told over it.
                var answering = state.Requests.Where(request => conversation.Asks.Any(ask => ask.Requests.Contains(request.Number))).Select(Core.PlanRequests.Key).ToHashSet();
                foreach (var (key, text) in Owner.Events(state, PlanEscalations.Judged(Reading(), state), waiting, Untold, Spending.TryPlan(plan, state), Uncosted).Where(e => !conversation.Told.ContainsKey(e.Key) && !answering.Contains(e.Key)))
                {
                    // The user sending a landing back is the user acting: the owner's mends are counted from nothing.
                    if (Owner.RevisedKey(key) && conversation.Acts.GetValueOrDefault(Owner.MendSubject) > 0)
                    {
                        _host.Record(settings, new OwnerActsReset { Task = Owner.MendSubject });
                    }

                    // A request is its Specialist's words, though salon frames them.
                    var asker = state.Requests.FirstOrDefault(request => Core.PlanRequests.Key(request) == key)?.Specialist;
                    Tell(settings, key, text + Owner.Printed(state, key) + Acted(settings, conversation, waiting.FirstOrDefault(task => Owner.TaskKey(task) == key)), asker);
                }

                conversation = ReadConversation(settings.Directory);
                if (conversation.Acts.GetValueOrDefault(Owner.MendSubject) > 0 && state is { Conflict: null, Failing: null, Fixing: null, Owed: null, Revising: null, SentBack.Count: 0 }
                    && !conversation.Asks.Any(ask => ask.Kind == Owner.Mend))
                {
                    _host.Record(settings, new OwnerActsReset { Task = Owner.MendSubject });
                }

                if ((conversation.Pending.Any() || conversation.HandoverRequest is not null) && !conversation.HeldAtLimit(_time.GetUtcNow()) && TaskLock.Driver(settings.Directory) is null
                    && _pauses.On(PauseSubject.Owner(plan.ToString())) is null)
                {
                    due.Add(new OwnerDue(plan, Math.Max(conversation.Pending.LastOrDefault()?.Seq ?? 0, conversation.HandoverRequest?.Seq ?? 0), conversation.OpenTurn, conversation.Unspent));
                }
            }
            catch (Exception e) when (e is JsonException or SourceControlException or IOException or UnauthorizedAccessException or SalonSetupException)
            {
            }
        }

        return due;
    }

    /// <summary>
    /// Closes the request for a hand-over that still waits where the plan has ended, as its owner is given no further
    /// turn. A turn under way closes it itself.
    /// </summary>
    private void CloseHandover(Address plan)
    {
        var settings = Settings(plan);
        // This is asked of every ended plan each round: the plan is looked at only where a request waits.
        if (!File.Exists(Path.Combine(settings.Directory, ConversationHost.LogFile))
            || Heard(settings.Directory).HandoverRequest is not { } request)
        {
            return;
        }

        var state = _states.Of(new PlanLog(repositoryRoot, plan));
        if (state.Approved && Ended(plan, state) is { } why)
        {
            _host.RecordIf(
                settings, now => now.HandoverRequest?.Seq == request.Seq && TaskLock.Driver(settings.Directory) is null,
                new HandoverUnmade { Why = why });
        }
    }

    /// <summary>
    /// The active Specialists that have something to answer and may be given a turn on it now. Call
    /// <see cref="Pass"/> first, which tells them their matters. Those paused, at a limit, taking a turn or waiting
    /// for a retry are left out, and lose nothing.
    /// </summary>
    public IReadOnlyList<SpecialistTurnDue> SpecialistTurnsDue()
    {
        var due = new List<SpecialistTurnDue>();
        if (!File.Exists(Path.Combine(dataFolder, SpecialistActivations.FileName)))
        {
            return due;
        }

        Begin();
        var events = new SpecialistEvents(dataFolder, landedWork);
        var locked = false;
        foreach (var observed in Observed().Specialists)
        {
            var standing = observed.Standing;
            try
            {
                // Before the pause is asked: what lands during a hold is drawn from when the hold ends.
                locked |= samples.Start(dataFolder, Git, observed);
                if (standing is not { Active: true, Paused: false, Effective: not null })
                {
                    continue;
                }

                // What was just heard is not in the observation, so the look that follows reads under the lock.
                var heard = events.HearFeedback(Git, observed, repository, _time.GetUtcNow());
                var (scan, kept) = heard ? (events.Rescan(Git, standing.Name), true) : events.Rescan(Git, Reading(), observed);
                var reasons = scan.Reasons;
                locked |= kept;
                var settings = SpecialistSettings(standing.Name);
                if (TaskLock.Driver(settings.Directory) is not null)
                {
                    continue;
                }

                var conversation = ReadConversation(settings.Directory);
                var drawable = samples.Due(Git, observed);
                if (SpecialistTurns.Stopped(conversation) || conversation.HeldAtLimit(_time.GetUtcNow())
                    || (!drawable && !SpecialistTurns.Waiting(conversation, reasons))
                    || Config() is not { } config || Spending.NewWorkRefusal(config, standing) is not null
                    // Its own pause is in what was observed, so only the repository's is asked for.
                    || _pauses.On(PauseSubject.Repository) is not null)
                {
                    continue;
                }

                // Every check of a hold is passed, so a sample may be drawn here.
                if (drawable && samples.Draw(dataFolder, Git, observed) is { } drawn)
                {
                    (reasons, locked) = (drawn, true);
                }

                if (!SpecialistTurns.Waiting(conversation, reasons))
                {
                    continue;
                }

                due.Add(new SpecialistTurnDue(
                    standing.Name, Math.Max(conversation.Pending.LastOrDefault()?.Seq ?? 0, conversation.HandoverRequest?.Seq ?? 0), reasons.LastOrDefault()?.Number ?? 0,
                    conversation.OpenTurn, conversation.Unspent, SpecialistRoom.HighestBatch(conversation.Told.Keys)));
            }
            catch (Exception e) when (e is JsonException or SourceControlException or IOException or UnauthorizedAccessException or SalonSetupException or SpecialistActivationException)
            {
            }
        }

        // What was kept moved the file's stamp: observed now, so that the next round finds nothing changed.
        if (locked)
        {
            try
            {
                Observed();
            }
            catch (Exception e) when (e is SourceControlException or SalonSetupException or SpecialistActivationException)
            {
            }
        }

        return due;
    }

    /// <summary>
    /// Whether the repository's pause or its own holds a Specialist, or nothing can say: as observed, so it is no
    /// authority to start anything.
    /// </summary>
    public bool SpecialistHeld(string name)
    {
        Begin();
        try
        {
            return _pauses.On(PauseSubject.Repository) is not null || Observed().Of(name).Standing.Paused;
        }
        catch (Exception e) when (e is SpecialistActivationException or SourceControlException or IOException or UnauthorizedAccessException or SalonSetupException)
        {
            return true;
        }
    }

    // The observation forgets the reader under the lock, where its inputs have moved.
    private SpecialistObservation Observed() => observations.Look(dataFolder, Reading(), _reader.Forget);

    /// <summary>
    /// What the owners of the repository's plans have asked for that is now to be done, the oldest first. One that
    /// waits for a task's merge is given once that task is merged, and refused here where that task has ended.
    /// </summary>
    public IReadOnlyList<(Address Plan, OwnerAsk Ask)> Asks()
    {
        Begin();
        var asks = new List<(Address, OwnerAsk)>();
        foreach (var plan in Approved())
        {
            try
            {
                if (Live(plan) is not { } state)
                {
                    continue;
                }

                foreach (var ask in ReadConversation(Settings(plan).Directory).Asks)
                {
                    var after = ask.After.Length == 0 ? null : state.Tasks.FirstOrDefault(task => task.TaskId == ask.After);
                    if (ask.After.Length > 0 && after is null or { Dropped: true })
                    {
                        Settled(plan, ask, false, "the task it was to come after ended and was not merged.");
                    }
                    else if (ask.Kind == Core.Owner.AddBudget && StepStopped(ask.Task))
                    {
                        // Asked at another stop, which the user has moved the task on from since.
                        Settled(plan, ask, false, "it has since stopped at twice its step's estimate, which only the user may add to.");
                    }
                    else if (after is null or { Merged: not null })
                    {
                        asks.Add((plan, ask));
                    }
                }
            }
            catch (Exception e) when (e is JsonException or SourceControlException or IOException or UnauthorizedAccessException or SalonSetupException)
            {
            }
        }

        return asks;
    }

    private bool StepStopped(string taskId) => TaskState.Fold(Archive.Events(taskId).ReadFrom(0).Events).StepStop;

    /// <summary>What a mend of the plan's branch is told: what the user sent back first, then a check that fails. Null where there is neither.</summary>
    private static string? Told(PlanState state, Address plan)
    {
        List<string> told = [];
        if (state.Revising is { } revising)
        {
            told.Add(PlanScheduler.ReviseText(state, plan, revising));
        }

        told.AddRange(state.SentBack.Select(note => PlanScheduler.SentBackText(state, plan, note)));
        if (state.Failing is { } failing)
        {
            told.Add(PlanScheduler.FixText(state, plan, failing));
        }

        return told.Count == 0 ? null : string.Join("\n\n", told);
    }

    /// <summary>
    /// The mend an owner asked for, as it is to be started: what salon says of the conflict, of what the user sent
    /// back or of the check that fails, and then what the owner said. Null where nothing of the plan's branch is
    /// left for a task to mend.
    /// </summary>
    public StepToStart? MendStep(Address plan, OwnerAsk ask)
    {
        var state = _states.Of(new PlanLog(repositoryRoot, plan));
        var told = state.Conflict is { } conflict ? state.Mendable ? PlanScheduler.MendText(state, plan, conflict) : null
            : Told(state, plan);
        return told is null ? null : new StepToStart(plan, plan.ToString(), PlanScheduler.Workflow, $"{told}\n\nFrom the plan's owner:\n\n{ask.Note}") { Mend = true };
    }

    /// <summary>Puts a change an owner proposed to the person, as the plan then stands. Says how it went.</summary>
    public (bool Done, string Message) Propose(Address plan, OwnerAsk ask)
    {
        try
        {
            var (change, refusals) = changes.Propose(Git, plan, ask.Note, PlanChanges.Paths(ask.Territory), ask.Tokens, ask.Why, ask.Requests,
                ask.Seq, () => Open(plan, ask));
            if (change is null)
            {
                return (false, string.Join(" ", refusals));
            }

            return (true, $"It is change {change.Number}.");
        }
        catch (Exception e) when (e is JsonException or SourceControlException or IOException or UnauthorizedAccessException or SalonSetupException)
        {
            return (false, e.Message);
        }
    }

    /// <summary>Whether an ask is still open: its owner settles one itself where it takes it back.</summary>
    private bool Open(Address plan, OwnerAsk ask) => ReadConversation(Settings(plan).Directory).Asks.Any(open => open.Seq == ask.Seq);

    /// <summary>Records that what an owner asked for was done or could not be, and tells the owner where it is to know.</summary>
    public void Settled(Address plan, OwnerAsk ask, bool done, string message)
    {
        message = string.Join(' ', message.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
        message = message.Length <= Owner.SettledLimit ? message : $"{message[..Owner.SettledLimit]}…";
        var task = _states.Of(new PlanLog(repositoryRoot, plan)).Tasks.FirstOrDefault(task => task.TaskId == ask.Task);
        var text = Owner.Settled(ask, task is { Address.Length: > 0 } ? task.Address : ask.Task, done, message);
        // The owner is not told of what it took back itself, so a change's ask is looked for in the act that settles it.
        _host.RecordIf(Settings(plan), conversation => ask.Kind != Owner.ProposeChange || conversation.Asks.Any(open => open.Seq == ask.Seq),
            new OwnerAskSettled { Ask = ask.Seq, Done = done, Message = message }, text is null ? null : (ConversationState.Salon, text));
    }

    /// <summary>
    /// What is added to what the owner is told of a task that waits anew, where it has acted on the task as often
    /// as it may. A task that the owner did not move on since it was last told of it as an escalation was moved
    /// on by the user, and what the owner had done to it is first recorded as counting no longer. A stop at the
    /// plan's budget or the repository's limit between two escalations changes nothing.
    /// </summary>
    private string Acted(ConversationSettings settings, ConversationState conversation, TaskView? task)
    {
        if (task is null || !Owner.Escalated(task))
        {
            return "";
        }

        var acts = conversation.Acts.GetValueOrDefault(task.TaskId);
        var before = conversation.Told.Where(told => Owner.EscalatedKey(told.Key, task.TaskId)).OrderByDescending(told => told.Value).Select(told => told.Key).FirstOrDefault();
        if (acts > 0 && before is not null && !conversation.ActedOn.Contains(before))
        {
            _host.Record(settings, new OwnerActsReset { Task = task.TaskId });
            acts = 0;
        }

        return acts >= Acts() ? Owner.ActedOut : "";
    }

    private int Acts() => Config()?.EscalationActs ?? EscalationConfig.DefaultActs;

    private SalonConfig? Config()
    {
        try
        {
            return ConfigLoader.Load(repositoryRoot);
        }
        catch (Exception e) when (e is JsonException or IOException or UnauthorizedAccessException or SalonSetupException)
        {
            return null;
        }
    }

    /// <summary>What the repository's Desk has asked for that is now to be done: an addition to a plan's budget.</summary>
    public IReadOnlyList<OwnerAsk> DeskAsks()
    {
        var desk = Desk;
        return Directory.Exists(desk.Directory) ? [.. ReadConversation(desk.Directory).Asks.Where(ask => ask.Kind == Core.Desk.AddPlanBudget)] : [];
    }

    /// <summary>
    /// Adds what the Desk asked to a plan's budget, once for a plan and by no more than the Desk may, and records
    /// in the Desk's conversation how it went, telling it where it could not be done. Gives the plan's tasks
    /// that had stopped for the budget and may now go on.
    /// </summary>
    public IReadOnlyList<string> DeskRaise(OwnerAsk ask)
    {
        Begin();
        var desk = Desk;
        string? why = null;
        IReadOnlyList<string> stopped = [];
        try
        {
            if (Addresses.Parse(ask.Task) is not { Kind: Addresses.Plan } plan)
            {
                why = "it names no plan.";
            }
            else
            {
                var part = Config()?.EscalationTopUp ?? EscalationConfig.DefaultTopUp;
                var log = new PlanLog(repositoryRoot, plan);
                log.Append(_time, state =>
                {
                    why = !state.Approved || state.Declined is not null ? "the plan has ended."
                        : state.DeskAdded > 0 ? "the Desk has added to this plan's budget once already."
                        : ask.Tokens <= 0 || ask.Tokens > Escalations.TopUp(state.Budget, part) ? $"it is more than the Desk may add, which is {Escalations.TopUp(state.Budget, part)} weighted tokens."
                        : null;
                    return why is null ? new PlanBudgetRaised { Tokens = ask.Tokens, By = "the Desk", Desk = true } : null;
                });
                if (why is null)
                {
                    stopped = Stopped(plan, log);
                }
            }
        }
        catch (Exception e) when (e is JsonException or SourceControlException or IOException or UnauthorizedAccessException or SalonSetupException)
        {
            why = e.Message;
        }

        _host.Record(desk, new OwnerAskSettled { Ask = ask.Seq, Done = why is null, Message = why ?? "" });
        if (why is not null)
        {
            _host.Say(desk, ConversationState.Salon, $"Plan {ask.Task} was not given {ask.Tokens} more weighted tokens, as you asked: {why}");
        }

        return stopped;
    }

    /// <summary>The tasks still stopped for the budget of a plan the Desk added to, where it is no longer used up.</summary>
    public IReadOnlyList<string> StoppedThoughRaised()
    {
        Begin();
        var stopped = new List<string>();
        foreach (var plan in Approved())
        {
            try
            {
                var log = new PlanLog(repositoryRoot, plan);
                if (_states.Of(log) is { Approved: true, Declined: null, DeskAdded: > 0 })
                {
                    stopped.AddRange(Stopped(plan, log));
                }
            }
            catch (Exception e) when (e is JsonException or IOException or UnauthorizedAccessException)
            {
            }
        }

        return stopped;
    }

    /// <summary>The plan's tasks that stopped for its budget, where it is no longer used up. None where that cannot be read.</summary>
    private IReadOnlyList<string> Stopped(Address plan, PlanLog log)
    {
        try
        {
            var state = _states.Of(log);
            return Spending.TryPlan(plan, state) is { Out: true } ? [] : budgets.Stopped(Reading(), state);
        }
        catch (Exception e) when (e is JsonException or SourceControlException or IOException or UnauthorizedAccessException or SalonSetupException)
        {
            return [];
        }
    }

    /// <summary>
    /// Tells the Desk in one line, once each, when a plan of the repository lands, waits at a gate or is declined.
    /// What had happened before the Desk was first told of plans is recorded as told and not said.
    /// </summary>
    private void TellDesk()
    {
        var news = new List<(string Key, string Text)>();
        var any = false;
        foreach (var plan in Approved())
        {
            try
            {
                var state = _states.Of(new PlanLog(repositoryRoot, plan));
                any |= state.Approved;
                news.AddRange(state.Approved ? Escalations.DeskNews(plan, state) : []);
            }
            catch (Exception e) when (e is JsonException or IOException or UnauthorizedAccessException)
            {
            }
        }

        if (!any)
        {
            return;
        }

        var desk = Desk;
        var told = ReadConversation(desk.Directory);
        if (!told.Told.ContainsKey(Escalations.NewsBegun))
        {
            foreach (var (key, _) in news)
            {
                _host.Record(desk, new OwnerTold { Key = key });
            }

            _host.Record(desk, new OwnerTold { Key = Escalations.NewsBegun });
            return;
        }

        foreach (var (key, text) in news.Where(item => !told.Told.ContainsKey(item.Key)))
        {
            Tell(desk, key, text);
        }
    }

    private IEnumerable<Address> Approved()
    {
        var runs = Path.Combine(repositoryRoot, PlanRuns.Folder.Replace('/', Path.DirectorySeparatorChar));
        foreach (var name in Directory.Exists(runs) ? Directory.GetDirectories(runs).Select(Path.GetFileName) : [])
        {
            if (Addresses.Parse(name!) is { Kind: Addresses.Plan } plan)
            {
                yield return plan;
            }
        }
    }

    /// <summary>Records that the owner could not be given a turn, so that what waits on that turn waits no longer.</summary>
    public void Refused(Address plan, string why) => _host.Refuse(Settings(plan), why);

    /// <summary>The plan's state while it has an owner; null once it has ended or before it is approved.</summary>
    private PlanState? Live(Address plan)
    {
        var state = _states.Of(new PlanLog(repositoryRoot, plan));
        return state is { Approved: true, Branch: not null, Document: not null } && Ended(plan, state) is null ? state : null;
    }

    /// <summary>Why the plan, as its branch has it, has no owner, as <see cref="Core.Owner.Ended"/> says it; null while it has one.</summary>
    private string? Ended(Address plan, PlanState state)
    {
        PlanDocument? document = null;
        if (state is { Branch: { } branch, Document: { } path })
        {
            try
            {
                var repository = Reading();
                document = repository.ReadFileAt(repository.ResolveBranch(branch), path) is { } text ? Plans.Read(plan, text) : null;
            }
            catch (SourceControlException)
            {
            }
        }

        return Core.Owner.Ended(plan, state, document);
    }

    /// <summary>
    /// The owner's conversation. Before anything is told for the first time, what has already happened to the
    /// plan is recorded as told and not said: a session that begins is given the plan and its tasks as they stand.
    /// </summary>
    private ConversationState Begun(Address plan, ConversationSettings settings)
    {
        var conversation = ReadConversation(settings.Directory);
        if (conversation.Told.ContainsKey(Owner.BegunKey))
        {
            return conversation;
        }

        var state = _states.Of(new PlanLog(repositoryRoot, plan));
        // Only the keys are recorded. A request is asked of the owner, whenever it was made, so it is left to be told,
        // and so is a failed step or its mend, which the plan as the owner reads it does not show.
        var waiting = Waiting(state);
        foreach (var (key, _) in Owner.Events(state, document: null, waiting, _ => [], Spending.TryPlan(plan, state), task => Costed(waiting, task)).Where(e => !Core.PlanRequests.IsKey(e.Key)))
        {
            _host.Record(settings, new OwnerTold { Key = key });
        }

        _host.Record(settings, new OwnerTold { Key = Owner.BegunKey });
        return ReadConversation(settings.Directory);
    }

    private void Tell(ConversationSettings settings, string key, string text, string? wordedBy = null) =>
        _host.Record(settings, new OwnerTold { Key = key, Line = _host.Say(settings, ConversationState.Salon, text, wordedBy: wordedBy) });

    /// <summary>A declined task the plan has not yet let go may come from its record, which lacks the words the owner is told.</summary>
    private IReadOnlyList<TaskView> Waiting(PlanState state) =>
        [.. PlanEscalations.Waiting(Archive, state).Select(view => view is { Stripped: true, GivenUp: true } ? View(view.TaskId) ?? view : view)];

    /// <summary>A task as <see cref="Waiting"/> gave it, or, for one that has ended, as its log has it.</summary>
    private TaskView? Costed(IReadOnlyList<TaskView> waiting, PlanTask task) =>
        waiting.FirstOrDefault(view => view.TaskId == task.TaskId) ?? View(task.TaskId);

    /// <summary>What a task's reviews left, from its log; null where that cannot be read.</summary>
    private IReadOnlyList<Finding>? ReviewFindings(string taskId) =>
        View(taskId) is { } view ? Core.Desk.ReviewFindings(view) : null;

    private TaskView? View(string taskId)
    {
        try
        {
            var read = Archive.Events(taskId).ReadFrom(0);
            return read.Problem is null && read.Events.Count > 0
                ? TaskView.Build(taskId, Archive.Workflow(taskId), read.Events, weights: ConfigLoader.TryWeights(Archive.Root))
                : null;
        }
        // A log or workflow may hold anything, and one task's must not keep the owner from its news.
        catch (Exception)
        {
            return null;
        }
    }

    /// <summary>
    /// Passes each escalation of the repository's plans to the agent above the one that has it, once that one has
    /// passed it up or its turn on it has ended with nothing done about it: from a plan's owner to the Desk,
    /// which is told of it here, and from the Desk to the user. A failed step begins with the Desk, and goes this
    /// way on a plan that has landed too, but is held back while a proposal that mends it, or its task, is under way;
    /// a task that merged is recorded here as the mend of a failure that still stands, which ends the escalation.
    /// A failed follow-up record is told to the Desk too, and its mend written into its file (see <see cref="PassRecords"/>).
    /// Gives what tells one state of the Desk's conversation from the next when
    /// the Desk is due a turn on what it was told here, and null when it is not. Tells each Specialist too what
    /// became of what it asked plans' owners for. What cannot be read is left for the next look, and takes no turn
    /// from the Desk.
    /// </summary>
    public (long UpTo, int? OpenTurn, long Limited, int Failed)? Pass()
    {
        Begin();
        PassFault = null;
        var desk = Desk;
        var due = new List<SpecialistDue>();
        // The gaps go first: telling them reads no plan and no task.
        Apart(() => PassSpecialistGaps(desk));
        Apart(TellDesk);
        Apart(() => PassSpecialistTasks(desk, due));
        Apart(TellRequests);
        Apart(() => PassPlans(desk, due));
        Apart(() => PassRecords(desk));
        SpecialistsDue = [.. due.DistinctBy(specialist => specialist.Name)];
        if (!Directory.Exists(desk.Directory) || TaskLock.Driver(desk.Directory) is not null || _pauses.On(PauseSubject.Desk) is not null)
        {
            return null;
        }

        var after = ReadConversation(desk.Directory);
        return !after.HeldAtLimit(_time.GetUtcNow())
            && (after.HandoverRequest is not null || after.Told.Keys.Any(key => Escalations.Wakes(key) && Escalations.Waits(after, key)))
            ? (Math.Max(after.Pending.LastOrDefault()?.Seq ?? 0, after.HandoverRequest?.Seq ?? 0), after.OpenTurn, after.Unspent, after.FailedTries.Count)
            : null;
    }

    /// <summary>The first thing the last <see cref="Pass"/> could not do, of a kind it does not expect; null where there was none.</summary>
    public Exception? PassFault { get; private set; }

    private void Apart(Action part)
    {
        try
        {
            part();
        }
        catch (Exception e)
        {
            PassFault ??= e;
        }
    }

    private void PassPlans(ConversationSettings desk, List<SpecialistDue> due)
    {
        foreach (var plan in Approved())
        {
            try
            {
                var live = Live(plan);
                var log = new PlanLog(repositoryRoot, plan);
                // A failed step stands on a plan that has no owner too, until the plan is declined.
                if ((live ?? (_states.Of(log) is { Approved: true, Declined: null, Failures.Count: > 0 } ended ? ended : null)) is not { } state)
                {
                    continue;
                }

                // A failure that is mended on record, or stands no more, costs no look at the Desk's conversation.
                PlanDocument? document = null;
                var unmended = Unmended(state, document);
                if (unmended.Count > 0)
                {
                    document = PlanEscalations.Judged(Reading(), state);
                    unmended = Unmended(state, document);
                }

                if (live is null && unmended.Count == 0)
                {
                    continue;
                }

                var mends = unmended.Count > 0 ? _waits.Mends(plan, state.Into, Heard) : [];
                var merged = mends.Where(mend => mend.Commit is not null && unmended.Any(failure => failure.Seq == mend.Of.Failure)).ToList();
                if (merged.Count > 0)
                {
                    RecordMends(log, merged);
                    state = _states.Of(log);
                }

                var settings = Settings(plan);
                var conversation = ReadConversation(settings.Directory);
                var escalations = Owner.Escalations(state, document, Waiting(state), Spending.TryPlan(plan, state))
                    .Where(e => live is not null || Escalations.FailureKeyed(e.Key))
                    .ToList();
                var ownerAlone = _pauses.On(PauseSubject.Owner(plan.ToString())) is { Alone: true };
                var deskAlone = _pauses.On(PauseSubject.Desk) is { Alone: true };
                foreach (var escalation in escalations.Where(e => Escalations.With(state.Passes, e.Key) == Escalations.Owner))
                {
                    if (!conversation.Told.TryGetValue(escalation.Key, out var line) || line == 0)
                    {
                        continue;
                    }

                    if (conversation.Passed.TryGetValue(escalation.Key, out var said))
                    {
                        Passed(log, escalation, Escalations.Owner, said, Escalations.Said, conversation.PassedWith.GetValueOrDefault(escalation.Key), To(escalation));
                    }
                    else if (!Escalations.Held(conversation, state, escalation)
                        && !Escalations.Rechecking(state, escalation, _time.GetUtcNow())
                        && (ownerAlone && TaskLock.Driver(settings.Directory) is null
                            ? Escalations.Failed
                            : Escalations.Ended(conversation, line, TaskLock.Driver(settings.Directory) is not null)) is { } how)
                    {
                        Passed(log, escalation, Escalations.Owner, "", how, to: To(escalation));
                    }
                }

                state = _states.Of(log);
                foreach (var escalation in escalations.Where(e => e.Specialist is not null && Escalations.With(state.Passes, e.Key) == Escalations.Specialist))
                {
                    var owners = state.Passes.Last(pass => pass.Key == escalation.Key && pass.From == Escalations.Owner);
                    var about = escalation.About;
                    if (AtSpecialist(escalation.Specialist!, escalation.Key, Escalations.SpecialistText(about, escalation.Text, owners), due) is { } passed)
                    {
                        Passed(log, escalation, Escalations.Specialist, passed.Line, passed.How, passed.Note);
                    }
                }

                state = _states.Of(log);
                foreach (var escalation in escalations.Where(e => Escalations.With(state.Passes, e.Key) == Escalations.Desk))
                {
                    var told = Heard(desk.Directory);
                    var key = Escalations.DeskKey(plan, escalation.Key);
                    if (!told.Told.TryGetValue(key, out var line))
                    {
                        Tell(desk, key, Escalations.FailureKeyed(escalation.Key) ? Escalations.FailureDeskText(plan, escalation) : PassedToDesk(plan, state, escalation));
                    }
                    else if (told.Asks.Any(ask => ask.About == key) || Mend.Holds(mends, escalation.Key))
                    {
                        continue;
                    }
                    else if (told.Passed.TryGetValue(key, out var said))
                    {
                        Passed(log, escalation, Escalations.Desk, said, Escalations.Said, told.PassedWith.GetValueOrDefault(key));
                    }
                    else if ((deskAlone && TaskLock.Driver(desk.Directory) is null
                        ? Escalations.Failed
                        : Escalations.Ended(told, line, TaskLock.Driver(desk.Directory) is not null, acts: false)) is { } how)
                    {
                        Passed(log, escalation, Escalations.Desk, "", how);
                    }
                }
            }
            catch (Exception e) when (e is JsonException or SourceControlException or IOException or UnauthorizedAccessException or SalonSetupException)
            {
            }
            catch (Exception e)
            {
                PassFault ??= e;
            }
        }
    }

    /// <summary>
    /// Tells the Desk of each failure of a follow-up record, once, and writes into the record the mend that merged into
    /// the checked-out branch. The record waits on the person from the failure on, so nothing is passed on to them.
    /// Nothing is told or written while a salon branch is checked out: what a record then says is not the repository's
    /// branch's. A mend that cannot be committed is tried again at a later look.
    /// </summary>
    private void PassRecords(ConversationSettings desk)
    {
        var repository = Reading();
        var head = repository.Head();
        if (_records is not { } read || read.Commit != head)
        {
            _records = read = (head, FollowUpRecords.Read(repository, head).Records);
        }

        var failed = read.Records.Select(one => one.Record)
            .Where(record => record.Standing is { } standing && record.MendOf(standing) is null)
            .ToList();
        // A checkout on no branch has none to commit a mend on, as one on a salon branch has not.
        if (failed.Count == 0
            || Git.CheckedOutBranch() is not { } branch
            || Catalogue.IsOfAnAddress(failed[0].Address.Prefix, branch))
        {
            return;
        }

        foreach (var record in failed)
        {
            var failure = record.Standing!.Value;
            try
            {
                var merged = _waits.MendsOfRecord(record.Address, branch, Heard)
                    .FirstOrDefault(mend => mend.Commit is not null && mend.Of.Failure == failure);
                var key = Escalations.RecordKey(record.Address, failure);
                if (merged is not null)
                {
                    followUps.Mend(Git, record.Address, failure, merged.Task!, merged.Commit!);
                }
                else if (!Heard(desk.Directory).Told.ContainsKey(key))
                {
                    Tell(desk, key, Escalations.RecordDeskText(record));
                }
            }
            catch (Exception e) when (e is JsonException or SourceControlException or IOException or UnauthorizedAccessException or SalonSetupException)
            {
            }
            catch (Exception e)
            {
                PassFault ??= e;
            }
        }
    }

    /// <summary>One record for each mended failure, however many passes or processes see the merge.</summary>
    private void RecordMends(PlanLog log, IReadOnlyList<Mend> merged)
    {
        foreach (var mend in merged)
        {
            log.Append(_time, now => now.Failures.Any(failure => failure.Seq == mend.Of.Failure) && now.StepMends.All(made => made.Failure != mend.Of.Failure)
                ? new StepMended { Step = Addresses.ParseStep(mend.Of.Step)!.Value.Letter, Failure = mend.Of.Failure, Task = mend.Task!, Commit = mend.Commit! }
                : null);
        }
    }

    /// <summary>
    /// The failures that stand and have no mend on record. With no <paramref name="document"/> to judge by, only one
    /// that a revert took back is known not to stand.
    /// </summary>
    private static List<StepFailure> Unmended(PlanState state, PlanDocument? document) =>
    [
        .. (document is null
                ? state.Failures.GroupBy(failure => failure.Letter).Select(of => of.Last()).Where(failure => !failure.Reverted)
                : HumanSteps.Standing(document, state))
            .Where(failure => HumanSteps.MendOf(state, failure) is null),
    ];

    /// <summary>What the Desk is told of an escalation that was passed up to it.</summary>
    private string PassedToDesk(Address plan, PlanState state, PlanEscalation escalation)
    {
        long? mayAdd = escalation.About == Escalations.Budget && state.DeskAdded == 0
            ? Escalations.TopUp(state.Budget, Config()?.EscalationTopUp ?? EscalationConfig.DefaultTopUp)
            : null;
        var owners = state.Passes.Last(pass => pass.Key == escalation.Key && pass.From == Escalations.Owner);
        var specialists = state.Passes.LastOrDefault(pass => pass.Key == escalation.Key && pass.From == Escalations.Specialist);
        return Escalations.DeskText(plan, escalation, specialists ?? owners, mayAdd, specialists is null ? null : owners, state.Change);
    }

    /// <summary>
    /// Says in each Specialist's conversation, once each, what became of its requests to plans' owners, those of
    /// plans that have ended too, and records each request that no answer is coming to.
    /// </summary>
    private void TellRequests()
    {
        // A look for each Specialist, not for each plan, so that the looks do not grow with the plans that have ended.
        var conversations = new Dictionary<string, ConversationState>(StringComparer.Ordinal);
        foreach (var plan in Approved())
        {
            try
            {
                var log = new PlanLog(repositoryRoot, plan);
                var state = _states.Of(log);
                if (state.Requests.Any(request => Core.PlanRequests.Unsettled(state, request)))
                {
                    GiveUpRequests(plan, log, state);
                    state = _states.Of(log);
                }

                foreach (var theirs in state.Outcomes.GroupBy(outcome => state.Requests.First(request => request.Number == outcome.Request).Specialist))
                {
                    var settings = SpecialistSettings(theirs.Key);
                    if (!conversations.TryGetValue(theirs.Key, out var conversation))
                    {
                        conversations[theirs.Key] = conversation = Heard(settings.Directory);
                    }

                    foreach (var outcome in theirs)
                    {
                        var key = Core.PlanRequests.OutcomeKey(plan, outcome);
                        if (!conversation.Told.ContainsKey(key))
                        {
                            // Taken again at the next plan, with what it is told here.
                            conversations.Remove(theirs.Key);
                            Tell(settings, key, Core.PlanRequests.OutcomeText(plan, outcome));
                        }
                    }
                }
            }
            catch (Exception e) when (e is JsonException or SourceControlException or IOException or UnauthorizedAccessException or SalonSetupException)
            {
            }
        }
    }

    /// <summary>
    /// Records as unanswered what an ended plan leaves unsettled, and otherwise each open request whose owner was
    /// told of it and has had its turns on it.
    /// </summary>
    private void GiveUpRequests(Address plan, PlanLog log, PlanState state)
    {
        var ended = PlanRequests.Ended(Git, plan, state);
        bool Waited(PlanState now, PlanRequest request) => ended ? Core.PlanRequests.Unsettled(now, request) : request.Open;
        foreach (var number in ended ? state.Requests.Where(request => Waited(state, request)).Select(request => request.Number) : Silent(plan, state))
        {
            log.Append(_time, now => now.Requests.Any(request => request.Number == number && Waited(now, request))
                ? new RequestUnanswered { Request = number, Ended = ended }
                : null);
        }
    }

    /// <summary>
    /// The open requests the owner was told of, has no turn to come on and has asked nothing about. None while a
    /// pause or the provider's limit holds the owner.
    /// </summary>
    private IReadOnlyList<int> Silent(Address plan, PlanState state)
    {
        if (_pauses.On(PauseSubject.Owner(plan.ToString())) is not null)
        {
            return [];
        }

        var settings = Settings(plan);
        var conversation = ReadConversation(settings.Directory);
        if (conversation.HeldAtLimit(_time.GetUtcNow()))
        {
            return [];
        }

        var held = TaskLock.Driver(settings.Directory) is not null;
        return
        [
            .. state.Requests
                .Where(request => request.Open
                    && conversation.Told.TryGetValue(Core.PlanRequests.Key(request), out var line) && line > 0
                    && !conversation.Asks.Any(ask => ask.Requests.Contains(request.Number))
                    && Escalations.Ended(conversation, line, held) is not null)
                .Select(request => request.Number),
        ];
    }

    /// <summary>Records that the Desk could not be given a turn, so that what waits on that turn goes up without it.</summary>
    public void DeskRefused(string why) => _host.Refuse(Desk, why);

    private void Passed(PlanLog log, PlanEscalation escalation, string from, string line, string how, PassedNote? note = null, string to = "") =>
        log.Append(_time, state => state.Passes.Any(pass => pass.Key == escalation.Key && pass.From == from)
            ? null
            : new EscalationPassed { Key = escalation.Key, About = escalation.About, Text = escalation.Text, From = from, Line = line, How = how, Title = note?.Title ?? "", Suggestion = note?.Suggestion, To = to });

    private static string To(PlanEscalation escalation) => escalation.Specialist is null ? "" : Escalations.Specialist;

    /// <summary>
    /// Whether whoever calls <see cref="Pass"/> gives Specialists their turns. Where it does not, no Specialist can
    /// run, and what would wait on one goes on to the Desk.
    /// </summary>
    public bool GivesSpecialistTurns { get; set; }

    /// <summary>The Specialists the last <see cref="Pass"/> found due a turn.</summary>
    public IReadOnlyList<SpecialistDue> SpecialistsDue { get; private set; } = [];

    /// <summary>Records that a Specialist could not be given a turn, so that what waits on that turn goes up.</summary>
    public void SpecialistRefused(string name, string why) => _host.Refuse(SpecialistSettings(name), why);

    private ConversationSettings SpecialistSettings(string name) =>
        new(SpecialistRoom.Folder(dataFolder, repository, name), repositoryRoot, "", "");

    /// <summary>
    /// Puts a matter to its Specialist, telling it the first time. Gives the passing where the matter is to go on:
    /// the Specialist passed it up, its turn on it ended with nothing done or failed, or it can be given none.
    /// </summary>
    private (string Line, string How, PassedNote? Note)? AtSpecialist(string name, string key, string text, List<SpecialistDue> due)
    {
        var settings = SpecialistSettings(name);
        var conversation = ReadConversation(settings.Directory);
        if (conversation.Passed.TryGetValue(key, out var said))
        {
            return (said, Escalations.Said, conversation.PassedWith.GetValueOrDefault(key));
        }

        var held = TaskLock.Driver(settings.Directory) is not null;
        if (held || conversation.ActedOn.Contains(key))
        {
            return null;
        }

        // Held by the repository's pause, the matter waits with the Specialist. Its own pause passes it up.
        var (standing, unread) = GivesSpecialistTurns ? AsObserved(name) : default;
        if (GivesSpecialistTurns && (unread
            || _pauses.On(PauseSubject.Repository) is { } pause && (pause.Parent || standing?.Paused != true)))
        {
            if (!conversation.Told.ContainsKey(key))
            {
                Tell(settings, key, text);
            }

            return null;
        }

        if (!GivesSpecialistTurns || SpecialistTurns.Stopped(conversation) || conversation.HeldAtLimit(_time.GetUtcNow())
            || standing is null || Config() is not { } config || Spending.NewWorkRefusal(config, standing) is not null)
        {
            return ("", Escalations.Failed, null);
        }

        if (!conversation.Told.TryGetValue(key, out var line))
        {
            Tell(settings, key, text);
            conversation = ReadConversation(settings.Directory);
        }
        else if (Escalations.Ended(conversation, line, held) is { } how)
        {
            return ("", how, null);
        }

        due.Add(new SpecialistDue(name, conversation.Pending.Last().Seq, conversation.OpenTurn));
        return null;
    }

    /// <summary>A Specialist's standing as observed, null where none can be had, and whether its activations are why.</summary>
    private (SpecialistStanding? Standing, bool Unread) AsObserved(string name)
    {
        try
        {
            return (Observed().Of(name).Standing, false);
        }
        catch (SpecialistActivationException)
        {
            return (null, true);
        }
        catch (Exception e) when (e is SourceControlException or GitException or SalonSetupException)
        {
            return (null, false);
        }
    }

    /// <summary>
    /// Tells the Desk, once each, of the matters a Specialist raised itself with `pass_up` and no task. It is given a
    /// turn on them as on any news; one raised while its turn runs is told now and answered at its next.
    /// </summary>
    private void PassSpecialistGaps(ConversationSettings desk)
    {
        var folder = Path.Combine(dataFolder, SpecialistRoom.FolderName, repository);
        if (!Directory.Exists(folder))
        {
            return;
        }

        foreach (var directory in Directory.GetDirectories(folder).Order(StringComparer.Ordinal))
        {
            try
            {
                var name = Path.GetFileName(directory);
                var conversation = Heard(directory);
                foreach (var (key, line) in conversation.Passed.Where(p => p.Key.StartsWith(Escalations.GapKeys, StringComparison.Ordinal)).OrderBy(p => p.Key, StringComparer.Ordinal))
                {
                    var told = Escalations.GapDeskKey(name, key);
                    if (!Heard(desk.Directory).Told.ContainsKey(told))
                    {
                        Tell(desk, told, Escalations.GapDeskText(name, line, conversation.PassedWith.GetValueOrDefault(key)?.Title ?? ""));
                    }
                }
            }
            catch (Exception e) when (e is JsonException or IOException or UnauthorizedAccessException)
            {
            }
        }
    }

    /// <summary>
    /// The route of a Specialist's task of no plan: its Specialist, then the Desk. The task itself waits on the
    /// person all the while, so nothing more is recorded once the Desk is told.
    /// </summary>
    private void PassSpecialistTasks(ConversationSettings desk, List<SpecialistDue> due)
    {
        if (!File.Exists(Path.Combine(dataFolder, SpecialistActivations.FileName)))
        {
            return;
        }

        try
        {
            foreach (var id in Archive.TaskIds())
            {
                // Taken before the read, so that a line written meanwhile is seen at the next look.
                var log = new FileInfo(Archive.Events(id).Path);
                (long, DateTime)? stamp = log.Exists ? (log.Length, log.LastWriteTimeUtc) : null;
                if (stamp is not null && _noMatter.TryGetValue(id, out var left) && left == stamp)
                {
                    continue;
                }

                if (SpecialistMatters.Waiting(Archive, id, out var read) is not { Plan: false } matter)
                {
                    if (read && stamp is { } taken)
                    {
                        _noMatter[id] = taken;
                    }

                    continue;
                }

                var key = Escalations.SpecialistKeys + Owner.TaskKey(matter.Task);
                if (Heard(desk.Directory).Told.ContainsKey(key))
                {
                    continue;
                }

                var (about, text) = (matter.Task.Reference, Core.Desk.Report(matter.Task));
                if (AtSpecialist(matter.Task.Specialist!, key, Escalations.SpecialistText(about, text, null), due) is { } passed)
                {
                    var pass = new EscalationPass(key, about, text, Escalations.Specialist, passed.Line, passed.How);
                    Tell(desk, key, Escalations.SpecialistDeskText(about, text, pass));
                }
            }
        }
        catch (Exception e) when (e is JsonException or SourceControlException or IOException or UnauthorizedAccessException or SalonSetupException)
        {
        }
    }
}
