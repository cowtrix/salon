using System.Text.Json;

namespace Salon.Tools.Mcp;

/// <summary>
/// Reads an argument that is a list of strings, or of numbers. A list binds as it is, one name as a string is a list
/// of one, and a list written out as JSON text is the list it writes; anything else is refused with the form that is
/// wanted. Where numbers are wanted, a number is taken as its text.
/// </summary>
internal static class ListArguments
{
    /// <summary>The lists of the given arguments, in order; null, with the refusal to answer, where one is not a list of strings.</summary>
    public static string[][]? ReadAll(out string? refusal, params (JsonElement? Value, string Name)[] given)
    {
        var lists = new string[given.Length][];
        for (var i = 0; i < given.Length; i++)
        {
            var (list, wrong) = Read(given[i].Value, given[i].Name, numbers: false);
            if (list is null)
            {
                refusal = wrong;
                return null;
            }

            lists[i] = list;
        }

        refusal = null;
        return lists;
    }

    /// <summary>The list of an argument that is a list of numbers; null, with the refusal to answer, where it is not one.</summary>
    public static string[]? ReadNumbers(out string? refusal, JsonElement? given, string name)
    {
        var (list, wrong) = Read(given, name, numbers: true);
        refusal = wrong;
        return list;
    }

    private static (string[]? List, string? Refusal) Read(JsonElement? given, string name, bool numbers)
    {
        switch (given)
        {
            case null or { ValueKind: JsonValueKind.Null or JsonValueKind.Undefined }:
                return ([], null);
            case { ValueKind: JsonValueKind.Number } number when numbers:
                return ([number.GetRawText()], null);
            case { ValueKind: JsonValueKind.Array } array:
                return Items(array, name, "a list", numbers);
            case { ValueKind: JsonValueKind.String } text:
                var written = text.GetString()!.Trim();
                if (written.Length == 0)
                {
                    return ([], null);
                }

                if (!written.StartsWith('['))
                {
                    return ([written], null);
                }

                try
                {
                    using var parsed = JsonDocument.Parse(written);
                    return Items(parsed.RootElement, name, "a list written as text", numbers);
                }
                catch (JsonException)
                {
                    return Refuse(name, "text that starts like a list but is not one", numbers);
                }
            case { } other:
                return Refuse(name, other.ValueKind switch
                {
                    JsonValueKind.Number => "a number",
                    JsonValueKind.Object => "an object",
                    _ => "a " + other.ValueKind.ToString().ToLowerInvariant(),
                }, numbers);
        }
    }

    private static (string[]? List, string? Refusal) Items(JsonElement array, string name, string what, bool numbers)
    {
        var items = new List<string>();
        foreach (var item in array.EnumerateArray())
        {
            if (item.ValueKind == JsonValueKind.Number && numbers)
            {
                items.Add(item.GetRawText());
            }
            else if (item.ValueKind == JsonValueKind.String)
            {
                items.Add(item.GetString()!);
            }
            else
            {
                return Refuse(name, $"{what} with {item.ValueKind switch { JsonValueKind.Number => "a number", JsonValueKind.Object => "an object", JsonValueKind.Array => "a list", _ => "something that is not a string" }} in it", numbers);
            }
        }

        return ([.. items], null);
    }

    private static (string[]? List, string? Refusal) Refuse(string name, string got, bool numbers) =>
        (null, numbers
            ? $"The argument {name} is {got}. It is a list of numbers, such as [1, 2]; one number may be given on its own."
            : $"The argument {name} is {got}. It is a list of strings, such as [\"a\", \"b\"]; one name may be given as a string.");
}
