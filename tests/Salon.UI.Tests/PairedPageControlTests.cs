using Bunit;
using Microsoft.Extensions.DependencyInjection;
using Salon.Core;
using Salon.Mock;
using Salon.UI.World;

namespace Salon.UI.Tests;

/// <summary>What a paired device's page leaves out, which its moves would be refused.</summary>
public class PairedPageControlTests : BunitContext
{
    private static string Shown(IReadOnlyList<Act> acts) => string.Join("|", acts.Select(a => a.Label));

    [Fact]
    public void A_task_over_its_budget_is_offered_no_more_of_it()
    {
        var acts = Acts.For(new ActState(Stands.OverBudget) { Amount = "1M", Message = "Message", Paired = true });

        Assert.DoesNotContain(acts, a => a.Kind is ActKind.AddBudget or ActKind.OtherAmount);
        Assert.Contains(acts, a => a.Kind == ActKind.Message);
    }

    [Fact]
    public void A_task_at_its_gate_is_offered_no_adding_to_its_budget()
    {
        var acts = Acts.For(new ActState(Stands.Gate) { MayAdd = true, Paired = true });

        Assert.DoesNotContain(acts, a => a.Kind == ActKind.OtherAmount);
    }

    [Fact]
    public void A_plan_is_approved_as_written_and_given_no_budget_and_no_check_of_everything()
    {
        var unapproved = Acts.For(new PlanActState { Unapproved = true, Budgeted = true, Paired = true });
        var spent = Acts.For(new PlanActState { Amount = "1M", MayAddBudget = true, MayCheckAll = true, Paired = true });
        var roomy = Acts.For(new PlanActState { MayAddBudget = true, Paired = true });

        Assert.Equal("Approve", Shown(unapproved));
        Assert.Empty(spent);
        Assert.Empty(roomy);
    }

    [Fact]
    public void A_Specialist_is_offered_activation_and_its_differences_confirmation_and_no_rescan_or_archive()
    {
        var grant = new Specialist("docs/salon/specialists/exports.json", new SpecialistDefinition { Name = "exports", Cap = 1 }, []);
        string Offered(bool active, bool paused = false)
        {
            var standing = new SpecialistStanding("exports", active, grant, new SpecialistDifference(active ? grant : null, grant), false, []) { Paused = paused };
            return Shown(Acts.For(new SpecialistActState
            {
                Control = SpecialistControlState.Of(standing, new SpecialistWork(false, [])),
                Message = "Message",
                TurnFailed = true,
                Pause = PauseHolds.Of(PauseSubject.Specialist("Exports"), _ => false),
                Paired = true,
            }));
        }

        Assert.Equal("Confirm|Decline|Retry|Message|Pause|Abort", Offered(active: true));
        Assert.Equal("Confirm|Decline|Resume|Message|Abort", Offered(active: true, paused: true));
        Assert.Equal("Activate|Message", Offered(active: false));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Only_the_machines_own_page_is_offered_a_new_task_and_the_repositorys_removal(bool paired)
    {
        Services.AddSingleton<ITaskFeed>(new FakeFeed()).AddSingleton<ITaskCommands>(new FakeCommands());
        Services.AddScoped(provider => ActivatorUtilities.CreateInstance<OptionalParts>(provider, paired));
        JSInterop.Mode = JSRuntimeMode.Loose;

        var detail = Render<RepositoryDetail>(p => p.Add(x => x.Repository, FakeFeed.Demo));

        Assert.Equal(!paired, detail.FindAll("button.new-task").Count > 0);
        Assert.Equal(!paired, detail.FindAll("button.danger").Count > 0);
    }

    [Fact]
    public void A_Specialists_listeners_are_read_with_no_act_among_them()
    {
        var world = Scenes.Load("specialist-operations")!;
        Services.AddSingleton<ITaskFeed>(world).AddSingleton<ISpecialistCommands>(world);
        Services.AddScoped(provider => ActivatorUtilities.CreateInstance<OptionalParts>(provider, true));

        var tab = Render<SpecialistListeners>(p => p.Add(x => x.Repository, "demo").Add(x => x.Name, "quiet"));

        Assert.NotEmpty(tab.FindAll(".specialist-listeners li"));
        Assert.Empty(tab.FindAll("button"));
    }
}

/// <summary>A Specialist's column as a paired device is given it.</summary>
public sealed class PairedSpecialistColumnTests : PlaneContext
{
    public PairedSpecialistColumnTests()
    {
        Services.AddSingleton<ISpecialistCommands>(Open("specialist-operations"));
        Services.AddScoped(provider => ActivatorUtilities.CreateInstance<OptionalParts>(provider, true));
    }

    // Inactive, waiting for its confirmation, and with a local listener that could be promoted.
    [Theory]
    [InlineData("dormant", "Activate", new[] { "At the machine: Preview rescan" })]
    [InlineData("mixed", "Confirm|Decline|Pause|Abort", new[] { "At the machine: Rescan, Archive", "At the machine: Add listener, Edit, Remove, Preview rescan" })]
    [InlineData("quiet", "Pause|Abort", new[] { "At the machine: Rescan, Archive", "At the machine: Add listener, Edit, Remove, Preview rescan, Promote" })]
    public void The_column_offers_the_decisions_and_names_what_is_done_at_the_machine(string name, string buttons, string[] words)
    {
        var column = Render<SpecialistColumn>(p => p.Add(x => x.Picture, World.Specialist($"demo/@specialist/{name}")!)
            .Add(x => x.Repository, "demo").Add(x => x.Session, Session).Add(x => x.Tab, "listeners"));

        Assert.Equal(buttons, string.Join("|", column.FindAll(".toolbar button").Select(b => b.TextContent)));
        Assert.Equal(words, column.FindAll(".at-machine").Select(p => p.TextContent));
    }
}
