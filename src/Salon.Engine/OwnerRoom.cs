using Salon.Core;
using Salon.Providers;
using Salon.SourceControl;

namespace Salon.Engine;

/// <summary>
/// One approved plan's owner as the engine sees it: where its conversation is kept on the machine, what it is told
/// it is, what a session of it begins with, and its tools. It starts no task and writes nothing in the repository.
/// </summary>
public sealed class OwnerRoom
{
    private readonly IRepository _repository;
    private readonly TaskArchive _archive;
    private readonly PlanLog _log;
    private readonly PlanNoteFile _note;

    /// <param name="dataFolder">Salon's data folder on this machine.</param>
    /// <param name="repository">The repository's key on the machine's list.</param>
    /// <exception cref="SalonSetupException">The plan is not approved: it has no owner.</exception>
    public OwnerRoom(string dataFolder, string repository, string repositoryRoot, Address plan, string model, SalonConfig? config = null, ISourceControl? sourceControl = null)
    {
        sourceControl ??= SourceRepositories.Default();
        _repository = SourceRepositories.OpenOrThrow(sourceControl, repositoryRoot);
        _archive = new TaskArchive(repositoryRoot, sourceControl);
        _log = new PlanLog(_repository.MainRootFolder, plan);
        _note = new PlanNoteFile(PlanNoteFile.Folder(dataFolder, repository), plan);
        Plan = plan;
        if (_log.State() is not { Approved: true, Branch: { } branch, Document: { } document })
        {
            throw new SalonSetupException(SetupError.NothingToActOn, Owner.Ended(plan, PlanState.Initial, null)!);
        }

        Settings = new ConversationSettings(
            Folder(dataFolder, repository, plan),
            _repository.MainRootFolder,
            model,
            Owner.Standing(plan, repository, _repository.MainRootFolder, branch, document, Owner.Tools),
            config?.CompressAt,
            Opening: _ => Opening());
    }

    public Address Plan { get; }

    public ConversationSettings Settings { get; }

    /// <summary>Where the conversation of a plan's owner is kept: the folder that holds the plan's note.</summary>
    public static string Folder(string dataFolder, string repository, Address plan) =>
        Path.Combine(PlanNoteFile.Folder(dataFolder, repository), plan.ToString());

    /// <summary>Why the plan has no owner to give a turn to now, or null while it has one.</summary>
    public string? Ended()
    {
        var state = _log.State();
        return Owner.Ended(Plan, state, Document(state));
    }

    /// <summary>
    /// Gives the owner one turn on what was said to it and is not answered, by the user or by salon. A plan that
    /// has ended is given none, and the conversation records why.
    /// </summary>
    /// <param name="refusal">Another reason no turn may be given now, such as the repository's limit.</param>
    public Task<bool> RunTurnAsync(ConversationHost host, CancellationToken cancellationToken = default, Func<string?>? refusal = null) =>
        host.RunTurnAsync(Settings, new OwnerTools(this, host), cancellationToken, first: () => { }, refusal: () => Ended() ?? refusal?.Invoke(), wakes: () => true);

    private sealed class OwnerTools(OwnerRoom room, ConversationHost host) : IStepTools
    {
        public IReadOnlyList<string> Names => Owner.Tools;

        public Task<ToolCallResult> CallAsync(string tool, IReadOnlyList<string> select, CancellationToken cancellationToken)
        {
            var given = string.Join(" | ", select.Select(s => s.ReplaceLineEndings(" ")));
            host.Record(room.Settings, new TurnToolCall
            {
                Turn = ConversationHost.Read(room.Settings.Directory).OpenTurn ?? 0,
                Name = tool.Length <= 40 ? tool : tool[..40],
                Input = given.Length <= 500 ? given : given[..500],
            });
            return Task.FromResult(tool switch
            {
                Owner.Brief when select is [{ } step, { } text] => Brief(step, text),
                Owner.Brief => Refused("That is not how this tool is called."),
                _ => Refused($"There is no tool called '{(tool.Length <= 40 ? tool : tool[..40])}'."),
            });
        }

        private ToolCallResult Brief(string given, string text)
        {
            var state = room._log.State();
            var document = room.Document(state);
            if (Owner.Ended(room.Plan, state, document) is { } ended)
            {
                return Refused(ended);
            }

            var letter = given.Trim();
            if (letter.StartsWith(room.Plan.ToString(), StringComparison.Ordinal))
            {
                letter = letter[room.Plan.ToString().Length..];
            }

            if (letter.Length == 0)
            {
                return Refused("Name the step to brief, by its letter or its address.");
            }

            var address = new StepAddress(room.Plan, letter).ToString();
            if (document?.Find(letter) is not { } step || !ConversationHost.Read(room.Settings.Directory).Told.ContainsKey(Owner.ReadyKey(address)))
            {
                return Refused($"'{(letter.Length <= 40 ? letter : letter[..40])}' is not a step of {room.Plan} that salon has told you is ready. A step is briefed once salon has said it is ready, and not before.");
            }

            if (step.Ticked)
            {
                return Refused($"Step {address} is done.");
            }

            if (state.Tasks.FirstOrDefault(task => !task.NeverBegan && task.Steps.Contains(letter)) is { } begun)
            {
                return Refused(begun.Dropped
                    ? $"The task of step {address} ended and was not merged. Salon does not start a step again by itself: only the user does."
                    : $"A task has already begun on step {address}.");
            }

            text = text.ReplaceLineEndings("\n").Trim();
            if (text.Length == 0)
            {
                return Refused("Say what the task is to be told.");
            }

            if (text.Length > Owner.BriefLimit)
            {
                return Refused($"The brief is {text.Length} characters, and may be at most {Owner.BriefLimit}.");
            }

            host.Record(room.Settings, new OwnerBriefed { Step = address, Text = text });
            return new ToolCallResult($"Recorded. Salon starts the task of step {address} with this brief as soon as the step may start and there is room.", 0);
        }

        private static ToolCallResult Refused(string why) => new($"Refused: {why}", null, Refused: true);
    }

    private PlanDocument? Document(PlanState state) =>
        Text(state) is { } text ? Plans.Read(Plan, text) : null;

    private string? Text(PlanState state)
    {
        try
        {
            return state is { Branch: { } branch, Document: { } path } ? _repository.ReadFileAt(_repository.ResolveBranch(branch), path) : null;
        }
        catch (SourceControlException)
        {
            return null;
        }
    }

    private string Opening()
    {
        var state = _log.State();
        string? note = null;
        string? noteProblem = null;
        try
        {
            note = _note.Read();
        }
        catch (PlanNoteException e)
        {
            noteProblem = e.Message;
        }

        string? tip = null;
        try
        {
            tip = state.Branch is { } branch ? _repository.ResolveBranch(branch) : null;
        }
        catch (SourceControlException)
        {
        }

        return Owner.Opening(Plan, state.Branch ?? "", Text(state), note, [.. state.Tasks.Where(task => !task.NeverBegan).Select(task => Summary(task, tip))], noteProblem);
    }

    /// <param name="tip">The plan's branch, which holds the summary of a task merged into it.</param>
    private OwnerTaskSummary Summary(PlanTask task, string? tip)
    {
        string? summary = null;
        try
        {
            summary = _archive.Record(task.TaskId, "summary.md", tip);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or SourceControlException)
        {
        }

        var standing = task.Merged is not null ? "merged into the plan's branch" : task.Dropped ? "ended, and not merged" : "under way";
        return new OwnerTaskSummary(task.Address.Length > 0 ? task.Address : task.TaskId, task.TaskId, task.Steps, standing, summary);
    }
}
