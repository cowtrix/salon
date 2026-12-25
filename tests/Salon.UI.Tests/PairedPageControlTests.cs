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
    public void A_Specialist_waiting_for_its_confirmation_can_be_paused_and_not_confirmed()
    {
        var grant = new Specialist("docs/salon/specialists/exports.json", new SpecialistDefinition { Name = "exports", Cap = 1 }, []);
        var standing = new SpecialistStanding("exports", false, grant, new SpecialistDifference(null, grant), false, []);
        var control = SpecialistControlState.Of(standing, new SpecialistWork(false, []));

        var acts = Acts.For(new SpecialistActState { Control = control, Message = "Message", Paired = true });

        Assert.DoesNotContain(acts, a => a.Kind is ActKind.Activate or ActKind.Confirm or ActKind.Decline or ActKind.Rescan or ActKind.Archive);
        Assert.Contains(acts, a => a.Kind == ActKind.Message);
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
