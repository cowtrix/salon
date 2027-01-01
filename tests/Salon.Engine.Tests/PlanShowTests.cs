using Salon.Cli;
using Salon.Core;
using Salon.Engine;

namespace Salon.Engine.Tests;

public sealed class PlanShowTests
{
    private const string Document = "docs/salon/plans/TST-PL-1-a-plan.md";
    private const string Plan = "# A plan\n\n- [ ] [[a]] One.\n- [ ] [[b]] {after a; gate} Land.\n";

    private static SimulatedTestRepo Approved()
    {
        var repo = new SimulatedTestRepo();
        repo.ConfigureUserName("test");
        repo.Write(Document, Plan);
        repo.CommitPath(Document, "A plan");
        PlanApprovals.Approve(repo.Root, repo.Source, new Address("TST", "PL", 1), 1000, ["src/**"], TimeProvider.System);
        return repo;
    }

    /// <summary>Puts the plan's branch at a commit with its document as given; null deletes it.</summary>
    private static void OnBranch(SimulatedTestRepo repo, string? text) =>
        repo.MoveBranch("tst/pl-1", repo.MakeCommit("tst/pl-1", new Dictionary<string, string?> { [Document] = text }, "The document"));

    private static string[] Shown(SimulatedTestRepo repo)
    {
        var output = new StringWriter();
        Assert.Equal(Program.Ok, TestEngine.PlanCheck(repo.Root, output, repo.Source).Show("TST-PL-1", TestEngine.Counting(repo.Root, repo.Source), dataFolder: null));
        return output.ToString().ReplaceLineEndings("\n").TrimEnd('\n').Split('\n');
    }

    /// <summary>A task of the plan for step a, with a log of its own that has these events after its start.</summary>
    private static void Dispatched(SimulatedTestRepo repo, params TaskEvent[] events)
    {
        new PlanLog(repo.Root, new Address("TST", "PL", 1)).Append(TimeProvider.System, _ => new TaskDispatched { TaskId = "t", Address = "TST-TK-1", Steps = ["a"] });
        var folder = Path.Combine(repo.TasksDirectory, "t");
        Directory.CreateDirectory(folder);
        File.WriteAllText(Path.Combine(folder, "workflow.json"), SalonJson.Serialize(Templates.Load("reviewed")));
        var log = new EventStore(Path.Combine(folder, "events.jsonl"));
        log.Append(new TaskStarted { TaskId = "t", WorkflowId = "reviewed", BaseCommit = "1111111111", TaskBranch = "salon/t", Seq = 1 });
        var seq = 1;
        foreach (var e in events)
        {
            log.Append(e with { Seq = ++seq });
        }
    }

    private static Escalated Stopped => new() { StepId = "implement", Reason = "It failed." };

    private static string TaskLine(SimulatedTestRepo repo) => Assert.Single(Shown(repo), line => line.Contains("TST-TK-1, for step a."));

    [Fact]
    public void A_merge_whose_checks_were_all_carried_from_a_task_names_the_task_and_the_commit_and_says_no_check_ran()
    {
        var repo = Approved();
        new PlanLog(repo.Root, new Address("TST", "PL", 1)).Append(TimeProvider.System, _ => new BranchChecked
        {
            Commit = "2222222222222222",
            TaskId = "TST-TK-1",
            Carried = [new CarriedCheck("build", "1111111111111111", 2) { Task = "TST-TK-1" }],
        });

        var shown = Shown(repo);

        Assert.Contains("No check was run after TST-TK-1 was merged, at 222222222222; carried:", shown);
        Assert.Contains("  build: carried from 111111111111 (TST-TK-1's check step), 2 paths changed since", shown);
        Assert.DoesNotContain(shown, line => line.StartsWith("Checks "));
    }

    [Theory]
    [InlineData(false, "skipped")]
    [InlineData(true, "carried or skipped")]
    public void A_merge_whose_checks_were_all_skipped_or_carried_says_no_check_ran_and_which_was_which(bool carried, string said)
    {
        var repo = Approved();
        new PlanLog(repo.Root, new Address("TST", "PL", 1)).Append(TimeProvider.System, _ => new BranchChecked
        {
            Commit = "2222222222222222",
            TaskId = "TST-TK-1",
            Carried = carried ? [new CarriedCheck("build", "1111111111111111", 1)] : [],
            Skipped = ["test"],
        });

        var shown = Shown(repo);

        Assert.Contains($"No check was run after TST-TK-1 was merged, at 222222222222; {said}:", shown);
        Assert.Contains("  test: skipped: nothing it reads changed", shown);
        Assert.DoesNotContain(shown, line => line.StartsWith("Checks ") || line.Contains("passed"));
    }

    [Theory]
    // While it waits at the branch's tip, while it is approved and not merged, and once the branch has left it.
    [InlineData(true, false, "tip")]
    [InlineData(false, true, "tip")]
    [InlineData(true, false, "approved")]
    [InlineData(false, true, "approved")]
    [InlineData(true, false, "moved")]
    public void A_landing_that_left_an_advisory_check_out_and_ran_none_says_no_check_ran_and_names_each_apart(bool carried, bool skipped, string stands)
    {
        var repo = Approved();
        var tip = repo.Source.Open(repo.Root, new("test", "test@localhost")).ResolveBranch("tst/pl-1");
        var commit = stands == "tip" ? tip : "2222222222222222";
        var log = new PlanLog(repo.Root, new Address("TST", "PL", 1));
        log.Append(TimeProvider.System, _ => new LandingChecked
        {
            Gate = "b",
            Commit = commit,
            Carried = carried ? [new CarriedCheck("build", "1111111111111111", 1)] : [],
            Skipped = skipped ? ["test"] : null,
            LeftOut = ["lint"],
        });
        if (stands == "approved")
        {
            log.Append(TimeProvider.System, _ => new LandingApproved { Gate = "b", Commit = commit });
        }

        var shown = Shown(repo);

        Assert.Contains($"No check was run for the landing at gate b, at {commit[..12]}; {(carried ? "carried" : "skipped")}:", shown);
        Assert.Contains("  Advisory, not run on this commit: 'lint'.", shown);
        Assert.DoesNotContain(shown, line => line.Contains("passed the landing") || line.Contains("checks carried to it"));
        Assert.All(shown.Where(line => line.Contains("'lint'")), line => Assert.Equal("  Advisory, not run on this commit: 'lint'.", line));
        if (stands == "tip")
        {
            Assert.Contains(shown, line => line.Contains("had no check run on it for the landing"));
        }

        if (stands != "moved")
        {
            Assert.Contains(shown, line => line.StartsWith("  No check was run there. ", StringComparison.Ordinal)
                && line.Contains(carried ? "Carried: 'build'" : "Skipped: 'test'"));
        }
    }

    [Theory]
    // With the gate shown still, and with the plan on its way back to it.
    [InlineData(true)]
    [InlineData(false)]
    public void A_withdrawn_approval_of_a_landing_is_said_with_why_the_gate_asks_again(bool gateShown)
    {
        using var repo = Approved();
        var tip = repo.Source.Open(repo.Root, new("test", "test@localhost")).ResolveBranch("tst/pl-1");
        var log = new PlanLog(repo.Root, new Address("TST", "PL", 1));
        log.Append(TimeProvider.System, _ => new LandingChecked { Gate = "b", Commit = tip });
        Assert.DoesNotContain(Shown(repo), line => line.Contains("was approved"));
        log.Append(TimeProvider.System, _ => new LandingApproved { Gate = "b", Commit = tip });
        log.Append(TimeProvider.System, _ => new LandingWithdrawn { Gate = "b", Shown = gateShown, Why = AsksAgainWhy.Unanswered });

        var shown = Shown(repo);

        var note = Assert.Single(shown, line => line.Contains("was approved"));
        Assert.StartsWith("Gate b was approved ", note);
        Assert.EndsWith(", and that approval was withdrawn. A choice at the gate had no answer.", note);
        Assert.Equal(gateShown, shown.Any(line => line.StartsWith("A landing waits at gate b", StringComparison.Ordinal)));
    }

    [Theory]
    [InlineData("Blue", "Green")]
    // Past the title, which is all that is otherwise the same.
    [InlineData("header", "footer")]
    public async Task A_gate_shown_again_keeps_an_answer_unless_its_choice_has_changed(string was, string now)
    {
        const string question = "**The colour.** Which colour should the header of the dark page be?";
        const string asking = "# A plan\n\n- [ ] [[a]] One.\n- [ ] [[c]] {at b; choice, unawaited} " + question + "\n"
            + "  - a) (recommended) Red | warm | low\n  - b) Blue | cool | low\n  - Why: it is warm.\n- [ ] [[b]] {after a; gate} Land.\n";
        var built = asking.Replace("- [ ] [[a]]", "- [x] [[a]]", StringComparison.Ordinal);
        var repo = new SimulatedTestRepo();
        using var _ = repo;
        repo.ConfigureUserName("test");
        repo.Write(Document, asking);
        repo.CommitPath(Document, "A plan");
        var plan = new Address("TST", "PL", 1);
        PlanApprovals.Approve(repo.Root, repo.Source, plan, 1000, ["src/**"], TimeProvider.System);
        // Its step is built by hand, with the file the simulated <c>test</c> looks for.
        void Push(string text) =>
            repo.MoveBranch("tst/pl-1", repo.MakeCommit("tst/pl-1", new Dictionary<string, string?> { [Document] = text, ["src/ok.txt"] = "pass" }, "By hand"));

        Push(built);
        await Reach(repo, plan);
        Assert.Contains("    Answer: none yet", Shown(repo));
        PlanLandings.Answer(repo.Source.Open(repo.Root, new("test", "test@localhost")), repo.Source, plan, "c", ["b"], TimeProvider.System);

        Push(built + "\nA note by hand.\n");
        await Reach(repo, plan);

        var shown = Shown(repo);
        Assert.Contains($"  Choice TST-PL-1c: {question}", shown);
        Assert.Contains("    b) Blue | cool | low", shown);
        Assert.Contains("    Answer: option b, \"Blue\"", shown);
        Assert.Contains("    salon plan answer TST-PL-1c <letter or words>", shown);

        Push(built.Replace(was, now, StringComparison.Ordinal));
        await Reach(repo, plan);

        Assert.Contains("    Answer: none yet", Shown(repo));
    }

    private static async Task Reach(SimulatedTestRepo repo, Address plan)
    {
        var scheduler = TestEngine.PlanScheduler(repo.Root, repo.Source, new SimulatedChecks());
        scheduler.Next(DateTimeOffset.UnixEpoch);
        Assert.Null(await scheduler.CheckAsync(plan));
    }

    [Theory]
    [InlineData(true, "Under way")]
    [InlineData(false, "Stalled")]
    public void A_task_is_shown_as_under_way_only_while_a_process_drives_it(bool driven, string standing)
    {
        using var repo = Approved();
        Dispatched(repo);
        using var held = driven ? TaskLock.Take(Path.Combine(repo.TasksDirectory, "t"), "t") : null;

        Assert.Equal($"{standing}: TST-TK-1, for step a.", TaskLine(repo));
    }

    [Fact]
    public void An_escalated_task_is_shown_as_escalated_and_not_as_under_way()
    {
        using var repo = Approved();
        Dispatched(repo, Stopped);

        Assert.Equal("Escalated: TST-TK-1, for step a.", TaskLine(repo));
    }

    [Fact]
    public void A_task_over_budget_is_shown_as_over_budget()
    {
        using var repo = Approved();
        Dispatched(repo, new BudgetExceeded { Used = 10, Budget = 5 });

        Assert.Equal("Over budget: TST-TK-1, for step a.", TaskLine(repo));
    }

    [Fact]
    public void A_task_at_its_providers_limit_is_shown_as_at_the_provider_limit()
    {
        using var repo = Approved();
        Dispatched(repo, new ProviderLimitReached { StepId = "implement", Attempt = 1 });

        Assert.Equal("Provider limit: TST-TK-1, for step a.", TaskLine(repo));
    }

    [Fact]
    public void A_task_the_person_ended_is_shown_as_under_way_until_the_plan_drops_it()
    {
        using var repo = Approved();
        Dispatched(repo, Stopped, new GivenUp { By = "test" });

        Assert.Equal("Under way: TST-TK-1, for step a.", TaskLine(repo));
    }

    [Fact]
    public void A_plan_whose_document_reads_with_no_problems_is_shown_with_its_count_and_nothing_of_its_lines()
    {
        using var repo = Approved();

        Assert.Equal(["TST-PL-1 on tst/pl-1, landing in main: 0 of 2 steps done.", "Budget: 0 of 1000 weighted tokens used."], Shown(repo));
    }

    [Fact]
    public void A_step_line_in_the_bold_form_on_the_plans_branch_is_shown_as_an_error()
    {
        using var repo = Approved();
        OnBranch(repo, "# A plan\n\n- [x] **a** One.\n- [ ] **b** Land.\n");

        var shown = Shown(repo);

        Assert.Equal(5, shown.Length);
        Assert.Equal("TST-PL-1 on tst/pl-1, landing in main: 0 of 0 steps done.", shown[0]);
        Assert.Equal("Errors in TST-PL-1 on tst/pl-1:", shown[1]);
        Assert.StartsWith("  Line 3 ", shown[2]);
        Assert.StartsWith("  Line 4 ", shown[3]);
        Assert.Equal("Budget: 0 of 1000 weighted tokens used.", shown[4]);
    }

    [Fact]
    public void A_plan_whose_document_is_not_on_its_branch_says_so_in_place_of_the_count()
    {
        using var repo = Approved();
        OnBranch(repo, null);

        Assert.Equal(["TST-PL-1 on tst/pl-1, landing in main: docs/salon/plans/TST-PL-1-a-plan.md is not on tst/pl-1.", "Budget: 0 of 1000 weighted tokens used."], Shown(repo));
    }
}
