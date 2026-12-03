using System.Globalization;
using Salon.Core;
using Salon.SourceControl;

namespace Salon.Engine;

/// <summary>What a plan's budget is worked out from, as a repository's checkout holds it.</summary>
/// <param name="Plans">The documents of its plans, the finished among them.</param>
/// <param name="Past">Its tasks whose summaries are committed.</param>
public sealed record PlanPricing(IReadOnlyList<PlanDocument> Plans, IReadOnlyList<PastTask> Past)
{
    private const string Summary = "summary.md";

    public PlanBudget Of(PlanDocument plan) => PlanBudget.Of(plan, Plans, Past);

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

        return new(plans, [.. written
            .Where(id => !uncommitted.Contains(Driver.RecordPath(id, Summary)))
            .Select(id => PastTaskIn(Path.Combine(tasks, id, Summary)))
            .OfType<PastTask>()]);
    }

    private static PastTask? PastTaskIn(string path)
    {
        try
        {
            return PastTaskOf(File.ReadAllText(path));
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            return null;
        }
    }

    /// <summary>What a summary's head gives of its task; null where it has no head, or lacks or garbles what is needed.</summary>
    internal static PastTask? PastTaskOf(string summary)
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
            || !long.TryParse(head.GetValueOrDefault("tokens"), NumberStyles.None, CultureInfo.InvariantCulture, out var tokens)
            || !DateTimeOffset.TryParse(head.GetValueOrDefault("ended"), CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out var ended))
        {
            return null;
        }

        var steps = head.GetValueOrDefault("steps")?.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(Addresses.ParseStep).ToList() ?? [];
        return steps.Any(s => s is null) ? null : new PastTask(workflow, tokens, ended, [.. steps.Select(s => s!.Value)]);
    }
}
