using Bunit;
using Microsoft.Extensions.DependencyInjection;
using Salon.Core;
using Salon.UI;
using Salon.UI.Components;

namespace Salon.UI.Tests;

public class ChangeSignTests : BunitContext
{
    private const string Diff =
        "diff --git a/src/a.cs b/src/a.cs\nnew file mode 100644\n--- /dev/null\n+++ b/src/a.cs\n@@ -0,0 +1,2 @@\n+one\n+two\n" +
        "diff --git a/src/b.cs b/src/b.cs\n--- a/src/b.cs\n+++ b/src/b.cs\n@@ -1 +1 @@\n-old\n+new\n" +
        "diff --git a/src/c.cs b/src/c.cs\ndeleted file mode 100644\n--- a/src/c.cs\n+++ /dev/null\n@@ -1 +0,0 @@\n-gone\n" +
        "diff --git a/src/a.cs b/src/d.cs\nsimilarity index 100%\ncopy from src/a.cs\ncopy to src/d.cs\n";

    private readonly FakeFeed _feed = new();

    public ChangeSignTests()
    {
        JSInterop.Mode = JSRuntimeMode.Loose;
        Services.AddSingleton<ITaskFeed>(_feed);
    }

    [Fact]
    public void The_change_lists_its_files_each_with_a_sign_of_how_it_changed()
    {
        var task = Samples.AtGate();
        _feed.Changes[task.TaskId] = Diff;

        var view = Render<ChangeView>(parameters => parameters.Add(p => p.Repository, FakeFeed.Demo).Add(p => p.TaskId, task.TaskId));

        view.WaitForAssertion(() => Assert.Equal(4, view.FindAll("li.tree-file").Count));
        // The stylesheet colours a sign by how the file changed, which its class says.
        Assert.Equal(["change-kind added", "change-kind edited", "change-kind deleted", "change-kind copied"], view.FindAll("ul.files .change-kind").Select(s => s.ClassName));
        Assert.Equal(["Added", "Edited", "Deleted", "Copied"], view.FindAll("ul.files .change-kind").Select(s => s.GetAttribute("aria-label")));
        Assert.Equal(["+", "~", "−", "⧉"], view.FindAll("ul.files .change-kind").Select(s => s.TextContent));
        Assert.Equal(["a.cs", "b.cs", "c.cs", "d.cs"], view.FindAll("li.tree-file code").Select(c => c.TextContent));
        Assert.Equal(["+2 −0", "+1 −1", "+0 −1", "+0 −0"], view.FindAll("li.tree-file .muted").Select(c => c.TextContent));
        // The change has no write scope, so no file is said to be in or out of one.
        Assert.Empty(view.FindAll(".scope-mark, .tree-flag"));
    }

    [Fact]
    public void A_file_an_attempt_reported_carries_the_sign_the_tasks_change_gives_it()
    {
        var task = Samples.AtGate();
        _feed.Changes[task.TaskId] = Diff;

        var detail = Render<StepDetail>(parameters => parameters.Add(p => p.Repository, FakeFeed.Demo).Add(p => p.TaskId, task.TaskId).Add(p => p.Step, task.FindStep("implement")!));
        detail.FindAll(".tabs.small button")[0].Click();

        detail.WaitForAssertion(() => Assert.Equal("Added", detail.Find("ul.files .change-kind").GetAttribute("aria-label")));
        Assert.Equal("src/a.cs", detail.Find("ul.files .change-kind").ParentElement!.QuerySelector("code")!.GetAttribute("data-tip"));
    }

    [Fact]
    public void A_reported_file_the_change_does_not_hold_has_no_sign()
    {
        var task = Samples.AtGate();
        _feed.Changes[task.TaskId] = "diff --git a/src/other.cs b/src/other.cs\n--- a/src/other.cs\n+++ b/src/other.cs\n@@ -1 +1 @@\n-old\n+new\n";

        var detail = Render<StepDetail>(parameters => parameters.Add(p => p.Repository, FakeFeed.Demo).Add(p => p.TaskId, task.TaskId).Add(p => p.Step, task.FindStep("implement")!));
        detail.FindAll(".tabs.small button")[0].Click();

        Assert.Empty(detail.FindAll(".change-kind"));
        Assert.Single(detail.FindAll("li.tree-file > code[data-tip='src/a.cs']"));
    }
}
