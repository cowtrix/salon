using Salon.Core;

namespace Salon.Core.Tests;

public class StepRightsTests
{
    private const string Base = """
        "models": { "cheap": "m-small", "strong": "m-mid", "verifier": "m-big" },
        "checks": { "build": "make" },
        "scopes": { "docs": { "paths": ["docs/guide/**"] } }
        """;

    private static readonly SalonConfig Offering = SalonJson.ParseConfig($$"""
        { {{Base}}, "rights": { "web-read": { "hosts": ["github.com", "docs.example.com"] }, "search": { "provider": "brave" } } }
        """);

    private static readonly SalonConfig OfferingAny = SalonJson.ParseConfig($$"""
        { {{Base}}, "rights": { "web-read": { "hosts": ["github.com"], "any": true } } }
        """);

    private static readonly SalonConfig OfferingNothing =SalonJson.ParseConfig($"{{ {Base} }}");

    private static string Doc(string rights, string kind = "write", string territories = """["docs"]""") =>
        $$"""
        { "id": "w", "steps": [
          { "id": "write", "step": "{{kind}}", "model": "strong", "territories": {{territories}}, "rights": {{rights}} },
          { "id": "review", "step": "review-docs", "model": "verifier", "verifies": ["write"] },
          { "id": "approve", "step": "approve" } ] }
        """;

    private static Assembled Build(string rights, SalonConfig config) => Assembly.Build(Doc(rights), config);

    private static string Refused(string rights, SalonConfig config)
    {
        var built = Build(rights, config);
        Assert.Null(built.Workflow);
        return string.Join(" | ", built.Problems);
    }

    [Fact]
    public void A_right_the_repository_does_not_offer_is_refused_with_the_reason()
    {
        var problem = Refused("""[{ "name": "web-read", "hosts": ["github.com"] }]""", OfferingNothing);
        Assert.Contains("web-read", problem);
        Assert.Contains("does not offer", problem);
        Assert.Contains("It offers none", problem);

        Assert.Contains("'shell'", Refused("""[{ "name": "shell" }]""", Offering));
        Assert.Contains("'write'", Refused("""[{ "name": "write" }]""", Offering));
        Assert.Contains("'search'", Refused("""[{ "name": "search" }]""", OfferingNothing));
    }

    [Fact]
    public void A_host_off_the_offered_list_is_refused()
    {
        var problem = Refused("""[{ "name": "web-read", "hosts": ["github.com", "evil.example"] }]""", Offering);
        Assert.Contains("'evil.example'", problem);
        Assert.Contains("github.com, docs.example.com", problem);
        Assert.DoesNotContain("for the host 'github.com'", problem);
    }

    [Fact]
    public void A_narrower_list_is_accepted_and_kept()
    {
        var built = Build("""[{ "name": "web-read", "hosts": ["GitHub.com"] }]""", Offering);

        Assert.Empty(built.Problems);
        var right = Assert.Single(built.Workflow!.Steps[0].Rights!);
        Assert.Equal("web-read", right.Name);
        Assert.Equal(["GitHub.com"], right.Hosts);
        Assert.Empty(Assembly.Hold(built.Workflow, Offering));
        Assert.Empty(Preflight.Check(built.Workflow, Offering));
    }

    [Fact]
    public void Any_is_refused_while_not_offered_and_accepted_when_it_is()
    {
        var problem = Refused("""[{ "name": "web-read", "any": true }]""", Offering);
        Assert.Contains("any host", problem);
        Assert.Contains("does not offer", problem);

        Assert.Empty(Build("""[{ "name": "web-read", "any": true }]""", OfferingAny).Problems);
    }

    [Fact]
    public void A_grant_that_names_no_host_or_both_is_refused()
    {
        Assert.Contains("no host", Refused("""[{ "name": "web-read" }]""", Offering));
        Assert.Contains("both", Refused("""[{ "name": "web-read", "any": true, "hosts": ["github.com"] }]""", OfferingAny));
        Assert.Contains("more than once", Refused("""[{ "name": "search" }, { "name": "search" }]""", Offering));
        Assert.Contains("takes none", Refused("""[{ "name": "search", "hosts": ["github.com"] }]""", Offering));
        Assert.Empty(Build("""[{ "name": "search" }]""", Offering).Problems);
    }

    [Fact]
    public void Preflight_refuses_what_hold_refuses_for_a_stored_workflow()
    {
        var workflow = Assembly.Build(Doc("""[{ "name": "web-read", "hosts": ["github.com"] }]"""), Offering).Workflow!;

        var error = Assert.Single(Preflight.Check(workflow, OfferingNothing), e => e.Code == PreflightCode.RightNotOffered);
        Assert.Equal("write", error.StepId);
        Assert.Contains("does not offer", error.Message);
        Assert.NotEmpty(Assembly.Hold(workflow, OfferingNothing));
    }

    [Fact]
    public void Rights_on_a_non_author_are_refused_not_dropped()
    {
        var steps = """
            { "id": "write", "step": "write", "model": "strong", "territories": ["docs"] },
            { "id": "review", "step": "review-docs", "model": "verifier", "verifies": ["write"], "rights": [{ "name": "search" }] },
            { "id": "approve", "step": "approve" }
            """;
        var built = Assembly.Build($$"""{ "id": "w", "steps": [ {{steps}} ] }""", Offering);

        Assert.Null(built.Workflow);
        Assert.Contains("Step 'review' writes nothing, and may not be granted rights", string.Join(" | ", built.Problems));
    }

    [Fact]
    public void A_step_with_no_rights_serialises_exactly_as_before()
    {
        var built = Assembly.Build(Doc("[]"), Offering);
        Assert.Empty(built.Problems);
        Assert.Null(built.Workflow!.Steps[0].Rights);
        Assert.DoesNotContain("rights", SalonJson.Serialize(built.Workflow));

        var step = new Step { Id = "s", Kind = StepKind.Author };
        Assert.DoesNotContain("rights", SalonJson.Serialize(new Workflow { Id = "w", Steps = [step] }));
    }

    [Fact]
    public void A_step_with_rights_round_trips()
    {
        var workflow = new Workflow
        {
            Id = "w",
            Steps =
            [
                new Step
                {
                    Id = "s",
                    Kind = StepKind.Author,
                    Rights = [new StepRight { Name = "web-read", Hosts = ["github.com"] }, new StepRight { Name = "web-read2", Any = true }],
                },
            ],
        };

        var json = SalonJson.Serialize(workflow);
        var back = SalonJson.ParseWorkflow(json).Steps[0].Rights!;

        Assert.Equal(2, back.Count);
        Assert.Equal("web-read", back[0].Name);
        Assert.Equal(["github.com"], back[0].Hosts);
        Assert.False(back[0].Any);
        Assert.True(back[1].Any);
        Assert.Null(back[1].Hosts);
        Assert.Equal(json, SalonJson.Serialize(SalonJson.ParseWorkflow(json)));
    }

    [Fact]
    public void An_assembled_step_may_give_rights_and_a_null_in_them_is_refused()
    {
        Assert.Empty(Build("""[{ "name": "search" }]""", Offering).Problems);
        Assert.Contains("could not be read", string.Join(" | ", Build("[null]", Offering).Problems));
    }

    [Fact]
    public void SAL010_a_step_that_is_not_a_provider_step_holds_no_right()
    {
        var workflow = new Workflow
        {
            Id = "w",
            Steps =
            [
                new Step { Id = "c", Kind = StepKind.Check, Checks = ["build"], Rights = [new StepRight { Name = "search" }] },
                new Step { Id = "g", Kind = StepKind.HumanGate, Rights = [new StepRight { Name = "search" }] },
            ],
        };

        var violations = Validator.Validate(workflow).Where(v => v.Code == Validator.RightOnNonProviderStep).ToList();

        Assert.Equal("SAL010", Validator.RightOnNonProviderStep);
        Assert.Equal(["c", "g"], violations.Select(v => v.StepId));
        Assert.DoesNotContain(Validator.Validate(workflow with { Steps = [.. workflow.Steps.Select(s => s with { Rights = null })] }),
            v => v.Code == Validator.RightOnNonProviderStep);
    }
}
