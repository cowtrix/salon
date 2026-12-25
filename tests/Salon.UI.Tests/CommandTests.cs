using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using Salon.UI.Components;
using Salon.UI.Pages;

namespace Salon.UI.Tests;

/// <summary>Commands that record what a page asked for and answer as a test tells them to.</summary>
internal sealed class FakeCommands : ITaskCommands
{
    public List<(string Repository, string Description, string Workflow, long? Budget)> Started { get; } = [];

    public List<(string Repository, string TaskId, bool Approve, string Reason)> Decided { get; } = [];

    public List<(string Repository, string TaskId, Intervention What, string Note, long Tokens)> Intervened { get; } = [];

    public List<string> Added { get; } = [];

    public List<string> Removed { get; } = [];

    public List<(string NodeId, string Text)> Sent { get; } = [];

    public List<(string NodeId, string ItemId, string? Option, string? Text)> Answered { get; } = [];

    public CommandOutcome Answer { get; set; } = new(true, "", "20261125-1000-light");

    /// <summary>When set, a command does not finish until the test completes it.</summary>
    public TaskCompletionSource<CommandOutcome>? Pending { get; set; }

    public IReadOnlyList<string> Workflows(string repository) =>
        [.. repository == FakeFeed.Demo ? ["direct", "light", "custom.json"] : new[] { "direct", $"only-in-{repository}" }, .. More];

    public List<string> More { get; } = [];

    public event Action? WorkflowsChanged;

    public void RaiseWorkflowsChanged() => WorkflowsChanged?.Invoke();

    public Task<CommandOutcome> StartAsync(string repository, string description, string workflow, long? budget)
    {
        Started.Add((repository, description, workflow, budget));
        return Pending?.Task ?? Task.FromResult(Answer);
    }

    /// <summary>The gate each decision and intervention named, in the order they were asked.</summary>
    public List<long?> Gates { get; } = [];

    public Task<CommandOutcome> DecideAsync(string repository, string taskId, bool approve, string reason, long? gate = null)
    {
        Decided.Add((repository, taskId, approve, reason));
        Gates.Add(gate);
        return Pending?.Task ?? Task.FromResult(Answer);
    }

    public Task<CommandOutcome> InterveneAsync(string repository, string taskId, Intervention what, string note = "", long tokens = 0, long? gate = null)
    {
        Intervened.Add((repository, taskId, what, note, tokens));
        Gates.Add(gate);
        return Pending?.Task ?? Task.FromResult(Answer);
    }

    public List<(string Repository, string TaskId, string After, string Note)> Waited { get; } = [];

    public Task<CommandOutcome> RetryAfterAsync(string repository, string taskId, string after, string note = "")
    {
        Waited.Add((repository, taskId, after, note));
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

    public Task<CommandOutcome> SendAsync(string nodeId, string text)
    {
        Sent.Add((nodeId, text));
        return Pending?.Task ?? Task.FromResult(Answer);
    }

    public Task<CommandOutcome> AnswerAsync(string nodeId, string itemId, string? option, string? text)
    {
        Answered.Add((nodeId, itemId, option, text));
        return Pending?.Task ?? Task.FromResult(Answer);
    }

    public List<(string Repository, string TaskId, long Question, string Text, string? Option, bool Withdraw)> Replied { get; } = [];

    public Task<CommandOutcome> AnswerQuestionAsync(string repository, string taskId, long question, string text, string? option = null, bool withdraw = false)
    {
        Replied.Add((repository, taskId, question, text, option, withdraw));
        return Pending?.Task ?? Task.FromResult(Answer);
    }
}

public class StartTaskTests : BunitContext
{
    private readonly FakeFeed _feed = new();
    private readonly FakeCommands _commands = new();

    public StartTaskTests()
    {
        Services.AddSingleton<ITaskFeed>(_feed);
        Services.AddWorld(_feed);
        Services.AddSingleton<ITaskCommands>(_commands);
        JSInterop.Mode = JSRuntimeMode.Loose;
    }

    private string Address => Services.GetRequiredService<NavigationManager>().Uri;

    private IRenderedComponent<TasksPage> Open()
    {
        var page = Render<TasksPage>();
        page.Find("button.new-task").Click();
        return page;
    }

    [Theory]
    [InlineData("Escape")]
    [InlineData("Cancel")]
    [InlineData("backdrop")]
    public void A_closed_New_task_dialog_gives_the_focus_back_to_New_task(string how)
    {
        var page = Render<TasksPage>();
        // Read now: bUnit keeps an element's reference only until the next render.
        var button = page.Find("button.new-task").GetAttribute("blazor:elementreference");
        page.Find("button.new-task").Click();

        switch (how)
        {
            case "Escape":
                page.Find(".modal-backdrop").KeyDown("Escape");
                break;
            case "Cancel":
                page.Find("form.start .modal-foot button").Click();
                break;
            default:
                page.Find(".modal-backdrop").Click();
                break;
        }

        page.WaitForAssertion(() => Assert.Equal(
            button,
            ((Microsoft.AspNetCore.Components.ElementReference)JSInterop.Invocations.Last(i => i.Identifier == "Blazor._internal.domWrapper.focus").Arguments[0]!).Id));
    }

    [Fact]
    public void New_task_opens_a_dialog_with_the_focus_on_what_is_to_be_done()
    {
        var page = Render<TasksPage>();
        Assert.Empty(page.FindAll("[role=dialog]"));
        Assert.Empty(page.FindAll("#start-description"));

        page.Find("button.new-task").Click();

        Assert.Contains("demo", page.Find("form.start[role=dialog] h2").TextContent);
        Assert.NotNull(page.Find("textarea#start-description"));
        Assert.Single(JSInterop.Invocations, i => i.Identifier == "Blazor._internal.domWrapper.focus");
        Assert.Empty(_commands.Started);
        // One repository, so there is no choice of it; the workflow and the budget are under options.
        Assert.Empty(page.FindAll("#start-repository"));
        Assert.NotNull(page.Find("details.options #start-workflow"));
        Assert.NotNull(page.Find("details.options #start-budget"));
        Assert.False(page.Find("details.options").HasAttribute("open"));
    }

    [Fact]
    public void The_closed_options_name_a_workflow_that_is_not_the_default_and_a_budget_that_is_given()
    {
        var page = Open();
        Assert.Equal("Options", page.Find("details.options summary").TextContent.Trim());

        page.Find("#start-workflow").Change("light");
        page.Find("#start-budget").Change("5000");

        var summary = page.Find("details.options summary").TextContent;
        Assert.Contains("light", summary);
        Assert.Contains("5,000", summary);
        Assert.False(page.Find("details.options").HasAttribute("open"));
    }

    [Fact]
    public void The_form_offers_the_hosts_workflows_and_one_more_once_the_host_says_there_is_another()
    {
        var page = Open();
        Assert.Equal(["direct", "light", "custom.json"], page.FindAll("#start-workflow option").Select(o => o.GetAttribute("value")));

        _commands.More.Add("mine.json");
        _commands.RaiseWorkflowsChanged();

        page.WaitForAssertion(() => Assert.Contains(page.FindAll("#start-workflow option"), o => o.GetAttribute("value") == "mine.json"));
    }

    [Fact]
    public void Starting_sends_the_description_workflow_and_budget_once_and_goes_to_the_task()
    {
        var page = Open();
        page.Find("#start-description").Change("Add a greeting <b>now</b>");
        page.Find("#start-workflow").Change("light");
        page.Find("#start-budget").Change("5000");

        page.Find("form.start").Submit();

        Assert.Equal([("demo", "Add a greeting <b>now</b>", "light", 5000L)], _commands.Started);
        Assert.EndsWith("/r/demo/tasks/20261125-1000-light", Address);
    }

    [Fact]
    public void With_nothing_chosen_the_first_workflow_and_the_configured_budget_are_used()
    {
        var page = Open();
        page.Find("#start-description").Change("Do it");

        page.Find("form.start").Submit();

        Assert.Equal([("demo", "Do it", "direct", null)], _commands.Started);
    }

    [Fact]
    public void A_second_press_while_a_start_is_under_way_sends_nothing()
    {
        _commands.Pending = new TaskCompletionSource<CommandOutcome>();
        var page = Open();
        page.Find("#start-description").Change("Do it");

        page.Find("form.start").Submit();
        page.Find("form.start").Submit();

        Assert.Single(_commands.Started);
        Assert.True(page.Find("form.start button[type=submit]").HasAttribute("disabled"));

        _commands.Pending.SetResult(_commands.Answer);
        page.WaitForAssertion(() => Assert.EndsWith("/r/demo/tasks/20261125-1000-light", Address));
    }

    [Fact]
    public void A_start_that_is_refused_shows_why_as_text_and_stays_on_the_page_with_the_dialog_open()
    {
        _commands.Answer = new CommandOutcome(false, Samples.Markup);
        var page = Open();
        var before = Address;

        page.Find("form.start").Submit();

        Assert.Empty(page.FindAll("script"));
        Assert.Equal(Samples.Markup, page.Find("form.start .banner.failed").TextContent);
        Assert.Equal(before, Address);
        Assert.False(page.Find("form.start button[type=submit]").HasAttribute("disabled"));
    }

    [Fact]
    public void Cancel_escape_and_a_press_outside_close_the_dialog_and_start_nothing()
    {
        var page = Open();

        page.FindAll("form.start button").Single(b => b.TextContent == "Cancel").Click();
        Assert.Empty(page.FindAll("[role=dialog]"));

        page.Find("button.new-task").Click();
        page.Find(".modal-backdrop").KeyDown("a");
        Assert.NotEmpty(page.FindAll("[role=dialog]"));
        page.Find(".modal-backdrop").KeyDown("Escape");
        Assert.Empty(page.FindAll("[role=dialog]"));

        page.Find("button.new-task").Click();
        Assert.Throws<MissingEventHandlerException>(() => page.Find("form.start h2").Click());
        Assert.NotEmpty(page.FindAll("[role=dialog]"));
        page.Find(".modal-backdrop").Click();
        Assert.Empty(page.FindAll("[role=dialog]"));

        Assert.Empty(_commands.Started);
    }

    [Fact]
    public void A_dialog_opened_again_no_longer_says_why_the_last_start_was_refused()
    {
        _commands.Answer = new CommandOutcome(false, "Say what the task is to do.");
        var page = Open();
        page.Find("form.start").Submit();

        page.Find(".modal-backdrop").Click();
        page.Find("button.new-task").Click();

        Assert.Empty(page.FindAll("form.start .banner"));
    }
}

public class WithoutCommandsTests : BunitContext
{
    [Fact]
    public void A_host_that_offers_no_commands_gets_no_buttons_and_the_commands_to_type()
    {
        var feed = new FakeFeed().With(Samples.AtGate());
        Services.AddSingleton<ITaskFeed>(feed);
        Services.AddWorld(feed);
        JSInterop.Mode = JSRuntimeMode.Loose;

        var page = Render<TasksPage>();

        page.Find(".row.is-task").Click();

        Assert.Empty(page.FindAll(".new-task"));
        Assert.DoesNotContain(page.FindAll("button"), b => b.TextContent is "Approve" or "Decline" or "New task" or "Add repository" or "Remove repository");
        // The person types this command, in the folder named with it.
        Assert.Contains("salon decide 20261125-0900-reviewed approve", page.Markup);
        Assert.Contains(FakeFeed.DemoPath, page.Find(".commands").TextContent);
    }
}

public class DecideTests : BunitContext
{
    private readonly FakeCommands _commands = new();

    public DecideTests()
    {
        Services.AddSingleton<ITaskCommands>(_commands);
        Services.AddSingleton<ITaskFeed>(new FakeFeed());
        JSInterop.Mode = JSRuntimeMode.Loose;
    }

    private IRenderedComponent<Toolbar> Open() =>
        Render<Toolbar>(parameters => parameters.Add(p => p.Task, Samples.AtGate() with { Repository = "other", TaskId = "r1" }));

    private static AngleSharp.Dom.IElement Button(IRenderedComponent<Toolbar> gate, string label) => gate.Button(label);

    [Theory]
    [InlineData("Approve")]
    [InlineData("Decline")]
    [InlineData("Send back")]
    public void A_decision_names_the_gate_opening_that_was_drawn(string act)
    {
        var gate = Render<Toolbar>(parameters => parameters.Add(p => p.Task, Samples.AtGate() with { GateRecord = 7 }));

        Button(gate, act).Click();
        if (act != "Approve")
        {
            gate.Find("input").Change("not this");
            Button(gate, act).Click();
        }

        Assert.Equal([7L], _commands.Gates);
    }

    [Fact]
    public void A_note_typed_for_one_gate_opening_is_not_left_to_be_sent_to_the_next()
    {
        var first = Samples.AtGate() with { GateRecord = 7 };
        var gate = Render<Toolbar>(parameters => parameters.Add(p => p.Task, first));
        Button(gate, "Send back").Click();
        gate.Find("input").Change("for the first");

        gate.Render(parameters => parameters.Add(p => p.Task, first with { GateRecord = 12 }));

        Assert.Empty(gate.FindAll("input"));
        Button(gate, "Approve").Click();
        Assert.Equal([12L], _commands.Gates);
    }

    [Theory]
    [InlineData(7, "for the first")]
    [InlineData(12, null)]
    public void A_refused_send_back_puts_its_note_back_only_over_the_gate_opening_it_was_written_for(long drawn, string? restored)
    {
        _commands.Pending = new TaskCompletionSource<CommandOutcome>();
        var first = Samples.AtGate() with { GateRecord = 7 };
        var gate = Render<Toolbar>(parameters => parameters.Add(p => p.Task, first));
        Button(gate, "Send back").Click();
        gate.Find("input").Change("for the first");
        Button(gate, "Send back").Click();

        gate.Render(parameters => parameters.Add(p => p.Task, first with { GateRecord = drawn }));
        _commands.Pending.SetResult(new CommandOutcome(false, "Refused."));

        gate.WaitForAssertion(() => Assert.Equal("Refused.", gate.Find(".banner.failed").TextContent));
        Assert.Equal(restored, gate.FindAll("input").SingleOrDefault()?.GetAttribute("value"));
    }

    [Fact]
    public void Approve_sends_the_decision_once_and_does_not_ask()
    {
        var gate = Open();

        Button(gate, "Approve").Click();

        Assert.Equal([("other", "r1", true, "")], _commands.Decided);
        Assert.Contains("Decision sent", gate.Markup);
        Assert.Equal(["Archive"], gate.Labels());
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
        gate.WaitForAssertion(() => Assert.Contains("Decision sent", gate.Markup));
    }

    [Fact]
    public void Decline_asks_first_with_the_focus_on_keeping_the_task_open()
    {
        var gate = Open();

        Button(gate, "Decline").Click();

        Assert.Empty(_commands.Decided);
        Assert.Single(gate.FindAll("[role=alertdialog]"));
        var focus = Assert.Single(JSInterop.Invocations, i => i.Identifier == "Blazor._internal.domWrapper.focus");
        Assert.NotNull(focus.Arguments[0]);
        Assert.Equal("Cancel", gate.FindAll("button").Last().TextContent);
    }

    [Fact]
    public void Confirming_a_decline_sends_it_once_with_its_reason()
    {
        var gate = Open();
        Button(gate, "Decline").Click();
        gate.Find("input").Change("wrong approach");

        Button(gate, "Decline").Click();

        Assert.Equal([("other", "r1", false, "wrong approach")], _commands.Decided);
    }

    [Fact]
    public void Backing_out_of_a_decline_sends_nothing_and_keeps_the_reason()
    {
        var gate = Open();
        Button(gate, "Decline").Click();
        gate.Find("input").Change("not sure");

        Button(gate, "Cancel").Click();

        Assert.Empty(_commands.Decided);
        Button(gate, "Decline").Click();
        Assert.Equal("not sure", gate.Find("input").GetAttribute("value"));
    }

    [Fact]
    public void A_decision_that_is_refused_shows_why_and_can_be_made_again()
    {
        _commands.Answer = new CommandOutcome(false, "Task 'r1' is being driven by process 42 since 2026-11-25 10:00:00.");
        var gate = Open();

        Button(gate, "Approve").Click();

        Assert.Equal("Task 'r1' is being driven by process 42 since 2026-11-25 10:00:00.", gate.Find(".banner.failed").TextContent);
        Assert.NotNull(Button(gate, "Approve"));
    }
}
