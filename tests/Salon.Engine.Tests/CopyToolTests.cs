using Salon.Core;
using Salon.Providers;
using static Salon.Engine.Tests.SimulatedTestRepo;

namespace Salon.Engine.Tests;

public sealed class CopyToolTests
{
    private static readonly Workflow Direct = Templates.Load("direct");

    /// <summary>When the command of a test tool is said to have written what it left.</summary>
    private static readonly DateTime Then = new(2020, 1, 1, 12, 0, 0, DateTimeKind.Utc);

    /// <summary>The working copy of an author's attempt, and the tools it is given there.</summary>
    internal sealed class Bench(StepRequest request)
    {
        public Task<ToolCallResult> Call(string tool, params string[] select) => request.Tools!.CallAsync(tool, select, default);

        public string Full(string path) => Path.Combine(request.WorkingDirectory, path);

        public bool Has(string path) => File.Exists(Full(path));

        public void Write(string path, string text)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(Full(path))!);
            File.WriteAllText(Full(path), text);
        }

        /// <summary>Every folder and every file with its bytes, to show that a call wrote nothing.</summary>
        public string[] Everything() =>
        [
            .. Directory.EnumerateFileSystemEntries(request.WorkingDirectory, "*", SearchOption.AllDirectories)
                .Select(entry => Path.GetRelativePath(request.WorkingDirectory, entry) + (File.Exists(entry) ? ":" + Convert.ToHexString(File.ReadAllBytes(entry)) : "/"))
                .Order(StringComparer.Ordinal),
        ];
    }

    /// <summary>An author that does what a test says in its working copy, and then writes what the check looks for.</summary>
    private sealed class Hands(Func<Bench, Task> work) : IAgentProvider
    {
        public string Name => "hands";
        public ProviderCapabilities Capabilities => ProviderCapabilities.CallsTools | ProviderCapabilities.NeedsFileTools;
        public Task? Ran { get; private set; }

        public async IAsyncEnumerable<AgentEvent> RunStepAsync(StepRequest request,
            [System.Runtime.CompilerServices.EnumeratorCancellation] CancellationToken cancellationToken)
        {
            if (request.Kind == AgentStepKind.Author)
            {
                var bench = new Bench(request);
                bench.Write("src/ok.txt", "pass");
                Ran = work(bench);
                // What a test asserts in here is thrown to the test, not to salon.
                await Ran.ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
            }

            yield return new AgentFinished("pass", true);
        }
    }

    private const string PlanDocument = "docs/salon/plans/TST-PL-3-a-plan.md";

    internal static async Task<(SimulatedTestRepo Repo, TaskResult Result)> Run(
        Func<Bench, Task> work, SalonConfig? config = null, SimulatedChecks? checks = null, Workflow? workflow = null,
        string[]? builds = null)
    {
        var repo = new SimulatedTestRepo(config);
        repo.ConfigureUserName("test");
        repo.Write(PlanDocument, "# A plan\n\n- [ ] [[a]] One.\n- [ ] [[b]] {gate} Land.\n");
        repo.Write(".gitignore", "*.log\ncache/\n");
        repo.Write("src/folder/a.txt", "a\n");
        repo.Write("src/folder/kept.md", "kept\n");
        repo.Write("src/art/a.txt", "art a\n");
        repo.Write("src/art/deep/b.txt", "art b\n");
        repo.Commit("what the tests copy");
        var hands = new Hands(work);
        var driver = repo.Driver(hands);
        driver.Commands = checks ?? new SimulatedChecks();
        var result = await driver.StartAsync(workflow ?? Direct, new TaskOptions { Builds = builds ?? [] });
        Assert.NotNull(hands.Ran);
        await hands.Ran;
        return (repo, result);
    }

    private static async Task Refused(Bench bench, string tool, string reason, params string[] pairs)
    {
        var before = bench.Everything();
        var answer = await bench.Call(tool, pairs);

        Assert.True(answer.Refused, answer.Text);
        Assert.Contains(reason, answer.Text);
        Assert.Contains(tool == CopyFiles.Move ? "Nothing was moved." : "Nothing was copied.", answer.Text);
        Assert.Equal(before, bench.Everything());
    }

    private static async Task<string> Done(Bench bench, string tool, params string[] select)
    {
        var answer = await bench.Call(tool, select);
        Assert.False(answer.Refused, answer.Text);
        Assert.Equal(0, answer.ExitCode);
        return answer.Text;
    }

    [Theory]
    [InlineData("src/existing.txt", "src/folder/a.txt", "exists already")]
    [InlineData("src/existing.txt", "src/folder", "exists already")]
    [InlineData("src/art", "src/folder", "exists already")]
    [InlineData("src/art", "src/art/inner", "is inside 'src/art'")]
    [InlineData("src/art", "src/ART/inner", "is inside 'src/art'")]
    [InlineData("src/existing.txt", "src/existing.txt/a", "is a file")]
    [InlineData("src/existing.txt", "new.txt", "outside where this step may write")]
    [InlineData("src/existing.txt", "src/../new.txt", "outside where this step may write")]
    [InlineData("src/existing.txt", "../new.txt", "outside the worktree")]
    [InlineData("src/existing.txt", "docs/salon/roles/new.md", "is protected")]
    [InlineData("src/art", "docs/salon/tasks/art", "is protected")]
    [InlineData("src/existing.txt", "src/new.log", "git would ignore 'src/new.log'")]
    [InlineData("src/art", "src/cache/art", "git would ignore")]
    [InlineData("src/ignored.log", "src/new.txt", "is ignored by git")]
    [InlineData("src/missing.txt", "src/new.txt", "is not a file or a folder")]
    public async Task A_pair_that_is_not_allowed_refuses_copy_and_move_and_nothing_is_written(string from, string to, string reason)
    {
        var (repo, result) = await Run(async bench =>
        {
            bench.Write("src/ignored.log", "log");
            await Refused(bench, CopyFiles.Copy, reason, from, to);
            await Refused(bench, CopyFiles.Move, reason, from, to);
        });
        using var _ = repo;

        var events = repo.Events(result.TaskId);
        Assert.Equal([CopyFiles.Copy, CopyFiles.Move], events.OfType<ToolCallRefused>().Select(refused => refused.Tool));
        Assert.Empty(events.OfType<ToolCallStarted>());
        Assert.Equal(TaskOutcome.AwaitingGate, result.Outcome);
    }

    [Theory]
    [InlineData("same target", "src/existing.txt", "src/x.txt", "src/folder/a.txt", "src/x.txt")]
    [InlineData("same target", "src/existing.txt", "src/x.txt", "src/folder/a.txt", "src/X.TXT")]
    [InlineData("inside the other", "src/existing.txt", "src/x/a.txt", "src/art", "src/x")]
    [InlineData("is not a file or a folder", "src/existing.txt", "src/x.txt", "src/missing.txt", "src/y.txt")]
    [InlineData("outside where this step may write", "src/existing.txt", "src/x.txt", "src/folder/a.txt", "y.txt")]
    public async Task One_bad_pair_or_a_clash_between_pairs_refuses_the_whole_call(string reason, string from, string to, string second, string secondTo)
    {
        var (repo, _) = await Run(async bench =>
        {
            await Refused(bench, CopyFiles.Copy, reason, from, to, second, secondTo);
            await Refused(bench, CopyFiles.Move, reason, from, to, second, secondTo);
        });
        repo.Dispose();
    }

    [Theory]
    [InlineData("src/existing.txt", "src/existing.txt")]
    [InlineData("src/art", "src/art/a.txt")]
    [InlineData("src/art/a.txt", "src/art")]
    public async Task A_source_named_twice_is_copied_twice_and_not_moved(string from, string second)
    {
        var (repo, _) = await Run(async bench =>
        {
            await Refused(bench, CopyFiles.Move, "same source", from, "src/x", second, "src/y");
            await Done(bench, CopyFiles.Copy, from, "src/x", second, "src/y");
        });
        repo.Dispose();
    }

    [Theory]
    [InlineData("README.md", "outside where this step may write")]
    [InlineData("docs/salon/salon.json", "protected")]
    public async Task A_source_the_step_may_not_write_is_copied_and_not_moved(string from, string reason)
    {
        var (repo, result) = await Run(async bench =>
        {
            await Refused(bench, CopyFiles.Move, reason, from, "src/taken");
            await Done(bench, CopyFiles.Copy, from, "src/taken");
        });
        using var _ = repo;

        Assert.Empty(repo.Events(result.TaskId).OfType<ScopeViolation>());
        Assert.Equal(TaskOutcome.AwaitingGate, result.Outcome);
    }

    [Fact]
    public async Task The_document_of_the_plan_a_task_builds_is_copied_and_neither_moved_nor_deleted()
    {
        var (repo, result) = await Run(async bench =>
        {
            await Refused(bench, CopyFiles.Move, "outside where this step may write", PlanDocument, "src/plan.md");
            var before = bench.Everything();
            var deleted = await bench.Call(DeleteFiles.Tool, PlanDocument);
            Assert.True(deleted.Refused, deleted.Text);
            Assert.Equal(before, bench.Everything());
            await Done(bench, CopyFiles.Copy, PlanDocument, "src/plan.md");
        }, builds: ["TST-PL-3a"]);
        using var _ = repo;

        Assert.Equal(TaskOutcome.AwaitingGate, result.Outcome);
        Assert.True(repo.BranchHas(result.TaskBranch, "src/plan.md"));
    }

    [Fact]
    public async Task A_folder_holding_a_file_the_step_may_not_write_is_copied_and_not_moved()
    {
        var narrow = Direct with
        {
            Steps = [.. Direct.Steps.Select(step => step.Kind == StepKind.Author
                ? step with { WriteScope = ["src/ok.txt", "src/folder/*.txt", "src/taken/**"] }
                : step)],
        };
        var (repo, result) = await Run(async bench =>
        {
            await Refused(bench, CopyFiles.Move, "'src/folder/kept.md' is outside where this step may write", "src/folder", "src/taken");
            await Done(bench, CopyFiles.Copy, "src/folder", "src/taken");
        }, workflow: narrow);
        using var _ = repo;

        Assert.Empty(repo.Events(result.TaskId).OfType<ScopeViolation>());
        Assert.True(repo.BranchHas(result.TaskBranch, "src/folder/a.txt"));
        Assert.True(repo.BranchHas(result.TaskBranch, "src/taken/kept.md"));
    }

    [Fact]
    public async Task A_picture_arrives_with_the_same_bytes_and_a_folder_made_for_it()
    {
        byte[] picture = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 0x00, 0xFF, 0xFE, 0x00, 0xC3];
        var (repo, _) = await Run(async bench =>
        {
            File.WriteAllBytes(bench.Full("src/pic.png"), picture);

            await Done(bench, CopyFiles.Copy, "src/pic.png", "src/pictures/big/copy.png");
            Assert.Equal(picture, File.ReadAllBytes(bench.Full("src/pictures/big/copy.png")));
            Assert.True(bench.Has("src/pic.png"));

            await Done(bench, CopyFiles.Move, "src/pic.png", "src/moved.png");
            Assert.Equal(picture, File.ReadAllBytes(bench.Full("src/moved.png")));
            Assert.False(bench.Has("src/pic.png"));
        });
        repo.Dispose();
    }

    [Fact]
    public async Task A_target_in_a_new_folder_is_named_as_it_was_given_although_a_like_name_stands_above_it()
    {
        var (repo, _) = await Run(async bench =>
        {
            await Done(bench, CopyFiles.Move, "src/existing.txt", "src/New/Existing.txt");

            // Read from the folder's listing, as a path that differs only in case also exists on Windows.
            Assert.Equal(["Existing.txt"], Directory.GetFiles(bench.Full("src/New")).Select(Path.GetFileName));
        });
        repo.Dispose();
    }

    [Fact]
    public async Task Ignored_files_in_a_folder_are_left_where_they_are_and_counted()
    {
        var (repo, result) = await Run(async bench =>
        {
            bench.Write("src/art/one.log", "one");
            bench.Write("src/art/cache/two.txt", "two");

            var copied = await Done(bench, CopyFiles.Copy, "src/art", "src/copy");
            Assert.Contains("Copied 2 files", copied);
            Assert.Contains("Ignored files inside the named folders stayed where they are: 2.", copied);
            Assert.True(bench.Has("src/copy/deep/b.txt"));
            Assert.False(bench.Has("src/copy/one.log"));
            Assert.False(Directory.Exists(bench.Full("src/copy/cache")));

            var moved = await Done(bench, CopyFiles.Move, "src/art", "src/moved");
            Assert.Contains("stayed where they are: 2.", moved);
            Assert.True(bench.Has("src/art/one.log"));
            Assert.True(bench.Has("src/art/cache/two.txt"));
            Assert.False(Directory.Exists(bench.Full("src/art/deep")));

            var whole = await Done(bench, CopyFiles.Move, "src/moved", "src/again");
            Assert.DoesNotContain("Ignored", whole);
            Assert.False(Directory.Exists(bench.Full("src/moved")));
        });
        using var _ = repo;

        Assert.True(repo.BranchHas(result.TaskBranch, "src/again/deep/b.txt"));
        Assert.True(repo.BranchHas(result.TaskBranch, "src/copy/a.txt"));
        Assert.False(repo.BranchHas(result.TaskBranch, "src/art/a.txt"));
    }

    [Fact]
    public async Task A_gitignore_is_copied_and_not_moved_while_its_folder_holds_ignored_files()
    {
        var wide = Direct with
        {
            Steps = [.. Direct.Steps.Select(step => step.Kind == StepKind.Author ? step with { WriteScope = ["src/**", ".gitignore"] } : step)],
        };
        var (repo, result) = await Run(async bench =>
        {
            bench.Write("src/art/.gitignore", "*.tmp\n");
            bench.Write("src/folder/.gitignore", "*.tmp\n");
            bench.Write("src/art/one.log", "one");

            await Refused(bench, CopyFiles.Move, "'.gitignore' is not moved", ".gitignore", "src/rules.txt");
            await Refused(bench, CopyFiles.Move, "'src/art/.gitignore' is not moved", "src/art/.gitignore", "src/rules.txt");
            await Refused(bench, CopyFiles.Move, "'src/art/.gitignore' is not moved", "src/art", "src/moved");

            await Done(bench, CopyFiles.Copy, ".gitignore", "src/copied.txt", "src/art", "src/copy");
            // Its folder holds no ignored file, though another does.
            await Done(bench, CopyFiles.Move, "src/folder", "src/elsewhere");
        }, workflow: wide);
        using var _ = repo;

        Assert.True(repo.BranchHas(result.TaskBranch, "src/elsewhere/.gitignore"));
        Assert.False(repo.BranchHas(result.TaskBranch, "src/art/one.log"));
        Assert.Equal(TaskOutcome.AwaitingGate, result.Outcome);
    }

    [Theory]
    [InlineData("src/empty")]
    [InlineData("src/logs")]
    public async Task A_folder_with_no_file_to_take_is_neither_copied_nor_moved(string from)
    {
        var (repo, _) = await Run(async bench =>
        {
            Directory.CreateDirectory(bench.Full("src/empty/inner"));
            bench.Write("src/logs/one.log", "one");

            await Refused(bench, CopyFiles.Copy, $"'{from}' holds no file to take.", from, "src/x");
            await Refused(bench, CopyFiles.Move, $"'{from}' holds no file to take.", from, "src/x");
        });
        repo.Dispose();
    }

    [Theory]
    [InlineData(CopyFiles.Copy, "Copied")]
    [InlineData(CopyFiles.Move, "Moved")]
    public async Task A_call_that_the_file_system_fails_midway_says_what_it_wrote_before(string tool, string wrote)
    {
        // No file system takes a name this long, and no check of the call's paths looks at their length.
        var tooLong = $"src/{new string('x', 300)}.txt";
        var (repo, result) = await Run(async bench =>
        {
            var answer = await bench.Call(tool, "src/existing.txt", "src/first.txt", "src/folder/a.txt", tooLong);

            Assert.False(answer.Refused, answer.Text);
            Assert.Null(answer.ExitCode);
            Assert.StartsWith($"{tool} could not be carried out: ", answer.Text);
            Assert.EndsWith($"{wrote} before it: src/first.txt.", answer.Text);
        });
        using var _ = repo;

        Assert.Equal(ToolCallFinished.Failed, Assert.Single(repo.Events(result.TaskId).OfType<ToolCallFinished>()).End);
        Assert.True(repo.BranchHas(result.TaskBranch, "src/first.txt"));
        Assert.Equal(tool == CopyFiles.Copy, repo.BranchHas(result.TaskBranch, "src/existing.txt"));
    }

    [Fact]
    public async Task A_move_that_takes_the_last_entry_of_a_folder_takes_it_and_each_folder_above_left_empty()
    {
        var (repo, _) = await Run(async bench =>
        {
            bench.Write("src/one/deep/file.txt", "one");
            bench.Write("src/two/deep/file.txt", "two");

            await Done(bench, CopyFiles.Move, "src/one/deep/file.txt", "src/moved.txt", "src/two/deep", "src/folder/two");

            Assert.False(Directory.Exists(bench.Full("src/one")));
            Assert.False(Directory.Exists(bench.Full("src/two")));
            Assert.True(Directory.Exists(bench.Full("src")));
            // What stood there is gone, so its path is a target again.
            await Done(bench, CopyFiles.Copy, "src/art", "src/one");
        });
        repo.Dispose();
    }

    [Fact]
    public async Task A_copy_can_be_edited_and_listed_and_a_moved_file_is_listed_only_where_it_went()
    {
        var (repo, result) = await Run(async bench =>
        {
            await Done(bench, CopyFiles.Copy, "src/existing.txt", "src/copy.txt", "src/art", "src/copied");
            await Done(bench, "edit_file", "src/copy.txt", "existing", "changed");
            await Done(bench, "edit_file", "src/copied/deep/b.txt", "art b", "new b");

            await Done(bench, CopyFiles.Move, "src/existing.txt", "src/moved.txt");
            var listed = (await bench.Call("list_files", "src/")).Text;
            Assert.Contains("src/copy.txt", listed);
            Assert.Contains("src/moved.txt", listed);
            Assert.DoesNotContain("src/existing.txt", listed);
            await Done(bench, "edit_file", "src/moved.txt", "existing", "moved");

            // Back where it was: a path that left the list joins it again.
            await Done(bench, CopyFiles.Move, "src/moved.txt", "src/existing.txt");
            await Done(bench, "edit_file", "src/existing.txt", "moved", "returned");
        });
        using var _ = repo;

        Assert.Equal("changed", repo.Show(result.TaskBranch, "src/copy.txt"));
        Assert.Equal("new b", repo.Show(result.TaskBranch, "src/copied/deep/b.txt"));
        Assert.Equal("returned", repo.Show(result.TaskBranch, "src/existing.txt"));
        Assert.False(repo.BranchHas(result.TaskBranch, "src/moved.txt"));
    }

    [Fact]
    public async Task A_call_writes_at_most_two_hundred_files_counted_over_all_its_pairs()
    {
        var (repo, _) = await Run(async bench =>
        {
            for (var i = 0; i < 101; i++)
            {
                bench.Write($"src/one/{i}.txt", "x");
            }

            for (var i = 0; i < 100; i++)
            {
                bench.Write($"src/two/{i}.txt", "x");
            }

            await Refused(bench, CopyFiles.Copy, "would write 201 files", "src/one", "src/c1", "src/two", "src/c2");
            await Refused(bench, CopyFiles.Move, "would write 201 files", "src/one", "src/c1", "src/two", "src/c2");
            File.Delete(bench.Full("src/two/0.txt"));
            Assert.Contains("Copied 200 files", await Done(bench, CopyFiles.Copy, "src/one", "src/c1", "src/two", "src/c2"));
        });
        repo.Dispose();
    }

    [Fact]
    public async Task The_log_holds_every_pair_of_a_call()
    {
        var pairs = Enumerable.Range(1, CopyFiles.MostPairs).SelectMany(i => new[] { "src/existing.txt", $"src/c{i}.txt" }).ToArray();
        var (repo, result) = await Run(bench => Done(bench, CopyFiles.Copy, pairs));
        using var _ = repo;

        var events = repo.Events(result.TaskId);
        var started = Assert.Single(events.OfType<ToolCallStarted>());
        Assert.Equal(CopyFiles.Copy, started.Tool);
        Assert.Equal(CopyFiles.MostPairs, started.Select.Count);
        Assert.Equal("src/existing.txt → src/c50.txt", started.Select[^1]);
        Assert.Equal(0, Assert.Single(events.OfType<ToolCallFinished>()).ExitCode);
    }

    private static SalonConfig LeavingConfig => DefaultConfig with { Tools = new ToolsConfig { Test = new ToolCommand { Command = "leave" } } };

    /// <summary>A test tool whose command does <paramref name="does"/> to the working copy.</summary>
    private static SimulatedChecks Leaving(Action<string> does)
    {
        var checks = new SimulatedChecks();
        checks.Table.Does("leave", does);
        return checks;
    }

    private static SimulatedChecks LeavingAFile() => Leaving(folder =>
    {
        var left = Path.Combine(folder, "src", "art", "left.txt");
        File.WriteAllText(left, "left\n");
        File.SetLastWriteTimeUtc(left, Then);
    });

    [Fact]
    public async Task A_file_as_a_command_left_it_is_neither_copied_nor_moved()
    {
        var (repo, result) = await Run(async bench =>
        {
            await bench.Call("test");
            foreach (var tool in new[] { CopyFiles.Copy, CopyFiles.Move })
            {
                await Refused(bench, tool, "as a command left it", "src/art/left.txt", "src/taken.txt");
                await Refused(bench, tool, "as a command left it", "src/art", "src/taken");
            }

            await Done(bench, DeleteFiles.Tool, "src/art/left.txt");
        }, LeavingConfig, LeavingAFile());
        using var _ = repo;

        Assert.False(repo.BranchHas(result.TaskBranch, "src/taken.txt"));
        Assert.Equal(TaskOutcome.AwaitingGate, result.Outcome);
    }

    /// <summary>A copy keeps the time of its source, so it can have the size and time of the file the command left.</summary>
    [Theory]
    [InlineData(CopyFiles.Copy)]
    [InlineData(CopyFiles.Move)]
    public async Task A_path_written_over_what_a_command_left_is_the_agents_even_with_the_same_size_and_time(string tool)
    {
        var (repo, result) = await Run(async bench =>
        {
            await bench.Call("test");
            // Taken away without salon's tools, so that only the call under test can end the command's claim on the path.
            File.Delete(bench.Full("src/art/left.txt"));
            bench.Write("src/mine.txt", "mine\n");
            File.SetLastWriteTimeUtc(bench.Full("src/mine.txt"), Then);

            await Done(bench, tool, "src/mine.txt", "src/art/left.txt");
            Assert.Equal(Then, File.GetLastWriteTimeUtc(bench.Full("src/art/left.txt")));
            await Done(bench, CopyFiles.Copy, "src/art/left.txt", "src/further.txt");
        }, LeavingConfig, LeavingAFile());
        using var _ = repo;

        Assert.Empty(repo.Events(result.TaskId).OfType<ScopeViolation>());
        Assert.Equal("mine", repo.Show(result.TaskBranch, "src/art/left.txt"));
    }

    [Fact]
    public async Task A_path_edit_file_writes_is_the_agents_even_with_the_size_and_time_a_command_left()
    {
        var (repo, result) = await Run(async bench =>
        {
            await bench.Call("test");
            File.Delete(bench.Full("src/art/left.txt"));

            await Done(bench, "edit_file", "src/art/left.txt", "", "mine\n");
            File.SetLastWriteTimeUtc(bench.Full("src/art/left.txt"), Then);
        }, LeavingConfig, LeavingAFile());
        using var _ = repo;

        Assert.Empty(repo.Events(result.TaskId).OfType<ScopeViolation>());
        Assert.Equal("mine", repo.Show(result.TaskBranch, "src/art/left.txt"));
    }

    /// <summary>A file a command removed is as the command left it while it is missing, whoever removed it last.</summary>
    [Theory]
    [InlineData(DeleteFiles.Tool)]
    [InlineData(CopyFiles.Move)]
    public async Task A_path_a_tool_removes_is_the_agents_removal_although_a_command_removed_it_before(string tool)
    {
        var (repo, result) = await Run(async bench =>
        {
            await bench.Call("test");
            bench.Write("src/existing.txt", "written again\n");

            await Done(bench, tool, tool == CopyFiles.Move ? ["src/existing.txt", "src/moved.txt"] : ["src/existing.txt"]);
        }, LeavingConfig, Leaving(folder => File.Delete(Path.Combine(folder, "src", "existing.txt"))));
        using var _ = repo;

        Assert.Empty(repo.Events(result.TaskId).OfType<ScopeViolation>());
        Assert.False(repo.BranchHas(result.TaskBranch, "src/existing.txt"));
        Assert.Equal(TaskOutcome.AwaitingGate, result.Outcome);
    }
}
