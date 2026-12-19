using AngleSharp.Dom;
using Bunit;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;
using Salon.Core;
using Salon.UI.World;

namespace Salon.UI.Tests;

/// <summary>The person's moves on a Specialist, made from its column and walked in the mock's operating scene.</summary>
public class SpecialistOperationsTests : PlaneContext
{
    public SpecialistOperationsTests()
    {
        Open("specialist-operations");
        Services.AddSingleton<ISpecialistCommands>(World);
    }

    private IRenderedComponent<SpecialistOperations> Moves(string name) =>
        Render<SpecialistOperations>(p => p.Add(x => x.Repository, "demo").Add(x => x.Name, name));

    private static IElement Button(IRenderedComponent<SpecialistOperations> moves, string text) =>
        moves.FindAll("button").First(b => b.TextContent.Trim() == text);

    private static IRenderedComponent<SpecialistOperations> ArchiveModalOf(IRenderedComponent<SpecialistOperations> moves)
    {
        Button(moves, "Archive").Click();
        Assert.NotEmpty(moves.FindAll("[role=dialog]"));
        return moves;
    }

    [Fact]
    public void An_inactive_specialist_shows_its_definition_with_its_cap_and_offers_activation_apart_from_the_moves()
    {
        var moves = Moves("dormant");

        Assert.Equal("Definition", moves.Find("h3").TextContent);
        Assert.Contains("200,000 tokens", moves.Find(".grant-comparison").TextContent);
        Assert.Equal("Activate", moves.Find(".specialist-decide button").TextContent);
        Assert.DoesNotContain(moves.FindAll(".specialist-moves button"), b => b.TextContent == "Activate");
    }

    [Fact]
    public void Activating_a_definition_that_changed_meanwhile_is_refused_and_shows_the_new_difference()
    {
        var moves = Moves("dormant");

        Button(moves, "Activate").Click();

        moves.WaitForAssertion(() =>
        {
            Assert.Contains("has changed since it was shown", moves.Find(".banner.failed").TextContent);
            Assert.Contains("300,000 tokens", moves.Find(".grant-comparison").TextContent);
        });
        Assert.Equal("Activate", moves.Find(".specialist-decide button").TextContent);
    }

    [Fact]
    public void Activating_the_difference_shown_makes_the_specialist_active_here()
    {
        var moves = Moves("dormant");
        Button(moves, "Activate").Click();
        moves.WaitForAssertion(() => Assert.NotEmpty(moves.FindAll(".banner.failed")));

        Button(moves, "Activate").Click();

        moves.WaitForAssertion(() => Assert.Contains("now holds what was shown", moves.Find(".banner.passed").TextContent));
        Assert.Empty(moves.FindAll(".grant-comparison"));
        Assert.Equal("Moves", moves.Find("h3").TextContent);
    }

    [Fact]
    public void A_mixed_grant_shows_what_waits_and_confirming_it_locally_accepts_the_difference_shown()
    {
        var moves = Moves("mixed");

        Assert.Equal("Local grant", moves.Find("h3").TextContent);
        var waiting = moves.FindAll(".grant-comparison tr.waits");
        Assert.NotEmpty(waiting);
        Assert.All(waiting, row => Assert.Contains("waits for you", row.TextContent));
        Assert.Contains(moves.FindAll(".specialist-decide button"), b => b.TextContent == "Decline");
        Assert.Contains("Cap: 300,000 tokens, now 150,000 tokens", moves.Find(".grant-withdrawn").TextContent);

        Button(moves, "Confirm").Click();

        moves.WaitForAssertion(() =>
        {
            Assert.Contains("now holds what was shown", moves.Find(".banner.passed").TextContent);
            Assert.Empty(moves.FindAll(".grant-comparison"));
        });
    }

    [Fact]
    public void Declining_a_mixed_grant_leaves_what_is_accepted_and_keeps_confirm_open()
    {
        var moves = Moves("mixed");

        Button(moves, "Decline").Click();

        moves.WaitForAssertion(() => Assert.Contains("declined", moves.Find(".banner.passed").TextContent));
        Assert.Contains(moves.FindAll(".specialist-decide button"), b => b.TextContent == "Confirm");
        Assert.DoesNotContain(moves.FindAll(".specialist-decide button"), b => b.TextContent == "Decline");
    }

    [Fact]
    public void Each_move_that_is_unavailable_is_disabled_with_its_reason_beside_it()
    {
        var moves = Moves("dormant");

        var rows = moves.FindAll(".specialist-move");
        Assert.Equal(5, rows.Count);
        var unavailable = rows.Where(r => r.QuerySelector("button")!.HasAttribute("disabled")).ToList();
        Assert.NotEmpty(unavailable);
        Assert.All(unavailable, row => Assert.False(string.IsNullOrWhiteSpace(row.QuerySelector(".why")?.TextContent)));
    }

    [Fact]
    public void Aborting_a_specialist_does_nothing_until_confirmed_and_nothing_when_cancelled()
    {
        var moves = Moves("quiet");

        Button(moves, "Abort").Click();
        Button(moves, "Cancel").Click();

        Assert.Empty(moves.FindAll("[role=dialog], .banner.passed"));

        Button(moves, "Abort").Click();
        Button(moves, "Abort quiet").Click();

        moves.WaitForAssertion(() => Assert.Contains("is paused", moves.Find(".banner.passed").TextContent));
    }

    [Fact]
    public void A_specialist_at_work_cannot_be_archived_and_the_reason_names_what_runs()
    {
        var moves = Moves("busy");

        var row = moves.FindAll(".specialist-move").Single(r => r.QuerySelector("button")!.TextContent == "Archive");

        Assert.True(row.QuerySelector("button")!.HasAttribute("disabled"));
        Assert.Contains("DEM-TK-4", row.QuerySelector(".why")!.TextContent);
        Assert.Empty(moves.FindAll("[role=dialog]"));
    }

    [Fact]
    public void Escape_closes_the_archive_modal_and_changes_nothing()
    {
        var moves = ArchiveModalOf(Moves("quiet"));
        Assert.Equal("Archive quiet", moves.Find("[role=dialog]").GetAttribute("aria-label"));

        moves.Find(".modal-backdrop").KeyDown(new KeyboardEventArgs { Key = "Escape" });

        Assert.Empty(moves.FindAll("[role=dialog]"));
        Assert.Empty(moves.FindAll(".banner"));
        Assert.Equal(SpecialistPhase.Active, World.Specialist("demo/@specialist/quiet")!.Phase);
    }

    [Fact]
    public void Cancel_closes_the_archive_modal_and_changes_nothing()
    {
        var moves = ArchiveModalOf(Moves("quiet"));

        moves.Find(".modal-foot button").Click();

        Assert.Empty(moves.FindAll("[role=dialog]"));
        Assert.Equal(SpecialistPhase.Active, World.Specialist("demo/@specialist/quiet")!.Phase);
    }

    [Fact]
    public void Confirming_the_archive_of_a_quiet_specialist_archives_it()
    {
        var moves = ArchiveModalOf(Moves("quiet"));

        moves.Find(".modal-foot button.primary").Click();

        moves.WaitForAssertion(() =>
        {
            Assert.Empty(moves.FindAll("[role=dialog]"));
            Assert.Contains("is archived", moves.Find(".banner.passed").TextContent);
        });
        Assert.Equal(SpecialistPhase.Archived, World.Specialist("demo/@specialist/quiet")!.Phase);
    }

    [Fact]
    public void An_archive_refused_at_confirmation_because_work_began_shows_in_the_modal_and_archives_nothing()
    {
        var moves = ArchiveModalOf(Moves("racing"));

        moves.Find(".modal-foot button.primary").Click();

        moves.WaitForAssertion(() => Assert.Contains("DEM-TK-5", moves.Find("[role=dialog] .banner.failed").TextContent));
        Assert.Equal(SpecialistPhase.Active, World.Specialist("demo/@specialist/racing")!.Phase);
        Assert.True(Button(moves, "Archive").HasAttribute("disabled"));
    }

    [Fact]
    public void A_listener_set_outside_what_the_specialist_concerns_is_refused_in_the_engines_words()
    {
        var moves = Moves("quiet");
        moves.FindAll(".listener-form input")[0].Change("far");
        moves.FindAll(".listener-form input")[1].Change("task-landed");
        moves.FindAll(".listener-form input")[2].Change("../outside/**");

        moves.Find(".listener-form").Submit();

        moves.WaitForAssertion(() => Assert.Contains("not a path inside the repository", moves.Find(".banner.failed").TextContent));
    }

    [Fact]
    public void A_listener_set_here_is_listed_with_who_set_it_and_may_be_removed()
    {
        var moves = Moves("quiet");
        moves.FindAll(".listener-form input")[0].Change("notes");
        moves.FindAll(".listener-form input")[2].Change("docs/notes/**");

        moves.Find(".listener-form").Submit();

        moves.WaitForAssertion(() => Assert.Contains(moves.FindAll(".specialist-listeners li"), li => li.TextContent.Contains("notes")));
        moves.FindAll(".specialist-listeners li").First(li => li.TextContent.Contains("notes")).QuerySelectorAll("button").Last().Click();
        moves.WaitForAssertion(() => Assert.DoesNotContain(moves.FindAll(".specialist-listeners li"), li => li.TextContent.Contains("notes")));
    }

    [Fact]
    public void Previewing_an_inactive_specialist_without_a_starting_point_says_why_it_cannot()
    {
        var moves = Moves("dormant");

        moves.Find(".listener-preview").Submit();

        moves.WaitForAssertion(() => Assert.NotEmpty(moves.Find(".listener-preview + p.muted").TextContent));
    }
}
