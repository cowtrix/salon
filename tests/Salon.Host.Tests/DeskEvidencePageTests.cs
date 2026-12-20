using Bunit;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Salon.Cli;
using Salon.Core;
using Salon.Engine;
using Salon.Engine.Tests;
using Salon.Providers.Fake;
using Salon.UI;
using Salon.UI.World;

namespace Salon.Host.Tests;

public sealed class DeskEvidencePageTests : Bunit.BunitContext
{
    private readonly SimulatedDesk _world = new(
        new FakeReply
        {
            When = "Check t1",
            Say = "I looked at t1, and t9 is fine too.",
            // Asked for twice, as a reply read in parts asks.
            ToolCalls =
            [
                new FakeToolCall { Tool = Desk.StepEvidence, Select = ["t1", "implement", "", ""] },
                new FakeToolCall { Tool = Desk.StepEvidence, Select = ["t1", "implement", "", "1"] },
            ],
        });

    private readonly ChangingList _list = new();
    private FolderTaskFeed? _tasks;

    public DeskEvidencePageTests()
    {
        _list.Add(_world.Repo, _world.Key);
        JSInterop.Mode = JSRuntimeMode.Loose;
        Services.AddSingleton<SentMoves>().AddScoped<OptionalParts>();
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        if (disposing)
        {
            _world.Dispose();
        }
    }

    private string Id => WorldView.DeskNodeId(_world.Key);

    private string TaskLog => Path.Combine(_world.Repo.TasksDirectory, "t1", "events.jsonl");

    private async Task Asked(bool twoStarts = false)
    {
        var provider = new FakeProvider(SimulatedTestRepo.Script(SimulatedTestRepo.Passing));
        await _world.Repo.DriverWithChecks(provider).StartAsync(Templates.Load("direct"), new TaskOptions { TaskId = "t1", Description = "do it" });
        if (twoStarts)
        {
            Start("another");
        }

        var (exit, output) = await _world.RunAsync("desk", "say", _world.Key, "Check t1");
        Assert.True(exit == Program.Ok, output);
    }

    /// <summary>Another start of the first attempt, as an interrupted one leaves.</summary>
    private void Start(string commit, int attempt = 1)
    {
        var store = new EventStore(TaskLog);
        store.Append(new StepStarted { StepId = "implement", Attempt = attempt, BaseCommit = commit, Seq = store.ReadAll()[^1].Seq + 1 });
    }

    /// <summary>Writes the lines as a log ends them: the first line's ending is part of which log it is.</summary>
    private void Rewrite(params string[] lines) => File.WriteAllText(TaskLog, string.Concat(lines.Select(line => line + "\n")));

    private DeskFeed Feed()
    {
        var tasks = _tasks = _world.Repo.Source.FeedOf(_list, dataFolder: _world.Home);
        Until.True(() => { tasks.Refresh(); return tasks.LastTimes.Icon > TimeSpan.Zero; }, "the repository to be opened");
        var feed = new DeskFeed(tasks, _world.Home, NullLogger<DeskFeed>.Instance, TimeProvider.System, TestEngine.Of<CommitHistoryReader>(_world.Repo.Source));
        feed.Refresh();
        return feed;
    }

    private IRenderedComponent<ConversationView> View(DeskFeed feed)
    {
        Services.AddSingleton<IWorldFeed>(feed);
        return Render<ConversationView>(p => p.Add(x => x.Id, Id));
    }

    private static string[] Buttons(IRenderedComponent<ConversationView> view) =>
        [.. view.FindAll(".evidence-source button.long-open").Select(b => b.TextContent.Trim())];

    private static string Open(IRenderedComponent<ConversationView> view, int which = 0)
    {
        view.FindAll(".evidence-source button.long-open")[which].Click();
        return view.Find("[role=dialog]").TextContent;
    }

    private static void Close(IRenderedComponent<ConversationView> view)
    {
        view.Find("button.long-close").Click();
        Assert.Empty(view.FindAll("[role=dialog]"));
    }

    [Fact]
    public async Task A_reply_has_a_button_for_what_was_read_and_still_opens_it_after_a_restart_and_a_further_attempt()
    {
        await Asked();
        var view = View(Feed());

        // The reply also names t9, which was never read.
        var button = Assert.Single(Buttons(view));
        Assert.Contains("implement, attempt 1", button);
        var first = Open(view);
        Assert.Contains("began from commit", first);
        Assert.Contains("Check results", first);
        Close(view);

        Start("later", attempt: 2);
        using var restarted = new BunitContext();
        restarted.JSInterop.Mode = JSRuntimeMode.Loose;
        restarted.Services.AddSingleton<SentMoves>().AddScoped<OptionalParts>().AddSingleton<IWorldFeed>(Feed());
        var again = restarted.Render<ConversationView>(p => p.Add(x => x.Id, Id));

        Assert.Equal(button, Assert.Single(Buttons(again)));
        var opened = Open(again);
        Assert.Contains("attempt 1", opened);
        Assert.DoesNotContain("later", opened);
    }

    [Fact]
    public async Task Two_starts_of_one_attempt_are_told_apart_and_each_opens_only_its_own()
    {
        await Asked(twoStarts: true);
        var view = View(Feed());

        var buttons = Buttons(view);
        Assert.Equal(2, buttons.Length);
        Assert.NotEqual(buttons[0], buttons[1]);
        Assert.All(buttons, b => Assert.Contains("implement, attempt 1 · start #", b));
        var first = Open(view);
        Assert.DoesNotContain("began from commit another", first);
        Close(view);
        Assert.Contains("began from commit another", Open(view, 1));
    }

    [Theory]
    [InlineData("replaced", "Replaced: another log")]
    [InlineData("missing", "Missing: the recorded start")]
    [InlineData("unreadable", "cannot be read")]
    public async Task A_record_that_has_gone_is_said_to_and_nothing_else_is_shown(string how, string said)
    {
        await Asked();
        var view = View(Feed());
        var lines = File.ReadAllLines(TaskLog);
        switch (how)
        {
            case "replaced":
                Rewrite([lines[0].Replace("do it", "do that", StringComparison.Ordinal), .. lines[1..]]);
                Assert.NotEqual(lines[0], File.ReadLines(TaskLog).First());
                break;
            case "missing":
                Rewrite(lines[0]);
                break;
            default:
                File.AppendAllText(TaskLog, "not a record\n");
                break;
        }

        var opened = Open(view);

        Assert.Contains(said, opened);
        Assert.DoesNotContain("Check results", opened);
    }

    [Fact]
    public async Task A_clone_that_takes_the_key_is_shown_no_button_and_an_old_page_is_refused_until_the_key_is_back()
    {
        await Asked();
        var feed = Feed();
        var view = View(feed);
        Assert.Single(Buttons(view));
        using var clone = new SimulatedTestRepo(beside: _world.Repo);

        _list.Items.Clear();
        _list.Add(clone, _world.Key);

        Assert.Contains("Another checkout now has this repository's key.", Open(view));
        Close(view);
        Until.True(
            () => { _tasks!.Refresh(); feed.Refresh(); return feed.Conversation(Id)!.Items.All(i => i.Message?.Evidence is null); },
            "the links to be left out");
        Assert.DoesNotContain(feed.Conversation(Id)!.Items, i => i.Message?.Text.Contains("I looked at t1", StringComparison.Ordinal) == true);

        _list.Items.Clear();
        _list.Add(_world.Repo, _world.Key);
        Until.True(
            () => { _tasks!.Refresh(); feed.Refresh(); return feed.Conversation(Id)!.Items.Any(i => i.Message?.Evidence is not null); },
            "the links to come back");
    }
}
