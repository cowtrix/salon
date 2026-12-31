using System.Reflection;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Salon.Core.Tests;

public class EventLogFormatTests
{
    private static readonly DateTimeOffset At = new(2026, 12, 10, 9, 30, 0, TimeSpan.Zero);

    // Other builds read the logs salon writes, so each event's discriminator and shape must stay readable.
    [Fact]
    public void Every_event_has_a_discriminator_and_is_one_line_that_survives_a_round_trip_through_the_serializer_of_the_logs()
    {
        var derived = typeof(TaskEvent).GetCustomAttributes<JsonDerivedTypeAttribute>().ToList();
        var types = typeof(TaskEvent).Assembly.GetTypes().Where(t => t is { IsAbstract: false, IsClass: true } && t.IsSubclassOf(typeof(TaskEvent))).ToList();
        Assert.NotEmpty(types);

        foreach (var type in types)
        {
            Assert.True(derived.Any(a => a.DerivedType == type && a.TypeDiscriminator is string { Length: > 0 }), $"{type.Name} has no discriminator on TaskEvent.");

            var line = SalonJson.SerializeEvent(Sample(type));
            var read = SalonJson.ParseEvent(line);

            Assert.True(!line.Contains('\n'), $"{type.Name} is written over more than one line.");
            Assert.True(type == read.GetType(), $"{type.Name} was read back as {read.GetType().Name}.");
            Assert.True(line == SalonJson.SerializeEvent(read), $"{type.Name} did not survive a round trip: {line}");
            using var document = JsonDocument.Parse(line);
            Assert.True(document.RootElement.TryGetProperty("type", out _), $"{type.Name} is written with no type.");
        }
    }

    [Fact]
    public void A_finished_call_from_before_pictures_were_recorded_reads_and_is_written_back_without_them()
    {
        const string Old = """{"type":"toolCallFinished","stepId":"implement","attempt":1,"call":3,"exitCode":0,"output":"look took 2.0 seconds.","end":"completed","durationMs":2000,"seq":4,"at":"2026-12-10T09:30:00+00:00"}""";

        var read = Assert.IsType<ToolCallFinished>(SalonJson.ParseEvent(Old));

        Assert.Equal((3L, 2000L), (read.Call, read.DurationMs));
        Assert.Null(read.Pictures);
        Assert.DoesNotContain("\"pictures\"", SalonJson.SerializeEvent(read), StringComparison.Ordinal);
    }

    // The sample above leaves the list of pictures null.
    [Fact]
    public void A_finished_looks_pictures_survive_a_round_trip_through_the_log()
    {
        LookPicture[] pictures =
        [
            new("3-1.png", "/plane", "plans", 800, 600, true),
            new("3-2.png", "/list", "", 1440, 900, false) { NotKept = "It is not a PNG picture." },
        ];

        var line = SalonJson.SerializeEvent(new ToolCallFinished { StepId = "implement", Attempt = 1, Call = 3, ExitCode = 0, Pictures = pictures });

        Assert.Equal(pictures, Assert.IsType<ToolCallFinished>(SalonJson.ParseEvent(line)).Pictures);
    }

    [Fact]
    public void A_report_from_before_pictures_could_be_chosen_reads_and_is_written_back_without_them()
    {
        const string Old = """{"type":"reportSent","stepId":"review","attempt":1,"findings":[],"seq":4,"at":"2026-01-01T00:00:00+00:00"}""";

        var read = Assert.IsType<ReportSent>(SalonJson.ParseEvent(Old));

        Assert.Equal(("review", 1), (read.StepId, read.Attempt));
        Assert.Null(read.Shown);
        Assert.DoesNotContain("\"shown\"", SalonJson.SerializeEvent(read), StringComparison.Ordinal);
    }

    // The sample below leaves the list of chosen pictures null.
    [Fact]
    public void A_reports_chosen_pictures_survive_a_round_trip_through_the_log()
    {
        ChosenPicture[] shown = [new("3-1.png", "The plane, dark."), new("3-2.png", "The list.")];

        var line = SalonJson.SerializeEvent(new ReportSent { StepId = "review", Attempt = 1, Findings = [], Shown = shown });

        Assert.Equal(shown, Assert.IsType<ReportSent>(SalonJson.ParseEvent(line)).Shown);
    }

    /// <summary>
    /// A sample of an event type, made without naming it: each settable property gets a value that is not its
    /// type's default (strings, numbers, booleans, times, enums), and a list gets an empty one. Any other property
    /// keeps what the type gives it, which is null where the event is whole without it.
    /// </summary>
    private static TaskEvent Sample(Type type)
    {
        var e = (TaskEvent)Activator.CreateInstance(type)!;
        foreach (var property in type.GetProperties().Where(p => p.SetMethod is { IsPublic: true } && p.GetIndexParameters().Length == 0))
        {
            if (Value(property.PropertyType, property.GetValue(e)) is { } value)
            {
                property.SetValue(e, value);
            }
        }

        return e;
    }

    private static object? Value(Type type, object? current)
    {
        var plain = Nullable.GetUnderlyingType(type) ?? type;
        if (plain == typeof(string))
        {
            return "text";
        }

        if (plain == typeof(int))
        {
            return 7;
        }

        if (plain == typeof(long))
        {
            return 7L;
        }

        if (plain == typeof(bool))
        {
            return true;
        }

        if (plain == typeof(DateTimeOffset))
        {
            return At;
        }

        if (plain.IsEnum)
        {
            return Enum.GetValues(plain).Cast<object>().Last();
        }

        if (current is null && type.IsGenericType && type.GetGenericTypeDefinition() == typeof(IReadOnlyList<>))
        {
            return Array.CreateInstance(type.GetGenericArguments()[0], 0);
        }

        return current;
    }
}
