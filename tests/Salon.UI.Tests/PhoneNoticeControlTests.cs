using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using Salon.Core;
using Salon.UI.Layout;

namespace Salon.UI.Tests;

/// <summary>Where a press of a notice leads in the bar.</summary>
public class NoticeAddressTests : PlaneContext
{
    [Fact]
    public void An_address_that_asks_to_talk_points_the_bar_at_the_agent_once_and_leaves_the_address()
    {
        Open("concept");
        var desk = WorldView.DeskNodeId("demo");
        var navigation = Services.GetRequiredService<NavigationManager>();
        navigation.NavigateTo($"plane?talk={Uri.EscapeDataString(desk)}");
        var asked = 0;
        Session.TalkAsked += () => asked++;

        var bar = Render<CommandBar>();

        bar.WaitForAssertion(() => Assert.Equal(desk, Session.Selected));
        Assert.Equal(1, asked);
        Assert.DoesNotContain("talk=", navigation.Uri);
    }
}

public class PhoneNoticeControlTests : BunitContext
{
    private sealed class Notices : IPhoneNotices
    {
        public List<string> Kept { get; } = [];

        public string? Key() => "BAAA";

        public bool Subscribe(string endpoint, string p256dh, string auth)
        {
            Kept.Add(endpoint);
            return true;
        }
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void The_drawer_has_the_control_only_where_the_page_may_have_notices(bool may)
    {
        Services.AddSingleton<ITaskFeed>(new FakeFeed());
        if (may)
        {
            Services.AddSingleton<IPhoneNotices>(new Notices());
        }

        Services.AddScoped(provider => ActivatorUtilities.CreateInstance<OptionalParts>(provider));
        JSInterop.Mode = JSRuntimeMode.Loose;

        var side = Render<Sidebar>();

        Assert.Equal(may, side.FindAll(".side .side-notices").Count > 0);
    }

    [Fact]
    public async Task The_control_tells_its_states_apart_and_offers_the_press_only_where_it_can_help()
    {
        Services.AddSingleton<IPhoneNotices>(new Notices());
        Services.AddScoped(provider => ActivatorUtilities.CreateInstance<OptionalParts>(provider));
        JSInterop.Mode = JSRuntimeMode.Loose;
        var control = Render<PhoneNotices>();
        var said = new List<string>();

        foreach (var state in new[] { "ask", "on", "denied", "unsupported" })
        {
            await control.Instance.Shown(state);
            var offered = !control.Find("button").HasAttribute("hidden");
            Assert.Equal(state == "ask", offered);
            said.Add(offered ? "" : control.Find(".side-notices > :not(button)").TextContent.Trim());
        }

        Assert.Equal(said.Count, said.Distinct().Count());
    }
}
