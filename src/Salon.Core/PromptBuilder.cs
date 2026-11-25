using System.Text;

namespace Salon.Core;

/// <summary>A file from the repository placed in every prompt, such as the project's instructions.</summary>
public sealed record ContextFile(string Path, string Text);

/// <summary>Cuts long text to a fixed size and says how much went.</summary>
public static class Clip
{
    public static string Tail(string text, int limit) =>
        text.Length <= limit ? text : $"[{text.Length - limit} earlier characters removed]\n{text[^limit..]}";
}

/// <summary>Builds the prompt for one attempt of a step. Every provider receives this text unchanged.</summary>
public static class PromptBuilder
{
    public const int CheckOutputLimit = 4_000;

    /// <summary>In bytes.</summary>
    public const int DiffLimit = 200_000;
    public const string DiffFileName = "change.diff";

    /// <param name="diffPath">For a Verify step, the file that holds the change under review.</param>
    public static string Build(Step step, int attempt, RunState state, IReadOnlyList<ContextFile> context, string? diffPath = null)
    {
        var sb = new StringBuilder();
        sb.Append(step.Role.Trim()).Append('\n');

        if (context.Count > 0)
        {
            sb.Append("\n## Project context\n\nThese files from the repository describe the project and its rules.\n");
            foreach (var file in context)
            {
                sb.Append($"\n### {file.Path}\n\n{Fenced(file.Text)}\n");
            }
        }

        if (state.Task.Length > 0)
        {
            sb.Append("\n## Task\n\n").Append(Quote(state.Task)).Append('\n');
        }

        if (step.Kind == StepKind.Author)
        {
            sb.Append("\n## Where you may write\n\n");
            sb.Append(step.WriteScope.Count == 0
                ? "This step may not create or change any file.\n"
                : $"You may create or change files only where these patterns match: {string.Join(", ", step.WriteScope.Select(p => $"`{p}`"))}.\n");
            sb.Append("If anything else is created or changed, the whole attempt is discarded.\n");

            if (attempt > 1 && state.SentBackBy is { } from)
            {
                SentBack(sb, attempt, from, state);
            }
        }

        if (step.Kind == StepKind.Verify)
        {
            sb.Append("\n## The change\n\n");
            sb.Append($"The change under review is the diff from the start of the run to now. It is in the file `{diffPath}`.\n");
            sb.Append("The working directory holds the files as changed.\n");

            if (state.Checks.Count > 0)
            {
                sb.Append("\n## Check results\n\n");
                foreach (var check in state.Checks.Values.OrderBy(c => c.Seq))
                {
                    sb.Append($"- `{check.Name}` exited with {check.ExitCode}\n");
                }
            }

            sb.Append("\n## Your verdict\n\n");
            sb.Append("Give a verdict of `pass` or `fail`, and your findings as a list. Each finding says what is wrong and where.\n");
            sb.Append("A verdict of `fail` needs at least one finding.\n");
        }

        foreach (var input in step.Inputs.Where(state.Results.ContainsKey))
        {
            sb.Append($"\n## Result of step `{input}`\n\n{Fenced(state.Results[input])}\n");
        }

        return sb.ToString();
    }

    private static void SentBack(StringBuilder sb, int attempt, string from, RunState state)
    {
        sb.Append("\n## Why the last attempt was sent back\n\n");
        sb.Append($"This is attempt {attempt}. Step `{from}` did not pass. Its result:\n\n");
        sb.Append(Fenced(state.Results.GetValueOrDefault(from, "no result was recorded"))).Append('\n');

        // A check step stops at its first failure, so an older attempt's failures may still be the latest for their names.
        var last = state.FinishedAttempts.GetValueOrDefault(from);
        foreach (var check in state.Checks.Values.Where(c => c.StepId == from && c.Attempt == last && c.ExitCode != 0).OrderBy(c => c.Seq))
        {
            sb.Append($"\nCheck `{check.Name}` exited with {check.ExitCode}. The end of its output:\n\n");
            sb.Append(Fenced(Clip.Tail(check.Output, CheckOutputLimit))).Append('\n');
        }
    }

    /// <summary>Text from outside salon goes in a fence longer than any in the text, so it cannot pass for a section of the prompt.</summary>
    private static string Fenced(string text)
    {
        var body = Body(text);
        var longest = 0;
        var run = 0;
        foreach (var c in body)
        {
            run = c == '~' ? run + 1 : 0;
            longest = Math.Max(longest, run);
        }

        var fence = new string('~', Math.Max(3, longest + 1));
        return $"{fence}\n{body}\n{fence}";
    }

    private static string Body(string text) => text.ReplaceLineEndings("\n").Trim('\n');

    private static string Quote(string text) =>
        string.Join('\n', Body(text).Split('\n').Select(line => line.Length == 0 ? ">" : $"> {line}"));
}
