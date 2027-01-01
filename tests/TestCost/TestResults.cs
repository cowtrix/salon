using System.Globalization;
using System.Text;
using System.Xml.Linq;

namespace TestCost;

/// <summary>What the TRX files of the runs with one test collection at a time hold, one file for each checkout.</summary>
internal static class TestResults
{
    private static readonly XNamespace Trx = "http://microsoft.com/schemas/VisualStudio/TeamTest/2010";

    private sealed record Result(string Class, string Name, string Outcome, TimeSpan Duration);

    private sealed record Run(List<Result> Results, TimeSpan Elapsed);

    public static string Summary(IReadOnlyList<string> files)
    {
        var runs = files.Select(Read).ToList();
        var text = new StringBuilder();
        for (var i = 0; i < runs.Count; i++)
        {
            Classes(text, runs.Count > 1 ? $", checkout {i + 1}" : "", runs[i]);
        }

        if (runs.Count == 2)
        {
            Differences(text, runs[0], runs[1]);
        }

        return text.ToString();
    }

    private static Run Read(string file)
    {
        var trx = XDocument.Load(file).Root!;
        var classes = trx.Descendants(Trx + "UnitTest").ToDictionary(
            test => (string)test.Attribute("id")!,
            test => (string)test.Element(Trx + "TestMethod")!.Attribute("className")!);
        var results = trx.Descendants(Trx + "UnitTestResult").Select(result => new Result(
            classes[(string)result.Attribute("testId")!],
            ((string)result.Attribute("testName")!).ReplaceLineEndings(" "),
            (string)result.Attribute("outcome")!,
            (string?)result.Attribute("duration") is { } duration ? TimeSpan.Parse(duration, CultureInfo.InvariantCulture) : TimeSpan.Zero)).ToList();
        var times = trx.Element(Trx + "Times")!;
        return new Run(results, (DateTimeOffset)times.Attribute("finish")! - (DateTimeOffset)times.Attribute("start")!);
    }

    private static void Classes(StringBuilder text, string which, Run run)
    {
        var summed = run.Results.Sum(result => result.Duration.TotalSeconds);
        var classes = run.Results.GroupBy(result => result.Class)
            .Select(group => (Name: Short(group.Key), Tests: group.Count(), Seconds: group.Sum(result => result.Duration.TotalSeconds)))
            .OrderByDescending(one => one.Seconds)
            .ToList();
        var large = classes.Where(one => one.Seconds >= summed * 0.01).ToList();
        var rest = classes.Skip(large.Count).ToList();

        text.Append($"#### Tests and classes{which}\n\n");
        text.Append("One run with one test collection at a time. ");
        text.Append($"Tests: {run.Results.Count}; ");
        text.Append(string.Join(", ", run.Results.GroupBy(result => result.Outcome).OrderBy(group => group.Key).Select(group => $"{group.Key} {group.Count()}")));
        text.Append($".\nSummed test durations {summed:F1} s; elapsed {run.Elapsed.TotalSeconds:F1} s.\n");
        if (summed > run.Elapsed.TotalSeconds)
        {
            text.Append("\n**The class figures are not to be used: the tests' summed durations exceed the elapsed time, so more than one collection ran at a time.**\n");
        }

        text.Append("\nClasses with at least 1% of the summed time (seconds, share, tests):\n\n```\n");
        foreach (var one in large)
        {
            text.Append($"{one.Seconds,8:F1} {Share(one.Seconds, summed),6} {one.Tests,5}  {one.Name}\n");
        }

        var seconds = rest.Sum(one => one.Seconds);
        text.Append($"{seconds,8:F1} {Share(seconds, summed),6} {rest.Sum(one => one.Tests),5}  the other {rest.Count} classes\n```\n\n");
    }

    private static void Differences(StringBuilder text, Run first, Run second)
    {
        var (one, two) = (Outcomes(first), Outcomes(second));
        text.Append("#### Tests that differ between the checkouts\n\n");
        List("Outcome differs (checkout 1, checkout 2)", one.Keys.Where(name => two.TryGetValue(name, out var other) && other != one[name])
            .Select(name => $"{name}: {one[name]}, {two[name]}"));
        List("Only in checkout 1", one.Keys.Where(name => !two.ContainsKey(name)));
        List("Only in checkout 2", two.Keys.Where(name => !one.ContainsKey(name)));

        void List(string title, IEnumerable<string> names)
        {
            var sorted = names.Order(StringComparer.Ordinal).ToList();
            text.Append($"{title}: {(sorted.Count == 0 ? "none" : sorted.Count.ToString(CultureInfo.InvariantCulture))}.\n\n");
            if (sorted.Count > 0)
            {
                text.Append($"```\n{string.Join('\n', sorted)}\n```\n\n");
            }
        }
    }

    // Rows of a theory can share a display name, so a name holds the outcomes of all its rows.
    private static Dictionary<string, string> Outcomes(Run run) => run.Results
        .GroupBy(result => Short(result.Name.StartsWith(result.Class, StringComparison.Ordinal) ? result.Name : $"{result.Class}: {result.Name}"))
        .ToDictionary(group => group.Key, group => string.Join('+', group.Select(result => result.Outcome).Order(StringComparer.Ordinal)));

    private static string Short(string name) =>
        name.StartsWith("Salon.Engine.Tests.", StringComparison.Ordinal) ? name["Salon.Engine.Tests.".Length..] : name;

    private static string Share(double part, double whole) => whole == 0 ? "-" : $"{100 * part / whole:F1}%";
}
