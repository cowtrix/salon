using Salon.Core;
using Salon.Engine;
using Salon.Providers;
using Salon.Providers.Fake;
using Salon.SourceControl;
using static Salon.Engine.Tests.TestRepo;

namespace Salon.Engine.Tests;

/// <summary>
/// A task in a repository with git submodules. The simulated repository holds no submodule, so only real git can
/// show what a step's folder holds of one and what a commit keeps of a write there.
/// </summary>
[Trait("Tier", "process")]
public sealed class SubmoduleTests : IDisposable
{
    private static readonly Workflow Direct = Templates.Load("direct");

    // Git takes no submodule from a folder on this machine unless it is told to.
    private static readonly string[] FromFolders = ["-c", "protocol.file.allow=always"];

    private readonly TestRepo _repo = new();
    private readonly string _library = Path.Combine(Path.GetTempPath(), "salon-tests", "lib-" + Guid.NewGuid().ToString("N")[..10]);

    public SubmoduleTests()
    {
        GitTemplate.Initialised.CopyTo(_library);
        File.WriteAllText(Path.Combine(_library, "ok.txt"), "pass\n");
        GitTemplate.Run(_library, "add", "--all");
        GitTemplate.Run(_library, "commit", "--quiet", "--message", "library");
    }

    public void Dispose()
    {
        _repo.Dispose();
        try
        {
            GitTemplate.Remove(_library);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
        }
    }

    private void AddSubmodules(params string[] paths)
    {
        foreach (var path in paths)
        {
            _repo.Git([.. FromFolders, "submodule", "add", "--quiet", _library, path]);
        }

        _repo.Git("commit", "--quiet", "--message", "submodules");
    }

    [Fact]
    public async Task A_check_reads_a_file_of_a_submodule()
    {
        var reads = OperatingSystem.IsWindows() ? "findstr /c:pass Modules\\X\\ok.txt" : "grep -q pass Modules/X/ok.txt";
        _repo.WriteConfig(DefaultConfig with { Checks = new Dictionary<string, string> { ["build"] = reads, ["test"] = DefaultConfig.Checks["test"] } });
        _repo.Commit("build against the library");
        AddSubmodules("Modules/X");

        var result = await _repo.Driver(new FakeProvider(Script(Passing))).StartAsync(Direct, new TaskOptions());

        Assert.Equal(TaskOutcome.AwaitingGate, result.Outcome);
        Assert.All(_repo.Events(result.TaskId).OfType<CheckResult>(), check => Assert.Equal(0, check.ExitCode));
    }

    [Fact]
    public async Task An_agent_is_told_of_the_submodules_and_cannot_write_into_one()
    {
        AddSubmodules("Modules/X", "Modules/Y");
        _repo.Git("submodule", "deinit", "--quiet", "Modules/Y");

        // Each but the last would be lost, or would take a submodule away.
        List<FakeToolCall> calls =
        [
            new() { Tool = ToolCommands.EditFile, Select = ["Modules/X/ok.txt", "pass", "fail"] },
            new() { Tool = ToolCommands.EditFile, Select = ["Modules/Y/new.txt", "", "new"] },
            new() { Tool = DeleteFiles.Tool, Select = ["modules/x/ok.txt"] },
            new() { Tool = CopyFiles.Copy, Select = ["src/existing.txt", "Modules/Y/copy.txt"] },
            new() { Tool = CopyFiles.Move, Select = ["Modules/X/ok.txt", "src/taken.txt"] },
            new() { Tool = CopyFiles.Move, Select = ["Modules", "Libraries"] },
            new() { Tool = CopyFiles.Copy, Select = ["Modules/X/ok.txt", "src/copied.txt"] },
        ];
        var provider = new Hands(calls);

        var result = await TestEngine.Driver(_repo.Root, provider, _repo.Source).StartAsync(Direct, new TaskOptions());

        Assert.Equal(TaskOutcome.AwaitingGate, result.Outcome);
        var refused = _repo.Events(result.TaskId).OfType<ToolCallRefused>().ToList();
        Assert.Equal(calls.Count - 1, refused.Count);
        Assert.All(refused, call => Assert.Contains("a task cannot change a submodule", call.Reason));
        Assert.Equal("pass", _repo.Show(result.TaskBranch, "src/copied.txt"));
        var prompt = provider.Prompt.ReplaceLineEndings("\n").Split('\n');
        var readOnly = Assert.Single(prompt, line => line.StartsWith("- Read-only submodules:", StringComparison.Ordinal));
        Assert.Contains("Modules/X", readOnly);
        Assert.Contains("Modules/Y", readOnly);
        var empty = Assert.Single(prompt, line => line.StartsWith("- Empty submodules", StringComparison.Ordinal));
        Assert.Contains("Modules/Y", empty);
        Assert.DoesNotContain("Modules/X", empty);
    }

    [Fact]
    public async Task A_missing_commit_starts_no_agent_and_no_check()
    {
        AddSubmodules("Modules/X");
        var missing = new string('1', 40);
        _repo.Git("update-index", "--cacheinfo", $"160000,{missing},Modules/X");
        _repo.Git("commit", "--quiet", "--message", "a commit nobody fetched");
        var provider = new FakeProvider(Script(Passing));

        var thrown = await Assert.ThrowsAsync<SourceControlException>(() => _repo.Driver(provider).StartAsync(Direct, new TaskOptions { TaskId = "t" }));

        Assert.Equal($"The submodule 'Modules/X' is recorded at commit {missing}, which its repository does not hold. Run 'git -C Modules/X fetch' in the main checkout.", thrown.Message);
        Assert.Empty(provider.Requests);
        Assert.Empty(_repo.Events("t").OfType<CheckResult>());
        Assert.Equal(0, _repo.WorkingCopyCount());
    }

    /// <summary>An agent with no file tools of its own, which makes these calls and then writes what the check looks for.</summary>
    private sealed class Hands(IReadOnlyList<FakeToolCall> calls) : IAgentProvider
    {
        public string Name => "hands";

        public ProviderCapabilities Capabilities => ProviderCapabilities.CallsTools | ProviderCapabilities.NeedsFileTools;

        public string Prompt { get; private set; } = "";

        public async IAsyncEnumerable<AgentEvent> RunStepAsync(
            StepRequest request, [System.Runtime.CompilerServices.EnumeratorCancellation] CancellationToken cancellationToken)
        {
            if (request.StepId == "implement")
            {
                Prompt = request.Prompt;
                foreach (var call in calls)
                {
                    await request.Tools!.CallAsync(call.Tool, call.Select, cancellationToken);
                }

                await request.Tools!.CallAsync(ToolCommands.EditFile, ["src/ok.txt", "", "pass"], cancellationToken);
            }

            yield return new AgentFinished("pass", true);
        }
    }
}
