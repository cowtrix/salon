using System.Text.RegularExpressions;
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

/// <summary>
/// The way from a quoted account to its evidence on real plan and task logs, with a scripted Desk: nothing is spent.
/// The question is accepted as the host accepts it; the process that runs the turn is not started, as the turn is run in the test.
/// </summary>
public sealed class ClaimToEvidenceTests : Bunit.BunitContext
{
    private static readonly Address One = new("TST", "PL", 1);
    private const string Claim = "The checks passed and the keyboard was tried.";
    private const string Secret = "Build the secret record exactly as told.";

    private readonly SimulatedDesk _world = new(new FakeReply
    {
        When = "keyboard",
        Say = "I read the attempt.",
        ToolCalls = [new FakeToolCall { Tool = Desk.StepEvidence, Select = ["t1", "implement", "", ""] }],
    });

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        if (disposing)
        {
            _world.Dispose();
        }
    }

    private string TaskLog => Path.Combine(_world.Repo.TasksDirectory, "t1", "events.jsonl");

    private async Task<QuoteReference> Landing()
    {
        const string Document = "docs/salon/plans/TST-PL-1-a-plan.md";
        var repo = _world.Repo;
        repo.ConfigureUserName("test");
        repo.Write(Document, "# A plan\n\n- [ ] [[a]] One.\n- [ ] [[b]] {after a; gate} Land.\n");
        repo.CommitPath(Document, "A plan");
        PlanApprovals.Approve(repo.Root, repo.Source, One, 1000, ["src/**"], TimeProvider.System);
        var attempt = SimulatedTestRepo.Passing with { Result = Claim };
        attempt.Files["src/record.md"] = "record";
        await repo.DriverWithChecks(new FakeProvider(SimulatedTestRepo.Script(attempt)))
            .StartAsync(Templates.Load("direct"), new TaskOptions { TaskId = "t1", Description = Secret, Steps = ["TST-PL-1a"] });

        var log = new PlanLog(repo.Root, One);
        var tip = repo.Source.Open(repo.Root, new("test", "test@localhost")).ResolveBranch("tst/pl-1");
        log.Append(TimeProvider.System, _ => new GateQuoted { Gate = "b", Commit = tip, Quotes = [new("account of TST-PL-1a", Claim, true)] });
        log.Append(TimeProvider.System, _ => new LandingChecked { Gate = "b", Commit = tip });
        var record = Assert.Single(log.Read().OfType<GateQuoted>());
        return new QuoteReference(_world.Key, GateSources.CheckoutOf(repo.Root), One, "b", tip, record.Seq, 0);
    }

    /// <summary>The attempt is started again, as one that was interrupted is.</summary>
    private void Restart()
    {
        var store = new EventStore(TaskLog);
        store.Append(new StepStarted { StepId = "implement", Attempt = 1, BaseCommit = "another", Seq = store.ReadAll()[^1].Seq + 1 });
    }

    private DeskFeed Feed(out FolderTaskFeed tasks)
    {
        var list = new FixedRepositories(new ListedRepository(_world.Key, _world.Repo.Root));
        tasks = _world.Repo.Source.FeedOf(list, dataFolder: _world.Home);
        var opened = tasks;
        Until.True(() => { opened.Refresh(); return opened.LastTimes.Icon > TimeSpan.Zero; }, "the repository to be opened");
        var feed = new DeskFeed(tasks, _world.Home, NullLogger<DeskFeed>.Instance, TimeProvider.System, TestEngine.Of<CommitHistoryReader>(_world.Repo.Source));
        feed.Refresh();
        return feed;
    }

    private static string Start(string dialog) => Regex.Match(dialog, @"Start \S+#\d+").Value;

    [Fact]
    public async Task The_reply_and_the_landing_open_the_same_start_after_a_restart_and_the_desk_is_given_no_transcript()
    {
        var about = await Landing();
        Restart();
        Assert.Null(new DeskQuestions(new RepositoryList(_world.Home, _world.Repo.Source), _world.Repo.Source, TimeProvider.System, _world.Home)
            .Accept(about, "Was the keyboard tried?"));

        var (exit, output) = await _world.RunAsync("desk", "turn", _world.Key);
        Assert.True(exit == Program.Ok, output);

        // What the Desk was told of the passage names the attempt behind it; what step_evidence gave back holds no more than counts and verdicts.
        Assert.Contains(_world.Sessioned, line => line.Contains("Origin: task", StringComparison.Ordinal) && line.Contains("step `implement`", StringComparison.Ordinal));
        var answered = string.Join('\n', _world.State.Lines.Select(l => l.Text)) + output;
        Assert.Contains("step_evidence said: ", answered);
        Assert.Contains("Attempt 1", answered);
        Assert.DoesNotContain(Secret, answered);
        Assert.DoesNotContain("Select", answered);

        // A new server on the same folders.
        var feed = Feed(out var tasks);
        JSInterop.Mode = JSRuntimeMode.Loose;
        Services.AddSingleton<SentMoves>().AddScoped<OptionalParts>().AddSingleton<IWorldFeed>(feed);
        var reply = Render<ConversationView>(p => p.Add(x => x.Id, WorldView.DeskNodeId(_world.Key)));
        reply.Find(".evidence-source button.long-open").Click();
        var fromReply = Start(reply.Find("[role=dialog]").TextContent);

        var landing = tasks.Plans.Single().Plan.Landing!.ReferenceTo(_world.Key, One, 0)!;
        var evidence = Render<QuoteEvidenceView>(p => p.Add(x => x.Subject, "account of TST-PL-1a").Add(x => x.Read, () => feed.Origins(landing)));
        evidence.Find("button.long-open").Click();
        var fromLanding = Start(evidence.Find("[role=dialog]").TextContent);

        Assert.NotEqual("", fromReply);
        Assert.Equal(fromReply, fromLanding);
        Assert.DoesNotContain("began from commit another", reply.Find("[role=dialog]").TextContent);
    }
}
