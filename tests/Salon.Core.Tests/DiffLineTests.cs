namespace Salon.Core.Tests;

public class DiffLineTests
{
    private static string Hunk(params string[] lines) => "diff --git a/a.md b/a.md\n--- a/a.md\n+++ b/a.md\n@@ -1 +1 @@\n" + string.Join('\n', lines);

    // The marked stretches of each removed and added line, in order.
    private static string[][] Marked(string diff) =>
        [.. DiffLine.Read(diff).Where(l => l.Kind is DiffLineKind.Added or DiffLineKind.Removed).Select(l => l.Parts.Where(p => p.Changed).Select(p => p.Text).ToArray())];

    [Fact]
    public void The_words_that_changed_are_marked_on_both_lines()
    {
        var diff = Hunk("-Batches of a thousand rows are written, then recorded.", "+Batches of five hundred rows are written, then recorded.");

        Assert.Equal([["a thousand"], ["five hundred"]], Marked(diff));
        Assert.All(DiffLine.Read(diff), l => Assert.Equal(l.Text, string.Concat(l.Parts.Select(p => p.Text))));
    }

    [Fact]
    public void Lines_with_little_in_common_are_not_marked()
    {
        Assert.Equal([[], []], Marked(Hunk("-The record is kept beside the export.", "+Ask support for a year of orders.")));
    }

    [Fact]
    public void In_unequal_runs_each_removed_line_is_paired_with_the_added_line_like_it()
    {
        Assert.Equal(
            [[], ["old"], [], ["new"]],
            Marked(Hunk("-Something wholly unrelated goes away.", "-The old importer reads dates.", "+## A heading", "+The new importer reads dates.")));
        Assert.Equal(
            [["one"], ["two"], []],
            Marked(Hunk("-Keep one copy of the file.", "+Keep two copy of the file.", "+Then clear the folder out.")));
    }

    [Fact]
    public void A_note_that_a_line_has_no_end_does_not_part_a_pair()
    {
        Assert.Equal([["1"], ["2"]], Marked(Hunk("-var rows = 1;", "\\ No newline at end of file", "+var rows = 2;")));
    }

    [Fact]
    public void A_file_header_is_not_a_changed_line_though_a_line_of_a_hunk_may_look_like_one()
    {
        var lines = DiffLine.Read(Hunk("--- a comment about the old table", "+++ a comment about the new table") + "\n" + Hunk("-x"));

        Assert.Equal([DiffLineKind.FileStart, DiffLineKind.File, DiffLineKind.File, DiffLineKind.Hunk, DiffLineKind.Removed, DiffLineKind.Added], lines.Take(6).Select(l => l.Kind));
        Assert.All(lines.Where(l => l.Kind == DiffLineKind.File), l => Assert.DoesNotContain(l.Parts, p => p.Changed));
        Assert.Contains(lines[4].Parts, p => p.Changed && p.Text == "old");
    }

    [Fact]
    public void A_line_too_long_or_too_costly_to_compare_is_left_unmarked()
    {
        var tooLong = new string('a', 30_000);
        Assert.Equal([[], []], Marked(Hunk($"-{tooLong} one", $"+{tooLong} two")));

        // Few enough characters to read, and too many pairs of words to compare.
        var words = string.Join(' ', Enumerable.Repeat("w", 800));
        Assert.Equal([[], []], Marked(Hunk($"-a {words} b", $"+c {words} d")));
    }

    [Fact]
    public void Once_a_very_large_diffs_allowance_is_spent_the_rest_is_left_unmarked()
    {
        var filler = string.Join(' ', Enumerable.Repeat("word", 100));
        var pairs = Enumerable.Range(0, 400).SelectMany(n => new[] { $"-first {filler} last", $"+begin {filler} end", " kept" });

        var marked = Marked(Hunk([.. pairs]));

        Assert.NotEmpty(marked[0]);
        Assert.Empty(marked[^1]);
    }
}
