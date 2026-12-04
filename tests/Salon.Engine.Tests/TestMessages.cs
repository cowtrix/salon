using Salon.SourceControl;

namespace Salon.Engine.Tests;

internal static class TestMessages
{
    /// <summary>A message of salon's with that line, which is written as <c>salon: [merge] line</c>.</summary>
    public static CommitMessage Said(string line) => new(CommitKind.Merge, line);
}
