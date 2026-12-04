using System.Text;
using Salon.Core;

namespace Salon.Engine;

/// <summary>A friction item in words.</summary>
public static class FrictionText
{
    /// <summary>The most of a repeated call, or of why a call broke off, that a line of friction quotes.</summary>
    private const int CallQuoted = 300;

    /// <summary>The failed tests of a check that passed unchanged, where the configuration names a reader that can tell them; none for any other item.</summary>
    public static IReadOnlyList<string> FailedTests(FrictionItem item, SalonConfig? config) =>
        item.Check is { } check && ReportText.Of(config, check, item.Output) is { } report
            ? [.. report.FailedTests.Select(test => OneLine(test.Name))]
            : [];

    /// <summary>An item as one line: its kind, its step and attempt where it has them, what happened, and its free text as a quotation.</summary>
    /// <param name="weights">Whose weights the tokens are counted with. Null leaves them unsaid.</param>
    /// <param name="config">Names the reader of each check's output. Null names no failed test.</param>
    /// <param name="testName">How a failed test's name is written. Null writes it as it is.</param>
    public static string Line(FrictionItem item, SalonConfig? weights, SalonConfig? config, Func<string, string>? testName = null)
    {
        var line = new StringBuilder($"{Friction.Name(item.Kind)}: ");
        if (item.StepId is { } step)
        {
            line.Append(step).Append(item.Attempt is { } attempt ? $" attempt {attempt}: " : ": ");
        }

        line.Append(OneLine(item.What));
        if (FailedTests(item, config) is { Count: > 0 } tests)
        {
            line.Append("; failed tests: ").AppendJoin(", ", tests.Take(ReportText.FailedTestsShown).Select(name => $"`{testName?.Invoke(name) ?? name}`"));
            if (tests.Count > ReportText.FailedTestsShown)
            {
                line.Append($" and {tests.Count - ReportText.FailedTestsShown} more");
            }
        }

        if (item.TokensByModel is { } byModel && weights is not null)
        {
            line.Append($"; {Spending.Weighted(byModel, weights)} weighted tokens");
        }

        if (item.Quote is { } quote)
        {
            var text = OneLine(quote);
            if (item.Kind is FrictionKind.Repeated or FrictionKind.BrokeOff && text.Length > CallQuoted)
            {
                text = $"{text[..CallQuoted]}…";
            }

            line.Append($": \"{text}\"");
        }

        return line.ToString();
    }

    private static string OneLine(string text) => text.ReplaceLineEndings(" ").Trim();
}
