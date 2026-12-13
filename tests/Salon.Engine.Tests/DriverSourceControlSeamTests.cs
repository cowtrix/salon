using System.Reflection;
using Salon.Core;
using Salon.Providers.Fake;
using Salon.SourceControl;
using static Salon.Engine.Tests.SimulatedTestRepo;

namespace Salon.Engine.Tests;

/// <summary>Wraps <see cref="GitSourceControl"/> and records every call made on the repositories it opens.</summary>
internal sealed class RecordingSourceControl(ISourceControl inner) : ISourceControl
{
    private readonly List<string> _calls = [];

    public RecordingSourceControl() : this(new GitSourceControl())
    {
    }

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

public class DriverSourceControlSourceTests
{
    private static readonly string[] Forbidden =
        ["new Git(", "Git.FindRoot", "Git.CommitAll", "Git.ChangedPaths", "Git.IgnoredFiles", "Git.CommitFile", "AddWorktree", "RemoveWorktree"];

    private static string Sources()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (!File.Exists(Path.Combine(directory!.FullName, "Salon.slnx")))
        {
            directory = directory.Parent;
        }

        return Path.Combine(directory.FullName, "src");
    }

    private static string EngineSource(string file) => File.ReadAllText(Path.Combine(Sources(), "Salon.Engine", file));

    [Fact]
    public void Only_the_source_control_implementations_write_salons_mark_on_a_commit()
    {
        var sources = Sources();
        var written = Directory.EnumerateFiles(sources, "*", SearchOption.AllDirectories)
            .Where(file => Path.GetExtension(file) is ".cs" or ".razor")
            .Select(file => (File: file, Parts: Path.GetRelativePath(sources, file).Split(Path.DirectorySeparatorChar)))
            .Where(one => !one.Parts[0].StartsWith("Salon.SourceControl.", StringComparison.Ordinal) && !one.Parts.Any(part => part is "bin" or "obj"))
            .Where(one => File.ReadAllText(one.File) is var text
                && (text.Contains("\"salon: ", StringComparison.Ordinal) || text.Contains("CommitPrefix", StringComparison.Ordinal)))
            .Select(one => string.Join('/', one.Parts));

        Assert.Empty(written);
    }

    [Theory]
    [InlineData("Driver.cs")]
    [InlineData("StepTools.cs")]
    public void The_driver_and_the_step_tools_reach_source_control_only_through_the_contract(string file)
    {
        var text = EngineSource(file);

        Assert.All(Forbidden, forbidden => Assert.DoesNotContain(forbidden, text));
    }
}
