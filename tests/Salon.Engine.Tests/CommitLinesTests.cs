using Salon.SourceControl;

namespace Salon.Engine.Tests;

public sealed class CommitLinesTests
{
    public static TheoryData<string, string> Texts => new()
    {
        { "", "work" },
        { "\n\n  \nThe second line says it.\nAnd a third.", "The second line says it." },
        { "\r\nAfter a bare return\rand more", "After a bare return" },
        { "[SAL-TK-1 implement·1] Again", "Again" },
        { "salon: [x] salon: Again", "Again" },
        { "[all in brackets]", "all in brackets" },
        { "[never closed", "never closed" },
        { "salon:", "work" },
        { "[]", "work" },
        { "a\0tab\there" + (char)0x2028 + "and below", "a tab here" },
        { new string('x', 100), new string('x', 71) + "…" },
        { new string('x', 70) + char.ConvertFromUtf32(0x1F600) + " and more", new string('x', 70) + "…" },
    };

    [Theory]
    [MemberData(nameof(Texts))]
    public void Any_text_makes_a_line_salon_may_commit_with(string text, string line)
    {
        var message = CommitLines.Message(CommitKind.Work, text) with { Attempt = 1 };

        message.Check(CommitBy.Salon);
        Assert.Equal(line, message.Line);
    }

    [Theory]
    [InlineData("")]
    [InlineData("[")]
    public void A_cut_line_keeps_what_follows_it(string start)
    {
        const string Stopped = " (stopped at its time)";

        var message = CommitLines.Message(CommitKind.Work, start + new string('x', 100), Stopped) with { Attempt = 1 };

        message.Check(CommitBy.Salon);
        Assert.Equal(CommitMessage.LineLimit, message.Line.Length);
        Assert.EndsWith("x…" + Stopped, message.Line, StringComparison.Ordinal);
    }
}
