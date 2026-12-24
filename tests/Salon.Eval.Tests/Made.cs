namespace Salon.Eval.Tests;

/// <summary>A temporary folder, standing for a repository or for the folder of the cases.</summary>
internal sealed class TempFolder : IDisposable
{
    public string Path { get; } = Directory.CreateTempSubdirectory("salon-eval-").FullName;

    public string Write(string relative, string text)
    {
        var path = System.IO.Path.Combine(Path, relative);
        Directory.CreateDirectory(System.IO.Path.GetDirectoryName(path)!);
        File.WriteAllText(path, text);
        return path;
    }

    public void Dispose() => Directory.Delete(Path, recursive: true);
}

internal static class Made
{
    public static EvalSource Source(string text = "text", string caseMark = "case", string model = "model", string commit = "abc", string? effort = null) => new()
    {
        Effort = effort,
        Commit = commit,
        Changed = false,
        TextMark = text,
        CaseMark = caseMark,
        Model = model,
        Provider = "fake",
    };

    public static EvalResult Result(string name, int repeat, EvalOutcome outcome, EvalSource? source = null) => new()
    {
        Case = name,
        Repeat = repeat,
        Outcome = outcome,
        Tokens = 10,
        Limit = 100,
        Source = source ?? Source(),
        At = new DateTimeOffset(2026, 12, 5, 12, 0, 0, TimeSpan.Zero),
    };

    /// <summary>One result for each letter, repeats from 1: p passed, o over budget, f failed, b blocked.</summary>
    public static IEnumerable<EvalResult> Case(string name, string outcomes, EvalSource? source = null) =>
        outcomes.Select((letter, i) => Result(name, i + 1, letter switch
        {
            'p' => EvalOutcome.Pass,
            'o' => EvalOutcome.OverBudget,
            'f' => EvalOutcome.Fail,
            'b' => EvalOutcome.Blocked,
            _ => throw new ArgumentException(letter.ToString()),
        }, source));
}
