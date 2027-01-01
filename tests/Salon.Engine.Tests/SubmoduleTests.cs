using Microsoft.Extensions.DependencyInjection;
using Salon.Cli;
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
    private readonly TempFolder _data = new();
    private SalonConfig _config = DefaultConfig;
    private readonly string _library = Path.Combine(Path.GetTempPath(), "salon-tests", "lib-" + Guid.NewGuid().ToString("N")[..10]);

    public SubmoduleTests()
    {
        GitTemplate.Initialised.CopyTo(_library);
        File.WriteAllText(Path.Combine(_library, "ok.txt"), "pass\n");
        // What a library that a setting names must hold.
        Directory.CreateDirectory(Path.GetDirectoryName(Path.Combine(_library, SalonConfig.RelativePath))!);
        File.WriteAllText(Path.Combine(_library, SalonConfig.RelativePath), "{}\n");
        GitTemplate.Run(_library, "add", "--all");
        GitTemplate.Run(_library, "commit", "--quiet", "--message", "library");
    }

    public void Dispose()
    {
        _repo.Dispose();
        _data.Dispose();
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

    /// <summary>A build that reads a file of <c>Modules/X</c>, and the submodule it reads.</summary>
    private void BuildAgainstTheLibrary(string file = "ok.txt", string word = "pass")
    {
        var reads = OperatingSystem.IsWindows() ? $"findstr /c:{word} Modules\\X\\{file}" : $"grep -q {word} Modules/X/{file}";
        _config = DefaultConfig with { Checks = new Dictionary<string, string> { ["build"] = reads, ["test"] = DefaultConfig.Checks["test"] } };
        _repo.WriteConfig(_config);
        _repo.Commit("build against the library");
        AddSubmodules("Modules/X");
    }

    [Fact]
    public async Task A_check_reads_a_file_of_a_submodule()
    {
        BuildAgainstTheLibrary();

        var result = await _repo.Driver(new FakeProvider(Script(Passing))).StartAsync(Direct, new TaskOptions());

        Assert.Equal(TaskOutcome.AwaitingGate, result.Outcome);
        Assert.All(_repo.Events(result.TaskId).OfType<CheckResult>(), check => Assert.Equal(0, check.ExitCode));
    }

    private static readonly Address One = new("TST", "PL", 1);

    /// <summary>An approved plan in a repository whose build reads the library.</summary>
    private PlanLog ApprovedPlan(params string[] also)
    {
        _repo.Write("docs/salon/plans/TST-PL-1-a-plan.md", "# A plan\n\n- [ ] [[a]] One.\n- [ ] [[b]] {after a; gate} Land.\n");
        _repo.Commit("A plan");
        BuildAgainstTheLibrary();
        PlanApprovals.Approve(_repo.Root, _repo.Source, One, 100_000, ["src/**", .. also], TimeProvider.System);
        return new PlanLog(_repo.Root, One);
    }

    [Fact]
    public async Task A_check_of_a_plans_branch_after_a_task_reads_a_file_of_a_submodule()
    {
        var log = ApprovedPlan();

        await _repo.Driver(new FakeProvider(Script(Passing))).StartAsync(Direct, new TaskOptions { TaskId = "t", Steps = ["TST-PL-1a"] });

        var made = Assert.Single(log.Read().OfType<BranchChecked>());
        Assert.Equal("t", made.TaskId);
        Assert.Contains("build", made.Passed);
    }

    [Fact]
    public async Task A_check_of_a_plans_branch_that_took_main_in_reads_a_file_of_a_submodule()
    {
        var log = ApprovedPlan();
        _repo.Write("src/other.txt", "other\n");
        _repo.Commit("work on main");
        var branches = TestEngine.Branches(_repo.Source.Open(_repo.Root, new Signature("a", "a@example.com")), _repo.Source);
        branches.TakeIn(log);
        var taken = log.State().Owed;

        await branches.CheckAsync(log);

        var made = Assert.Single(log.Read().OfType<BranchChecked>());
        Assert.Equal(taken, made.Commit);
        Assert.Contains("build", made.Passed);
    }

    [Fact]
    public async Task A_check_run_on_the_base_reads_a_file_of_a_submodule()
    {
        // The check fails where the library or what the task writes is not as expected, and names the same test for both.
        var tests = OperatingSystem.IsWindows()
            ? "findstr /c:pass Modules\\X\\ok.txt && findstr /c:existing src\\existing.txt || (type report.txt && exit /b 1)"
            : "grep -q pass Modules/X/ok.txt && grep -q existing src/existing.txt || { cat report.txt; exit 1; }";
        _repo.Write("report.txt", """
              Failed A.FooTests.One [3 ms]
              Error Message:
               no

            Failed!  - Failed: 1, Passed: 3, Skipped: 0, Total: 4, Duration: 1 s - A.Tests.dll (net10.0)
            """);
        _repo.WriteConfig(DefaultConfig with
        {
            Checks = new Dictionary<string, string> { ["build"] = DefaultConfig.Checks["build"], ["test"] = tests },
            CheckReaders = new Dictionary<string, string?> { ["test"] = DotnetTestReader.ReaderName },
        });
        _repo.Commit("test against the library");
        AddSubmodules("Modules/X");
        var provider = new FakeProvider(Script(Writes("src/existing.txt", "broken"), Writes("src/existing.txt", "existing")));

        // Its failed check sends the work back, which direct's does not.
        var result = await _repo.Driver(provider).StartAsync(Templates.Load("reviewed"), new TaskOptions { TaskId = "t" });

        // Named, so that the base was run at all; and not the base's, so the work went back instead of escalating.
        var failure = _repo.Events(result.TaskId).OfType<StepFinished>().First(step => !step.Succeeded).Result;
        Assert.Contains("A.FooTests.One", failure);
        Assert.DoesNotContain("base", failure);
        Assert.Single(_repo.Events(result.TaskId).OfType<LoopIteration>());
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
        Assert.All(refused, call => Assert.Contains($"Change the library in the library's own repository, then move the pointer here with {MoveSubmodule.Tool}.", call.Reason));
        Assert.Equal("pass", _repo.Show(result.TaskBranch, "src/copied.txt"));
        Assert.Contains($"`{MoveSubmodule.Tool}`", provider.Prompts["implement"]);
        // A reviewer is told of the submodules and has no tool to move a pointer with.
        Assert.Contains("A library is changed in the library's own repository.", provider.Prompts["review"]);
        Assert.DoesNotContain(MoveSubmodule.Tool, provider.Prompts["review"]);
        var prompt = provider.Prompts["implement"].ReplaceLineEndings("\n").Split('\n');
        var readOnly = Assert.Single(prompt, line => line.StartsWith("- Read-only submodules:", StringComparison.Ordinal));
        Assert.Contains("Modules/X", readOnly);
        Assert.Contains("Modules/Y", readOnly);
        var empty = Assert.Single(prompt, line => line.StartsWith("- Empty submodules", StringComparison.Ordinal));
        Assert.Contains("Modules/Y", empty);
        Assert.DoesNotContain("Modules/X", empty);
    }

    /// <summary>A commit of the library with <c>new.txt</c> in place of <c>ok.txt</c>, fetched into the main checkout's <c>Modules/X</c>.</summary>
    private string NewerLibrary()
    {
        File.Delete(Path.Combine(_library, "ok.txt"));
        File.WriteAllText(Path.Combine(_library, "new.txt"), "moved\n");
        GitTemplate.Run(_library, "add", "--all");
        GitTemplate.Run(_library, "commit", "--quiet", "--message", "newer library");
        GitTemplate.Run(Path.Combine(_repo.Root, "Modules", "X"), "fetch", "--quiet");
        return GitTemplate.Run(_library, "rev-parse", "HEAD").Trim();
    }

    private string Pointer(string commit) => _repo.Git("rev-parse", $"{commit}:Modules/X").Trim();

    /// <summary><c>direct</c>, or <paramref name="of"/>, with its author given <paramref name="pattern"/> to write as well.</summary>
    private static Workflow Writing(string pattern, Workflow? of = null) => (of ?? Direct) with
    {
        Steps = [.. (of ?? Direct).Steps.Select(step => step.Id == "implement" ? step with { WriteScope = [.. step.WriteScope, pattern] } : step)],
    };

    [Fact]
    public async Task A_moved_pointer_is_read_built_and_landed_with_the_newer_library()
    {
        // The command also writes into the submodule's folder, which must not count as a change of the pointer by a command.
        var builds = OperatingSystem.IsWindows()
            ? "findstr /c:moved Modules\\X\\new.txt && echo built> Modules\\X\\built.txt"
            : "grep -q moved Modules/X/new.txt && echo built > Modules/X/built.txt";
        _repo.WriteConfig(DefaultConfig with { Checks = new Dictionary<string, string> { ["build"] = builds, ["test"] = DefaultConfig.Checks["test"] } });
        _repo.Commit("build against the newer library");
        AddSubmodules("Modules/X");
        var older = Pointer("HEAD");
        var newer = NewerLibrary();
        var provider = new Hands(
        [
            new() { Tool = MoveSubmodule.Tool, Select = ["Modules/X", "no-such-commit"] },
            new() { Tool = MoveSubmodule.Tool, Select = [@"modules\x\", newer] },
            new() { Tool = ToolCommands.ReadFile, Select = ["Modules/X/new.txt", "1"] },
            new() { Tool = ToolCommands.ListFiles, Select = ["Modules/X/"] },
            new() { Tool = ToolCommands.Build, Select = [] },
        ]);
        var driver = TestEngine.Driver(_repo.Root, provider, _repo.Source);

        var result = await driver.StartAsync(Writing("Modules/X"), new TaskOptions());

        Assert.Equal(TaskOutcome.AwaitingGate, result.Outcome);
        Assert.Contains("has no commit 'no-such-commit'", provider.Answers[0]);
        Assert.Contains($"forward, from {older} to {newer}.", provider.Answers[1]);
        Assert.Contains("- newer library", provider.Answers[1]);
        Assert.Contains("moved", provider.Answers[2]);
        Assert.Contains("Modules/X/new.txt", provider.Answers[3]);
        Assert.DoesNotContain("Modules/X/ok.txt", provider.Answers[3]);
        var events = _repo.Events(result.TaskId);
        // Only the first move: the build after the second one was carried out.
        Assert.Single(events.OfType<ToolCallRefused>());
        Assert.Contains("- newer library", Assert.Single(events.OfType<ToolCallFinished>(), call => call.Output.StartsWith("Moved", StringComparison.Ordinal)).Output);
        Assert.All(events.OfType<ToolCallFinished>(), call => Assert.Equal(0, call.ExitCode));
        Assert.All(events.OfType<CheckResult>(), check => Assert.Equal(0, check.ExitCode));
        Assert.Equal(newer, Pointer(result.TaskBranch));

        var landed = await driver.DecideAsync(result.TaskId, approve: true);

        Assert.Equal(TaskOutcome.Approved, landed.Outcome);
        Assert.Equal(newer, Pointer("HEAD"));
    }

    [Fact]
    public async Task A_move_to_the_commit_the_pointer_names_says_that_nothing_was_moved()
    {
        AddSubmodules("Modules/X");
        var older = Pointer("HEAD");
        // Not fetched since the submodule was added, so the remote's branch still names the pointer's own commit.
        var provider = new Hands([new() { Tool = MoveSubmodule.Tool, Select = [@"modules\x\", "origin/HEAD"] }]);

        var result = await TestEngine.Driver(_repo.Root, provider, _repo.Source).StartAsync(Writing("Modules/X"), new TaskOptions());

        Assert.Equal(TaskOutcome.AwaitingGate, result.Outcome);
        var events = _repo.Events(result.TaskId);
        var logged = Assert.Single(events.OfType<ToolCallFinished>(), call => call.Output.Contains("Modules/X", StringComparison.Ordinal));
        Assert.Equal(0, logged.ExitCode);
        Assert.Empty(events.OfType<ToolCallRefused>());
        Assert.All([provider.Answers[0], logged.Output], said =>
        {
            Assert.Contains($"'Modules/X' is already at commit {older}.", said);
            Assert.Contains("Nothing was moved.", said);
            Assert.Contains("'git -C Modules/X fetch' in the main checkout", said);
            Assert.DoesNotContain("Moved the pointer", said);
        });
        Assert.Equal(older, Pointer(result.TaskBranch));
    }

    [Fact]
    public async Task A_pointer_outside_the_write_scope_is_not_moved()
    {
        AddSubmodules("Modules/X");
        var older = Pointer("HEAD");
        var provider = new Hands([new() { Tool = MoveSubmodule.Tool, Select = ["Modules/X", NewerLibrary()] }]);

        // What may be written under the folder says nothing of the pointer itself.
        var result = await TestEngine.Driver(_repo.Root, provider, _repo.Source).StartAsync(Writing("Modules/X/**"), new TaskOptions());

        Assert.Equal(TaskOutcome.AwaitingGate, result.Outcome);
        Assert.Contains("outside where this step may write", Assert.Single(_repo.Events(result.TaskId).OfType<ToolCallRefused>()).Reason);
        Assert.Equal(older, Pointer(result.TaskBranch));
    }

    [Fact]
    public async Task The_desk_is_told_of_each_submodule()
    {
        AddSubmodules("Modules/X", "Modules/Y");
        var data = Path.Combine(Path.GetTempPath(), "salon-tests", "desk-" + Guid.NewGuid().ToString("N")[..12]);
        try
        {
            var room = TestEngine.DeskRoom(data, "atlas", _repo.Root, ["direct"], "model-a", sourceControl: _repo.Source);

            var result = await room.Tools(TestEngine.Conversations()).CallAsync(Desk.RepositoryState, [], CancellationToken.None);

            Assert.Contains("\n- Modules/X\n- Modules/Y\n", result.Text);
            Assert.Contains("A change to a library is a task in the library's repository.", result.Text);
        }
        finally
        {
            if (Directory.Exists(data))
            {
                Directory.Delete(data, recursive: true);
            }
        }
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

    /// <summary>A new commit of the library on <paramref name="branch"/> of it, from <paramref name="from"/>, fetched nowhere.</summary>
    private string Commit(string branch, string from)
    {
        GitTemplate.Run(_library, "checkout", "--quiet", "-B", branch, from);
        File.WriteAllText(Path.Combine(_library, $"{branch}.txt"), $"{branch}\n");
        GitTemplate.Run(_library, "add", "--all");
        GitTemplate.Run(_library, "commit", "--quiet", "--message", branch);
        return GitTemplate.Run(_library, "rev-parse", "HEAD").Trim();
    }

    private void Fetch() => GitTemplate.Run(Path.Combine(_repo.Root, "Modules", "X"), "fetch", "--quiet");

    /// <summary>Two commits of the library, neither of which holds the other, both fetched into the main checkout's <c>Modules/X</c>.</summary>
    private (string One, string Other) Diverged()
    {
        var start = Pointer("HEAD");
        var (one, other) = (Commit("one", start), Commit("other", start));
        Fetch();
        return (one, other);
    }

    /// <summary>The checked-out branch gains a commit with the pointer at <paramref name="to"/>, or with a file where the submodule was.</summary>
    private void Commit(string? to)
    {
        if (to is null)
        {
            _repo.Git("rm", "--quiet", "--cached", "Modules/X");
            var file = _repo.Git("hash-object", "-w", ".gitmodules").Trim();
            _repo.Git("update-index", "--add", "--cacheinfo", $"100644,{file},Modules/X/file.txt");
        }
        else
        {
            _repo.Git("update-index", "--cacheinfo", $"160000,{to},Modules/X");
        }

        _repo.Git("commit", "--quiet", "--message", "moved by another");
    }

    [Fact]
    public void Git_calls_two_moves_along_one_line_a_conflict_where_the_submodule_cannot_show_both()
    {
        AddSubmodules("Modules/X");
        var near = Commit("near", Pointer("HEAD"));
        Fetch();
        var far = Commit("far", near);
        var main = _repo.Git("branch", "--show-current").Trim();
        string Moved(string to)
        {
            _repo.Git("checkout", "--quiet", "-b", to, main);
            Commit(to);
            return _repo.Git("rev-parse", "HEAD").Trim();
        }

        var (ours, theirs) = (Moved(near), Moved(far));
        var repository = _repo.Source.Open(_repo.Root, new Signature("a", "a@example.com"));

        // The submodule lacks the further commit, then holds it, then is deinitialised, then was never initialised.
        Assert.Equal(["Modules/X"], repository.Conflicts(ours, theirs));
        Fetch();
        Assert.Empty(repository.Conflicts(ours, theirs)!);
        _repo.Git("submodule", "deinit", "--force", "--quiet", "Modules/X");
        Assert.Empty(repository.Conflicts(ours, theirs)!);
        GitTemplate.Remove(Path.Combine(_repo.Root, ".git", "modules"));
        Assert.Equal(["Modules/X"], repository.Conflicts(ours, theirs));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void A_plans_pointer_conflict_is_recorded_with_its_commits_and_is_not_mended_by_hand(bool filesInstead)
    {
        var plan = new Address("TST", "PL", 1);
        const string document = "docs/salon/plans/TST-PL-1-a-plan.md";
        _repo.Write(document, "# A plan\n\n- [ ] [[a]] One.\n- [ ] [[b]] {gate} Land.\n");
        _repo.Commit("A plan");
        AddSubmodules("Modules/X");
        var (one, other) = Diverged();
        PlanApprovals.Approve(_repo.Root, _repo.Source, plan, 100_000, ["Modules/**"], TimeProvider.System);
        var log = new PlanLog(_repo.Root, plan);
        var branch = log.State().Branch!;
        var main = _repo.Git("branch", "--show-current").Trim();
        _repo.Git("checkout", "--quiet", branch);
        Commit(one);
        _repo.Git("checkout", "--quiet", main);
        var theirs = filesInstead ? null : other;
        Commit(theirs);
        var repository = _repo.Source.Open(_repo.Root, new Signature("a", "a@example.com"));

        TestEngine.Branches(repository, _repo.Source).TakeIn(log);

        var conflict = log.State().Conflict!;
        Assert.Equal(["Modules/X"], conflict.Paths);
        Assert.Equal([new PointerConflict("Modules/X", one, theirs)], conflict.Pointers);
        var told = PointerConflict.ToldOfPlan(conflict.Pointers, branch, main);
        Assert.All(["`Modules/X`", $"commit {one} on {branch}", theirs is null ? $"no pointer on {main}" : $"commit {theirs} on {main}",
            $"of {main} into {branch}, in one merge commit, and not of {branch} into {main}"], part => Assert.Contains(part, told));
        Assert.Equal(told, Assert.Throws<SalonSetupException>(() => PlanTasks.ForMend(repository, plan.ToString())).Message);

        // A record without its pointers, as an older log holds it: the branches as they now stand still do.
        log.Append(TimeProvider.System, _ => new BranchConflicted { Tip = conflict.Tip, From = conflict.From, Paths = conflict.Paths });
        Assert.Equal(told, Assert.Throws<SalonSetupException>(() => PlanTasks.ForMend(repository, plan.ToString())).Message);
    }

    [Fact]
    public async Task A_task_that_moves_a_pointer_moved_elsewhere_escalates_to_be_merged_by_hand()
    {
        AddSubmodules("Modules/X");
        var (one, other) = Diverged();
        var main = _repo.Git("branch", "--show-current").Trim();
        var provider = new Hands([new() { Tool = MoveSubmodule.Tool, Select = ["Modules/X", one] }]);
        var driver = TestEngine.Driver(_repo.Root, provider, _repo.Source);
        var started = await driver.StartAsync(Writing("Modules/X"), new TaskOptions { TaskId = "t" });
        Commit(other);
        var there = _repo.Git("rev-parse", "HEAD").Trim();

        var result = await driver.DecideAsync(started.TaskId, approve: true);

        Assert.Equal(TaskOutcome.Escalated, result.Outcome);
        Assert.Equal(there, _repo.Git("rev-parse", "HEAD").Trim());
        Assert.Equal(one, Pointer(result.TaskBranch));
        var events = _repo.Events("t");
        Assert.Empty(events.OfType<ConflictBegun>());
        var reason = events.OfType<Escalated>().Last().Reason;
        Assert.Contains(PointerConflict.Told([new("Modules/X", one, other)], result.TaskBranch, main), reason);
        var address = TaskState.Fold(events).Address ?? "t";
        Assert.Contains($"merge {main} into {result.TaskBranch} in one merge commit, record that with 'salon update {address}', then retry the task.", reason);
    }

    /// <summary>
    /// Lists both repositories on this machine and opts <c>Modules/X</c> in. The source control gives the listed
    /// library to what it opens.
    /// </summary>
    private (LibrarySourceControl Source, string Consumer) Share()
    {
        var list = new RepositoryList(_data.Path, _repo.Source);
        var consumer = list.Add(_repo.Root).Key;
        OptIn(list.Add(_library).Key);
        return (new LibrarySourceControl(_repo.Source, _data.Path), consumer);
    }

    /// <summary>The configuration that <see cref="OptIn"/> wrote.</summary>
    private SalonConfig _optedIn = DefaultConfig;

    private void OptIn(string library)
    {
        _optedIn = _config with
        {
            SharedSubmodules = new Dictionary<string, SharedSubmoduleConfig> { ["Modules/X"] = new() { Repository = library } },
        };
        _repo.WriteConfig(_optedIn);
        _repo.Commit("Share the library");
    }

    private Driver Sharing(ISourceControl source, IAgentProvider provider)
    {
        var driver = TestEngine.Driver(_repo.Root, provider, source);
        driver.DataFolder = _data.Path;
        return driver;
    }

    private string Checkout() => _repo.Git("branch", "--show-current").Trim();

    private string SubmoduleHead() => GitTemplate.Run(Path.Combine(_repo.Root, "Modules", "X"), "rev-parse", "HEAD").Trim();

    /// <summary>The library's branches that are kept for a consumer, each with its commit.</summary>
    private string[] ConsumerBranches() => GitTemplate.Run(_library, "for-each-ref", "--format=%(refname:short) %(objectname)", "refs/heads/consumer")
        .Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

    [Fact]
    public async Task A_pointer_moves_to_a_commit_the_listed_library_alone_holds_and_is_built_and_merged()
    {
        BuildAgainstTheLibrary("newer.txt", "newer");
        var (source, consumer) = Share();
        var main = Checkout();
        var older = Pointer("HEAD");
        // Held by the branch checked out in the library, and fetched nowhere.
        var newer = Commit("newer", older);
        var provider = new Hands(
        [
            new() { Tool = MoveSubmodule.Tool, Select = ["Modules/X", older] },
            new() { Tool = MoveSubmodule.Tool, Select = ["Modules/X", newer] },
        ]);
        var driver = Sharing(source, provider);

        var result = await driver.StartAsync(Writing("Modules/X"), new TaskOptions { TaskId = "t" });

        Assert.Equal(TaskOutcome.AwaitingGate, result.Outcome);
        Assert.Equal([$"consumer/{consumer}/{main} {older}"], ConsumerBranches());
        Assert.Contains("come from the listed library", provider.Answers[0]);
        Assert.DoesNotContain("in the main checkout", provider.Answers[0]);
        Assert.Contains($"forward, from {older} to {newer}.", provider.Answers[1]);
        var told = Assert.Single(provider.Prompts["implement"].ReplaceLineEndings("\n").Split('\n'),
            line => line.StartsWith("- Submodules whose commits come from the listed library", StringComparison.Ordinal));
        Assert.Contains("Modules/X", told);
        Assert.All(_repo.Events("t").OfType<CheckResult>(), check => Assert.Equal(0, check.ExitCode));

        var merged = await driver.DecideAsync(result.TaskId, approve: true);

        Assert.Equal(TaskOutcome.Approved, merged.Outcome);
        Assert.Empty(merged.LibraryBranchesLeft);
        Assert.Equal(newer, Pointer("HEAD"));
        Assert.Equal(newer, SubmoduleHead());
        Assert.Equal([$"consumer/{consumer}/{main} {newer}"], ConsumerBranches());
    }

    [Fact]
    public async Task A_merge_stays_merged_where_the_library_branch_is_checked_out_in_the_library()
    {
        AddSubmodules("Modules/X");
        var (source, consumer) = Share();
        var main = Checkout();
        var older = Pointer("HEAD");
        var newer = Commit("newer", older);
        var driver = Sharing(source, new Hands([new() { Tool = MoveSubmodule.Tool, Select = ["Modules/X", newer] }]));
        await driver.StartAsync(Writing("Modules/X"), new TaskOptions { TaskId = "t" });
        GitTemplate.Run(_library, "checkout", "--quiet", $"consumer/{consumer}/{main}");

        var result = await driver.DecideAsync("t", approve: true);

        Assert.Equal(TaskOutcome.Approved, result.Outcome);
        Assert.Equal(newer, Pointer("HEAD"));
        var events = _repo.Events("t");
        Assert.Single(events.OfType<Merged>());
        Assert.Empty(events.OfType<MergeHeld>());
        var left = Assert.Single(events.OfType<LibraryBranchLeft>());
        Assert.Equal(("Modules/X", main), (left.Path, left.Branch));
        Assert.Equal([left.Reason], result.LibraryBranchesLeft);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task A_landed_plan_moves_the_main_checkouts_submodule_and_answers_why_a_library_branch_was_not_set(bool checkedOut)
    {
        var (log, source, consumer, newer) = await ShownPlan();
        var main = Checkout();
        // A task of a plan sets none, at its start or at its merge into the plan's branch.
        Assert.Empty(ConsumerBranches());
        var older = GitTemplate.Run(_library, "rev-parse", $"{newer}~1").Trim();
        if (checkedOut)
        {
            GitTemplate.Run(_library, "checkout", "--quiet", "-b", $"consumer/{consumer}/{main}", older);
        }

        var repository = source.Open(_repo.Root, new Signature("a", "a@example.com"));
        var landed = PlanLandings.Approve(repository, One, TimeProvider.System, source);

        Assert.Null(landed.Held);
        Assert.Equal(newer, Pointer("HEAD"));
        Assert.Equal(newer, SubmoduleHead());
        Assert.Single(log.Read().OfType<LandingMerged>());
        var left = log.Read().OfType<LandingLibraryLeft>().ToList();
        Assert.Equal(checkedOut ? 1 : 0, left.Count);
        Assert.Equal(left.Select(e => e.Reason), landed.LibraryBranchesLeft);
        // A branch checked out in the library stays where it was made.
        Assert.Equal([$"consumer/{consumer}/{main} {(checkedOut ? older : newer)}"], ConsumerBranches());
    }

    [Fact]
    public async Task A_landing_cut_off_before_its_library_branch_was_set_is_repaired_by_the_next_run()
    {
        var (log, source, consumer, newer) = await ShownPlan();
        var main = Checkout();
        var shown = log.State().Landing!;
        var repository = source.Open(_repo.Root, new Signature("a", "a@example.com"));
        // Approved and merged, and cut off before it was recorded.
        log.Append(TimeProvider.System, _ => new LandingApproved { Gate = "b", Commit = shown.Commit });
        using var temp = new TempFolder();
        var copy = repository.AddWorkingCopy(Path.Combine(temp.Path, "copy"), shown.Commit);
        const string document = "docs/salon/plans/TST-PL-1-a-plan.md";
        File.WriteAllText(Path.Combine(copy.Folder, document), Plans.Tick(One, File.ReadAllText(Path.Combine(copy.Folder, document)), ["b"]));
        var ticked = repository.CommitFile(copy, document, TestMessages.Said("tick"));
        repository.RemoveWorkingCopy(copy.Folder);
        Assert.Null(repository.Merge(ticked, TestMessages.Said("land")));
        var scheduler = TestEngine.PlanScheduler(_repo.Root, source);

        // The first pass brings the plan's branch up to the merge, and the second records the landing.
        scheduler.Next(DateTimeOffset.UtcNow);
        scheduler.Next(DateTimeOffset.UtcNow);

        Assert.Single(log.Read().OfType<LandingMerged>());
        Assert.Equal([$"consumer/{consumer}/{main} {newer}"], ConsumerBranches());

        // Cut off after it was recorded: what the next task of no plan starts from is set.
        GitTemplate.Run(_library, "branch", "--quiet", "-D", $"consumer/{consumer}/{main}");

        await Sharing(source, new FakeProvider(Script(Passing))).StartAsync(Direct, new TaskOptions { TaskId = "next" });

        Assert.Equal([$"consumer/{consumer}/{main} {newer}"], ConsumerBranches());
        Assert.Empty(_repo.Events("next").OfType<LibraryBranchLeft>());
    }

    [Fact]
    public void A_setting_changed_or_broken_after_opening_is_seen_and_fails_no_merge()
    {
        AddSubmodules("Modules/X");
        var list = new RepositoryList(_data.Path, _repo.Source);
        var consumer = list.Add(_repo.Root).Key;
        var library = list.Add(_library).Key;
        var main = Checkout();
        var older = Pointer("HEAD");
        var newer = Commit("newer", older);
        var repository = new LibrarySourceControl(_repo.Source, _data.Path).Open(_repo.Root, new Signature("a", "a@example.com"));
        Assert.Empty(repository.SetLibraryBranches(main));
        Assert.Empty(ConsumerBranches());

        OptIn(library);

        Assert.Empty(repository.SetLibraryBranches(main));
        Assert.Equal([$"consumer/{consumer}/{main} {older}"], ConsumerBranches());

        _repo.Git("checkout", "--quiet", "-b", "moved");
        _repo.Git("update-index", "--cacheinfo", $"160000,{newer},Modules/X");
        _repo.Git("commit", "--quiet", "--message", "moved");
        var moved = _repo.Git("rev-parse", "HEAD").Trim();
        _repo.Git("checkout", "--quiet", main);
        File.WriteAllText(Path.Combine(_repo.Root, SalonConfig.RelativePath), "{ broken");

        Assert.Null(repository.Merge(moved, TestMessages.Said("merge")));
        Assert.Empty(repository.SetLibraryBranches(main));
        Assert.Equal(newer, Pointer("HEAD"));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void A_plan_takes_no_moved_pointers_in_while_the_setting_is_broken_and_does_once_it_is_mended(bool unparseable)
    {
        var plan = new Address("TST", "PL", 1);
        // At its gate, where nothing starts on the branch as it is.
        _repo.Write("docs/salon/plans/TST-PL-1-a-plan.md", "# A plan\n\n- [x] [[a]] One.\n- [ ] [[b]] {after a; gate} Land.\n");
        _repo.Commit("A plan");
        AddSubmodules("Modules/X");
        var (one, other) = Diverged();
        var (source, _) = Share();
        PlanApprovals.Approve(_repo.Root, _repo.Source, plan, 100_000, ["Modules/**"], TimeProvider.System);
        var log = new PlanLog(_repo.Root, plan);
        var branch = log.State().Branch!;
        var main = Checkout();
        _repo.Git("checkout", "--quiet", branch);
        Commit(one);
        _repo.Git("checkout", "--quiet", main);
        Commit(other);
        var repository = source.Open(_repo.Root, new Signature("a", "a@example.com"));
        var tip = repository.ResolveBranch(branch);
        var config = Path.Combine(_repo.Root, SalonConfig.RelativePath);
        var whole = File.ReadAllText(config);
        if (unparseable)
        {
            File.WriteAllText(config, "{ broken");
        }
        else
        {
            _repo.WriteConfig(_optedIn with
            {
                SharedSubmodules = new Dictionary<string, SharedSubmoduleConfig> { ["Modules/X"] = new() { Repository = "gone" } },
            });
        }

        var held = TestEngine.Branches(repository, _repo.Source).TakeIn(log)!;

        Assert.Contains("sharedSubmodules", held.Held);
        Assert.Empty(held.Conflicts);
        Assert.Null(log.State().Conflict);
        Assert.Equal(tip, repository.ResolveBranch(branch));

        // A look holds the plan too, and the plan's page names the setting.
        var scheduler = TestEngine.PlanScheduler(_repo.Root, source);
        scheduler.Next(DateTimeOffset.UtcNow);
        Assert.Equal(tip, repository.ResolveBranch(branch));
        var state = log.State();
        var document = Plans.Read(plan, repository.ReadFileAt(tip, state.Document!)!);
        static bool Met(After after) => false;
        var shown = PlanActivityReading.Tell(repository, source, PlanView.Of(document, state, "", Met), document, state, Met,
            tip, repository.ResolveBranch(main), _data.Path, "key");
        Assert.Contains("sharedSubmodules", shown.Doing?.Tip);

        // Mending moves no branch and no log, and the next look takes the branch in.
        File.WriteAllText(config, whole);
        scheduler.Next(DateTimeOffset.UtcNow);

        Assert.True(repository.IsAncestor(repository.ResolveBranch(main), repository.ResolveBranch(branch)));
    }

    [Fact]
    public async Task A_merge_made_by_hand_is_recorded_as_made_though_the_setting_broke_after_it()
    {
        AddSubmodules("Modules/X");
        var (one, other) = Diverged();
        var provider = new Hands([new() { Tool = MoveSubmodule.Tool, Select = ["Modules/X", one] }]);
        var driver = TestEngine.Driver(_repo.Root, provider, _repo.Source);
        await driver.StartAsync(Writing("Modules/X"), new TaskOptions { TaskId = "t" });
        Commit(other);
        var there = _repo.Git("rev-parse", "HEAD").Trim();
        var escalated = await driver.DecideAsync("t", approve: true);
        Assert.Equal(TaskOutcome.Escalated, escalated.Outcome);
        // The merge keeps the task's pointer.
        var merge = _repo.Git("commit-tree", $"{escalated.TaskBranch}^{{tree}}", "-p", escalated.TaskBranch, "-p", there, "-m", "by hand").Trim();
        _repo.Git("update-ref", $"refs/heads/{escalated.TaskBranch}", merge);
        _repo.WriteConfig(DefaultConfig with
        {
            SharedSubmodules = new Dictionary<string, SharedSubmoduleConfig> { ["Modules/X"] = new() { Repository = "gone" } },
        });

        await Sharing(new LibrarySourceControl(_repo.Source, _data.Path), provider).BringUpToDateAsync("t");

        var events = _repo.Events("t");
        Assert.Empty(events.OfType<UpToDateHeld>());
        var recorded = Assert.Single(events.OfType<BroughtUpToDate>());
        Assert.Equal((there, merge), (recorded.Base, recorded.Head));
    }

    [Fact]
    public void A_squashed_landing_is_left_to_be_finished_while_the_setting_is_broken()
    {
        AddSubmodules("Modules/X");
        var (one, other) = Diverged();
        var main = Checkout();
        // The plan's branch has moved the pointer since the landing's commits were made.
        _repo.Git("checkout", "--quiet", "-b", One.Branch);
        Commit(one);
        var at = _repo.Git("rev-parse", "HEAD").Trim();
        _repo.Git("checkout", "--quiet", main);
        Commit(other);
        var landing = _repo.Git("rev-parse", "HEAD").Trim();
        _repo.WriteConfig(DefaultConfig with
        {
            SharedSubmodules = new Dictionary<string, SharedSubmoduleConfig> { ["Modules/X"] = new() { Repository = "gone" } },
        });
        var repository = new LibrarySourceControl(_repo.Source, _data.Path).Open(_repo.Root, new Signature("a", "a@example.com"));
        var state = PlanState.Fold(
        [
            new PlanApproved
            {
                Seq = 1, At = DateTimeOffset.UnixEpoch, Plan = One.ToString(), Branch = One.Branch, Document = "docs/salon/plans/TST-PL-1-a-plan.md",
                Base = at, Into = main, Steps = [], Budget = 1000, Territory = ["Modules/**"],
            },
            new LandingSquashed { Seq = 2, At = DateTimeOffset.UnixEpoch, Gate = "b", Approved = at, Stretch = at, Commit = landing, Join = landing, From = landing },
        ]);
        Assert.True(PlanSquashes.CutOff(repository, state));

        Assert.Null(PlanSquashes.Finish(repository, One, state, out var blocked));

        Assert.Contains("sharedSubmodules", blocked);
        Assert.Equal(at, repository.ResolveBranch(One.Branch));
    }

    [Fact]
    public void A_broken_configuration_refuses_nothing_where_the_repository_has_not_opted_in()
    {
        AddSubmodules("Modules/X");
        var (one, other) = Diverged();
        var start = _repo.Git("rev-parse", "HEAD").Trim();
        Commit(one);
        var ours = _repo.Git("rev-parse", "HEAD").Trim();
        _repo.Git("reset", "--quiet", "--hard", start);
        Commit(other);
        File.WriteAllText(Path.Combine(_repo.Root, SalonConfig.RelativePath), "{ broken");
        var repository = new LibrarySourceControl(_repo.Source, _data.Path).Open(_repo.Root, new Signature("a", "a@example.com"));

        Assert.Equal(["Modules/X"], repository.Conflicts("HEAD", ours));
    }

    private static FakeToolCall Edit(string path, string before, string after) =>
        new() { Tool = ToolCommands.EditFile, Select = [path, before, after] };

    /// <summary>A file of the library in the commit that <paramref name="branch"/>'s pointer names.</summary>
    private string InLibrary(string branch, string file) => GitTemplate.Run(_library, "show", $"{Pointer(branch)}:{file}").Trim();

    [Fact]
    public async Task A_task_of_no_plan_writes_inside_a_library_which_is_reviewed_and_landed_by_one_approval()
    {
        File.WriteAllText(Path.Combine(_library, SalonConfig.RelativePath), """{ "protectedPaths": ["keep.txt"], "contextFiles": ["notes.md"] }""");
        File.WriteAllText(Path.Combine(_library, "notes.md"), "The library's own notes.\n");
        GitTemplate.Run(_library, [.. FromFolders, "submodule", "add", "--quiet", _library, "Nested"]);
        GitTemplate.Run(_library, "add", "--all");
        GitTemplate.Run(_library, "commit", "--quiet", "--message", "rules, notes and a submodule");
        AddSubmodules("Modules/X");
        var (_, consumer) = Share();
        // The program's own source control, so that one it never gave the libraries to would be caught.
        using var salon = Composition.Inside(_repo.Root, _data.Path, TextWriter.Null, TextWriter.Null).BuildServiceProvider();
        var source = salon.GetRequiredService<ISourceControl>();
        var main = Checkout();
        var older = Pointer("HEAD");
        var libraryHead = GitTemplate.Run(_library, "rev-parse", "HEAD").Trim();
        var provider = new Hands(
        [
            Edit("Modules/X/ok.txt", "pass", "changed"),
            Edit("Modules/X/keep.txt", "", "no"),
            Edit("Modules/X/Nested/new.txt", "", "no"),
        ])
        {
            // The second attempt writes in a library that salon has already committed to.
            Later = [Edit("Modules/X/again.txt", "", "again")],
            RejectsOnce = true,
        };
        var driver = Sharing(source, provider);

        var result = await driver.StartAsync(Writing("Modules/X/**", Templates.Load("reviewed")), new TaskOptions { TaskId = "t" });

        Assert.Equal(TaskOutcome.AwaitingGate, result.Outcome);
        var events = _repo.Events("t");
        Assert.Equal(2, events.OfType<ToolCallRefused>().Count());
        Assert.Contains("own repository", provider.Answers[2]);
        Assert.Empty(events.OfType<FilesPutBack>());
        Assert.Equal("changed", InLibrary(result.TaskBranch, "ok.txt"));
        Assert.Equal("again", InLibrary(result.TaskBranch, "again.txt"));
        Assert.All([provider.Prompts["implement"], provider.Prompts["review"]], prompt =>
        {
            Assert.Contains("Libraries that this task can change: `Modules/X`", prompt);
            Assert.Contains("The library's own notes.", prompt);
            Assert.Contains("Modules/X/keep.txt", prompt);
        });
        Assert.Contains("Modules/X/again.txt", provider.Diff);
        var head = _repo.Git("rev-parse", result.TaskBranch).Trim();
        var shown = new TaskArchive(_repo.Root, source).Change(TaskState.Fold(events).BaseCommit!, head);
        Assert.Contains("Modules/X/again.txt", shown);

        var landed = await driver.DecideAsync("t", approve: true);

        Assert.Equal(TaskOutcome.Approved, landed.Outcome);
        Assert.Empty(_repo.Events("t").OfType<MergeHeld>());
        Assert.Equal("pass", _repo.Show("HEAD", "src/ok.txt").Trim());
        var pointer = Pointer("HEAD");
        Assert.NotEqual(older, pointer);
        Assert.Equal("changed", InLibrary("HEAD", "ok.txt"));
        Assert.Equal("again", InLibrary("HEAD", "again.txt"));
        Assert.Equal([$"consumer/{consumer}/{main} {pointer}"], ConsumerBranches());
        Assert.Equal(libraryHead, GitTemplate.Run(_library, "rev-parse", "HEAD").Trim());

        // The landing was squashed, so nothing of the task's own branch holds the library's commit.
        _repo.Git("branch", "--quiet", "-D", result.TaskBranch);
        GitTemplate.Run(_library, "gc", "--quiet", "--prune=now");
        GitTemplate.Run(_library, "cat-file", "-e", $"{pointer}^{{commit}}");
    }

    /// <summary>Writes both ways where a resolving attempt left <c>src/shared.txt</c> marked.</summary>
    private static void Resolve(string folder)
    {
        var file = Path.Combine(folder, "src", "shared.txt");
        if (File.Exists(file) && File.ReadAllText(file).Contains("<<<<<<<", StringComparison.Ordinal))
        {
            File.WriteAllText(file, "both\n");
        }
    }

    [Theory]
    [InlineData(null, false)]
    [InlineData(SalonConfig.Merge, false)]
    [InlineData(null, true)]
    public async Task Two_tasks_from_one_commit_both_land_their_library_changes(string? landAs, bool conflictHere)
    {
        _config = DefaultConfig with { LandAs = landAs };
        AddSubmodules("Modules/X");
        var (source, consumer) = Share();
        var main = Checkout();
        Driver Writer(string name) => Sharing(source, new Hands(
        [
            Edit($"Modules/X/{name}.txt", "", name),
            .. conflictHere ? [Edit("src/shared.txt", "", name)] : Array.Empty<FakeToolCall>(),
        ])
        {
            Itself = Resolve,
        });
        var (first, second) = (Writer("first"), Writer("second"));
        // Its conflict goes back to an author, which direct has no loop for.
        var reviewed = Writing("Modules/X/**", Templates.Load("reviewed"));
        await first.StartAsync(reviewed, new TaskOptions { TaskId = "a" });
        await second.StartAsync(reviewed, new TaskOptions { TaskId = "b" });

        await first.DecideAsync("a", approve: true);
        var result = await second.DecideAsync("b", approve: true);

        Assert.Equal(TaskOutcome.Approved, result.Outcome);
        Assert.Equal("first", InLibrary("HEAD", "first.txt"));
        Assert.Equal("second", InLibrary("HEAD", "second.txt"));
        Assert.Equal([$"consumer/{consumer}/{main} {Pointer("HEAD")}"], ConsumerBranches());
        var events = _repo.Events("b");
        Assert.Equal(conflictHere ? 1 : 0, events.OfType<ConflictBegun>().Count());
        // The resolving author is not answerable for what the other task wrote in the library.
        Assert.Empty(events.OfType<FilesPutBack>());
        Assert.Empty(events.OfType<Escalated>());
        if (conflictHere)
        {
            Assert.Equal("both", _repo.Show("HEAD", "src/shared.txt").Trim());
        }
    }

    [Fact]
    public async Task Two_changes_of_one_library_line_are_the_persons_to_merge_and_then_land()
    {
        AddSubmodules("Modules/X");
        // The main checkout's submodule holds neither of the two commits: it was never initialised.
        _repo.Git("submodule", "deinit", "--force", "--quiet", "Modules/X");
        GitTemplate.Remove(Path.Combine(_repo.Root, ".git", "modules"));
        var (source, consumer) = Share();
        var main = Checkout();
        var first = Sharing(source, new Hands([Edit("Modules/X/ok.txt", "pass", "one way")]));
        var second = Sharing(source, new Hands([Edit("Modules/X/ok.txt", "pass", "another way")]));
        await first.StartAsync(Writing("Modules/X/**"), new TaskOptions { TaskId = "a" });
        var started = await second.StartAsync(Writing("Modules/X/**"), new TaskOptions { TaskId = "b" });
        await first.DecideAsync("a", approve: true);
        var head = _repo.Git("rev-parse", "HEAD").Trim();
        var (ours, theirs) = (Pointer(started.TaskBranch), Pointer("HEAD"));

        var result = await second.DecideAsync("b", approve: true);

        Assert.Equal(TaskOutcome.Escalated, result.Outcome);
        Assert.Equal(head, _repo.Git("rev-parse", "HEAD").Trim());
        Assert.Equal(ours, Pointer(result.TaskBranch));
        Assert.Equal([$"consumer/{consumer}/{main} {theirs}"], ConsumerBranches());
        var events = _repo.Events("b");
        Assert.Empty(events.OfType<ConflictBegun>());
        var reason = events.OfType<Escalated>().Last().Reason;
        var folder = source.Open(_repo.Root, new Signature("a", "a@example.com")).GivenLibraries()!.Libraries.Single().Folder;
        Assert.Contains(PointerConflict.Told([new("Modules/X", ours, theirs) { Library = folder }], result.TaskBranch, main), reason);
        Assert.Contains($"listed at `{folder}`", reason);
        Assert.DoesNotContain("push, and fetch", reason);

        // What the text says, step by step. In the library, the two commits by their ids.
        var was = GitTemplate.Run(_library, "branch", "--show-current").Trim();
        GitTemplate.Run(_library, "checkout", "--quiet", "-b", "by-hand", ours);
        Assert.NotEqual(0, GitTemplate.TryRun(_library, "merge", "--quiet", theirs).ExitCode);
        File.WriteAllText(Path.Combine(_library, "ok.txt"), "both ways\n");
        GitTemplate.Run(_library, "commit", "--quiet", "--all", "--no-edit");
        var merged = GitTemplate.Run(_library, "rev-parse", "HEAD").Trim();
        GitTemplate.Run(_library, "checkout", "--quiet", was);
        // Here, the merge of the branches, with the command it gives for the pointer.
        _repo.Git("checkout", "--quiet", result.TaskBranch);
        Assert.NotEqual(0, _repo.TryGit("merge", main).ExitCode);
        _repo.Git("update-index", "--cacheinfo", $"160000,{merged},Modules/X");
        _repo.Git("commit", "--quiet", "--no-edit");
        _repo.Git("checkout", "--quiet", main);
        await second.BringUpToDateAsync("b");

        Assert.Equal(TaskOutcome.AwaitingGate, (await second.RetryAsync("b")).Outcome);

        var approved = await second.DecideAsync("b", approve: true);

        Assert.Equal(TaskOutcome.Approved, approved.Outcome);
        Assert.Equal(merged, Pointer("HEAD"));
        Assert.Equal("both ways", InLibrary("HEAD", "ok.txt"));
        Assert.Equal([$"consumer/{consumer}/{main} {merged}"], ConsumerBranches());
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task A_task_landing_cut_off_before_its_library_branch_was_set_lands_once_and_sets_it(bool recorded)
    {
        AddSubmodules("Modules/X");
        var (source, consumer) = Share();
        var main = Checkout();
        var older = Pointer("HEAD");
        var driver = Sharing(source, new Hands([Edit("Modules/X/own.txt", "", "own")]));
        await driver.StartAsync(Writing("Modules/X/**"), new TaskOptions { TaskId = "t" });
        await driver.DecideAsync("t", approve: true);
        var head = _repo.Git("rev-parse", "HEAD").Trim();
        // Cut off between the two moves: the library's branch is still where the task's start set it.
        GitTemplate.Run(_library, "branch", "--quiet", "--force", $"consumer/{consumer}/{main}", older);

        if (recorded)
        {
            await Sharing(source, new FakeProvider(Script(Passing))).StartAsync(Direct, new TaskOptions { TaskId = "next" });
        }
        else
        {
            var log = Path.Combine(_repo.TasksDirectory, "t", "events.jsonl");
            File.WriteAllLines(log, File.ReadAllLines(log).Where(line => !line.Contains("\"type\":\"merged\"", StringComparison.Ordinal)));
            Assert.True((await driver.MergeAsync("t")).Merge!.Done);
            // Nothing landed a second time.
            Assert.Equal(head, _repo.Git("rev-parse", "HEAD").Trim());
        }

        Assert.Single(_repo.Events("t").OfType<Merged>());
        Assert.Equal([$"consumer/{consumer}/{main} {Pointer("HEAD")}"], ConsumerBranches());
        Assert.NotEqual(older, Pointer("HEAD"));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task The_desk_is_told_which_submodules_one_task_may_change(bool another)
    {
        AddSubmodules(another ? ["Modules/X", "Modules/Y"] : ["Modules/X"]);
        Share();
        var room = TestEngine.DeskRoom(_data.Path, "atlas", _repo.Root, ["direct"], "model-a", sourceControl: _repo.Source);

        var told = (await room.Tools(TestEngine.Conversations()).CallAsync(Desk.RepositoryState, [], CancellationToken.None)).Text;

        const string together = "One task of no plan may change a library and the files here together";
        const string apart = "A change to a library is a task in the library's repository.";
        Assert.Contains(another ? $"Of Modules/X: {together}" : together, told);
        Assert.Contains("A plan's task may not change a library.", told);
        if (another)
        {
            Assert.Contains($"Of Modules/Y: {apart}", told);
        }
        else
        {
            Assert.DoesNotContain(apart, told);
        }
    }

    private const string WholeTests = "run every test";
    private const string FailedWidget = """
          Failed A.WidgetTests.One [3 ms]
          Error Message:
           no

        Failed!  - Failed: 1, Passed: 3, Skipped: 0, Total: 4, Duration: 1 s - A.Tests.dll (net10.0)
        """;
    private const string OnePassed = "Passed!  - Failed: 0, Passed: 1, Skipped: 0, Total: 1, Duration: 1 s - A.Tests.dll (net10.0)";

    [Theory]
    [InlineData("written", "WidgetTests", false)]
    [InlineData("written", "Notes", true)]
    [InlineData("moved", "WidgetTests", false)]
    [InlineData("moved", "Notes", true)]
    [InlineData("taken in", "WidgetTests", false)]
    [InlineData("taken in", "Notes", true)]
    public async Task A_failed_test_named_after_a_changed_library_file_is_not_run_again(string how, string file, bool again)
    {
        _config = DefaultConfig with
        {
            Checks = new Dictionary<string, string> { ["build"] = "echo ok", ["test"] = WholeTests },
            CheckReaders = new Dictionary<string, string?> { ["test"] = DotnetTestReader.ReaderName },
            Tools = new ToolsConfig { Test = new ToolCommand { Selected = "run only {selection}", Each = "{name}", Join = "|" } },
        };
        AddSubmodules("Modules/X");
        var (source, _) = Share();
        var checks = new SimulatedChecks();
        checks.Table.AnswersMatching("^run only", 0, OnePassed);
        Driver Checked(SimulatedChecks by, params FakeToolCall[] calls)
        {
            var driver = Sharing(source, new Hands([.. calls]) { Itself = Resolve });
            driver.Commands = by;
            return driver;
        }

        if (how == "taken in")
        {
            // Another task's library file comes in as this one resolves a conflict in a file of the repository's own.
            var passing = new SimulatedChecks();
            passing.Table.Answers(WholeTests, 0, OnePassed);
            checks.Table.Answers(WholeTests, 0, OnePassed);
            var first = Checked(passing, Edit($"Modules/X/{file}.cs", "", "new"), Edit("src/shared.txt", "", "a"));
            var second = Checked(checks, Edit("src/shared.txt", "", "b"));
            var reviewed = Writing("Modules/X/**", Templates.Load("reviewed"));
            await first.StartAsync(reviewed, new TaskOptions { TaskId = "a" });
            await second.StartAsync(reviewed, new TaskOptions { TaskId = "t" });
            await first.DecideAsync("a", approve: true);
            checks.Table.Answers(WholeTests, 1, FailedWidget);

            await second.DecideAsync("t", approve: true);

            Assert.NotEmpty(_repo.Events("t").OfType<ConflictBegun>());
        }
        else
        {
            checks.Table.Answers(WholeTests, 1, FailedWidget);
            var moved = how == "moved";
            var call = moved
                ? new FakeToolCall { Tool = MoveSubmodule.Tool, Select = ["Modules/X", Commit(file, Pointer("HEAD"))] }
                : Edit($"Modules/X/{file}.cs", "", "new");

            await Checked(checks, call).StartAsync(Writing(moved ? "Modules/X" : "Modules/X/**"), new TaskOptions { TaskId = "t" });
        }

        Assert.Contains(WholeTests, checks.Table.CommandLines);
        Assert.Equal(again, checks.Table.CommandLines.Any(line => line.StartsWith("run only", StringComparison.Ordinal)));
    }

    [Fact]
    public void A_plans_branch_counts_the_library_files_it_moved_and_none_it_only_took_in()
    {
        var log = ApprovedPlan("Modules/**");
        var (source, _) = Share();
        var branch = log.State().Branch!;
        var main = Checkout();
        var taken = Commit("taken", Pointer("HEAD"));
        var moved = Commit("moved", taken);
        Commit(taken);
        _repo.Git("checkout", "--quiet", branch);
        _repo.Git("merge", "--quiet", "--no-ff", "--no-edit", main);
        Commit(moved);
        var repository = source.Open(_repo.Root, new Signature("a", "a@example.com"));
        IReadOnlyList<string>? Changed() => CheckReruns.Changed(repository, log.State(), repository.ResolveBranch(branch));

        var changed = Changed()!;

        Assert.Contains("Modules/X/moved.txt", changed);
        Assert.DoesNotContain("Modules/X/taken.txt", changed);
        // A commit that the library lacks: its files cannot be told, so no failed test is run again alone.
        Commit(new string('1', 40));
        Assert.Null(Changed());
    }

    /// <summary>
    /// A commit of the library that only a clone of it in <paramref name="clone"/> holds, adding
    /// <c>elsewhere.txt</c> to what the library has checked out.
    /// </summary>
    private string CommitElsewhere(string clone)
    {
        GitTemplate.Run(_library, "clone", "--quiet", _library, clone);
        File.WriteAllText(Path.Combine(clone, "elsewhere.txt"), "elsewhere\n");
        GitTemplate.Run(clone, "add", "--all");
        GitTemplate.Run(clone, "-c", "user.name=a", "-c", "user.email=a@example.com", "-c", "commit.gpgsign=false", "commit", "--quiet", "--message", "elsewhere");
        return GitTemplate.Run(clone, "rev-parse", "HEAD").Trim();
    }

    private void FetchIntoLibrary(string clone) => GitTemplate.Run(_library, "fetch", "--quiet", clone, "HEAD:elsewhere");

    [Fact]
    public void A_plans_conflict_over_a_commit_the_library_lacks_says_to_fetch_it_and_is_merged_once_fetched()
    {
        var log = ApprovedPlan("Modules/**");
        var (source, _) = Share();
        var branch = log.State().Branch!;
        var main = Checkout();
        var start = Pointer("HEAD");
        using var clone = new TempFolder();
        var theirs = CommitElsewhere(clone.Path);
        var one = Commit("one", start);
        _repo.Git("checkout", "--quiet", branch);
        Commit(one);
        _repo.Git("checkout", "--quiet", main);
        Commit(theirs);
        var repository = source.Open(_repo.Root, new Signature("a", "a@example.com"));
        var scheduler = TestEngine.PlanScheduler(_repo.Root, source);
        // Past the interval within which a ready step starts on the plan's branch as it is.
        var later = DateTimeOffset.UtcNow.AddDays(1);

        scheduler.Next(later);

        var pointer = Assert.Single(log.State().Conflict!.Pointers);
        var folder = repository.GivenLibraries()!.Libraries.Single().Folder;
        Assert.Equal(folder, pointer.Library);
        Assert.Equal([theirs], pointer.Lacks);
        var told = PointerConflict.ToldOfPlan(log.State().Conflict!.Pointers, branch, main);
        Assert.Contains($"lacks commit {theirs}", told);
        Assert.Contains($"fetch into the library's folder, `{folder}`, first", told);
        Assert.Equal(told, Assert.Throws<SalonSetupException>(() => PlanTasks.ForMend(repository, One.ToString())).Message);

        // Looked at again before the fetch, nothing more is recorded.
        scheduler.Next(later);
        Assert.Single(log.Read().OfType<BranchConflicted>());

        FetchIntoLibrary(clone.Path);
        scheduler.Next(later);

        Assert.Null(log.State().Conflict);
        Assert.Equal("elsewhere", InLibrary(branch, "elsewhere.txt"));
        Assert.Equal("one", InLibrary(branch, "one.txt"));
    }

    [Fact]
    public async Task A_task_held_for_a_commit_the_library_lacks_merges_when_retried_after_a_fetch()
    {
        AddSubmodules("Modules/X");
        var (source, _) = Share();
        var start = Pointer("HEAD");
        using var clone = new TempFolder();
        var theirs = CommitElsewhere(clone.Path);
        var one = Commit("one", start);
        var driver = Sharing(source, new Hands([new() { Tool = MoveSubmodule.Tool, Select = ["Modules/X", one] }]));
        await driver.StartAsync(Writing("Modules/X"), new TaskOptions { TaskId = "t" });
        Commit(theirs);

        var held = await driver.DecideAsync("t", approve: true);

        Assert.Equal(TaskOutcome.Escalated, held.Outcome);
        Assert.Contains($"lacks commit {theirs}", _repo.Events("t").OfType<Escalated>().Last().Reason);

        FetchIntoLibrary(clone.Path);
        var result = await driver.RetryAsync("t");

        Assert.Equal(TaskOutcome.Approved, result.Outcome);
        Assert.Equal("elsewhere", InLibrary("HEAD", "elsewhere.txt"));
        Assert.Equal("one", InLibrary("HEAD", "one.txt"));
    }

    [Fact]
    public async Task A_library_of_which_every_path_is_protected_is_not_named_as_writable()
    {
        File.WriteAllText(Path.Combine(_library, SalonConfig.RelativePath), """{ "protectedPaths": ["**"] }""");
        GitTemplate.Run(_library, "commit", "--quiet", "--all", "--message", "nothing to write");
        AddSubmodules("Modules/X");
        var (source, _) = Share();
        var provider = new Hands([]);

        await Sharing(source, provider).StartAsync(Writing("Modules/X/**"), new TaskOptions { TaskId = "t" });

        Assert.DoesNotContain("Libraries that this task can change", provider.Prompts["implement"]);
        Assert.Contains("- Read-only submodules: `Modules/X`", provider.Prompts["implement"]);
    }

    [Fact]
    public async Task A_plans_task_cannot_change_a_library()
    {
        ApprovedPlan("Modules/**");
        var (source, _) = Share();
        var older = Pointer("HEAD");
        var provider = new Hands([Edit("Modules/X/ok.txt", "pass", "changed")])
        {
            // As an agent with file tools of its own writes.
            Itself = folder => File.WriteAllText(Path.Combine(folder, "Modules", "X", "own.txt"), "own\n"),
        };

        var result = await Sharing(source, provider)
            .StartAsync(Writing("Modules/X/**"), new TaskOptions { TaskId = "t", Steps = ["TST-PL-1a"] });

        Assert.Contains("a plan's tasks cannot change a library yet", Assert.Single(_repo.Events("t").OfType<ToolCallRefused>()).Reason);
        Assert.Contains("Modules/X/own.txt", _repo.Events("t").OfType<FilesPutBack>().SelectMany(put => put.Paths));
        Assert.Equal(older, Pointer(result.TaskBranch));
    }

    [Fact]
    public async Task A_task_whose_library_is_no_longer_shared_escalates_rather_than_leave_its_change_out()
    {
        AddSubmodules("Modules/X");
        var (source, _) = Share();
        var provider = new Hands([Edit("Modules/X/ok.txt", "pass", "changed")])
        {
            Itself = _ =>
            {
                _repo.WriteConfig(_config);
                _repo.Commit("Stop sharing");
            },
        };

        var result = await Sharing(source, provider).StartAsync(Writing("Modules/X/**"), new TaskOptions { TaskId = "t" });

        Assert.Equal(TaskOutcome.Escalated, result.Outcome);
        Assert.Contains("The task started with the libraries Modules/X", _repo.Events("t").OfType<Escalated>().Single().Reason);
        // Stopped before its commit, which would have held the rest of the attempt's work without the library's.
        Assert.Null(Assert.Single(_repo.Events("t").OfType<StepFinished>(), step => step.StepId == "implement").Commit);
    }

    [Fact]
    public async Task A_pointer_moved_and_a_file_written_in_one_attempt_are_both_kept()
    {
        AddSubmodules("Modules/X");
        var (source, _) = Share();
        var newer = Commit("newer", Pointer("HEAD"));
        var provider = new Hands(
        [
            new() { Tool = MoveSubmodule.Tool, Select = ["Modules/X", newer] },
            Edit("Modules/X/own.txt", "", "own"),
        ]);

        var result = await Sharing(source, provider).StartAsync(Writing("Modules/X/**", Writing("Modules/X")), new TaskOptions { TaskId = "t" });

        Assert.Equal(TaskOutcome.AwaitingGate, result.Outcome);
        Assert.Empty(_repo.Events("t").OfType<ToolCallRefused>());
        Assert.Equal("newer", InLibrary(result.TaskBranch, "newer.txt"));
        Assert.Equal("own", InLibrary(result.TaskBranch, "own.txt"));
    }

    [Fact]
    public async Task A_delegated_grant_of_a_librarys_files_needs_none_of_its_pointer()
    {
        AddSubmodules("Modules/X");
        var (source, _) = Share();
        var older = Pointer("HEAD");
        _repo.WriteConfig(_optedIn with { Scopes = new Dictionary<string, ScopeConfig> { ["given"] = new() { Paths = ["src/**", "Modules/X/**"] } } });
        _repo.Write("docs/salon/specialists/writer.json", """
            { "name": "writer", "parent": "desk", "goal": "Document.", "progress": "Covered.", "territory": "given",
              "workflows": ["direct"], "cap": 1000000 }
            """);
        _repo.Commit("define a specialist");
        var repository = _repo.Source.Open(_repo.Root, new Signature("a", "a@example.com"));
        var activations = new SpecialistActivations(_data.Path);
        Assert.Null(activations.Activate(repository, "writer", activations.Look(repository, "writer").Difference!).Refusal);
        var driver = Sharing(source, new Hands([Edit("Modules/X/ok.txt", "pass", "changed")]));
        driver.Limit = new(_repo.Root, _repo.Source, TimeProvider.System, null, Path.Combine(_data.Path, SpendingLimit.AllowedFileName), plansFolder: null,
            new SpecialistFolders(_data.Path, "submodule-tests"));

        var result = await driver.StartAsync(Writing("Modules/X/**"), new TaskOptions { TaskId = "t", Specialist = "writer" });

        Assert.Empty(_repo.Events("t").OfType<Escalated>());
        Assert.NotEqual(older, Pointer(result.TaskBranch));
    }

    /// <summary>A plan whose one task moved the pointer to a commit that the library alone holds, its gate shown.</summary>
    private async Task<(PlanLog Log, LibrarySourceControl Source, string Consumer, string Newer)> ShownPlan()
    {
        var log = ApprovedPlan("Modules/**");
        var (source, consumer) = Share();
        var older = Pointer("HEAD");
        var newer = Commit("newer", older);
        var driver = Sharing(source, new Hands([new() { Tool = MoveSubmodule.Tool, Select = ["Modules/X", newer] }]));
        await driver.StartAsync(Writing("Modules/X"), new TaskOptions { TaskId = "t", Steps = ["TST-PL-1a"] });
        var scheduler = TestEngine.PlanScheduler(_repo.Root, source);
        // The first pass takes in what the checked-out branch gained and checks it. The gate is shown by the second.
        for (var pass = 0; pass < 2 && log.State().Landing is null; pass++)
        {
            scheduler.Next(DateTimeOffset.UtcNow);
            Assert.Null(await scheduler.CheckAsync(One));
        }

        Assert.NotNull(log.State().Landing);
        return (log, source, consumer, newer);
    }

    /// <summary>An agent with no file tools of its own, which makes these calls and then writes what the check looks for.</summary>
    private sealed class Hands(IReadOnlyList<FakeToolCall> calls) : IAgentProvider
    {
        public string Name => "hands";

        public ProviderCapabilities Capabilities => ProviderCapabilities.CallsTools | ProviderCapabilities.NeedsFileTools;

        /// <summary>The prompt of each step that ran, by the step's id.</summary>
        public Dictionary<string, string> Prompts { get; } = [];

        /// <summary>What each call was answered, in order.</summary>
        public List<string> Answers { get; } = [];

        /// <summary>The calls of an implement attempt after the first.</summary>
        public IReadOnlyList<FakeToolCall> Later { get; init; } = [];

        /// <summary>What the implement step writes in its folder without a call.</summary>
        public Action<string>? Itself { get; init; }

        public bool RejectsOnce { get; init; }

        /// <summary>The diff the reviewer was last given.</summary>
        public string Diff { get; private set; } = "";

        public async IAsyncEnumerable<AgentEvent> RunStepAsync(
            StepRequest request, [System.Runtime.CompilerServices.EnumeratorCancellation] CancellationToken cancellationToken)
        {
            Prompts[request.StepId] = request.Prompt;
            if (request.StepId == "implement")
            {
                foreach (var call in request.Attempt == 1 ? calls : Later)
                {
                    Answers.Add((await request.Tools!.CallAsync(call.Tool, call.Select, cancellationToken)).Text);
                }

                Itself?.Invoke(request.WorkingDirectory);
                if (request.Attempt == 1)
                {
                    await request.Tools!.CallAsync(ToolCommands.EditFile, ["src/ok.txt", "", "pass"], cancellationToken);
                }
            }
            else if (request.StepId == "review")
            {
                Diff = File.ReadAllText(Path.Combine(request.ScratchDirectory, PromptBuilder.DiffFileName));
                if (RejectsOnce && request.Attempt == 1)
                {
                    yield return new AgentFinished("not yet", false);
                    yield break;
                }
            }

            yield return new AgentFinished("pass", true);
        }
    }
}
