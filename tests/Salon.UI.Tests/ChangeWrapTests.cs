using Bunit;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.JSInterop;
using Salon.UI.Components;

namespace Salon.UI.Tests;

public class ChangeWrapTests : BunitContext
{
    private const string Diff =
        "diff --git a/a.md b/a.md\n--- a/a.md\n+++ b/a.md\n@@ -1,2 +1,2 @@\n  kept  as it is\n-Keep one copy of the <file>.\n+Keep two copy of the <file>.";

    private readonly FakeFeed _feed = new();
    private readonly FakeScript _script = new();

    public ChangeWrapTests()
    {
        JSInterop.Mode = JSRuntimeMode.Loose;
        Services.AddSingleton<ITaskFeed>(_feed);
        Services.AddSingleton<IJSRuntime>(_script);
    }

    private IRenderedComponent<ChangeView> View()
    {
        var task = Samples.AtGate();
        _feed.Changes[task.TaskId] = Diff;
        return Render<ChangeView>(parameters => parameters.Add(p => p.Repository, FakeFeed.Demo).Add(p => p.TaskId, task.TaskId));
    }

    // The stylesheet wraps the lines of a diff by this class.
    private static bool Wraps(IRenderedComponent<ChangeView> view) => view.Find("pre.diff").ClassList.Contains("wrap");

    private static void Toggle(IRenderedComponent<ChangeView> view, bool on) => view.Find("input[type=checkbox]").Change(on);

    [Fact]
    public void Lines_wrap_until_the_person_says_otherwise_and_the_choice_holds_for_later_views()
    {
        var first = View();
        Assert.True(Wraps(first));

        Toggle(first, false);

        Assert.False(Wraps(first));
        var later = View();
        later.WaitForAssertion(() => Assert.False(Wraps(later)));
        Assert.False(later.Find("input[type=checkbox]").HasAttribute("checked"));

        Toggle(later, true);
        Assert.True(Wraps(View()));
    }

    [Fact]
    public void Where_the_browser_refuses_storage_the_toggle_still_works()
    {
        _script.StorageThrows = true;
        var view = View();

        Toggle(view, false);

        Assert.False(Wraps(view));
    }

    [Fact]
    public void Wrapped_and_marked_the_lines_read_as_the_diff_has_them()
    {
        var view = View();

        Assert.Equal(["one", "two"], view.FindAll("pre.diff mark").Select(m => m.TextContent));
        Assert.Equal(Diff.Split('\n'), view.FindAll("pre.diff > span").Select(s => s.TextContent));
        // Nothing stands between the lines that a copy would pick up.
        Assert.Equal(Diff.Replace("\n", ""), view.Find("pre.diff").TextContent.Replace("\n", "").TrimEnd());
    }
}
