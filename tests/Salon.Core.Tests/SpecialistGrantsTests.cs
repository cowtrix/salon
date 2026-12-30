using System.Globalization;
using System.Text.Json;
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

    // Each side and what holds is "hours path path…", with "" for no samples. Hours alone are every path.
    [Theory]
    [InlineData("", "24", "", true)]
    [InlineData("24", "", "", false)]
    [InlineData("24", "12", "24", true)]
    [InlineData("12", "24", "24", false)]
    [InlineData("24 src/**", "24", "24 src/**", true)]
    [InlineData("24", "24 src/**", "24 src/**", false)]
    [InlineData("24 src/**", "24 src/a/**", "24 src/a/**", false)]
    [InlineData("24 src/a/**", "24 src/**", "24 src/a/**", true)]
    [InlineData("24 src/**", "24 docs/**", "", true)]
    [InlineData("12 src/a/**", "24 src/**", "24 src/a/**", true)]
    [InlineData("24 src/** docs/**", "24 docs/** src/**", "24 docs/** src/**", false)]
    public void Samples_are_never_more_often_or_from_more_paths_than_both_sides_ask(string accepted, string committed, string holds, bool waits)
    {
        static SpecialistDefinition Sampling(string samples) => new()
        {
            Samples = samples.Split(' ') is [var hours, .. var paths] && hours.Length > 0
                ? new() { EveryHours = int.Parse(hours, CultureInfo.InvariantCulture), Paths = paths }
                : null,
        };
        var now = new Specialist("migration.json", Sampling(committed), []);

        var reduced = SpecialistGrants.Reduced(Accepted(Sampling(accepted)), now);
        var standing = SpecialistGrants.Standing("migration", reduced, now, []);

        var samples = reduced.Accepted!.Definition.Samples;
        Assert.Equal(holds, samples is null ? "" : string.Join(' ', samples.Paths.Prepend(samples.EveryHours.ToString(CultureInfo.InvariantCulture))));
        Assert.Equal(waits, standing.Difference is not null);
    }

    [Fact]
    public void The_samples_row_states_the_rate_and_the_paths_and_another_order_of_them_is_no_change()
    {
        static Specialist Sampling(params string[] paths) =>
            new("migration.json", new() { Samples = new() { EveryHours = 24, Paths = paths } }, []);

        var row = Assert.Single(SpecialistGrants.Changes(new Specialist("migration.json", new(), []), Sampling("src/**")));

        Assert.Equal(("Samples", "None"), (row.Field, row.Accepted));
        Assert.Contains("24 hours", row.Committed);
        Assert.Contains("src/**", row.Committed);
        Assert.Empty(SpecialistGrants.Changes(Sampling("docs/**", "src/**"), Sampling("src/**", "docs/**")));
    }

    [Fact]
    public void A_difference_declined_before_there_were_samples_stays_declined()
    {
        var was = new Specialist("migration.json", new() { Cap = 1 }, []);
        var now = new Specialist("migration.json", new() { Cap = 2 }, []);
        // What a build without the key kept: the serialised difference, with no word of samples.
        var declined = JsonSerializer.Serialize(new SpecialistDifference(was, now));
        Assert.DoesNotContain("Samples", declined, StringComparison.OrdinalIgnoreCase);

        var standing = SpecialistGrants.Standing("migration", new("migration", true, was, declined), now, []);

        Assert.True(standing.Declined);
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

        var refusals = new DelegatedAuthority(grant, Territory: null, Protected: []).Refusals(workflow, grantName: "read");

        Assert.Equal(runs, refusals.Count == 0);
    }

    [Fact]
    public void Each_way_a_specialist_cannot_run_gives_its_own_reason_and_what_to_do_next()
    {
        const string File = "docs/salon/specialists/migration.json";
        var definition = new SpecialistDefinition { Name = "migration" };
        var sound = new Specialist(File, definition, []);
        static string? Why(SpecialistActivation? activation, Specialist? committed, params string[] problems) =>
            SpecialistGrants.Standing("migration", activation is null ? null : SpecialistGrants.Reduced(activation, committed), committed, problems).CannotRun();
        var lapsed = SpecialistGrants.Reduced(Accepted(definition), null);

        var broken = Why(Accepted(definition), null, "The cap is too high.", "The definition gives no goal.")!;
        var neverActivated = Why(null, null, "The cap is too high.")!;
        var gone = Why(Accepted(definition), null)!;
        var returned = Why(lapsed, sound)!;
        var declined = Why(lapsed with { Declined = new SpecialistDifference(null, sound).Fingerprint }, sound)!;

        Assert.All([broken, neverActivated, gone, returned, declined], why => Assert.StartsWith("migration cannot run", why));
        Assert.All([broken, neverActivated, gone], why => Assert.Contains(File, why));
        Assert.Contains("The cap is too high. The definition gives no goal.", broken);
        Assert.Contains("confirm", broken);
        Assert.Contains("activate migration", neverActivated);
        Assert.Contains("Restore", gone);
        Assert.Contains("archive", gone);
        Assert.All([returned, declined], why =>
        {
            Assert.Contains("Confirm", why);
            Assert.DoesNotContain("cannot be used", why);
            Assert.DoesNotContain("Correct", why);
        });
        Assert.Contains("declined", declined);
        Assert.Null(Why(Accepted(definition), sound));
        Assert.Null(Why(null, sound));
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
