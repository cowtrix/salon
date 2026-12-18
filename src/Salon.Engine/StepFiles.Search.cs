using System.IO.Enumeration;
using System.Text;
using Salon.Providers;

namespace Salon.Engine;

public sealed partial class StepFiles
{
    private sealed record Filter(string[] Terms, int Before, int After, int Limit, StringComparison Comparison, string Include)
    {
        public (int At, int Length) Find(ReadOnlySpan<char> line)
        {
            var best = (-1, 0);
            foreach (var term in Terms)
            {
                var at = line.IndexOf(term, Comparison);
                if (at >= 0 && (best.Item1 < 0 || at < best.Item1))
                {
                    best = (at, term.Length);
                }
            }
            return best;
        }
    }

    private ToolCallResult Search(IReadOnlyList<string> given, CancellationToken token)
    {
        var before = 0;
        var after = 0;
        var limit = int.MaxValue;
        var ignoreCase = false;
        if (given.Count != 2 && (given.Count is < 7 or > 22 ||
            !Number(given[2], out before) || before > 20 || !Number(given[3], out after) || after > 20 ||
            !Number(given[4], out limit) || limit == 0 || !bool.TryParse(given[5], out ignoreCase) || given[6].Length > 200))
        {
            return CannotRead("Give up to 16 terms, before and after from 0 to 20, a positive limit and up to 200 characters for include.");
        }

        string[] terms = [given[0], .. given.Skip(7)];
        if (terms.Any(term => term is not { Length: > 0 and <= 500 }))
        {
            return CannotRead("Give each query as 1 to 500 characters.");
        }
        var comparison = ignoreCase ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal;
        return Matches(given[1], new(terms, before, after, limit, comparison, given.Count == 2 ? "" : given[6]), token);
    }

    private ToolCallResult Matches(string prefix, Filter? filter, CancellationToken token)
    {
        var answer = new StringBuilder();
        if (_partial)
        {
            answer.AppendLine("Some files were too large or could not be read.");
        }

        const string more = "More may match. Narrow the prefix or query.";
        var remaining = filter?.Limit ?? int.MaxValue;
        var pending = new Queue<(int Number, int Start, int End)>();
        foreach (var (path, text) in _texts)
        {
            token.ThrowIfCancellationRequested();
            if (!path.StartsWith(prefix, StringComparison.Ordinal))
            {
                continue;
            }
            if (filter is null)
            {
                answer.AppendLine(path);
                if (answer.Length >= Part)
                {
                    answer.AppendLine(more);
                    break;
                }
                continue;
            }
            if (filter.Include.Length > 0 && !FileSystemName.MatchesSimpleExpression(filter.Include, Path.GetFileName(path), ignoreCase: false))
            {
                continue;
            }

            pending.Clear();
            var number = 0;
            var through = 0;
            for (int start = 0, end; start < text.Length; start = end)
            {
                token.ThrowIfCancellationRequested();
                end = NextLine(text, start);
                number++;
                var line = text.AsSpan(start, end - start).TrimEnd("\r\n");
                var (at, length) = filter.Find(line);
                if (at >= 0 && remaining > 0)
                {
                    remaining--;
                    through = number + filter.After;
                    while (pending.TryDequeue(out var prior))
                    {
                        if (!Append(prior.Number, prior.Start, prior.End, false))
                        {
                            return new(answer.ToString(), 0);
                        }
                    }
                    if (!Append(number, start + Math.Max(0, at - 100), start + Math.Min(line.Length, at + length + 100), true))
                    {
                        return new(answer.ToString(), 0);
                    }
                }
                else if (number <= through)
                {
                    if (!Append(number, start, start + line.Length, false))
                    {
                        return new(answer.ToString(), 0);
                    }
                }
                else if (filter.Before > 0)
                {
                    pending.Enqueue((number, start, start + line.Length));
                    if (pending.Count > filter.Before)
                    {
                        pending.Dequeue();
                    }
                }
                if (remaining == 0 && number >= through)
                {
                    break;
                }
            }
            if (remaining == 0)
            {
                answer.AppendLine(more);
                break;
            }

            bool Append(int index, int from, int to, bool hit)
            {
                var first = Boundary(text, from);
                var last = Boundary(text, hit ? to : Math.Min(to, from + 200));
                var row = $"{path}:{index}{(hit ? ": " : "- ")}{text[first..last]}";
                if (answer.Length + row.Length + more.Length + 2 * Environment.NewLine.Length > Part)
                {
                    answer.AppendLine(more);
                    return false;
                }
                answer.AppendLine(row);
                return true;
            }
        }

        return new(answer.Length == 0 ? "No matches." : answer.ToString(), 0);
    }
}
