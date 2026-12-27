namespace Salon.Core;

/// <summary>How a command's run ended. Broken off is apart from failed: the run did not finish.</summary>
public enum ReportEnd
{
    Passed,
    Failed,
    BrokenOff,
}

/// <summary>A place in a file of the repository.</summary>
public sealed record SourceFrame(string Method, string File, int Line);

/// <summary>One test project's counts. <see cref="Duration"/> is null when the output did not say.</summary>
public sealed record TestProjectReport(string Name, string? Framework, int Passed, int Failed, int Skipped, TimeSpan? Duration);

/// <summary>A failed test: its name, its message, and the first frame of its trace that is a file of the repository.</summary>
public sealed record FailedTest(string Name, string Message, SourceFrame? Frame);

/// <summary>One error or warning of a build. <see cref="Line"/> is null when it has none, and <see cref="Code"/> is empty.</summary>
public sealed record BuildDiagnostic(string File, int? Line, string Code, string Message);

/// <summary>
/// What a command's output said, in salon's own form. Everything past a reader knows this and no tool's
/// output. It is derived from the text of a run and is never recorded.
/// </summary>
public sealed record CommandReport
{
    /// <summary>The reader that made it, such as <c>dotnet-test</c>.</summary>
    public required string Reader { get; init; }

    public required ReportEnd End { get; init; }

    /// <summary>It is the report of a run of tests.</summary>
    public bool IsTests => Reader == "dotnet-test";

    /// <summary>It is a run of tests that could not be built, so none ran.</summary>
    public bool NoTestsRan => IsTests && Reason == DotnetTestReader.BuildFailed;

    /// <summary>For tests: each project that reported.</summary>
    public IReadOnlyList<TestProjectReport> Projects { get; init; } = [];

    /// <summary>For tests: how many more reported than <see cref="Projects"/> lists.</summary>
    public int UnlistedProjects { get; init; }

    /// <summary>For tests: each failed test.</summary>
    public IReadOnlyList<FailedTest> FailedTests { get; init; } = [];

    /// <summary>For tests: how many more failed than <see cref="FailedTests"/> names.</summary>
    public int UnnamedFailures { get; init; }

    /// <summary>
    /// For tests: each project whose build errors were printed, by its project file's name, whether others ran or
    /// nothing did. Empty for a run that broke off.
    /// </summary>
    public IReadOnlyList<string> UnbuiltProjects { get; init; } = [];

    /// <summary>Each error of a build once. For tests, empty for a run that broke off.</summary>
    public IReadOnlyList<BuildDiagnostic> Errors { get; init; } = [];

    /// <summary>
    /// For tests: how many more errors of a build stand in what tests said. They may only be quoted, so they are not
    /// in <see cref="Errors"/>.
    /// </summary>
    public int PossibleErrorsLeftOut { get; init; }

    /// <summary>For a build: each warning once.</summary>
    public IReadOnlyList<BuildDiagnostic> Warnings { get; init; } = [];

    /// <summary>When the run broke off, or <see cref="NoTestsRan"/>: why, in a line.</summary>
    public string? Reason { get; init; }

    /// <summary>When the run broke off: the test running at the time, if the output names one.</summary>
    public string? RunningTest { get; init; }

    /// <summary>The other tests running at the time, where the output lists more than <see cref="RunningTest"/>.</summary>
    public IReadOnlyList<string> AlsoRunning { get; init; } = [];
}

/// <summary>Turns what a command left into a report. A pure function of the text.</summary>
public interface ICommandReader
{
    /// <summary>The name <c>salon.json</c> gives it.</summary>
    string Name { get; }

    /// <summary>The report, or null for text it does not know. Never a guess, never an exception.</summary>
    CommandReport? Read(string? output);
}

/// <summary>One failed test as the output gave it, whole: what the report keeps only the start of.</summary>
public sealed record FailedTestDetail(string Name, string Message, string Trace, string Output);

/// <summary>A reader that can be asked again, of the same text, for one failed test's whole message, trace and output. Pure like <see cref="ICommandReader"/>.</summary>
public interface IFailureDetailReader
{
    /// <summary>The named test's detail, or null when the text has no failed test of that name. Never an exception.</summary>
    FailedTestDetail? ReadFailure(string? output, string name);
}

/// <summary>The readers there are, by name. Another toolchain is one more reader and one more entry here.</summary>
public static class CommandReaders
{
    private static readonly ICommandReader[] All = [new DotnetTestReader(), new DotnetBuildReader()];

    public static IReadOnlyList<string> Names { get; } = All.Select(r => r.Name).ToArray();

    /// <summary>The reader of that name, or null when there is none.</summary>
    public static ICommandReader? Find(string? name) =>
        name is null ? null : All.FirstOrDefault(r => string.Equals(r.Name, name, StringComparison.Ordinal));
}
