using Salon.Core;
using Salon.Engine;
using Salon.Providers;
using Salon.Providers.Fake;
using static Salon.Engine.Tests.SimulatedTestRepo;

namespace Salon.Engine.Tests;

public class PromptAndScratchTests
{
    /// <summary>A Driver over the simulation for a provider of any kind, its checks answered without a process.</summary>
    private static Driver Simulated(SimulatedTestRepo repo, IAgentProvider provider)
    {
        var driver = TestEngine.SimulatedDriver(repo.Root, provider, repo.Source);
        driver.Commands = new SimulatedChecks();
        return driver;
    }

    /// <summary>Lets a test look at each request while its step is still running.</summary>
    private sealed class Spy(FakeProvider inner, Action<StepRequest> see) : IAgentProvider
    {
        public string Name => "spy";

        public ProviderCapabilities Capabilities => ProviderCapabilities.None;

        public IAsyncEnumerable<AgentEvent> RunStepAsync(StepRequest request, CancellationToken cancellationToken)
        {
            see(request);
            return inner.RunStepAsync(request, cancellationToken);
        }
    }

    private sealed record Seen(StepRequest Request, string[] ScratchEntries, byte[]? Diff);

    private static Spy Watching(FakeScript script, List<Seen> seen) => new(new FakeProvider(script), request =>
    {
        var diff = Path.Combine(request.ScratchDirectory, PromptBuilder.DiffFileName);
        seen.Add(new Seen(
            request,
            [.. Directory.EnumerateFileSystemEntries(request.ScratchDirectory).Select(Path.GetFileName)!],
            File.Exists(diff) ? File.ReadAllBytes(diff) : null));
    });

    [Theory]
    [InlineData("direct")]
    [InlineData("reviewed")]
    public async Task The_reviewer_is_given_the_description_and_the_check_results(string template)
    {
        using var repo = new SimulatedTestRepo();
        var provider = new FakeProvider(Script(Passing with { Result = "implemented it" }));

        await repo.DriverWithChecks(provider).StartAsync(Templates.Load(template), new TaskOptions { Description = "Add the greeting." });

        var review = provider.Requests.Single(r => r.StepId == "review");
        Assert.Equal(AgentStepKind.Verify, review.Kind);
        Assert.Empty(review.Inputs);
        Assert.Contains("> Add the greeting.", review.Prompt);
        Assert.Contains("- `test` exited with 0", review.Prompt);
        Assert.Equal("model-c", review.Model);

        var implement = provider.Requests.Single(r => r.StepId == "implement");
        Assert.Equal(AgentStepKind.Author, implement.Kind);
        Assert.Contains("> Add the greeting.", implement.Prompt);
        Assert.Equal("model-b", implement.Model);
    }

    [Fact]
    public async Task The_description_is_recorded_when_the_task_starts()
    {
        using var repo = new SimulatedTestRepo();

        var task = await repo.DriverWithChecks(new FakeProvider(Script(Passing))).StartAsync(Templates.Load("direct"), new TaskOptions { Description = "Add the greeting." });

        Assert.Equal("Add the greeting.", repo.Events(task.TaskId).OfType<TaskStarted>().Single().Description);
        Assert.Contains("## Task\n\n> Add the greeting.\n", repo.Show(task.TaskBranch, Driver.RecordPath(task.TaskId, "summary.md")).ReplaceLineEndings("\n"));
    }

    [Fact]
    public async Task A_retry_is_told_which_check_failed_and_what_it_printed()
    {
        using var repo = new SimulatedTestRepo();
        var provider = new FakeProvider(Script(Failing, Passing));

        var task = await repo.DriverWithChecks(provider).StartAsync(Templates.Load("reviewed"), new TaskOptions());

        var retry = provider.Requests.Single(r => r.StepId == "implement" && r.Attempt == 2);
        Assert.Equal(TaskOutcome.AwaitingGate, task.Outcome);
        Assert.Contains("attempt 2. Step `check`", retry.Prompt);
        Assert.Contains("\n~~~\ncheck failed: test\n~~~\n", retry.Prompt);
        Assert.Contains("Check `test` exited with 1.", retry.Prompt);
    }

    [Fact]
    public async Task Each_step_gets_an_empty_scratch_directory_that_is_gone_afterwards()
    {
        using var repo = new SimulatedTestRepo();
        var seen = new List<Seen>();

        var task = await Simulated(repo, Watching(Script(Passing), seen)).StartAsync(Templates.Load("direct"), new TaskOptions());

        Assert.Equal(["implement", "review"], seen.Select(s => s.Request.StepId));
        Assert.Empty(seen[0].ScratchEntries);
        Assert.Equal([PromptBuilder.DiffFileName], seen[1].ScratchEntries);
        var expected = Path.Combine(repo.Root, "expected.diff");
        repo.WriteDiff("main", repo.Before(task.TaskBranch), expected);
        Assert.NotEmpty(seen[1].Diff!);
        Assert.Equal(File.ReadAllBytes(expected), seen[1].Diff);
        Assert.Contains($"`{Path.Combine(seen[1].Request.ScratchDirectory, PromptBuilder.DiffFileName)}`", seen[1].Request.Prompt);
        foreach (var request in seen.Select(s => s.Request))
        {
            var scratch = Path.GetFullPath(request.ScratchDirectory);
            Assert.False(scratch.StartsWith(Path.GetFullPath(repo.Root), StringComparison.OrdinalIgnoreCase));
            Assert.False(scratch.StartsWith(Path.GetFullPath(request.WorkingDirectory) + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase));
            Assert.False(Directory.Exists(scratch));
        }
    }

    // The simulation holds text, so bytes that are not text are git's own to keep: stays on real git.
    [Trait("Tier", "process")]
    [Fact]
    public async Task The_diff_file_keeps_bytes_that_are_not_valid_text()
    {
        using var repo = new TestRepo();
        var seen = new List<Seen>();
        var provider = new Spy(new FakeProvider(Script(Passing)), request =>
        {
            if (request.Kind == AgentStepKind.Author)
            {
                File.WriteAllBytes(Path.Combine(request.WorkingDirectory, "src", "latin.txt"), [0x63, 0x61, 0x66, 0xE9, 0x0D, 0x0A]);
            }
            else
            {
                seen.Add(new Seen(request, [], File.ReadAllBytes(Path.Combine(request.ScratchDirectory, PromptBuilder.DiffFileName))));
            }
        });

        var task = await TestEngine.Driver(repo.Root, provider, repo.Source).StartAsync(Templates.Load("direct"), new TaskOptions());

        var expected = Path.Combine(repo.Root, ".git", "expected.diff");
        repo.Git("diff", $"--output={expected}", "main", $"{task.TaskBranch}~1");
        Assert.Contains((byte)0xE9, seen.Single().Diff!);
        Assert.Equal(File.ReadAllBytes(expected), seen.Single().Diff);
    }

    [Theory]
    [InlineData(9, "123456789")]
    [InlineData(10, "1234567890")]
    [InlineData(13, "1234567890\n[3 more bytes removed]\n")]
    public void A_file_over_the_limit_is_cut_and_says_how_much_went(int length, string expected)
    {
        var path = Path.Combine(Path.GetTempPath(), "salon-tests", $"{Guid.NewGuid():N}.diff");
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        try
        {
            File.WriteAllText(path, "1234567890abc"[..length]);

            Driver.CutTo(path, 10);

            Assert.Equal(expected, File.ReadAllText(path));
        }
        finally
        {
            File.Delete(path);
        }
    }

    [Fact]
    public async Task The_scratch_directory_of_a_failed_step_is_removed_too()
    {
        using var repo = new SimulatedTestRepo();
        var seen = new List<Seen>();
        var script = Script(Passing with { Succeeded = false, ScratchFiles = new() { ["notes/a.txt"] = "x" } });

        var task = await Simulated(repo, Watching(script, seen)).StartAsync(Templates.Load("direct"), new TaskOptions());

        Assert.Equal(TaskOutcome.Escalated, task.Outcome);
        Assert.False(Directory.Exists(seen.Single().Request.ScratchDirectory));
    }

    [Fact]
    public async Task Files_written_to_scratch_break_no_scope_and_never_reach_the_branch()
    {
        using var repo = new SimulatedTestRepo();
        var script = Script(Passing with { ScratchFiles = new() { ["probe/notes.txt"] = "x" } });

        var task = await repo.DriverWithChecks(new FakeProvider(script)).StartAsync(Templates.Load("direct"), new TaskOptions());

        Assert.Equal(TaskOutcome.AwaitingGate, task.Outcome);
        Assert.Empty(repo.Events(task.TaskId).OfType<ScopeViolation>());
        Assert.DoesNotContain("notes.txt", string.Join('\n', repo.FilesOf(task.TaskBranch)));
    }

    [Fact]
    public async Task Context_files_are_read_from_the_task_branch_and_a_missing_one_is_skipped()
    {
        using var repo = new SimulatedTestRepo(DefaultConfig with { ContextFiles = ["CLAUDE.md", "docs/missing.md"] });
        repo.Write("CLAUDE.md", "committed rules\n");
        repo.Commit("instructions");
        repo.Write("CLAUDE.md", "uncommitted rules\n");
        var provider = new FakeProvider(Script(Passing));

        await repo.DriverWithChecks(provider).StartAsync(Templates.Load("direct"), new TaskOptions());

        Assert.All(provider.Requests, request =>
        {
            Assert.Contains("### CLAUDE.md\n\n~~~\ncommitted rules\n~~~\n", request.Prompt);
            Assert.DoesNotContain("uncommitted rules", request.Prompt);
            Assert.DoesNotContain("missing.md", request.Prompt);
        });
    }

    [Fact]
    public void A_configuration_naming_a_context_file_outside_the_repository_does_not_load()
    {
        using var repo = new SimulatedTestRepo();
        repo.Write(SalonConfig.RelativePath, """{ "contextFiles": ["../notes.md"] }""");

        var e = Assert.Throws<SalonSetupException>(() => ConfigLoader.Load(repo.Root));

        Assert.Equal(SetupError.ConfigInvalid, e.Error);
    }

    [Fact]
    public async Task The_light_workflow_confirms_with_the_authors_account_and_the_diff()
    {
        using var repo = new SimulatedTestRepo();
        var provider = new FakeProvider(Script(Passing with { Result = "changed one string; nothing else reads it" }));

        var task = await repo.DriverWithChecks(provider).StartAsync(Templates.Load("light"), new TaskOptions { Description = "Fix the typo." });

        var confirm = provider.Requests.Single(r => r.StepId == "confirm");
        Assert.Equal(TaskOutcome.AwaitingGate, task.Outcome);
        Assert.Empty(Validator.Validate(Templates.Load("light"), Policy.ProtectedPaths(Salon.Cli.ProviderRegistrations.Shipped.ForCore)));
        Assert.Equal("model-a", provider.Requests.Single(r => r.StepId == "implement").Model);
        Assert.Equal("model-b", confirm.Model);
        Assert.Contains("> Fix the typo.", confirm.Prompt);
        Assert.Contains($"`{Path.Combine(confirm.ScratchDirectory, PromptBuilder.DiffFileName)}`", confirm.Prompt);
        Assert.EndsWith("\n## Result of step `implement`\n\n~~~\nchanged one string; nothing else reads it\n~~~\n", confirm.Prompt);
    }

    [Fact]
    public async Task The_light_workflow_escalates_without_a_retry_when_confirmation_is_refused()
    {
        using var repo = new SimulatedTestRepo();
        var script = Script(Passing);
        script.Steps["confirm"] = [new FakeAttempt { Succeeded = false, Result = "- the change also alters the log format" }];
        var provider = new FakeProvider(script);

        var task = await repo.DriverWithChecks(provider).StartAsync(Templates.Load("light"), new TaskOptions());

        Assert.Equal(TaskOutcome.Escalated, task.Outcome);
        Assert.Equal(["implement", "confirm"], provider.Requests.Select(r => r.StepId));
        Assert.Empty(repo.Events(task.TaskId).OfType<LoopIteration>());
    }

    // An author with nothing to change still passes: the note or its new account may be the proof that was wanted.
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task A_retry_after_a_refused_confirmation_runs_the_author_and_what_follows_it(bool changes)
    {
        using var repo = new SimulatedTestRepo();
        repo.ConfigureUserName("test");
        var again = changes ? Writes("src/ok.txt", "pass again") : new FakeAttempt();
        var script = Script(Passing, again with { Result = "it is meant: the reader asks for it" });
        script.Steps["confirm"] = [new FakeAttempt { Succeeded = false, Result = "- the change also alters the log format" }, new FakeAttempt()];
        var provider = new FakeProvider(script);
        var driver = repo.DriverWithChecks(provider);
        var task = await driver.StartAsync(Templates.Load("light"), new TaskOptions());

        var retried = await driver.RetryAsync(task.TaskId, "keep the new log format");

        Assert.Equal(TaskOutcome.AwaitingGate, retried.Outcome);
        Assert.Equal(["implement", "check", "confirm"], repo.Events(task.TaskId).SkipWhile(e => e is not Retried).OfType<StepStarted>().Select(s => s.StepId));
        var author = provider.Requests.Single(r => r.StepId == "implement" && r.Attempt == 2).Prompt;
        Assert.Contains("- the change also alters the log format", author);
        Assert.Contains("keep the new log format", author);
        var confirm = provider.Requests.Single(r => r.StepId == "confirm" && r.Attempt == 2).Prompt;
        Assert.Contains("keep the new log format", confirm);
        Assert.Contains("it is meant: the reader asks for it", confirm);
    }

    // A symlink committed by object id is git's own: stays on real git.
    [Trait("Tier", "process")]
    [Fact]
    public async Task A_context_path_that_is_a_directory_or_a_link_is_skipped()
    {
        using var repo = new TestRepo(TestRepo.DefaultConfig with { ContextFiles = ["src", "src/", "LINK.md", "README.md"] });
        repo.Write("target.txt", "README.md");
        var blob = repo.Git("hash-object", "-w", "target.txt");
        repo.Git("update-index", "--add", "--cacheinfo", $"120000,{blob},LINK.md");
        repo.Git("commit", "--quiet", "--message", "a link");
        var provider = new FakeProvider(Script(Passing));

        await repo.Driver(provider).StartAsync(Templates.Load("direct"), new TaskOptions());

        var prompt = provider.Requests[0].Prompt;
        Assert.Contains("### README.md\n\n~~~\nreadme\n~~~\n", prompt);
        Assert.DoesNotContain("### src", prompt);
        Assert.DoesNotContain("### LINK.md", prompt);
    }

    private static void Junction(string link, string target)
    {
        using var process = System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo("cmd", ["/c", "mklink", "/J", link, target])
        {
            RedirectStandardOutput = true,
            UseShellExecute = false,
        })!;
        process.StandardOutput.ReadToEnd();
        process.WaitForExit();
        Assert.Equal(0, process.ExitCode);
    }

    // Real junctions in a real git worktree: stays on real git.
    [Trait("Tier", "process")]
    [Fact]
    public async Task A_directory_link_left_in_a_worktree_does_not_take_its_target_with_it()
    {
        if (!OperatingSystem.IsWindows())
        {
            return;
        }

        using var repo = new TestRepo();
        var outside = Path.Combine(Path.GetTempPath(), "salon-tests", Guid.NewGuid().ToString("N")[..12]);
        Directory.CreateDirectory(outside);
        File.WriteAllText(Path.Combine(outside, "kept.txt"), "x");
        var worktrees = new List<string>();
        var provider = new Spy(new FakeProvider(Script(Passing)), request =>
        {
            worktrees.Add(request.WorkingDirectory);
            Junction(Path.Combine(request.WorkingDirectory, "link"), outside);
        });

        try
        {
            var result = await TestEngine.Driver(repo.Root, provider, repo.Source).StartAsync(Templates.Load("direct"), new TaskOptions());

            Assert.NotEmpty(worktrees);
            Assert.All(worktrees, w => Assert.False(Directory.Exists(w)));
            Assert.Equal(1, repo.WorktreeCount());
            Assert.True(File.Exists(Path.Combine(outside, "kept.txt")));
            var finished = repo.Events(result.TaskId).OfType<StepFinished>().First(f => f.StepId == "implement");
            Assert.False(finished.Succeeded);
            Assert.Contains("'link/kept.txt' is reached through a link.", finished.Result, StringComparison.Ordinal);
        }
        finally
        {
            Directory.Delete(outside, recursive: true);
        }
    }

    // Makes real junctions with cmd: stays a process test.
    [Trait("Tier", "process")]
    [Fact]
    public void Deleting_a_scratch_directory_removes_read_only_entries_and_does_not_follow_a_link()
    {
        if (!OperatingSystem.IsWindows())
        {
            return;
        }

        var root = Path.Combine(Path.GetTempPath(), "salon-tests", Guid.NewGuid().ToString("N")[..12]);
        var scratch = Path.Combine(root, "scratch");
        var outside = Path.Combine(root, "outside");
        var kept = Path.Combine(outside, "kept.txt");
        Directory.CreateDirectory(Path.Combine(scratch, "locked"));
        Directory.CreateDirectory(outside);
        File.WriteAllText(kept, "x");
        File.SetAttributes(kept, FileAttributes.ReadOnly | FileAttributes.Hidden);
        File.WriteAllText(Path.Combine(scratch, "locked", "a.txt"), "x");
        File.SetAttributes(Path.Combine(scratch, "locked", "a.txt"), FileAttributes.ReadOnly);
        new DirectoryInfo(Path.Combine(scratch, "locked")).Attributes |= FileAttributes.ReadOnly;
        Junction(Path.Combine(scratch, "link"), outside);
        new DirectoryInfo(Path.Combine(scratch, "link")).Attributes |= FileAttributes.ReadOnly;

        try
        {
            Folders.DeleteDirectory(scratch);

            Assert.False(Directory.Exists(scratch));
            Assert.Equal(FileAttributes.ReadOnly | FileAttributes.Hidden, File.GetAttributes(kept) & (FileAttributes.ReadOnly | FileAttributes.Hidden));
        }
        finally
        {
            File.SetAttributes(kept, FileAttributes.Normal);
            Directory.Delete(root, recursive: true);
        }
    }

    [Fact]
    public async Task Every_request_carries_the_configured_timeout_and_compression_size()
    {
        using var repo = new SimulatedTestRepo(DefaultConfig with { StepTimeoutMinutes = 7, CompressAt = 120_000 });
        var provider = new FakeProvider(Script(Passing));

        await repo.DriverWithChecks(provider).StartAsync(Templates.Load("direct"), new TaskOptions());

        Assert.Equal(2, provider.Requests.Count);
        Assert.All(provider.Requests, request =>
        {
            Assert.Equal(TimeSpan.FromMinutes(7), request.Timeout);
            Assert.Equal(120_000, request.CompressAt);
        });
    }

    private sealed class OpenQueue : IResourceQueue
    {
        public ResourceBudget Budget { get; } = ResourceBudget.Of(1000, 4);

        public Task<IResourceClaim> ClaimAsync(ResourceRequest request, CancellationToken cancel = default, Action<QueuePlace>? queued = null) =>
            Task.FromResult<IResourceClaim>(new Granted());

        private sealed class Granted : IResourceClaim
        {
            public string Id => "granted";

            public void Attach(System.Diagnostics.Process command)
            {
            }

            public void Dispose()
            {
            }
        }
    }

    [Fact]
    public async Task A_step_that_has_not_waited_is_given_no_more_than_its_own_time_though_it_may_come_to_wait()
    {
        using var repo = new SimulatedTestRepo(DefaultConfig with { StepTimeoutMinutes = 7 });
        var provider = new FakeProvider(Script(Passing));
        var driver = repo.DriverWithChecks(provider);
        driver.Resources = new OpenQueue();

        await driver.StartAsync(Templates.Load("direct"), new TaskOptions());

        Assert.Contains(provider.Requests, r => r.Tools?.Names.Contains(ToolCommands.Test) == true);
        Assert.All(provider.Requests, request => Assert.Equal((TimeSpan.FromMinutes(7), TimeSpan.Zero), (request.Timeout, request.Waits!.Waited())));
    }

    [Fact]
    public async Task A_steps_request_says_how_long_its_calls_waited_in_the_queue()
    {
        var test = new ToolCommand { Command = "tool-test", Claims = ToolQueueTests.Small };
        using var repo = new SimulatedTestRepo(DefaultConfig with { Tools = new ToolsConfig { Test = test } });
        var provider = new FakeProvider(Script(Passing with { ToolCalls = [new FakeToolCall { Tool = ToolCommands.Test }] }));
        var time = new HandTime();
        var driver = repo.Driver(provider, time);
        driver.Commands = new SimulatedChecks(new TableCommandRunner().Answers("tool-test"));
        var queue = new ToolQueueTests.FakeQueue { HoldUntilReleased = true };
        await queue.Free.WaitAsync();
        driver.Resources = queue;

        var running = driver.StartAsync(Templates.Load("direct"), new TaskOptions());
        await time.ArmedAsync(ResourceQueue.CallWait, orEnded: running);
        time.Advance(TimeSpan.FromMinutes(1));
        // The task's check claims of the same queue after the step, and is not held.
        queue.HoldUntilReleased = false;
        queue.Free.Release();
        await running;
        var waits = provider.Requests.Single(r => r.StepId == "implement").Waits!;
        Assert.Equal(TimeSpan.FromMinutes(1), waits.Waited());
    }

    [Fact]
    public async Task With_a_queue_the_harness_waits_on_a_call_for_the_tools_time_and_the_calls_wait()
    {
        using var repo = new SimulatedTestRepo(DefaultConfig with { ToolTimeoutMinutes = 4 });
        var withQueue = new FakeProvider(Script(Passing));
        var driver = repo.DriverWithChecks(withQueue);
        driver.Resources = new OpenQueue();
        await driver.StartAsync(Templates.Load("direct"), new TaskOptions());

        using var other = new SimulatedTestRepo(DefaultConfig with { ToolTimeoutMinutes = 4 });
        var withoutQueue = new FakeProvider(Script(Passing));
        await other.DriverWithChecks(withoutQueue).StartAsync(Templates.Load("direct"), new TaskOptions());

        Assert.All(withQueue.Requests, request => Assert.Equal(TimeSpan.FromMinutes(4) + ResourceQueue.CallWait, request.ToolTimeout));
        Assert.All(withoutQueue.Requests, request => Assert.Equal(TimeSpan.FromMinutes(4), request.ToolTimeout));
    }

    [Fact]
    public async Task The_harness_waits_on_a_call_for_a_checks_turn_too_only_where_run_check_may_take_one()
    {
        const string document = "docs/salon/plans/TST-PL-1-a-plan.md";
        using var repo = new SimulatedTestRepo(DefaultConfig with
        {
            ToolTimeoutMinutes = 4,
            Checks = new Dictionary<string, string>(DefaultConfig.Checks) { ["web"] = "echo web" },
            Alone = new HashSet<string> { "web" },
        });
        repo.ConfigureUserName("test");
        repo.Write(document, "# A plan\n\n- [ ] [[a]] One.\n- [ ] [[b]] {after a; gate} Land.\n");
        repo.CommitPath(document, "A plan");
        PlanApprovals.Approve(repo.Root, repo.Source, new Address("TST", "PL", 1), 1000, ["src/**", "tests/**"], TimeProvider.System);
        var provider = new FakeProvider(Script(Passing));
        var checks = new SimulatedChecks();
        checks.Table.Answers("echo web");
        var driver = repo.DriverWithChecks(provider, checks);
        driver.Resources = new OpenQueue();

        await driver.StartAsync(Templates.Load("reviewed"), new TaskOptions { Steps = ["TST-PL-1a"] });

        var author = provider.Requests.First(r => r.Kind == AgentStepKind.Author);
        var reviewer = provider.Requests.First(r => r.Kind == AgentStepKind.Verify);
        Assert.Equal(TimeSpan.FromMinutes(4) + ResourceQueue.CallWait + ResourceQueue.CallWait, author.ToolTimeout);
        Assert.Equal(TimeSpan.FromMinutes(4) + ResourceQueue.CallWait, reviewer.ToolTimeout);
    }

    [Fact]
    public async Task Without_configuration_the_timeout_is_thirty_minutes_and_compression_is_the_providers_choice()
    {
        using var repo = new SimulatedTestRepo();
        var provider = new FakeProvider(Script(Passing));

        await repo.DriverWithChecks(provider).StartAsync(Templates.Load("direct"), new TaskOptions());

        Assert.All(provider.Requests, request =>
        {
            Assert.Equal(TimeSpan.FromMinutes(30), request.Timeout);
            Assert.Null(request.CompressAt);
        });
    }

    /// <summary>
    /// A provider that yields a compression and at once calls a tool, as the fake's own loop cannot: the fake yields its
    /// compressions after its calls. The call is made from the enumerator, so the Driver's loop has not yet resumed it.
    /// </summary>
    private sealed class CompressesThenCalls(FakeProvider inner) : IAgentProvider
    {
        public string Name => "compresses-then-calls";

        public ProviderCapabilities Capabilities => inner.Capabilities;

        public async IAsyncEnumerable<AgentEvent> RunStepAsync(
            StepRequest request,
            [System.Runtime.CompilerServices.EnumeratorCancellation] CancellationToken cancellationToken)
        {
            if (request.StepId == "implement" && request.Tools is not null)
            {
                yield return new AgentSessionCompressed(CompressionTrigger.Auto, TokensBefore: 150_000);
                await request.Tools.CallAsync(DeleteFiles.Tool, ["src/existing.txt"], cancellationToken);
            }

            await foreach (var e in inner.RunStepAsync(request, cancellationToken))
            {
                yield return e;
            }
        }
    }

    [Fact]
    public async Task A_compression_a_provider_yields_is_recorded_before_the_call_it_makes_at_once_after()
    {
        using var repo = new SimulatedTestRepo();
        var provider = new CompressesThenCalls(new FakeProvider(Script(Passing)));

        var task = await Simulated(repo, provider).StartAsync(Templates.Load("direct"), new TaskOptions());

        var events = repo.Events(task.TaskId).ToList();
        var compressed = events.FindIndex(e => e is SessionCompressed);
        var called = events.FindIndex(e => e is ToolCallStarted { Tool: DeleteFiles.Tool });
        Assert.True(compressed >= 0 && called >= 0, "both were recorded");
        Assert.True(compressed < called, "the compression is recorded before the call");
    }

    [Fact]
    public async Task A_compressed_session_is_recorded_and_counted_in_the_summary()
    {
        using var repo = new SimulatedTestRepo();
        var provider = new FakeProvider(Script(Passing with { Compressions = 2 }));

        var task = await repo.DriverWithChecks(provider).StartAsync(Templates.Load("direct"), new TaskOptions());

        var recorded = repo.Events(task.TaskId).OfType<SessionCompressed>().ToList();
        Assert.Equal(2, recorded.Count);
        Assert.All(recorded, c => Assert.Equal(("implement", 1, "auto", 150_000L), (c.StepId, c.Attempt, c.Trigger, c.TokensBefore)));
        Assert.Contains(
            "## Session compressions\n\n- implement attempt 1: 2\n",
            repo.Show(task.TaskBranch, Driver.RecordPath(task.TaskId, "summary.md")).ReplaceLineEndings("\n"));
    }
}
