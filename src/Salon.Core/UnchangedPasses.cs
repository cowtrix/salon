namespace Salon.Core;

/// <summary>One test that failed a check and passed with nothing changed.</summary>
/// <param name="Repository">Which repository, as whoever holds the entry names repositories.</param>
/// <param name="TaskId">The task whose check it was, its own or that of its merge; null for any other.</param>
public sealed record UnchangedPass(string Repository, string Check, string Test, string Commit, DateTimeOffset At, string? TaskId = null);

/// <summary>The passes of one test of one check of one repository.</summary>
/// <param name="Commit">The commit of the last.</param>
public sealed record UnchangedTest(string Repository, string Check, string Test, int Count, DateTimeOffset Last, string Commit);

public static class UnchangedPasses
{
    /// <summary>Each test once, those that passed so most often first, then the latest.</summary>
    public static IReadOnlyList<UnchangedTest> ByTest(IEnumerable<UnchangedPass> passes) =>
        [.. passes
            .GroupBy(pass => (pass.Repository, pass.Check, pass.Test))
            .Select(group =>
            {
                var last = group.MaxBy(pass => pass.At)!;
                return new UnchangedTest(group.Key.Repository, group.Key.Check, group.Key.Test, group.Count(), last.At, last.Commit);
            })
            .OrderByDescending(test => test.Count)
            .ThenByDescending(test => test.Last)
            .ThenBy(test => test.Repository, StringComparer.Ordinal)
            .ThenBy(test => test.Check, StringComparer.Ordinal)
            .ThenBy(test => test.Test, StringComparer.Ordinal)];
}
