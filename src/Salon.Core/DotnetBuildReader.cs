using System.Text.RegularExpressions;

namespace Salon.Core;

/// <summary>
/// Reads the text of <c>dotnet build</c>: each error and warning once. A warning needs a code; an error does not,
/// since a crash of the compiler or an analyser prints none.
/// </summary>
public sealed partial class DotnetBuildReader : ICommandReader
{
    public const string ReaderName = "dotnet-build";

    private const string Terminated = "Process terminated.";

    public string Name => ReaderName;

    [GeneratedRegex(@"^\s*(?<file>\S.*?)(?:\((?<line>\d+)(?:,\d+(?:,\d+,\d+)?)?\))?\s*: (?<sev>error|warning) (?<code>[A-Za-z]+\d+)?\s*: (?<msg>.*)$")]
    private static partial Regex DiagnosticLine();

    [GeneratedRegex(@"\s\[(?<path>[^\[\]]*?)(?:::[^\[\]]*)?\]\s*$")]
    private static partial Regex ProjectSuffix();

    [GeneratedRegex(@"\.[a-z]*proj$", RegexOptions.IgnoreCase)]
    private static partial Regex ProjectFile();

    [GeneratedRegex(@"\.slnx?$", RegexOptions.IgnoreCase)]
    private static partial Regex SolutionFile();

    /// <summary>
    /// Whether a line of other output is an error of a build. Only what MSBuild marks as its own is taken: a line not
    /// indented that names the project or solution it was building, or MSBUILD itself. A line of xUnit's own log is
    /// not one, since it repeats what a test said.
    /// </summary>
    /// <param name="project">The project file's name; null where the line names none.</param>
    internal static bool IsBuildError(string line, out string? project)
    {
        project = null;
        if (line.Length == 0 || char.IsWhiteSpace(line[0]) || line.StartsWith("[xUnit.net", StringComparison.Ordinal)
            || DiagnosticLine().Match(line) is not { Success: true } match || match.Groups["sev"].Value != "error")
        {
            return false;
        }

        var file = match.Groups["file"].Value.Trim();
        var suffix = ProjectSuffix().Match(match.Groups["msg"].Value).Groups["path"].Value;
        var path = ProjectFile().IsMatch(suffix) ? suffix : ProjectFile().IsMatch(file) ? file : null;
        project = path?[(path.LastIndexOfAny(['\\', '/']) + 1)..];
        return project is not null || SolutionFile().IsMatch(suffix) || file == "MSBUILD";
    }

    public CommandReport? Read(string? output)
    {
        try
        {
            return ReadText(output);
        }
        catch (Exception)
        {
            return null;
        }
    }

    private static CommandReport? ReadText(string? output)
    {
        if (string.IsNullOrWhiteSpace(output))
        {
            return null;
        }

        var errors = new List<BuildDiagnostic>();
        var uncoded = new List<BuildDiagnostic>();
        string? framesIn = null;
        var warnings = new List<BuildDiagnostic>();
        var seen = new HashSet<(bool, BuildDiagnostic)>();
        var succeeded = false;
        var failed = false;
        string? couldNotStart = null;

        var stopped = CheckOutput.StopOf(output);
        foreach (var raw in (stopped?.Before ?? output).Split('\n'))
        {
            var line = raw.TrimEnd('\r');
            var trimmed = line.Trim();
            if (trimmed.StartsWith("Build succeeded", StringComparison.Ordinal))
            {
                succeeded = true;
                continue;
            }

            if (trimmed.StartsWith("Build FAILED", StringComparison.Ordinal))
            {
                failed = true;
                continue;
            }

            var match = DiagnosticLine().Match(line);
            if (!match.Success)
            {
                continue;
            }

            var isError = match.Groups["sev"].Value == "error";
            var message = ProjectSuffix().Replace(match.Groups["msg"].Value, "").Trim();
            int? lineNumber = match.Groups["line"].Success && int.TryParse(match.Groups["line"].Value, out var n) ? n : null;
            var file = match.Groups["file"].Value.Trim();
            var code = match.Groups["code"].Value;
            if (code.Length == 0)
            {
                if (!isError)
                {
                    continue;
                }

                if (message.StartsWith("at ", StringComparison.Ordinal))
                {
                    framesIn ??= file;
                    continue;
                }
            }

            var diagnostic = new BuildDiagnostic(file, lineNumber, code, message);
            if (!seen.Add((isError, diagnostic)))
            {
                continue;
            }

            if (!isError)
            {
                warnings.Add(diagnostic);
            }
            else if (code.Length == 0)
            {
                uncoded.Add(diagnostic);
            }
            else
            {
                errors.Add(diagnostic);
                if (file == "MSBUILD")
                {
                    couldNotStart ??= $"{code}: {message}";
                }
            }
        }

        var crash = errors.Count == 0 ? CrashOf(uncoded, framesIn) : null;
        if (stopped is null && !succeeded && !failed && errors.Count == 0 && uncoded.Count == 0 && warnings.Count == 0 && crash is null)
        {
            return null;
        }

        var reason = stopped is not null ? stopped.Reason
            : couldNotStart is not null ? $"the build could not start: {couldNotStart}"
            : crash is not null ? $"the build broke off: {crash}"
            : null;
        var end = reason is not null ? ReportEnd.BrokenOff
            : errors.Count > 0 || uncoded.Count > 0 || failed ? ReportEnd.Failed
            : ReportEnd.Passed;
        return new CommandReport
        {
            Reader = ReaderName,
            End = end,
            Errors = [.. errors, .. uncoded],
            Warnings = warnings,
            Reason = reason,
        };
    }

    /// <summary>What crashed, and with what where the output says; null where the uncoded errors and frames show no crash.</summary>
    private static string? CrashOf(List<BuildDiagnostic> uncoded, string? framesIn)
    {
        var at = uncoded.FindIndex(e => e.Message == Terminated);
        var file = at >= 0 ? uncoded[at].File : framesIn;
        if (file is null)
        {
            return null;
        }

        var name = file[(file.LastIndexOfAny(['\\', '/']) + 1)..];
        var cause = at >= 0 && at + 1 < uncoded.Count ? uncoded[at + 1].Message : null;
        return cause is null ? $"{name} crashed" : $"{name} crashed: {cause}";
    }
}
