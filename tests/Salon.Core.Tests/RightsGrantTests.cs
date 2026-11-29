using Salon.Core;

namespace Salon.Core.Tests;

public class RightsGrantTests
{
    private static readonly DateTimeOffset T0 = new(2026, 11, 29, 9, 0, 0, TimeSpan.Zero);

    private static readonly IReadOnlyList<StepRight> Held = [new StepRight { Name = "web-read", Hosts = ["docs.example.com", "example.org"] }, new StepRight { Name = "search" }];

    private static readonly Workflow Flow = new()
    {
        Id = "w",
        Steps =
        [
            new Step { Id = "write", Kind = StepKind.Author, Role = "implementer", Model = "strong", Territories = ["docs/**"], Rights = Held },
            new Step { Id = "plain", Kind = StepKind.Author, Role = "implementer", Model = "strong", Territories = ["src/**"] },
        ],
    };

    private static List<TaskEvent> Log(params TaskEvent[] events)
    {
        var all = new List<TaskEvent>
        {
            new TaskStarted { TaskId = "t", WorkflowId = "w", BaseCommit = "c0", TaskBranch = "b", Models = new Dictionary<string, string> { ["strong"] = "m" } },
        };
        all.AddRange(events);
        return [.. all.Select((e, i) => e with { Seq = i + 1, At = T0.AddSeconds(i) })];
    }

    [Fact]
    public void The_event_is_one_line_and_comes_back_whole_with_each_rights_parameters()
    {
        var granted = new RightsGranted { StepId = "write", Attempt = 1, Rights = [.. Held, new StepRight { Name = "web-read", Any = true }] };

        var line = SalonJson.SerializeEvent(granted with { Seq = 4, At = DateTimeOffset.UnixEpoch });
        var parsed = Assert.IsType<RightsGranted>(SalonJson.ParseEvent(line));

        Assert.DoesNotContain('\n', line);
        Assert.Contains("\"rightsGranted\"", line);
        Assert.Equal(("write", 1), (parsed.StepId, parsed.Attempt));
        Assert.Equal(["web-read", "search", "web-read"], parsed.Rights.Select(r => r.Name));
        Assert.Equal(["docs.example.com", "example.org"], parsed.Rights[0].Hosts);
        Assert.Null(parsed.Rights[1].Hosts);
        Assert.True(parsed.Rights[2].Any);
    }

    [Fact]
    public void The_state_holds_the_rights_each_step_was_granted_and_a_step_with_none_is_absent()
    {
        var state = TaskState.Fold(Log(
            new StepStarted { StepId = "write", Attempt = 1, BaseCommit = "c0" },
            new RightsGranted { StepId = "write", Attempt = 1, Rights = Held },
            new StepStarted { StepId = "plain", Attempt = 1, BaseCommit = "c0" }));

        Assert.Equal(Held, state.Granted["write"]);
        Assert.False(state.Granted.ContainsKey("plain"));
    }

    [Fact]
    public void The_view_carries_the_grant_on_the_attempt_it_was_made_for()
    {
        var view = TaskView.Build("t", Flow, Log(
            new StepStarted { StepId = "write", Attempt = 1, BaseCommit = "c0" },
            new RightsGranted { StepId = "write", Attempt = 1, Rights = Held },
            new StepFinished { StepId = "write", Attempt = 1, Succeeded = false },
            new StepStarted { StepId = "write", Attempt = 2, BaseCommit = "c0" },
            new StepStarted { StepId = "plain", Attempt = 1, BaseCommit = "c0" }));

        var write = view.FindStep("write")!;
        Assert.Equal(Held, write.Attempts[0].Granted);
        Assert.Empty(write.Attempts[1].Granted);
        Assert.Empty(view.FindStep("plain")!.Attempts[0].Granted);
    }

    [Fact]
    public void A_log_without_the_event_still_reads_and_folds()
    {
        var log = Log(
            new StepStarted { StepId = "write", Attempt = 1, BaseCommit = "c0" },
            new StepFinished { StepId = "write", Attempt = 1, Succeeded = true });
        var reread = log.Select(e => SalonJson.ParseEvent(SalonJson.SerializeEvent(e))).ToList();

        var state = TaskState.Fold(reread);
        var view = TaskView.Build("t", Flow, reread);

        Assert.Empty(state.Granted);
        Assert.Empty(view.FindStep("write")!.Attempts[0].Granted);
    }
}
