using Salon.Core;

namespace Salon.Core.Tests;

public sealed class SpecialistGrantsTests
{
    private static SpecialistActivation Accepted(SpecialistDefinition definition, params string[] writes) =>
        new("migration", true, new Specialist("migration.json", definition, writes), null);

    private static Specialist Reduced(SpecialistDefinition accepted, SpecialistDefinition committed) =>
        SpecialistGrants.Reduced(Accepted(accepted), new Specialist("migration.json", committed, [])).Accepted!;

    [Theory]
    [InlineData("a.org b.org", "b.org c.org", "b.org")]
    [InlineData("any", "b.org", "b.org")]
    [InlineData("a.org", "any", "a.org")]
    [InlineData("a.org", "c.org", "")]
    public void A_right_reaches_only_the_hosts_both_grants_reach(string accepted, string committed, string holds)
    {
        static SpecialistDefinition Reading(string hosts) => new()
        {
            Rights = [hosts == "any" ? new() { Name = "web-read", Any = true } : new() { Name = "web-read", Hosts = hosts.Split(' ') }],
        };

        var rights = Reduced(Reading(accepted), Reading(committed)).Definition.Rights;

        Assert.Equal(holds, string.Join(' ', rights.SelectMany(r => r.Any ? ["any"] : r.Hosts!)));
    }

    [Theory]
    [InlineData("a.org b.org", "b.org", true)]
    [InlineData("any", "b.org", true)]
    [InlineData("a.org", "b.org", false)]
    [InlineData("a.org", "any", false)]
    [InlineData("", "b.org", false)]
    public void A_delegated_step_may_reach_only_web_hosts_within_the_grant(string granted, string asked, bool runs)
    {
        static StepRight[] Reading(string hosts) => hosts switch
        {
            "" => [],
            "any" => [new() { Name = "web-read", Any = true }],
            _ => [new() { Name = "web-read", Hosts = hosts.Split(' ') }],
        };
        var grant = new Specialist("writer.json", new SpecialistDefinition { Name = "writer", Workflows = ["read"], Rights = Reading(granted) }, ["src/**"]);
        var workflow = new Workflow
        {
            Id = "read",
            Steps = [new Step { Id = "write", Kind = StepKind.Author, WriteScope = ["src/**"], Rights = Reading(asked) }],
        };

        var refusals = new DelegatedAuthority(grant, Territory: null, Protected: []).Refusals(workflow);

        Assert.Equal(runs, refusals.Count == 0);
    }

    [Fact]
    public void A_listener_keeps_only_what_it_heard_before_and_still_does()
    {
        var accepted = new SpecialistDefinition
        {
            Listeners =
            [
                new() { Name = "narrowed", Paths = ["docs/**"] },
                new() { Name = "removed", Assignment = ["message"] },
                new() { Name = "turned", Paths = ["docs/**"], Origin = "own" },
                new() { Name = "widened", Assignment = ["message"], Origin = "others" },
            ],
        };
        var committed = new SpecialistDefinition
        {
            Listeners =
            [
                new() { Name = "added", Assignment = ["message"] },
                new() { Name = "narrowed", Paths = ["docs/plan/a.md"] },
                new() { Name = "turned", Paths = ["docs/**"], Origin = "others" },
                new() { Name = "widened", Assignment = ["message", "activated"], Paths = ["src/**"], Origin = "any" },
            ],
        };

        var listeners = Reduced(accepted, committed).Definition.Listeners;

        Assert.Equal(["narrowed", "widened"], listeners.Select(l => l.Name));
        Assert.Equal(["docs/plan/a.md"], listeners[0].Paths);
        Assert.Equal(["message"], listeners[1].Assignment);
        Assert.Empty(listeners[1].Paths);
        Assert.Equal("others", listeners[1].Origin);
    }

    [Fact]
    public void What_the_definition_withdrew_is_kept_while_something_else_waits_and_dropped_once_nothing_does()
    {
        var accepted = new SpecialistDefinition { Cap = 300_000, Workflows = ["light"] };
        var committed = new Specialist("migration.json", new SpecialistDefinition { Cap = 150_000, Workflows = ["light", "reviewed"] }, []);

        var reduced = SpecialistGrants.Reduced(Accepted(accepted), committed);
        var again = SpecialistGrants.Reduced(reduced, committed);
        var standing = SpecialistGrants.Standing("migration", again, committed, []);

        var withdrawn = Assert.Single(standing.Withdrawn);
        Assert.Equal(("Cap", "300,000 tokens", "150,000 tokens"), (withdrawn.Field, withdrawn.Accepted, withdrawn.Committed));
        var settled = SpecialistGrants.Reduced(again with { Accepted = committed }, committed);
        Assert.Empty(settled.Withdrawn);
    }

    [Theory]
    [InlineData("src/**", "src/*.cs", "src/*.cs")]
    [InlineData("docs/a.md", "docs/*.md", "docs/a.md")]
    [InlineData("docs/**", "src/**", "")]
    [InlineData("src/*/a/**", "src/b/**", "")]
    public void Writing_is_never_wider_than_what_was_accepted_and_what_is_committed(string accepted, string committed, string holds)
    {
        var reduced = SpecialistGrants.Reduced(Accepted(new(), accepted), new Specialist("migration.json", new(), [committed]));

        Assert.Equal(holds, string.Join(' ', reduced.Accepted!.Writes));
    }
}
