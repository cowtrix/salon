using System.Diagnostics;
using Salon.Core;
using Salon.Engine;
using Salon.Providers.Fake;
using static Salon.Engine.Tests.TestRepo;

namespace Salon.Engine.Tests;

/// <summary>Declining, merging, tagging and starting, where git's own state or configuration gets in the way.</summary>
[Trait("Tier", "process")]
public class ReviewFixTests
{
    private static Workflow Direct => Templates.Load("direct");

    private static TestRepo RepoWithIgnoreRules()
    {
        var repo = new TestRepo();
        File.Copy(Path.Combine(AppContext.BaseDirectory, "Fixtures", "salon.gitignore"), Path.Combine(repo.Root, "docs", "salon", ".gitignore"));
        repo.Commit("ignore run state");
        return repo;
    }

    private static string Head(TestRepo repo) => repo.Git("rev-parse", "HEAD");

    private static async Task<(Driver Driver, TaskResult Task)> AtGate(TestRepo repo)
    {
        var driver = repo.Driver(new FakeProvider(Script(Passing)));
        return (driver, await driver.StartAsync(Direct, new TaskOptions()));
    }

    private static async Task<(Driver Driver, TaskResult Task)> ApprovedHeld(TestRepo repo)
    {
        var (driver, task) = await AtGate(repo);
        repo.Git("checkout", "--quiet", "--detach");
        await driver.DecideAsync(task.TaskId, approve: true);
        repo.Git("checkout", "--quiet", "main");
        Assert.Single(repo.Events(task.TaskId).OfType<MergeHeld>());
        return (driver, task);
    }

    private static void CommitFile(TestRepo repo, string path, string content, string message)
    {
        repo.Write(path, content);
        repo.Git("add", path);
        repo.Git("commit", "--quiet", "--message", message);
    }

    private static string GitFile(TestRepo repo, string name) => Path.GetFullPath(repo.Git("rev-parse", "--git-path", name), repo.Root);

    private static string CliPath()
    {
        var beside = Path.Combine(AppContext.BaseDirectory, "salon.dll");
        if (File.Exists(Path.ChangeExtension(beside, ".runtimeconfig.json")))
        {
            return beside;
        }

        var output = new DirectoryInfo(AppContext.BaseDirectory.TrimEnd(Path.DirectorySeparatorChar));
        var root = output.Parent!.Parent!.Parent!.Parent!.Parent!.FullName;
        return Path.Combine(root, "src", "Salon.Cli", "bin", output.Parent.Name, output.Name, "salon.dll");
    }

    private static (int ExitCode, string Output) Salon(TestRepo repo, params string[] arguments)
    {
        var info = new ProcessStartInfo("dotnet") { WorkingDirectory = repo.Root, RedirectStandardOutput = true, RedirectStandardError = true, UseShellExecute = false };
        info.Environment["SALON_HOME"] = Path.Combine(repo.Root, ".git", "salon-home");
        info.ArgumentList.Add(CliPath());
        foreach (var argument in arguments)
        {
            info.ArgumentList.Add(argument);
        }

        using var process = Process.Start(info)!;
        var error = process.StandardError.ReadToEndAsync();
        var output = process.StandardOutput.ReadToEnd();
        process.WaitForExit();
        return (process.ExitCode, output + error.Result);
    }

    private static string StartByCli(TestRepo repo)
    {
        var script = Path.Combine(repo.Root, ".git", "fake-script.json");
        File.WriteAllText(script, Script(Passing).ToJson());
        var started = Salon(repo, "task", "direct", "--provider", "fake", "--script", script);
        return started.Output.Split((char)10).First(l => l.StartsWith("task ", StringComparison.Ordinal)).Split(' ')[1].TrimEnd(':');
    }

    [Fact]
    public void Abandoning_a_task_whose_merge_was_held_says_declined_and_offers_no_merge()
    {
        using var repo = RepoWithIgnoreRules();
        var id = StartByCli(repo);
        repo.Git("checkout", "--quiet", "--detach");
        Salon(repo, "decide", id, "approve");
        repo.Git("checkout", "--quiet", "main");
        Assert.Single(repo.Events(id).OfType<MergeHeld>());

        var result = Salon(repo, "abandon", id);

        Assert.Contains($"task {id}: Declined (it was Approved)", result.Output);
        Assert.DoesNotContain("salon merge", result.Output);
        Assert.DoesNotContain("merged into", result.Output);
    }

    [Fact]
    public void Abandoning_a_task_at_its_gate_says_declined()
    {
        using var repo = RepoWithIgnoreRules();
        var id = StartByCli(repo);

        var result = Salon(repo, "abandon", id);

        Assert.Contains($"task {id}: Declined (it was Escalated)", result.Output);
        Assert.DoesNotContain("salon merge", result.Output);
    }

    [Theory]
    [InlineData("--no-commit")]
    [InlineData("--squash")]
    public async Task Merge_options_set_for_the_branch_do_not_leave_the_merge_unmade(string option)
    {
        using var repo = RepoWithIgnoreRules();
        repo.Git("config", "branch.main.mergeOptions", option);
        var (driver, task) = await AtGate(repo);

        var result = await driver.DecideAsync(task.TaskId, approve: true);

        Assert.True(result.Merge!.Done);
        Assert.Single(repo.Events(task.TaskId).OfType<Merged>());
        Assert.Empty(repo.Events(task.TaskId).OfType<MergeHeld>());
        Assert.Equal(0, repo.TryGit("merge-base", "--is-ancestor", repo.Git("rev-parse", task.TaskBranch), "HEAD").ExitCode);
        Assert.False(File.Exists(GitFile(repo, "MERGE_HEAD")));
        Assert.False(File.Exists(GitFile(repo, "SQUASH_MSG")));
        Assert.Empty(repo.StatusBesidesCatalogue());
        Assert.Empty(repo.Git("diff", "--cached", "--name-only"));
    }

    [Fact]
    public async Task A_branch_merged_by_hand_is_found_merged_even_with_another_merge_under_way()
    {
        using var repo = RepoWithIgnoreRules();
        var (driver, task) = await ApprovedHeld(repo);
        repo.Git("merge", "--no-edit", task.TaskBranch);
        repo.Git("checkout", "--quiet", "-b", "other", "HEAD~1");
        CommitFile(repo, "README.md", "readme, the other way\n", "other readme");
        repo.Git("checkout", "--quiet", "main");
        CommitFile(repo, "README.md", "readme, on main\n", "main readme");
        Assert.NotEqual(0, repo.TryGit("merge", "other").ExitCode);
        var marker = File.ReadAllBytes(GitFile(repo, "MERGE_HEAD"));
        var unmerged = repo.Git("ls-files", "--unmerged", "--stage");
        var head = Head(repo);

        var result = await driver.MergeAsync(task.TaskId);

        Assert.True(result.Merge!.Done);
        Assert.Single(repo.Events(task.TaskId).OfType<Merged>());
        Assert.Equal(marker, File.ReadAllBytes(GitFile(repo, "MERGE_HEAD")));
        Assert.Equal(unmerged, repo.Git("ls-files", "--unmerged", "--stage"));
        Assert.Equal(head, Head(repo));
    }

    [Fact]
    public async Task A_sequencer_folder_holds_the_merge()
    {
        using var repo = RepoWithIgnoreRules();
        var (driver, task) = await ApprovedHeld(repo);
        Directory.CreateDirectory(GitFile(repo, "sequencer"));
        var head = Head(repo);

        var result = await driver.MergeAsync(task.TaskId);

        Assert.False(result.Merge!.Done);
        Assert.Contains("under way", repo.Events(task.TaskId).OfType<MergeHeld>().Last().Reason);
        Assert.Empty(repo.Events(task.TaskId).OfType<Merged>());
        Assert.Equal(head, Head(repo));
        Assert.True(Directory.Exists(GitFile(repo, "sequencer")));
    }

    [Fact]
    public async Task A_tag_on_another_commit_is_not_moved_and_the_branch_is_tagged_with_a_number()
    {
        using var repo = RepoWithIgnoreRules();
        var (driver, task) = await AtGate(repo);
        var head = repo.Git("rev-parse", task.TaskBranch);
        var name = $"salon/rejected/{task.TaskBranch}";
        var other = Head(repo);
        repo.Git("tag", name, other);

        await driver.DecideAsync(task.TaskId, approve: false);

        Assert.Equal(other, repo.Git("rev-parse", $"refs/tags/{name}"));
        Assert.Equal(head, repo.Git("rev-parse", $"refs/tags/{name}-2"));
        var tagged = Assert.Single(repo.Events(task.TaskId).OfType<BranchTagged>());
        Assert.Equal(($"{name}-2", head), (tagged.Tag, tagged.Commit));

        var events = repo.Events(task.TaskId).Count;
        await repo.Driver(new FakeProvider(Script(Passing))).ResumeAsync(task.TaskId);

        Assert.Equal(events, repo.Events(task.TaskId).Count);
        Assert.Equal(2, repo.Tags().Length);
    }

    [Theory]
    [InlineData("tst")]
    [InlineData("tst/tk-1")]
    public async Task A_branch_in_the_way_of_the_task_branch_stops_the_start_and_leaves_no_folder(string existing)
    {
        using var repo = RepoWithIgnoreRules();
        repo.Git("branch", existing);
        var driver = repo.Driver(new FakeProvider(Script(Passing)));

        var refused = await Assert.ThrowsAsync<SalonSetupException>(() => driver.StartAsync(Direct, new TaskOptions()));

        Assert.Equal(SetupError.TaskExists, refused.Error);
        Assert.Contains("tst/tk-1", refused.Message);
        Assert.Empty(Directory.Exists(repo.TasksDirectory) ? Directory.GetDirectories(repo.TasksDirectory) : []);
    }

    [Fact]
    public async Task Declining_at_the_final_gate_writes_a_summary_that_lists_it_and_leaves_the_branch_where_it_was()
    {
        using var repo = RepoWithIgnoreRules();
        var (driver, task) = await AtGate(repo);
        var head = repo.Git("rev-parse", task.TaskBranch);

        await driver.GiveUpAsync(task.TaskId, "not wanted");

        var summary = Path.Combine(task.TaskDirectory, "summary.md");
        Assert.True(File.Exists(summary));
        Assert.Contains("declined the task: not wanted", File.ReadAllText(summary));
        Assert.Equal(head, repo.Git("rev-parse", task.TaskBranch));
    }

    [Fact]
    public async Task Declining_a_held_merge_moves_nothing_and_writes_no_summary_commit()
    {
        using var repo = RepoWithIgnoreRules();
        var (driver, task) = await ApprovedHeld(repo);
        var head = repo.Git("rev-parse", task.TaskBranch);
        var summaries = repo.Events(task.TaskId).OfType<SummaryRecorded>().Count();

        await driver.GiveUpAsync(task.TaskId, "not wanted");

        Assert.Equal(head, repo.Git("rev-parse", task.TaskBranch));
        Assert.Equal(summaries, repo.Events(task.TaskId).OfType<SummaryRecorded>().Count());
    }

    [Fact]
    public async Task A_decline_at_the_gate_with_no_user_name_has_no_dangling_by()
    {
        using var repo = RepoWithIgnoreRules();
        repo.Git("config", "user.name", "");
        var (driver, task) = await AtGate(repo);

        await driver.GiveUpAsync(task.TaskId);

        var escalated = repo.Events(task.TaskId).OfType<Escalated>().Last();
        Assert.Equal("Declined at the gate.", escalated.Reason);
    }

    [Fact]
    public async Task Merging_a_task_that_is_refused_never_calls_Driving()
    {
        using var repo = RepoWithIgnoreRules();
        var (driver, task) = await AtGate(repo);
        var called = false;
        driver.Driving = (_, _) => called = true;

        await Assert.ThrowsAsync<SalonSetupException>(() => driver.MergeAsync(task.TaskId));
        Assert.False(called);

        var (declinedDriver, declined) = await ApprovedHeld(repo);
        declinedDriver.Driving = (_, _) => called = true;
        await declinedDriver.GiveUpAsync(declined.TaskId);
        called = false;

        await Assert.ThrowsAsync<SalonSetupException>(() => declinedDriver.MergeAsync(declined.TaskId));
        Assert.False(called);
    }
}
