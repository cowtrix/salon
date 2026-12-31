using Salon.Core;
using Salon.Providers.Fake;
using static Salon.Engine.Tests.SimulatedTestRepo;

namespace Salon.Engine.Tests;

public class SendReportRunTests
{
    private static readonly Workflow Reviewed = Templates.Load("reviewed");

    private const string ToFix = """[{ "kind": "to fix", "title": "The total is wrong", "detail": "a.txt line 1\nrounds down." }]""";

    private static FakeAttempt Reporting(FakeAttempt attempt, string findings) =>
        attempt with { ToolCalls = [new FakeToolCall { Tool = AgentReports.Tool, Select = [findings] }] };

    [Fact]
    public async Task The_findings_of_a_failed_review_reach_the_author_that_is_sent_back()
    {
        using var repo = new SimulatedTestRepo();
        var script = Script(Passing);
        script.Steps["review"] = [Reporting(new FakeAttempt { Succeeded = false, Result = "not this" }, ToFix), Reporting(new FakeAttempt(), "[]")];
        var provider = new FakeProvider(script);

        await repo.DriverWithChecks(provider).StartAsync(Reviewed, new TaskOptions { TaskId = "task" });

        var again = provider.Requests.Where(r => r.StepId == "implement").ElementAt(1);
        Assert.Contains("- to fix: The total is wrong\n  a.txt line 1\n  rounds down.", again.Prompt);
        Assert.DoesNotContain("not this", again.Prompt);
        // A pass with nothing found is one that has nothing to say.
        Assert.Equal("pass", repo.Events("task").OfType<StepFinished>().Last(f => f.StepId == "review").Result);
    }

    [Fact]
    public async Task An_authors_report_is_kept_beside_their_last_message_which_stays_the_result()
    {
        using var repo = new SimulatedTestRepo();
        var script = Script(Passing);
        var author = script.Steps["implement"][0] with { Result = "I built the first half." };
        script.Steps["implement"] = [author with { ToolCalls = [new FakeToolCall { Tool = AgentReports.Tool, Select = [ToFix, "partly done"] }] }];

        await repo.DriverWithChecks(new FakeProvider(script)).StartAsync(Reviewed, new TaskOptions { TaskId = "task" });

        var sent = Assert.Single(repo.Events("task").OfType<ReportSent>(), r => r.StepId == "implement");
        Assert.Equal((1, ReportVerdict.PartlyDone), (sent.Attempt, sent.Verdict));
        Assert.Equal("I built the first half.", repo.Events("task").OfType<StepFinished>().Single(f => f.StepId == "implement").Result);
    }

    [Fact]
    public async Task A_picture_an_author_chose_is_spared_when_a_later_steps_look_fills_the_task_past_200()
    {
        var config = DefaultConfig with { Tools = new ToolsConfig { Look = new LookTool { Serve = "serve {view} {port}" } } };
        using var repo = new SimulatedTestRepo(config);
        using var scratch = new TempFolder();
        var folder = Directory.CreateDirectory(Path.Combine(scratch.Path, "looks")).FullName;
        var kept = Path.Combine(repo.TasksDirectory, "task", "looks");
        byte[] png = [137, 80, 78, 71, 13, 10, 26, 10, 1];
        var chosen = Path.Combine(folder, "1-1.png");
        var later = Path.Combine(folder, "300-1.png");
        File.WriteAllBytes(chosen, png);
        File.WriteAllBytes(later, png);
        var looker = new LookToolTests.FakeLooker();
        looker.Gives = _ =>
        {
            // The reviewer's look, the second, finds the task full.
            if (looker.Jobs.Count == 2)
            {
                foreach (var call in Enumerable.Range(9, 200))
                {
                    File.WriteAllBytes(Path.Combine(kept, $"{call}-1.png"), png);
                }
            }

            return new LookResult([new LookedPage("/", [looker.Jobs.Count == 1 ? chosen : later], "Title", [], null)], null, "", TimeSpan.Zero, ToolProcessEnd.Completed);
        };
        var look = new FakeToolCall { Tool = ToolCommands.Look, Select = ["plans", "", "", "", "/"] };
        var show = System.Text.Json.JsonSerializer.Serialize(new[] { new { path = chosen, caption = "The page." } });
        var script = Script(Passing);
        script.Steps["implement"] = [script.Steps["implement"][0] with { ToolCalls = [look, new FakeToolCall { Tool = AgentReports.Tool, Select = ["[]", "done", "", show] }] }];
        script.Steps["review"] = [new FakeAttempt { ToolCalls = [look] }];
        var driver = repo.DriverWithChecks(new FakeProvider(script));
        driver.Looker = looker;

        await driver.StartAsync(Reviewed, new TaskOptions { TaskId = "task" });

        Assert.Equal([new ChosenPicture("1-1.png", "The page.")], Assert.Single(repo.Events("task").OfType<ReportSent>()).Shown);
        Assert.True(File.Exists(Path.Combine(kept, "1-1.png")));
        Assert.False(File.Exists(Path.Combine(kept, "9-1.png")));
    }

    [Theory]
    [InlineData(500, true)]
    [InlineData(5_000, false)]
    public async Task An_amount_to_add_is_kept_only_where_the_task_budget_as_it_stands_allows_it(long amount, bool kept)
    {
        using var repo = new SimulatedTestRepo();
        var script = Script(Passing);
        var suggest = $$"""{ "act": "add budget", "amount": {{amount}}, "reason": "It needs more" }""";
        script.Steps["implement"] = [script.Steps["implement"][0] with { ToolCalls = [new FakeToolCall { Tool = AgentReports.Tool, Select = ["[]", "done", suggest] }] }];

        await repo.DriverWithChecks(new FakeProvider(script)).StartAsync(Reviewed, new TaskOptions { TaskId = "task", Budget = 1_000 });

        var sent = Assert.Single(repo.Events("task").OfType<ReportSent>(), r => r.StepId == "implement");
        Assert.Equal(kept ? amount : null, sent.Suggestion?.Amount);
    }
}
