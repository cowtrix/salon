using Salon.Core;

namespace Salon.Core.Tests;

public class CannotDoTests
{
    private static readonly Workflow Flow = Workflows.WithLoops();

    private static readonly Workflow SelfLooping = Workflows.Valid(new Loop("implement", "implement", 2));

    private static readonly Step Implement = new()
    {
        Id = "implement",
        Kind = StepKind.Author,
        Role = "Implement the task.",
        Model = "strong",
        WriteScope = ["src/**"],
    };

    private static TaskState After(params TaskEvent[] events)
    {
        TaskEvent[] all = [new TaskStarted { TaskId = "r", WorkflowId = "w", BaseCommit = "c0", TaskBranch = "salon/r" }, .. events];
        return TaskState.Fold(all.Select((e, i) => e with { Seq = i + 1 }));
    }

    private static StepFinished Done(string step, int attempt, bool ok, string result = "", bool blocked = false) =>
        new() { StepId = step, Attempt = attempt, Succeeded = ok, Result = result, Blocked = blocked };

    private static string Prompt(IReadOnlyList<string>? tools) =>
        PromptBuilder.Build(Implement, 1, After(), [], tools: tools);

    [Fact]
    public void The_tool_is_named_cannot_do()
    {
        Assert.Equal("cannot_do", CannotDo.Tool);
    }

    [Fact]
    public void An_empty_reason_is_refused()
    {
        Assert.NotNull(CannotDo.Refusal(""));
    }

    [Fact]
    public void A_reason_of_the_longest_length_is_taken_and_one_character_more_is_not()
    {
        Assert.Equal(2000, CannotDo.LongestReason);
        Assert.Null(CannotDo.Refusal(new string('x', 2000)));
        Assert.Contains("2000", CannotDo.Refusal(new string('x', 2001)));
    }

    [Fact]
    public void A_blocked_step_finishing_is_one_line_that_keeps_that_it_was_blocked()
    {
        var line = SalonJson.SerializeEvent(Done("implement", 1, false, "no way", blocked: true) with { Seq = 3 });

        var parsed = Assert.IsType<StepFinished>(SalonJson.ParseEvent(line));

        Assert.True(parsed.Blocked);
        Assert.False(Assert.IsType<StepFinished>(SalonJson.ParseEvent(SalonJson.SerializeEvent(Done("implement", 1, false) with { Seq = 3 }))).Blocked);
    }

    [Fact]
    public void A_step_finished_blocked_marks_the_state_and_a_later_finish_clears_it()
    {
        var blocked = After(Done("implement", 1, false, "no way", blocked: true));
        var later = blocked.Apply(new Retried { StepId = "implement", From = "implement", Seq = 9 }).Apply(Done("implement", 2, true) with { Seq = 10 });

        Assert.True(blocked.Blocked);
        Assert.Equal(StepPhase.Failed, blocked.Phase);
        Assert.False(After(Done("implement", 1, false, "plain failure")).Blocked);
        Assert.False(later.Blocked);
    }

    [Fact]
    public void A_blocked_step_escalates_at_once_with_what_its_agent_said_even_with_loop_iterations_left()
    {
        var state = After(Done("implement", 1, false, "tried"), new LoopIteration { From = "implement", BackTo = "implement", Count = 1 }, Done("implement", 2, false, "src is read only", blocked: true));

        var next = Assert.IsType<Escalate>(Planner.Next(state, SelfLooping));

        Assert.Equal("implement", next.StepId);
        Assert.Equal("Step 'implement' cannot be done as asked. Its agent says: src is read only", next.Reason);
    }

    [Fact]
    public void A_failed_step_with_a_loop_loops_back_only_when_it_was_not_blocked()
    {
        var failed = After(Done("implement", 1, false, "cannot"));
        var blocked = After(Done("implement", 1, false, "cannot", blocked: true));

        Assert.IsType<LoopBack>(Planner.Next(failed, SelfLooping));
        Assert.IsType<Escalate>(Planner.Next(blocked, SelfLooping));
    }

    [Fact]
    public void A_failed_step_that_was_not_blocked_is_looped_back_as_before()
    {
        var state = After(Done("implement", 1, true), Done("check", 1, false, "red"));

        Assert.IsType<LoopBack>(Planner.Next(state, Flow));
    }

    [Fact]
    public void After_a_blocked_escalation_a_retry_runs_the_same_step_again()
    {
        var state = After(Done("implement", 1, false, "cannot", blocked: true), new Escalated { StepId = "implement", Reason = "r" }, new Retried { StepId = "implement", From = "implement" });

        var run = Assert.IsType<RunStep>(Planner.Next(state, Flow));

        Assert.Equal(("implement", 2), (run.Step.Id, run.Attempt));
    }

    [Fact]
    public void The_prompt_of_a_step_offered_the_tool_says_what_to_do_when_the_work_cannot_be_done()
    {
        var prompt = Prompt(["build", "cannot_do"]);

        Assert.Contains("## If the work cannot be done", prompt);
        Assert.Contains("call `cannot_do` and stop", prompt);
        Assert.Contains("`reason`", prompt);
        Assert.Contains("a step that changes nothing has failed.\n", prompt);
        Assert.DoesNotContain("only run again", prompt);
    }

    [Fact]
    public void The_prompt_does_not_list_the_tool_with_the_things_to_run()
    {
        var prompt = Prompt(["build", "cannot_do"]);

        var running = prompt[prompt.IndexOf("## Running things", StringComparison.Ordinal)..];
        Assert.Contains("- `build` builds the project.", running);
        Assert.DoesNotContain("- `cannot_do`", prompt);
    }

    [Fact]
    public void A_step_offered_only_the_tool_is_told_it_has_no_way_to_build()
    {
        var prompt = Prompt(["cannot_do"]);

        Assert.Contains("## If the work cannot be done", prompt);
        Assert.Contains("You have no shell and no way to build or run tests.", prompt);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("build")]
    public void A_step_not_offered_the_tool_has_no_section_about_it(string? tool)
    {
        var prompt = Prompt(tool is null ? null : [tool]);

        Assert.DoesNotContain("cannot be done", prompt);
        Assert.DoesNotContain("cannot_do", prompt);
    }
}
