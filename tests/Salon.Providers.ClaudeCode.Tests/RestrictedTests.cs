using Salon.Providers.ClaudeCode;

namespace Salon.Providers.ClaudeCode.Tests;

public class RestrictedTests
{
    // --restricted keeps Claude Code from reading any CLAUDE.md, the repository's or the user's,
    // so a repository's files reach an agent only by contextFiles.
    [Fact]
    public void A_step_and_a_conversation_are_both_started_restricted()
    {
        Assert.Contains("--restricted", ClaudeCommand.Arguments(Requests.Author()));
        Assert.Contains("--restricted", ClaudeCommand.Arguments(Requests.Verify()));
        Assert.Contains("--restricted", ClaudeCommand.TurnArguments(Turns.Turn()));
        Assert.Contains("--restricted", ClaudeCommand.TurnArguments(Turns.Turn(first: false)));
    }
}
