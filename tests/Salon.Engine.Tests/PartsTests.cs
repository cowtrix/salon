using Salon.Core;
using Salon.Engine;
using Salon.Providers;
using Salon.Providers.Fake;

namespace Salon.Engine.Tests;

public class ArchitectureTests
{
    [Fact]
    public void The_engine_references_no_concrete_provider()
    {
        var references = typeof(Driver).Assembly.GetReferencedAssemblies().Select(a => a.Name!).ToList();

        Assert.Contains("Salon.Providers.Abstractions", references);
        Assert.DoesNotContain(references, name =>
            name.StartsWith("Salon.Providers.", StringComparison.Ordinal) && name != "Salon.Providers.Abstractions");
    }

    [Fact]
    public void The_provider_contract_references_only_core()
    {
        var references = typeof(IAgentProvider).Assembly.GetReferencedAssemblies().Select(a => a.Name!);

        Assert.All(
            references.Where(name => name.StartsWith("Salon", StringComparison.Ordinal)),
            name => Assert.Equal("Salon.Core", name));
    }
}

public class TemplateTests
{
    [Theory]
    [InlineData("direct")]
    [InlineData("reviewed")]
    public void Built_in_templates_pass_the_validator(string name)
    {
        var workflow = Templates.Load(name);

        Assert.Equal(name, workflow.Id);
        Assert.Empty(Validator.Validate(workflow));
        Assert.Equal(["src/**", "tests/**"], workflow.Steps.Single(s => s.Kind == StepKind.Author).WriteScope);
        Assert.Equal(["build", "test"], workflow.Steps.Single(s => s.Kind == StepKind.Check).Checks);
    }

    [Fact]
    public void Reviewed_adds_two_loops_with_a_limit_of_two()
    {
        Assert.Empty(Templates.Load("direct").Loops);
        Assert.Equal(
            [new Loop("check", "implement", 2), new Loop("review", "implement", 2)],
            Templates.Load("reviewed").Loops);
    }

    [Fact]
    public void Template_names_are_the_embedded_resources()
    {
        Assert.Equal(["direct", "light", "reviewed", "docs", "plan"], Templates.Names);
        Assert.Throws<ArgumentException>(() => Templates.Load("missing"));
    }
}

public sealed class EventStoreTests : IDisposable
{
    private readonly string _path = Path.Combine(Path.GetTempPath(), "salon-tests", $"{Guid.NewGuid():N}.jsonl");

    public void Dispose() => File.Delete(_path);

    [Fact]
    public void Events_are_read_back_in_order()
    {
        var store = new EventStore(_path);
        store.Append(new GateOpened { Seq = 1, StepId = "g" });
        store.Append(new GateDecided { Seq = 2, StepId = "g", Approved = true });

        var events = new EventStore(_path).ReadAll();

        Assert.Equal([1L, 2L], events.Select(e => e.Seq));
        Assert.IsType<GateOpened>(events[0]);
        Assert.True(Assert.IsType<GateDecided>(events[1]).Approved);
        Assert.Equal(2, File.ReadAllLines(_path).Length);
    }

    [Fact]
    public void A_truncated_last_line_is_ignored_and_then_overwritten()
    {
        var store = new EventStore(_path);
        store.Append(new GateOpened { Seq = 1, StepId = "g" });
        File.AppendAllText(_path, "{\"type\":\"gateDecided\",\"stepId\":\"g\",\"appr");

        Assert.Equal(1L, Assert.Single(store.ReadAll()).Seq);

        store.Append(new GateDecided { Seq = 2, StepId = "g", Approved = false });

        Assert.Equal([1L, 2L], store.ReadAll().Select(e => e.Seq));
        Assert.Equal(2, File.ReadAllLines(_path).Length);
    }

    [Fact]
    public void A_bad_line_in_the_middle_is_an_error()
    {
        File.WriteAllText(_path, "not json\n" + SalonJson.SerializeEvent(new GateOpened { Seq = 1, StepId = "g" }) + "\n");

        Assert.ThrowsAny<System.Text.Json.JsonException>(() => new EventStore(_path).ReadAll());
    }

    [Fact]
    public void A_missing_file_is_an_empty_log()
    {
        Assert.Empty(new EventStore(_path).ReadAll());
    }
}

public sealed class FakeProviderTests : IDisposable
{
    private readonly string _directory = Path.Combine(Path.GetTempPath(), "salon-tests", Guid.NewGuid().ToString("N"));

    public FakeProviderTests() => Directory.CreateDirectory(_directory);

    public void Dispose() => Directory.Delete(_directory, recursive: true);

    private StepRequest Request(string step, int attempt) => new()
    {
        TaskId = "r",
        StepId = step,
        Attempt = attempt,
        Role = "",
        Prompt = "",
        Model = "m",
        WorkingDirectory = _directory,
    };

    private static async Task<List<AgentEvent>> Collect(FakeProvider provider, StepRequest request)
    {
        var events = new List<AgentEvent>();
        await foreach (var e in provider.RunStepAsync(request, CancellationToken.None))
        {
            events.Add(e);
        }

        return events;
    }

    [Fact]
    public async Task A_scripted_attempt_writes_its_files_and_reports()
    {
        var script = FakeScript.Parse("""
            { "steps": { "implement": [ { "files": { "src/deep/a.txt": "hello" }, "inputTokens": 3, "outputTokens": 4, "result": "did it" } ] } }
            """);

        var events = await Collect(new FakeProvider(script), Request("implement", 1));

        Assert.Equal("hello", File.ReadAllText(Path.Combine(_directory, "src", "deep", "a.txt")));
        Assert.Equal("src/deep/a.txt", events.OfType<AgentFileChanged>().Single().Path);
        Assert.Equal(new AgentUsage(3, 4), events.OfType<AgentUsage>().Single());
        Assert.Equal(new AgentFinished("did it", true), events[^1]);
    }

    [Fact]
    public async Task The_attempt_number_selects_the_script_entry()
    {
        var script = new FakeScript
        {
            Steps = { ["s"] = [new FakeAttempt { Succeeded = false, Result = "first" }, new FakeAttempt { Result = "second" }] },
        };
        var provider = new FakeProvider(script);

        Assert.Equal(new AgentFinished("first", false), (await Collect(provider, Request("s", 1)))[^1]);
        Assert.Equal(new AgentFinished("second", true), (await Collect(provider, Request("s", 2)))[^1]);
        Assert.Equal(new AgentFinished("second", true), (await Collect(provider, Request("s", 9)))[^1]);
        Assert.Equal(new AgentFinished("first", false), (await Collect(new FakeProvider(script), Request("s", 1)))[^1]);
    }

    [Fact]
    public async Task A_scripted_attempt_may_give_no_answer_and_then_has_not_succeeded()
    {
        var script = FakeScript.Parse("""{ "steps": { "s": [ { "noAnswer": true, "result": "nothing" } ] } }""");

        Assert.Equal(new AgentFinished("nothing", false, NoAnswer: true), (await Collect(new FakeProvider(script), Request("s", 1)))[^1]);
    }

    [Fact]
    public async Task An_attempt_stopped_at_its_time_or_at_the_limit_gave_no_answer()
    {
        var script = new FakeScript { Steps = { ["s"] = [new FakeAttempt { TimedOut = true }, new FakeAttempt { Limit = new FakeLimit() }] } };
        var provider = new FakeProvider(script);

        Assert.True(Assert.IsType<AgentFinished>((await Collect(provider, Request("s", 1)))[^1]).NoAnswer);
        Assert.True(Assert.IsType<AgentFinished>((await Collect(provider, Request("s", 2)))[^1]).NoAnswer);
    }

    [Fact]
    public async Task It_can_write_anywhere_it_is_told_to()
    {
        var script = new FakeScript { Steps = { ["s"] = [new FakeAttempt { Files = { ["outside/x.txt"] = "x" } }] } };

        await Collect(new FakeProvider(script), Request("s", 1));

        Assert.True(File.Exists(Path.Combine(_directory, "outside", "x.txt")));
    }

    [Fact]
    public async Task It_can_throw_after_writing()
    {
        var script = new FakeScript { Steps = { ["s"] = [new FakeAttempt { Files = { ["a.txt"] = "x" }, Throw = "boom" }] } };

        var e = await Assert.ThrowsAsync<InvalidOperationException>(() => Collect(new FakeProvider(script), Request("s", 1)));

        Assert.Equal("boom", e.Message);
        Assert.True(File.Exists(Path.Combine(_directory, "a.txt")));
    }

    [Fact]
    public async Task A_script_survives_a_round_trip_through_a_file()
    {
        var path = Path.Combine(_directory, "script.json");
        var script = new FakeScript { Steps = { ["s"] = [new FakeAttempt { InputTokens = 1000000, Result = "big" }] } };
        File.WriteAllText(path, script.ToJson());

        var events = await Collect(new FakeProvider(FakeScript.Load(path)), Request("s", 1));

        Assert.Equal(new AgentUsage(1000000, 0), events.OfType<AgentUsage>().Single());
    }

    [Fact]
    public void It_declares_that_it_calls_tools_itself_and_holds_sessions()
    {
        Assert.Equal(ProviderCapabilities.CallsTools | ProviderCapabilities.Resume, new FakeProvider(new FakeScript()).Capabilities);
    }
}
