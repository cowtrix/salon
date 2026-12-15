namespace Salon.Core;

/// <summary>
/// A failed check as it is told: what its report says, then the start and the end of what it printed. Where there is
/// no report, the start and the end alone.
/// </summary>
public static class FailedCheckText
{
    /// <summary>The most of the start of the output a mend, an author or a reviewer is told, in characters.</summary>
    public const int HeadShown = 2_000;

    /// <summary>The same of its end.</summary>
    public const int TailShown = 4_000;

    /// <summary>The most of the start of the output a plan's owner is told; less, since an owner's turns are costly.</summary>
    public const int OwnerHeadShown = 500;

    /// <summary>The same of its end.</summary>
    public const int OwnerTailShown = 1_500;

    // The most of a fault's reason that a task's result gives of each run, so that both are still read where the
    // result is clipped.
    private const int FaultShown = 120;

    /// <summary>The result of a task's check step whose check was a fault both times: what each run said.</summary>
    public static string Faulted(CheckRerun rerun) =>
        $"check faulted twice: {rerun.Check}. A fault, so the work was not sent back. First run: {Clipped(rerun.Fault ?? "")}. Second run: {Clipped(rerun.FaultAgain ?? "")}";

    // The most of the base's failures a result names, and of each name.
    private const int BaseShown = 10;
    private const int BaseNameShown = 200;

    /// <summary>The result of a check step whose failed check fails in nothing the base does not. The commit comes first, where a clipped reason keeps it.</summary>
    public static string AllOfBase(string check, string commit, IReadOnlyList<string> failures) =>
        $"check failed: {check}. Every failure is the base's, at commit {Short(commit)}, so the work was not sent back. A retry runs the check again. The base's failures:\n{Listed(failures)}";

    /// <summary>What a failed check's result adds where some of its failures are the base's.</summary>
    public static string SomeOfBase(string commit, IReadOnlyList<string> failures) =>
        $"These are the base's, at commit {Short(commit)}, and not this task's:\n{Listed(failures)}";

    private static string Short(string commit) => commit.Length > 12 ? commit[..12] : commit;

    private static string Listed(IReadOnlyList<string> failures)
    {
        var lines = failures.Take(BaseShown).Select(failure =>
        {
            var line = failure.ReplaceLineEndings(" ").Trim();
            return $"- {(line.Length > BaseNameShown ? line[..BaseNameShown] + "…" : line)}";
        });
        var more = failures.Count > BaseShown ? $"\nand {failures.Count - BaseShown} more" : "";
        return string.Join("\n", lines) + more;
    }

    private static string Clipped(string reason)
    {
        var line = reason.ReplaceLineEndings(" ").Trim().TrimEnd('.');
        return line.Length > FaultShown ? line[..FaultShown] + "…" : line;
    }

    /// <summary>A sentence that says a check of a task was run twice, and how that went.</summary>
    public static string Twice(CheckResult check) => check.Rerun is not { } rerun ? ""
        : check.PassedUnchanged ? $"It failed, then passed unchanged: run again {(rerun.Tests.Count == 0 ? "was" : "were")} {rerun.Again()}."
        : rerun.FaultAgain is not null ? "It was a fault both times it was run."
        : rerun.Tests.Count == 0 ? "It was run twice; the first run was a fault."
        : $"It was run twice: {rerun.Again()} did not pass when run again.";

    /// <summary>A check of a task's step, of which the whole output of the run that settled it is recorded.</summary>
    public static string OfStep(SalonConfig? config, string check, string output) =>
        Said(FailureReport.Of(config, check, output)?.Full, null, output, HeadShown, TailShown);

    /// <summary>A check that failed on a plan's branch, as its mend is told: of two runs, what each said.</summary>
    public static string ForMend(BranchEscalation failing) =>
        Told(failing, failing.Report?.Full, HeadShown, TailShown);

    /// <summary>The same as the plan's owner is told.</summary>
    public static string ForOwner(BranchEscalation failing) =>
        Told(failing, failing.Report?.Brief, OwnerHeadShown, OwnerTailShown);

    // The report is of the run that settled it. Two runs share the limits of one, half each.
    private static string Told(BranchEscalation failing, string? report, int head, int tail)
    {
        if (failing.Rerun is not { } rerun)
        {
            return Said(report, failing.Errors, failing.Output, head, tail);
        }

        string?[] parts =
        [
            Said(report, failing.Errors, "", head, tail),
            Run("The first run", rerun.First, head / 2, tail / 2),
            Run($"The second run, of {rerun.Again()},", rerun.Second, head / 2, tail / 2),
        ];
        return string.Join("\n\n", parts.Where(part => !string.IsNullOrEmpty(part)));
    }

    private static string? Run(string which, string output, int head, int tail)
    {
        var printed = output.Trim('\r', '\n');
        return printed.Length == 0 ? null : $"{which} printed:\n\n{PromptBuilder.Fenced(Ends(printed, head, tail))}";
    }

    private static string Said(string? report, string? errors, string output, int head, int tail)
    {
        List<string> parts = [];
        if (report is not null)
        {
            parts.Add($"What its output said:\n\n{PromptBuilder.Fenced(report)}");
        }
        else if (errors is not null)
        {
            parts.Add($"The first errors it found:\n\n{PromptBuilder.Fenced(errors)}");
        }

        var printed = output.Trim('\r', '\n');
        if (printed.Length > 0)
        {
            parts.Add($"What it printed:\n\n{PromptBuilder.Fenced(Ends(printed, head, tail))}");
        }

        return string.Join("\n\n", parts);
    }

    // No count is given: the text may have been cut once already, and a count of this cut would be too small.
    private static string Ends(string text, int head, int tail) =>
        text.Length <= head + tail ? text : $"{text[..head]}\n[the middle of the output is removed here]\n{text[^tail..]}";
}
