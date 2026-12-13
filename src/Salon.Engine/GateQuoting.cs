using System.Text.Json;
using Salon.Core;
using Salon.SourceControl;

namespace Salon.Engine;

/// <summary>
/// Quotes what a gate names, from one commit of a plan's branch. Nothing here throws: what cannot be read is not
/// found, and no quotation stops a gate being shown.
/// </summary>
internal static class GateQuoting
{
    /// <summary>Records what the gate's <c>Read:</c> lines, as the plan's document at the commit has them, name there.</summary>
    public static void Record(IRepository repository, PlanLog log, TimeProvider time, string gate, string commit)
    {
        var state = log.State();
        if (state.Document is not { } path || Read(repository, commit, path) is not { } document
            || Plans.Read(log.Plan, document).Find(gate) is not { } step || step.Reads is not { Count: > 0 } reads)
        {
            return;
        }

        var quotes = Quote(repository, log.Plan, state, reads, step, commit);
        log.Append(time, _ => new GateQuoted { Gate = gate, Commit = commit, Quotes = quotes });
    }

    /// <param name="gate">The gate as its document has it: its own <c>Read:</c> lines are not quoted as holding their words.</param>
    public static IReadOnlyList<GateQuote> Quote(IRepository repository, Address plan, PlanState state, IReadOnlyList<GateRead> reads, PlanStep gate, string commit) =>
        [.. reads.Select(read => GateQuote.Of(read, read switch
        {
            PassageRead x => Passage(repository, commit, x),
            AccountRead x => Account(repository, plan, state, x.Step, commit),
            AddedRead x => Added(repository, state, gate, x.Words, commit),
            _ => null,
        }))];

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

    /// <summary>What the author of each merged task of the step said at its end; null where no task has said anything.</summary>
    private static string? Account(IRepository repository, Address plan, PlanState state, StepAddress step, string commit)
    {
        var archive = TaskArchive.OfMain(repository);
        List<(string Task, string Said)> said = [];
        try
        {
            var of = step.Plan == plan ? state : new PlanLog(repository.MainRootFolder, step.Plan).State();
            foreach (var task in TasksOf(repository, of, step, commit))
            {
                if (SaidBy(archive, task.TaskId) is { } words)
                {
                    said.Add((task.Address.Length > 0 ? task.Address : task.TaskId, words));
                }
            }
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or JsonException)
        {
            return null;
        }

        return said switch
        {
            [] => null,
            [var only] => only.Said,
            _ => string.Join("\n\n", said.Select(s => $"**{s.Task}**\n\n{s.Said}")),
        };
    }

    /// <summary>
    /// The tasks that built a step or its parts. A part no task of its own has may have been built by the task that
    /// split its step, which its tick in the plan's document says.
    /// </summary>
    private static IReadOnlyList<PlanTask> TasksOf(IRepository repository, PlanState plan, StepAddress step, string commit)
    {
        var merged = plan.Tasks.Where(t => t is { Merged: not null, Dropped: false, Discarded: false }).ToList();
        var own = merged.Where(t => t.Steps.Any(letter => letter == step.Letter || StepLetters.StepOf(letter) == step.Letter)).ToList();
        if (own.Count > 0 || StepLetters.StepOf(step.Letter) is null)
        {
            return own;
        }

        var ticked = plan.Document is { } path && Read(repository, commit, path) is { } text && Plans.Read(step.Plan, text).Find(step.Letter) is { Ticked: true };
        return ticked ? [.. merged.Where(t => t.Parts.Contains(step.Letter))] : [];
    }

    /// <summary>The last message of the last attempt of an author step of a task that succeeded; null where there is none.</summary>
    private static string? SaidBy(TaskArchive archive, string taskId)
    {
        try
        {
            var workflow = archive.Workflow(taskId);
            var last = archive.Events(taskId).ReadAll().OfType<StepFinished>()
                .LastOrDefault(e => e.Succeeded && workflow.FindStep(e.StepId) is { Kind: StepKind.Author });
            return last?.Result is { } result && !string.IsNullOrWhiteSpace(result) && !result.Contains('\0') ? result.Trim() : null;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or JsonException or ArgumentException or InvalidOperationException)
        {
            return null;
        }
    }
}
