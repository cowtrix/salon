using Salon.Core;
using Salon.Engine;
using Salon.Providers.Fake;
using static Salon.Engine.Tests.SimulatedTestRepo;

namespace Salon.Engine.Tests;

/// <summary>The effort a provider is given, from the entry of the model a step or a role runs on.</summary>
public class EffortInRequestsTests
{
    private static async Task<IReadOnlyList<(string Step, string? Effort)>> Efforts(SalonConfig config, Workflow workflow)
    {
        using var repo = new SimulatedTestRepo(config with { Checks = DefaultConfig.Checks });
        var provider = new FakeProvider(Script(Passing));

        await repo.DriverWithChecks(provider).StartAsync(workflow, new TaskOptions { TaskId = "task" });

        return [.. provider.Requests.Select(r => (r.StepId, r.Effort))];
    }

    [Fact]
    public async Task A_choice_for_the_task_gives_its_effort_to_that_step_alone()
    {
        var config = SalonJson.ParseConfig("""
            {
              "provider": "fake",
              "models": { "fast": "author", "deep": "reviewer", "usual": "ordinary" },
              "roleModels": { "implement": "fast", "review": "usual" }
            }
            """);

        var efforts = await Efforts(config, Templates.Load("direct") with { StepModels = new Dictionary<string, string> { ["review"] = "deep:high" } });

        Assert.Equal([("implement", null), ("review", "high")], efforts);
    }

    [Fact]
    public async Task A_level_with_an_effort_gives_it_to_a_step_that_nothing_else_chose_a_model_for()
    {
        var config = DefaultConfig with
        {
            Provider = "fake",
            Efforts = new Dictionary<string, string> { ["verifier"] = "low" },
        };

        var efforts = await Efforts(config, Templates.Load("direct"));

        Assert.Equal([("implement", null), ("review", "low")], efforts);
    }

    [Fact]
    public async Task A_task_that_is_continued_keeps_the_effort_it_started_with_whatever_salon_json_says_now()
    {
        var config = DefaultConfig with
        {
            Provider = "fake",
            Efforts = new Dictionary<string, string> { ["verifier"] = "low" },
        };
        using var repo = new SimulatedTestRepo(config with { Checks = DefaultConfig.Checks });
        var interrupted = repo.DriverWithChecks(new FakeProvider(Script(Passing)));
        interrupted.Probe = (point, step, _) => point == DriverPoint.AfterStepStarted && step == "review";
        await Assert.ThrowsAsync<DriverInterruptedException>(
            () => interrupted.StartAsync(Templates.Load("direct"), new TaskOptions { TaskId = "task" }));
        repo.WriteConfig(config with { Checks = DefaultConfig.Checks, Efforts = new Dictionary<string, string> { ["verifier"] = "high" } });
        var provider = new FakeProvider(Script(Passing));

        await repo.DriverWithChecks(provider).ResumeAsync("task");

        Assert.Equal("low", provider.Requests.Single(r => r.StepId == "review").Effort);
    }

    [Fact]
    public async Task A_desk_turn_is_given_the_effort_of_the_model_its_role_names()
    {
        var config = SalonJson.ParseConfig("""
            {
              "provider": "fake",
              "models": { "deep": { "id": "m-deep", "effort": "xhigh" }, "plain": "m-plain" },
              "roleModels": { "desk": "deep" }
            }
            """);
        using var repo = new SimulatedTestRepo(config);
        var data = Directory.CreateTempSubdirectory("salon-effort-");
        try
        {
            var provider = new FakeProvider(new FakeScript { Sessions = Path.Combine(data.FullName, "sessions") });
            var room = TestEngine.DeskRoom(data.FullName, "atlas", repo.Root, ["direct"], "m-deep", repo.Source, config);
            var host = TestEngine.Conversations(provider);
            host.Say(room.Settings, ConversationState.Human, "hello");

            await host.RunTurnAsync(room.Settings);

            var turn = provider.Turns.Single();
            Assert.Equal(("m-deep", "xhigh"), (turn.Model, turn.Effort));
        }
        finally
        {
            data.Delete(recursive: true);
        }
    }
}
