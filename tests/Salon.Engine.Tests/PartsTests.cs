using Salon.Core;
using Salon.Engine;
using Salon.Providers;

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
    [Fact]
    public void A_template_that_is_not_built_in_is_refused()
    {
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
