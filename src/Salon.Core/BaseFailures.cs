namespace Salon.Core;

/// <summary>One failure a run names.</summary>
/// <param name="Key">What it is matched by: the same in two folders, and with its lines moved.</param>
/// <param name="Text">How it is told.</param>
public sealed record NamedFailure(string Key, string Text);

/// <summary>The failures a failed run names, and whether they are all it has.</summary>
public sealed record RunFailures(IReadOnlyList<NamedFailure> Named, bool AllNamed);

/// <summary>Which failures of a task's run the base's run has too, and whether that is every one.</summary>
public sealed record SharedFailures(IReadOnlyList<string> Named, bool All);

/// <summary>
/// Matches the failures of a task's check with those of the same check on its base. Where in doubt a failure is the
/// task's: a theory keeps its arguments, and a failure the task has more often than the base is its own.
/// </summary>
public static class BaseFailures
{
    /// <summary>
    /// The failed tests and build errors a run names. Null where it names none, or is a fault: stopped, broken off or
    /// crashed, which says nothing of the code.
    /// </summary>
    /// <param name="folder">Where the check ran, which is left out of every name.</param>
    public static RunFailures? Of(SalonConfig config, string check, string output, string folder)
    {
        if (CheckFaults.Of(config, check, output) is not null
            || ReportText.Of(config, check, output) is not { End: not ReportEnd.Passed } report)
        {
            return null;
        }

        var tests = report.Reader == DotnetTestReader.ReaderName;
        // Of a test run, read from the whole output in place of the report's: that has none of a run that never began,
        // and leaves out what may only be quoted, where a failure in doubt is the task's.
        var errors = tests ? new DotnetBuildReader().Read(output)?.Errors ?? [] : report.Errors;
        List<NamedFailure> named =
        [
            .. report.FailedTests.Select(test => Relative(test.Name, folder)).Select(name => new NamedFailure($"test\n{name}", name)),
            .. errors.Select(error =>
            {
                var (file, message) = (Relative(error.File, folder), Relative(error.Message, folder));
                var code = error.Code.Length == 0 ? "" : $"{error.Code}: ";
                return new NamedFailure($"error\n{error.Code}\n{file}\n{message}", $"{file}: {code}{message}");
            }),
        ];
        if (named.Count == 0)
        {
            return null;
        }

        // Broken off and no fault is a test run that never began, which has its errors alone.
        var all = report.UnnamedFailures == 0 && report.UnlistedProjects == 0
            && (!tests || report.End == ReportEnd.BrokenOff
                || (report.Projects.Count > 0 && report.Projects.Sum(project => project.Failed) == report.FailedTests.Count));
        return new RunFailures(named, all);
    }

    /// <summary>Null where the base has none of the task's failures.</summary>
    public static SharedFailures? Shared(RunFailures task, IReadOnlyList<NamedFailure> bases)
    {
        var left = bases.GroupBy(failure => failure.Key, StringComparer.Ordinal).ToDictionary(g => g.Key, g => g.Count(), StringComparer.Ordinal);
        List<string> shared = [];
        foreach (var failure in task.Named)
        {
            if (left.GetValueOrDefault(failure.Key) > 0)
            {
                left[failure.Key]--;
                shared.Add(failure.Text);
            }
        }

        return shared.Count == 0 ? null : new SharedFailures(shared, task.AllNamed && shared.Count == task.Named.Count);
    }

    private static string Relative(string text, string folder)
    {
        var root = folder.Replace('\\', '/').TrimEnd('/');
        return text.Replace('\\', '/')
            .Replace(root + "/", "", StringComparison.OrdinalIgnoreCase)
            .Replace(root, ".", StringComparison.OrdinalIgnoreCase);
    }
}
