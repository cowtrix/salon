using System.Text;
using System.Text.Json;

namespace Salon.Eval;

/// <summary>
/// The saved results of one run, <c>evals/results/&lt;run&gt;.jsonl</c> in the repository: a result to a line, each
/// written to the disk as it is saved, so that a run that breaks keeps what it had.
/// </summary>
public sealed class RunResults
{
    public const string Folder = "evals/results";

    /// <param name="run">The run's name: letters, digits, <c>-</c>, <c>_</c> and <c>.</c>, not beginning with a dot.</param>
    public RunResults(string repositoryRoot, string run)
    {
        if (run.Length == 0 || run[0] == '.' || !run.All(c => char.IsAsciiLetterOrDigit(c) || c is '-' or '_' or '.'))
        {
            throw new ArgumentException($"'{run}' is not a run's name: letters, digits, '-', '_' and '.', not beginning with a dot.", nameof(run));
        }

        FilePath = Path.Combine(repositoryRoot, Folder, run + ".jsonl");
    }

    public string FilePath { get; }

    public void Save(EvalResult result)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(FilePath)!);
        using var file = new FileStream(FilePath, FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.Read);

        // A line with no end was cut off as it was written. Left there, it would run into this one.
        var end = file.Length;
        while (end > 0)
        {
            file.Position = end - 1;
            if (file.ReadByte() == '\n')
            {
                break;
            }

            end--;
        }

        file.SetLength(end);
        file.Position = end;
        file.Write(Encoding.UTF8.GetBytes(JsonSerializer.Serialize(result, EvalJson.Line) + "\n"));
        file.Flush(flushToDisk: true);
    }

    /// <summary>Every result saved, in the order saved; none for a run that has saved nothing.</summary>
    public IReadOnlyList<EvalResult> Read()
    {
        if (!File.Exists(FilePath))
        {
            return [];
        }

        var text = File.ReadAllText(FilePath);
        return [.. text[..(text.LastIndexOf('\n') + 1)]
            .Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(line => JsonSerializer.Deserialize<EvalResult>(line, EvalJson.Line)!)];
    }
}
