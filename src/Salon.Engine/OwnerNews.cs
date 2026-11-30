using System.Text.Json;
using Salon.Core;
using Salon.SourceControl;

namespace Salon.Engine;

/// <summary>A plan whose owner has something to answer, and what tells one such state of its conversation from the next.</summary>
/// <param name="UpTo">The number of the last thing said to the owner that is not answered.</param>
/// <param name="OpenTurn">The turn its log has as under way though no process holds the conversation; null when none is.</param>
public sealed record OwnerDue(Address Plan, long UpTo, int? OpenTurn);

/// <summary>
/// What the server tells the owners of one repository's plans, each thing once: salon says it in the owner's
/// conversation and records that it did. It gives no turn; it says which owners are due one.
/// </summary>
/// <param name="dataFolder">Salon's data folder on this machine.</param>
/// <param name="repository">The repository's key on the machine's list.</param>
public sealed class OwnerNews(string dataFolder, string repository, string repositoryRoot, ISourceControl? sourceControl = null, TimeProvider? time = null)
{
    private readonly ConversationHost _host = new(time: time);
    private readonly ISourceControl _sourceControl = sourceControl ?? SourceRepositories.Default();
    private IRepository? _repository;
    private TaskArchive? _archive;

    private ConversationSettings Settings(Address plan) => new(OwnerRoom.Folder(dataFolder, repository, plan), repositoryRoot, "", "");

    /// <summary>
    /// Whether a ready step is the owner's to brief still, and so not to be started with its line: it is put to
    /// the owner here the first time, and held until the owner has briefed it or the turn told of it has ended,
    /// well or not, or been refused.
    /// </summary>
    public bool Holds(StepToStart step)
    {
        if (step.Mend || Live(step.Plan) is null)
        {
            return false;
        }

        var settings = Settings(step.Plan);
        var conversation = Begun(step.Plan, settings);
        var key = Owner.ReadyKey(step.Step);
        if (!conversation.Told.ContainsKey(key))
        {
            Tell(settings, key, Owner.ReadyText(step.Step, step.Text));
            return true;
        }

        return !conversation.Briefs.ContainsKey(step.Step) && Owner.Waits(conversation, key);
    }

    /// <summary>The step as it is to be started: with the owner's brief before its line where the owner gave one.</summary>
    public StepToStart Briefed(StepToStart step) =>
        !step.Mend && Live(step.Plan) is not null && ConversationHost.Read(Settings(step.Plan).Directory).Briefs.TryGetValue(step.Step, out var brief)
            ? step with { Description = Owner.Briefed(brief, step.Text, step.Description) }
            : step;

    /// <summary>
    /// Tells the owner of each of the repository's plans what has happened to the plan and it was not told, and
    /// gives the owners that have something to answer and no turn under way.
    /// </summary>
    public IReadOnlyList<OwnerDue> Due()
    {
        var due = new List<OwnerDue>();
        var runs = Path.Combine(repositoryRoot, PlanRuns.Folder.Replace('/', Path.DirectorySeparatorChar));
        foreach (var name in Directory.Exists(runs) ? Directory.GetDirectories(runs).Select(Path.GetFileName) : [])
        {
            if (Addresses.Parse(name!) is not { Kind: Addresses.Plan } plan)
            {
                continue;
            }

            try
            {
                if (Live(plan) is not { } state)
                {
                    continue;
                }

                var settings = Settings(plan);
                var conversation = Begun(plan, settings);
                foreach (var (key, text) in Owner.Events(state, Waiting(state)).Where(e => !conversation.Told.ContainsKey(e.Key)))
                {
                    Tell(settings, key, text);
                }

                conversation = ConversationHost.Read(settings.Directory);
                if (conversation.Pending.Any() && TaskLock.Driver(settings.Directory) is null)
                {
                    due.Add(new OwnerDue(plan, conversation.Pending.Last().Seq, conversation.OpenTurn));
                }
            }
            catch (Exception e) when (e is JsonException or SourceControlException or IOException or UnauthorizedAccessException or SalonSetupException)
            {
            }
        }

        return due;
    }

    /// <summary>Records that the owner could not be given a turn, so that what waits on that turn waits no longer.</summary>
    public void Refused(Address plan, string why) => _host.Refuse(Settings(plan), why);

    /// <summary>The plan's state while it has an owner; null once it has ended or before it is approved.</summary>
    private PlanState? Live(Address plan)
    {
        _repository ??= SourceRepositories.Open(_sourceControl, repositoryRoot);
        var state = new PlanLog(repositoryRoot, plan).State();
        if (state is not { Approved: true, Branch: { } branch, Document: { } path })
        {
            return null;
        }

        PlanDocument? document = null;
        try
        {
            document = _repository.ReadFileAt(_repository.ResolveBranch(branch), path) is { } text ? Plans.Read(plan, text) : null;
        }
        catch (SourceControlException)
        {
        }

        return Owner.Ended(plan, state, document) is null ? state : null;
    }

    /// <summary>
    /// The owner's conversation. Before anything is told for the first time, what has already happened to the
    /// plan is recorded as told and not said: a session that begins is given the plan and its tasks as they stand.
    /// </summary>
    private ConversationState Begun(Address plan, ConversationSettings settings)
    {
        var conversation = ConversationHost.Read(settings.Directory);
        if (conversation.Told.ContainsKey(Owner.BegunKey))
        {
            return conversation;
        }

        var state = new PlanLog(repositoryRoot, plan).State();
        foreach (var (key, _) in Owner.Events(state, Waiting(state)))
        {
            _host.Record(settings, new OwnerTold { Key = key });
        }

        _host.Record(settings, new OwnerTold { Key = Owner.BegunKey });
        return ConversationHost.Read(settings.Directory);
    }

    private void Tell(ConversationSettings settings, string key, string text) =>
        _host.Record(settings, new OwnerTold { Key = key, Line = _host.Say(settings, ConversationState.Salon, text) });

    /// <summary>The plan's tasks that are neither merged nor ended, as their own logs have them.</summary>
    private List<TaskView> Waiting(PlanState state)
    {
        _archive ??= new TaskArchive(repositoryRoot, _sourceControl);
        var views = new List<TaskView>();
        foreach (var task in state.Tasks.Where(task => !task.Dropped && task.Merged is null))
        {
            try
            {
                var read = _archive.Events(task.TaskId).ReadFrom(0);
                if (read.Problem is null)
                {
                    views.Add(TaskView.Build(task.TaskId, _archive.Workflow(task.TaskId), read.Events));
                }
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException or JsonException)
            {
            }
        }

        return views;
    }
}
