using System.Globalization;
using System.Text.Json;
using Salon.Core;
using Salon.Providers;
using Salon.SourceControl;

namespace Salon.Engine;

/// <summary>
/// One repository's Desk as the engine sees it: where its conversation is kept, how its tasks are read, and what
/// it may do. It starts no task, and writes nothing in the repository but the catalogue, which gives each proposal its address
/// and commits its file.
/// </summary>
public sealed class DeskRoom
{
    public const string FolderName = "desks";

    private readonly TaskArchive _archive;
    private readonly TaskRecords _records;
    private readonly CatalogueFactory _catalogues;
    private readonly SpendingLimitFactory _spending;
    private readonly ArchivedTasks _archived;
    private readonly LandedWork _landedWork;
    private readonly RepositoryReader _lastCommit;
    private readonly ProposalWaits _waits;
    private readonly SalonConfig? _config;
    private readonly Salon.SourceControl.ISourceControl _sourceControl;
    private readonly string _dataFolder;
    private readonly TimeProvider _time;
    private readonly IPauses _pauses;
    private readonly RoomReading _reading;
    private readonly PlanMarksDone _marks;

    /// <param name="dataFolder">Salon's data folder on this machine, where a Desk's conversation is kept.</param>
    /// <param name="repository">The repository's key on the machine's list.</param>
    internal DeskRoom(
        string dataFolder, string repository, string repositoryRoot, IReadOnlyList<string> workflows, string model,
        Salon.SourceControl.ISourceControl sourceControl, TimeProvider time, TaskArchiveFactory archives, CatalogueFactory catalogues, SpendingLimitFactory spending, PausesMaker pauses, LandedWork landedWork, ProposalWaits waits, RepositoryReader lastCommit, TaskRecordsFactory records, PlanMarksDone marks, SalonConfig? config)
    {
        _marks = marks;
        _lastCommit = lastCommit;
        _waits = waits;
        _pauses = pauses(dataFolder);
        _landedWork = landedWork;
        _time = time;
        _catalogues = catalogues;
        _spending = spending;
        _config = config;
        _dataFolder = dataFolder;
        Repository = repository;
        Workflows = workflows;
        _sourceControl = sourceControl;
        _archive = archives.For(repositoryRoot);
        _records = records.Over(_archive);
        _archived = new ArchivedTasks(dataFolder);
        var feedback = new FeedbackStore(dataFolder, time);
        _reading = new RoomReading(
            _archive, feedback, new FeedbackStanding(feedback, lastCommit, landedWork),
            new ListedRepository(repository, repositoryRoot), config, BoardAgent.Desk);
        var (writes, shapes) = Known(_archive.Root, workflows, config);
        _board = new RoomBoard(
            dataFolder, repository, Folder(dataFolder, repository), BoardAgent.Desk, time,
            () => (_config ?? ConfigLoader.Load(_archive.Root)).Board, () => SourceRepositories.OpenOrThrow(_sourceControl, _archive.Root));
        _branches = new BranchReading(Folder(dataFolder, repository), () => SourceRepositories.OpenOrThrow(_sourceControl, _archive.Root));
        string? Progress() => CurrentPlans.Progress(_archive.Root, () => SourceRepositories.OpenOrThrow(_sourceControl, _archive.Root), own: null);
        string? Aside(ConversationState state) => Joined(Desk.SizeTold(state.SessionTokens, config?.CompressAt), _board.Told(state), Progress());
        string? Opening(ConversationState state) => Joined(_board.Told(state), Progress());
        Settings = new ConversationSettings(Folder(dataFolder, repository), _archive.Root, model, Desk.Standing(repository, _archive.Root, workflows, writes, config, shapes, NotesText(Folder(dataFolder, repository), time)), config?.CompressAt, Aside, Opening: Opening)
        {
            Effort = config is null ? null : ModelSelection.ConversationModel(config, "desk")?.Effort,
            SaidAndDecided = true,
            TurnSucceeded = _board.TurnSucceeded,

            // The median fresh tokens of a turn that began the Desk's session, 37,291 in turn-cost-baseline.md, and no less than 40,000.
            RenewFrom = 40_000,
        };
    }

    private readonly RoomBoard _board;
    private readonly BranchReading _branches;

    /// <summary>What salon tells a turn, one passage after another; null where there is none.</summary>
    internal static string? Joined(params string?[] told) =>
        string.Join("\n\n", told.Where(t => !string.IsNullOrWhiteSpace(t)).Select(t => t!.Trim())) is { Length: > 0 } joined ? joined : null;

    /// <summary>The bound of the rendered notes in the standing text: every note the file may hold, and the room for the heading, section names, ids and the notice of a cut.</summary>
    public const int NotesLimit = DeskNotes.MaxTotalLength + 1000;

    /// <summary>
    /// The Desk's notes as the standing text carries them: empty where there are none, and one plain line where the
    /// file cannot be read or understood, which does not stop the Desk from starting.
    /// </summary>
    private static string NotesText(string folder, TimeProvider time)
    {
        try
        {
            var notes = new DeskNotes(folder, time);
            return notes.Read().Count == 0 ? "" : notes.Render(NotesLimit);
        }
        catch (DeskNotesException e)
        {
            return $"Your notes could not be read: {e.Message.ReplaceLineEndings(" ")}";
        }
    }

    /// <summary>Where each workflow's agents may write, and its steps in a line. One that cannot be read is left out of both.</summary>
    public static (Dictionary<string, IReadOnlyList<string>> Writes, Dictionary<string, string> Shapes) Known(string repositoryRoot, IReadOnlyList<string> workflows, SalonConfig? config = null)
    {
        var writes = new Dictionary<string, IReadOnlyList<string>>(StringComparer.Ordinal);
        var shapes = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var name in workflows)
        {
            try
            {
                var workflow = Templates.Resolve(Templates.Names.Contains(name) ? name : Path.Combine(repositoryRoot, "docs", "salon", "workflows", name));
                writes[name] = AuthorScopes(workflow);
                shapes[name] = Desk.Shape(config is null ? workflow : ModelSelection.Bind(workflow, config, out _));
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException or System.Text.Json.JsonException or ArgumentException or InvalidOperationException)
            {
            }
        }

        return (writes, shapes);
    }

    private static IReadOnlyList<string> AuthorScopes(Workflow workflow) =>
        [.. workflow.Steps.Where(s => s.Kind == StepKind.Author).SelectMany(s => s.WriteScope ?? []).Distinct(StringComparer.Ordinal)];

    public string Repository { get; }

    public IReadOnlyList<string> Workflows { get; }

    private Workflow? ReadNamed(string name) => ReadNamed(_archive.Root, name);

    /// <summary>A named workflow as the repository has it; null where it cannot be read.</summary>
    internal static Workflow? ReadNamed(string repositoryRoot, string name)
    {
        try
        {
            var workflow = Templates.Resolve(Templates.Names.Contains(name) ? name : Path.Combine(repositoryRoot, "docs", "salon", "workflows", name));
            return workflow;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or System.Text.Json.JsonException or ArgumentException or InvalidOperationException)
        {
            return null;
        }
    }

    /// <summary>
    /// A named workflow with its models and weights bound as the proposal shows them, or why the configuration refuses it.
    /// A proposal of the Desk or of a Specialist is checked by this alone.
    /// </summary>
    internal static (Workflow? Named, string? Refusal) BindNamed(Workflow named, SalonConfig config, Dictionary<string, string>? choices = null)
    {
        var bound = ModelSelection.Bind(named with { StepModels = choices ?? named.StepModels }, config, out var refusal, preview: true);
        if (refusal is not null)
        {
            return (null, refusal);
        }

        return Preflight.Check(bound, config).FirstOrDefault(e => e.Code is PreflightCode.UnmappedModel or PreflightCode.VerifierSharesModel) is { } error
            ? (null, error.Message)
            : (bound, null);
    }

    /// <summary>
    /// A workflow assembled from the steps a Desk or a Specialist gives, with its models bound as the proposal shows them,
    /// or why there is none.
    /// </summary>
    /// <param name="named">The workflow's name given beside the steps, which is to be empty.</param>
    /// <param name="workflows">The repository's workflows by name, to name them where nothing can be assembled.</param>
    internal static (Core.Workflow? Assembled, string? Refusal) Assemble(
        string steps, string named, SalonConfig? config, IReadOnlyList<string> workflows, Dictionary<string, string>? choices = null)
    {
        if (named.Length > 0)
        {
            return (null, "Give a workflow's name or steps of your own, not both.");
        }

        if (config is null)
        {
            return (null, $"No workflow can be assembled here: the repository's configuration was not read. Name one of: {string.Join(", ", workflows)}.");
        }

        var built = Assembly.Build(steps, config, Assembly.Id, choices);
        if (built.Workflow is null)
        {
            return (null, $"That workflow cannot be run:\n{string.Join('\n', built.Problems.Select(p => $"- {p}"))}");
        }

        var bound = ModelSelection.Bind(built.Workflow, config, out var problem, preview: true);
        return problem is null ? (bound, null) : (null, problem);
    }

    /// <summary>
    /// Reads what a proposal of the Desk or of a Specialist is checked against, and checks it. What cannot be read is given
    /// to the check as such.
    /// </summary>
    /// <param name="writes">The paths and patterns the task must change, a line each.</param>
    /// <param name="workflows">The repository's workflows by name, to say who else reaches what is refused.</param>
    internal static ProposalCheck CheckWrites(
        ISourceControl sourceControl, string repositoryRoot, SalonConfig? config, IReadOnlyList<string> workflows,
        string writes, string description, string workflowName, Workflow? workflow)
    {
        IReadOnlyList<string> guarded = config is null ? Policy.BuiltInProtectedPaths : Policy.ProtectedPaths(config);
        Writers Writing(string name, Workflow of) => new(name, AuthorScopes(of), SpecialistDrafting.Guarding(guarded, SpecialistDrafting.Is(of)));

        IReadOnlyList<string>? uncommitted = null;
        IReadOnlyList<string>? committed = null;
        try
        {
            var repository = SourceRepositories.Open(sourceControl, repositoryRoot);
            uncommitted = repository.UncommittedPaths();
            committed = repository.ListFilesUnder(repository.Head(), "");
        }
        catch (Exception e) when (e is Salon.SourceControl.SourceControlException or IOException or UnauthorizedAccessException)
        {
            // The check says what it was not given.
        }

        return ProposalWrites.Check(new()
        {
            Writes = writes.Split('\n'),
            Description = description,
            Workflow = workflow is null ? null : Writing(workflowName, workflow),
            Workflows = [.. workflows.Select(name => (name, read: ReadNamed(repositoryRoot, name))).Where(w => w.read is not null).Select(w => Writing(w.name, w.read!))],
            Territories = config is null ? [] : [.. Assembly.Territories(config).Select(t => new Writers(t, config.PathsOf(t) ?? [], guarded))],
            Uncommitted = uncommitted,
            Committed = committed,
            Configured = config is not null,
        });
    }

    public ConversationSettings Settings { get; }

    /// <summary>Where the conversation of a repository's Desk is kept.</summary>
    public static string Folder(string dataFolder, string repository) => Path.Combine(dataFolder, FolderName, repository);

    /// <summary>
    /// The repository's tasks, newest first: an ended one as its record gives it, without transcripts or check output
    /// (<see cref="TaskView.Stripped"/>), and any other from its log. A task with no record whose log cannot be read to
    /// its end is left out: half a log would show it at a place it has since left.
    /// </summary>
    public IReadOnlyList<TaskView> Tasks()
    {
        // Read as the tasks are counted, not when the room was made: a weight may have changed since.
        var weights = ConfigLoader.TryWeights(_archive.Root);
        var views = new List<TaskView>();
        foreach (var id in _archive.TaskIds())
        {
            try
            {
                if (_records.Kept(id) is { } record)
                {
                    views.Add(record.ViewWith(weights) with { Repository = Repository, DrivenBy = _archive.DrivenBy(id) });
                }
                else if (FromLog(id, weights) is { } view)
                {
                    views.Add(view);
                    if (view.GivenUp || (view.Finished && !view.MergeWaits))
                    {
                        // So that the next reader need not open the log.
                        _records.Keep(id);
                    }
                }
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException or System.Text.Json.JsonException)
            {
            }
        }

        return [.. views.OrderByDescending(v => v.StartedAt ?? DateTimeOffset.MinValue).ThenByDescending(v => v.TaskId, StringComparer.Ordinal)];
    }

    private TaskView? FromLog(string id, SalonConfig? weights)
    {
        var read = _archive.Events(id).ReadFrom(0);
        return read.Problem is null
            ? TaskView.Build(id, _archive.Workflow(id), read.Events, _config, weights) with { Repository = Repository, DrivenBy = _archive.DrivenBy(id) }
            : null;
    }

    /// <summary>A listed task with what only its log holds; null where the log cannot be read to its end.</summary>
    private TaskView? Whole(TaskView listed)
    {
        if (!listed.Stripped)
        {
            return listed;
        }

        try
        {
            return FromLog(listed.TaskId, ConfigLoader.TryWeights(_archive.Root)) is { } view
                ? view with { PausedBy = listed.PausedBy, PauseProblem = listed.PauseProblem }
                : null;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or System.Text.Json.JsonException)
        {
            return null;
        }
    }

    public Workflow? Workflow(string taskId)
    {
        try
        {
            return _archive.Workflow(taskId);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or System.Text.Json.JsonException)
        {
            return null;
        }
    }

    /// <summary>The tasks the Desk is listed when it asks: those that are not archived, as on the page.</summary>
    public IReadOnlyList<TaskView> Listed() => [.. Apart()[false]];

    /// <summary>The repository's tasks, keyed by whether the person has archived them.</summary>
    private ILookup<bool, TaskView> Apart()
    {
        IReadOnlyList<ArchivedTask> archived;
        try
        {
            archived = _archived.Read();
        }
        catch (ArchivedTasksException)
        {
            archived = [];
        }

        return Held(Tasks()).ToLookup(t => ArchivedTasks.Holds(archived, _archive.Root, t.TaskId));
    }

    /// <summary>The tasks, each told what pause holds it. A pauses file that cannot be understood is told in its place.</summary>
    private IEnumerable<TaskView> Held(IEnumerable<TaskView> tasks)
    {
        List<TaskView> all = [.. tasks];
        try
        {
            var repository = PlanLandings.Open(_archive.Root, _sourceControl);
            return
            [
                .. all.Select(task => _pauses.Look(repository, PauseSubject.Task(task.TaskId, task.Plan, task.Specialist)) is { Held: true } holds
                    ? task with { PausedBy = string.Join(", ", holds.Reasons) }
                    : task),
            ];
        }
        catch (Exception e) when (e is SalonSetupException or GitException or Salon.SourceControl.SourceControlException)
        {
            return [.. all.Select(task => task with { PauseProblem = e.Message })];
        }
    }

    /// <summary>
    /// Tells the Desk, as salon, how each task it dispatched completed or broke, once for each time a task
    /// came to stand so. Nothing is told of a task that is under way or waits at a gate. It is to be called by
    /// whoever holds the conversation's turn, so that no two tell the same thing.
    /// </summary>
    public void ReportTasks(ConversationHost host)
    {
        var told = ConversationHost.Read(Settings.Directory).Reported;
        foreach (var task in Tasks().Where(t => t.DispatchedBy == Desk.Dispatcher).Reverse())
        {
            var attempts = Desk.Attempts(task);
            // A report that is due needs the whole log. Where that cannot be read, it waits for a later turn.
            if (Desk.StandingOf(task) is { } standing && !told.Contains((task.TaskId, standing, attempts)) && Whole(task) is { } whole)
            {
                host.Record(Settings, new TaskReported { TaskId = task.TaskId, Standing = standing, Attempts = attempts });
                host.Say(Settings, ConversationState.Salon, Desk.Report(whole, FrictionOf(task.TaskId)));
            }
        }

        // A gate that goes to the Desk: told once for each arrival at it.
        told = ConversationHost.Read(Settings.Directory).Reported;
        foreach (var task in Tasks().Where(t => t.DispatchedBy == Desk.Dispatcher).Reverse())
        {
            if (Desk.GateStanding(task) is { } standing && !told.Contains((task.TaskId, standing, Desk.Attempts(task))))
            {
                host.Record(Settings, new TaskReported { TaskId = task.TaskId, Standing = standing, Attempts = Desk.Attempts(task) });
                host.Say(Settings, ConversationState.Salon, Desk.GateLine(task));
            }
        }
    }

    private TaskFriction FrictionOf(string taskId)
    {
        var (items, why) = FrictionReader.Of(_archive, taskId);
        if (items is null)
        {
            return new TaskFriction(null, why!);
        }

        var weights = ConfigLoader.TryWeights(_archive.Root);
        return new TaskFriction([.. items.Select(listed => _reading.FrictionLine(listed.Item, weights))]);
    }

    /// <summary>
    /// Whether a task the Desk dispatched has escalated, or waits at a gate that goes to the Desk, and the Desk has
    /// not been told: the only things salon alone gives it a turn for.
    /// </summary>
    public bool EscalationDue()
    {
        var (tasks, state) = (Tasks(), ConversationHost.Read(Settings.Directory));
        return Desk.EscalationsDue(tasks, state).Any() || Desk.GatesDue(tasks, state).Any() || state.Told.Keys.Any(key => Escalations.Wakes(key) && Escalations.Waits(state, key));
    }

    /// <summary>
    /// Why the turn about to be given is salon's own, one of <see cref="ActCauses"/>, by the same things
    /// <see cref="EscalationDue"/> looks at; null for the person's word, a held word and a report of a task alone.
    /// Where several apply, an escalation comes before a gate and a gate before a Specialist.
    /// </summary>
    public string? ActCause()
    {
        var (tasks, state) = (Tasks(), ConversationHost.Read(Settings.Directory));
        if (Desk.EscalationsDue(tasks, state).Any() || state.Told.Keys.Any(key => OfPlanOrRecord(key) && Escalations.Waits(state, key)))
        {
            return ActCauses.Escalation;
        }

        if (Desk.GatesDue(tasks, state).Any())
        {
            return ActCauses.Gate;
        }

        return state.Told.Keys.Any(key => key.StartsWith(Escalations.SpecialistKeys, StringComparison.Ordinal) && Escalations.Waits(state, key))
            ? ActCauses.Specialist
            : null;
    }

    // A failed follow-up record is a matter of the same kind as a plan's escalation.
    private static bool OfPlanOrRecord(string key) =>
        key.StartsWith("plan:", StringComparison.Ordinal) || key.StartsWith(Escalations.RecordKeys, StringComparison.Ordinal);

    /// <summary>
    /// The address of the task, plan or follow-up behind the cause <see cref="ActCause"/> names, by the same order: the
    /// first task escalated, else the plan of the first escalation or the failed record the Desk waits on, else the task
    /// at the first gate, else first task of a Specialist's, each in the order told. Null where none has an address, as
    /// for a Specialist's own matter.
    /// </summary>
    public string? ActSubject()
    {
        var (tasks, state) = (Tasks(), ConversationHost.Read(Settings.Directory));
        if (Desk.EscalationsDue(tasks, state).FirstOrDefault() is { } escalated)
        {
            return escalated.TaskId;
        }

        var told = state.Told.OrderBy(pair => pair.Value).Select(pair => pair.Key).ToList();
        if (told.FirstOrDefault(key => OfPlanOrRecord(key) && Escalations.Waits(state, key)) is { } planKey)
        {
            return planKey.Split(':')[1];
        }

        if (Desk.GatesDue(tasks, state).FirstOrDefault() is { } gated)
        {
            return gated.TaskId;
        }

        // A Specialist's task is told as `specialist:task:<id>:<standing>:<attempts>`. Its own matter has no address, and
        // hides none though it was told first.
        return told.FirstOrDefault(key => key.StartsWith(Escalations.SpecialistKeys, StringComparison.Ordinal) && !Escalations.GapKeyed(key) && Escalations.Waits(state, key)) is { } specialistKey
            && specialistKey.Split(':') is [_, "task", { } taskId, ..]
                ? taskId
                : null;
    }

    /// <summary>
    /// Records that a pause holds a turn on what the person said, once for each such word. The server gives no turn
    /// on a word of the person's by itself, so without this it would wait for the next.
    /// </summary>
    public void Waits(ConversationHost host) => Waits(host, Settings);

    /// <inheritdoc cref="Waits(ConversationHost)"/>
    public static void Waits(ConversationHost host, ConversationSettings desk)
    {
        var state = ConversationHost.Read(desk.Directory);
        if (state.Pending.LastOrDefault(line => line.From == ConversationState.Human) is { } said
            && !state.Told.ContainsKey($"{Escalations.HeldKeys}{said.Seq}"))
        {
            host.Record(desk, new OwnerTold { Key = $"{Escalations.HeldKeys}{said.Seq}", Line = said.Seq });
        }
    }

    /// <summary>The Desk's tools for one turn. A proposal they make is written to the conversation's log through <paramref name="host"/>.</summary>
    public IStepTools Tools(ConversationHost host) => new DeskTools(this, host);

    /// <summary>
    /// Records the person's request that the Desk hand over, with their words about what to keep; its next turn
    /// takes it. Null where it was recorded, and otherwise why not, with nothing recorded. Gives no turn.
    /// </summary>
    public string? AskHandover(ConversationHost host, string keep) => HandoverMoves.Ask(host, Settings, _time, keep, () =>
    {
        var config = _config ?? ConfigLoader.Load(_archive.Root);
        return PauseHold.At(_pauses, SourceRepositories.OpenOrThrow(_sourceControl, _archive.Root), PauseSubject.Desk)?.Why
            ?? HandoverMoves.Unfit(config, "desk")
            ?? _spending.OfFolder(_archive.Root, _dataFolder).Refusal(config);
    });

    /// <summary>
    /// What a turn of the Desk is given to prepare with: it copies nothing, and disposing it removes what the turn's
    /// searches of branches copied.
    /// </summary>
    public IDisposable PrepareTurn() => _branches.Turn();

    /// <summary>What the Desk has read of tasks (status, changes and the files of branches) since this room was made, white space squeezed, newest last; held in memory only. Tools of every turn share it.</summary>
    private readonly List<string> _read = [];

    private const int MaxRead = 40;

    internal void Remember(string text)
    {
        lock (_read)
        {
            _read.Add(text);
            if (_read.Count > MaxRead)
            {
                _read.RemoveAt(0);
            }
        }
    }

    private bool HasRead(string run)
    {
        lock (_read)
        {
            return _read.Any(r => r.Contains(run, StringComparison.Ordinal));
        }
    }

    /// <summary>The next proposal address of the repository's catalogue, above those of the conversation's proposals and forks. It spends no task number.</summary>
    internal static (Address Address, string? Uncommitted) MintProposalAddress(CatalogueFactory catalogues, string main, SalonConfig? config, ConversationState state)
    {
        var prefix = Addresses.PrefixFor((config ?? ConfigLoader.Load(main)).Prefix, Path.GetFileName(main));
        var proposed = state.Proposals.Select(p => p.Asked.Id).Concat(state.Forks.Select(f => f.Put.Id)).Concat(state.Drafts.Select(d => d.Made.Id))
            .Concat(state.Forks.SelectMany(f => f.Put.Options.Select(o => o.Draft?.Id).OfType<string>()))
            .Select(id => Addresses.Parse(id))
            .OfType<Address>()
            .Where(a => a.Prefix == prefix && a.Kind == Addresses.Proposal)
            .Select(a => a.Number)
            .DefaultIfEmpty(0)
            .Max();
        var catalogue = catalogues.For(main, prefix);
        var address = catalogue.Mint(Addresses.Proposal, proposed);
        return (address, catalogue.LeftUncommitted);
    }

    /// <summary>The marks salon writes at the head of a line of the conversation, as <c>ConversationState.Message</c> writes them.</summary>
    private static readonly string[] LineMarks = ["[Salon]", "[The user]", "[You]", "[earlier lines removed]", "Salon:", "The user:", "You:"];

    /// <summary>One call of the note tool, on whichever agent's notes are given.</summary>
    /// <param name="refusal">Why this agent may not keep a text, or null.</param>
    internal static ToolCallResult KeepNote(DeskNotes notes, string action, string first, string second, Func<string, string?> refusal)
    {
        static ToolCallResult Refused(string why) => new($"Refused: {why}", null, Refused: true);
        try
        {
            switch (action)
            {
                case "add" or "replace":
                    // A text over the bound is for DeskNotes to refuse; it is not scanned.
                    if (second.Length <= DeskNotes.MaxEntryLength)
                    {
                        if (second.ReplaceLineEndings("\n").Split('\n').Any(l => LineMarks.Any(m => l.TrimStart().StartsWith(m, StringComparison.OrdinalIgnoreCase))))
                        {
                            return Refused("A note may not begin a line with a mark salon writes in the conversation, such as [Salon] or [The user]. Say it in your own words.");
                        }

                        if (refusal(second) is { } why)
                        {
                            return Refused(why);
                        }
                    }

                    if (action == "add")
                    {
                        return new ToolCallResult($"Kept as {notes.Add(first.Trim(), second)} in {first.Trim()}.", 0);
                    }

                    notes.Replace(first.Trim(), second);
                    return new ToolCallResult($"Replaced {first.Trim()}.", 0);
                case "remove":
                    notes.Remove(first.Trim());
                    return new ToolCallResult($"Removed {first.Trim()}.", 0);
                default:
                    return Refused("That is not how this tool is called.");
            }
        }
        catch (DeskNotesException e)
        {
            return Refused(e.Message);
        }
    }

    private sealed class DeskTools(DeskRoom room, ConversationHost host) : IStepTools
    {
        public IReadOnlyList<string> Names => room._reading.FeedbackRefusal() is null ? [.. Desk.Tools, .. Desk.FeedbackTools] : Desk.Tools;

        public Task<ToolCallResult> CallAsync(string tool, IReadOnlyList<string> select, CancellationToken cancellationToken)
        {
            // The harness's own tool calls reach the log through the provider; salon's are written here.
            var given = string.Join(" | ", select.Select(s => s.ReplaceLineEndings(" ")));
            host.Record(room.Settings, new TurnToolCall
            {
                Turn = ConversationHost.Read(room.Settings.Directory).OpenTurn ?? 0,
                Name = tool.Length <= 40 ? tool : tool[..40],
                Input = given.Length <= 500 ? given : given[..500],
            });
            var result = BoardTools.All.Contains(tool) ? room._board.Call(tool, select)
                : BranchTools.All.Contains(tool) ? room._branches.Call(tool, select, cancellationToken)
                : Carry(tool, select);
            if (tool is Desk.TaskStatus or Desk.StepEvidence or Desk.TaskChanges or Desk.ListFriction or Desk.ListFeedback or Desk.ReadFeedback
                    or Recommendable.Read or BranchTools.Read or BranchTools.Search && !result.Refused)
            {
                // Without the margin of its quoted lines, so that words copied across them are still known.
                room.Remember(Squeezed(tool switch
                {
                    Desk.StepEvidence => result.Text.Replace("\n    | ", "\n"),
                    Desk.ListFriction or Desk.ListFeedback or Desk.ReadFeedback or Recommendable.Read => result.Text.Replace("\n  > ", "\n").Replace("\n  >\n", "\n\n"),
                    _ => result.Text,
                }));
            }

            return Task.FromResult(result);
        }

        /// <summary>The length of a run, in characters, that a note may not share with what the Desk has read of a task.</summary>
        private const int CopyRun = 80;

        private static string Squeezed(string text) => System.Text.RegularExpressions.Regex.Replace(text, @"\s+", " ");

        private ToolCallResult Note(string action, string first, string second = "") =>
            KeepNote(
                new DeskNotes(room.Settings.Directory, room._time), action, first, second,
                text => Copied(text) ? $"A note may not copy a task's output: it shares a run of {CopyRun} characters with what you have read of a task. Say it in your own words." : null);

        private bool Copied(string text)
        {
            var squeezed = Squeezed(text.Trim());
            for (var at = 0; at + CopyRun <= squeezed.Length; at++)
            {
                var run = squeezed.Substring(at, CopyRun);
                if (room.HasRead(run))
                {
                    return true;
                }
            }

            return false;
        }

        private ToolCallResult PassUp(string about, string line, string title, string act)
        {
            line = Escalations.OneLine(line);
            if (line.Length == 0)
            {
                return Refused("Say in a line what the user is to know of it.");
            }

            if (line.Length > Escalations.LineLimit)
            {
                return Refused($"The line is {line.Length} characters, and may be at most {Escalations.LineLimit}.");
            }

            if (Addresses.ParseStep(about.Trim()) is { } step)
            {
                return Offer(step, line, title, act);
            }

            if (Addresses.Parse(about.Trim()) is { Kind: Addresses.FollowUp } record)
            {
                return OfRecord(record, line, title, act);
            }

            var parts = about.Trim().Split('/', 2);
            if (parts.Length == 2 && parts[0] == Escalations.Specialist)
            {
                var conversation = ConversationHost.Read(room.Settings.Directory);
                var key = room.Listed()
                    .Where(task => task.Reference == parts[1] || task.TaskId == parts[1])
                    .Select(task => Escalations.SpecialistKeys + Owner.TaskKey(task))
                    .FirstOrDefault(key => conversation.Told.ContainsKey(key) && !conversation.Passed.ContainsKey(key));
                if (key is null)
                {
                    return Refused("That names nothing salon has told you of that still waits on you.");
                }

                var (given, why) = Escalations.Noted(title, act, budget: null);
                if (why is not null)
                {
                    return Refused(why);
                }

                host.Record(room.Settings, new PassedUp { Key = key, Line = line, Title = given!.Title, Suggestion = given.Suggestion });
                return new ToolCallResult("Recorded. The task already waits on the user, who reads your line here.", 0);
            }

            if (parts.Length != 2 || Addresses.Parse(parts[0]) is not { Kind: Addresses.Plan } plan)
            {
                return Refused("Give `about` as salon gave it: a plan's address, a stroke, and what waits.");
            }

            try
            {
                var state = new PlanLog(room._archive.Root, plan).State();
                var conversation = ConversationHost.Read(room.Settings.Directory);
                var spent = room._spending.Listed(room._dataFolder, room.Repository, room._archive.Root).TryPlan(plan, state);
                var (note, noted) = Escalations.Noted(title, act, state.Budget > 0 ? state.Budget : null);
                if (noted is not null)
                {
                    return Refused(noted);
                }

                var mine = PlanEscalations.Named(room._archive, state, spent, parts[1])
                    .Where(e => Escalations.With(state.Passes, e.Key) == Escalations.Desk)
                    .Select(e => (e.Key, Desk: Escalations.DeskKey(plan, e.Key)))
                    .Where(e => conversation.Told.ContainsKey(e.Desk) && !conversation.Passed.ContainsKey(e.Desk))
                    .ToList();
                if (mine.Count == 0)
                {
                    return Refused($"'{(about.Trim().Length <= 60 ? about.Trim() : about.Trim()[..60])}' names nothing salon has told you of that still waits on you.");
                }

                foreach (var (_, key) in mine)
                {
                    host.Record(room.Settings, new PassedUp { Key = key, Line = line, Title = note!.Title, Suggestion = note.Suggestion });
                }

                var mends = state.Failures.Count > 0 ? room._waits.Mends(plan, state.Into) : [];
                return new ToolCallResult(mine.All(e => Mend.Holds(mends, e.Key))
                    ? "Recorded. A mend of the failed step is open, so the user reads your line only if the mend comes to nothing."
                    : "Recorded. It goes to the user with your line.", 0);
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException or System.Text.Json.JsonException)
            {
                return Refused($"The plan's log could not be read just now: {e.Message}");
            }
        }

        /// <summary>Records the Desk's line on a failed follow-up record, which already waits on the user.</summary>
        private ToolCallResult OfRecord(Address record, string line, string title, string act)
        {
            if (!string.IsNullOrWhiteSpace(act))
            {
                return Refused("Give no `suggest` with a follow-up's address: salon suggests nothing of one.");
            }

            var (note, noted) = Escalations.Noted(title, "", budget: null);
            if (noted is not null)
            {
                return Refused(noted);
            }

            var conversation = ConversationHost.Read(room.Settings.Directory);
            var prefix = $"{Escalations.RecordKeys}{record}:";
            // The latest failure it was told of: an earlier one is behind the user.
            var key = conversation.Told.Keys.Where(key => key.StartsWith(prefix, StringComparison.Ordinal))
                .OrderBy(key => int.Parse(key[prefix.Length..], System.Globalization.CultureInfo.InvariantCulture))
                .LastOrDefault();
            if (key is null || conversation.Passed.ContainsKey(key))
            {
                return Refused($"'{record}' names nothing salon has told you of that still waits on you.");
            }

            host.Record(room.Settings, new PassedUp { Key = key, Line = line, Title = note!.Title, Suggestion = note.Suggestion });
            return new ToolCallResult("Recorded. The follow-up already waits on the user, who reads your line with it.", 0);
        }

        /// <summary>
        /// Records that the Desk offers the user a press of their own at a step, told of it or not: approving the
        /// landing that waits at a gate, or completing a step that is theirs to complete.
        /// </summary>
        private ToolCallResult Offer(StepAddress step, string line, string title, string act)
        {
            var (plan, letter) = (step.Plan, step.Letter);
            var address = $"{plan}{letter}";
            if (!string.IsNullOrWhiteSpace(act))
            {
                return Refused("Give no `suggest` with a step's address. Salon suggests `approve` for a gate, and `complete step` for a step of the user's.");
            }

            var (note, noted) = Escalations.Noted(title, "", budget: null);
            if (noted is not null)
            {
                return Refused(noted);
            }

            try
            {
                var repository = SourceRepositories.Open(room._sourceControl, room._archive.Root);
                var prefix = Addresses.PrefixFor((room._config ?? ConfigLoader.Load(repository.MainRootFolder)).Prefix, Path.GetFileName(repository.MainRootFolder));
                if (plan.Prefix != prefix)
                {
                    return Refused($"{address} is not in this repository, whose addresses begin {prefix}.");
                }

                var state = new PlanLog(room._archive.Root, plan).State();
                if (!state.Approved)
                {
                    return Refused($"{plan} is not approved.");
                }

                if (state.Declined is not null)
                {
                    return Refused($"{plan} is declined.");
                }

                var (view, found, notTheirs) = room._marks.Judged(repository, plan, state, letter);
                PassedOffer offer;
                if (found is { Gate: true })
                {
                    var (landing, why) = PlanLandings.WaitingNow(repository, plan, state);
                    if (landing is null)
                    {
                        return Refused(why!);
                    }

                    if (landing.Gate != letter)
                    {
                        return Refused($"No landing waits at {address}: {plan} waits at gate {landing.Gate}.");
                    }

                    if (state.Approving == landing)
                    {
                        return Refused($"The landing at {address} is approved already.");
                    }

                    offer = new(plan, letter, landing.Commit);
                }
                else if (notTheirs is not null)
                {
                    return Refused(notTheirs);
                }
                else
                {
                    offer = new(plan, letter, null, state.Failures.LastOrDefault(failure => failure.Letter == letter)?.Seq);
                }

                if (ConversationHost.Read(room.Settings.Directory).Passed.ContainsKey(offer.Key))
                {
                    return Refused($"You have offered this at {address} already, and the user has your line.");
                }

                if (Escalations.Offered(view, offer) != OfferState.Stands)
                {
                    return Refused($"Nothing waits on the user at {address}.");
                }

                var suggested = new SuggestedAct(offer.Commit is null ? "complete step" : "approve", null, "");
                host.Record(room.Settings, new PassedUp { Key = offer.Key, Line = line, Title = note!.Title, Suggestion = suggested });
                return new ToolCallResult(offer.Commit is null
                    ? $"Recorded. You offered the user the completion of {address}. Only the user completes it."
                    : $"Recorded. You offered the user the approval of the landing at {address}. Only the user approves it.", 0);
            }
            catch (Exception e) when (e is SalonSetupException or Salon.SourceControl.SourceControlException or IOException or UnauthorizedAccessException or System.Text.Json.JsonException)
            {
                return Refused(e is SalonSetupException ? e.Message : $"The plan could not be read just now: {e.Message}");
            }
        }

        private ToolCallResult ConfirmNoAction(string why)
        {
            why = Escalations.OneLine(why);
            if (why.Length == 0)
            {
                return Refused("Say in a line why the user has nothing to do.");
            }

            if (why.Length > Escalations.LineLimit)
            {
                return Refused($"The line is {why.Length} characters, and may be at most {Escalations.LineLimit}.");
            }

            if (ConversationHost.Read(room.Settings.Directory).OpenTurn is not { } turn)
            {
                return Refused("No turn is under way.");
            }

            host.Record(room.Settings, new NoActionNeeded { Turn = turn, Line = why });
            return new ToolCallResult("Recorded. Nothing more is asked of you.", 0);
        }

        private ToolCallResult PlanChangeWaiting(string given)
        {
            if (Addresses.Parse(given.Trim()) is not { Kind: Addresses.Plan } plan)
            {
                return Refused("Give `plan` the plan's address, such as SAL-PL-2.");
            }

            try
            {
                return new ToolCallResult(
                    new PlanLog(room._archive.Root, plan).State().Change is { } change
                        ? Desk.Cut(Desk.ChangeText(plan, change), Desk.FileLimit)
                        : $"No change to plan {plan} waits for the user's decision.",
                    0);
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException or System.Text.Json.JsonException)
            {
                return Refused($"The plan's log could not be read just now: {e.Message}");
            }
        }

        private ToolCallResult AddPlanBudget(string given, string tokens)
        {
            if (Addresses.Parse(given.Trim()) is not { Kind: Addresses.Plan } plan)
            {
                return Refused("Give `plan` the plan's address, as salon gave it.");
            }

            try
            {
                var state = new PlanLog(room._archive.Root, plan).State();
                var conversation = ConversationHost.Read(room.Settings.Directory);
                var spending = room._spending.Listed(room._dataFolder, room.Repository, room._archive.Root);
                var spent = spending.Plan(plan, state);
                var key = PlanEscalations.Named(room._archive, state, spent, Escalations.Budget)
                    .Where(e => Escalations.With(state.Passes, e.Key) == Escalations.Desk)
                    .Select(e => Escalations.DeskKey(plan, e.Key))
                    .FirstOrDefault(key => conversation.Told.ContainsKey(key) && !conversation.Passed.ContainsKey(key));
                if (state.DeskAdded > 0)
                {
                    return Refused($"You have added to the budget of plan {plan} once, and may not again. What it needs now is the user's to give.");
                }

                if (conversation.Asks.Any(ask => ask.Kind == Desk.AddPlanBudget && ask.Task == plan.ToString()))
                {
                    return Refused($"Salon has still to do what you last asked for plan {plan}.");
                }

                if (key is null)
                {
                    return Refused($"Salon has not told you that plan {plan} used its budget up and that it waits on you. You add to a plan's budget only then.");
                }

                var part = room._config?.EscalationTopUp ?? EscalationConfig.DefaultTopUp;
                var most = Escalations.TopUp(state.Budget, part);
                var over = spent.Used - spent.Budget;
                if (!long.TryParse(tokens.Trim(), NumberStyles.None, CultureInfo.InvariantCulture, out var more) || more <= 0)
                {
                    return Refused($"Give the weighted tokens to add as a whole number, more than {Math.Max(0, over)} and at most {most}.");
                }

                if (more > most)
                {
                    return Refused($"You may add at most {most} weighted tokens to plan {plan}: {part:P0} of its budget of {state.Budget}. {more} weighted tokens is more than that.");
                }

                if (more <= over)
                {
                    return Refused(most > over
                        ? $"Plan {plan} has used {spent.Used} weighted tokens of its budget of {spent.Budget}. Give more than {over} weighted tokens, at most {most}."
                        : $"Plan {plan} has used {spent.Used} weighted tokens of its budget of {spent.Budget}, and the most you may add is {most}, which would not bring it under. Pass it up.");
                }

                if (room._config is { } config && spending.Read(config) is { } limit && more > limit.Limit + limit.Allowed - limit.Spent)
                {
                    return Refused($"{spending.Describe(limit)} {more} more weighted tokens would take it past that.");
                }

                host.Record(room.Settings, new OwnerAsked { Kind = Desk.AddPlanBudget, Task = plan.ToString(), Tokens = more, About = key });
                return new ToolCallResult($"Recorded. Salon adds {more} weighted tokens to the budget of plan {plan} and has its stopped tasks go on, and tells you only if it could not.", 0);
            }
            catch (SalonSetupException e)
            {
                // What the plan has used cannot be counted without the weights salon.json gives.
                return Refused(e.Message);
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException or System.Text.Json.JsonException)
            {
                return Refused($"The plan's log could not be read just now: {e.Message}");
            }
        }

        private ToolCallResult Carry(string tool, IReadOnlyList<string> select) =>
            room._reading.Call(tool, select) ?? tool switch
            {
                Desk.ListTasks => List(),
                Desk.TaskStatus when select is [{ } id] => Status(id, ""),
                Desk.TaskStatus when select is [{ } id, { } step] => Status(id, step),
                Desk.StepEvidence when select is [{ } id, { } step, { } attempt, { } part] => Evidence(id, step, attempt, part),
                Desk.TaskChanges when select is [{ } id] => Changes(id, ""),
                Desk.TaskChanges when select is [{ } id, { } file] => Changes(id, file),
                // Without `writes`, so that the refusal says how to give it.
                Desk.ProposeTask when select is [{ } name, { } description, { } workflow, { } budget, { } why] => Propose(name, description, workflow, budget, why, "", ""),
                Desk.ProposeTask when select is [{ } name, { } description, { } workflow, { } budget, { } why, { } writes] => Propose(name, description, workflow, budget, why, writes, ""),
                Desk.ProposeTask when select is [{ } name, { } description, { } workflow, { } budget, { } why, { } writes, { } steps] => Propose(name, description, workflow, budget, why, writes, steps),
                Desk.ProposeTask when select is [{ } name, { } description, { } workflow, { } budget, { } why, { } writes, { } steps, { } builds] => Propose(name, description, workflow, budget, why, writes, steps, builds),
                Desk.ProposeTask when select is [{ } name, { } description, { } workflow, { } budget, { } why, { } writes, { } steps, { } builds, { } rewrites] => Propose(name, description, workflow, budget, why, writes, steps, builds, rewrites),
                Desk.ProposeTask when select is [{ } name, { } description, { } workflow, { } budget, { } why, { } writes, { } steps, { } builds, { } rewrites, { } models] => Propose(name, description, workflow, budget, why, writes, steps, builds, rewrites, models),
                Desk.ProposeTask when select is [{ } name, { } description, { } workflow, { } budget, { } why, { } writes, { } steps, { } builds, { } rewrites, { } models, { } reshapes] => Propose(name, description, workflow, budget, why, writes, steps, builds, rewrites, models, reshapes),
                Desk.ProposeTask when select is [{ } name, { } description, { } workflow, { } budget, { } why, { } writes, { } steps, { } builds, { } rewrites, { } models, { } reshapes, { } after] => Propose(name, description, workflow, budget, why, writes, steps, builds, rewrites, models, reshapes, after),
                Desk.ProposeTask when select is [{ } name, { } description, { } workflow, { } budget, { } why, { } writes, { } steps, { } builds, { } rewrites, { } models, { } reshapes, { } after, { } rights] => Propose(name, description, workflow, budget, why, writes, steps, builds, rewrites, models, reshapes, after, rights),
                Desk.ProposeTask when select is [{ } name, { } description, { } workflow, { } budget, { } why, { } writes, { } steps, { } builds, { } rewrites, { } models, { } reshapes, { } after, { } rights, { } mends] => Propose(name, description, workflow, budget, why, writes, steps, builds, rewrites, models, reshapes, after, rights, mends),
                Desk.WithdrawProposal when select is [{ } proposal] => WithdrawProposal(proposal),
                SpecialistAgent.Withdraw when select is [{ } fork, { } reason] => WithdrawFork(fork, reason),
                Questions.Choose when select is [{ } fork, { } options, { } elevated, { } why, { } stake] => Choose(fork, options, elevated, why, stake, about: "", holds: "", blocks: ""),
                // The sources before what it is about are a Specialist's, and the Desk names none.
                Questions.Choose when select is [{ } fork, { } options, { } elevated, { } why, { } stake, "", { } about] => Choose(fork, options, elevated, why, stake, about, holds: "", blocks: ""),
                Questions.Choose when select is [{ } fork, { } options, { } elevated, { } why, { } stake, "", { } about, { } holds, { } blocks] => Choose(fork, options, elevated, why, stake, about, holds, blocks),
                Desk.HandOver when select is [{ } note] => HandoverMoves.HandOver(host, room.Settings, note),
                Desk.Note when select is [("add" or "replace" or "remove") and var action, { } first] => Note(action, first),
                Desk.Note when select is [("add" or "replace" or "remove") and var action, { } first, { } second] => Note(action, first, second),
                Desk.RepositoryState when select.Count == 0 => State(),
                Desk.PassUp when select is [{ } about, { } line] => PassUp(about, line, "", ""),
                Desk.PassUp when select is [{ } about, { } line, { } title, { } act] => PassUp(about, line, title, act),
                Desk.AddPlanBudget when select is [{ } plan, { } tokens] => AddPlanBudget(plan, tokens),
                Desk.ReadPlanChanges when select is [{ } plan] => PlanChangeWaiting(plan),
                Desk.DraftAct when select is [{ } act, { } target, { } text] => DraftAct(act.Trim(), target.Trim(), text, ""),
                Desk.DraftAct when select is [{ } act, { } target, { } text, { } about] => DraftAct(act.Trim(), target.Trim(), text, about),
                Desk.WithdrawDraft when select is [{ } draft, { } reason] => WithdrawDraft(draft, reason),
                Desk.NoActionNeeded when select is [{ } why] => ConfirmNoAction(why),
                AgentReports.Tool => host.Report(room.Settings, select),
                Recommendable.Read or Recommendable.Recommend or Recommendable.Withdraw =>
                    new RoomRecommending(room._archive, room._sourceControl, room._config, room._dataFolder, room.Repository, specialist: null)
                        .Call(tool, select, e => host.Record(room.Settings, e)),
                SpecialistListening.Tool when select.Count == 6 => Listeners(select),
                SpecialistListening.Tool or Desk.NoActionNeeded or Desk.DraftAct or Desk.ReadPlanChanges or Desk.AddPlanBudget or Desk.PassUp or Desk.RepositoryState or Desk.TaskStatus or Desk.StepEvidence or Desk.TaskChanges or Desk.ListFriction or Desk.ListFeedback or Desk.ReadFeedback or Desk.MarkFeedback or Desk.ProposeTask or Desk.WithdrawProposal or Desk.WithdrawDraft or Questions.Choose or SpecialistAgent.Withdraw or Desk.HandOver or Desk.Note => Refused("That is not how this tool is called."),
                _ => Refused($"There is no tool called '{(tool.Length <= 40 ? tool : tool[..40])}'."),
            };

        private ToolCallResult Evidence(string task, string step, string attempt, string part)
        {
            if (!AttemptEvidenceText.TryAsked("attempt", attempt, out var asked, out var refused)
                || !AttemptEvidenceText.TryAsked("part", part, out var wanted, out refused))
            {
                return Refused(refused!);
            }

            var (id, name) = (task.Trim(), step.Trim());
            try
            {
                var (saved, log) = room._archive.SavedIdentified(id);
                if (saved.Workflow.FindStep(name) is null)
                {
                    return Refused($"The task has no step '{Desk.Brief(name)}'. Its steps are: {string.Join(", ", saved.Workflow.Steps.Select(s => s.Id))}.");
                }

                if (AttemptEvidence.Read(saved, log, name, asked, room._config, out var refusal) is not { } evidence)
                {
                    return Refused(refusal!);
                }

                var parts = AttemptEvidenceText.Parts(evidence);
                var at = wanted ?? 1;
                if (at < 1 || at > parts.Count)
                {
                    return Refused($"There is no part {at}. This answer has {parts.Count} part(s), numbered from 1.");
                }

                // Before the answer is given, so that no session holds evidence that is not marked with its checkout.
                RecordShown(evidence);
                return new ToolCallResult(parts[at - 1], 0);
            }
            catch (SalonSetupException e) when (e.Error == SetupError.TaskNotFound)
            {
                return Refused($"There is no task '{Desk.Brief(id)}' in this repository.{(Addresses.Parse(id) is null ? "" : " A task with no task.json is not found by its address: name it by its id.")}");
            }
            catch (SalonSetupException e)
            {
                return Refused($"{e.Message} So nothing is known of what it shows.");
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException)
            {
                return Refused($"The task's records could not be read just now, so nothing is known of what they show: {e.Message}");
            }
        }

        private void RecordShown(AttemptEvidence evidence)
        {
            if (evidence.Starts.Count == 0)
            {
                return;
            }

            var checkout = GateSources.CheckoutOf(room._archive.Root);
            RecordReference[] records = [.. evidence.Starts.Select(s => new RecordReference(room.Repository, checkout, evidence.TaskId, evidence.Log, s.Seq))];
            var turn = ConversationHost.Read(room.Settings.Directory).OpenTurn ?? 0;
            host.RecordIf(room.Settings, state => !state.HasGiven(records), new EvidenceShown { Turn = turn, Records = records });
        }

        private ToolCallResult Listeners(IReadOnlyList<string> select)
        {
            var name = select[1].Trim();
            if (name.Length == 0)
            {
                return Refused("Give `specialist` the Specialist's name.");
            }

            try
            {
                var repository = SourceRepositories.Open(room._sourceControl, room._archive.Root);
                var listeners = new SpecialistListeners(room._dataFolder, room._time);
                if (select[0] != "promote")
                {
                    return listeners.Call(repository, name, SpecialistListening.Desk, select);
                }

                var names = select[2].Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
                var (description, refusal) = listeners.Promotion(repository, name, names, out var definition);
                return description is null
                    ? Refused(refusal!)
                    : Propose("Promote listeners", description, SpecialistDrafting.Workflow, "0", $"Local listener edits of {name} become shared defaults.", definition!, "");
            }
            catch (Exception e) when (e is SpecialistActivationException or Salon.SourceControl.SourceControlException)
            {
                return Refused($"The listeners could not be read or kept: {e.Message}");
            }
        }

        /// <summary>
        /// Says of each task, only of one that is merged, whether its merged commit is in the last commit. All are asked
        /// of source control at once, and nothing is asked where none is merged.
        /// </summary>
        private static class LastCommitChecker
        {
            public static Func<TaskView, Desk.LastCommitCheck> Check(DeskRoom room, IEnumerable<TaskView> tasks)
            {
                string[] commits = [.. tasks.Select(Merged).OfType<string>()];
                IReadOnlyDictionary<string, bool?> judged = new Dictionary<string, bool?>();
                if (commits.Length > 0)
                {
                    try
                    {
                        // So that the head is asked at each call.
                        room._lastCommit.Forget();
                        var repository = SourceRepositories.Open(room._lastCommit, room._archive.Root);
                        judged = room._landedWork.Judge(repository, commits, repository.Head());
                    }
                    catch (Salon.SourceControl.SourceControlException)
                    {
                        // Opening or reading the head failed: none is known.
                    }
                }

                return task => Merged(task) is not { } commit ? Desk.LastCommitCheck.NotAsked : judged.GetValueOrDefault(commit) switch
                {
                    true => Desk.LastCommitCheck.In,
                    false => Desk.LastCommitCheck.NotIn,
                    null => Desk.LastCommitCheck.Unknown,
                };
            }

            private static string? Merged(TaskView task) =>
                task is { Finished: true, Outcome: TaskOutcome.Approved, GivenUp: false, Merge: { Done: true, Commit: { } commit } } ? commit : null;
        }

        /// <summary>The state of source control, read and not changed.</summary>
        private ToolCallResult State()
        {
            try
            {
                var repository = SourceRepositories.Open(room._sourceControl, room._archive.Root);
                var branch = repository.CheckedOutBranch();
                var id = repository.Head();
                var head = id.Length > 12 ? id[..12] : id;
                var last = repository.Describe(id);
                IReadOnlyList<string> submodules = repository.ReadFileAt(id, ".gitmodules") is { } named
                    ? [.. repository.SubmodulesAt(id, Desk.SubmodulePaths(named)).Select(submodule => submodule.Path)]
                    : [];
                IReadOnlyList<string> shared = submodules.Count > 0
                    ? [.. LibrarySourceControl.Given(repository, room._sourceControl, room._dataFolder)?.Libraries.Select(library => library.Path) ?? []]
                    : [];
                return new ToolCallResult(Desk.RepositoryStateText(branch, head, last.Subject, last.Time, repository.UnderWay(), repository.UncommittedPaths(), submodules, shared), 0);
            }
            catch (Salon.SourceControl.SourceControlException e)
            {
                return Refused($"The state of source control could not be read: {Desk.Brief(e.Message)}");
            }
        }

        private ToolCallResult List()
        {
            var apart = room.Apart();
            var check = LastCommitChecker.Check(room, apart[false]);
            var lines = apart[false].Select(t => Desk.Line(t, check(t))).ToList();
            if (lines.Count == 0)
            {
                lines.Add("This repository has no tasks.");
            }
            else if (apart[false].First().PauseProblem is { } unread)
            {
                lines.Add($"Whether any task is paused is not known. {unread}");
            }

            if (apart[true].Count() is > 0 and var hidden)
            {
                lines.Add($"{hidden} more archived by the user and not listed. `{Desk.TaskStatus}` still opens one by its id.");
            }

            return new ToolCallResult(string.Join('\n', lines), 0);
        }

        /// <param name="step">One of the task's steps, to be told of every attempt of it, or empty for the task as a whole.</param>
        private ToolCallResult Status(string id, string step)
        {
            var apart = room.Apart();
            foreach (var archived in new[] { false, true })
            {
                if (apart[archived].FirstOrDefault(t => t.Is(id.Trim())) is not { } listed)
                {
                    continue;
                }

                if (room.Whole(listed) is not { } task)
                {
                    return Unread(listed);
                }

                if (step.Trim().Length == 0)
                {
                    var unchanged = new UnchangedPassStore(room._dataFolder).Of(room._archive.Root)?.Where(pass => pass.TaskId == task.TaskId).ToList();
                    return new ToolCallResult(Desk.Status(task, room.Workflow(task.TaskId), archived, LastCommitChecker.Check(room, [task])(task), unchanged, room.FrictionOf(task.TaskId)), 0);
                }

                return Desk.StepStatus(task, step.Trim()) is { } told
                    ? new ToolCallResult(told, 0)
                    : Refused($"The task has no step '{Desk.Brief(step)}'. Its steps are: {string.Join(", ", task.Steps.Select(s => s.Step.Id))}.");
            }

            return Refused($"There is no task '{Desk.Brief(id)}' in this repository.");
        }

        private static ToolCallResult Unread(TaskView task) =>
            Refused($"The log of task `{task.Reference}` could not be read just now, so nothing is known of what it holds. Ask again.");

        /// <param name="file">A file to be given whole as the task's last commit holds it, or empty for the task's diff.</param>
        private ToolCallResult Changes(string id, string file)
        {
            if (room.Tasks().FirstOrDefault(t => t.Is(id.Trim())) is not { } listed)
            {
                return Refused($"There is no task '{Desk.Brief(id)}' in this repository.");
            }

            if (room.Whole(listed) is not { } task)
            {
                return Unread(listed);
            }

            if (task.BaseCommit is not { } from || (task.WorkHead ?? task.Head) is not { } to || from == to)
            {
                return new ToolCallResult("It has changed no files.", 0);
            }

            var path = file.Trim().Replace('\\', '/');
            if (path.Length > Desk.LongestPath)
            {
                return Refused("That is too long to be a file's path.");
            }

            if (path.Length == 0)
            {
                return room._archive.Change(from, to) is { } diff
                    ? new ToolCallResult(Desk.Cut(diff, Desk.ChangesLimit, $"Give `{Desk.TaskChanges}` a file to read that file whole."), 0)
                    : Refused("Its changes could not be read.");
            }

            return room._archive.FileAt(to, path) is { } text
                ? new ToolCallResult(Desk.Cut(text, Desk.FileLimit), 0)
                : Refused($"'{Desk.Brief(path)}' is not a file as the task left it. Give its path from the repository's root, as the diff names it.");
        }

        /// <param name="steps">A workflow assembled for this task, as a document of steps and loops, or empty where <paramref name="workflow"/> names one.</param>
        /// <param name="writes">The paths and patterns the task must change, a line each; empty only for a workflow that writes nothing.</param>
        /// <param name="builds">The steps of a plan that is not approved which the task builds, separated by commas; empty for none.</param>
        /// <param name="rewrites">The plans, not approved, that the task rewrites in place, separated by commas, the first the lead; empty for none. Any plan refused refuses the proposal.</param>
        /// <param name="reshapes">The plans, approved or not, that the task splits or rewrites, separated by commas; empty for none.</param>
        /// <param name="after">The tasks, proposals and plan steps or gates that the proposal waits on once approved, separated by commas; empty for none. Any refused refuses the proposal.</param>
        /// <param name="rights">The rights to add to the named workflow's steps for this task, as JSON from a step's id to its rights; empty for none.</param>
        /// <param name="mends">The address of a plan's step with a standing failure that the task mends; empty for none.</param>
        private ToolCallResult Propose(string name, string description, string workflow, string budget, string why, string writes, string steps, string builds = "", string rewrites = "", string models = "", string reshapes = "", string after = "", string rights = "", string mends = "")
        {
            (name, description, workflow, why) =(name.Trim(), description.Trim(), workflow.Trim(), why.Trim());
            if (description.Length == 0)
            {
                return Refused("Say what the task is to do.");
            }

            if (TaskNames.NameRefusal(name) is { } unnamed)
            {
                return Refused($"{unnamed} Give the task a name of a few plain words, at most {TaskNames.Longest} characters.");
            }

            Dictionary<string, string>? choices = null;
            if (models.Length > 0)
            {
                try
                {
                    using var document = JsonDocument.Parse(models);
                    choices = document.RootElement.EnumerateObject().ToDictionary(p => p.Name, p => p.Value.GetString() ?? "");
                }
                catch (Exception e) when (e is JsonException or ArgumentException or InvalidOperationException)
                {
                    return Refused("Give stepModels as an object mapping each agent step id to a model name, which may be followed by `:effort`.");
                }

                if (room._config is null)
                {
                    return Refused("The repository's models could not be read.");
                }
            }

            IReadOnlyDictionary<string, IReadOnlyList<StepRight>>? added = null;
            if (rights.Length > 0)
            {
                if (!string.IsNullOrWhiteSpace(steps))
                {
                    return Refused("`rights` goes with a named workflow only. Give assembled steps their rights in the steps themselves.");
                }

                try
                {
                    added = SalonJson.ParseAddedRights(rights);
                }
                catch (JsonException)
                {
                    return Refused("""Give rights as an object mapping a step's id to a list of rights, such as { "plan": [ { "name": "search" } ] }. A right has a `name`, and for `web-read` either `hosts` or `any`. Give no other key, no null, and each step id and key once.""");
                }

                if (room._config is null)
                {
                    return Refused("The repository's configuration could not be read, so no right can be added.");
                }
            }

            Salon.Core.Workflow? assembled = null;
            Salon.Core.Workflow? named = null;
            // The named workflow as read, also where the proposal does not keep it.
            Salon.Core.Workflow? asRead = null;
            if (string.IsNullOrWhiteSpace(steps))
            {
                if (!room.Workflows.Contains(workflow))
                {
                    return Refused($"'{workflow}' is not a workflow of this repository. There are: {string.Join(", ", room.Workflows)}.");
                }

                named = asRead = room.ReadNamed(workflow);
                if (added is not null)
                {
                    if (named is null)
                    {
                        return Refused($"The workflow '{workflow}' could not be read, so no right can be added.");
                    }

                    if (added.Keys.FirstOrDefault(step => named.FindStep(step) is null) is { } unknown)
                    {
                        return Refused($"The workflow '{workflow}' has no step '{Desk.Brief(unknown)}'. Its steps are: {string.Join(", ", named.Steps.Select(s => s.Id))}.");
                    }

                    named = Rights.Adding(named, added);
                    var unoffered = named.Steps.SelectMany(s => Rights.Refusals(s, room._config!)).ToList();
                    if (unoffered.Count > 0)
                    {
                        return Refused($"Those rights cannot be granted:\n{string.Join('\n', unoffered.Select(p => $"- {p}"))}");
                    }
                }

                if (room._config is { } config && named is not null)
                {
                    var (bound, refused) = BindNamed(named, config, choices);
                    if (refused is not null)
                    {
                        return Refused(refused);
                    }

                    named = bound;
                }
                else if (choices is not null)
                {
                    return Refused($"The workflow '{workflow}' could not be read.");
                }
                else if (named?.Steps.Any(s => s.Rights is { Count: > 0 }) != true)
                {
                    named = null;
                }
            }
            else
            {
                (assembled, var unrunnable) = Assemble(steps, workflow, room._config, room.Workflows, choices);
                if (unrunnable is not null)
                {
                    return Refused(unrunnable);
                }

                workflow = Assembly.Id;
            }

            if (!long.TryParse(budget.Trim(), NumberStyles.None, CultureInfo.InvariantCulture, out var tokens))
            {
                return Refused("A budget is a whole number of weighted tokens, or 0 for the repository's own.");
            }

            IReadOnlyList<string>? building = null;
            string? rewriting = null;
            var given = builds.Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
            IReadOnlyList<string>? reshaping = null;
            var reshaped = reshapes.Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
            MendedFailure? mending = null;
            if (!string.IsNullOrWhiteSpace(mends))
            {
                if (given.Length > 0 || !string.IsNullOrWhiteSpace(rewrites) || reshaped.Length > 0)
                {
                    return Refused("A task that mends a failed step or follow-up is a task of no plan. Give `mends` without `builds`, `rewrites` or `reshapes`.");
                }

                (mending, var unmendable) = Mending(mends.Trim(), assembled ?? asRead);
                if (unmendable is not null)
                {
                    return Refused(unmendable);
                }
            }

            if (given.Length > 0 || !string.IsNullOrWhiteSpace(rewrites) || reshaped.Length > 0)
            {
                try
                {
                    var repository = SourceRepositories.Open(room._sourceControl, room._archive.Root);
                    var prefix = Addresses.PrefixFor((room._config ?? ConfigLoader.Load(repository.RootFolder)).Prefix, Path.GetFileName(repository.RootFolder));
                    var head = repository.Head();
                    if (given.Length > 0)
                    {
                        building = PlanTasks.ForBuilding(repository, given, prefix, head, room._archive);
                    }

                    if (!string.IsNullOrWhiteSpace(rewrites))
                    {
                        rewriting = string.Join(", ", PlanTasks.ForRewriting(repository, rewrites, workflow, prefix, head, room._archive).Select(r => r.Plan.ToString()));
                    }

                    if (reshaped.Length > 0)
                    {
                        reshaping = PlanTasks.ForReshaping(repository, reshaped, prefix, head);
                    }
                }
                catch (SalonSetupException e)
                {
                    return Refused(e.Message);
                }
                catch (Exception e) when (e is Salon.SourceControl.SourceControlException or IOException or UnauthorizedAccessException)
                {
                    return Refused($"The repository could not be read: {e.Message}");
                }

                // One another checkout's Desk left open cannot be answered here, so it holds no step back.
                if (building is not null && ConversationHost.Read(room.Settings.Directory).ToldTo(GateSources.CheckoutOf(room._archive.Root)).Proposals.Where(p => p.Open || p.Waiting).FirstOrDefault(p => p.Asked.Builds?.Any(held => building.Any(step => PlanTasks.Overlaps(held, step))) == true) is { } open)
                {
                    return Refused($"Proposal {open.Asked.Id}, which waits on the user or on other work, builds {string.Join(", ", open.Asked.Builds!)}.");
                }
            }

            var awaiting = new List<string>();
            foreach (var item in after.Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries))
            {
                if (Addresses.ParseAfter(item) is not { Thing.Kind: Addresses.Task or Addresses.Proposal or Addresses.Plan } read)
                {
                    return Refused($"'{Desk.Brief(item)}' cannot be waited on. Give a task (SAL-TK-n), a proposal (SAL-PR-n) or a plan's step or gate (SAL-PL-63f).");
                }

                var address = read.ToString();
                if (!awaiting.Contains(address, StringComparer.Ordinal))
                {
                    awaiting.Add(address);
                }
            }

            foreach (var address in awaiting)
            {
                var state = room._waits.StateOf(address);
                if (state.Standing == AwaitedStanding.Unknown)
                {
                    return Refused($"The proposal cannot wait on {address}. {state.Reason}");
                }

                if (Addresses.Parse(address) is { Kind: Addresses.Proposal } proposal
                    && !ConversationHost.Read(room.Settings.Directory).ToldTo(GateSources.CheckoutOf(room._archive.Root)).Proposals.Any(p => Addresses.Parse(p.Asked.Id) == proposal))
                {
                    return Refused($"The proposal cannot wait on {address}: it is a proposal of another checkout's Desk, which this Desk cannot see.");
                }

                if (state.Standing == AwaitedStanding.Done)
                {
                    return Refused($"The proposal cannot wait on {address}: it is done already. {state.Reason}");
                }

                if (state.Standing == AwaitedStanding.EndedUnmerged)
                {
                    return Refused($"The proposal cannot wait on {address}: it ended without being merged. {state.Reason}");
                }

                if (Addresses.ParseAfter(address) is { Letter: not null } && building?.FirstOrDefault(step => PlanTasks.Overlaps(step, address)) is { } built)
                {
                    return Refused($"The proposal cannot wait on {address}: it builds {built} itself.");
                }
            }

            var check = DeskRoom.CheckWrites(room._sourceControl, room._archive.Root, room._config, room.Workflows, writes, description, workflow, assembled ?? asRead);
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
                (var minted, uncommitted) = MintProposalAddress();
                id = minted.ToString();
            }
            catch (Exception e) when (e is SalonSetupException or CatalogueException or Salon.SourceControl.SourceControlException or IOException or UnauthorizedAccessException)
            {
                return Refused($"The proposal could not be given an address: {e.Message}");
            }

            var proposed = new TaskProposed { Id = id, Name = name, Description = description, Workflow = workflow, Assembled = assembled, Named = named, AddedRights = added, Budget = tokens, Where = Desk.Alongside, Why = why, Builds = building, Rewrites = rewriting, Reshapes = reshaping, After = awaiting.Count == 0 ? null : awaiting, Writes = check.Entries, Mends = mending };
            host.Record(room.Settings, proposed);
            var waits = awaiting.Count == 0 ? "" : $" Once approved, it waits on {string.Join(", ", awaiting)} and is made when all have merged.";
            var notes = check.Notes.Count == 0 ? "" : $"\n{string.Join('\n', check.Notes.Select(n => $"- {n}"))}";
            return new ToolCallResult($"Put to the user as proposal {id}. Nothing has started.{waits} You will be told at your next turn whether they approved it, changed it or turned it down.{(uncommitted is null ? "" : $" {uncommitted}")}{notes}", 0);
        }

        /// <summary>The failure that a proposal to mend this step or follow-up would mend, or why it may mend none.</summary>
        private (MendedFailure? Failure, string? Refusal) Mending(string mends, Salon.Core.Workflow? workflow)
        {
            var record = Addresses.Parse(mends) is { Kind: Addresses.FollowUp } address ? address : (Address?)null;
            var parsed = Addresses.ParseStep(mends);
            if (parsed is null && record is null)
            {
                return (null, $"'{Desk.Brief(mends)}' is no step of a plan and no follow-up. Give `mends` the full address of a step or part, such as SAL-PL-5c, or of a follow-up, such as SAL-FU-1.");
            }

            if (workflow is null || AuthorScopes(workflow).Count == 0)
            {
                return (null, "The workflow writes nothing, so its task can mend nothing. Choose one that changes files.");
            }

            if (record is { } followUp)
            {
                return MendingRecord(followUp);
            }

            var step = parsed!.Value;

            try
            {
                var state = new PlanLog(room._archive.Root, step.Plan).State();
                var repository = SourceRepositories.Open(room._sourceControl, room._archive.Root);
                var standing = state is { Approved: true, Declined: null } && PlanEscalations.Judged(repository, state) is { } document
                    ? HumanSteps.Standing(document, state).FirstOrDefault(failure => failure.Letter == step.Letter)
                    : null;
                if (standing is null || HumanSteps.MendOf(state, standing) is not null)
                {
                    return (null, $"{step} has no standing failure, so there is nothing to mend.");
                }

                // A merged mend of an earlier failure is done with; any other holds the step.
                if (room._waits.Mends(step.Plan, state.Into).FirstOrDefault(mend => mend.Of.Step == step.ToString() && (mend.Commit is null || mend.Of.Failure == standing.Seq)) is { } other)
                {
                    return (null, $"Proposal {other.Proposal} mends {step} and is still open. A step has one mend at a time.");
                }

                return (new MendedFailure(step.ToString(), standing.Seq), null);
            }
            catch (Exception e) when (e is SalonSetupException or Salon.SourceControl.SourceControlException or IOException or UnauthorizedAccessException or JsonException)
            {
                return (null, $"{step} could not be read: {e.Message}");
            }
        }

        private (MendedFailure? Failure, string? Refusal) MendingRecord(Address record)
        {
            try
            {
                var repository = SourceRepositories.Open(room._sourceControl, room._archive.Root);
                if (repository.ReadFileAt(repository.Head(), FollowUpRecord.PathOf(record)) is not { } text
                    || FollowUpRecord.Read(record, text) is not { Standing: { } standing } read
                    || read.MendOf(standing) is not null)
                {
                    return (null, $"{record} has no standing failure, so there is nothing to mend.");
                }

                // A merged mend of an earlier failure is done with; any other holds the record.
                if (room._waits.MendsOfRecord(record, repository.CheckedOutBranch()).FirstOrDefault(mend => mend.Commit is null || mend.Of.Failure == standing) is { } other)
                {
                    return (null, $"Proposal {other.Proposal} mends {record} and is still open. A follow-up has one mend at a time.");
                }

                return (new MendedFailure(record.ToString(), standing), null);
            }
            catch (Exception e) when (e is SalonSetupException or Salon.SourceControl.SourceControlException or IOException or UnauthorizedAccessException or JsonException)
            {
                return (null, $"{record} could not be read: {e.Message}");
            }
        }

        /// <summary>
        /// A fork the person is to settle. It takes an address as a proposal does, and is refused as a task author's fork is.
        /// An empty <paramref name="elevated"/> elevates none.
        /// </summary>
        /// <param name="about">The addresses of the work the fork is about, not the problem that an option's draft is about.</param>
        /// <param name="holds">The addresses of the work that waits on its answer.</param>
        /// <param name="blocks">What waits on it that does not exist yet, in words.</param>
        private ToolCallResult Choose(string fork, string options, string elevated, string why, string stake, string about, string holds, string blocks)
        {
            static string Clean(string text) => text.ReplaceLineEndings("\n").Trim();
            (fork, why, stake, blocks) = (Clean(fork), Clean(why), Clean(stake), Clean(blocks));
            var lifted = Clean(elevated).ToLowerInvariant() is { Length: > 0 } letter ? letter : null;
            var (taken, refusal) = Questions.Fork(fork, options, lifted, why, stake, mayDraft: true);
            if (taken is null)
            {
                return Refused(refusal!);
            }

            // The fork's words passed above, so only what it blocks can be refused here.
            if (blocks.Length > 0 && Questions.AskRefusal(fork, "", blocks) is { } unfitBlocks)
            {
                return Refused(unfitBlocks);
            }

            // Each draft is checked as draft_act checks it, and its subject taken now: the option does not refresh it.
            var checkedOptions = new List<(ForkOption Option, OptionDraft? Draft)>();
            foreach (var option in taken)
            {
                if (option.Draft is not { } offered)
                {
                    checkedOptions.Add((option, null));
                    continue;
                }

                var (draft, unfit) = CheckDraft(offered.Act.Trim(), offered.Target.Trim(), offered.Text, offered.About);
                if (draft is null)
                {
                    return Refused($"The draft of option {option.Id} is refused. {unfit}");
                }

                checkedOptions.Add((option, draft));
            }

            ForkPut put;
            try
            {
                var checkout = GateSources.CheckoutOf(room._archive.Root);
                var desk = ConversationHost.Read(room.Settings.Directory);
                var (named, unfound) = ForkNews.Naming(
                    room._waits,
                    new ForkPut { Id = "", Fork = fork, Options = [], Elevated = lifted, Why = why, Stake = stake, Blocks = blocks },
                    about, holds, desk, desk.ToldTo(checkout), checkout);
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
                (var minted, uncommitted) = MintProposalAddress();
                id = minted.ToString();
                // The catalogue keeps what it minted, so each address is above the ones before it, though the log holds none yet.
                var withIds = new List<ForkOption>();
                foreach (var (option, draft) in checkedOptions)
                {
                    withIds.Add(draft is null ? option : option with { Draft = draft with { Id = MintProposalAddress().Address.ToString() } });
                }

                taken = withIds;
            }
            catch (Exception e) when (e is SalonSetupException or CatalogueException or Salon.SourceControl.SourceControlException or IOException or UnauthorizedAccessException)
            {
                return Refused($"The fork could not be given an address: {e.Message}");
            }

            host.Record(room.Settings, put with { Id = id, Options = taken });
            var untied = string.Concat(checkedOptions.Select(o => o.Draft is { } draft ? Untied(draft) : "").Distinct());
            var advice = put.Advice ? ForkNews.AdviceNote : "";
            return new ToolCallResult($"Put to the user as fork {id}. Nothing has started. You will be told at your next turn which option they took.{advice}{untied}{(uncommitted is null ? "" : $" {uncommitted}")}", 0);
        }

        /// <summary>
        /// Every refusal of a draft, for <see cref="DraftAct"/> and for an option of a fork alike: the draft with the target as the fold
        /// holds it, the text cleaned and the subject taken now; or why it is refused.
        /// </summary>
        private (OptionDraft? Draft, string? Refusal) CheckDraft(string act, string target, string text, string about)
        {
            about = about.Trim();
            if (!DraftActs.Acts.Contains(act))
            {
                return (null, act is "decline" or "revert"
                    ? $"You may not draft a {act}: the user decides it without your words."
                    : $"'{Desk.Brief(act)}' is not an act you may draft. The acts are {string.Join(", ", DraftActs.Acts)}.");
            }

            text = text.ReplaceLineEndings("\n").Trim();
            if (text.Length == 0)
            {
                return (null, "Give the words of the draft: an empty text cannot be sent.");
            }

            if (text.Length > DraftActs.TextLimit)
            {
                return (null, $"The text is {text.Length} characters, and may be at most {DraftActs.TextLimit}.");
            }

            if (target.Length == 0)
            {
                return (null, "Give `target` the task, the plan or the Specialist.");
            }

            try
            {
                var repository = SourceRepositories.Open(room._sourceControl, room._archive.Root);
                var prefix = Addresses.PrefixFor((room._config ?? ConfigLoader.Load(repository.MainRootFolder)).Prefix, Path.GetFileName(repository.MainRootFolder));
                var address = Addresses.Parse(target);
                if (address is { } named && named.Prefix != prefix)
                {
                    return (null, $"'{Desk.Brief(target)}' is not in this repository, whose addresses begin {prefix}. You may draft only for this repository.");
                }

                var (subject, why) = act switch
                {
                    DraftActs.SendBack => GateSubject(target, address),
                    DraftActs.Retry => EscalationSubject(target, address),
                    DraftActs.SendBackLanding => LandingSubject(repository, target, address),
                    _ => RecipientSubject(repository, target, address),
                };
                if (subject is null)
                {
                    return (null, why!);
                }

                if (about.Length > 0)
                {
                    if (act != DraftActs.Message || address is not { Kind: Addresses.Plan } owned)
                    {
                        return (null, "`about` ties only a message to a plan's owner to the problem it was written for. Leave it out here.");
                    }

                    var (key, unfit) = ProblemNamed(owned, about);
                    if (key is null)
                    {
                        return (null, unfit!);
                    }

                    subject = DraftActs.RecipientSubject(owned.ToString(), key);
                }

                if (act is DraftActs.SendBack or DraftActs.Retry)
                {
                    // A task is named by its address or its id; the fold replaces only for an equal target.
                    var taskId = address is { Kind: Addresses.Task } task ? room._archive.TaskIdOf(task) : target;
                    target = taskId is null ? target : room._archive.AddressOf(taskId)?.ToString() ?? target;
                }

                return (new OptionDraft(act, target, text) { Subject = subject, Checkout = GateSources.CheckoutOf(room._archive.Root) }, null);
            }
            catch (Exception e) when (e is SalonSetupException or CatalogueException or Salon.SourceControl.SourceControlException or IOException or UnauthorizedAccessException or System.Text.Json.JsonException)
            {
                return (null, $"The draft could not be recorded: {e.Message}");
            }
        }

        /// <summary>The key of the occurrence that stands of what <paramref name="about"/> names, or why a message cannot be tied to it.</summary>
        private (string? Key, string? Why) ProblemNamed(Address plan, string about)
        {
            var parts = about.Split('/', 2);
            if (parts.Length != 2 || Addresses.Parse(parts[0]) is not { Kind: Addresses.Plan } named)
            {
                return (null, "Give `about` as salon gave it: a plan's address, a stroke, and what waits.");
            }

            if (named != plan)
            {
                return (null, $"'{Desk.Brief(about)}' is a matter of {named}, and the message is for the owner of {plan}.");
            }

            var state = new PlanLog(room._archive.Root, plan).State();
            var told = ConversationHost.Read(room.Settings.Directory).Told;
            var spent = room._spending.Listed(room._dataFolder, room.Repository, room._archive.Root).TryPlan(plan, state);
            var standing = PlanEscalations.Named(room._archive, state, spent, parts[1]);
            if (standing.Count == 0)
            {
                return (null, $"Nothing that '{Desk.Brief(about)}' names stands now.");
            }

            var key = standing.LastOrDefault(e => told.ContainsKey(Escalations.DeskKey(plan, e.Key)))?.Key;
            return key is null ? (null, $"Salon has not told you of '{Desk.Brief(about)}'.") : (key, null);
        }

        /// <summary>What to add to the answer for a message tied to nothing while matters of its plan wait with the Desk.</summary>
        private string Untied(OptionDraft draft)
        {
            if (draft.Act != DraftActs.Message || DraftActs.TiedProblem(draft.Subject) is not null || Addresses.Parse(draft.Target) is not { Kind: Addresses.Plan } plan)
            {
                return "";
            }

            try
            {
                var state = new PlanLog(room._archive.Root, plan).State();
                var conversation = ConversationHost.Read(room.Settings.Directory);
                var spent = room._spending.Listed(room._dataFolder, room.Repository, room._archive.Root).TryPlan(plan, state);
                var waiting = PlanEscalations.Current(room._archive, state, spent)
                    .Where(e => Escalations.With(state.Passes, e.Key) == Escalations.Desk)
                    .Where(e => conversation.Told.ContainsKey(Escalations.DeskKey(plan, e.Key)) && !conversation.Passed.ContainsKey(Escalations.DeskKey(plan, e.Key)))
                    .Select(e => $"`{Escalations.DeskAbout(plan, e.About)}`")
                    .Distinct()
                    .ToList();
                return waiting.Count == 0
                    ? ""
                    : $" The message for {plan} is tied to no problem, though {string.Join(", ", waiting)} waits with you. If you wrote it for one of these, draft it again with that as `about`: it then goes out of date when the problem is settled.";
            }
            catch (Exception e) when (e is SalonSetupException or IOException or UnauthorizedAccessException or System.Text.Json.JsonException)
            {
                // The draft stands whether or not the plan can be read.
                return "";
            }
        }

        private ToolCallResult DraftAct(string act, string target, string text, string about)
        {
            var (draft, refusal) = CheckDraft(act, target, text, about);
            if (draft is null)
            {
                return Refused(refusal!);
            }

            string id;
            string? uncommitted;
            try
            {
                (var minted, uncommitted) = MintProposalAddress();
                id = minted.ToString();
                host.Record(room.Settings, new DraftMade { Id = id, Act = draft.Act, Target = draft.Target, Subject = draft.Subject, Text = draft.Text, Checkout = draft.Checkout });
            }
            catch (Exception e) when (e is SalonSetupException or CatalogueException or Salon.SourceControl.SourceControlException or IOException or UnauthorizedAccessException or System.Text.Json.JsonException)
            {
                return Refused($"The draft could not be recorded: {e.Message}");
            }

            (act, target) = (draft.Act, draft.Target);
            return new ToolCallResult($"Recorded as draft {id}. The user reads it, may edit it, and sends it; nothing is sent until they do. A new draft for {target} and {act} replaces it.{Untied(draft)}{(uncommitted is null ? "" : $" {uncommitted}")}", 0);
        }

        /// <summary>The task's log and what it folds to, or why neither can be had.</summary>
        private (string? Why, IReadOnlyList<TaskEvent> Events, TaskState? State) TaskOf(string target, Address? address)
        {
            var id = address is { Kind: Addresses.Task } task ? room._archive.TaskIdOf(task) : room._archive.TaskIds().FirstOrDefault(i => i == target);
            if (id is null)
            {
                return ($"There is no task '{Desk.Brief(target)}' in this repository.", [], null);
            }

            var read = room._archive.Events(id).ReadFrom(0);
            return read.Problem is not null
                ? ($"The task's log could not be read just now, so nothing is known of what waits: {read.Problem}", [], null)
                : (null, read.Events, TaskState.Fold(read.Events));
        }

        private (string? Subject, string? Why) GateSubject(string target, Address? address)
        {
            var (why, events, state) = TaskOf(target, address);
            if (state is null)
            {
                return (null, why);
            }

            return state is { Outcome: TaskOutcome.AwaitingGate, CurrentStep: { } gate } && events.OfType<GateOpened>().LastOrDefault(g => g.StepId == gate) is { } opened
                ? (DraftActs.GateSubject(gate, opened.Seq), null)
                : (null, $"Task '{Desk.Brief(target)}' waits at no gate, so it cannot be sent back.");
        }

        private (string? Subject, string? Why) EscalationSubject(string target, Address? address)
        {
            var (why, events, state) = TaskOf(target, address);
            if (state is null)
            {
                return (null, why);
            }

            return state is { Outcome: TaskOutcome.Escalated, Finished: false, GivenUp: false } && events.OfType<Escalated>().LastOrDefault() is { } escalated
                ? (DraftActs.EscalationSubject(escalated.Seq), null)
                : (null, $"Task '{Desk.Brief(target)}' is not waiting after escalating, so it cannot be retried.");
        }

        private (string? Subject, string? Why) LandingSubject(IRepository repository, string target, Address? address)
        {
            if (address is not { Kind: Addresses.Plan } plan)
            {
                return (null, "A landing is sent back by the plan's address, such as SAL-PL-2.");
            }

            var (landing, why) = PlanLandings.WaitingNow(repository, plan, new PlanLog(room._archive.Root, plan).State());
            return landing is null ? (null, why) : (DraftActs.LandingSubject(landing.Gate, landing.Commit), null);
        }

        private (string? Subject, string? Why) RecipientSubject(IRepository repository, string target, Address? address)
        {
            if (address is { Kind: Addresses.Task } || (address is null && room._archive.TaskIds().Contains(target)))
            {
                return (null, "A task's agent cannot be messaged. Message the plan's owner or a Specialist.");
            }

            if (address is { Kind: Addresses.Plan } plan)
            {
                var state = new PlanLog(room._archive.Root, plan).State();
                PlanDocument? document = null;
                try
                {
                    document = state is { Branch: { } branch, Document: { } path } && repository.ReadFileAt(repository.ResolveBranch(branch), path) is { } text ? Plans.Read(plan, text) : null;
                }
                catch (Salon.SourceControl.SourceControlException)
                {
                }

                return Owner.Ended(plan, state, document) is { } ended ? (null, ended) : (DraftActs.RecipientSubject(plan.ToString()), null);
            }

            if (address is not null)
            {
                return (null, $"'{Desk.Brief(target)}' is neither a plan nor a Specialist, so it cannot be messaged.");
            }

            var standing = new SpecialistActivations(room._dataFolder).Look(repository, target);
            return standing.Effective is null ? (null, SpecialistRoom.NothingRuns(standing)) : (DraftActs.RecipientSubject(target), null);
        }

        /// <summary>The next proposal address of the repository's catalogue, above those of the Desk's proposals and forks. It spends no task number.</summary>
        private (Address Address, string? Uncommitted) MintProposalAddress()
        {
            var main = SourceRepositories.Open(room._sourceControl, room._archive.Root).MainRootFolder;
            return DeskRoom.MintProposalAddress(room._catalogues, main, room._config, ConversationHost.Read(room.Settings.Directory));
        }

        private ToolCallResult WithdrawDraft(string id, string reason)
        {
            id = id.Trim();
            reason = DraftActs.Clean(reason);
            if (reason.Length is 0 or > DraftActs.TextLimit)
            {
                return Refused($"Say why you take the draft back, in at most {DraftActs.TextLimit} characters. The user reads it.");
            }

            try
            {
                var repository = SourceRepositories.Open(room._sourceControl, room._archive.Root);
                var sends = new DraftSends(host, room.Settings, GateSources.CheckoutOf(room._archive.Root), Environment.ProcessId, ProcessIdentity.StartOf(Environment.ProcessId));
                var (done, why) = sends.Withdraw(id, made => DraftSends.TargetHolds(room._dataFolder, room.Repository, repository.MainRootFolder, room._archive, room._sourceControl, made), reason);
                return done ? new ToolCallResult("Withdrawn. The user can no longer send it. Tell them so.", 0) : Refused(why);
            }
            catch (Exception e) when (e is SalonSetupException or Salon.SourceControl.SourceControlException or IOException or UnauthorizedAccessException or System.Text.Json.JsonException)
            {
                return Refused($"The conversation could not be written to: {e.Message}");
            }
        }

        private ToolCallResult WithdrawProposal(string id)
        {
            try
            {
                var (done, why) = ProposalAnswers.Withdraw(host, room.Settings, room._archive, GateSources.CheckoutOf(room._archive.Root), id);
                return done ? new ToolCallResult("Withdrawn. It no longer waits on the user, and nothing was started.", 0) : Refused(why);
            }
            catch (Exception e) when (e is SalonSetupException or IOException or UnauthorizedAccessException or System.Text.Json.JsonException)
            {
                return Refused($"The conversation could not be written to: {e.Message}");
            }
        }

        private ToolCallResult WithdrawFork(string id, string reason)
        {
            try
            {
                var (done, why) = ForkAnswers.Withdraw(
                    host, room.Settings, GateSources.CheckoutOf(room._archive.Root), new ForkWithdrawn { Id = id, By = ForkWithdrawn.Desk, Reason = reason });
                return done ? new ToolCallResult("Withdrawn. It no longer waits on the user, and takes no answer.", 0) : Refused(why);
            }
            catch (Exception e) when (e is SalonSetupException or IOException or UnauthorizedAccessException or System.Text.Json.JsonException)
            {
                return Refused($"The conversation could not be written to: {e.Message}");
            }
        }

        private static ToolCallResult Refused(string why) => new($"Refused: {why}", null, Refused: true);
    }
}
