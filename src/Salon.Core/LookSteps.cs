using System.Text.Json;

namespace Salon.Core;

/// <summary>What a step of <c>look</c> acts on: a thing by its spoken name, and its role where given, or by a CSS selector.</summary>
public sealed record LookTarget(string? Name, string? Role, string? Css);

/// <summary>One step of a call to <c>look</c>. What its <paramref name="Do"/> does not need is left empty.</summary>
public sealed record LookStep(string Do)
{
    public const string Click = "click";
    public const string Hover = "hover";
    public const string Type = "type";
    public const string Press = "press";
    public const string Wheel = "wheel";
    public const string Drag = "drag";
    public const string Wait = "wait";
    public const string Picture = "picture";
    public const string Focus = "focus";

    /// <summary>Null for a step that takes none, and for typing into what has the focus.</summary>
    public LookTarget? Target { get; init; }

    public string Text { get; init; } = "";

    public string Key { get; init; } = "";

    /// <summary>How far the wheel is turned or the pointer moved, in pixels.</summary>
    public (double X, double Y) By { get; init; }

    public int Ms { get; init; }

    /// <summary>How many times a key is pressed, one stroke after another.</summary>
    public int Times { get; init; } = 1;
}

/// <summary>Reads the steps of a call to <c>look</c> from the JSON they are given as.</summary>
internal static class LookSteps
{
    private static readonly string[] Actions =
        [LookStep.Click, LookStep.Hover, LookStep.Type, LookStep.Press, LookStep.Wheel, LookStep.Drag, LookStep.Wait, LookStep.Picture, LookStep.Focus];

    private sealed class Refused(string reason) : Exception(reason);

    public static (IReadOnlyList<LookStep> Steps, string? Refusal) Read(string json)
    {
        const string NotAList = "The steps are a list of objects, each with `do` and what that needs.";
        try
        {
            using var document = JsonDocument.Parse(json);
            if (document.RootElement.ValueKind != JsonValueKind.Array)
            {
                return ([], NotAList);
            }

            var given = document.RootElement.GetArrayLength();
            if (given > ToolCommands.MostSteps)
            {
                return ([], $"A call has at most {ToolCommands.MostSteps} steps; {given} were given.");
            }

            var steps = new List<LookStep>();
            foreach (var element in document.RootElement.EnumerateArray())
            {
                try
                {
                    steps.Add(Step(element));
                }
                catch (Refused e)
                {
                    return ([], $"Step {steps.Count + 1}: {e.Message}");
                }
            }

            return (steps, null);
        }
        catch (JsonException)
        {
            return ([], NotAList);
        }
    }

    private static LookStep Step(JsonElement element)
    {
        if (element.ValueKind != JsonValueKind.Object)
        {
            throw new Refused("a step is an object with `do` and what that needs.");
        }

        var fields = new Dictionary<string, JsonElement>(StringComparer.Ordinal);
        foreach (var property in element.EnumerateObject())
        {
            if (!fields.TryAdd(property.Name, property.Value))
            {
                throw new Refused($"`{ToolCommands.Shown(property.Name)}` is given twice.");
            }
        }

        if (!fields.Remove("do", out var said))
        {
            throw new Refused("`do` is missing.");
        }

        var action = Words(said, "do");
        if (!Actions.Contains(action))
        {
            throw new Refused($"'{ToolCommands.Shown(action)}' is not something a step does. `do` is one of {string.Join(", ", Actions)}.");
        }

        JsonElement Needed(string name) =>
            fields.Remove(name, out var value) ? value : throw new Refused($"`{action}` needs `{name}`.");

        var step = new LookStep(action);
        switch (action)
        {
            case LookStep.Click or LookStep.Hover:
                step = step with { Target = Target(fields, action) ?? throw NoTarget(action) };
                break;
            case LookStep.Type:
                step = step with { Text = Words(Needed("text"), "text", mayBeEmpty: true), Target = Target(fields, action) };
                break;
            case LookStep.Press:
                step = step with { Key = Words(Needed("key"), "key") };
                if (fields.Remove("times", out var times))
                {
                    step = times.ValueKind == JsonValueKind.Number && times.TryGetInt32(out var presses) && presses is >= 1 and <= ToolCommands.MostPresses
                        ? step with { Times = presses }
                        : throw new Refused($"`times` is a whole number from 1 to {ToolCommands.MostPresses}.");
                }

                break;
            case LookStep.Wheel or LookStep.Drag:
                step = step with { Target = Target(fields, action) ?? throw NoTarget(action), By = Distance(Needed("by")) };
                break;
            case LookStep.Wait:
                var ms = Needed("ms");
                step = ms.ValueKind == JsonValueKind.Number && ms.TryGetInt32(out var count) && count is >= 1 and <= ToolCommands.LongestWait
                    ? step with { Ms = count }
                    : throw new Refused($"`ms` is a whole number from 1 to {ToolCommands.LongestWait}.");
                break;
        }

        return fields.Count == 0 ? step : throw new Refused($"`{action}` takes no `{ToolCommands.Shown(fields.Keys.First())}`.");
    }

    private static Refused NoTarget(string action) => new($"`{action}` needs a target: `name` or `css`.");

    /// <summary>The target among the fields, taken out of them; null where none of a target's fields is given.</summary>
    private static LookTarget? Target(Dictionary<string, JsonElement> fields, string action)
    {
        string? Taken(string name) => fields.Remove(name, out var value) ? Words(value, name) : null;

        var (name, role, css) = (Taken("name"), Taken("role"), Taken("css"));
        if (name is not null && css is not null)
        {
            throw new Refused("a target is `name` or `css`, not both.");
        }

        if (role is not null && name is null)
        {
            throw new Refused("`role` goes with `name`.");
        }

        return name is null && css is null ? null : new LookTarget(name, role, css);
    }

    private static string Words(JsonElement value, string name, bool mayBeEmpty = false)
    {
        string? text = null;
        if (value.ValueKind == JsonValueKind.String)
        {
            try
            {
                text = value.GetString();
            }
            catch (InvalidOperationException)
            {
                // It holds what no text can.
            }
        }

        return text is not null && (mayBeEmpty || text.Length > 0) ? text : throw new Refused($"`{name}` is {(mayBeEmpty ? "text" : "text that is not empty")}.");
    }

    private static (double X, double Y) Distance(JsonElement value)
    {
        if (value.ValueKind == JsonValueKind.Array && value.GetArrayLength() == 2
            && value[0].ValueKind == JsonValueKind.Number && value[1].ValueKind == JsonValueKind.Number
            && value[0].TryGetDouble(out var x) && value[1].TryGetDouble(out var y)
            && double.IsFinite(x) && double.IsFinite(y))
        {
            return (x, y);
        }

        throw new Refused("`by` is two numbers, as [x, y].");
    }
}
