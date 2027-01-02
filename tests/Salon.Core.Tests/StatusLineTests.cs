using System.Reflection;
using System.Text.RegularExpressions;
using Salon.Core;

namespace Salon.Core.Tests;

public partial class StatusLineTests
{
    private const string Pronoun = "no pronoun for a thing";
    private const string NoLink = "an address that the page draws as a link";
    private const string Unfillable = "parameters that the test can fill";
    private const string NoLine = "a public member makes a line";

    [Fact]
    public void Every_status_line_keeps_the_rules()
    {
        var members = typeof(StatusLine).GetMethods(BindingFlags.Public | BindingFlags.Static | BindingFlags.DeclaredOnly);

        Assert.NotEmpty(members);
        Assert.Empty(typeof(StatusLine).GetFields(BindingFlags.Public | BindingFlags.Static));
        Assert.Empty(members.SelectMany(Faults));
    }

    [Theory]
    [InlineData("SAL-PR-210 Approved by the user.", TextRulesTests.TheUser)]
    [InlineData("SAL-PR-210 Held; SAL-TK-1284 ended.", TextRulesTests.Semicolon)]
    [InlineData("SAL-PR-210 Held. Their work ended.", Pronoun)]
    [InlineData("SAL-PR-210 Held.\nStart it anyway.", Pronoun)]
    [InlineData("SAL-PR-210 waits on one two three four five six seven eight nine ten one two three four five six seven eight nine ten one two three four.", TextRulesTests.TooLong)]
    [InlineData("SAL-PR-210 Waits on: SAL-PR-210/SAL-TK-1284", NoLink)]
    public void A_line_that_breaks_a_rule_is_found(string line, string fault) =>
        Assert.Equal(fault, Assert.Single(Faults(line, ["SAL-PR-210", "SAL-TK-1284"]).Distinct()).Rule);

    [Theory]
    [InlineData(nameof(Bad.When_set), TextRulesTests.TheUser)]
    [InlineData(nameof(Bad.When_missing), TextRulesTests.TheUser)]
    [InlineData(nameof(Bad.Of_a_time), Unfillable)]
    public void A_method_that_breaks_a_rule_is_found(string method, string fault) =>
        Assert.Equal(fault, Assert.Single(Faults(typeof(Bad).GetMethod(method)!)).Rule);

    private static class Bad
    {
        public static string When_set(bool flag) => flag ? "Ask the user." : "Ask the person.";

        public static string When_missing(string? why) => why is null ? "Ask the user." : "Ask the person.";

        public static string Of_a_time(DateTime at) => $"Held at {at}.";
    }

    /// <summary>What is wrong with the lines a method makes, over every way of filling its parameters.</summary>
    private static IEnumerable<(string Rule, string Line)> Faults(MethodInfo method)
    {
        List<List<(object? Value, string[] Addresses)>> calls = [[]];
        var next = 101;
        foreach (var parameter in method.GetParameters())
        {
            if (Values(parameter, ref next) is not { } values)
            {
                return [(Unfillable, $"{method.Name}({parameter.ParameterType.Name})")];
            }

            calls = [.. calls.SelectMany(call => values.Select(value => (List<(object?, string[])>)[.. call, value]))];
        }

        return calls.SelectMany(call => method.Invoke(null, [.. call.Select(one => one.Value)]) switch
        {
            StatusLine line => Faults(line.Text, [.. call.SelectMany(one => one.Addresses)]),
            string line => Faults(line, [.. call.SelectMany(one => one.Addresses)]),
            _ => [(NoLine, method.Name)],
        }).ToList();
    }

    /// <summary>The values to call with; null where the test knows none of the parameter's type.</summary>
    private static List<(object? Value, string[] Addresses)>? Values(ParameterInfo parameter, ref int next)
    {
        var type = Nullable.GetUnderlyingType(parameter.ParameterType) ?? parameter.ParameterType;
        List<(object?, string[])> values;
        if (type == typeof(string))
        {
            var address = $"SAL-TK-{next++}";
            values = [($"at {address} now", [address])];
        }
        else if (type.IsAssignableFrom(typeof(string[])) && type != typeof(object))
        {
            string[] addresses = [$"SAL-TK-{next++}", $"SAL-TK-{next++}"];
            values = [(addresses, addresses), (Array.Empty<string>(), [])];
        }
        else if (type == typeof(bool))
        {
            values = [(false, []), (true, [])];
        }
        else if (type == typeof(int) || type == typeof(long))
        {
            values = [(Convert.ChangeType(7, type), [])];
        }
        else if (type.IsEnum)
        {
            values = [.. Enum.GetValues(type).Cast<object>().Select(value => ((object?)value, Array.Empty<string>()))];
        }
        else
        {
            return null;
        }

        if (parameter.HasDefaultValue)
        {
            values.Add((parameter.DefaultValue, []));
        }
        else if (new NullabilityInfoContext().Create(parameter).WriteState == NullabilityState.Nullable)
        {
            values.Add((null, []));
        }

        return values;
    }

    /// <summary>
    /// What is wrong with one line. Each line of a message is read by itself, as a labelled fact has no full stop.
    /// </summary>
    /// <param name="given">The addresses the line was made with; those it holds are to be links.</param>
    private static IEnumerable<(string Rule, string Line)> Faults(string text, IReadOnlyList<string> given)
    {
        var links = Addresses.In(text, "SAL").Select(found => (found.Start, found.Address)).ToHashSet();
        bool Unlinked(string address) => Regex.Matches(text, Regex.Escape(address)).Any(at => !links.Contains((at.Index, address)));
        return
        [
            .. text.Split('\n').SelectMany(line => TextRulesTests.Broken(line)),
            .. text.Split('\n').Where(line => Pronouns().IsMatch(line)).Select(line => (Pronoun, line)),
            .. given.Where(Unlinked).Select(_ => (NoLink, text)),
        ];
    }

    [GeneratedRegex(@"\b(it|its|itself|this|that|these|those|they|them|their|something|anything|everything|nothing|whatever)\b", RegexOptions.IgnoreCase)]
    private static partial Regex Pronouns();
}
