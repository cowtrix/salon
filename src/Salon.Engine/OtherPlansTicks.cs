using Salon.Core;
using Salon.SourceControl;

namespace Salon.Engine;

/// <summary>The steps of other plans that a choice of ticks offers: how they stand at a commit, and ticking those picked.</summary>
internal static class OtherPlansTicks
{
    /// <summary>
    /// A choice with what its <c>Does:</c> lines offer, each step quoted as <paramref name="commit"/> has it. A
    /// choice that has no such line, or has its steps already, is as it was.
    /// </summary>
    public static GateChoice Quoted(IRepository repository, string commit, GateChoice choice) =>
        choice.Does.Count == 0 || choice.Ticks.Count > 0
            ? choice
            : choice with { Ticks = [.. Plans.TicksOf(choice.Does).Select(tick => Quoted(repository, commit, tick))] };

    private static PlanTick Quoted(IRepository repository, string commit, PlanTick tick)
    {
        if (tick.Step is { } step)
        {
            return DocumentOf(repository, commit, step.Plan) is { } plan && Plans.Read(step.Plan, plan.Text).Find(step.Letter) is { } found
                ? tick with { Line = Plans.StepAsWritten(plan.Text, found.Line) }
                : tick;
        }

        return PlanFiles.ReadAt(repository, commit, tick.Path!) is { } text && Plans.StepById(text, tick.Id!) is { } item
            ? tick with { Line = Plans.StepAsWritten(text, item.Line), LastOpen = !item.Ticked && !HasAddress(tick.Path!) && Plans.OneLeftOpen(text) }
            : tick;
    }

    /// <summary>
    /// A commit on top of <paramref name="commit"/> that ticks each step given in its plan's document, and why each
    /// that is not ticked was left. <paramref name="commit"/> itself where none is ticked. No branch moves.
    /// </summary>
    public static (string Commit, IReadOnlyList<string> NotTicked) Tick(IRepository repository, Address plan, string commit, IReadOnlyList<PlanTick> ticks)
    {
        var changed = new Dictionary<string, string>(StringComparer.Ordinal);
        var left = new List<string>();
        foreach (var tick in ticks.DistinctBy(t => t.Name))
        {
            if (Ticked(repository, commit, tick, changed) is { } why)
            {
                left.Add($"{tick.Name} was not ticked: {why}.");
            }
        }

        if (changed.Count == 0)
        {
            return (commit, left);
        }

        var folder = Path.Combine(Driver.WorktreeRootOf(repository.MainRootFolder, $"{plan}-landing"), $"tick-{Guid.NewGuid():N}"[..13]);
        var worktree = repository.AddWorkingCopy(folder, commit);
        try
        {
            foreach (var (document, text) in changed)
            {
                File.WriteAllText(Path.Combine(worktree.Folder, document), text);
            }

            return (repository.CommitAll(worktree, CommitLines.Message(CommitKind.Tick, "steps of other plans") with { Plan = plan }) ?? commit, left);
        }
        finally
        {
            repository.RemoveWorkingCopy(worktree.Folder);
        }
    }

    /// <summary>Ticks one step into <paramref name="changed"/>; why it was not, otherwise.</summary>
    private static string? Ticked(IRepository repository, string commit, PlanTick tick, Dictionary<string, string> changed)
    {
        const string gone = "it is no longer found";
        const string done = "it is ticked already";
        if (tick.Step is { } step)
        {
            if (Approved(repository, step.Plan))
            {
                return "its plan is approved, and ticks its own steps";
            }

            if (DocumentOf(repository, commit, step.Plan) is not { } plan)
            {
                return gone;
            }

            var text = changed.GetValueOrDefault(plan.Path, plan.Text);
            var document = Plans.Read(step.Plan, text);
            if (document.Find(step.Letter) is not { Dropped: false, Choice: false } found)
            {
                return gone;
            }

            if (found.Ticked)
            {
                return done;
            }

            changed[plan.Path] = Plans.Tick(step.Plan, text, [step.Letter, .. document.PartsOf(step.Letter).Where(p => !p.Dropped).Select(p => p.Letter)]);
            return null;
        }

        var path = repository.FileExistsAt(commit, tick.Path!) ? tick.Path! : PlanFiles.Finished(tick.Path!);
        if (Plans.AddressOf(Path.GetFileName(tick.Path!)) is { } of && Approved(repository, of))
        {
            return "its plan is approved, and ticks its own steps";
        }

        var written = changed.GetValueOrDefault(path) ?? repository.ReadFileAt(commit, path);
        if (written is null || Plans.StepById(written, tick.Id!) is not { } item)
        {
            return gone;
        }

        if (item.Ticked)
        {
            return done;
        }

        changed[path] = Plans.TickById(written, tick.Id!)!;
        return null;
    }

    private static bool HasAddress(string path) => Plans.AddressOf(Path.GetFileName(path)) is not null;

    private static bool Approved(IRepository repository, Address plan) => new PlanLog(repository.MainRootFolder, plan).State().Approved;

    /// <summary>A plan's document as the commit has it. The checkout says only what its file is called.</summary>
    private static (string Path, string Text)? DocumentOf(IRepository repository, string commit, Address plan)
    {
        foreach (var name in PlanFiles.PathsOf(repository.MainRootFolder, plan).Select(path => Path.GetFileName(path)).Distinct())
        {
            foreach (var path in new[] { $"{Plans.Folder}/{name}", $"{PlanFiles.DoneFolder}/{name}" })
            {
                if (repository.ReadFileAt(commit, path) is { } text)
                {
                    return (path, text);
                }
            }
        }

        return null;
    }
}
