using Salon.Core;
using Salon.Engine;
using Salon.Providers.Fake;
using Salon.SourceControl;
using static Salon.Engine.Tests.SimulatedTestRepo;

namespace Salon.Engine.Tests;

public class PlanConflictTests
{
    private static readonly Workflow Reviewed = Templates.Load("reviewed");
    private static readonly Address One = new("TST", "PL", 1);

    private const string Document = "docs/salon/plans/TST-PL-1-a-plan.md";
    private const string Text = "# A plan\n\n- [x] [[a]] Done.\n- [ ] [[b]] Two.\n- [ ] [[c]] {after b} Three.\n- [ ] [[d]] {gate} Land.\n";

    private static readonly FakeToolCall TickC = new() { Tool = PlanStepTool.Tool, Select = [PlanStepTool.Tick, "c", ""] };

    private static SimulatedTestRepo Approved(params string[] territory)
    {
        var repo = new SimulatedTestRepo();
        repo.ConfigureUserName("test");
        repo.Write(Document, Text);
        repo.Commit("A plan");
        PlanApprovals.Approve(repo.Root, repo.Source, One, 1000, territory is [] ? ["src/**", "tests/**", "docs/notes/**"] : territory, TimeProvider.System);
        return repo;
    }

    /// <summary>The plan's branch gains a commit, as another task's merge would give it.</summary>
    private static void Meanwhile(SimulatedTestRepo repo, string path, string text) =>
        repo.MoveBranch("tst/pl-1", repo.MakeCommit(repo.Rev("tst/pl-1"), new Dictionary<string, string?> { [path] = text }, "Meanwhile"));

    /// <summary>A driver under whose first attempt of a step the plan's branch gains a commit.</summary>
    private static Driver Moving(SimulatedTestRepo repo, FakeProvider provider, string path, string text, string step = "implement")
    {
        var driver = repo.DriverWithChecks(provider);
        driver.Probe = (point, id, attempt) =>
        {
            if (point == DriverPoint.AfterProvider && id == step && attempt == 1)
            {
                Meanwhile(repo, path, text);
            }

            return false;
        };
        return driver;
    }

    private static Task<TaskResult> Start(Driver driver, Workflow workflow, params string[] steps) =>
        driver.StartAsync(workflow, new TaskOptions { TaskId = "t", Steps = steps });

    private static TaskState State(SimulatedTestRepo repo) => TaskState.Fold(repo.Events("t"));

    private static string Reason(SimulatedTestRepo repo) => repo.Events("t").OfType<Escalated>().Last().Reason;

    [Fact]
    public async Task A_task_whose_work_conflicts_resolves_it_and_is_merged()
    {
        using var repo = Approved();
        var provider = new FakeProvider(Script(Passing, Writes("src/ok.txt", "pass, both ways")));

        var result = await Start(Moving(repo, provider, "src/ok.txt", "pass, their way\n"), Reviewed, "TST-PL-1b");

        Assert.Equal(TaskOutcome.Approved, result.Outcome);
        Assert.True(result.Merge!.Done);
        var begun = Assert.Single(repo.Events("t").OfType<ConflictBegun>());
        Assert.Equal(("implement", "tst/pl-1"), (begun.StepId, begun.With));
        Assert.Equal(["src/ok.txt"], begun.Marked);
        Assert.Equal(begun.Base, State(repo).BaseCommit);
        Assert.Equal(begun.Base, repo.Parents(begun.Head)[1]);
        Assert.Equal("pass, both ways", repo.Show("tst/pl-1", "src/ok.txt"));
        Assert.Contains("- [x] [[b]] {by TST-TK-1}", repo.Show("tst/pl-1", Document));

        var prompts = provider.Requests.Select(r => r.Prompt).ToList();
        var author = prompts[2];
        Assert.Contains("`TST-PL-1`", author);
        Assert.Contains("`src/ok.txt`", author);
        Assert.DoesNotContain("## Why the last attempt was sent back", author);
        // The reviewer of the merged work is told which files were in conflict, and the one before it nothing of the kind.
        Assert.Contains("`src/ok.txt`", prompts[3]);
        Assert.DoesNotContain("`src/ok.txt`", prompts[1]);
        Assert.Contains("also holds what was merged in", prompts[3]);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Ticks_of_adjacent_steps_are_merged_by_salon_with_no_step_run_again(bool looped)
    {
        using var repo = Approved();
        var provider = new FakeProvider(Script(new FakeAttempt { Files = { ["src/ok.txt"] = "pass" }, ToolCalls = [TickC] }));
        var theirs = Text.Replace("- [ ] [[b]] Two.", "- [x] [[b]] {by TST-TK-9} Two.");

        var result = await Start(Moving(repo, provider, Document, theirs), looped ? Reviewed : Unlooped, "TST-PL-1c");

        Assert.Equal(TaskOutcome.Approved, result.Outcome);
        Assert.True(result.Merge!.Done);
        Assert.Empty(repo.Events("t").OfType<ConflictBegun>());
        Assert.Equal((1, 1, 1), Attempts(repo));
        var document = repo.Show("tst/pl-1", Document);
        Assert.Contains("- [x] [[b]] {by TST-TK-9} Two.", document);
        Assert.Contains("- [x] [[c]]", document);
        Assert.DoesNotContain("<<<<<<<", document);
    }

    [Fact]
    public async Task An_end_with_a_mark_still_in_a_file_is_refused()
    {
        using var repo = Approved();
        var provider = new FakeProvider(Script(Passing, Writes("src/other.txt", "other")));

        var result = await Start(Moving(repo, provider, "src/ok.txt", "pass, their way\n"), Reviewed, "TST-PL-1b");

        Assert.Equal(TaskOutcome.Escalated, result.Outcome);
        Assert.Equal("The marks of the merge are still in src/ok.txt.", Reason(repo));
    }

    [Fact]
    public async Task A_task_resolves_its_own_conflict_twice_and_escalates_the_third_time()
    {
        using var repo = Approved();
        var provider = new FakeProvider(Script(Passing, Writes("src/ok.txt", "pass again"), Writes("src/ok.txt", "pass once more")));
        var driver = repo.DriverWithChecks(provider);
        driver.Probe = (point, id, attempt) =>
        {
            if (point == DriverPoint.AfterProvider && id == "implement")
            {
                Meanwhile(repo, "src/ok.txt", $"pass, their way {attempt}\n");
            }

            return false;
        };

        var result = await Start(driver, Reviewed, "TST-PL-1b");

        Assert.Equal(TaskOutcome.Escalated, result.Outcome);
        Assert.Equal(2, repo.Events("t").OfType<ConflictBegun>().Count());
        Assert.Contains("conflicts with tst/pl-1 in src/ok.txt. It has set out to resolve its own conflict twice already", Reason(repo));
        Assert.Equal("review", repo.Events("t").OfType<Escalated>().Last().StepId);
        AssertMayBeMergedByHand(repo);
    }

    [Fact]
    public async Task A_workflow_whose_last_step_has_no_loop_to_an_author_escalates()
    {
        using var repo = Approved();
        var unlooped = Reviewed with { Loops = [.. Reviewed.Loops.Where(l => l.From != "review")] };

        var result = await Start(Moving(repo, new FakeProvider(Script(Passing)), "src/ok.txt", "theirs\n"), unlooped, "TST-PL-1b");

        Assert.Equal(TaskOutcome.Escalated, result.Outcome);
        Assert.Contains("has no loop to an author", Reason(repo));
        AssertMayBeMergedByHand(repo);
        Assert.Empty(repo.Events("t").OfType<ConflictBegun>());
    }

    [Fact]
    public async Task A_conflict_resolved_by_hand_is_recorded_and_the_retried_task_is_merged()
    {
        using var repo = Approved();
        var unlooped = Reviewed with { Loops = [.. Reviewed.Loops.Where(l => l.From != "review")] };
        var driver = Moving(repo, new FakeProvider(Script(Passing)), "src/ok.txt", "pass, their way\n");
        await Start(driver, unlooped, "TST-PL-1b");
        var theirs = repo.Rev("tst/pl-1");
        var merge = repo.MakeMerge(State(repo).Head!, theirs, new Dictionary<string, string?> { ["src/ok.txt"] = "pass, both ways\n" }, "Resolved");
        repo.MoveBranch(repo.Branch("t"), merge);

        await driver.BringUpToDateAsync("t");

        var brought = Assert.Single(repo.Events("t").OfType<BroughtUpToDate>());
        Assert.Equal(("tst/pl-1", theirs, merge), (brought.With, brought.Base, brought.Head));
        var result = await repo.DriverWithChecks(new FakeProvider(Script(Passing))).RetryAsync("t");
        Assert.Equal(TaskOutcome.Approved, result.Outcome);
        Assert.True(result.Merge!.Done);
        Assert.Equal("pass, both ways", repo.Show("tst/pl-1", "src/ok.txt"));
        Assert.Equal((1, 2, 2), Attempts(repo));
    }

    private static void AssertMayBeMergedByHand(SimulatedTestRepo repo) => Assert.EndsWith(
        $"It may be merged by hand: merge tst/pl-1 into {repo.Branch("t")} in one merge commit, record that with 'salon update {State(repo).Address}', then retry the task. "
            + "A retry with no note then runs check and any step after it, and no author; a retry with a note goes back to the author.",
        Reason(repo));

    private static (int Implement, int Check, int Review) Attempts(SimulatedTestRepo repo)
    {
        var started = repo.Events("t").OfType<StepStarted>().Select(s => s.StepId).ToList();
        return (started.Count(s => s == "implement"), started.Count(s => s == "check"), started.Count(s => s == "review"));
    }

    private static Workflow Unlooped => Reviewed with { Loops = [.. Reviewed.Loops.Where(l => l.From != "review")] };

    /// <summary>The conflict of task "t" with the plan's branch, or the one named, merged by hand into the task's.</summary>
    private static void MergeByHand(SimulatedTestRepo repo, string path = "src/ok.txt", string with = "tst/pl-1") => repo.MoveBranch(
        repo.Branch("t"),
        repo.MakeMerge(State(repo).Head!, repo.Rev(with), new Dictionary<string, string?> { [path] = "pass, both ways\n" }, "Resolved"));

    [Fact]
    public async Task A_finish_that_escalated_is_retried_without_running_a_step()
    {
        using var repo = Approved();
        var before = repo.Rev("tst/pl-1");
        await Start(Moving(repo, new FakeProvider(Script(Passing)), "src/ok.txt", "theirs\n"), Unlooped, "TST-PL-1b");

        var again = await repo.DriverWithChecks(new FakeProvider(Script(Passing))).RetryAsync("t");

        Assert.Equal(TaskOutcome.Escalated, again.Outcome);
        Assert.Equal(2, repo.Events("t").OfType<Escalated>().Count(e => e.OfFinish));
        Assert.Equal((1, 1, 1), Attempts(repo));

        repo.MoveBranch("tst/pl-1", before);
        var result = await repo.DriverWithChecks(new FakeProvider(Script(Passing))).RetryAsync("t");

        Assert.Equal(TaskOutcome.Approved, result.Outcome);
        Assert.True(result.Merge!.Done);
        Assert.All(repo.Events("t").OfType<Retried>(), r => Assert.True(r.FinishOnly));
        Assert.Equal((1, 1, 1), Attempts(repo));
    }

    [Fact]
    public async Task A_finish_retried_with_a_note_goes_back_to_the_author()
    {
        using var repo = Approved();
        var provider = new FakeProvider(Script(Passing, Writes("src/ok.txt", "pass again"), Writes("src/ok.txt", "pass once more")));
        var driver = repo.DriverWithChecks(provider);
        driver.Probe = (point, id, attempt) =>
        {
            if (point == DriverPoint.AfterProvider && id == "implement")
            {
                Meanwhile(repo, "src/ok.txt", $"pass, their way {attempt}\n");
            }

            return false;
        };
        await Start(driver, Reviewed, "TST-PL-1b");
        Assert.Equal((3, 3, 3), Attempts(repo));

        await repo.DriverWithChecks(new FakeProvider(Script(Writes("src/ok.txt", "pass, as noted")))).RetryAsync("t", "Look again.");

        var retried = Assert.Single(repo.Events("t").OfType<Retried>());
        Assert.Equal(("implement", false), (retried.StepId, retried.FinishOnly));
        Assert.Equal((4, 4, 4), Attempts(repo));
    }

    [Fact]
    public async Task With_no_loop_a_finish_retried_with_a_note_goes_back_to_the_author()
    {
        using var repo = Approved();
        await Start(Moving(repo, new FakeProvider(Script(Passing)), "src/ok.txt", "theirs\n"), Unlooped, "TST-PL-1b");
        var reason = Reason(repo);
        var again = new FakeProvider(Script(Writes("src/ok.txt", "pass, as noted")));

        await repo.DriverWithChecks(again).RetryAsync("t", "Look again.");

        var retried = Assert.Single(repo.Events("t").OfType<Retried>());
        Assert.Equal(("implement", false), (retried.StepId, retried.FinishOnly));
        Assert.Equal((2, 2, 2), Attempts(repo));
        var prompt = again.Requests.First(r => r.StepId == "implement").Prompt;
        Assert.Contains(reason, prompt);
        Assert.DoesNotContain("did not pass", prompt);
    }

    [Fact]
    public async Task Marks_of_a_merge_left_in_files_are_retried_by_the_author()
    {
        using var repo = Approved();
        var provider = new FakeProvider(Script(Passing, Writes("src/other.txt", "other")));
        await Start(Moving(repo, provider, "src/ok.txt", "pass, their way\n"), Reviewed, "TST-PL-1b");
        Assert.False(repo.Events("t").OfType<Escalated>().Last().OfFinish);
        Assert.Equal((2, 2, 2), Attempts(repo));

        var result = await repo.DriverWithChecks(new FakeProvider(Script(Writes("src/ok.txt", "pass, both ways")))).RetryAsync("t");

        Assert.Equal(TaskOutcome.Approved, result.Outcome);
        Assert.Equal((3, 3, 3), Attempts(repo));
    }

    [Theory]
    [InlineData("")]
    [InlineData("Look again.")]
    public async Task With_no_loop_marks_a_mend_left_in_files_are_retried_by_the_author(string note)
    {
        using var repo = Approved();
        var main = repo.CheckedOutBranch()!;
        repo.CheckOutBranch("tst/pl-1");
        repo.Write("src/existing.txt", "the plan's\n");
        repo.CommitPath("src/existing.txt", "The plan's change");
        repo.CheckOutBranch(main);
        repo.Write("src/existing.txt", "the repository's\n");
        repo.CommitPath("src/existing.txt", "The repository's change");
        // The scheduler finds the conflict, which a mend is started for.
        TestEngine.PlanScheduler(repo.Root, repo.Source, new SimulatedChecks()).Next(DateTimeOffset.UnixEpoch);
        var mend = repo.DriverWithChecks(new FakeProvider(Script(Passing)));
        await mend.StartAsync(Templates.Load("direct"), new TaskOptions { TaskId = "t", Mend = "TST-PL-1" });
        var reason = Reason(repo);
        Assert.Equal("The marks of the merge are still in src/existing.txt.", reason);
        var again = new FakeProvider(Script(Writes("src/existing.txt", "both")));

        var result = await repo.DriverWithChecks(again).RetryAsync("t", note);

        Assert.Equal(TaskOutcome.Approved, result.Outcome);
        Assert.Equal((2, 2, 2), Attempts(repo));
        var prompt = again.Requests.First(r => r.StepId == "implement").Prompt;
        Assert.Contains(reason, prompt);
        Assert.DoesNotContain("did not pass", prompt);
    }

    /// <summary>A mend of the plan's branch, escalated for the marks its author left, in a workflow with no loop and no gate.</summary>
    private static async Task<SimulatedTestRepo> MarkedMend()
    {
        var repo = Approved();
        var main = repo.CheckedOutBranch()!;
        repo.CheckOutBranch("tst/pl-1");
        repo.Write("src/existing.txt", "the plan's\n");
        repo.CommitPath("src/existing.txt", "The plan's change");
        repo.CheckOutBranch(main);
        repo.Write("src/existing.txt", "the repository's\n");
        repo.CommitPath("src/existing.txt", "The repository's change");
        TestEngine.PlanScheduler(repo.Root, repo.Source, new SimulatedChecks()).Next(DateTimeOffset.UnixEpoch);
        await repo.DriverWithChecks(new FakeProvider(Script(Passing)))
            .StartAsync(Reviewed with { Loops = [] }, new TaskOptions { TaskId = "t", Mend = "TST-PL-1" });
        Assert.Equal("The marks of the merge are still in src/existing.txt.", Reason(repo));
        return repo;
    }

    /// <summary>A commit a person makes on the task's branch, on top of what the task expects.</summary>
    private static void CommitByHand(SimulatedTestRepo repo, params (string Path, string? Text)[] files) => repo.MoveBranch(
        repo.Branch("t"),
        repo.MakeCommit(State(repo).Head!, files.ToDictionary(file => file.Path, file => file.Text), "Take the marks out"));

    [Fact]
    public async Task Marks_taken_out_in_a_commit_by_hand_are_recorded_and_checked_and_reviewed_with_no_author()
    {
        using var repo = await MarkedMend();
        var before = State(repo);
        CommitByHand(repo, ("src/existing.txt", "both\n"));
        var fix = repo.Rev(repo.Branch("t"));
        var driver = repo.DriverWithChecks(new FakeProvider(Script(Passing)));

        await driver.BringUpToDateAsync("t");

        Assert.Equal((before.BaseCommit, fix), (State(repo).BaseCommit, State(repo).Head));
        var result = await driver.RetryAsync("t");
        Assert.Equal(TaskOutcome.Approved, result.Outcome);
        Assert.Equal("both", repo.Show("tst/pl-1", "src/existing.txt"));
        Assert.Equal((1, 2, 2), Attempts(repo));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Marks_taken_out_in_a_commit_by_hand_after_an_approved_gate_are_checked_before_it_opens_again(bool breaks)
    {
        using var repo = Approved();
        var main = repo.CheckedOutBranch()!;
        // With no loop from the check, a failed one escalates.
        var workflow = Reviewed with { Loops = [.. Reviewed.Loops.Where(l => l.From != "check")] };
        var driver = repo.DriverWithChecks(new FakeProvider(Script(Passing, Writes("src/other.txt", "other"))));
        await driver.StartAsync(workflow, new TaskOptions { TaskId = "t" });
        repo.Write("src/ok.txt", "pass, their way\n");
        repo.CommitPath("src/ok.txt", "Meanwhile");
        await driver.DecideAsync("t", approve: true);
        Assert.Equal("The marks of the merge are still in src/ok.txt.", Reason(repo));
        var theirs = repo.Rev(main);
        CommitByHand(repo, ("src/ok.txt", breaks ? "nope\n" : "pass, both ways\n"));
        var again = repo.DriverWithChecks(new FakeProvider(Script(Passing)));
        await again.BringUpToDateAsync("t");

        var result = await again.RetryAsync("t");

        Assert.Equal(breaks ? TaskOutcome.Escalated : TaskOutcome.AwaitingGate, result.Outcome);
        Assert.Equal((2, 3, breaks ? 2 : 3), Attempts(repo));
        Assert.Equal(theirs, repo.Rev(main));
        if (!breaks)
        {
            await again.DecideAsync("t", approve: true);
            Assert.Equal("pass, both ways", repo.Show(main, "src/ok.txt"));
        }
    }

    [Theory]
    [InlineData("docs/notes/later.md", null)]
    [InlineData("src/existing.txt", "Conflicts with tst/pl-1 in src/existing.txt.")]
    public async Task A_fix_by_hand_is_recorded_where_the_branch_has_moved_and_says_whether_its_news_was_taken_in(string moved, string? held)
    {
        using var repo = await MarkedMend();
        var before = State(repo);
        Meanwhile(repo, moved, "since\n");
        CommitByHand(repo, ("src/existing.txt", "both\n"));
        var fix = repo.Rev(repo.Branch("t"));

        await repo.DriverWithChecks(new FakeProvider(Script(Passing))).BringUpToDateAsync("t");

        var recorded = repo.Events("t").OfType<BroughtUpToDate>().ToList();
        Assert.Equal((true, before.BaseCommit, fix), (recorded[0].MarksTakenOut, recorded[0].Base, recorded[0].Head));
        if (held is null)
        {
            Assert.Null(State(repo).NotUpToDate);
            Assert.Equal((repo.Rev("tst/pl-1"), repo.Rev(repo.Branch("t"))), (State(repo).BaseCommit, State(repo).Head));
        }
        else
        {
            Assert.Equal(
                $"The commit {fix[..12]}, which takes the marks out, is recorded, but what tst/pl-1 is at was not taken in. {held}",
                State(repo).NotUpToDate);
            Assert.Equal((before.BaseCommit, fix), (State(repo).BaseCommit, State(repo).Head));
        }
    }

    [Theory]
    [InlineData("another file", "Its commit changes src/other.txt, which had no marks left.")]
    [InlineData("a mark left", "Its commit leaves the marks of the merge in src/existing.txt.")]
    [InlineData("several commits", "It holds several commits since, and salon records only one.")]
    [InlineData("moved elsewhere", "The branch was moved elsewhere")]
    public async Task Any_other_commit_by_hand_over_marks_is_refused_and_the_reason_says_which(string kind, string why)
    {
        using var repo = await MarkedMend();
        var head = State(repo).Head!;
        switch (kind)
        {
            case "another file":
                CommitByHand(repo, ("src/existing.txt", "both\n"), ("src/other.txt", "also\n"));
                break;
            case "a mark left":
                CommitByHand(repo, ("src/existing.txt", "<<<<<<< ours\nboth\n"));
                break;
            case "several commits":
                var first = repo.MakeCommit(head, new Dictionary<string, string?> { ["src/existing.txt"] = "half\n" }, "Half");
                repo.MoveBranch(repo.Branch("t"), repo.MakeCommit(first, new Dictionary<string, string?> { ["src/existing.txt"] = "both\n" }, "Rest"));
                break;
            default:
                repo.MoveBranch(repo.Branch("t"), repo.Rev("tst/pl-1"));
                break;
        }

        await repo.DriverWithChecks(new FakeProvider(Script(Passing))).BringUpToDateAsync("t");

        Assert.Empty(repo.Events("t").OfType<BroughtUpToDate>());
        Assert.Equal(head, State(repo).Head);
        Assert.Contains(why, State(repo).NotUpToDate);
        Assert.Contains($"Move {repo.Branch("t")} back to {head[..12]}.", State(repo).NotUpToDate);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Marks_taken_out_by_hand_and_recorded_are_checked_and_reviewed_with_no_author(bool breaks)
    {
        using var repo = await MarkedMend();
        // Something to merge, without which the merge by hand has no commit the task did not hold.
        Meanwhile(repo, "docs/notes/later.md", "later\n");
        var before = repo.Rev("tst/pl-1");
        var files = new Dictionary<string, string?> { ["src/existing.txt"] = "both\n" };
        if (breaks)
        {
            files["src/ok.txt"] = "nope\n";
        }

        repo.MoveBranch(repo.Branch("t"), repo.MakeMerge(State(repo).Head!, before, files, "Resolved"));
        var driver = repo.DriverWithChecks(new FakeProvider(Script(Passing)));
        await driver.BringUpToDateAsync("t");

        var result = await driver.RetryAsync("t");

        Assert.Equal(breaks ? TaskOutcome.Escalated : TaskOutcome.Approved, result.Outcome);
        Assert.Equal(!breaks, repo.Rev("tst/pl-1") != before);
        Assert.Equal((1, 2, breaks ? 1 : 2), Attempts(repo));
    }

    [Theory]
    [InlineData("Look again.", "both\n")]
    // A recorded merge that left the marks where they were.
    [InlineData("", null)]
    public async Task Marks_recorded_by_hand_are_retried_by_the_author_with_a_note_or_while_still_left(string note, string? resolved)
    {
        using var repo = await MarkedMend();
        Meanwhile(repo, "docs/notes/later.md", "later\n");
        var files = new Dictionary<string, string?>();
        if (resolved is not null)
        {
            files["src/existing.txt"] = resolved;
        }

        repo.MoveBranch(repo.Branch("t"), repo.MakeMerge(State(repo).Head!, repo.Rev("tst/pl-1"), files, "Resolved"));
        var driver = repo.DriverWithChecks(new FakeProvider(Script(Writes("src/existing.txt", "both, as noted"))));
        await driver.BringUpToDateAsync("t");

        var result = await driver.RetryAsync("t", note);

        Assert.Equal(TaskOutcome.Approved, result.Outcome);
        Assert.Equal((2, 2, 2), Attempts(repo));
    }

    [Fact]
    public async Task Marks_taken_out_by_hand_with_nothing_recording_it_are_not_retried_over()
    {
        using var repo = await MarkedMend();
        MergeByHand(repo, "src/existing.txt");

        var refused = await Assert.ThrowsAsync<GitException>(() => repo.DriverWithChecks(new FakeProvider(Script(Passing))).RetryAsync("t"));

        Assert.Contains("records a fix or a merge made by hand.", refused.Message);
        Assert.Empty(repo.Events("t").OfType<Retried>());
        Assert.Equal((1, 1, 1), Attempts(repo));
    }

    [Fact]
    public async Task Marks_taken_out_by_hand_after_an_approved_gate_are_checked_and_reviewed_before_it_opens_again()
    {
        using var repo = Approved();
        var main = repo.CheckedOutBranch()!;
        var driver = repo.DriverWithChecks(new FakeProvider(Script(Passing, Writes("src/other.txt", "other"))));
        await driver.StartAsync(Reviewed, new TaskOptions { TaskId = "t" });
        repo.Write("src/ok.txt", "pass, their way\n");
        repo.CommitPath("src/ok.txt", "Meanwhile");
        await driver.DecideAsync("t", approve: true);
        Assert.Equal("The marks of the merge are still in src/ok.txt.", Reason(repo));
        repo.Write("docs/notes/later.md", "later\n");
        repo.CommitPath("docs/notes/later.md", "Later");
        MergeByHand(repo, with: main);
        await driver.BringUpToDateAsync("t");

        var result = await repo.DriverWithChecks(new FakeProvider(Script(Passing))).RetryAsync("t");

        Assert.Equal(TaskOutcome.AwaitingGate, result.Outcome);
        Assert.Equal((2, 3, 3), Attempts(repo));
    }

    [Fact]
    public async Task A_workflow_with_no_check_after_its_author_runs_its_reviewer_over_what_was_brought_in()
    {
        using var repo = Approved("docs/notes/**");
        var author = Reviewed.Steps.First(s => s.Id == "implement") with { WriteScope = ["docs/notes/**"] };
        var uncheckedDocs = Reviewed with { Steps = [author, .. Reviewed.Steps.Where(s => s.Id == "review")], Loops = [] };
        var notes = Writes("docs/notes/a.md", "ours");
        var driver = Moving(repo, new FakeProvider(Script(notes)), "docs/notes/a.md", "theirs\n");
        await Start(driver, uncheckedDocs, "TST-PL-1b");
        Assert.EndsWith("A retry with no note then runs review and any step after it, and no author; a retry with a note goes back to the author.", Reason(repo));
        MergeByHand(repo, "docs/notes/a.md");
        await driver.BringUpToDateAsync("t");

        var result = await repo.DriverWithChecks(new FakeProvider(Script(notes))).RetryAsync("t");

        Assert.Equal(TaskOutcome.Approved, result.Outcome);
        Assert.True(result.Merge!.Done);
        Assert.Equal((1, 0, 2), Attempts(repo));
    }

    [Fact]
    public async Task A_finish_is_not_retried_over_a_branch_moved_with_nothing_recording_it()
    {
        using var repo = Approved();
        await Start(Moving(repo, new FakeProvider(Script(Passing)), "src/ok.txt", "pass, their way\n"), Unlooped, "TST-PL-1b");
        var theirs = repo.Rev("tst/pl-1");
        MergeByHand(repo);

        var refused = await Assert.ThrowsAsync<GitException>(() => repo.DriverWithChecks(new FakeProvider(Script(Passing))).RetryAsync("t"));

        // No marks are left in the task's files, so only a merge is one salon would record.
        Assert.Contains("records a merge made by hand.", refused.Message);
        Assert.Empty(repo.Events("t").OfType<Retried>());
        Assert.Equal(TaskOutcome.Escalated, State(repo).Outcome);
        Assert.Equal(theirs, repo.Rev("tst/pl-1"));
        Assert.Equal((1, 1, 1), Attempts(repo));
    }

    [Fact]
    public async Task A_conflicted_file_the_author_may_not_write_escalates()
    {
        using var repo = Approved();
        var implement = Reviewed.Steps.First(s => s.Id == "implement");
        var answered = Reviewed with
        {
            Steps = [implement with { Id = "answer", WriteScope = [] }, .. Reviewed.Steps],
            Loops = [.. Reviewed.Loops.Select(l => l.From == "review" ? l with { BackTo = "answer" } : l)],
        };
        var script = Script(Passing);
        script.Steps["answer"] = [new FakeAttempt()];

        var result = await Start(Moving(repo, new FakeProvider(script), "src/ok.txt", "pass, their way\n"), answered, "TST-PL-1b");

        Assert.Equal(TaskOutcome.Escalated, result.Outcome);
        Assert.Contains("Its author may not write src/ok.txt.", Reason(repo));
        AssertMayBeMergedByHand(repo);
    }

    [Fact]
    public async Task A_conflicted_file_in_the_territory_is_the_authors_to_resolve_whatever_its_workflow_lets_it_write()
    {
        using var repo = Approved();
        var provider = new FakeProvider(Script(
            new FakeAttempt { Files = { ["src/ok.txt"] = "pass", ["docs/notes/a.md"] = "ours" } },
            Writes("docs/notes/a.md", "both ways")));

        var result = await Start(Moving(repo, provider, "docs/notes/a.md", "theirs\n"), Reviewed, "TST-PL-1b");

        Assert.Equal(TaskOutcome.Approved, result.Outcome);
        Assert.True(result.Merge!.Done);
        Assert.Equal("both ways", repo.Show("tst/pl-1", "docs/notes/a.md"));
    }

    [Fact]
    public async Task A_document_that_cannot_be_written_with_the_tasks_ticks_escalates()
    {
        using var repo = Approved();
        var provider = new FakeProvider(Script(new FakeAttempt { Files = { ["src/ok.txt"] = "pass" }, ToolCalls = [TickC] }));
        var theirs = Text.Replace("- [ ] [[c]] {after b}", "- [x] [[c]] {after b} {by TST-TK-9}");

        var result = await Start(Moving(repo, provider, Document, theirs), Reviewed, "TST-PL-1c");

        Assert.Equal(TaskOutcome.Escalated, result.Outcome);
        Assert.Contains("The plan's document cannot be written", Reason(repo));
        AssertMayBeMergedByHand(repo);
    }

    [Fact]
    public async Task A_conflict_git_cannot_say_anything_of_escalates()
    {
        using var repo = Approved();
        var driver = repo.DriverWithChecks(new FakeProvider(Script(Passing)));
        driver.Probe = (point, id, _) =>
        {
            if (point == DriverPoint.AfterProvider && id == "review")
            {
                var source = repo.Source.Open(repo.Root, new Signature("test", "test@localhost"));
                source.DeleteBranch("tst/pl-1", source.ResolveBranch("tst/pl-1"));
            }

            return false;
        };

        var result = await Start(driver, Reviewed, "TST-PL-1b");

        Assert.Equal(TaskOutcome.Escalated, result.Outcome);
        Assert.StartsWith("git could not say whether its work conflicts with tst/pl-1", Reason(repo));
    }

    [Fact]
    public async Task A_driver_that_dies_between_moving_the_branch_and_saying_so_leaves_a_task_that_goes_on()
    {
        using var repo = Approved();
        var driver = repo.DriverWithChecks(new FakeProvider(Script(new FakeAttempt { Files = { ["src/ok.txt"] = "pass" }, ToolCalls = [TickC] }, Writes("src/ok.txt", "pass, both ways"))));
        driver.Probe = (point, id, attempt) =>
        {
            if (point == DriverPoint.AfterProvider && id == "implement" && attempt == 1)
            {
                var from = repo.Rev("tst/pl-1");
                repo.MoveBranch("tst/pl-1", repo.MakeCommit(from, new Dictionary<string, string?> { ["src/ok.txt"] = "theirs\n", [Document] = Text.Replace("- [ ] [[b]] Two.", "- [x] [[b]] {by TST-TK-9} Two.") }, "Meanwhile"));
            }

            return point == DriverPoint.AfterConflictBranch;
        };
        await Assert.ThrowsAsync<DriverInterruptedException>(() => Start(driver, Reviewed, "TST-PL-1c"));
        Assert.Empty(repo.Events("t").OfType<ConflictBegun>());

        var result = await repo.DriverWithChecks(new FakeProvider(Script(Writes("src/ok.txt", "pass, both ways")))).ResumeAsync("t");

        Assert.Equal(TaskOutcome.Approved, result.Outcome);
        Assert.True(result.Merge!.Done);
        var begun = Assert.Single(repo.Events("t").OfType<ConflictBegun>());
        Assert.Equal(["src/ok.txt"], begun.Marked);
        Assert.Contains(Document, begun.Files);
    }
}
