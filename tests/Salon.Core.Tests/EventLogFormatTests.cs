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
