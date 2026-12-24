using Salon.Core;
using Salon.Engine;
using Salon.Providers;

namespace Salon.Engine.Tests;

public class ArchitectureTests
{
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

    private static string Line(long seq) => SalonJson.SerializeEvent(new GateOpened { Seq = seq, StepId = "g" });

    [Fact]
    public void A_passable_line_of_an_unknown_type_is_skipped_and_the_lines_after_it_are_read()
    {
        var first = Line(1) + "\n";
        File.WriteAllText(_path, first + "{\"type\":\"fromTheFuture\",\"seq\":2,\"passable\":true}\n" + Line(3) + "\n");
        var store = new EventStore(_path);

        Assert.Equal([1L, 3L], store.ReadAll().Select(e => e.Seq));
        var all = store.ReadFrom(0);
        Assert.Null(all.Problem);
        Assert.Equal([1L, 3L], all.Events.Select(e => e.Seq));
        var later = store.ReadFrom(first.Length);
        Assert.Null(later.Problem);
        Assert.Equal([3L], later.Events.Select(e => e.Seq));
    }

    [Fact]
    public void The_highest_seq_of_the_skipped_lines_is_given_and_a_line_without_a_number_adds_nothing()
    {
        File.WriteAllText(_path, Line(1) + "\n{\"type\":\"fromTheFuture\",\"seq\":5,\"passable\":true}\n" + Line(6) + "\n" +
            "{\"type\":\"fromTheFuture\",\"seq\":\"9\",\"passable\":true}\n{\"type\":\"fromTheFuture\",\"passable\":true}\n");

        Assert.Equal(5L, new EventStore(_path).HighestSkippedSeq());
    }

    [Fact]
    public void A_conversation_event_after_a_skipped_last_line_takes_a_seq_no_other_line_has()
    {
        var directory = Path.Combine(Path.GetTempPath(), "salon-tests", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(directory);
        var log = Path.Combine(directory, ConversationHost.LogFile);
        try
        {
            File.WriteAllText(log, Line(1) + "\n" + Line(2) + "\n" + Line(3) + "\n" + Line(4) + "\n{\"type\":\"fromTheFuture\",\"seq\":5,\"passable\":true}\n");

            TestEngine.Conversations().RecordIf(
                new ConversationSettings(directory, directory, "", ""), _ => true,
                new ForkAnswered { Id = "f", Words = "Yes.", By = ConversationState.Human });

            var seqs = File.ReadAllLines(log).Select(l => System.Text.Json.JsonDocument.Parse(l).RootElement.GetProperty("seq").GetInt64()).ToList();
            Assert.Equal(6L, seqs[^1]);
            Assert.Equal(seqs.Count, seqs.Distinct().Count());
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    [Theory]
    [InlineData("{\"type\":\"fromTheFuture\",\"seq\":2}")]
    [InlineData("{\"type\":\"fromTheFuture\",\"seq\":2,\"passable\":false}")]
    [InlineData("{\"type\":\"fromTheFuture\",\"seq\":2,\"passable\":\"true\"}")]
    public void An_unknown_type_that_is_not_passable_ends_the_read_and_is_named(string unknown)
    {
        var first = Line(1) + "\n";
        File.WriteAllText(_path, first + unknown + "\n" + Line(3) + "\n");
        var store = new EventStore(_path);

        var read = store.ReadFrom(0);

        Assert.Equal([1L], read.Events.Select(e => e.Seq));
        Assert.Equal(first.Length, read.Offset);
        Assert.Contains("fromTheFuture", read.Problem);
        Assert.Contains("newer build", read.Problem);
        Assert.ThrowsAny<Exception>(() => store.ReadAll());
    }

    [Fact]
    public void An_unknown_type_that_is_not_passable_is_an_error_even_as_the_last_line()
    {
        File.WriteAllText(_path, Line(1) + "\n{\"type\":\"fromTheFuture\",\"seq\":2}");

        Assert.ThrowsAny<Exception>(() => new EventStore(_path).ReadAll());
    }

    [Theory]
    [InlineData("{\"type\":\"gateOpened\",\"seq\":2,\"stepId\":7,\"passable\":true}")]
    [InlineData("{\"seq\":2,\"passable\":true}")]
    [InlineData("{\"type\":\"fromTheFuture\",\"seq\":2,\"passable\":true")]
    [InlineData("passable\":true}")]
    public void A_damaged_line_is_a_fault_whatever_it_says_of_passing(string damaged)
    {
        var first = Line(1) + "\n";
        File.WriteAllText(_path, first + damaged + "\n" + Line(3) + "\n");

        var read = new EventStore(_path).ReadFrom(0);

        Assert.Equal([1L], read.Events.Select(e => e.Seq));
        Assert.Equal(first.Length, read.Offset);
        Assert.NotNull(read.Problem);
        Assert.ThrowsAny<Exception>(() => new EventStore(_path).ReadAll());
    }

    [Fact]
    public void A_passable_last_line_is_kept_and_given_its_newline_by_an_append()
    {
        File.WriteAllText(_path, Line(1) + "\n{\"type\":\"fromTheFuture\",\"seq\":2,\"passable\":true}");
        var store = new EventStore(_path);

        store.Append(new GateDecided { Seq = 3, StepId = "g", Approved = true });

        Assert.Equal(3, File.ReadAllLines(_path).Length);
        Assert.Contains("fromTheFuture", File.ReadAllLines(_path)[1]);
        Assert.Equal([1L, 3L], store.ReadAll().Select(e => e.Seq));
    }

    [Fact]
    public void A_marked_event_is_written_as_passable_and_an_unmarked_one_is_not()
    {
        var compressed = SalonJson.SerializeEvent(new SessionCompressed { StepId = "s", Attempt = 1, Trigger = "auto" });

        Assert.Contains("\"passable\":true", compressed);
        Assert.DoesNotContain("passable", Line(1));
        Assert.IsType<SessionCompressed>(SalonJson.ParseEvent(compressed));
    }

    [Fact]
    public void A_missing_file_is_an_empty_log()
    {
        Assert.Empty(new EventStore(_path).ReadAll());
    }
}
