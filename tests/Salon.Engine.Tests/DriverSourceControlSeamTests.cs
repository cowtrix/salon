using System.Reflection;
using System.Text.RegularExpressions;
using Salon.Core;
using Salon.Providers.Fake;
using Salon.SourceControl;
using static Salon.Engine.Tests.SimulatedTestRepo;

namespace Salon.Engine.Tests;

/// <summary>Wraps a source control and records every call made on the repositories it opens.</summary>
internal sealed class RecordingSourceControl(ISourceControl inner) : ISourceControl
{
    private readonly List<string> _calls = [];

    /// <summary>Told of each call on an opened repository before it is made; what it throws is what the call throws.</summary>
    public Action<string>? Before { get; set; }

    public List<string> Calls
    {
        get
        {
            lock (_calls)
            {
                return [.. _calls];
            }
        }
    }

    public IRepository Open(string folder, Signature author)
    {
        lock (_calls)
        {
            _calls.Add("Open");
        }

        var proxy = DispatchProxy.Create<IRepository, Recorder>();
        var recorder = (Recorder)(object)proxy;
        recorder.Target = inner.Open(folder, author);
        recorder.Record = name =>
        {
            lock (_calls)
            {
                _calls.Add(name);
            }

            Before?.Invoke(name);
        };
        return proxy;
    }

    public bool BelongsToRepository(string folder) => inner.BelongsToRepository(folder);

    public IReadOnlyList<string> RepositoryVariables => inner.RepositoryVariables;

    public class Recorder : DispatchProxy
    {
        public IRepository Target { get; set; } = null!;

        public Action<string> Record { get; set; } = null!;

        protected override object? Invoke(MethodInfo? targetMethod, object?[]? args)
        {
            Record(targetMethod!.Name.StartsWith("get_", StringComparison.Ordinal) ? targetMethod.Name[4..] : targetMethod.Name);
            try
            {
                return targetMethod.Invoke(Target, args);
            }
            catch (TargetInvocationException e) when (e.InnerException is not null)
            {
                System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(e.InnerException).Throw();
                throw;
            }
        }
    }
}

public class DriverSourceControlSeamTests
{
    private static readonly Workflow Direct = Templates.Load("direct");

    [Fact]
    public async Task A_task_reaches_source_control_through_the_contract_from_start_to_approval()
    {
        using var repo = new SimulatedTestRepo();
        var recording = new RecordingSourceControl(repo.Source);
        var driver = repo.Driver(new FakeProvider(Script(Passing)), sourceControl: recording);
        driver.Commands = new SimulatedChecks();

        var started = await driver.StartAsync(Direct, new TaskOptions());
        var decided = await driver.DecideAsync(started.TaskId, approve: true);

        Assert.Equal(TaskOutcome.AwaitingGate, started.Outcome);
        Assert.Equal(TaskOutcome.Approved, decided.Outcome);
        Assert.Equal("pass", repo.Show(started.TaskBranch, "src/ok.txt"));
        Assert.Equal(0, repo.WorkingCopyCount());

        var calls = recording.Calls;
        Assert.Contains("Open", calls);
        Assert.Contains("CreateBranch", calls);
        Assert.Contains("AddWorkingCopy", calls);
        Assert.Contains("ChangedPaths", calls);
        Assert.Contains("CommitAll", calls);
        Assert.Contains("AdvanceBranch", calls);
        Assert.Contains("RemoveWorkingCopy", calls);
        Assert.Contains("CommitFile", calls);
        Assert.Contains("Conflicts", calls);
        Assert.True(calls.IndexOf("CreateBranch") < calls.IndexOf("AddWorkingCopy"));
        Assert.True(calls.IndexOf("AddWorkingCopy") < calls.IndexOf("CommitAll"));
        Assert.True(calls.IndexOf("CommitAll") < calls.IndexOf("AdvanceBranch"));
        Assert.True(calls.IndexOf("AdvanceBranch") < calls.IndexOf("RemoveWorkingCopy"));
        Assert.NotNull(decided.Merge);
    }
}

/// <summary>The source of salon's projects, for the scans that read it.</summary>
internal static class SalonSources
{
    public static string Folder()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (!File.Exists(Path.Combine(directory!.FullName, "Salon.slnx")))
        {
            directory = directory.Parent;
        }

        return Path.Combine(directory.FullName, "src");
    }

    /// <summary>Where a source file or the project file of the engine matches one of the patterns, as "file: match".</summary>
    public static IReadOnlyList<string> InTheEngine(IReadOnlyList<Regex> patterns, params string[] except)
    {
        var engine = Path.Combine(Folder(), "Salon.Engine");
        var files = Directory.EnumerateFiles(engine, "*", SearchOption.AllDirectories)
            .Where(file => Path.GetExtension(file) is ".cs" or ".csproj")
            .Select(file => Path.GetRelativePath(engine, file).Replace('\\', '/'))
            .Where(file => !file.Split('/').Any(part => part is "bin" or "obj"))
            .ToList();
        Assert.Contains("Driver.cs", files);
        Assert.Contains("Salon.Engine.csproj", files);

        return [.. files.Except(except)
            .SelectMany(file => patterns.SelectMany(pattern => pattern.Matches(File.ReadAllText(Path.Combine(engine, file))))
                .Select(match => $"{file}: {match.Value}"))];
    }
}

public class DriverSourceControlSourceTests
{
    private static readonly string[] Forbidden =
        ["new Git(", "Git.FindRoot", "Git.CommitAll", "Git.ChangedPaths", "Git.IgnoredFiles", "Git.CommitFile", "AddWorktree", "RemoveWorktree"];

    [Fact]
    public void Only_the_source_control_implementations_write_salons_mark_on_a_commit()
    {
        var sources = SalonSources.Folder();
        var written = Directory.EnumerateFiles(sources, "*", SearchOption.AllDirectories)
            .Where(file => Path.GetExtension(file) is ".cs" or ".razor")
            .Select(file => (File: file, Parts: Path.GetRelativePath(sources, file).Split(Path.DirectorySeparatorChar)))
            .Where(one => !one.Parts[0].StartsWith("Salon.SourceControl.", StringComparison.Ordinal) && !one.Parts.Any(part => part is "bin" or "obj"))
            // Addresses.InSubject reads the mark of a commit already made, and writes none.
            .Where(one => one.Parts is not ["Salon.Core", "Addresses.cs"])
            .Where(one => File.ReadAllText(one.File) is var text
                && (text.Contains("\"salon: ", StringComparison.Ordinal) || text.Contains("CommitPrefix", StringComparison.Ordinal)))
            .Select(one => string.Join('/', one.Parts));

        Assert.Empty(written);
    }

    [Fact]
    public void The_engine_reaches_source_control_only_through_the_contract()
    {
        Regex[] patterns =
        [
            .. Forbidden.Select(text => new Regex(Regex.Escape(text))),
            // The git implementation: its project and namespace, and its type.
            new(@"\bSalon\.SourceControl\.Git\b|\bGitSourceControl\b"),
            // Git's own folder and variables.
            new(@"\.git\b|\bGIT_\w*"),
            // Git as a program's name, or at the head of a command line that is started.
            new("\"git(\\.exe)?\""),
            new("(?:\\b(?:ProcessStartInfo|Start|CommandRequest|RunShellAsync)\\s*\\(|\\b(?:FileName|CommandLine)\\s*[:=])\\s*[$@]*\"+git\\b[^\"\r\n]*"),
        ];

        Assert.Empty(SalonSources.InTheEngine(patterns));
    }
}
