using System.Globalization;
using Salon.Core;
using Salon.SourceControl;

namespace Salon.Engine;

/// <summary>What a plan's budget is worked out from, as a repository's checkout holds it.</summary>
/// <param name="Plans">The documents of its plans, the finished among them.</param>
/// <param name="Past">Its tasks whose summaries are committed and that can be weighed, in weighted tokens.</param>
public sealed record PlanPricing(IReadOnlyList<PlanDocument> Plans, IReadOnlyList<PastTask> Past)
{
    private const string Summary = "summary.md";

    public PlanBudget Of(PlanDocument plan) => PlanBudget.Of(plan, Plans, Past);

    /// <summary>
    /// Past tasks are weighed as the checkout's salon.json says now. Throws <see cref="SalonSetupException"/> where
    /// there is a task to weigh and that file cannot be read.
    /// </summary>
    public static PlanPricing Read(IRepository repository) => Read(repository.MainRootFolder, () => repository);

    /// <summary>
    /// As a folder holds it, whose repository is opened only where it holds a summary. In a folder of no repository
    /// nothing is committed, so no task is past.
    /// </summary>
    /// <param name="sourceControl">How the repository is reached; git when none is given.</param>
    public static PlanPricing Read(string checkout, ISourceControl? sourceControl) =>
        Read(checkout, () => SourceRepositories.OpenOrThrow(sourceControl ?? SourceRepositories.Default(), checkout));

    private static PlanPricing Read(string checkout, Func<IRepository> repository)
    {
        var plans = PlanFiles.ReadWithFinished(checkout);
        var tasks = Driver.TasksDirectory(checkout);
        List<string> written = !Directory.Exists(tasks)
            ? []
            : [.. Directory.EnumerateDirectories(tasks)
                .Select(folder => Path.GetFileName(folder))
                .Where(id => File.Exists(Path.Combine(tasks, id, Summary)))
                .Order(StringComparer.Ordinal)];
        if (written.Count == 0)
        {
            return new(plans, []);
        }

        HashSet<string> uncommitted;
        try
        {
            uncommitted = [.. repository().UncommittedPaths()];
        }
        catch (SalonSetupException)
        {
            return new(plans, []);
        }

        var committed = written.Where(id => !uncommitted.Contains(Driver.RecordPath(id, Summary))).ToList();
        if (committed.Count == 0)
        {
            return new(plans, []);
        }

        var weights = ConfigLoader.Weights(checkout);
        return new(plans, [.. committed.Select(id => PastTaskIn(Path.Combine(tasks, id), weights)).OfType<PastTask>()]);
    }

    private static PastTask? PastTaskIn(string folder, SalonConfig weights)
    {
        try
        {
            return PastTaskOf(File.ReadAllText(Path.Combine(folder, Summary)), weights, () => Logged(Path.Combine(folder, "events.jsonl")));
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            return null;
        }
    }

    /// <summary>The unweighted tokens a task's log reports, by model; null where it is not there or cannot be read to its end.</summary>
    private static IReadOnlyDictionary<string, long>? Logged(string log)
    {
        if (!File.Exists(log))
        {
            return null;
        }

        var read = new EventStore(log).ReadFrom(0);
        return read.Problem is null ? Spending.ByModel(Spending.Of(read.Events)) : null;
    }

    /// <summary>
    /// What a summary's head gives of its task; null where it has no head, lacks or garbles what is needed, or the
    /// task cannot be weighed. The head's <c>tokens</c> is not read: older summaries hold it unweighted.
    /// </summary>
    /// <param name="logged">The tokens by model of the task's log, asked for only where the head has no line for them.</param>
    internal static PastTask? PastTaskOf(string summary, SalonConfig weights, Func<IReadOnlyDictionary<string, long>?> logged)
    {
        var lines = summary.TrimStart('﻿').ReplaceLineEndings("\n").Split('\n');
        var end = Array.IndexOf(lines, "---", 1);
        if (lines[0] != "---" || end < 1)
        {
            return null;
        }

        var head = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var line in lines[1..end])
        {
            if (line.Split(':', 2) is [var key, var value])
            {
                head.TryAdd(key, value.Trim());
            }
        }

        if (head.GetValueOrDefault("workflow") is not { Length: > 0 } workflow
            || !DateTimeOffset.TryParse(head.GetValueOrDefault("ended"), CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out var ended))
        {
            return null;
        }

        var steps = head.GetValueOrDefault("steps")?.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(Addresses.ParseStep).ToList() ?? [];
        if (steps.Any(s => s is null))
        {
            return null;
        }

        var byModel = head.TryGetValue(SummaryWriter.ByModelKey, out var held) ? SummaryWriter.ReadByModel(held) : logged();
        return byModel is null ? null : new PastTask(workflow, Spending.Weighted(byModel, weights), ended, [.. steps.Select(s => s!.Value)]);
    }
}
