using Salon.Core;

namespace Salon.Core.Tests;

public class RightsGapTests
{
    private static readonly SalonConfig Offering = SalonJson.ParseConfig("""
        { "models": { "strong": "m-mid" }, "rights": { "web-read": { "hosts": ["github.com", "docs.example.com"] } } }
        """);

    private static StepRight Web(params string[] hosts) => new() { Name = Rights.WebRead, Hosts = hosts };

    private static Step Author(string id, params StepRight[] rights) => new() { Id = id, Kind = StepKind.Author, Rights = rights };

    private static Workflow Flow(params Step[] steps) => new() { Id = "w", Steps = steps };

    [Fact]
    public void Preflight_refuses_rights_on_a_verifier_as_the_assembler_does()
    {
        var verifier = new Step { Id = "review", Kind = StepKind.Verify, Rights = [Web("github.com")] };

        var error = Assert.Single(Preflight.Check(Flow(verifier), Offering), e => e.Code == PreflightCode.RightNotOffered);

        Assert.Equal("review", error.StepId);
        Assert.Contains("writes nothing, and may not be granted rights", error.Message);
    }

    [Fact]
    public void A_verifier_holds_no_right_whatever_its_step_says()
    {
        Assert.Empty(Rights.HeldBy(new Step { Id = "review", Kind = StepKind.Verify, Rights = [Web("github.com")] }));
        Assert.Single(Rights.HeldBy(Author("write", Web("github.com"))));
        Assert.Empty(Rights.HeldBy(new Step { Id = "write", Kind = StepKind.Author }));
    }

    [Fact]
    public void Grants_are_the_same_however_their_hosts_are_ordered_or_spelt_and_none_shown_is_none()
    {
        Assert.True(Rights.SameGrants(Flow(Author("a", Web("github.com", "docs.example.com"))), Flow(Author("a", Web("docs.example.com", "GitHub.com")))));
        Assert.True(Rights.SameGrants(null, Flow(Author("a"))));
        Assert.True(Rights.SameGrants(null, null));
    }

    [Fact]
    public void Grants_differ_where_a_right_a_host_any_or_the_step_differs()
    {
        var shown = Flow(Author("a", Web("github.com")), Author("b"));

        Assert.False(Rights.SameGrants(null, shown));
        Assert.False(Rights.SameGrants(shown, Flow(Author("a"), Author("b"))));
        Assert.False(Rights.SameGrants(shown, Flow(Author("a", Web("github.com", "docs.example.com")), Author("b"))));
        Assert.False(Rights.SameGrants(shown, Flow(Author("a", new StepRight { Name = Rights.WebRead, Any = true }), Author("b"))));
        Assert.False(Rights.SameGrants(shown, Flow(Author("a"), Author("b", Web("github.com")))));
        Assert.False(Rights.SameGrants(shown, Flow(Author("a", Web("github.com"), new StepRight { Name = Rights.Search }), Author("b"))));
    }

    [Fact]
    public void A_steps_fetches_are_counted_over_every_attempt_and_a_refused_call_is_none()
    {
        TaskEvent[] log =
        [
            new ToolCallStarted { StepId = "a", Attempt = 1, Tool = Rights.FetchTool },
            new ToolCallStarted { StepId = "a", Attempt = 1, Tool = "build" },
            new ToolCallRefused { StepId = "a", Attempt = 1, Tool = Rights.FetchTool, Reason = "no" },
            new ToolCallStarted { StepId = "b", Attempt = 1, Tool = Rights.FetchTool },
            new ToolCallStarted { StepId = "a", Attempt = 2, Tool = Rights.FetchTool },
        ];

        var state = TaskState.Fold(log);

        Assert.Equal(2, state.Fetches["a"]);
        Assert.Equal(1, state.Fetches["b"]);
    }
}
