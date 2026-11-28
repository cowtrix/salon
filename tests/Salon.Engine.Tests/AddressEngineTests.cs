using System.Diagnostics;
using System.Text.Json;
using Salon.Core;
using Salon.Engine;
using Salon.Providers.Fake;
using static Salon.Engine.Tests.TestRepo;

namespace Salon.Engine.Tests;

[Trait("Tier", "process")]
public class TaskAddressStartTests
{
    private static readonly Workflow Direct = Templates.Load("direct");

    private static Task<TaskResult> Start(TestRepo repo, string? id = null) =>
        repo.Driver(new FakeProvider(Script(Passing))).StartAsync(Direct, new TaskOptions { TaskId = id });

    private static string StartedAddress(TestRepo repo, string taskId) =>
        Assert.IsType<TaskStarted>(repo.Events(taskId)[0]).Address!;

    private string CatalogueOf(TestRepo repo) => Path.Combine(repo.Root, "docs", "salon", "catalogue.json");

    [Fact]
    public async Task A_started_task_has_the_next_TK_address_in_its_task_file_and_its_event()
    {
        using var repo = new TestRepo();

        var first = await Start(repo);
        var second = await Start(repo, "second");

        Assert.Equal("TST-TK-1", StartedAddress(repo, first.TaskId));
        Assert.Equal("TST-TK-2", StartedAddress(repo, "second"));
        Assert.Equal("TST-TK-1", Driver.ReadTaskInfo(repo.Root, first.TaskId).Address);
        Assert.Equal("TST-TK-2", Driver.ReadTaskInfo(repo.Root, second.TaskId).Address);
        Assert.Contains("\"address\": \"TST-TK-1\"", File.ReadAllText(Path.Combine(repo.TasksDirectory, first.TaskId, "task.json")).Replace("\":\"", "\": \""));
        Assert.Equal("TST-TK-2", TaskState.Fold(repo.Events("second")).Address);
        var catalogue = JsonDocument.Parse(File.ReadAllText(CatalogueOf(repo))).RootElement;
        Assert.Equal("TST", catalogue.GetProperty("prefix").GetString());
        Assert.Equal(3, catalogue.GetProperty("next").GetProperty("TK").GetInt64());
    }

    [Fact]
    public async Task The_prefix_comes_from_the_settings_when_set_and_else_from_the_repository_folders_name()
    {
        using var named = new TestRepo(DefaultConfig with { Prefix = "ABC" });
        using var unnamed = new TestRepo(DefaultConfig with { Prefix = null });

        var a = await Start(named);
        var b = await Start(unnamed);

        Assert.Equal("ABC-TK-1", StartedAddress(named, a.TaskId));
        var expected = Addresses.PrefixFor(null, Path.GetFileName(unnamed.Root));
        Assert.Equal(Path.GetFileName(unnamed.Root)[..3].ToUpperInvariant(), expected);
        Assert.Equal($"{expected}-TK-1", StartedAddress(unnamed, b.TaskId));
    }

    [Fact]
    public async Task A_started_task_leaves_the_catalogue_uncommitted_and_nothing_else_new_in_the_repository()
    {
        using var repo = new TestRepo();

        await Start(repo);

        Assert.Contains("?? docs/salon/catalogue.json", repo.Status());
        Assert.All(repo.StatusBesidesCatalogue(), l => Assert.StartsWith("?? docs/salon/tasks/", l));
        Assert.False(repo.BranchHas("HEAD", "docs/salon/catalogue.json"));
    }

    [Fact]
    public async Task An_old_task_without_an_address_folds_to_none_and_does_not_hold_the_numbers_back()
    {
        using var repo = new TestRepo();
        var old = await Start(repo, "old");
        File.Delete(CatalogueOf(repo));
        File.Delete(CatalogueFixtures.MarkOf(repo.Root));
        var taskFile = Path.Combine(repo.TasksDirectory, "old", "task.json");
        File.WriteAllText(taskFile, string.Join('\n', File.ReadAllLines(taskFile).Where(l => !l.Contains("\"address\"", StringComparison.OrdinalIgnoreCase))));
        var log = Path.Combine(repo.TasksDirectory, "old", "events.jsonl");
        File.WriteAllText(log, File.ReadAllText(log).Replace("\"address\":\"TST-TK-1\",", "", StringComparison.Ordinal).Replace("tst/tk-1", "salon/old", StringComparison.Ordinal));
        File.WriteAllText(taskFile, File.ReadAllText(taskFile).Replace("tst/tk-1", "salon/old", StringComparison.Ordinal));
        repo.Git("branch", "--move", "tst/tk-1", "salon/old");

        var archive = new TaskArchive(repo.Root);
        var view = TaskView.Build(old.TaskId, archive.Workflow(old.TaskId), archive.Events(old.TaskId).ReadAll());
        var fresh = await Start(repo, "fresh");

        Assert.Null(view.Address);
        Assert.Equal("old", view.Reference);
        Assert.Equal("TST-TK-1", StartedAddress(repo, fresh.TaskId));
    }

    [Fact]
    public async Task Two_tasks_started_at_the_same_moment_get_different_addresses()
    {
        using var repo = new TestRepo();

        var results = await Task.WhenAll(
            Task.Run(() => Start(repo, "left")),
            Task.Run(() => Start(repo, "right")));

        var addresses = new[] { StartedAddress(repo, "left"), StartedAddress(repo, "right") };
        Assert.Equal(["TST-TK-1", "TST-TK-2"], addresses.Order());
        Assert.All(results, r => Assert.Equal(TaskOutcome.AwaitingGate, r.Outcome));
    }

    [Fact]
    public async Task Starts_from_separate_drivers_at_once_never_share_an_address()
    {
        using var repo = new TestRepo();

        await Task.WhenAll(Enumerable.Range(0, 4).Select(i => Task.Run(() => Start(repo, $"t{i}"))));

        var addresses = Enumerable.Range(0, 4).Select(i => StartedAddress(repo, $"t{i}")).ToList();
        Assert.Equal(4, addresses.Distinct().Count());
        Assert.Equal(["TST-TK-1", "TST-TK-2", "TST-TK-3", "TST-TK-4"], addresses.Order());
    }

    [Fact]
    public async Task Deleting_the_catalogue_between_two_starts_does_not_reuse_a_number()
    {
        using var repo = new TestRepo();
        await Start(repo, "a");
        await Start(repo, "b");
        File.Delete(CatalogueOf(repo));

        await Start(repo, "c");

        Assert.Equal("TST-TK-3", StartedAddress(repo, "c"));
    }

    [Fact]
    public async Task A_catalogue_put_back_to_an_older_state_is_passed_by_the_tasks_own_files()
    {
        using var repo = new TestRepo();
        await Start(repo, "a");
        await Start(repo, "b");
        File.WriteAllText(CatalogueOf(repo), """{ "prefix": "TST", "next": { "TK": 2 } }""");

        await Start(repo, "c");

        Assert.Equal("TST-TK-3", StartedAddress(repo, "c"));
    }

    [Fact]
    public async Task Tasks_of_another_prefix_do_not_hold_back_the_numbers_of_a_new_one()
    {
        using var repo = new TestRepo();
        await Start(repo, "a");
        await Start(repo, "b");
        File.Delete(CatalogueOf(repo));
        repo.WriteConfig(DefaultConfig with { Prefix = "NEW" });

        await Start(repo, "c");

        Assert.Equal("NEW-TK-1", StartedAddress(repo, "c"));
    }

    [Fact]
    public async Task A_task_id_that_is_an_address_is_refused_as_not_usable_and_nothing_is_left()
    {
        using var repo = new TestRepo();

        foreach (var id in new[] { "TST-TK-9", "TST-TK-0009", "ABC-ZZ-1" })
        {
            var e = await Assert.ThrowsAsync<SalonSetupException>(() => Start(repo, id));
            Assert.Equal(SetupError.InvalidTaskId, e.Error);
            Assert.Contains("not a usable task id", e.Message);
        }

        Assert.False(File.Exists(CatalogueOf(repo)));
        Assert.False(Directory.Exists(repo.TasksDirectory));
        Assert.Empty(repo.SalonBranches());
    }

    [Fact]
    public async Task A_task_id_that_only_resembles_an_address_is_still_usable()
    {
        using var repo = new TestRepo();

        var result = await Start(repo, "tst-tk-9");

        Assert.Equal("tst-tk-9", result.TaskId);
    }

    [Fact]
    public async Task A_start_of_an_id_that_exists_is_refused_before_a_number_is_given()
    {
        using var repo = new TestRepo();
        await Start(repo, "t");

        var e = await Assert.ThrowsAsync<SalonSetupException>(() => Start(repo, "t"));
        await Start(repo, "u");

        Assert.Equal(SetupError.TaskExists, e.Error);
        Assert.Equal("TST-TK-2", StartedAddress(repo, "u"));
    }

    [Fact]
    public async Task A_catalogue_that_cannot_be_read_refuses_the_start_and_leaves_no_folder_branch_worktree_or_lock()
    {
        using var repo = new TestRepo();
        Directory.CreateDirectory(Path.GetDirectoryName(CatalogueOf(repo))!);
        File.WriteAllText(CatalogueOf(repo), "not json");

        var e = await Assert.ThrowsAsync<SalonSetupException>(() => Start(repo, "t"));

        Assert.Contains("catalogue", e.Message, StringComparison.OrdinalIgnoreCase);
        Assert.False(Directory.Exists(Path.Combine(repo.TasksDirectory, "t")));
        Assert.Empty(repo.SalonBranches());
        Assert.Equal(1, repo.WorktreeCount());
        Assert.Equal("not json", File.ReadAllText(CatalogueOf(repo)));

        File.WriteAllText(CatalogueOf(repo), """{ "prefix": "TST", "next": { "TK": 5 } }""");
        var retried = await Start(repo, "t");
        Assert.Equal("TST-TK-5", StartedAddress(repo, retried.TaskId));
    }

    [Fact]
    public async Task A_catalogue_of_another_prefix_refuses_the_start_and_leaves_nothing()
    {
        using var repo = new TestRepo();
        await Start(repo, "a");
        repo.WriteConfig(DefaultConfig with { Prefix = "NEW" });
        repo.Commit("new prefix");

        var e = await Assert.ThrowsAsync<SalonSetupException>(() => Start(repo, "b"));

        Assert.Contains("TST", e.Message);
        Assert.Contains("NEW", e.Message);
        Assert.False(Directory.Exists(Path.Combine(repo.TasksDirectory, "b")));
        Assert.Equal(["tst/tk-1"], repo.SalonBranches());
    }

    [Fact]
    public async Task A_start_that_fails_after_a_number_was_given_leaves_nothing_and_does_not_give_the_number_again()
    {
        using var repo = new TestRepo();
        repo.Git("branch", "tst/tk-1");

        await Assert.ThrowsAnyAsync<Exception>(() => Start(repo, "blocked"));

        Assert.False(Directory.Exists(Path.Combine(repo.TasksDirectory, "blocked")));
        Assert.Equal(["tst/tk-1"], repo.SalonBranches());
        Assert.Equal(1, repo.WorktreeCount());
        var next = await Start(repo, "free");
        Assert.Equal("TST-TK-2", StartedAddress(repo, next.TaskId));
    }

    [Fact]
    public async Task A_read_only_catalogue_refuses_the_start_and_leaves_nothing()
    {
        using var repo = new TestRepo();
        await Start(repo, "a");
        File.SetAttributes(CatalogueOf(repo), FileAttributes.ReadOnly);
        try
        {
            var e = await Assert.ThrowsAsync<SalonSetupException>(() => Start(repo, "b"));

            Assert.Contains("catalogue", e.Message, StringComparison.OrdinalIgnoreCase);
            Assert.False(Directory.Exists(Path.Combine(repo.TasksDirectory, "b")));
            Assert.Equal(["tst/tk-1"], repo.SalonBranches());
        }
        finally
        {
            File.SetAttributes(CatalogueOf(repo), FileAttributes.Normal);
        }
    }

    [Fact]
    public async Task A_repository_with_no_tasks_folder_yet_starts_and_makes_the_catalogue()
    {
        using var repo = new TestRepo();
        Assert.False(Directory.Exists(Path.Combine(repo.Root, "docs", "salon", "tasks")));

        var result = await Start(repo);

        Assert.Equal("TST-TK-1", StartedAddress(repo, result.TaskId));
    }

    [Theory]
    [InlineData("docs/salon/catalogue.json")]
    [InlineData("docs/salon/salon.json")]
    public async Task A_step_that_changes_a_protected_file_is_refused_as_a_scope_violation(string path)
    {
        using var repo = new TestRepo();
        var attempt = new FakeAttempt { Files = { ["src/ok.txt"] = "pass", [path] = """{ "prefix": "ZZZ", "next": { "TK": 1 } }""" } };

        var result = await repo.Driver(new FakeProvider(Script(attempt))).StartAsync(Direct, new TaskOptions());

        var violation = Assert.Single(repo.Events(result.TaskId).OfType<ScopeViolation>());
        Assert.Equal([path], violation.Paths);
        Assert.Equal(TaskOutcome.Escalated, result.Outcome);
        Assert.False(repo.BranchHas(result.TaskBranch, "src/ok.txt"));
        Assert.Equal(repo.Git("rev-parse", "HEAD"), repo.Git("rev-parse", result.TaskBranch));
    }

    [Fact]
    public async Task A_step_that_rewrites_the_catalogue_in_its_worktree_does_not_change_the_one_in_the_main_checkout()
    {
        using var repo = new TestRepo();
        var first = await Start(repo, "a");
        var before = File.ReadAllText(CatalogueOf(repo));
        var attempt = new FakeAttempt { Files = { ["src/ok.txt"] = "pass", ["docs/salon/catalogue.json"] = "{}" } };

        await repo.Driver(new FakeProvider(Script(attempt))).StartAsync(Direct, new TaskOptions { TaskId = "b" });

        Assert.Equal("TST-TK-2", StartedAddress(repo, "b"));
        Assert.Contains("\"TK\": 3", File.ReadAllText(CatalogueOf(repo)));
        Assert.NotEqual(before, File.ReadAllText(CatalogueOf(repo)));
        Assert.Equal(TaskOutcome.AwaitingGate, first.Outcome);
    }
}

[Trait("Tier", "process")]
public class TaskAddressCliTests
{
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

    private static string WriteScript(TestRepo repo, FakeScript script)
    {
        var path = Path.Combine(repo.Root, ".git", "fake-script.json");
        File.WriteAllText(path, script.ToJson());
        return path;
    }

    private static string TaskIdFrom(string output) =>
        output.Split('\n').First(l => l.StartsWith("task ", StringComparison.Ordinal)).Split(' ')[1].TrimEnd(':');

    private static string Start(TestRepo repo, string workflow, FakeScript script, params string[] more) =>
        TaskIdFrom(Salon(repo, ["task", workflow, "--provider", "fake", "--script", WriteScript(repo, script), .. more]).Output);

    [Theory]
    [InlineData("TST-TK-1")]
    [InlineData("TST-TK-0001")]
    public void Decide_given_an_address_acts_on_that_task(string address)
    {
        using var repo = new TestRepo();
        var first = Start(repo, "direct", Script(Passing));
        var second = Start(repo, "direct", Script(Passing));

        var decide = Salon(repo, "decide", address, "approve");

        Assert.Equal(0, decide.ExitCode);
        Assert.Contains("Approved", decide.Output);
        Assert.Single(repo.Events(first).OfType<GateDecided>());
        Assert.Empty(repo.Events(second).OfType<GateDecided>());
    }

    [Fact]
    public void Decide_to_reject_and_to_revise_take_an_address_too()
    {
        using var repo = new TestRepo();
        var first = Start(repo, "direct", Script(Passing));
        var second = Start(repo, "direct", Script(Passing));

        var rejected = Salon(repo, "decide", "TST-TK-2", "reject", "--reason", "no");
        var revised = Salon(repo, "decide", "TST-TK-1", "revise", "--reason", "smaller");

        Assert.Equal(0, revised.ExitCode);
        Assert.Single(repo.Events(first).OfType<GateSentBack>());
        Assert.Equal("no", Assert.Single(repo.Events(second).OfType<GateDecided>()).Reason);
        Assert.NotEqual(1, rejected.ExitCode);
    }

    [Fact]
    public void Resume_given_an_address_goes_on_with_that_task()
    {
        using var repo = new TestRepo();
        Start(repo, "direct", Script(Passing));

        var resume = Salon(repo, "resume", "TST-TK-1");

        Assert.Equal(0, resume.ExitCode);
        Assert.Contains("AwaitingGate", resume.Output);
    }

    [Fact]
    public void Retry_and_abandon_given_an_address_act_on_that_task_and_not_another()
    {
        using var repo = new TestRepo();
        var first = Start(repo, "reviewed", Script(Failing));
        var second = Start(repo, "reviewed", Script(Failing));

        var retried = Salon(repo, "retry", "TST-TK-2", "--note", "again");
        var gaveUp = Salon(repo, "abandon", "TST-TK-0001", "--reason", "enough");

        Assert.Equal(2, retried.ExitCode);
        Assert.Equal("again", Assert.Single(repo.Events(second).OfType<Retried>()).Note);
        Assert.Empty(repo.Events(first).OfType<Retried>());
        Assert.Equal(2, gaveUp.ExitCode);
        Assert.Equal("enough", Assert.Single(repo.Events(first).OfType<GivenUp>()).Reason);
        Assert.Empty(repo.Events(second).OfType<GivenUp>());
    }

    [Fact]
    public void Budget_given_an_address_raises_that_tasks_budget()
    {
        using var repo = new TestRepo();
        Start(repo, "direct", Script(Passing with { InputTokens = 500 }), "--budget", "100");

        var raised = Salon(repo, "budget", "TST-TK-1", "1000");

        Assert.Equal(0, raised.ExitCode);
        Assert.Contains("AwaitingGate", raised.Output);
    }

    [Theory]
    [InlineData("TST-TK-99", "TST-TK-99")]
    [InlineData("TST-TK-0099", "TST-TK-99")]
    [InlineData("OTH-TK-1", "OTH-TK-1")]
    [InlineData("TST-ST-1", "TST-ST-1")]
    public void An_address_no_task_has_is_refused_by_name_with_a_failing_exit_code_for_every_move(string given, string shown)
    {
        using var repo = new TestRepo();
        var taskId = Start(repo, "direct", Script(Passing));
        var before = repo.Events(taskId).Count;
        var moves = new[]
        {
            new[] { "decide", given, "approve" },
            new[] { "resume", given },
            new[] { "retry", given },
            new[] { "budget", given, "100" },
            new[] { "abandon", given },
        };

        foreach (var move in moves)
        {
            var result = Salon(repo, move);

            Assert.Equal(4, result.ExitCode);
            Assert.Contains($"No task of this repository has the address {shown}.", result.Output);
        }

        Assert.Equal(before, repo.Events(taskId).Count);
    }

    [Fact]
    public void A_dated_id_still_works_beside_an_address()
    {
        using var repo = new TestRepo();
        var taskId = Start(repo, "direct", Script(Passing));

        var decide = Salon(repo, "decide", taskId, "approve");

        Assert.Equal(0, decide.ExitCode);
        Assert.Contains("Approved", decide.Output);
    }

    [Fact]
    public void An_address_is_resolved_with_detached_too_and_the_task_is_driven_by_its_id()
    {
        using var repo = new TestRepo();
        var taskId = Start(repo, "direct", Script(Passing));

        var decide = Salon(repo, "--detached", "decide", "TST-TK-1", "approve");

        Assert.Equal(0, decide.ExitCode);
        Assert.Contains($"driving {taskId}", decide.Output);
        Assert.Single(repo.Events(taskId).OfType<GateDecided>());
        Assert.Contains($"decide {taskId} approve", File.ReadAllText(Path.Combine(repo.TasksDirectory, taskId, "driver.out")));
    }

    [Fact]
    public void An_unknown_address_with_detached_is_refused_too()
    {
        using var repo = new TestRepo();
        Start(repo, "direct", Script(Passing));

        var decide = Salon(repo, "--detached", "decide", "TST-TK-99", "approve");

        Assert.Equal(4, decide.ExitCode);
        Assert.Contains("No task of this repository has the address TST-TK-99.", decide.Output);
    }

    [Fact]
    public void The_usage_says_a_task_is_named_by_its_id_or_its_address()
    {
        using var repo = new TestRepo();

        var shown = Salon(repo, "decide", "r", "maybe");

        Assert.Equal(1, shown.ExitCode);
        Assert.Contains("A task is named by its id or by its address, such as SAL-TK-7.", shown.Output);
    }
}

[Trait("Tier", "process")]
public class DeskAddressTests
{
    [Fact]
    public async Task Lists_and_statuses_show_the_address_where_a_task_has_one()
    {
        using var desk = new DeskFixture();
        await desk.Start("first-task", Passing, description: "write it");

        var list = await desk.Call(Desk.ListTasks);
        var status = await desk.Call(Desk.TaskStatus, "TST-TK-1");

        Assert.StartsWith("- `TST-TK-1` write it", list);
        Assert.DoesNotContain("first-task", list);
        Assert.StartsWith("Task `TST-TK-1`", status);
    }

    [Theory]
    [InlineData("TST-TK-1")]
    [InlineData("TST-TK-0001")]
    [InlineData(" TST-TK-1 ")]
    [InlineData("first-task")]
    public async Task Task_status_takes_the_address_padded_or_not_or_the_id(string given)
    {
        using var desk = new DeskFixture();
        await desk.Start("first-task", Passing, description: "write it");
        await desk.Start("second-task", Passing, description: "another");

        var result = await desk.Result(Desk.TaskStatus, given);

        Assert.False(result.Refused, result.Text);
        Assert.StartsWith("Task `TST-TK-1`", result.Text);
        Assert.Contains("write it", result.Text);
    }

    [Theory]
    [InlineData("TST-TK-9")]
    [InlineData("tst-tk-1")]
    [InlineData("OTH-TK-1")]
    public async Task Task_status_refuses_an_address_no_task_has(string given)
    {
        using var desk = new DeskFixture();
        await desk.Start("first-task", Passing);

        var result = await desk.Result(Desk.TaskStatus, given);

        Assert.True(result.Refused);
        Assert.Equal($"Refused: There is no task '{given}' in this repository.", result.Text);
    }

    [Theory]
    [InlineData("after:TST-TK-1")]
    [InlineData("after:TST-TK-0001")]
    [InlineData("after:first-task")]
    public async Task A_proposal_to_run_after_a_task_takes_its_address_or_its_id(string where)
    {
        using var desk = new DeskFixture();
        await desk.Start("first-task", Passing);

        var result = await desk.Result(Desk.ProposeTask, DeskFixture.Propose(where: where));

        Assert.False(result.Refused, result.Text);
        Assert.Equal(where, Assert.Single(desk.State.Proposals).Asked.Where);
    }

    [Theory]
    [InlineData("after:TST-TK-2")]
    [InlineData("after:OTH-TK-1")]
    [InlineData("after:tst-tk-1")]
    [InlineData("after:TST-TK-")]
    public async Task A_proposal_to_run_after_an_address_no_task_has_is_refused(string where)
    {
        using var desk = new DeskFixture();
        await desk.Start("first-task", Passing);

        var result = await desk.Result(Desk.ProposeTask, DeskFixture.Propose(where: where));

        Assert.True(result.Refused);
        Assert.Contains("Say where it should run", result.Text);
        Assert.Empty(desk.State.Proposals);
    }

    [Fact]
    public async Task A_report_of_a_finished_task_names_it_by_its_address()
    {
        using var desk = new DeskFixture();
        await desk.Start("first-task", Passing);
        await desk.Repo.Driver(new FakeProvider(Script(Passing))).DecideAsync("first-task", approve: true);

        desk.Room.ReportTasks(desk.Host);

        Assert.StartsWith("Task `TST-TK-1`: approved, and merged into `main`.", Assert.Single(desk.State.Lines).Text);
        Assert.Equal([("first-task", "approved, and merged into `main`")], desk.State.Reported.Select(r => (r.TaskId, r.Standing)));
    }

    [Fact]
    public async Task An_old_task_with_no_address_is_listed_and_found_by_its_id()
    {
        using var desk = new DeskFixture();
        await desk.Start("old", Passing, description: "before");
        var log = Path.Combine(desk.Repo.TasksDirectory, "old", "events.jsonl");
        File.WriteAllText(log, File.ReadAllText(log).Replace("\"address\":\"TST-TK-1\",", "", StringComparison.Ordinal));

        var list = await desk.Call(Desk.ListTasks);
        var status = await desk.Result(Desk.TaskStatus, "old");

        Assert.StartsWith("- `old` before", list);
        Assert.False(status.Refused, status.Text);
        Assert.StartsWith("Task `old`", status.Text);
    }
}
