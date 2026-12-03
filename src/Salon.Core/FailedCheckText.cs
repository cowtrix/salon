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

    /// <summary>A check of a task's step, of which the whole output is recorded.</summary>
    public static string OfStep(SalonConfig? config, string check, string output) =>
        Said(FailureReport.Of(config, check, output)?.Full, null, output, HeadShown, TailShown);

    /// <summary>A check that failed on a plan's branch, as its mend is told.</summary>
    public static string ForMend(BranchEscalation failing) => Said(failing.Report?.Full, failing.Errors, failing.Output, HeadShown, TailShown);

    /// <summary>The same as the plan's owner is told.</summary>
    public static string ForOwner(BranchEscalation failing) => Said(failing.Report?.Brief, failing.Errors, failing.Output, OwnerHeadShown, OwnerTailShown);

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
