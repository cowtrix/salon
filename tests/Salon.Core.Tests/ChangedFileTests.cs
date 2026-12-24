using Salon.Core;

namespace Salon.Core.Tests;

public class ChangedFileTests
{
    private const string Diff =
        "diff --git a/src/a.cs b/src/a.cs\nindex 1..2 100644\n--- a/src/a.cs\n+++ b/src/a.cs\n@@ -1,2 +1,3 @@\n same\n-old\n+new\n+more\n" +
        "diff --git a/src/new.cs b/src/new.cs\nnew file mode 100644\nindex 0..3\n--- /dev/null\n+++ b/src/new.cs\n@@ -0,0 +1 @@\n+one\n" +
        "diff --git a/src/gone.cs b/src/gone.cs\ndeleted file mode 100644\nindex 4..0\n--- a/src/gone.cs\n+++ /dev/null\n@@ -1,2 +0,0 @@\n-one\n-two\n" +
        "diff --git a/src/was.cs b/src/now.cs\nsimilarity index 100%\nrename from src/was.cs\nrename to src/now.cs\n" +
        "diff --git a/src/a.cs b/src/twin.cs\nsimilarity index 100%\ncopy from src/a.cs\ncopy to src/twin.cs\n";

    [Fact]
    public void Each_file_of_a_diff_is_told_with_how_it_changed_and_its_lines()
    {
        Assert.Equal(
            [
                new ChangedFile("src/a.cs", ChangeKind.Edited, 2, 1),
                new ChangedFile("src/new.cs", ChangeKind.Added, 1, 0),
                new ChangedFile("src/gone.cs", ChangeKind.Deleted, 0, 2),
                new ChangedFile("src/now.cs", ChangeKind.Renamed, 0, 0),
                new ChangedFile("src/twin.cs", ChangeKind.Copied, 0, 0),
            ],
            ChangedFile.Parse(Diff));
    }

    [Fact]
    public void Lines_of_a_hunk_that_look_like_headers_are_counted_as_lines()
    {
        var files = ChangedFile.Parse("diff --git a/a.md b/a.md\n--- a/a.md\n+++ b/a.md\n@@ -1,2 +1,2 @@\n--- a/other\n+++ b/other\n-new file mode\n+deleted file mode\n");

        Assert.Equal([new ChangedFile("a.md", ChangeKind.Edited, 2, 2)], files);
    }

    [Fact]
    public void Windows_line_endings_a_binary_file_and_a_quoted_path_are_read()
    {
        var files = ChangedFile.Parse("diff --git a/x.png b/x.png\r\nnew file mode 100644\r\nBinary files /dev/null and b/x.png differ\r\ndiff --git \"a/with space.txt\" \"b/with space.txt\"\r\n--- \"a/with space.txt\"\t\r\n+++ b/with space.txt\t\r\n@@ -1 +1 @@\r\n-a\r\n+b\r\n");

        Assert.Equal([new ChangedFile("x.png", ChangeKind.Added, 0, 0), new ChangedFile("with space.txt", ChangeKind.Edited, 1, 1)], files);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("+first")]
    public void What_is_not_a_diff_has_no_files(string? text) => Assert.Empty(ChangedFile.Parse(text));
}
