using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using Salon.UI.Components;
using Salon.UI.Pages;

namespace Salon.UI.Tests;

/// <summary>Commands that record what a page asked for and answer as a test tells them to.</summary>
internal sealed class FakeCommands : IRunCommands
{
    public List<(string Repository, string Task, string Workflow, long? Budget)> Started { get; } = [];

    public List<(string Repository, string RunId, bool Approve, string Reason)> Decided { get; } = [];

    public List<string> Added { get; } = [];

    public List<string> Removed { get; } = [];

    public CommandOutcome Answer { get; set; } = new(true, "", "20261125-1000-light");

    /// <summary>When set, a command does not finish until the test completes it.</summary>
    public TaskCompletionSource<CommandOutcome>? Pending { get; set; }

    public IReadOnlyList<string> Workflows(string repository) =>
        repository == FakeFeed.Demo ? ["direct", "light", "custom.json"] : ["direct", $"only-in-{repository}"];

    public Task<CommandOutcome> StartAsync(string repository, string task, string workflow, long? budget)
    {
        Started.Add((repository, task, workflow, budget));
        return Pending?.Task ?? Task.FromResult(Answer);
    }

    public Task<CommandOutcome> DecideAsync(string repository, string runId, bool approve, string reason)
    {
        Decided.Add((repository, runId, approve, reason));
        return Pending?.Task ?? Task.FromResult(Answer);
    }

    public Task<CommandOutcome> AddRepositoryAsync(string path)
    {
        Added.Add(path);
        return Pending?.Task ?? Task.FromResult(Answer);
    }

    public Task<CommandOutcome> RemoveRepositoryAsync(string repository)
    {
        Removed.Add(repository);
        return Pending?.Task ?? Task.FromResult(Answer);
    }
}

public class StartRunTests : BunitContext
{
    private readonly FakeFeed _feed = new();
    private readonly FakeCommands _commands = new();

    public StartRunTests()
    {
        Services.AddSingleton<IRunFeed>(_feed);
        Services.AddSingleton<IRunCommands>(_commands);
    }

    [Fact]
    public void The_form_offers_the_hosts_workflows_and_no_others()
    {
        var page = Render<RunsPage>();

        Assert.Equal(["direct", "light", "custom.json"], page.FindAll("#start-workflow option").Select(o => o.GetAttribute("value")));
    }

    [Fact]
    public void Starting_sends_the_task_workflow_and_budget_once_and_goes_to_the_run()
    {
        var page = Render<RunsPage>();
        page.Find("#start-task").Change("Add a greeting <b>now</b>");
        page.Find("#start-workflow").Change("light");
        page.Find("#start-budget").Change("5000");

        page.Find(".start form").Submit();

        Assert.Equal([("demo", "Add a greeting <b>now</b>", "light", 5000L)], _commands.Started);
        Assert.EndsWith("/r/demo/runs/20261125-1000-light", Services.GetRequiredService<NavigationManager>().Uri);
    }

    [Fact]
    public void With_nothing_chosen_the_first_workflow_and_the_configured_budget_are_used()
    {
        var page = Render<RunsPage>();
        page.Find("#start-task").Change("Do it");

        page.Find(".start form").Submit();

        Assert.Equal([("demo", "Do it", "direct", null)], _commands.Started);
    }

    [Fact]
    public void A_second_press_while_a_start_is_under_way_sends_nothing()
    {
        _commands.Pending = new TaskCompletionSource<CommandOutcome>();
        var page = Render<RunsPage>();
        page.Find("#start-task").Change("Do it");

        page.Find(".start form").Submit();
        page.Find(".start form").Submit();

        Assert.Single(_commands.Started);
        Assert.True(page.Find(".start button").HasAttribute("disabled"));

        _commands.Pending.SetResult(_commands.Answer);
        page.WaitForAssertion(() => Assert.EndsWith("/r/demo/runs/20261125-1000-light", Services.GetRequiredService<NavigationManager>().Uri));
    }

    [Fact]
    public void A_start_that_is_refused_shows_why_and_stays_on_the_page()
    {
        _commands.Answer = new CommandOutcome(false, "Say what the run is to do.");
        var page = Render<RunsPage>();
        var before = Services.GetRequiredService<NavigationManager>().Uri;

        page.Find(".start form").Submit();

        Assert.Equal("Say what the run is to do.", page.Find(".start .banner.failed").TextContent);
        Assert.Equal(before, Services.GetRequiredService<NavigationManager>().Uri);
    }

    [Fact]
    public void A_message_from_the_host_is_shown_as_text()
    {
        _commands.Answer = new CommandOutcome(false, Samples.Markup);
        var page = Render<RunsPage>();

        page.Find(".start form").Submit();

        Assert.Empty(page.FindAll("script"));
        Assert.Equal(Samples.Markup, page.Find(".start .banner.failed").TextContent);
    }
}

public class WithoutCommandsTests : BunitContext
{
    [Fact]
    public void A_host_that_offers_no_commands_gets_no_form_and_the_commands_to_type()
    {
        Services.AddSingleton<IRunFeed>(new FakeFeed().With(Samples.AtGate()));

        var page = Render<RunsPage>();

        Assert.Empty(page.FindAll(".start"));
        Assert.Empty(page.FindAll("button"));
        Assert.Empty(page.FindAll(".repositories"));
        Assert.Contains("salon decide 20261125-0900-reviewed approve", page.Markup);
        Assert.Contains($"Decide in a terminal in {FakeFeed.DemoPath}:", page.Find(".commands").TextContent);
    }
}

public class DecideTests : BunitContext
{
    private readonly FakeCommands _commands = new();

    public DecideTests()
    {
        Services.AddSingleton<IRunCommands>(_commands);
        Services.AddSingleton<IRunFeed>(new FakeFeed());
        JSInterop.Mode = JSRuntimeMode.Loose;
    }

    private IRenderedComponent<DecideCommands> Open() =>
        Render<DecideCommands>(parameters => parameters.Add(p => p.Repository, "other").Add(p => p.RunId, "r1").Add(p => p.Step, "approve"));

    private static AngleSharp.Dom.IElement Button(IRenderedComponent<DecideCommands> gate, string label) =>
        gate.FindAll("button").Single(b => b.TextContent == label);

    [Fact]
    public void Approve_sends_the_decision_once_with_its_reason_and_does_not_ask()
    {
        var gate = Open();
        gate.Find("input").Change("looks right");

        Button(gate, "Approve").Click();

        Assert.Equal([("other", "r1", true, "looks right")], _commands.Decided);
        Assert.Contains("Decision sent.", gate.Markup);
        Assert.Empty(gate.FindAll("button"));
    }

    [Fact]
    public void A_second_press_while_a_decision_is_under_way_sends_nothing()
    {
        _commands.Pending = new TaskCompletionSource<CommandOutcome>();
        var gate = Open();

        Button(gate, "Approve").Click();
        Button(gate, "Approve").Click();

        Assert.Single(_commands.Decided);
        Assert.All(gate.FindAll("button"), b => Assert.True(b.HasAttribute("disabled")));

        _commands.Pending.SetResult(_commands.Answer);
        gate.WaitForAssertion(() => Assert.Contains("Decision sent.", gate.Markup));
    }

    [Fact]
    public void Asking_whether_to_reject_puts_the_focus_on_keeping_the_run_open()
    {
        var gate = Open();

        Button(gate, "Reject…").Click();

        var focus = Assert.Single(JSInterop.Invocations, i => i.Identifier == "Blazor._internal.domWrapper.focus");
        Assert.NotNull(focus.Arguments[0]);
        Assert.Equal("Keep it open", gate.FindAll("button").Last().TextContent);
    }

    [Fact]
    public void Reject_asks_first_naming_the_run_and_the_gate()
    {
        var gate = Open();

        Button(gate, "Reject…").Click();

        Assert.Empty(_commands.Decided);
        Assert.Contains("Reject run r1 at gate approve?", gate.Find("[role=alertdialog]").TextContent);
        Assert.Contains("This ends the run.", gate.Markup);
    }

    [Fact]
    public void Confirming_a_rejection_sends_it_once_with_its_reason()
    {
        var gate = Open();
        gate.Find("input").Change("wrong approach");
        Button(gate, "Reject…").Click();

        Button(gate, "Reject the run").Click();

        Assert.Equal([("other", "r1", false, "wrong approach")], _commands.Decided);
    }

    [Fact]
    public void Backing_out_of_a_rejection_sends_nothing_and_keeps_the_reason()
    {
        var gate = Open();
        gate.Find("input").Change("not sure");
        Button(gate, "Reject…").Click();

        Button(gate, "Keep it open").Click();

        Assert.Empty(_commands.Decided);
        Assert.Equal("not sure", gate.Find("input").GetAttribute("value"));
    }

    [Fact]
    public void A_decision_that_is_refused_shows_why_and_can_be_made_again()
    {
        _commands.Answer = new CommandOutcome(false, "Run 'r1' is being driven by process 42 since 2026-11-25 10:00:00.");
        var gate = Open();

        Button(gate, "Approve").Click();

        Assert.Equal("Run 'r1' is being driven by process 42 since 2026-11-25 10:00:00.", gate.Find(".banner.failed").TextContent);
        Assert.NotNull(Button(gate, "Approve"));
    }
}
