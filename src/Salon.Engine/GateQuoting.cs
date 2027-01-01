using System.Text.Json;
using Salon.Core;
using Salon.SourceControl;

namespace Salon.Engine;

/// <summary>
/// Quotes what a gate names, from one commit of a plan's branch. Nothing here throws: what cannot be read is not
/// found, and no quotation stops a gate being shown.
/// </summary>
public sealed class GateQuoting(TimeProvider time)
{
    /// <summary>
    /// Records what the gate shows, as the plan's document at the commit has it: what its <c>Read:</c> lines name
    /// there, and the choices written <c>at</c> it.
    /// </summary>
    internal void Record(IRepository repository, PlanLog log, string gate, string commit)
    {
        var state = log.State();
        if (state.Document is not { } path || Read(repository, commit, path) is not { } text)
        {
            return;
        }

        var document = Plans.Read(log.Plan, state.WithAdded(text));
        var added = state.Added.Where(a => a.Gate == gate).ToList();
        if (document.Find(gate) is not { } step)
        {
            return;
        }

        var findings = added.SelectMany(a => a.Findings).Concat(Unlisted(repository, log.Plan, state, document, step, commit)).ToList();

        var choices = document.Steps
            .Where(s => s is { Choice: true, Ticked: false, Dropped: false } && document.GateOfChoice(s)?.Letter == gate)
            .Select(s => OtherPlansTicks.Quoted(repository, commit, GateChoice.Of(s)))
            .ToList();
        List<GateRead> reads = [.. step.Reads ?? [], .. added.SelectMany(a => a.Reads).Select(GateLines.Parse).OfType<GateRead>()];

        // Recorded with nothing in it where the gate asked before, so that what it no longer asks is not read back.
        if (reads.Count == 0 && choices.Count == 0 && findings.Count == 0 && !state.Quoted.Any(q => q.Gate == gate && q.Choices.Count > 0))
        {
            return;
        }

        var quotes = Quote(repository, log.Plan, state, reads, step, commit);
        log.Append(time, _ => new GateQuoted { Gate = gate, Commit = commit, Quotes = quotes, Choices = choices, Findings = findings });
    }

    /// <param name="gate">The gate as its document has it: its own <c>Read:</c> lines are not quoted as holding their words.</param>
    internal static IReadOnlyList<GateQuote> Quote(IRepository repository, Address plan, PlanState state, IReadOnlyList<GateRead> reads, PlanStep gate, string commit) =>
        [.. reads.Select(read =>
        {
            if (read is AccountRead account)
            {
                var (words, takenFrom) = Account(repository, plan, state, account.Step, commit);
                return GateQuote.Of(read, words) with { TakenFrom = takenFrom };
            }

            return GateQuote.Of(read, read switch
            {
                PassageRead x => Passage(repository, commit, x),
                AddedRead x => Added(repository, state, gate, x.Words, commit),
                _ => null,
            });
        })];

    /// <summary>
    /// A finding for each step the gate waits on whose task changed a file that the step's <c>Files:</c> item does not
    /// list. A step with no such item lists nothing to depart from. Never a reason to refuse the step.
    /// </summary>
    private static IEnumerable<string> Unlisted(IRepository repository, Address plan, PlanState state, PlanDocument document, PlanStep gate, string commit)
    {
        var archive = TaskArchive.OfMain(repository);
        foreach (var letter in document.WaitsOn(gate))
        {
            var listed = document.Steps.Where(s => s.Letter == letter || s.Of == letter).SelectMany(s => s.Files).ToList();
            if (listed.Count == 0)
            {
                continue;
            }

            List<string> unlisted = [];
            try
            {
                foreach (var (_, taskId) in TasksOf(repository, archive, state, new StepAddress(plan, letter), commit))
                {
                    unlisted.AddRange(ChangedBy(archive, taskId).Where(file => !Plans.IsDocumentOf(plan, file) && !listed.Exists(path => Plans.SameFilePath(path, file))));
                }
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException or JsonException or NotSupportedException)
            {
                continue;
            }

            if (unlisted.Count > 0)
            {
                yield return $"Step {plan}{letter} changed files that its `Files:` item does not list: {Desk.Paths(unlisted.Distinct(StringComparer.Ordinal).Order(StringComparer.Ordinal))}.";
            }
        }
    }

    /// <summary>The paths the last author step of a task that succeeded changed; none where it cannot be read.</summary>
    private static IReadOnlyList<string> ChangedBy(TaskArchive archive, string taskId)
    {
        try
        {
            var workflow = archive.Workflow(taskId);
            var (_, read) = archive.Events(taskId).ReadIdentified();
            return read.Problem is not null
                ? []
                : read.Events.OfType<StepFinished>().LastOrDefault(e => e.Succeeded && workflow.FindStep(e.StepId) is { Kind: StepKind.Author })?.Files ?? [];
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or JsonException or NotSupportedException or ArgumentException or InvalidOperationException)
        {
            return [];
        }
    }

    private static string? Passage(IRepository repository, string commit, PassageRead read) =>
        Read(repository, commit, read.Path) is not { } text ? null
        : read.Heading is { } heading ? Plans.SectionOf(text, heading)
        : Plans.ItemOf(text, read.Item!);

    /// <summary>A file as the commit holds it; null where it is not there, is binary or cannot be read.</summary>
    private static string? Read(IRepository repository, string commit, string path)
    {
        try
        {
            return repository.ReadFileAt(commit, path) is { } text && !text.Contains('\0') ? text : null;
        }
        catch (Exception e) when (e is SourceControlException or IOException or UnauthorizedAccessException or ArgumentException)
        {
            return null;
        }
    }

    private static string? Added(IRepository repository, PlanState state, PlanStep gate, string words, string commit)
    {
        string? difference;
        try
        {
            difference = state.Holds is { } from ? repository.ReadDiff(from, commit) : null;
        }
        catch (Exception e) when (e is SourceControlException or IOException or UnauthorizedAccessException)
        {
            return null;
        }

        if (difference is null)
        {
            return null;
        }

        // A plan the landing itself adds would else be quoted for the line that asks.
        var asking = gate.Beneath.Where(line => GateLines.Parse(line) is AddedRead).Select(line => $"- {line}").ToList();
        var named = $"`{words}`";
        return Plans.AddedHolding(
            difference,
            words,
            (path, line) => path == state.Document && line.Contains(named, StringComparison.Ordinal) && asking.Exists(a => a.Contains(line.Trim(), StringComparison.Ordinal)),
            // Salon's records of tasks repeat what was asked and said: they are written last, to be what a long quotation is cut of.
            path => path.StartsWith("docs/salon/tasks/", StringComparison.Ordinal));
    }

    /// <summary>
    /// What the author of each task of the step said at its end, and the record each was taken from; both null where
    /// no task has said anything.
    /// </summary>
    private static (string? Words, IReadOnlyList<RecordReference>? TakenFrom) Account(IRepository repository, Address plan, PlanState state, StepAddress step, string commit)
    {
        var archive = TaskArchive.OfMain(repository);
        List<(string Task, string Said, RecordReference From)> said = [];
        try
        {
            var of = step.Plan == plan ? state : new PlanLog(repository.MainRootFolder, step.Plan).State();
            foreach (var (name, taskId) in TasksOf(repository, archive, of, step, commit))
            {
                if (SaidBy(archive, taskId) is var (words, from))
                {
                    said.Add((name, words, from));
                }
            }
        }
        // Json gives NotSupportedException for a line that names no kind of event.
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or JsonException or NotSupportedException)
        {
            return (null, null);
        }

        var quoted = said switch
        {
            [] => null,
            [var only] => only.Said,
            _ => string.Join("\n\n", said.Select(s => $"**{s.Task}**\n\n{s.Said}")),
        };
        return (quoted, said.Count == 0 ? null : [.. said.Select(s => s.From)]);
    }

    /// <summary>
    /// The tasks that built a step or its parts: those the plan's log has merged for them, and those their ticks in the
    /// plan's document name. Only the ticks name a task of no plan, and the task that built a part as it split the step.
    /// </summary>
    internal static IEnumerable<(string Name, string TaskId)> TasksOf(IRepository repository, TaskArchive archive, PlanState plan, StepAddress step, string commit)
    {
        var logged = plan.Tasks
            .Where(t => t is { Merged: not null, Dropped: false, Discarded: false })
            .Where(t => t.Steps.Any(letter => letter == step.Letter || StepLetters.StepOf(letter) == step.Letter))
            .Select(t => (Name: t.Address.Length > 0 ? t.Address : t.TaskId, t.TaskId));

        var ticked = Document(repository, plan, step.Plan, commit) is { } text
            ? Plans.Read(step.Plan, text).Steps
                .Where(s => s.Letter == step.Letter || s.Of == step.Letter)
                .Select(s => s.By)
                .OfType<Address>()
                .Select(by => (Name: by.ToString(), TaskId: archive.TaskIdOf(by)))
                .Where(t => t.TaskId is not null)
                .Select(t => (t.Name, TaskId: t.TaskId!))
            : [];

        return logged.Concat(ticked).DistinctBy(t => t.TaskId);
    }

    /// <summary>
    /// The tasks a landing brings, whether or not its gate waits on their steps: those the log has merged by the
    /// landing's commit and not yet landed, and those of no plan that a tick new since the last landing or taking in
    /// names. Each is under the first of its steps, a part before the step it is a part of. Null where the log has
    /// no such landing, or the plan cannot be read.
    /// </summary>
    internal static IReadOnlyList<LandingTask>? LandingTasks(IRepository repository, PlanLog log, PlanLanding landing)
    {
        try
        {
            var state = log.State();
            if ((state.Landing != landing && state.Approving != landing) || Document(repository, state, log.Plan, landing.Commit) is not { } text)
            {
                return null;
            }

            var document = Plans.Read(log.Plan, state.WithAdded(text));
            if (document.Find(landing.Gate) is null)
            {
                return null;
            }

            var archive = TaskArchive.OfMain(repository);
            // A task can be merged on the plan's branch after the landing's commit, and is then not in the landing.
            var leftOut = state.Tasks
                .Where(t => t.Landed || t.Dropped || t.Discarded || t.Merged is not { } merged || !repository.IsAncestor(merged, landing.Commit))
                .Select(t => t.TaskId)
                .ToHashSet();
            // A task that only a tick names is not in the log, so no mark says it has landed: the tick does, where
            // the commit the landing's diff starts from already had it.
            if (state.Holds is { } holds && Document(repository, state, log.Plan, holds) is { } before)
            {
                leftOut.UnionWith(Plans.Read(log.Plan, before).Steps.Select(s => s.By).OfType<Address>()
                    .Select(archive.TaskIdOf).OfType<string>()
                    .Where(taskId => state.Tasks.All(t => t.TaskId != taskId)));
            }

            var steps = document.Steps.ToList();
            return
            [
                .. steps.OrderBy(s => document.PartsOf(s.Letter).Count > 0)
                    .SelectMany(step => TasksOf(repository, archive, state, new StepAddress(log.Plan, step.Letter), landing.Commit)
                        .Select(task => (Step: step, task.Name, task.TaskId)))
                    .DistinctBy(t => t.TaskId)
                    .Where(t => !leftOut.Contains(t.TaskId))
                    .OrderBy(t => steps.IndexOf(t.Step))
                    .Select(t => new LandingTask(new StepAddress(log.Plan, t.Step.Letter).ToString(), t.Name, t.TaskId)),
            ];
        }
        // Json gives NotSupportedException for a line that names no kind of event.
        catch (Exception e) when (e is SourceControlException or IOException or UnauthorizedAccessException or JsonException or NotSupportedException)
        {
            return null;
        }
    }

    /// <summary>A plan's document as the commit holds it. The checkout says only where the document of a plan with no run is.</summary>
    private static string? Document(IRepository repository, PlanState state, Address plan, string commit)
    {
        var paths = state.Document is { } known ? [known]
            : PlanFiles.PathsOf(repository.MainRootFolder, plan).Select(path => $"{Plans.Folder}/{path[(path.LastIndexOf('/') + 1)..]}").Distinct().ToList();
        return paths is [var path] ? Read(repository, commit, path) ?? Read(repository, commit, PlanFiles.Finished(path)) : null;
    }

    /// <summary>The last message of the last attempt of an author step of a task that succeeded, and its record; null where there is none.</summary>
    private static (string Words, RecordReference From)? SaidBy(TaskArchive archive, string taskId)
    {
        try
        {
            var workflow = archive.Workflow(taskId);
            var (identity, read) = archive.Events(taskId).ReadIdentified();
            if (read.Problem is not null)
            {
                return null;
            }

            var last = read.Events.OfType<StepFinished>()
                .LastOrDefault(e => e.Succeeded && workflow.FindStep(e.StepId) is { Kind: StepKind.Author });
            return last?.Result is { } result && !string.IsNullOrWhiteSpace(result) && !result.Contains('\0')
                ? (result.Trim(), new RecordReference(null, null, taskId, identity, last.Seq))
                : null;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or JsonException or NotSupportedException or ArgumentException or InvalidOperationException)
        {
            return null;
        }
    }
}
