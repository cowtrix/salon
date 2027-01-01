using System.Runtime.CompilerServices;
using Salon.Core;
using Salon.Engine;
using Salon.Providers;
using Salon.Providers.Fake;
using static Salon.Engine.Tests.SimulatedTestRepo;

namespace Salon.Engine.Tests;

public class ToolsTests
{
    private static readonly Workflow Direct = Templates.Load("direct");
    private static readonly Workflow Reviewed = Templates.Load("reviewed");

    // Only ends a hung test.
    private static readonly TimeSpan Hung = TimeSpan.FromMinutes(5);

    private static FakeToolCall Call(string tool, params string[] select) => new() { Tool = tool, Select = [.. select] };

    private static FakeAttempt Calling(FakeAttempt attempt, params FakeToolCall[] calls) => attempt with { ToolCalls = [.. calls] };

    private static SalonConfig WithTest(string command) =>
        DefaultConfig with { Tools = new ToolsConfig { Test = new ToolCommand { Command = command } } };

    private static List<string> Texts(IEnumerable<TaskEvent> events) =>
        events.OfType<AgentOutput>().Where(o => o.Kind == "text").Select(o => o.Text).ToList();

    private static Driver Driven(
        SimulatedTestRepo repo, IAgentProvider provider, SimulatedChecks? checks = null, IToolServer? toolServer = null)
    {
        var driver = repo.Driver(provider, toolServer: toolServer);
        driver.Commands = checks ?? new SimulatedChecks();
        return driver;
    }

    [Fact]
    public async Task An_author_builds_and_tests_and_both_calls_are_in_the_log_with_their_output()
    {
        using var repo = new SimulatedTestRepo(DefaultConfig with
        {
            Checks = new Dictionary<string, string> { ["build"] = "compile", ["test"] = PassingTest },
        });
        var checks = new SimulatedChecks();
        checks.Table.Answers("compile", 0, "compiled it");
        var provider = new FakeProvider(Script(Calling(Passing, Call("build"), Call("test"))));

        var result = await Driven(repo, provider, checks).StartAsync(Direct, new TaskOptions());

        var events = repo.Events(result.TaskId);
        var started = events.OfType<ToolCallStarted>().ToList();
        var finished = events.OfType<ToolCallFinished>().ToList();
        Assert.Equal(["build", "test"], started.Select(s => s.Tool));
        Assert.Equal(started.Select(s => s.Seq), finished.Select(f => f.Call));
        Assert.All(finished, f => Assert.Equal(("implement", 1, 0, ToolCallFinished.Completed), (f.StepId, f.Attempt, f.ExitCode, f.End)));
        Assert.Contains("compiled it", finished[0].Output);
        Assert.Contains(Texts(events), t => t.StartsWith("fake: build said: build exited with code 0 after ", StringComparison.Ordinal) && t.Contains("compiled it"));
        Assert.Equal(TaskOutcome.AwaitingGate, result.Outcome);
        Assert.Contains("- implement attempt 1: `build` 1, `test` 1", SummaryWriter.Write(events, Templates.Load("reviewed"), new SalonConfig()));
    }

    [Fact]
    public async Task A_failing_test_is_reported_to_the_agent_and_does_not_fail_the_step()
    {
        using var repo = new SimulatedTestRepo();
        var provider = new FakeProvider(Script(Calling(Failing, Call("test"))));

        var result = await Driven(repo, provider).StartAsync(Direct, new TaskOptions());

        var events = repo.Events(result.TaskId);
        Assert.NotEqual(0, Assert.Single(events.OfType<ToolCallFinished>()).ExitCode);
        Assert.Contains(Texts(events), t => t.Contains("test exited with code 1"));
        Assert.True(events.OfType<StepFinished>().First(f => f.StepId == "implement").Succeeded);
    }

    [Fact]
    public async Task The_prompt_names_the_tools_and_a_step_is_handed_them()
    {
        using var repo = new SimulatedTestRepo();
        var provider = new FakeProvider(Script(Passing));

        await Driven(repo, provider).StartAsync(Reviewed, new TaskOptions());

        Assert.All(provider.Requests, request =>
        {
            Assert.Equal(request.StepId == "implement" ? [DeleteFiles.Tool, CopyFiles.Copy, CopyFiles.Move, "build", "test", "report", "name_task", "cannot_do", "describe_change", LeaveFollowUp.Tool, "send_report", "report_friction", .. BoardTools.All] : ["build", "test", "report", "send_report", "report_friction"], request.Tools!.Names);
            Assert.Null(request.ToolEndpoint);
            Assert.Contains("## Running things", request.Prompt);
            Assert.Contains("- `build`", request.Prompt);
            Assert.Contains("- `test`", request.Prompt);
        });
        Assert.Contains(provider.Requests, r => r.Kind == AgentStepKind.Verify);
    }

    [Fact]
    public async Task A_project_with_no_commands_offers_no_tools_and_the_prompt_says_so()
    {
        using var repo = new SimulatedTestRepo(DefaultConfig with { Checks = new Dictionary<string, string> { ["lint"] = "echo ok" } });
        // The workflow names only salon's own check of the plans, which run_check does not run.
        var workflow = Direct with { Steps = [.. Direct.Steps.Select(s => s.Kind == StepKind.Check ? s with { Checks = [Plans.CheckName] } : s)] };
        var provider = new FakeProvider(Script(Calling(Passing, Call("build"))));

        var result = await Driven(repo, provider).StartAsync(workflow, new TaskOptions());

        Assert.Equal([DeleteFiles.Tool, CopyFiles.Copy, CopyFiles.Move, "name_task", "cannot_do", "describe_change", LeaveFollowUp.Tool, "send_report", "report_friction", .. BoardTools.All], provider.Requests[0].Tools!.Names);
        Assert.Contains("## Running things", provider.Requests[0].Prompt);
        Assert.DoesNotContain("- `build`", provider.Requests[0].Prompt);
        Assert.DoesNotContain("- `test`", provider.Requests[0].Prompt);
        Assert.Contains(Texts(repo.Events(result.TaskId)), t => t.StartsWith("fake: build said:", StringComparison.Ordinal) && !t.Contains("exited with code"));
    }

    [Fact]
    public async Task A_call_is_refused_while_a_file_outside_the_scope_is_changed_and_nothing_runs()
    {
        using var repo = new SimulatedTestRepo(WithTest("leave-ran"));
        var attempt = new FakeAttempt { Files = { ["src/ok.txt"] = "pass", ["README.md"] = "intruder" } };

        var result = await Driven(repo, new FakeProvider(Script(Calling(attempt, Call("test"))))).StartAsync(Direct, new TaskOptions());

        var events = repo.Events(result.TaskId);
        var refused = Assert.Single(events.OfType<ToolCallRefused>());
        Assert.Contains("outside where this step may write: README.md", refused.Reason);
        Assert.Empty(events.OfType<ToolCallStarted>());
        Assert.Equal(["README.md"], Assert.Single(events.OfType<FilesPutBack>()).Paths);
        Assert.Equal("readme", repo.Show(result.TaskBranch, "README.md"));
    }

    [Fact]
    public async Task A_verifier_that_has_changed_nothing_may_call_and_one_that_has_may_not()
    {
        using var clean = new SimulatedTestRepo();
        var cleanScript = Script(Passing);
        cleanScript.Steps["review"] = [Calling(new FakeAttempt(), Call("test"))];
        using var dirty = new SimulatedTestRepo();
        var dirtyScript = Script(Passing);
        dirtyScript.Steps["review"] = [Calling(Writes("src/probe.txt", "x"), Call("test"))];

        var allowed = await Driven(clean, new FakeProvider(cleanScript)).StartAsync(Reviewed, new TaskOptions());
        var refused = await Driven(dirty, new FakeProvider(dirtyScript)).StartAsync(Reviewed, new TaskOptions());

        Assert.Equal(0, Assert.Single(clean.Events(allowed.TaskId).OfType<ToolCallFinished>()).ExitCode);
        Assert.Equal(TaskOutcome.AwaitingGate, allowed.Outcome);
        var refusal = dirty.Events(refused.TaskId).OfType<ToolCallRefused>().First();
        Assert.Equal("review", refusal.StepId);
        Assert.Contains("This step may not change files, and these have changed: src/probe.txt", refusal.Reason);
        Assert.Empty(dirty.Events(refused.TaskId).OfType<ToolCallStarted>());
    }

    [Theory]
    [InlineData("shell", "There is no tool called 'shell'.")]
    [InlineData("test", "has not configured test selection")]
    public async Task A_call_salon_cannot_plan_is_refused_and_recorded(string tool, string reason)
    {
        using var repo = new SimulatedTestRepo();

        var result = await Driven(repo, new FakeProvider(Script(Calling(Passing, Call(tool, "Some.Test"))))).StartAsync(Direct, new TaskOptions());

        var events = repo.Events(result.TaskId);
        var refused = Assert.Single(events.OfType<ToolCallRefused>());
        Assert.Equal((tool, "Some.Test"), (refused.Tool, Assert.Single(refused.Select)));
        Assert.Contains(reason, refused.Reason);
        Assert.Empty(events.OfType<ToolCallStarted>());
        Assert.Contains($"- implement attempt 1: none carried out, 1 refused", SummaryWriter.Write(events, Templates.Load("reviewed"), new SalonConfig()));
    }

    [Fact]
    public async Task Selected_tests_reach_the_command_line_through_the_projects_template()
    {
        var config = DefaultConfig with
        {
            Tools = new ToolsConfig { Test = new ToolCommand { Selected = "echo selected {selection}", Each = "N~{name}", Join = "|" } },
        };
        using var repo = new SimulatedTestRepo(config);
        var checks = new SimulatedChecks();
        checks.Table.AnswersMatching("^echo selected ", 0, "ran the selected");

        var result = await Driven(repo, new FakeProvider(Script(Calling(Passing, Call("test", "A.B", "C_d")))), checks).StartAsync(Direct, new TaskOptions());

        var events = repo.Events(result.TaskId);
        Assert.Equal(["A.B", "C_d"], Assert.Single(events.OfType<ToolCallStarted>()).Select);
        Assert.Contains("selected", Assert.Single(events.OfType<ToolCallFinished>()).Output);
        Assert.Contains("N~A.B|N~C_d", Assert.Single(checks.Table.CommandLines, l => l.StartsWith("echo selected ", StringComparison.Ordinal)));
    }

    private static SalonConfig Limited(int? limit = 3) => DefaultConfig with
    {
        Tools = new ToolsConfig { Test = new ToolCommand { Selected = "echo selected {selection}", Listing = "echo list {selection}", Limit = limit } },
    };

    private static string Listed(int tests) =>
        "Build succeeded.\nThe following Tests are available:\n" + string.Concat(Enumerable.Range(1, tests).Select(i => $"    A.Test{i}\n"));

    [Fact]
    public async Task A_call_without_names_is_refused_where_the_project_can_select_and_nothing_runs()
    {
        using var repo = new SimulatedTestRepo(Limited());
        var checks = new SimulatedChecks();

        var result = await Driven(repo, new FakeProvider(Script(Calling(Passing, Call("test")))), checks).StartAsync(Direct, new TaskOptions());

        var events = repo.Events(result.TaskId);
        Assert.Contains("Name the tests you added and those your change may have broken", Assert.Single(events.OfType<ToolCallRefused>()).Reason);
        Assert.Empty(events.OfType<ToolCallStarted>());
        Assert.DoesNotContain(checks.Table.CommandLines, l => l.StartsWith("echo selected ", StringComparison.Ordinal) || l.StartsWith("echo list ", StringComparison.Ordinal));
    }

    [Fact]
    public async Task A_selection_that_matches_more_tests_than_the_limit_is_refused_with_the_count_and_does_not_run()
    {
        using var repo = new SimulatedTestRepo(Limited(3));
        var checks = new SimulatedChecks();
        checks.Table.AnswersMatching("^echo list ", 0, Listed(5));

        var result = await Driven(repo, new FakeProvider(Script(Calling(Passing, Call("test", "Tests")))), checks).StartAsync(Direct, new TaskOptions());

        var answer = Assert.Single(Texts(repo.Events(result.TaskId)), t => t.StartsWith("fake: test said:", StringComparison.Ordinal));
        Assert.Contains("matches 5 tests, and one call may run at most 3", answer);
        Assert.DoesNotContain(checks.Table.CommandLines, l => l.StartsWith("echo selected ", StringComparison.Ordinal));
    }

    [Fact]
    public async Task A_selection_within_the_limit_runs_and_one_that_cannot_be_counted_runs_with_a_note()
    {
        using var counted = new SimulatedTestRepo(Limited(3));
        var countedChecks = new SimulatedChecks();
        countedChecks.Table.AnswersMatching("^echo list ", 0, Listed(3));
        countedChecks.Table.AnswersMatching("^echo selected ", 0, "ran it");
        using var uncounted = new SimulatedTestRepo(Limited(3));
        var uncountedChecks = new SimulatedChecks();
        uncountedChecks.Table.AnswersMatching("^echo list ", 1, "error CS1002: ; expected");
        uncountedChecks.Table.AnswersMatching("^echo selected ", 0, "ran it");

        var first = await Driven(counted, new FakeProvider(Script(Calling(Passing, Call("test", "A")))), countedChecks).StartAsync(Direct, new TaskOptions());
        var second = await Driven(uncounted, new FakeProvider(Script(Calling(Passing, Call("test", "A")))), uncountedChecks).StartAsync(Direct, new TaskOptions());

        var within = Assert.Single(Texts(counted.Events(first.TaskId)), t => t.StartsWith("fake: test said:", StringComparison.Ordinal));
        Assert.Contains("ran it", within);
        Assert.DoesNotContain("could not be counted", within);
        var unknown = Assert.Single(Texts(uncounted.Events(second.TaskId)), t => t.StartsWith("fake: test said:", StringComparison.Ordinal));
        Assert.Contains("ran it", unknown);
        Assert.Contains("could not be counted", unknown);
    }

    [Theory]
    [InlineData("The following Tests are available:\n    A.One\n    A.Two\n\nTest Run Successful.\n", 2)]
    [InlineData("The following Tests are available:\r\n    A.One\r\nThe following Tests are available:\r\n    B.One\r\n    B.Two\r\n", 3)]
    [InlineData("The following Tests are available:\n", 0)]
    [InlineData("No test matches the given testcase filter `FullyQualifiedName~Nope`.\n", null)]
    public void A_listing_is_counted_by_the_indented_lines_under_each_opening_line_and_is_uncounted_without_one(string output, int? expected)
    {
        Assert.Equal(expected, ToolCommands.Counted(Limited(), output));
    }

    [Theory]
    [InlineData(0, "limit is a number of tests from 1")]
    [InlineData(null, "needs tools.test.selected, and must contain {selection} exactly once")]
    public void A_limit_needs_a_listing_that_holds_the_selection(int? limit, string reason)
    {
        var config = DefaultConfig with
        {
            Tools = new ToolsConfig { Test = new ToolCommand { Selected = "x {selection}", Listing = limit is null ? "x" : "x {selection}", Limit = limit ?? 1 } },
        };
        Assert.Contains(reason, ToolCommands.Problem(config));
        Assert.Contains("needs tools.test.listing", ToolCommands.Problem(config with { Tools = new ToolsConfig { Test = new ToolCommand { Selected = "x {selection}", Limit = 1 } } }));
    }

    [Fact]
    public async Task The_answer_to_a_filtered_selection_says_so_even_where_nothing_was_left_to_run()
    {
        var config = DefaultConfig with
        {
            Tools = new ToolsConfig { Test = new ToolCommand { Selected = "echo selected {selection}", Within = "T!=slow&({selection})" } },
        };
        using var repo = new SimulatedTestRepo(config);
        var checks = new SimulatedChecks();
        checks.Table.AnswersMatching("^echo selected ", 0, "No test matches the given testcase filter.");
        var everyTier = Call("test", "A", ToolCommands.EveryTier);

        var result = await Driven(repo, new FakeProvider(Script(Calling(Passing, Call("test", "A"), everyTier))), checks).StartAsync(Direct, new TaskOptions());

        var answers = Texts(repo.Events(result.TaskId)).Where(t => t.StartsWith("fake: test said:", StringComparison.Ordinal)).ToList();
        Assert.Equal(2, answers.Count);
        Assert.Contains("did not run: it has not passed", answers[0]);
        Assert.DoesNotContain("did not run", answers[1]);
        var lines = checks.Table.CommandLines.Where(l => l.StartsWith("echo selected ", StringComparison.Ordinal)).ToList();
        Assert.Contains("T!=slow&(A)", lines[0]);
        Assert.DoesNotContain("T!=slow", lines[1]);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task The_prompt_says_a_selection_is_filtered_only_where_the_project_filters_it(bool filtered)
    {
        var config = DefaultConfig with
        {
            Tools = new ToolsConfig { Test = new ToolCommand { Selected = "echo {selection}", Within = filtered ? "T!=slow&({selection})" : null } },
        };
        using var repo = new SimulatedTestRepo(config);
        var provider = new FakeProvider(Script(Passing));

        await Driven(repo, provider).StartAsync(Direct, new TaskOptions());

        Assert.Equal(filtered, provider.Requests[0].Prompt.Contains("`everyTier`", StringComparison.Ordinal));
    }

    [Fact]
    public async Task A_file_a_command_leaves_is_put_back_and_the_rest_of_the_authors_work_is_committed()
    {
        using var repo = new SimulatedTestRepo(WithTest("leave"));
        var checks = new SimulatedChecks();
        checks.Table.Does("leave", folder =>
        {
            File.WriteAllText(Path.Combine(folder, "src", "left.txt"), "left\n");
            File.WriteAllText(Path.Combine(folder, "README.md"), "built\n");
            // The command's own ignore rule hides its last file until the rule is put back.
            File.AppendAllText(Path.Combine(folder, ".gitignore"), "\n*.gen\n");
            File.WriteAllText(Path.Combine(folder, "src", "made.gen"), "made\n");
        });
        var provider = new Scripted(async (request, _) =>
        {
            File.WriteAllText(Path.Combine(request.WorkingDirectory, "src", "ok.txt"), "pass");
            await request.Tools!.CallAsync("test", [], CancellationToken.None);
            // Outside the scope, and the author's own.
            File.WriteAllText(Path.Combine(request.WorkingDirectory, "notes.md"), "mine\n");
        });

        var result = await Driven(repo, provider, checks).StartAsync(Reviewed, new TaskOptions());

        Assert.Equal(TaskOutcome.AwaitingGate, result.Outcome);
        var events = repo.Events(result.TaskId);
        Assert.Empty(events.OfType<ScopeViolation>());
        var put = Assert.Single(events.OfType<FilesPutBack>());
        string[] byCommand = [".gitignore", "README.md", "src/left.txt", "src/made.gen"];
        Assert.Equal(byCommand, put.ByCommand.Order(StringComparer.Ordinal));
        Assert.Equal([".gitignore", "README.md", "notes.md", "src/left.txt", "src/made.gen"], put.Paths.Order(StringComparer.Ordinal));
        Assert.Equal("pass", repo.Show(result.TaskBranch, "src/ok.txt"));
        Assert.Equal("readme", repo.Show(result.TaskBranch, "README.md"));
        Assert.All(["notes.md", "src/left.txt", "src/made.gen"], path => Assert.False(repo.BranchHas(result.TaskBranch, path)));

        // The reviewer is told of each file once, under why it was put back.
        var told = provider.Requests.First(r => r.StepId == "review").Prompt.Split('\n');
        var authors = Assert.Single(told, l => l.Contains("notes.md", StringComparison.Ordinal));
        var commands = Assert.Single(told, l => l.Contains("src/left.txt", StringComparison.Ordinal));
        Assert.DoesNotContain("README.md", authors);
        Assert.Contains("README.md", commands);
    }

    [Theory]
    // The command takes the author's write back, so git sees no change at the path.
    [InlineData("write", "src/folder/a.txt", "a\n", 1)]
    // The first command's rewrite must not make the second look harmless.
    [InlineData("write", "src/new.txt", "built\n", 2)]
    [InlineData("delete", "src/folder/a.txt", "made\n", 1)]
    [InlineData("nothing", "docs/salon/roles/made.md", "made\n", 1)]
    [InlineData("nothing", "docs/salon/plans/TST-PL-3-a-plan.md", "made\n", 1)]
    [InlineData("copy to", "src/copied.txt", "built\n", 1)]
    [InlineData("move to", "src/moved.txt", "built\n", 1)]
    [InlineData("move away", "src/folder/a.txt", "made\n", 1)]
    public async Task A_command_over_what_may_not_be_put_back_alone_still_ends_the_attempt(string authorDoes, string path, string written, int calls)
    {
        var runs = 0;
        var checks = new SimulatedChecks();
        checks.Table.Does("leave", folder =>
        {
            var full = Path.Combine(folder, path);
            Directory.CreateDirectory(Path.GetDirectoryName(full)!);
            File.WriteAllText(full, string.Concat(Enumerable.Repeat(written, ++runs)));
        });

        var (repo, result) = await CopyToolTests.Run(async bench =>
        {
            if (authorDoes == "write")
            {
                bench.Write(path, "mine\n");
            }
            else if (authorDoes == "delete")
            {
                await bench.Call(DeleteFiles.Tool, path);
            }
            else if (authorDoes == "copy to")
            {
                await bench.Call(CopyFiles.Copy, "src/folder/a.txt", path);
            }
            else if (authorDoes == "move to")
            {
                await bench.Call(CopyFiles.Move, "src/folder/a.txt", path);
            }
            else if (authorDoes == "move away")
            {
                await bench.Call(CopyFiles.Move, path, "src/moved.txt");
            }

            for (var i = 0; i < calls; i++)
            {
                await bench.Call("test");
            }
        }, WithTest("leave"), checks, builds: ["TST-PL-3a"]);
        using var _ = repo;

        var events = repo.Events(result.TaskId);
        Assert.Equal([path], events.OfType<ScopeViolation>().First().Paths);
        var finished = events.OfType<StepFinished>().First();
        Assert.False(finished.Succeeded);
        Assert.Contains($"left {path}", finished.Result);
        Assert.Empty(events.OfType<FilesPutBack>());
        Assert.False(repo.BranchHas(result.TaskBranch, "src/ok.txt"));
    }

    [Fact]
    public async Task A_new_file_the_author_deleted_and_commands_made_again_is_only_put_back()
    {
        var runs = 0;
        var checks = new SimulatedChecks();
        checks.Table.Does("leave", folder =>
            File.WriteAllText(Path.Combine(folder, "src", "new.txt"), string.Concat(Enumerable.Repeat("made\n", ++runs))));

        var (repo, result) = await CopyToolTests.Run(async bench =>
        {
            bench.Write("src/new.txt", "mine\n");
            await bench.Call(DeleteFiles.Tool, "src/new.txt");
            await bench.Call("test");
            await bench.Call("test");
        }, WithTest("leave"), checks);
        using var _ = repo;

        var events = repo.Events(result.TaskId);
        Assert.Equal(TaskOutcome.AwaitingGate, result.Outcome);
        Assert.Equal(["src/new.txt"], Assert.Single(events.OfType<FilesPutBack>()).ByCommand);
        Assert.False(repo.BranchHas(result.TaskBranch, "src/new.txt"));
        Assert.True(repo.BranchHas(result.TaskBranch, "src/ok.txt"));
    }

    /// <summary>The simulation reads the ignore file at the top only, so the author's scope takes it in.</summary>
    private static Workflow WithIgnoreFileInScope => Direct with
    {
        Steps = [.. Direct.Steps.Select(s => s.Kind == StepKind.Author ? s with { WriteScope = [.. s.WriteScope, ".gitignore"] } : s)],
    };

    [Fact]
    public async Task A_file_of_the_authors_that_a_command_rewrote_and_the_author_then_ignored_ends_nothing()
    {
        var checks = new SimulatedChecks();
        checks.Table.Does("leave", folder => File.WriteAllText(Path.Combine(folder, "src", "out.txt"), "built\n"));

        var (repo, result) = await CopyToolTests.Run(async bench =>
        {
            bench.Write("src/out.txt", "mine\n");
            await bench.Call("test");
            File.AppendAllText(bench.Full(".gitignore"), "src/out.txt\n");
        }, WithTest("leave"), checks, WithIgnoreFileInScope);
        using var _ = repo;

        Assert.Equal(TaskOutcome.AwaitingGate, result.Outcome);
        Assert.False(repo.BranchHas(result.TaskBranch, "src/out.txt"));
        Assert.True(repo.BranchHas(result.TaskBranch, "src/ok.txt"));
    }

    /// <summary>The lines of the warning an answer begins with; none where it does not begin with one.</summary>
    private static string[] Warning(ToolCallResult answer) =>
        answer.Text.StartsWith("WARNING: ", StringComparison.Ordinal) ? answer.Text.Split("\n\n")[0].Split('\n') : [];

    [Theory]
    [InlineData("ignored", false, false)]
    // The command rewrote the author's file, which is another way into the warning.
    [InlineData("ignored", true, false)]
    [InlineData("removed", false, false)]
    [InlineData("written again", false, true)]
    // As the warning advises, of a file the command made and of one of the author's that it rewrote.
    [InlineData("made again", false, true)]
    [InlineData("made again", true, true)]
    public async Task Every_command_warns_of_a_left_file_until_it_is_ignored_removed_or_written_again(string how, bool authorsFirst, bool kept)
    {
        var runs = 0;
        var checks = new SimulatedChecks();
        checks.Table.Does("leave", folder =>
        {
            if (runs++ == 0)
            {
                File.WriteAllText(Path.Combine(folder, "src", "left.txt"), "built\n");
            }
        });

        var (repo, result) = await CopyToolTests.Run(async bench =>
        {
            if (authorsFirst)
            {
                Assert.False((await bench.Call("edit_file", "src/left.txt", "", "mine\n")).Refused);
            }

            var first = await bench.Call("test");
            var later = await bench.Call("test");
            if (how == "ignored")
            {
                File.AppendAllText(bench.Full(".gitignore"), "src/left.txt\n");
            }

            if (how is "removed" or "made again")
            {
                await bench.Call(DeleteFiles.Tool, "src/left.txt");
            }

            if (how == "written again")
            {
                bench.Write("src/left.txt", "mine again\n");
            }

            if (how == "made again")
            {
                var made = await bench.Call("edit_file", "src/left.txt", "", "mine again\n");
                Assert.False(made.Refused, made.Text);
            }

            var after = await bench.Call("test");

            Assert.Contains("src/left.txt", Warning(first)[0]);
            Assert.Equal(Warning(first), Warning(later));
            Assert.DoesNotContain("WARNING", after.Text);
        }, WithTest("leave"), checks, WithIgnoreFileInScope);
        using var _ = repo;

        Assert.Equal(TaskOutcome.AwaitingGate, result.Outcome);
        Assert.Empty(repo.Events(result.TaskId).OfType<FilesPutBack>());
        Assert.Equal(kept, repo.BranchHas(result.TaskBranch, "src/left.txt"));
    }

    [Fact]
    public async Task The_warning_is_no_longer_for_many_files_than_for_few()
    {
        static async Task<string[]> Warned(int files)
        {
            var checks = new SimulatedChecks();
            checks.Table.Does("leave", folder =>
            {
                for (var i = 0; i < files; i++)
                {
                    File.WriteAllText(Path.Combine(folder, "src", $"made{i:00}.txt"), "made\n");
                }
            });
            string[] warning = [];
            var (repo, _) = await CopyToolTests.Run(async bench => warning = Warning(await bench.Call("test")), WithTest("leave"), checks);
            using var _ = repo;
            return warning;
        }

        var few = await Warned(6);
        var many = await Warned(40);

        Assert.Equal(few.Length, many.Length);
        Assert.Contains("40 files", many[0]);
        Assert.Contains("src/made04.txt and 35 more", many[0]);
        Assert.DoesNotContain("made05", string.Join('\n', many));
    }

    [Fact]
    public async Task A_warning_of_a_rewritten_file_says_the_attempt_is_discarded_and_names_it_before_the_rest()
    {
        var checks = new SimulatedChecks();
        checks.Table.Does("leave", folder =>
        {
            foreach (var name in new[] { "a", "b", "c", "d", "e", "f", "z-mine" })
            {
                File.WriteAllText(Path.Combine(folder, "src", $"{name}.txt"), "built\n");
            }
        });

        var (repo, _) = await CopyToolTests.Run(async bench =>
        {
            bench.Write("src/z-mine.txt", "mine\n");

            var warning = Warning(await bench.Call("test"));

            Assert.Contains("will be discarded", warning[0]);
            Assert.Contains("src/z-mine.txt", warning[0]);
            Assert.DoesNotContain("src/a.txt", warning[0]);
            // Five paths in all, the one that ends the attempt among them.
            Assert.Contains("src/d.txt and 2 more", warning[1]);
            Assert.Contains("`delete`", warning[^1]);
        }, WithTest("leave"), checks);
        using var _ = repo;
    }

    [Fact]
    public async Task A_file_of_the_authors_that_a_command_removed_can_be_made_again()
    {
        var runs = 0;
        var checks = new SimulatedChecks();
        checks.Table.Does("leave", folder =>
        {
            if (runs++ == 0)
            {
                File.Delete(Path.Combine(folder, "src", "mine.txt"));
            }
        });

        var (repo, result) = await CopyToolTests.Run(async bench =>
        {
            await bench.Call("edit_file", "src/mine.txt", "", "mine\n");
            var warned = await bench.Call("test");

            var made = await bench.Call("edit_file", "src/mine.txt", "", "mine again\n");

            Assert.Contains("will be discarded", Warning(warned)[0]);
            Assert.False(made.Refused, made.Text);
            Assert.Empty(Warning(await bench.Call("test")));
        }, WithTest("leave"), checks);
        using var _ = repo;

        Assert.Equal(TaskOutcome.AwaitingGate, result.Outcome);
        Assert.True(repo.BranchHas(result.TaskBranch, "src/mine.txt"));
    }

    [Fact]
    public async Task A_warning_of_a_protected_file_advises_nothing_that_salon_would_refuse()
    {
        var checks = new SimulatedChecks();
        checks.Table.Does("leave", folder =>
        {
            Directory.CreateDirectory(Path.Combine(folder, "docs", "salon", "roles"));
            File.WriteAllText(Path.Combine(folder, "docs", "salon", "roles", "made.md"), "made\n");
        });

        var (repo, _) = await CopyToolTests.Run(async bench =>
        {
            var warning = string.Join('\n', Warning(await bench.Call("test")));

            Assert.Contains("will be discarded", warning);
            Assert.Contains("docs/salon/roles/made.md", warning);
            Assert.DoesNotContain("again", warning);
            Assert.DoesNotContain("`delete`", warning);
        }, WithTest("leave"), checks);
        using var _ = repo;
    }

    [Fact]
    public async Task Where_a_protected_file_is_left_beside_another_the_way_to_keep_is_said_of_the_other_alone()
    {
        var checks = new SimulatedChecks();
        checks.Table.Does("leave", folder =>
        {
            Directory.CreateDirectory(Path.Combine(folder, "docs", "salon", "roles"));
            File.WriteAllText(Path.Combine(folder, "docs", "salon", "roles", "made.md"), "made\n");
            File.WriteAllText(Path.Combine(folder, "src", "left.txt"), "built\n");
        });

        var (repo, _) = await CopyToolTests.Run(async bench =>
        {
            var warning = Warning(await bench.Call("test"));

            Assert.Contains("To keep one of the other files, remove it with `delete`", warning[^1]);
        }, WithTest("leave"), checks);
        using var _ = repo;
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task The_warning_advises_gitignore_only_to_a_step_that_may_write_it(bool may)
    {
        var checks = new SimulatedChecks();
        checks.Table.Does("leave", folder => File.WriteAllText(Path.Combine(folder, "src", "left.txt"), "left\n"));

        var (repo, _) = await CopyToolTests.Run(async bench =>
        {
            var warning = string.Join('\n', Warning(await bench.Call("test")));

            Assert.Contains("`delete`", warning);
            Assert.Equal(may, warning.Contains(".gitignore", StringComparison.Ordinal));
        }, WithTest("leave"), checks, may ? WithIgnoreFileInScope : Direct);
        using var _ = repo;
    }

    [Fact]
    public async Task A_commands_own_ignore_rule_does_not_hide_that_it_rewrote_the_authors_file()
    {
        var runs = 0;
        var checks = new SimulatedChecks();
        checks.Table.Does("leave", folder =>
        {
            if (++runs == 1)
            {
                File.AppendAllText(Path.Combine(folder, ".gitignore"), "\n*.gen\n");
            }
            else
            {
                File.WriteAllText(Path.Combine(folder, "src", "a.gen"), "built\n");
            }
        });

        var (repo, result) = await CopyToolTests.Run(async bench =>
        {
            // Written before the command's rule, which no file tool of salon's would write under.
            await bench.Call("edit_file", "src/a.gen", "", "mine\n");
            await bench.Call("test");
            await bench.Call("test");
        }, WithTest("leave"), checks, WithIgnoreFileInScope);
        using var _ = repo;

        var events = repo.Events(result.TaskId);
        Assert.Equal(["src/a.gen"], events.OfType<ScopeViolation>().First().Paths);
        Assert.False(events.OfType<StepFinished>().First().Succeeded);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task What_a_command_wrote_is_put_back_although_its_call_was_refused_or_failed(bool overLimit)
    {
        var config = overLimit
            ? DefaultConfig with { Tools = new ToolsConfig { Test = new ToolCommand { Selected = "echo {selection}", Listing = "leave {selection}", Limit = 3 } } }
            : WithTest("leave");
        using var repo = new SimulatedTestRepo(config);
        var checks = new SimulatedChecks();
        var listing = OperatingSystem.IsWindows() ? "leave \"Tests\"" : "leave 'Tests'";
        checks.Table.Does(overLimit ? listing : "leave", folder =>
        {
            File.WriteAllText(Path.Combine(folder, "src", "left.txt"), "left\n");
            if (!overLimit)
            {
                throw new IOException("the pipe broke");
            }
        }, output: Listed(5));
        var call = overLimit ? Call("test", "Tests") : Call("test");

        var result = await Driven(repo, new FakeProvider(Script(Calling(Passing, call))), checks).StartAsync(Direct, new TaskOptions());

        var events = repo.Events(result.TaskId);
        Assert.Equal(["src/left.txt"], Assert.Single(events.OfType<ToolCallFinished>()).ChangedPaths);
        Assert.Contains("WARNING: ", Assert.Single(Texts(events), t => t.StartsWith("fake: test said:", StringComparison.Ordinal)));
        Assert.Equal(["src/left.txt"], Assert.Single(events.OfType<FilesPutBack>()).ByCommand);
        Assert.False(repo.BranchHas(result.TaskBranch, "src/left.txt"));
        Assert.Equal(TaskOutcome.AwaitingGate, result.Outcome);
    }

    [Fact]
    public async Task The_next_call_puts_back_what_a_command_left_outside_the_scope_and_runs()
    {
        using var repo = new SimulatedTestRepo(WithTest("leave"));
        var checks = new SimulatedChecks();
        var runs = 0;
        checks.Table.Does("leave", folder =>
        {
            if (runs++ > 0)
            {
                return;
            }

            File.WriteAllText(Path.Combine(folder, "src", "left.txt"), "left\n");
            File.WriteAllText(Path.Combine(folder, "README.md"), "built\n");
            // Outside the scope too, and hidden by the command's own ignore rule until the rule is put back.
            File.AppendAllText(Path.Combine(folder, ".gitignore"), "\n*.gen\n");
            File.WriteAllText(Path.Combine(folder, "made.gen"), "made\n");
        });
        ToolCallResult? second = null;
        var there = new List<bool>();
        var provider = new Scripted(async (request, _) =>
        {
            File.WriteAllText(Path.Combine(request.WorkingDirectory, "src", "ok.txt"), "pass");
            await request.Tools!.CallAsync("test", [], CancellationToken.None);
            second = await request.Tools.CallAsync("test", [], CancellationToken.None);
            there.Add(File.Exists(Path.Combine(request.WorkingDirectory, "made.gen")));
            there.Add(File.Exists(Path.Combine(request.WorkingDirectory, "src", "left.txt")));
        });

        var result = await Driven(repo, provider, checks).StartAsync(Direct, new TaskOptions());

        Assert.Equal(2, runs);
        Assert.Equal(0, second!.ExitCode);
        Assert.Contains("Salon first put back 3 files that commands had left outside where this step may write: ", second.Text);
        // What is inside the scope stays until the attempt ends.
        Assert.Equal([false, true], there);
        var events = repo.Events(result.TaskId);
        var before = events.OfType<FilesPutBack>().Where(p => p.Seq < events.OfType<ToolCallStarted>().Last().Seq).ToList();
        Assert.Equal([".gitignore", "README.md", "made.gen"], before.SelectMany(p => p.ByCommand).Order(StringComparer.Ordinal));
        Assert.Empty(events.OfType<ToolCallRefused>());
        Assert.False(repo.BranchHas(result.TaskBranch, "src/left.txt"));
        Assert.Equal(TaskOutcome.AwaitingGate, result.Outcome);
    }

    private static void Recase(string folder, string from, string to)
    {
        var aside = Path.Combine(folder, "aside");
        File.Move(Path.Combine(folder, from), aside);
        File.Move(aside, Path.Combine(folder, to));
    }

    [Fact]
    public async Task A_rename_only_of_case_that_a_command_made_outside_the_scope_is_put_back()
    {
        using var repo = new SimulatedTestRepo(WithTest("leave"));
        var checks = new SimulatedChecks();
        var runs = 0;
        checks.Table.Does("leave", folder =>
        {
            if (runs++ == 0)
            {
                Recase(folder, "README.md", "Readme.md");
            }
        });
        ToolCallResult? second = null;
        var names = new List<string>();
        var provider = new Scripted(async (request, _) =>
        {
            File.WriteAllText(Path.Combine(request.WorkingDirectory, "src", "ok.txt"), "pass");
            await request.Tools!.CallAsync("test", [], CancellationToken.None);
            second = await request.Tools.CallAsync("test", [], CancellationToken.None);
            names = Directory.EnumerateFiles(request.WorkingDirectory).Select(file => Path.GetFileName(file)).ToList();
        });

        var result = await Driven(repo, provider, checks).StartAsync(Direct, new TaskOptions());

        Assert.Contains("Salon first put back 2 files", second!.Text);
        Assert.Contains("README.md", names);
        Assert.DoesNotContain("Readme.md", names);
        var putBack = repo.Events(result.TaskId).OfType<FilesPutBack>().SelectMany(p => p.ByCommand);
        Assert.Equal(["README.md", "Readme.md"], putBack.Order(StringComparer.Ordinal));
        Assert.False(repo.BranchHas(result.TaskBranch, "Readme.md"));
        Assert.Equal(TaskOutcome.AwaitingGate, result.Outcome);
    }

    [Fact]
    public async Task The_authors_rename_only_of_case_is_committed_and_the_step_lists_both_paths()
    {
        var (repo, result) = await CopyToolTests.Run(async bench =>
        {
            await bench.Call(CopyFiles.Move, "src/existing.txt", "src/aside.txt");
            await bench.Call(CopyFiles.Move, "src/aside.txt", "src/Existing.txt");
        });
        using var _ = repo;

        var finished = repo.Events(result.TaskId).OfType<StepFinished>().First(f => f.StepId == "implement");
        Assert.Contains("src/existing.txt", finished.Files!);
        Assert.Contains("src/Existing.txt", finished.Files!);
        Assert.True(repo.BranchHas(result.TaskBranch, "src/Existing.txt"));
        Assert.False(repo.BranchHas(result.TaskBranch, "src/existing.txt"));
    }

    // Put back as the command's own work, the author's would be lost with it.
    [Theory]
    [InlineData(false, false)]
    [InlineData(true, false)]
    [InlineData(true, true)]
    public async Task A_command_that_renames_the_authors_work_only_by_case_ends_the_attempt(bool authorRenamed, bool authorEdited)
    {
        var runs = 0;
        var checks = new SimulatedChecks();
        checks.Table.Does("leave", folder =>
        {
            if (runs++ == 0)
            {
                // Where the author renamed the file, the command renames it back.
                var (from, to) = authorRenamed ? ("src/Existing.txt", "src/existing.txt") : ("src/existing.txt", "src/Existing.txt");
                Recase(folder, from, to);
            }
        });
        var warning = "";

        var (repo, _) = await CopyToolTests.Run(async bench =>
        {
            if (warning.Length > 0)
            {
                return;
            }

            if (authorRenamed)
            {
                Recase(bench.Full(""), "src/existing.txt", "src/Existing.txt");
                if (authorEdited)
                {
                    bench.Write("src/Existing.txt", "mine\n");
                }
            }
            else
            {
                bench.Write("src/existing.txt", "mine\n");
            }

            warning = string.Join('\n', Warning(await bench.Call("test")));
        }, WithTest("leave"), checks);
        using var _ = repo;

        Assert.Contains("will be discarded", warning);
    }

    [Theory]
    [InlineData("notes.md", true)]
    [InlineData("docs/salon/roles/made.md", false)]
    public async Task A_call_is_refused_and_nothing_put_back_where_a_file_outside_is_the_authors_or_would_end_the_attempt(string path, bool authors)
    {
        using var repo = new SimulatedTestRepo(WithTest("leave"));
        var checks = new SimulatedChecks();
        void Write(string folder)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(Path.Combine(folder, path))!);
            File.WriteAllText(Path.Combine(folder, path), "made\n");
        }

        checks.Table.Does("leave", folder =>
        {
            File.WriteAllText(Path.Combine(folder, "README.md"), "built\n");
            if (!authors)
            {
                Write(folder);
            }
        });
        ToolCallResult? second = null;
        var readme = "";
        var provider = new Scripted(async (request, _) =>
        {
            await request.Tools!.CallAsync("test", [], CancellationToken.None);
            if (authors)
            {
                Write(request.WorkingDirectory);
            }

            second = await request.Tools.CallAsync("test", [], CancellationToken.None);
            readme = File.ReadAllText(Path.Combine(request.WorkingDirectory, "README.md"));
        });

        await Driven(repo, provider, checks).StartAsync(Direct, new TaskOptions());

        Assert.True(second!.Refused, second.Text);
        Assert.Contains($"outside where this step may write: {path}.", second.Text);
        Assert.Equal("built\n", readme);
    }

    [Fact]
    public async Task A_call_is_refused_where_a_file_outside_cannot_be_put_back_and_says_what_was()
    {
        using var repo = new SimulatedTestRepo(WithTest("leave"));
        var checks = new SimulatedChecks();
        // A folder stands where the committed file was, so the file cannot be written back.
        checks.Table.Does("leave", folder =>
        {
            File.Delete(Path.Combine(folder, "README.md"));
            Directory.CreateDirectory(Path.Combine(folder, "README.md"));
            File.WriteAllText(Path.Combine(folder, "made.txt"), "made\n");
        });
        ToolCallResult? second = null;
        var provider = new Scripted(async (request, _) =>
        {
            await request.Tools!.CallAsync("test", [], CancellationToken.None);
            second = await request.Tools.CallAsync("test", [], CancellationToken.None);
        });

        var result = await Driven(repo, provider, checks).StartAsync(Direct, new TaskOptions());

        Assert.True(second!.Refused, second.Text);
        Assert.Contains("Salon could not put back README.md", second.Text);
        Assert.Contains("Salon first put back 1 file that commands had left outside where this step may write: made.txt.", second.Text);
        var events = repo.Events(result.TaskId);
        Assert.Single(events.OfType<ToolCallStarted>());
        Assert.Equal(["made.txt"], events.OfType<FilesPutBack>().First().Paths);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task The_warning_advises_delete_only_where_a_command_left_a_file_there_is_to_remove(bool made)
    {
        using var repo = new SimulatedTestRepo(WithTest("leave"));
        var checks = new SimulatedChecks();
        checks.Table.Does("leave", folder =>
        {
            File.Delete(Path.Combine(folder, "src", "existing.txt"));
            if (made)
            {
                File.WriteAllText(Path.Combine(folder, "src", "left.txt"), "left\n");
            }
        });
        var warning = "";
        var provider = new Scripted(async (request, _) =>
            warning = string.Join('\n', Warning(await request.Tools!.CallAsync("test", [], CancellationToken.None))));

        await Driven(repo, provider, checks).StartAsync(Direct, new TaskOptions());

        Assert.Contains("src/existing.txt", warning);
        Assert.Equal(made, warning.Contains("remove it with `delete`", StringComparison.Ordinal));
    }

    [Fact]
    public async Task A_command_file_that_cannot_be_put_back_ends_the_attempt()
    {
        using var repo = new SimulatedTestRepo(WithTest("leave"));
        var checks = new SimulatedChecks();
        // A folder stands where the committed file was, so the file cannot be written back.
        checks.Table.Does("leave", folder =>
        {
            var path = Path.Combine(folder, "src", "existing.txt");
            File.Delete(path);
            Directory.CreateDirectory(path);
        });

        var result = await Driven(repo, new FakeProvider(Script(Calling(Passing, Call("test")))), checks).StartAsync(Direct, new TaskOptions());

        var finished = repo.Events(result.TaskId).OfType<StepFinished>().First();
        Assert.False(finished.Succeeded);
        Assert.Contains("could not be put back", finished.Result);
        Assert.False(repo.BranchHas(result.TaskBranch, "src/ok.txt"));
    }

    [Fact]
    public async Task A_reviewers_command_that_leaves_a_file_still_fails_the_review()
    {
        using var repo = new SimulatedTestRepo(WithTest("leave"));
        var checks = new SimulatedChecks();
        checks.Table.Does("leave", folder => File.WriteAllText(Path.Combine(folder, "src", "left.txt"), "left\n"));
        var script = Script(Passing);
        script.Steps["review"] = [Calling(new FakeAttempt(), Call("test"))];

        var result = await Driven(repo, new FakeProvider(script), checks).StartAsync(Reviewed, new TaskOptions());

        var events = repo.Events(result.TaskId);
        Assert.Equal("review", events.OfType<ScopeViolation>().First().StepId);
        Assert.False(events.OfType<StepFinished>().First(f => f.StepId == "review").Succeeded);
        Assert.False(repo.BranchHas(result.TaskBranch, "src/left.txt"));
    }

    [Fact]
    public async Task An_attempt_whose_only_change_a_command_left_is_not_told_it_wrote_outside_the_scope()
    {
        using var repo = new SimulatedTestRepo(WithTest("leave"));
        var checks = new SimulatedChecks();
        checks.Table.Does("leave", folder => File.WriteAllText(Path.Combine(folder, "src", "left.txt"), "left\n"));

        var result = await Driven(repo, new FakeProvider(Script(Calling(new FakeAttempt(), Call("test")))), checks).StartAsync(Direct, new TaskOptions());

        var finished = repo.Events(result.TaskId).OfType<StepFinished>().First();
        Assert.Contains("A command wrote src/left.txt", finished.Result);
        Assert.DoesNotContain("outside where it may write", finished.Result);
    }

    [Fact]
    public async Task Output_that_git_ignores_is_no_ones_concern()
    {
        using var repo = new SimulatedTestRepo(WithTest("build-out"));
        repo.Write(".gitignore", "out/\n");
        repo.Commit("ignore build output");
        var checks = new SimulatedChecks();
        checks.Table.Does("build-out", folder =>
        {
            Directory.CreateDirectory(Path.Combine(folder, "out"));
            File.WriteAllText(Path.Combine(folder, "out", "a.txt"), "built\n");
        });

        var result = await Driven(repo, new FakeProvider(Script(Calling(Passing, Call("test")))), checks).StartAsync(Direct, new TaskOptions());

        var events = repo.Events(result.TaskId);
        Assert.Empty(Assert.Single(events.OfType<ToolCallFinished>()).ChangedPaths);
        Assert.Empty(events.OfType<ScopeViolation>());
        Assert.Equal(TaskOutcome.AwaitingGate, result.Outcome);
        Assert.False(repo.BranchHas(result.TaskBranch, "out/a.txt"));
    }

    [Fact]
    public async Task A_call_still_running_when_the_attempt_ends_is_stopped_before_the_worktree_is_looked_at()
    {
        using var repo = new SimulatedTestRepo(WithTest("endless"));
        var checks = new SimulatedChecks();
        checks.Table.HoldsUntilStopped("endless");
        var provider = new Scripted(async (request, cancellationToken) =>
        {
            File.WriteAllText(Path.Combine(request.WorkingDirectory, "src", "ok.txt"), "pass");
            _ = request.Tools!.CallAsync("test", [], CancellationToken.None);
            await checks.Table.ArrivedAsync(Hung);
        });

        var result = await Driven(repo, provider, checks).StartAsync(Direct, new TaskOptions());
        var late = await provider.Requests[0].Tools!.CallAsync("build", [], CancellationToken.None);

        var events = repo.Events(result.TaskId);
        var finished = Assert.Single(events.OfType<ToolCallFinished>());
        Assert.Equal(ToolCallFinished.Stopped, finished.End);
        Assert.True(finished.Seq < events.OfType<StepFinished>().First().Seq);
        Assert.InRange(finished.DurationMs, 0, 45_000);
        Assert.Equal(new ToolCallResult("Refused: this attempt has ended.", null, Refused: true), late);
        Assert.Single(events.OfType<ToolCallStarted>());
        Assert.Equal(TaskOutcome.AwaitingGate, result.Outcome);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task A_file_written_while_a_call_runs_is_the_agents_only_if_the_agent_said_it_wrote_it(bool said)
    {
        using var repo = new SimulatedTestRepo(WithTest("endless"));
        var checks = new SimulatedChecks();
        checks.Table.HoldsUntilStopped("endless");
        var provider = new Scripted(
            async (request, cancellationToken) =>
            {
                _ = request.Tools!.CallAsync("test", [], CancellationToken.None);
                await checks.Table.ArrivedAsync(Hung);
                File.WriteAllText(Path.Combine(request.WorkingDirectory, "src", "ok.txt"), "pass");
            },
            reports: said ? ["src/ok.txt"] : []);

        var result = await Driven(repo, provider, checks).StartAsync(Direct, new TaskOptions());

        var events = repo.Events(result.TaskId);
        var finished = Assert.Single(events.OfType<ToolCallFinished>());
        Assert.Equal(ToolCallFinished.Stopped, finished.End);
        string[] left = said ? [] : ["src/ok.txt"];
        Assert.Equal(left, finished.ChangedPaths);
        // Said, it is the agent's work and is committed; unsaid, it is the command's and is put back.
        Assert.Equal(said, repo.BranchHas(result.TaskBranch, "src/ok.txt"));
        Assert.Equal(left, events.OfType<FilesPutBack>().SelectMany(put => put.ByCommand));
    }

    [Fact]
    public async Task Calls_made_together_are_carried_out_one_after_another()
    {
        using var repo = new SimulatedTestRepo(WithTest("wait"));
        var checks = new SimulatedChecks();
        var held = checks.Table.Holds("wait");
        var provider = new Scripted(async (request, cancellationToken) =>
        {
            // Held until all three are made: calls not taken in turn would each have started by then.
            var made = Enumerable.Range(0, 3).Select(_ => request.Tools!.CallAsync("test", [], CancellationToken.None)).ToList();
            await checks.Table.ArrivedAsync(Hung);
            held.Release();
            await Task.WhenAll(made);
        });

        var result = await Driven(repo, provider, checks).StartAsync(Direct, new TaskOptions());

        var calls = repo.Events(result.TaskId).Where(e => e is ToolCallStarted or ToolCallFinished).Select(e => e.GetType().Name).ToList();
        Assert.Equal(["ToolCallStarted", "ToolCallFinished", "ToolCallStarted", "ToolCallFinished", "ToolCallStarted", "ToolCallFinished"], calls);
    }

    [Fact]
    public async Task Events_from_tool_calls_and_from_the_agent_interleave_with_unbroken_sequence_numbers()
    {
        using var repo = new SimulatedTestRepo();
        var provider = new Scripted(
            async (request, cancellationToken) => await Task.WhenAll(Enumerable.Range(0, 8).Select(i => Task.Run(async () =>
            {
                for (var n = 0; n < 5; n++)
                {
                    await request.Tools!.CallAsync(i % 2 == 0 ? "build" : "shell", [], CancellationToken.None);
                }
            }))),
            texts: 400);

        var result = await Driven(repo, provider).StartAsync(Direct, new TaskOptions());

        var events = repo.Events(result.TaskId);
        Assert.Equal(Enumerable.Range(1, events.Count).Select(i => (long)i), events.Select(e => e.Seq));
        Assert.Equal(20, events.OfType<ToolCallFinished>().Count());
        Assert.Equal(20, events.OfType<ToolCallRefused>().Count());
        Assert.Equal(400, events.OfType<AgentOutput>().Count());
    }

    [Fact]
    public async Task A_task_stopped_dead_during_a_tool_call_resumes_and_makes_the_call_again()
    {
        using var repo = new SimulatedTestRepo();
        FakeProvider Provider() => new(Script(Calling(Passing, Call("test"))));
        var first = Driven(repo, Provider());
        first.Probe = (point, _, _) => point == DriverPoint.DuringToolCall;

        await Assert.ThrowsAsync<DriverInterruptedException>(() => first.StartAsync(Direct, new TaskOptions { TaskId = "task" }));
        var stopped = repo.Events("task");
        var result = await Driven(repo, Provider()).ResumeAsync("task");

        Assert.Single(stopped.OfType<ToolCallStarted>());
        Assert.Empty(stopped.OfType<ToolCallFinished>());
        var events = repo.Events("task");
        var started = events.OfType<ToolCallStarted>().ToList();
        Assert.Equal(2, started.Count);
        Assert.All(started, s => Assert.Equal(1, s.Attempt));
        Assert.Equal(started[1].Seq, Assert.Single(events.OfType<ToolCallFinished>()).Call);
        Assert.Equal(TaskOutcome.AwaitingGate, result.Outcome);
    }

    [Fact]
    public async Task A_verifier_that_writes_a_file_git_ignores_is_refused_too()
    {
        using var repo = new SimulatedTestRepo(WithTest("show-probe"));
        repo.Write(".gitignore", "out/\n");
        repo.Commit("ignore build output");
        var checks = new SimulatedChecks();
        checks.Table.Answers("show-probe", 0, "verifier-wrote-this");
        var script = Script(Passing);
        script.Steps["review"] = [Calling(Writes("out/probe.txt", "verifier-wrote-this"), Call("test"))];

        var result = await Driven(repo, new FakeProvider(script), checks).StartAsync(Reviewed, new TaskOptions());

        var events = repo.Events(result.TaskId);
        var refused = events.OfType<ToolCallRefused>().First();
        Assert.Equal("review", refused.StepId);
        Assert.Contains("out/probe.txt", refused.Reason);
        Assert.DoesNotContain(events.OfType<ToolCallFinished>(), f => f.Output.Contains("verifier-wrote-this"));
    }

    [Theory]
    [InlineData("out/a.txt", false)]
    [InlineData("src/out/a.txt", true)]
    public async Task An_author_may_write_an_ignored_file_only_inside_its_scope(string path, bool allowed)
    {
        using var repo = new SimulatedTestRepo();
        repo.Write(".gitignore", "out/\n");
        repo.Commit("ignore build output");
        var attempt = new FakeAttempt { Files = { ["src/ok.txt"] = "pass", [path] = "x" } };

        var result = await Driven(repo, new FakeProvider(Script(Calling(attempt, Call("test"))))).StartAsync(Direct, new TaskOptions());

        var events = repo.Events(result.TaskId);
        Assert.Equal(allowed ? 1 : 0, events.OfType<ToolCallStarted>().Count());
        Assert.Equal(allowed ? 0 : 1, events.OfType<ToolCallRefused>().Count());
    }

    [Fact]
    public async Task Ignored_files_a_call_makes_do_not_stop_the_next_call()
    {
        using var repo = new SimulatedTestRepo(WithTest("build-out"));
        repo.Write(".gitignore", "*.out\n");
        repo.Commit("ignore build output");
        var checks = new SimulatedChecks();
        checks.Table.Does("build-out", folder => File.WriteAllText(Path.Combine(folder, "built.out"), "built\n"));
        var script = Script(Passing);
        script.Steps["review"] = [Calling(new FakeAttempt(), Call("test"), Call("test"))];

        var result = await Driven(repo, new FakeProvider(script), checks).StartAsync(Reviewed, new TaskOptions());

        var events = repo.Events(result.TaskId);
        Assert.Equal(2, events.OfType<ToolCallFinished>().Count());
        Assert.Empty(events.OfType<ToolCallRefused>());
    }

    [Fact]
    public async Task A_file_of_the_agents_that_a_call_writes_again_fails_the_attempt()
    {
        using var repo = new SimulatedTestRepo(WithTest("overwrite"));
        var checks = Overwriting();

        var result = await Driven(repo, new FakeProvider(Script(Calling(Passing, Call("test")))), checks).StartAsync(Direct, new TaskOptions());

        var events = repo.Events(result.TaskId);
        Assert.Equal(["src/ok.txt"], Assert.Single(events.OfType<ToolCallFinished>()).ChangedPaths);
        Assert.False(events.OfType<StepFinished>().First().Succeeded);
        Assert.False(repo.BranchHas(result.TaskBranch, "src/ok.txt"));
    }

    [Fact]
    public async Task A_file_a_call_wrote_that_the_agent_then_writes_itself_is_the_agents()
    {
        using var repo = new SimulatedTestRepo(WithTest("overwrite"));
        var provider = new Scripted(async (request, cancellationToken) =>
        {
            var path = Path.Combine(request.WorkingDirectory, "src", "ok.txt");
            File.WriteAllText(path, "first");
            await request.Tools!.CallAsync("test", [], cancellationToken);
            await Task.Delay(50, cancellationToken);
            File.WriteAllText(path, "pass, and longer than what the tool wrote");
        });

        var result = await Driven(repo, provider, Overwriting()).StartAsync(Direct, new TaskOptions());

        Assert.Empty(repo.Events(result.TaskId).OfType<ScopeViolation>());
        Assert.Equal("pass, and longer than what the tool wrote", repo.Show(result.TaskBranch, "src/ok.txt"));
    }

    private static SimulatedChecks Overwriting()
    {
        var checks = new SimulatedChecks();
        checks.Table.Does("overwrite", folder => File.WriteAllText(Path.Combine(folder, "src", "ok.txt"), "tool-wrote\n"));
        return checks;
    }

    [Fact]
    public async Task A_provider_that_takes_a_tool_server_is_given_an_address_for_the_length_of_the_attempt()
    {
        using var repo = new SimulatedTestRepo();
        var server = new RecordingServer();
        var provider = new Scripted((request, _) =>
        {
            server.LiveDuringStep.Add(server.Live.Contains(request.ToolEndpoint!.Token));
            File.WriteAllText(Path.Combine(request.WorkingDirectory, "src", "ok.txt"), "pass");
            return Task.CompletedTask;
        }, capabilities: ProviderCapabilities.AcceptsToolServer);

        var result = await Driven(repo, provider, toolServer: server).StartAsync(Reviewed, new TaskOptions());

        Assert.Equal(TaskOutcome.AwaitingGate, result.Outcome);
        Assert.Equal(2, provider.Requests.Count);
        Assert.Equal(server.Registered.Select(e => e.Token), provider.Requests.Select(r => r.ToolEndpoint!.Token));
        Assert.All(provider.Requests, r => Assert.Contains("- `build`", r.Prompt));
        Assert.Equal([true], server.LiveDuringStep);
        Assert.Empty(server.Live);
    }

    [Fact]
    public async Task Without_a_tool_server_such_a_provider_is_offered_nothing_and_told_so()
    {
        using var repo = new SimulatedTestRepo();
        var provider = new Scripted((_, _) => Task.CompletedTask, capabilities: ProviderCapabilities.AcceptsToolServer);

        await Driven(repo, provider).StartAsync(Direct, new TaskOptions());

        Assert.Null(provider.Requests[0].Tools);
        Assert.Null(provider.Requests[0].ToolEndpoint);
        Assert.Contains("## Running things", provider.Requests[0].Prompt);
        Assert.DoesNotContain("- `build`", provider.Requests[0].Prompt);
    }

    [Fact]
    public async Task The_prompt_offers_selection_only_where_the_project_has_set_it_up()
    {
        var selecting = DefaultConfig with { Tools = new ToolsConfig { Test = new ToolCommand { Selected = "echo {selection}" } } };
        using var plain = new SimulatedTestRepo();
        using var configured = new SimulatedTestRepo(selecting);
        var first = new FakeProvider(Script(Passing));
        var second = new FakeProvider(Script(Passing));

        await Driven(plain, first).StartAsync(Direct, new TaskOptions());
        await Driven(configured, second).StartAsync(Direct, new TaskOptions());

        Assert.DoesNotContain("`select`", first.Requests[0].Prompt);
        Assert.Contains("`select`", second.Requests[0].Prompt);
    }

    private static (StepTools Tools, List<TaskEvent> Log) Direct_tools(
        SimulatedTestRepo repo, SalonConfig config, SimulatedChecks checks, Action? afterStarted = null)
    {
        var log = new List<TaskEvent>();
        var step = new Step { Id = "implement", Kind = StepKind.Author, WriteScope = ["src/**"] };
        var (repository, copy) = repo.AddCopy();
        var tools = new StepTools(
            config, step, 1, copy, repository, TimeSpan.FromMinutes(1),
            paths => WriteDecision.OutsideScope(step, Policy.ProtectedPaths(config), paths),
            e =>
            {
                lock (log)
                {
                    var stamped = e with { Seq = log.Count + 1 };
                    log.Add(stamped);
                    return stamped;
                }
            },
            repo.Source,
            checks,
            TimeProvider.System,
            resources: null,
            () => false,
            afterStarted);
        return (tools, log);
    }

    [Fact]
    public async Task A_call_salon_fails_to_carry_out_still_gets_its_end_and_the_next_call_runs()
    {
        using var repo = new SimulatedTestRepo();
        var fail = true;
        var (tools, log) = Direct_tools(repo, DefaultConfig, new SimulatedChecks(), () =>
        {
            if (fail)
            {
                throw new InvalidOperationException("the disk caught fire");
            }
        });

        var failed = await tools.CallAsync("build", [], CancellationToken.None);
        fail = false;
        var worked = await tools.CallAsync("build", [], CancellationToken.None);
        await tools.DisposeAsync();

        Assert.Equal("build could not be carried out: the disk caught fire", failed.Text);
        Assert.Null(failed.ExitCode);
        Assert.Equal(0, worked.ExitCode);
        var ends = log.OfType<ToolCallFinished>().ToList();
        Assert.Equal([ToolCallFinished.Failed, ToolCallFinished.Completed], ends.Select(e => e.End));
        Assert.Equal("the disk caught fire", ends[0].Output);
        Assert.Equal(log.OfType<ToolCallStarted>().Select(s => s.Seq), ends.Select(e => e.Call));
    }

    [Fact]
    public async Task A_caller_that_gives_up_while_waiting_is_told_so_and_nothing_is_recorded_for_it()
    {
        using var repo = new SimulatedTestRepo(WithTest("endless"));
        var checks = new SimulatedChecks();
        checks.Table.HoldsUntilStopped("endless");
        var (tools, log) = Direct_tools(repo, WithTest("endless"), checks);
        using var giveUp = new CancellationTokenSource();

        var running = tools.CallAsync("test", [], CancellationToken.None);
        var waiting = tools.CallAsync("build", [], giveUp.Token);
        await checks.Table.ArrivedAsync(Hung);
        await giveUp.CancelAsync();
        var abandoned = await waiting;
        await tools.DisposeAsync();
        var stopped = await running;
        var late = await tools.CallAsync("build", [], CancellationToken.None);

        Assert.Equal("Refused: the call was abandoned before its turn came.", abandoned.Text);
        Assert.Contains("test was stopped before it finished.", stopped.Text);
        Assert.Equal("Refused: this attempt has ended.", late.Text);
        Assert.Equal(["test"], log.OfType<ToolCallStarted>().Select(s => s.Tool));
        Assert.Empty(log.OfType<ToolCallRefused>());
    }

    private sealed class RecordingServer : IToolServer
    {
        public List<ToolEndpoint> Registered { get; } = [];

        public HashSet<string> Live { get; } = [];

        public List<bool> LiveDuringStep { get; } = [];

        public ToolEndpoint Register(IStepTools tools)
        {
            var endpoint = new ToolEndpoint(new Uri("http://127.0.0.1:1/mcp"), $"token-{Registered.Count}");
            Registered.Add(endpoint);
            Live.Add(endpoint.Token);
            return endpoint;
        }

        public void Unregister(ToolEndpoint endpoint) => Live.Remove(endpoint.Token);
    }

    /// <summary>A provider whose step is a piece of test code, run while it reports a stream of text.</summary>
    private sealed class Scripted(
        Func<StepRequest, CancellationToken, Task> body,
        int texts = 0,
        ProviderCapabilities capabilities = ProviderCapabilities.CallsTools,
        string[]? reports = null) : IAgentProvider
    {
        private readonly List<StepRequest> _requests = [];

        public string Name => "scripted";

        public ProviderCapabilities Capabilities => capabilities;

        public IReadOnlyList<StepRequest> Requests => _requests;

        public async IAsyncEnumerable<AgentEvent> RunStepAsync(StepRequest request, [EnumeratorCancellation] CancellationToken cancellationToken)
        {
            _requests.Add(request);
            if (request.Kind == AgentStepKind.Author)
            {
                var running = body(request, cancellationToken);
                for (var i = 0; i < texts; i++)
                {
                    yield return new AgentText($"text {i}");
                    await Task.Yield();
                }

                await running;
                foreach (var path in reports ?? [])
                {
                    yield return new AgentFileChanged(path);
                }
            }

            yield return new AgentFinished("done", Succeeded: true);
        }
    }
}
