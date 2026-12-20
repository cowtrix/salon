using Bunit;
using Salon.Core;
using Salon.UI.World;

namespace Salon.UI.Tests;

public sealed class EvidenceBodyTests : BunitContext
{
    private const string Commit = "abcdef0123456789";

    private static StartEvidence Read(params CommitMatch[] runs)
    {
        var start = new EvidenceStart(
            2,
            Commit,
            End: null,
            ProviderLimit: false,
            [.. runs.Select(m => new EvidenceRun("check", 1, 5, Commit, m, null, [], []))],
            [.. runs.Select(m => new EvidenceReview("review", 1, 8, Commit, m, false, 9, [new Finding(FindingKind.ToFix, "<i>Broken</i>", "")], null))],
            new EvidenceClaims(4, "<b>It all works.</b>", null, null),
            [],
            ["The log disagrees with itself."]);
        var evidence = new AttemptEvidence
        {
            Task = "TST-TK-1",
            TaskId = "t",
            Log = "log",
            Step = "implement",
            Kind = StepKind.Author,
            Attempt = 1,
            Attempts = 1,
            Latest = false,
            Starts = [start],
            Gate = [],
            Doubts = [],
        };
        return new(evidence, start);
    }

    [Fact]
    public void A_check_or_review_of_another_commit_is_marked_and_verdicts_claims_and_doubts_are_told_apart()
    {
        var shown = Render<EvidenceBody>(p => p.Add(x => x.Read, Read(CommitMatch.Differs)));

        Assert.Equal(2, shown.FindAll("b").Count(b => b.TextContent == "Differs from the attempt's commit."));
        Assert.Contains(shown.FindAll("b"), b => b.TextContent == "Failed");
        Assert.Contains("Another agent's judgement.", shown.Markup);
        Assert.Contains("What the author says. Salon has not checked it.", shown.Find(".evidence").TextContent);
        Assert.Contains("The log disagrees with itself.", shown.Find(".evidence li").TextContent);
    }

    [Fact]
    public void Markup_in_an_agents_words_is_drawn_as_plain_text()
    {
        var shown = Render<EvidenceBody>(p => p.Add(x => x.Read, Read(CommitMatch.Same)));

        Assert.Empty(shown.FindAll("blockquote b, blockquote i"));
        Assert.Contains(shown.FindAll("blockquote.agent-words"), q => q.TextContent == "<b>It all works.</b>");
        Assert.Contains(shown.FindAll("blockquote.agent-words"), q => q.TextContent == "<i>Broken</i>");
    }
}
