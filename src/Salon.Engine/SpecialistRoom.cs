using System.Globalization;
using System.Text;
using Salon.Core;
using Salon.Providers;
using Salon.SourceControl;

namespace Salon.Engine;

/// <summary>A Specialist that has a matter to answer, and what tells one such state of its conversation from the next.</summary>
/// <param name="OpenTurn">The turn its log has as under way though no process holds the conversation; null when none is.</param>
public sealed record SpecialistDue(string Name, long UpTo, int? OpenTurn);

/// <summary>A Specialist's task that stopped, and whether it is a plan's.</summary>
internal sealed record SpecialistMatter(TaskView Task, bool Plan);

internal static class SpecialistMatters
{
    /// <summary>The task as a matter for its Specialist; null where no Specialist commissioned it or it has not stopped.</summary>
    public static SpecialistMatter? Waiting(TaskArchive archive, string taskId) => Waiting(archive, taskId, out _);

    /// <param name="whole">Whether the task could be read, so that null stands until its log moves.</param>
    public static SpecialistMatter? Waiting(TaskArchive archive, string taskId, out bool whole)
    {
        whole = false;
        try
        {
            var read = archive.Events(taskId).ReadFrom(0);
            if (read.Problem is not null)
            {
                return null;
            }

            if (TaskState.Fold(read.Events) is not { Specialist: not null } state)
            {
                whole = true;
                return null;
            }

            var task = TaskView.Build(taskId, archive.Workflow(taskId), read.Events, weights: ConfigLoader.TryWeights(archive.Root))
                with { DrivenBy = archive.DrivenBy(taskId) };
            whole = true;
            return Owner.Escalated(task) ? new(task, state.Plan is not null) : null;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or System.Text.Json.JsonException)
        {
            return null;
        }
    }
}

/// <summary>
/// One active Specialist as the engine sees it: where its conversation and notes are kept on the machine, what a
/// session of it is told, and its tools. No turn is given without first asking
/// <see cref="SpendingLimit.NewWorkRefusal"/>.
/// </summary>
public sealed class SpecialistRoom
{
    public const string FolderName = "specialists";

    private readonly TimeProvider _time;
    private readonly SpecialistListeners _listeners;
    private readonly IRepository _repository;
    private readonly ISourceControl _sourceControl;
    private readonly SpecialistDispatch _dispatch;

    private readonly string _dataFolder;
    private readonly string _repositoryKey;
    private readonly SalonConfig? _config;
    private readonly SpecialistLaunching? _launching;
    private readonly SpendingLimit _spending;
    private readonly CatalogueFactory _catalogues;
    private readonly PauseChecks _pauses;
    private readonly RoomBoard _board;
    private readonly BranchReading _branches;
    private readonly LandedWork _landedWork;
    private readonly LandedPieces _landedPieces;
    private readonly RoomReading _reading;
    private readonly ProposalWaits _waits;
    private readonly SampleDraws _samples;
    private readonly IReadOnlyList<string> _workflows;

    /// <exception cref="SalonSetupException">Nothing may run on the Specialist on this machine.</exception>
    /// <param name="workflows">The repository's workflows by name, which it may propose, whatever its grant.</param>
    internal SpecialistRoom(
        string dataFolder, string repository, string repositoryRoot, string name, IReadOnlyList<string> workflows, string model, ISourceControl sourceControl,
        TimeProvider time, SalonConfig? config, SpecialistLaunching? launching, SpendingLimit spending, CatalogueFactory catalogues,
        PauseChecks pauses, LandedWork landedWork, LandedPieces landedPieces, RepositoryReader lastCommit, ProposalWaits waits, SampleDraws samples)
    {
        _workflows = workflows;
        _samples = samples;
        _waits = waits;
        _pauses = pauses;
        _catalogues = catalogues;
        _landedWork = landedWork;
        _landedPieces = landedPieces;
        _dataFolder = dataFolder;
        _repositoryKey = repository;
        _config = config;
        _launching = launching;
        _spending = spending;
        _time = time;
        var opened = SourceRepositories.OpenOrThrow(sourceControl, repositoryRoot);
        var standing = new SpecialistActivations(dataFolder).Look(opened, name);
        if (standing.Effective is not { } grant)
        {
            throw new SalonSetupException(SetupError.NothingToActOn, NothingRuns(standing));
        }

        Name = grant.Definition.Name;
        var folder = Folder(dataFolder, repository, Name);
        var head = opened.Head();
        var plans = opened.ListFilesAt(head, Plans.Folder)
            .Where(path => path.EndsWith(".md", StringComparison.OrdinalIgnoreCase) && !PlanFiles.IsFinished(path) && !PlanFiles.IsDeclined(path))
            .Where(path => SpecialistAgent.Holds(opened.ReadFileAt(head, path)?.TrimStart('﻿') ?? "", Name))
            .Order(StringComparer.Ordinal)
            .ToList();
        var checkout = opened.MainRootFolder;
        _listeners = new SpecialistListeners(dataFolder, time);
        _repository = opened;
        _sourceControl = sourceControl;
        var feedback = new FeedbackStore(dataFolder, time);
        _reading = new RoomReading(
            TaskArchive.OfMain(opened), feedback, new FeedbackStanding(feedback, lastCommit, landedWork),
            new ListedRepository(repository, repositoryRoot), config, BoardAgent.Specialist(Name));
        _dispatch = new SpecialistDispatch(folder, Name, opened, launching, time, () => _spending.StandingRefusal(Name), () => _board!.Untold());
        var listening = _listeners.Inspect(opened, Name).Rules;
        var sources = new SpecialistSources(opened, folder, grant.Definition.Sources);
        _board = new RoomBoard(
            dataFolder, repository, folder, BoardAgent.Specialist(Name), time,
            () => (_config ?? ConfigLoader.Load(checkout)).Board, () => _repository);
        _branches = new BranchReading(folder, () => _repository);
        string? Told(ConversationState state) =>
            DeskRoom.Joined(sources.Told(state), _board.Told(state), CurrentPlans.Progress(checkout, () => _repository, own: null));
        var (writes, shapes) = DeskRoom.Known(checkout, workflows, config);
        Settings = new ConversationSettings(
            folder, checkout, model,
            SpecialistAgent.Standing(
                repository, checkout, grant, listening, plans, NotesText(folder), SpecialistIcon.Read(folder),
                WorkflowsTold(checkout, grant.Definition.Workflows), SpecialistAgent.Proposing(workflows, writes, shapes, config)),
            config?.CompressAt, Aside: Told, Opening: state => DeskRoom.Joined(Told(state), Waiting(state)))
        {
            Effort = config is null ? null : ModelSelection.ConversationModel(config, "specialist")?.Effort,
            TellsStillWaiting = true,
            TurnSucceeded = _board.TurnSucceeded,
        };
    }

    /// <summary>What a session that begins is told still waits of the Specialist's own, as salon's records have it.</summary>
    private string? Waiting(ConversationState state) => SpecialistAgent.Waiting(
        state,
        new SpecialistEvents(_dataFolder, _landedWork).WaitsOf(_repository, Name),
        AskedChanges());

    /// <summary>Each change the Specialist asked of a plan's owner that is not yet decided.</summary>
    private List<(Address Plan, PlanRequest Request)> AskedChanges()
    {
        var found = new List<(Address, PlanRequest)>();
        var runs = Path.Combine(_repository.MainRootFolder, PlanRuns.Folder);
        foreach (var folder in Directory.Exists(runs) ? Directory.GetDirectories(runs) : [])
        {
            if (Addresses.Parse(Path.GetFileName(folder)) is not { Kind: Addresses.Plan } plan)
            {
                continue;
            }

            try
            {
                var state = new PlanLog(_repository.MainRootFolder, plan).State();
                found.AddRange(state.Requests
                    .Where(request => string.Equals(request.Specialist, Name, StringComparison.OrdinalIgnoreCase) && Core.PlanRequests.Unsettled(state, request))
                    .Select(request => (plan, request)));
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException or System.Text.Json.JsonException)
            {
                // A plan whose log cannot be read is left out, and holds back no turn.
            }
        }

        return found;
    }

    /// <summary>Why a Specialist with no grant in effect can be run or said nothing.</summary>
    public static string NothingRuns(SpecialistStanding standing) =>
        !standing.Archived && standing.Active
            ? standing.CannotRun()!
            : $"Nothing may run on the Specialist {standing.Name} on this machine. It is {(standing.Archived ? "archived" : "not active")}.";

    /// <summary>
    /// Why a turn asked for now would not be taken, or null: a turn is under way, or <see cref="TakeTurnAsync"/> would hold
    /// it back. For one that starts the turn in a process of its own, which answers before it knows. Writes nothing.
    /// </summary>
    public static string? Withheld(
        string dataFolder, string repositoryKey, IRepository repository, string name, Func<string?> refusal, DateTimeOffset now)
    {
        var folder = Folder(dataFolder, repositoryKey, name);
        var paused = new SpecialistActivations(dataFolder).Look(repository, name).Paused;
        return HeldBack(name, paused, ConversationHost.Read(folder), retry: false, refusal, now)
            ?? (TaskLock.Driver(folder) is null ? null : "A turn is under way, and the next one answers it.");
    }

    public static string? HeldBack(string name, bool paused, ConversationState conversation, bool retry, Func<string?> refusal, DateTimeOffset now)
    {
        if (paused)
        {
            return $"{name} is paused. What waits for it is kept.";
        }

        if (!retry && SpecialistTurns.Stopped(conversation))
        {
            return $"The last turn of {name} failed or was refused. It waits to be retried.";
        }

        if (refusal() is { } refused)
        {
            return refused;
        }

        return SpecialistTurnLine.HeldUntil(conversation, now) is { } held ? $"{name} is held at the provider's usage limit {held}." : null;
    }

    /// <summary>The granted workflows as the repository has them. A workflow that cannot be read is told by its name alone, as not known.</summary>
    private static IReadOnlyList<SpecialistAgent.WorkflowTold> WorkflowsTold(string checkout, IReadOnlyList<string> names) =>
    [
        .. names.Select(name => DeskRoom.ReadNamed(checkout, name) is { } workflow
            ? new SpecialistAgent.WorkflowTold(
                name, Templates.Names.Contains(name), Desk.Shape(workflow),
                [.. workflow.Steps.Where(s => s.Kind == StepKind.Author).SelectMany(s => s.WriteScope).Distinct(StringComparer.Ordinal)])
            : new SpecialistAgent.WorkflowTold(name, Templates.Names.Contains(name), null, null)),
    ];

    /// <summary>The name as the definition writes it.</summary>
    public string Name { get; }

    public ConversationSettings Settings { get; }

    /// <summary>
    /// Where a Specialist's conversation and notes are kept. The repository's key and the name are its whole identity,
    /// so they outlast any change to the definition. Names that differ only in case are one.
    /// </summary>
    public static string Folder(string dataFolder, string repository, string name) =>
        Path.Combine(dataFolder, FolderName, repository, name.ToLowerInvariant());

    /// <summary>The folder of each of a repository's Specialists that has one, found without reading the activations, which writes.</summary>
    public static IEnumerable<string> Folders(string dataFolder, string repository)
    {
        var all = Path.Combine(dataFolder, FolderName, repository);
        return Directory.Exists(all) ? Directory.EnumerateDirectories(all) : [];
    }

    /// <summary>
    /// Gives the Specialist one turn on what was said to it, a matter salon told it of counting as a word of the
    /// person's does. False where there is nothing to answer. Refused, and recorded as that, where it may start no work.
    /// </summary>
    public Task<bool> RunTurnAsync(ConversationHost host, CancellationToken cancellationToken = default) =>
        host.RunTurnAsync(
            Settings, Tools(host), cancellationToken, first: () => { },
            refusal: Refusal,
            wakes: () => SpecialistTurns.Waiting(ConversationHost.Read(Settings.Directory), []),
            prepare: _branches.Turn);

    /// <summary>
    /// Records the person's request that the Specialist hand over, with their words about what to keep; its next turn
    /// takes it. Null where it was recorded, and otherwise why not, with nothing recorded. Gives no turn.
    /// </summary>
    public string? AskHandover(ConversationHost host, string keep) => HandoverMoves.Ask(host, Settings, _time, keep, () => Withheld(
        _dataFolder, _repositoryKey, _repository, Name, () => _pauses.On(PauseSubject.Specialist(Name))?.Why ?? Refusal(), _time.GetUtcNow()));

    /// <summary>
    /// Gives the one turn that answers everything now waiting: the reasons its listeners heard, what the person said
    /// and the matters salon told it of. What arrives during the turn waits for the next. The reasons are dropped only
    /// once a turn that was told of them has succeeded, so one that is cut off or fails keeps them.
    /// </summary>
    /// <param name="retry">The person asks for the turn, also after one that failed or was refused.</param>
    /// <returns>Why no turn may be given while everything waits, or null.</returns>
    /// <exception cref="SalonSetupException">A turn of this Specialist is already under way.</exception>
    public async Task<string?> TakeTurnAsync(ConversationHost host, bool retry = false, CancellationToken cancellationToken = default)
    {
        var events = new SpecialistEvents(_dataFolder, _landedWork);
        events.HearFeedback(_repository, Name, _repositoryKey, _time.GetUtcNow());
        var scan = events.Rescan(_repository, Name);
        _samples.Start(_dataFolder, _repository, events.Read(_repository, Name));
        var paused = new SpecialistActivations(_dataFolder).Look(_repository, Name).Paused;
        var before = ConversationHost.Read(Settings.Directory);
        if (!paused)
        {
            Settle(events, before, scan.Reasons);
        }

        // A parent's pause holds the turn here and not in Refusal, which would record it as refused.
        if (HeldBack(Name, paused, before, retry, () => _pauses.On(PauseSubject.Specialist(Name))?.Why ?? Refusal(), _time.GetUtcNow()) is { } held)
        {
            // A pause keeps a request for a hand-over waiting, as it keeps what was said. A refusal is the end of its one turn.
            if (before.HandoverRequest is { } request && !paused && _pauses.On(PauseSubject.Specialist(Name)) is null)
            {
                // A turn under way has the request, or is about to take it, and ends it itself.
                host.RecordIf(
                    Settings, state => state.HandoverRequest?.Seq == request.Seq && TaskLock.Driver(Settings.Directory) is null,
                    new HandoverUnmade { Why = held });
            }

            return held;
        }

        // Now that a turn may be given, and before it is asked whether anything waits.
        _samples.Draw(_dataFolder, _repository, events.Read(_repository, Name));
        var stopped = SpecialistTurns.Stopped(before);

        // A turn that did not end well may have dispatched tasks it never heard of: what is recorded is set
        // against the tasks before the Specialist is asked again.
        var dispatched = stopped || before.OpenTurn is not null || before.Cut ? await _dispatch.ReconcileAsync(cancellationToken) : "";
        long? taken = null;
        var sample = false;

        // Judged as the turn begins: until then a reason may join the batch, or the person say something. A sample
        // needs little of the talk, so a large session that is no longer kept is not worth reading again for one.
        var settings = Settings with
        {
            RenewFrom = 40_000,
            SaidAndDecided = true,
            RenewsWhere = told => sample && taken is { } batch && told.Pending.ToList() is [var only]
                && told.Told.GetValueOrDefault(SpecialistTurns.BatchKey(batch)) == only.Seq,
        };
        await host.RunTurnAsync(
            settings, Tools(host), cancellationToken,
            first: () =>
            {
                Settle(events, ConversationHost.Read(Settings.Directory), events.Rescan(_repository, Name).Reasons);
                var told = ConversationHost.Read(Settings.Directory).Told;
                if (events.Take(_repository, Name, HighestBatch(told.Keys)) is { } batch)
                {
                    taken = batch.Number;
                    sample = batch.Reasons.All(r => r.Matches.All(m => m.Sample is not null));
                    var key = SpecialistTurns.BatchKey(batch.Number);
                    if (!told.ContainsKey(key))
                    {
                        var line = host.Say(Settings, ConversationState.Salon, SpecialistTurns.Say(batch, ForksAbout()));
                        host.Record(Settings, new OwnerTold { Key = key, Line = line });
                    }
                }

                if (dispatched.Length > 0)
                {
                    host.Say(Settings, ConversationState.Salon, $"Your last turn did not end well. Your dispatches stand so:\n{dispatched}");
                }
            },
            refusal: Refusal,
            wakes: () => retry || SpecialistTurns.Waiting(ConversationHost.Read(Settings.Directory), events.Rescan(_repository, Name).Reasons),
            prepare: _branches.Turn);
        if (taken is { } number)
        {
            Settle(events, ConversationHost.Read(Settings.Directory), [new SpecialistReason(0, false, []) { Batch = number }]);
        }

        return null;
    }

    private string? Refusal()
    {
        var config = _config ?? ConfigLoader.Load(_repository.MainRootFolder);
        return config.NoProvider() ?? UnfitModel.Refusal(ModelSelection.UnfitForRole(config, ModelSelection.ConversationProvider(config, "specialist")!, "specialist")) ?? _spending.NewWorkRefusal(config, Name);
    }

    /// <summary>The tasks that the open forks of this checkout are about, each with its fork and the address that names it.</summary>
    private IReadOnlyList<(string Fork, string Address, string Task)> ForksAbout()
    {
        try
        {
            var told = ConversationHost.Read(Settings.Directory).ToldTo(GateSources.CheckoutOf(_repository.MainRootFolder));
            return
            [
                .. told.Forks.Where(fork => fork.Open).SelectMany(fork => fork.Put.About
                    .Select(address => (fork.Put.Id, address, _waits.TaskOf(address, told.Proposals)))
                    .Where(about => about.Item3 is not null)
                    .Select(about => (about.Id, about.address, about.Item3!))),
            ];
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or System.Text.Json.JsonException)
        {
            return [];
        }
    }

    /// <summary>The highest number of a batch among the keys of what was told, or 0.</summary>
    internal static long HighestBatch(IEnumerable<string> told)
    {
        var prefix = SpecialistTurns.BatchKey(0)[..^1];
        return told
            .Select(key => key.StartsWith(prefix, StringComparison.Ordinal)
                && long.TryParse(key.AsSpan(prefix.Length), NumberStyles.None, CultureInfo.InvariantCulture, out var number) ? number : 0)
            .DefaultIfEmpty()
            .Max();
    }

    /// <summary>Drops the batch that a successful turn has answered, also where salon stopped before it could.</summary>
    private void Settle(SpecialistEvents events, ConversationState conversation, IReadOnlyList<SpecialistReason> reasons)
    {
        if (reasons.FirstOrDefault(r => r.Batch is not null)?.Batch is { } batch
            && conversation.Told.TryGetValue(SpecialistTurns.BatchKey(batch), out var line) && line <= conversation.AnsweredUpTo)
        {
            events.Handled(_repository, Name, batch);
        }
    }

    /// <summary>
    /// Records the person's answer to a question or choice the Specialist put, and tells it as the person's word, so that it
    /// earns a turn. An answer given during a turn is told at the next, and starts no second turn.
    /// </summary>
    public (bool Done, string Message) Answer(ConversationHost host, string id, string? option, string? text) =>
        ForkAnswers.Record(host, Settings, id, option, text, ConversationState.Human);

    /// <summary>The Specialist's tools for one turn.</summary>
    public IStepTools Tools(ConversationHost host) => new SpecialistTools(this, host);

    private DeskNotes Notes(string folder) => DeskNotes.OfSpecialist(folder, Name, _time);

    private string NotesText(string folder)
    {
        try
        {
            var notes = Notes(folder);
            return notes.Read().Count == 0 ? "" : notes.Render(DeskRoom.NotesLimit);
        }
        catch (DeskNotesException e)
        {
            return $"Your notes could not be read: {e.Message.ReplaceLineEndings(" ")}";
        }
    }

    /// <summary>The definition of the grant in effect. Asked at each use, as it may be narrowed while a session is under way.</summary>
    private SpecialistDefinition? Granted() =>
        new SpecialistActivations(_dataFolder).Look(_repository, Name).Effective?.Definition;

    private sealed class SpecialistTools(SpecialistRoom room, ConversationHost host) : IStepTools
    {
        public IReadOnlyList<string> Names
        {
            get
            {
                var granted = room.Granted();
                var reads = granted?.Reads ?? [];
                return
                [
                    .. SpecialistAgent.Tools,
                    .. granted?.Samples is null ? Array.Empty<string>() : [SpecialistAgent.LandedChanges],
                    .. reads.Contains(SpecialistDefinition.ReadsFriction) ? [Desk.ListFriction] : Array.Empty<string>(),
                    .. reads.Contains(SpecialistDefinition.ReadsFeedback) && room._reading.FeedbackRefusal() is null ? Desk.FeedbackTools : [],
                ];
            }
        }

        public async Task<ToolCallResult> CallAsync(string tool, IReadOnlyList<string> select, CancellationToken cancellationToken)
        {
            var given = string.Join(" | ", select.Select(s => s.ReplaceLineEndings(" ")));
            host.Record(room.Settings, new TurnToolCall
            {
                Turn = ConversationHost.Read(room.Settings.Directory).OpenTurn ?? 0,
                Name = tool.Length <= 40 ? tool : tool[..40],
                Input = given.Length <= 500 ? given : given[..500],
            });
            if (BoardTools.All.Contains(tool))
            {
                return room._board.Call(tool, select);
            }

            if (BranchTools.All.Contains(tool))
            {
                return room._branches.Call(tool, select, cancellationToken);
            }

            if (tool == Desk.ListFriction || Desk.FeedbackTools.Contains(tool))
            {
                return Read(tool, select);
            }

            if (tool == SpecialistAgent.LandedChanges && select.Count == 2)
            {
                return Landed(select[0].Trim(), select[1]);
            }

            if (tool == SpecialistAgent.StartTask && select.Count == 4)
            {
                var (done, message) = await room._dispatch.DispatchAsync(select[0], select[1], select[2], select[3] == "yes", cancellationToken);
                return done ? new(message, null) : Refused(message);
            }

            if (tool == Escalations.Tool && select.Count is 2 or 4)
            {
                return PassUp(select[0], select[1], select.Count == 4 ? select[2] : "", select.Count == 4 ? select[3] : "");
            }

            if (tool == Owner.RetryTask && select.Count == 3)
            {
                return await RetryAsync(select[0], select[1], select[2], cancellationToken);
            }

            if (tool == Questions.Ask && select.Count is >= 3 and <= 6)
            {
                return Put(Questions.Ask, select);
            }

            if (tool == Questions.Choose && select.Count is >= 5 and <= 9)
            {
                return Put(Questions.Choose, select);
            }

            // In the Desk's order, as the one tool sends it: the five a call always has, then each given up to the last.
            if (tool == Desk.ProposeTask && select.Count is >= 5 and <= 14)
            {
                return ProposeTask(select);
            }

            if (tool == Core.PlanRequests.Ask && select.Count == 2)
            {
                return AskChange(select[0].Trim(), select[1]);
            }

            if (tool == SpecialistAgent.Withdraw && select.Count == 2)
            {
                var (done, why) = ForkAnswers.Withdraw(host, room.Settings, new ForkWithdrawn { Id = select[0], By = ForkWithdrawn.Specialist, Reason = select[1] });
                return done ? new("Withdrawn. It no longer waits on the user.", null) : Refused(why);
            }

            if (Recommendable.Tools.Contains(tool))
            {
                return new RoomRecommending(TaskArchive.OfMain(room._repository), room._sourceControl, room._config, room._dataFolder, room._repositoryKey, room.Name)
                    .Call(tool, select, e => host.Record(room.Settings, e));
            }

            return tool switch
            {
                SpecialistAgent.OwnTasks when select.Count == 0 => new(room._dispatch.Own(), null),
                Desk.Note when select.Count is 2 or 3 =>
                    DeskRoom.KeepNote(room.Notes(room.Settings.Directory), select[0], select[1], select.Count == 3 ? select[2] : "", _ => null),
                SpecialistListening.Tool when select.Count == 6 => Listeners(select),
                SpecialistAgent.WaitOnTask when select.Count == 2 => WaitOn(select[0], drop: select[1].Length > 0),
                SpecialistAgent.SetIcon when select.Count == 1 => KeepIcon(select[0]),
                Desk.HandOver when select is [{ } note] => HandoverMoves.HandOver(host, room.Settings, note, onRequest: true),
                Desk.HandOver or Desk.Note or SpecialistListening.Tool or SpecialistAgent.StartTask or SpecialistAgent.OwnTasks or SpecialistAgent.WaitOnTask or Escalations.Tool or Owner.RetryTask
                    or Questions.Ask or Questions.Choose or SpecialistAgent.Withdraw or Desk.ProposeTask or Core.PlanRequests.Ask or SpecialistAgent.SetIcon
                    or SpecialistAgent.LandedChanges =>
                    Refused("That is not how this tool is called."),
                _ => Refused("There is no such tool."),
            };
        }

        private static ToolCallResult Refused(string why) => new($"Refused: {why}", null, Refused: true);

        /// <summary>One of the tools that read feedback or friction, where the grant reads it.</summary>
        private ToolCallResult Read(string tool, IReadOnlyList<string> select)
        {
            var reading = tool == Desk.ListFriction ? SpecialistDefinition.ReadsFriction : SpecialistDefinition.ReadsFeedback;
            return room.Granted()?.Reads.Contains(reading) != true
                ? Refused($"Your grant does not read {reading}.")
                : room._reading.Call(tool, select) ?? Refused("That is not how this tool is called.");
        }

        /// <summary>
        /// One part of the diff of what was landed by that merge commit, where the grant has samples. Only a recorded
        /// landing is answered, so that no other history is read.
        /// </summary>
        private ToolCallResult Landed(string commit, string part)
        {
            if (room.Granted()?.Samples is null)
            {
                return Refused("Your grant has no samples.");
            }

            try
            {
                var pieces = room._landedPieces.At(room._repository, commit);
                if (pieces.Count == 0)
                {
                    return Refused("No landing with changes to read has that merge commit. Give the merge commit of a task or a plan that salon landed, as its full id.");
                }

                var changes = new StringBuilder();
                foreach (var piece in pieces)
                {
                    if (room._repository.ReadDiff(piece.From, piece.To) is not { } diff)
                    {
                        return Refused("The changes of that landing could not be read.");
                    }

                    if (pieces.Count > 1)
                    {
                        changes.Append($"{piece.Address} {piece.Title.ReplaceLineEndings(" ")}".TrimEnd()).Append('\n');
                    }

                    changes.Append(diff);
                }

                _ = int.TryParse(part, NumberStyles.None, CultureInfo.InvariantCulture, out var number);
                return StepFiles.Page(changes.ToString(), number, Desk.ChangesLimit, "This diff");
            }
            catch (Exception e) when (e is SourceControlException or IOException or UnauthorizedAccessException)
            {
                return Refused($"The changes of that landing could not be read: {e.Message}");
            }
        }

        private ToolCallResult AskChange(string plan, string words)
        {
            try
            {
                var (number, refusal) = PlanRequests.Ask(room._repository, room._time, room.Name, plan, words);
                return refusal is not null
                    ? Refused(refusal)
                    : new ToolCallResult($"Recorded as request {number} of plan {plan}. Its owner is told of it and answers it.", 0);
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException or System.Text.Json.JsonException or Salon.SourceControl.SourceControlException)
            {
                return Refused($"The request could not be recorded: {e.Message}");
            }
        }

        private const int MostSources = 20;

        /// <summary>The arguments of the Desk's tool that a Specialist may not give, each with why, in their order after `steps`.</summary>
        private static readonly string[] DesksAlone =
        [
            "A Specialist's task builds no steps of a plan, so leave out `builds`. The Desk proposes that.",
            "A Specialist's task rewrites no plan, so leave out `rewrites`. The Desk proposes that.",
            "A task a Specialist proposes runs on the repository's models, so leave out `stepModels`.",
            "A Specialist's task splits or rewrites no plan, so leave out `reshapes`.",
            "A Specialist's proposal waits on no other work, so leave out `after`. Propose it once that work has merged.",
            "A Specialist adds no right to a workflow's steps, so leave out `rights`.",
            "A Specialist's task mends no failed step or follow-up, so leave out `mends`. The Desk proposes that.",
        ];

        /// <summary>
        /// A task of any of the repository's workflows, or of one assembled for it, put to the person as the Desk's proposals are.
        /// The grant does not bound it, as the person decides it. A planning task's brief carries the line that makes the plan the Specialist's, and approval adds
        /// it again where the person's change took it out.
        /// </summary>
        private ToolCallResult ProposeTask(IReadOnlyList<string> select)
        {
            var (name, description, workflow, budget, why) = (select[0].Trim(), select[1].Trim(), select[2].Trim(), select[3].Trim(), select[4].Trim());
            var writes = select.Count > 5 ? select[5] : "";
            var steps = select.Count > 6 ? select[6] : "";
            var withheld = DesksAlone.Where((_, at) => select.Count > 7 + at && !string.IsNullOrWhiteSpace(select[7 + at])).ToList();
            if (withheld.Count > 0)
            {
                return Refused(string.Join(' ', withheld));
            }

            var assembling = !string.IsNullOrWhiteSpace(steps);
            if (workflow.Length == 0 && !assembling)
            {
                workflow = SpecialistAgent.PlanWorkflow;
            }

            if (!assembling && !room._workflows.Contains(workflow))
            {
                return Refused($"'{Desk.Brief(workflow)}' is not a workflow of this repository. There are: {string.Join(", ", room._workflows)}.");
            }

            if (description.Length == 0)
            {
                return Refused("Say what the task is to do.");
            }

            if (TaskNames.NameRefusal(name) is { } unnamed)
            {
                return Refused($"{unnamed} Give the task a name of a few plain words, at most {TaskNames.Longest} characters.");
            }

            long tokens = 0;
            if (budget.Length > 0 && !long.TryParse(budget, NumberStyles.None, CultureInfo.InvariantCulture, out tokens))
            {
                return Refused("A budget is a whole number of weighted tokens, or left out for the repository's own.");
            }

            var root = room._repository.MainRootFolder;
            Workflow? assembled = null;
            Workflow? named = null;
            // The named workflow as read, also where the proposal does not keep it.
            Workflow? asRead = null;
            if (assembling)
            {
                (assembled, var unrunnable) = DeskRoom.Assemble(steps, workflow, room._config, room._workflows);
                if (unrunnable is not null)
                {
                    return Refused(unrunnable);
                }

                workflow = Assembly.Id;
            }
            else
            {
                named = asRead = DeskRoom.ReadNamed(root, workflow);
                if (room._config is { } config && named is not null)
                {
                    var (bound, refused) = DeskRoom.BindNamed(named, config);
                    if (refused is not null)
                    {
                        return Refused(refused);
                    }

                    named = bound;
                }
                else if (named?.Steps.Any(s => s.Rights is { Count: > 0 }) != true)
                {
                    // Kept without a configuration only where the person must be shown its rights.
                    named = null;
                }
            }

            // The Desk gets a turn only at the gates of its own tasks, so such a gate here would promise a turn that never comes.
            if ((assembled ?? asRead)?.Steps.FirstOrDefault(s => s.GoesToDesk) is { } desks)
            {
                return Refused($"The gate `{desks.Id}` goes to the Desk. In a task that a Specialist proposes, every gate goes to the person. "
                    + (assembling ? "Leave `goesTo` out." : "Choose another workflow, or assemble one with `steps`."));
            }

            var check = DeskRoom.CheckWrites(room._sourceControl, root, room._config, room._workflows, writes, description, workflow, assembled ?? asRead);
            if (check.Refusal is { } unfit)
            {
                if (check.Outside.Count + check.Protected.Count + check.Uncommitted.Count > 0)
                {
                    var turn = ConversationHost.Read(room.Settings.Directory).OpenTurn ?? 0;
                    host.Record(room.Settings, new ProposalRefused { Turn = turn, Name = name, Outside = check.Outside, Protected = check.Protected, Uncommitted = check.Uncommitted });
                }

                return Refused(unfit);
            }

            // Last, once nothing else can refuse the call: a number given is not given again.
            string id;
            string? uncommitted;
            try
            {
                (var minted, uncommitted) = DeskRoom.MintProposalAddress(room._catalogues, room._repository.MainRootFolder, room._config, ConversationHost.Read(room.Settings.Directory));
                id = minted.ToString();
            }
            catch (Exception e) when (e is SalonSetupException or CatalogueException or SourceControlException or IOException or UnauthorizedAccessException)
            {
                return Refused($"The proposal could not be given an address: {e.Message}");
            }

            host.Record(room.Settings, new TaskProposed { Id = id, Name = name, Description = SpecialistAgent.ProposedBrief(workflow, description, room.Name), Workflow = workflow, Assembled = assembled, Named = named, Budget = tokens, Why = why, Writes = check.Entries });
            var notes = check.Notes.Count == 0 ? "" : $"\n{string.Join('\n', check.Notes.Select(n => $"- {n}"))}";
            return new($"Put to the user as proposal {id}. Nothing has started. You will be told at a later turn whether they approved it, changed it or turned it down, which gives you a turn.{(uncommitted is null ? "" : $" {uncommitted}")}{notes}", null);
        }

        /// <summary>A question or a fork, put to the person in the Specialist's own conversation as the Desk's forks are.</summary>
        private ToolCallResult Put(string tool, IReadOnlyList<string> select)
        {
            static string Clean(string text) => text.ReplaceLineEndings("\n").Trim();
            var asking = tool == Questions.Ask;
            // The sources, what it is about, the work it holds and a fork's blocks follow its words, as far as given.
            var sourced = asking ? 3 : 5;
            string After(int at) => select.Count > sourced + at ? select[sourced + at] : "";
            var sources = After(0)
                .ReplaceLineEndings("\n").Split('\n', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries).ToList();
            if (sources.Count > MostSources || sources.Any(s => s.Length > Questions.Longest || s.Any(c => char.IsControl(c))))
            {
                return Refused($"Name at most {MostSources} sources, one to a line, each at most {Questions.Longest} characters.");
            }

            ForkPut put;
            if (asking)
            {
                var (question, background, blocks) = (Clean(select[0]), Clean(select[1]), Clean(select[2]));
                if (Questions.AskRefusal(question, background, blocks, mayBlockNothing: true) is { } unfit)
                {
                    return Refused(unfit);
                }

                put = new ForkPut { Id = "", Fork = question, Options = [], Background = background, Blocks = blocks, Sources = sources };
            }
            else
            {
                var (fork, why, stake) = (Clean(select[0]), Clean(select[3]), Clean(select[4]));
                var lifted = Clean(select[2]).ToLowerInvariant() is { Length: > 0 } letter ? letter : null;
                var (taken, refusal) = Questions.Fork(fork, select[1], lifted, why, stake);
                if (taken is null)
                {
                    return Refused(refusal!);
                }

                var blocks = Clean(After(3));
                // The fork's words passed above, so only what it blocks can be refused here.
                if (blocks.Length > 0 && Questions.AskRefusal(fork, "", blocks) is { } unfitBlocks)
                {
                    return Refused(unfitBlocks);
                }

                put = new ForkPut { Id = "", Fork = fork, Options = taken, Elevated = lifted, Why = why, Stake = stake, Blocks = blocks, Sources = sources };
            }

            try
            {
                var checkout = GateSources.CheckoutOf(room._repository.MainRootFolder);
                var (named, unfound) = ForkNews.Naming(
                    room._waits, put, After(1), After(2), ConversationHost.Read(DeskRoom.Folder(room._dataFolder, room._repositoryKey)),
                    ConversationHost.Read(room.Settings.Directory).ToldTo(checkout), checkout);
                if (named is null)
                {
                    return Refused(unfound!);
                }

                put = named;
            }
            catch (Exception e) when (e is SalonSetupException or IOException or UnauthorizedAccessException or System.Text.Json.JsonException)
            {
                return Refused($"The work it names could not be checked: {e.Message}");
            }

            string id;
            string? uncommitted;
            try
            {
                (var minted, uncommitted) = DeskRoom.MintProposalAddress(room._catalogues, room._repository.MainRootFolder, room._config, ConversationHost.Read(room.Settings.Directory));
                id = minted.ToString();
            }
            catch (Exception e) when (e is SalonSetupException or CatalogueException or Salon.SourceControl.SourceControlException or IOException or UnauthorizedAccessException)
            {
                return Refused($"It could not be given an address: {e.Message}");
            }

            host.Record(room.Settings, put with { Id = id });
            var advice = put.Advice ? ForkNews.AdviceNote : "";
            return new($"Put to the user as {(asking ? "question" : "fork")} {id}. You will be told of their answer at a later turn, which it gives you. Go on with what does not depend on it.{advice}{(uncommitted is null ? "" : $" {uncommitted}")}", null);
        }

        /// <summary>
        /// The matter named, only while it still waits on this Specialist: told to it, as the task still stands,
        /// and not passed up. Anything the person or another did to the task since gives it another key.
        /// </summary>
        private (SpecialistMatter? Matter, string Key, string Why) Mine(string about)
        {
            about = about.Trim();
            var archive = TaskArchive.OfMain(room._repository);
            var matter = archive.TaskIds()
                .Select(id => SpecialistMatters.Waiting(archive, id))
                .FirstOrDefault(m => m is not null && string.Equals(m.Task.Specialist, room.Name, StringComparison.OrdinalIgnoreCase)
                    && (m.Task.Reference == about || m.Task.TaskId == about));
            if (matter is null)
            {
                return (null, "", "No task of yours by that name waits on you. It may have been acted on since you were told of it.");
            }

            var key = Owner.TaskKey(matter.Task);
            var told = matter.Plan ? key : Escalations.SpecialistKeys + key;
            var conversation = ConversationHost.Read(room.Settings.Directory);
            var gone = conversation.Passed.ContainsKey(told)
                || (matter.Plan
                    ? matter.Task.Plan is not { } plan || Addresses.Parse(plan) is not { } address
                        || Escalations.With(new PlanLog(archive.Root, address).State().Passes, key) != Escalations.Specialist
                    : ConversationHost.Read(DeskRoom.Folder(room._dataFolder, room._repositoryKey)).Told.ContainsKey(told));
            return !conversation.Told.ContainsKey(told) ? (null, "", "Salon has not told you of this task as it now stands. It is not yours to act on.")
                : gone ? (null, "", "That matter has gone up. It is no longer yours to act on.")
                : (matter, told, "");
        }

        private ToolCallResult PassUp(string about, string line, string title, string act)
        {
            line = Escalations.OneLine(line);
            if (line.Length is 0 or > Escalations.LineLimit)
            {
                return Refused($"Give a line of at most {Escalations.LineLimit} characters.");
            }

            var (note, noted) = Escalations.Noted(title, act, budget: null);
            if (noted is not null)
            {
                return Refused(noted);
            }

            if (about.Trim().Length == 0)
            {
                var gaps = ConversationHost.Read(room.Settings.Directory).Passed.Keys.Count(k => k.StartsWith(Escalations.GapKeys, StringComparison.Ordinal));
                host.Record(room.Settings, new PassedUp { Key = Escalations.GapKey(gaps + 1), Line = line, Title = note!.Title, Suggestion = note.Suggestion });
                return new("Recorded. It goes to the Desk as raised by you, and gives the Desk a turn.", null);
            }

            var (matter, key, why) = Mine(about);
            if (matter is null)
            {
                return Refused(why);
            }

            host.Record(room.Settings, new PassedUp { Key = key, Line = line, Title = note!.Title, Suggestion = note.Suggestion });
            return new("Recorded. It goes to the Desk with your line.", null);
        }

        private async Task<ToolCallResult> RetryAsync(string about, string note, string after, CancellationToken cancellationToken)
        {
            var (matter, key, why) = Mine(about);
            if (matter is null)
            {
                return Refused(why);
            }

            var task = matter.Task;
            var standing = new SpecialistActivations(room._dataFolder).Look(room._repository, room.Name);
            var workflow = TaskState.Fold(TaskArchive.OfMain(room._repository).Events(task.TaskId).ReadFrom(0).Events).WorkflowGrantName;
            if (room._launching is not { } launching)
            {
                return Refused("Nothing here can start a task.");
            }

            SalonConfig config;
            try
            {
                config = room._config ?? ConfigLoader.Load(room._repository.MainRootFolder);
            }
            catch (SalonSetupException e)
            {
                return Refused(e.Message);
            }

            if (room._spending.NewWorkRefusal(config, room.Name) is { } refusal)
            {
                return Refused(refusal);
            }

            if (standing.Effective is not { } grant || workflow is null || !grant.Definition.Workflows.Contains(workflow, StringComparer.Ordinal))
            {
                return Refused($"Your grant does not now permit the workflow '{workflow}' of this task. Pass it up with `{Escalations.Tool}`.");
            }

            if (task.Outcome != TaskOutcome.Escalated || after.Trim().Length > 0)
            {
                return Refused($"You may only retry an escalated task, at once. Pass it up with `{Escalations.Tool}`.");
            }

            if (ConversationHost.Read(room.Settings.Directory).Acts.GetValueOrDefault(task.TaskId) >= config.EscalationActs)
            {
                return Refused($"You have retried this task as often as you may. Pass it up with `{Escalations.Tool}`, saying what you tried.");
            }

            note = note.Trim();
            if (note.Length > Owner.NoteLimitFor(task))
            {
                return Refused($"The note may be at most {Owner.NoteLimitFor(task)} characters.");
            }

            host.Record(room.Settings, new OwnerAsked { Kind = Owner.RetryTask, Task = task.TaskId, Note = note, About = key });
            var asked = ConversationHost.Read(room.Settings.Directory).Asks[^1];
            var (done, message) = await launching.Retry(task.TaskId, note, cancellationToken);
            host.Record(room.Settings, new OwnerAskSettled { Ask = asked.Seq, Done = done, Message = message });
            return done ? new($"Task {task.TaskId} is retried.", null) : Refused(message);
        }

        private ToolCallResult KeepIcon(string icon)
        {
            icon = icon.Trim();
            if (!TaskNames.IsOneEmoji(icon))
            {
                return Refused("The icon must be exactly one emoji.");
            }

            try
            {
                SpecialistIcon.Write(room.Settings.Directory, icon);
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException)
            {
                return Refused($"The icon could not be kept: {e.Message}");
            }

            return new($"Your icon is now {icon}.", null);
        }

        private ToolCallResult WaitOn(string task, bool drop)
        {
            var (done, answer) = new SpecialistEvents(room._dataFolder, room._landedWork).Wait(room._repository, room.Name, task, drop);
            return done ? new(answer, null) : Refused(answer);
        }

        private ToolCallResult Listeners(IReadOnlyList<string> select)
        {
            var other = select[1].Trim();
            if (other.Length > 0 && !string.Equals(other, room.Name, StringComparison.OrdinalIgnoreCase))
            {
                return Refused("A Specialist inspects and edits its own listeners only.");
            }

            try
            {
                return room._listeners.Call(room._repository, room.Name, $"the Specialist {room.Name}", select);
            }
            catch (Exception e) when (e is SpecialistActivationException or SourceControlException)
            {
                return Refused($"The listeners could not be read or kept: {e.Message}");
            }
        }
    }
}
