using System.Text.RegularExpressions;

namespace Salon.Core;

/// <summary>Reads the text of <c>dotnet build</c>: each error and warning once.</summary>
public sealed partial class DotnetBuildReader : ICommandReader
{
    public const string ReaderName = "dotnet-build";

    public string Name => ReaderName;

    [GeneratedRegex(@"^\s*(?<file>\S.*?)(?:\((?<line>\d+)(?:,\d+(?:,\d+,\d+)?)?\))?\s*: (?<sev>error|warning) (?<code>[A-Za-z]+\d+)\s*: (?<msg>.*)$")]
    private static partial Regex DiagnosticLine();

    [GeneratedRegex(@"\s\[[^\[\]]*\]\s*$")]
    private static partial Regex ProjectSuffix();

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
        var warnings = new List<BuildDiagnostic>();
        var seen = new HashSet<(bool, BuildDiagnostic)>();
        var succeeded = false;
        var failed = false;
        string? couldNotStart = null;

        foreach (var raw in output.Split('\n'))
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
            var diagnostic = new BuildDiagnostic(file, lineNumber, match.Groups["code"].Value, message);
            if (!seen.Add((isError, diagnostic)))
            {
                continue;
            }

            (isError ? errors : warnings).Add(diagnostic);
            if (isError && file == "MSBUILD")
            {
                couldNotStart ??= $"{diagnostic.Code}: {message}";
            }
        }

        if (!succeeded && !failed && errors.Count == 0 && warnings.Count == 0)
        {
            return null;
        }

        var end = couldNotStart is not null ? ReportEnd.BrokenOff
            : errors.Count > 0 || failed ? ReportEnd.Failed
            : ReportEnd.Passed;
        return new CommandReport
        {
            Reader = ReaderName,
            End = end,
            Errors = errors,
            Warnings = warnings,
            Reason = couldNotStart is null ? null : $"the build could not start: {couldNotStart}",
        };
    }
}
