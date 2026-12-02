using Salon.Core;

namespace Salon.Core.Tests;

public class StepStandingTests
{
    private static readonly Workflow Reviewed = new()
    {
        Id = "reviewed",
        Steps =
        [
            new Step { Id = "implement", Kind = StepKind.Author, Role = "Implement the task.", WriteScope = ["src/**"] },
            new Step { Id = "check", Kind = StepKind.Check, Checks = ["build", "test"] },
            new Step { Id = "review", Kind = StepKind.Verify, Role = "Review the change.", Verifies = ["implement"] },
            new Step { Id = "approve", Kind = StepKind.HumanGate },
        ],
        Loops = [new Loop("check", "implement", 2), new Loop("review", "implement", 2)],
    };

    private static readonly SalonConfig Config = new()
    {
        Models = new Dictionary<string, string> { ["strong"] = "a" },
        Checks = new Dictionary<string, string> { ["build"] = "make", ["test"] = "make test" },
    };

    private static readonly TaskState FromDesk = new() { TaskId = "20261202-0900-reviewed", Address = "TST-TK-7", DispatchedBy = Desk.Dispatcher };

    private static Step Implement => Reviewed.Steps[0];

    [Fact]
    public void A_step_is_told_the_goal_its_place_its_workflow_and_how_it_works()
    {
        Assert.Equal("""
            You are the agent of one step of a task in salon, an orchestrator that runs coding tasks.

            ## The goal

            Salon works toward the good of this project: the work the user means to have done, done well. Work done well is correct, is clear to the next person who reads it, and fits the code around it. Your step is one part of that. Where what you are asked is not good for the project, say so in your last message.

            ## Your place

            The user decides what is done. The repository has a Desk, a long-standing agent the user talks to, which proposes tasks. A task takes one piece of work through the steps of a workflow. You are step `implement` of task `TST-TK-7`. The Desk proposed this task and the user approved it. What the task cannot settle, it escalates for a decision.

            ## The workflow

            This task runs the workflow `reviewed`. Its steps, in order:
            - `implement`: an author, which changes files (you)
            - `check`: salon runs the checks `build` (`make`) and `test` (`make test`)
            - `review`: a reviewer of `implement`
            - `approve`: the user decides
            If `check` fails, the task goes back to `implement`, at most 2 times.
            If `review` fails, the task goes back to `implement`, at most 2 times.

            ## How you work

            You work in a worktree: a copy of the project made for your step from the task's branch. Change the project's files only where this prompt says you may. Make no commits, branches or merges: salon does those itself.

            Write as the project writes: follow the conventions of its code, and of the project's own files where any are given.

            Your last message is kept as your step's result, and people and later steps may read it. Say what you did or found, what you left undone and why, and what you could not verify.
            """, StepStanding.Of(Implement, FromDesk, Reviewed, inWorktree: true, Config));
    }

    [Fact]
    public void A_step_is_told_it_works_in_a_worktree_only_where_it_does()
    {
        var without = StepStanding.Of(Implement, FromDesk, Reviewed, inWorktree: false, Config);

        Assert.DoesNotContain("worktree", without, StringComparison.Ordinal);
        Assert.Contains("## How you work\n\nChange the project's files only where", without, StringComparison.Ordinal);
    }

    [Fact]
    public void Its_place_says_who_started_the_task_and_names_a_plans_owner_only_for_a_plans_task()
    {
        string Place(TaskState state) => StepStanding.Of(Implement, state, Reviewed, true, Config);

        var user = Place(new TaskState { TaskId = "t" });
        Assert.Contains("You are step `implement` of task `t`. The user started this task. What the task cannot settle, it escalates for a decision.", user, StringComparison.Ordinal);
        Assert.DoesNotContain("owner", user, StringComparison.Ordinal);
        Assert.DoesNotContain("owner", Place(FromDesk), StringComparison.Ordinal);

        var one = Place(FromDesk with { Plan = "TST-PL-2", PlanSteps = ["TST-PL-2c"] });
        Assert.Contains("The task does step `TST-PL-2c` of plan `TST-PL-2`, which the user approved. An approved plan has an owner, an agent that looks after the plan's tasks. Once this task's review passes, salon merges it into the plan's branch, and the user sees it at a gate of the plan. What the task cannot settle", one, StringComparison.Ordinal);
        Assert.DoesNotContain("The Desk proposed", one, StringComparison.Ordinal);

        Assert.Contains("The task does steps `TST-PL-2c`, `TST-PL-2d` and `TST-PL-2e` of plan `TST-PL-2`", Place(new TaskState { Plan = "TST-PL-2", PlanSteps = ["TST-PL-2c", "TST-PL-2d", "TST-PL-2e"] }), StringComparison.Ordinal);

        const string mends = "The task mends the branch of plan `TST-PL-2`, which the user approved. An approved plan has an owner";
        Assert.Contains(mends, Place(new TaskState { Plan = "TST-PL-2", Mend = "abc" }), StringComparison.Ordinal);
        Assert.Contains(mends, Place(new TaskState { Plan = "TST-PL-2" }), StringComparison.Ordinal);

        Assert.Contains("You are step `implement` of task `TST-TK-7`. The Desk proposed this task and the user approved it. The task builds step `TST-PL-3b` of plan `TST-PL-3`, which is not approved, so salon ticks nothing of the plan for it: the task ticks in the plan what it builds. What the task cannot settle", Place(FromDesk with { PlanSteps = ["TST-PL-3b"] }), StringComparison.Ordinal);
        Assert.Contains("The user started this task. The task builds steps `TST-PL-3b` and `TST-PL-3c` of plan `TST-PL-3`", Place(new TaskState { TaskId = "t", PlanSteps = ["TST-PL-3b", "TST-PL-3c"] }), StringComparison.Ordinal);
    }

    [Fact]
    public void Its_workflow_is_listed_as_the_task_runs_it_with_its_own_step_marked()
    {
        var review = StepStanding.Of(Reviewed.Steps[2], FromDesk, Reviewed, true, Config);
        Assert.Contains("- `implement`: an author, which changes files\n", review, StringComparison.Ordinal);
        Assert.Contains("- `review`: a reviewer of `implement` (you)\n", review, StringComparison.Ordinal);

        var ofPlan = StepStanding.Of(Implement, FromDesk, Reviewed.WithoutLastUsersGate(), true, Config);
        Assert.DoesNotContain("`approve`", ofPlan, StringComparison.Ordinal);
        Assert.Contains("- `review`: a reviewer of `implement`\nIf `check` fails", ofPlan, StringComparison.Ordinal);

        var other = new Workflow
        {
            Id = "w",
            Steps =
            [
                new Step { Id = "look", Kind = StepKind.Author },
                new Step { Id = "tests", Kind = StepKind.Check, Checks = ["test"] },
                new Step { Id = "both", Kind = StepKind.Verify, Verifies = ["look", "tests"] },
                new Step { Id = "midway", Kind = StepKind.HumanGate, GoesTo = GateTo.Desk },
                new Step { Id = "approve", Kind = StepKind.HumanGate },
            ],
            Loops = [new Loop("both", "look", 1)],
        };
        Assert.Contains("""
            - `look`: an author, which changes no file (you)
            - `tests`: salon runs the check `test`
            - `both`: a reviewer of `look` and `tests`
            - `midway`: the Desk is given a turn, and the user decides
            - `approve`: the user decides
            If `both` fails, the task goes back to `look`, at most once.
            """, StepStanding.Of(other.Steps[0], new TaskState { TaskId = "t" }, other, true, config: null), StringComparison.Ordinal);
    }

    [Fact]
    public void The_prompt_begins_with_the_standing_text_and_then_the_role_where_the_workflow_is_given()
    {
        var prompt = PromptBuilder.Build(Implement, 1, FromDesk, [], config: Config, workflow: Reviewed, inWorktree: true);

        Assert.StartsWith(StepStanding.Of(Implement, FromDesk, Reviewed, true, Config) + "\n\nImplement the task.\n", prompt, StringComparison.Ordinal);
        Assert.StartsWith("Implement the task.\n", PromptBuilder.Build(Implement, 1, FromDesk, [], config: Config), StringComparison.Ordinal);
    }

    [Fact]
    public void The_build_and_test_tools_say_what_they_run_and_an_author_is_told_to_run_only_the_tests_it_needs()
    {
        var narrowed = PromptBuilder.Build(Implement, 1, FromDesk, [], tools: ["build", "test"], selectTests: true, config: Config);
        Assert.Contains("- `build` builds the project. It runs `make`. It returns", narrowed, StringComparison.Ordinal);
        Assert.Contains("- `test` runs the project's tests. It runs `make test`. Give `select`", narrowed, StringComparison.Ordinal);
        Assert.Contains("Run the tests you added and those your change may have broken, by name. Do not run the whole suite: salon runs the workflow's checks after your step.", narrowed, StringComparison.Ordinal);

        var whole = PromptBuilder.Build(Implement, 1, FromDesk, [], tools: ["test"], config: Config);
        Assert.Contains("- `test` runs all of the project's tests. It runs `make test`. It cannot be narrowed", whole, StringComparison.Ordinal);
        Assert.Contains("Call it only where you need to know before you finish: salon runs the workflow's checks after your step.", whole, StringComparison.Ordinal);

        var told = new SalonConfig { Models = Config.Models, Checks = Config.Checks, Tools = new ToolsConfig { Build = new ToolCommand { Command = "make all" } } };
        Assert.Contains("It runs `make all`.", PromptBuilder.Build(Implement, 1, FromDesk, [], tools: ["build"], config: told), StringComparison.Ordinal);
        Assert.DoesNotContain("It runs", PromptBuilder.Build(Implement, 1, FromDesk, [], tools: ["build", "test"]), StringComparison.Ordinal);
    }

    [Fact]
    public void The_test_tool_says_what_it_runs_given_a_selection()
    {
        var selecting = new SalonConfig
        {
            Models = Config.Models,
            Checks = Config.Checks,
            Tools = new ToolsConfig { Test = new ToolCommand { Selected = "dotnet test --filter {selection}", Each = "FullyQualifiedName~{name}", Join = "|" } },
        };

        Assert.Contains(
            "Give `select` a list of test class or method names to run only those: it then runs `dotnet test --filter \"FullyQualifiedName~<name>|…\"`. It returns",
            PromptBuilder.Build(Implement, 1, FromDesk, [], tools: ["test"], selectTests: true, config: selecting),
            StringComparison.Ordinal);
        Assert.Contains("to run only those. It returns", PromptBuilder.Build(Implement, 1, FromDesk, [], tools: ["test"], selectTests: true, config: Config), StringComparison.Ordinal);
    }
}
