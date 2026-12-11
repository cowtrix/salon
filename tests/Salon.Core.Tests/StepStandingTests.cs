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
        var told = StepStanding.Of(Implement, FromDesk, Reviewed, inWorktree: true, Config);

<<<<<<< c0b7520c09f9242fa6829f139fe50e18d43b2d7a
        Assert.Equal(["## The goal", "## Your place", "## The workflow", "## How you work"], told.Split('\n').Where(l => l.StartsWith("## ", StringComparison.Ordinal)));
        Assert.Contains("step `implement` of task `TST-TK-7`", told, StringComparison.Ordinal);
        Assert.Contains("the workflow `reviewed`", told, StringComparison.Ordinal);
        Assert.Contains("`build` (`make`) and `test` (`make test`)", told, StringComparison.Ordinal);
        Assert.Contains("If `check` fails, the task goes back to `implement`, at most 2 times.\nIf `review` fails", told, StringComparison.Ordinal);
=======
        Assert.Contains("`implement`", told, StringComparison.Ordinal);
        Assert.Contains("`TST-TK-7`", told, StringComparison.Ordinal);
        Assert.Contains(Texts.Template("step-place-desk"), told, StringComparison.Ordinal);
        Assert.Contains("""
            - `implement`: an author, which changes files (you)
            - `check`: salon runs the checks `build` (`make`) and `test` (`make test`)
            - `review`: a reviewer of `implement`
            - `approve`: the user decides
            If `check` fails, the task goes back to `implement`, at most 2 times.
            If `review` fails, the task goes back to `implement`, at most 2 times.
            """, told, StringComparison.Ordinal);
>>>>>>> da11826de4bef06257d4efbd3ec230dfbe02f37e
    }

    [Fact]
    public void A_step_is_told_it_works_in_a_worktree_only_where_it_does()
    {
        var worktree = Texts.Template("step-worktree");

        Assert.Contains(worktree, StepStanding.Of(Implement, FromDesk, Reviewed, inWorktree: true, Config), StringComparison.Ordinal);
        Assert.DoesNotContain(worktree, StepStanding.Of(Implement, FromDesk, Reviewed, inWorktree: false, Config), StringComparison.Ordinal);
    }

    [Fact]
    public void Its_place_says_who_started_the_task_and_names_a_plans_owner_only_for_a_plans_task()
    {
        string Place(TaskState state) => StepStanding.Of(Implement, state, Reviewed, true, Config);

<<<<<<< c0b7520c09f9242fa6829f139fe50e18d43b2d7a
        var user = Place(new TaskState { TaskId = "t" });
        Assert.Contains("task `t`", user, StringComparison.Ordinal);
        Assert.Contains("The user started this task.", user, StringComparison.Ordinal);
        Assert.DoesNotContain("owner", user, StringComparison.Ordinal);
        Assert.DoesNotContain("owner", Place(FromDesk), StringComparison.Ordinal);

        var one = Place(FromDesk with { Plan = "TST-PL-2", PlanSteps = ["TST-PL-2c"] });
        Assert.Contains("step `TST-PL-2c` of plan `TST-PL-2`", one, StringComparison.Ordinal);
        Assert.Contains("owner", one, StringComparison.Ordinal);
        Assert.DoesNotContain("The Desk proposed", one, StringComparison.Ordinal);

        Assert.Contains("steps `TST-PL-2c`, `TST-PL-2d` and `TST-PL-2e` of plan `TST-PL-2`", Place(new TaskState { Plan = "TST-PL-2", PlanSteps = ["TST-PL-2c", "TST-PL-2d", "TST-PL-2e"] }), StringComparison.Ordinal);

        const string mends = "mends the branch of plan `TST-PL-2`";
        Assert.Contains(mends, Place(new TaskState { Plan = "TST-PL-2", Mend = "abc" }), StringComparison.Ordinal);
        Assert.Contains(mends, Place(new TaskState { Plan = "TST-PL-2" }), StringComparison.Ordinal);

        var building = Place(FromDesk with { PlanSteps = ["TST-PL-3b"] });
        Assert.Contains("builds step `TST-PL-3b` of plan `TST-PL-3`", building, StringComparison.Ordinal);
        Assert.DoesNotContain("owner", building, StringComparison.Ordinal);
        Assert.Contains("steps `TST-PL-3b` and `TST-PL-3c` of plan `TST-PL-3`", Place(new TaskState { TaskId = "t", PlanSteps = ["TST-PL-3b", "TST-PL-3c"] }), StringComparison.Ordinal);
=======
        string Filled(string template, string plan, string? steps = null) => Texts.Fill(template, steps is null
            ? new Dictionary<string, string> { ["plan"] = plan }
            : new Dictionary<string, string> { ["plan"] = plan, ["steps"] = steps });

        var desk = Texts.Template("step-place-desk");
        var user = Texts.Template("step-place-user");

        var started = Place(new TaskState { TaskId = "t" });
        Assert.Contains(user, started, StringComparison.Ordinal);
        Assert.DoesNotContain("owner", started, StringComparison.Ordinal);
        Assert.DoesNotContain("owner", Place(FromDesk), StringComparison.Ordinal);

        var one = Place(FromDesk with { Plan = "TST-PL-2", PlanSteps = ["TST-PL-2c"] });
        Assert.Contains(Filled("step-place-plan", "TST-PL-2", "step `TST-PL-2c`"), one, StringComparison.Ordinal);
        Assert.DoesNotContain(desk, one, StringComparison.Ordinal);

        var three = Place(new TaskState { Plan = "TST-PL-2", PlanSteps = ["TST-PL-2c", "TST-PL-2d", "TST-PL-2e"] });
        Assert.Contains(Filled("step-place-plan", "TST-PL-2", "steps `TST-PL-2c`, `TST-PL-2d` and `TST-PL-2e`"), three, StringComparison.Ordinal);

        var mends = Filled("step-place-mend", "TST-PL-2");
        Assert.Contains(mends, Place(new TaskState { Plan = "TST-PL-2", Mend = "abc" }), StringComparison.Ordinal);
        Assert.Contains(mends, Place(new TaskState { Plan = "TST-PL-2" }), StringComparison.Ordinal);

        Assert.Contains($"{desk} {Filled("step-place-builds", "TST-PL-3", "step `TST-PL-3b`")}", Place(FromDesk with { PlanSteps = ["TST-PL-3b"] }), StringComparison.Ordinal);
        Assert.Contains($"{user} {Filled("step-place-builds", "TST-PL-3", "steps `TST-PL-3b` and `TST-PL-3c`")}", Place(new TaskState { TaskId = "t", PlanSteps = ["TST-PL-3b", "TST-PL-3c"] }), StringComparison.Ordinal);
>>>>>>> da11826de4bef06257d4efbd3ec230dfbe02f37e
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
        Assert.Contains("It runs `make`.", narrowed, StringComparison.Ordinal);
        Assert.Contains("It runs `make test`.", narrowed, StringComparison.Ordinal);
        // `select` is the parameter of the test tool.
        Assert.Contains("`select`", narrowed, StringComparison.Ordinal);

        var whole = PromptBuilder.Build(Implement, 1, FromDesk, [], tools: ["test"], config: Config);
        Assert.Contains("It runs `make test`.", whole, StringComparison.Ordinal);
        Assert.DoesNotContain("`select`", whole, StringComparison.Ordinal);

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
            "`dotnet test --filter \"FullyQualifiedName~<name>|…\"`",
            PromptBuilder.Build(Implement, 1, FromDesk, [], tools: ["test"], selectTests: true, config: selecting),
            StringComparison.Ordinal);
        Assert.DoesNotContain("--filter", PromptBuilder.Build(Implement, 1, FromDesk, [], tools: ["test"], selectTests: true, config: Config), StringComparison.Ordinal);
    }
}
