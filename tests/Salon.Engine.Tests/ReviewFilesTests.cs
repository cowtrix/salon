using Salon.Core;
using Salon.Providers;

namespace Salon.Engine.Tests;

public sealed class ReviewFilesTests
{
    [Fact]
    public void A_reader_can_follow_an_anchor_or_a_line_in_the_snapshot()
    {
        using var repo = new SimulatedTestRepo();
        repo.Write("a.md", "aaa\r\n# A\n🍐tail\rend");
        var files = StepFiles.For(ProviderCapabilities.NeedsFileTools, StepKind.Verify, repo.Root, null, null)!;
        repo.Write("a.md", "changed");
        ToolCallResult Read(params string[] args) => files.Read("read_file", ["a.md", .. args], default);

        Assert.Equal("# A\n🍐tail\r", Read("line", "2", "2").Text.Split('\n', 2)[1]);
        var first = Read("after", "# A\n", "1").Text;
        Assert.Contains("offset 11", first);
        Assert.EndsWith("🍐", first);
        Assert.EndsWith("\ntail", Read("offset", "11", "4").Text);
        Assert.True(Read("offset", "10", "1").Refused);
        Assert.True(Read("after", "aa", "5").Refused);
        Assert.Contains("lines 1 and 3", Read("after", "\r", "5").Text);
        Assert.True(Read("after", "missing", "5").Refused);
        Assert.True(Read("line", "5", "1").Refused);
        Assert.True(Read("line", "0", "1").Refused);
        var clash = Read("clash", "part and line do not go together.");
        Assert.True(clash.Refused);
        Assert.Equal("part and line do not go together. Choose part (optionally whole), line with lines, or after or offset with count.", clash.Text);
    }

    [Fact]
    public void A_reader_can_continue_from_a_clipped_line_or_a_large_part()
    {
        using var repo = new SimulatedTestRepo();
        var text = new string('x', 59999) + "🍐end";
        repo.Write("a.md", text);
        var files = StepFiles.For(ProviderCapabilities.NeedsFileTools, StepKind.Verify, repo.Root, null, null)!;
        string Body(params string[] args) => files.Read("read_file", ["a.md", .. args], default).Text.Split('\n', 2)[1];

        Assert.Equal(text, Body("whole", "1") + Body("whole", "2"));
        Assert.Equal(text[..16000], Body("line", "1", "1"));
        Assert.Equal(text[16000..16005], Body("offset", "16000", "5"));
    }

    [Fact]
    public void Search_shares_context_across_terms_and_limits_hits_across_files()
    {
        using var repo = new SimulatedTestRepo();
        repo.Write("a.md", "pear");
        repo.Write("docs/a.cs", "pear");
        repo.Write("docs/b.md", "title\r\nPear\nnotes\rPLUM\ntail\nmore");
        repo.Write("docs/c.md", "pear");
        var files = StepFiles.For(ProviderCapabilities.NeedsFileTools, StepKind.Verify, repo.Root, null, null)!;
        var found = files.Read("search_files", ["pear", "docs/", "1", "1", "2", "true", "*.md", "plum"], default);
        Assert.Equal(["docs/b.md:1- title", "docs/b.md:2: Pear", "docs/b.md:3- notes",
            "docs/b.md:4: PLUM", "docs/b.md:5- tail", "More may match. Narrow the prefix or query."],
            found.Text.Trim().ReplaceLineEndings("\n").Split('\n'));
        Assert.False(files.Read("search_files", ["pear", "", "101", "0", "1", "false", ""], default).Refused);
    }

    [Fact]
    public void A_search_shows_every_line_up_to_60_after_a_hit()
    {
        using var repo = new SimulatedTestRepo();
        repo.Write("a.md", "hit\n" + string.Concat(Enumerable.Range(1, 150).Select(i => $"line {i}\n")));
        var files = StepFiles.For(ProviderCapabilities.NeedsFileTools, StepKind.Verify, repo.Root, null, null)!;
        var found = files.Read("search_files", ["hit", "", "0", "60", "1", "false", ""], default).Text;

        Assert.Contains("a.md:61- line 60", found);
        Assert.DoesNotContain("a.md:62-", found);
    }

    [Fact]
    public void A_search_asking_for_more_than_100_lines_is_answered_cut_to_100_and_says_so()
    {
        using var repo = new SimulatedTestRepo();
        repo.Write("a.md", "hit\n" + string.Concat(Enumerable.Range(1, 150).Select(i => $"line {i}\n")));
        var files = StepFiles.For(ProviderCapabilities.NeedsFileTools, StepKind.Verify, repo.Root, null, null)!;
        var found = files.Read("search_files", ["hit", "", "0", "150", "1", "false", ""], default);

        Assert.False(found.Refused);
        Assert.StartsWith("Nearby lines were cut to 100.", found.Text);
        Assert.Contains("a.md:101- line 100", found.Text);
        Assert.DoesNotContain("a.md:102-", found.Text);
    }

    [Fact]
    public void A_cut_search_that_finds_nothing_still_says_no_matches()
    {
        using var repo = new SimulatedTestRepo();
        repo.Write("a.md", "hit\n");
        var files = StepFiles.For(ProviderCapabilities.NeedsFileTools, StepKind.Verify, repo.Root, null, null)!;

        Assert.Contains("No matches.", files.Read("search_files", ["absent", "", "150", "0", "1", "false", ""], default).Text);
    }

    [Fact]
    public void A_refused_search_names_the_argument_that_is_wrong()
    {
        using var repo = new SimulatedTestRepo();
        repo.Write("a.md", "hit\n");
        var files = StepFiles.For(ProviderCapabilities.NeedsFileTools, StepKind.Verify, repo.Root, null, null)!;
        ToolCallResult Search(string[] args) => files.Read("search_files", ["hit", "", .. args], default);

        Assert.Contains("before", Search(["-1", "0", "1", "false", ""]).Text);
        Assert.Contains("after", Search(["0", "x", "1", "false", ""]).Text);
        Assert.Contains("limit", Search(["0", "0", "0", "false", ""]).Text);
        Assert.Contains("ignoreCase", Search(["0", "0", "1", "maybe", ""]).Text);
        Assert.Contains("include", Search(["0", "0", "1", "false", new string('*', 201)]).Text);
        Assert.Contains("queries", Search(["0", "0", "1", "false", "", .. Enumerable.Repeat("x", 16)]).Text);
    }

    [Fact]
    public void A_search_of_many_hits_with_100_lines_after_each_stays_within_a_part()
    {
        using var repo = new SimulatedTestRepo();
        var block = "hit\n" + string.Concat(Enumerable.Repeat(new string('x', 150) + "\n", 100));
        repo.Write("a.md", string.Concat(Enumerable.Repeat(block, 50)));
        var files = StepFiles.For(ProviderCapabilities.NeedsFileTools, StepKind.Verify, repo.Root, null, null)!;
        var found = files.Read("search_files", ["hit", "", "0", "100", "1000", "false", ""], default).Text;

        Assert.True(found.Length <= 16000);
        Assert.Contains("More may match. Narrow the prefix or query.", found);
    }

    [Fact]
    public void Search_bounds_a_long_answer_without_cutting_a_character()
    {
        using var repo = new SimulatedTestRepo();
        repo.Write("a.md", string.Concat(Enumerable.Repeat("\U0001F350" + new string('x', 99) + "hit\n", 300)));
        var files = StepFiles.For(ProviderCapabilities.NeedsFileTools, StepKind.Verify, repo.Root, null, null)!;
        var found = files.Read("search_files", ["hit", ""], default).Text;
        Assert.Contains("\U0001F350", found);
        Assert.True(found.Length <= 16000);
        Assert.Equal(found, System.Text.Encoding.UTF8.GetString(System.Text.Encoding.UTF8.GetBytes(found)));
    }

    private sealed class Reader : IAgentProvider
    {
        public string Name => "reader";
        public ProviderCapabilities Capabilities => ProviderCapabilities.CallsTools | ProviderCapabilities.NeedsFileTools;

        public async IAsyncEnumerable<AgentEvent> RunStepAsync(StepRequest request,
            [System.Runtime.CompilerServices.EnumeratorCancellation] CancellationToken cancellationToken)
        {
            var read = await request.Tools!.CallAsync("read_file", ["README.md", "1"], cancellationToken);
            yield return new AgentText(read.Refused ? "refused" : read.Text);
            var path = request.Kind == AgentStepKind.Author ? "src/ok.txt" : "src/reviewer.txt";
            var edit = await request.Tools.CallAsync("edit_file", [path, "", "pass"], cancellationToken);
            yield return new AgentText(edit.Refused ? "refused edit" : "wrote");
            var outside = await request.Tools.CallAsync("edit_file", ["README.md", "readme", "changed"], cancellationToken);
            yield return new AgentText(outside.Refused ? "outside refused" : "outside written");
            yield return new AgentFinished("pass", true);
        }
    }

    [Fact]
    public async Task Both_author_and_reviewer_can_read_beyond_the_authors_write_scope()
    {
        using var repo = new SimulatedTestRepo();
        var driver = repo.Driver(new Reader());
        driver.Commands = new SimulatedChecks();
        var run = await driver.StartAsync(Templates.Load("reviewed"), new TaskOptions());
        var messages = repo.Events(run.TaskId).OfType<AgentOutput>().ToList();
        Assert.Contains(messages, m => m.StepId == "implement" && m.Text.Contains("readme", StringComparison.Ordinal));
        Assert.Contains(messages, m => m.StepId == "review" && m.Text.Contains("readme", StringComparison.Ordinal));
        Assert.Contains(messages, m => m.StepId == "implement" && m.Text == "outside refused");
        Assert.Contains(messages, m => m.StepId == "review" && m.Text == "refused edit");
        Assert.Equal(TaskOutcome.AwaitingGate, run.Outcome);
        Assert.Equal("src/ok.txt", Assert.Single(repo.Events(run.TaskId).OfType<FileChanged>()).Path);
    }

    [Fact]
    public void A_protected_path_is_refused_even_when_the_write_scope_would_allow_it()
    {
        using var repo = new SimulatedTestRepo();
        var author = new Step { Id = "implement", Kind = StepKind.Author, WriteScope = ["src/**"] };
        var files = StepFiles.For(ProviderCapabilities.NeedsFileTools, author.Kind, repo.Root, null, null)!;
        var edit = files.Edit(["src/guarded.txt", "", "changed"],
            path => WriteDecision.OutsideScope(author, ["src/guarded.txt"], [path]).Count == 0);
        Assert.True(edit.Refused);
        Assert.False(File.Exists(Path.Combine(repo.Root, "src/guarded.txt")));
    }

    [Fact]
    public void An_author_sees_an_edit_and_cannot_overwrite_a_later_change()
    {
        using var repo = new SimulatedTestRepo();
        repo.Write("src/source.txt", "one\r\ntwo\r\n");
        var files = StepFiles.For(ProviderCapabilities.NeedsFileTools, StepKind.Author, repo.Root, null, null)!;
        Assert.False(files.Edit(["src/source.txt", "one\ntwo", "new\ntext"], _ => true).Refused);
        Assert.Contains("new\r\ntext\r\n", files.Read("read_file", ["src/source.txt", "1"], default).Text);
        repo.Write("src/source.txt", "newer text");
        Assert.True(files.Edit(["src/source.txt", "text", "words"], _ => true).Refused);
        Assert.Equal("newer text", File.ReadAllText(Path.Combine(repo.Root, "src/source.txt")));
    }

    [Theory]
    [InlineData("../outside")]
    [InlineData("src/../other")]
    [InlineData("src/file:stream")]
    [InlineData("/absolute")]
    [InlineData("private/info")]
    public void An_edit_cannot_leave_the_copy_or_write_source_control_metadata(string path)
    {
        using var repo = new SimulatedTestRepo();
        var files = StepFiles.For(ProviderCapabilities.NeedsFileTools, StepKind.Author, repo.Root, null, null, "private")!;
        Assert.True(files.Edit([path, "", "change"], _ => true).Refused);
    }

    [Fact]
    public void A_long_file_can_be_read_in_full_across_a_split_character()
    {
        using var repo = new SimulatedTestRepo();
        var text = string.Concat(Enumerable.Repeat("🍐a", 9000));
        repo.Write("long.txt", text);
        var files = StepFiles.For(ProviderCapabilities.NeedsFileTools, StepKind.Verify, repo.Root, null, null)!;
        string Part(string part)
        {
            var answer = files.Read("read_file", ["long.txt", part], default).Text;
            return System.Text.Encoding.UTF8.GetString(System.Text.Encoding.UTF8.GetBytes(answer)).Split('\n', 2)[1];
        }

        Assert.Equal(text, Part("1") + Part("2"));
        Assert.True(files.Read("read_file", ["long.txt", "3"], default).Refused);
    }

    [Theory]
    [InlineData("src\\source.txt")]
    [InlineData("./src/source.txt")]
    [InlineData(".\\src\\source.txt")]
    public void A_listed_file_is_read_by_another_spelling_of_its_path_and_an_unlisted_one_by_none(string path)
    {
        using var repo = new SimulatedTestRepo();
        repo.Write("src/source.txt", "words");
        var files = StepFiles.For(ProviderCapabilities.NeedsFileTools, StepKind.Verify, repo.Root, null, null)!;
        // Written after the copy was taken, so on disk but not listed.
        repo.Write("src/later.txt", "words");

        Assert.Contains("words", files.Read("read_file", [path, "1"], default).Text);
        Assert.True(files.Read("read_file", [path.Replace("source", "later"), "1"], default).Refused);
    }

    [Fact]
    public void A_link_to_another_directory_cannot_bring_its_files_into_a_review()
    {
        using var repo = new SimulatedTestRepo();
        using var outside = new SimulatedTestRepo();
        outside.Write("private.txt", "hidden text");
        var link = Path.Combine(repo.Root, "linked");
        try
        {
            Directory.CreateSymbolicLink(link, outside.Root);
        }
        catch (Exception e) when (OperatingSystem.IsWindows() && e is IOException or UnauthorizedAccessException)
        {
            // Some Windows accounts cannot make symbolic links.
            return;
        }

        var files = StepFiles.For(ProviderCapabilities.NeedsFileTools, StepKind.Author, repo.Root, null, null)!;
        var edit = files.Edit(["linked/new.txt", "", "contents"], _ => true);
        Directory.Delete(link);
        Assert.True(edit.Refused);
        Assert.True(files.Read("read_file", ["linked/private.txt", "1"], default).Refused);
        Assert.DoesNotContain("hidden text", files.Read("search_files", ["hidden", ""], default).Text);
    }

    [Fact]
    public void A_review_can_search_context_outside_the_change_but_only_its_own_diffs_in_scratch()
    {
        using var repo = new SimulatedTestRepo();
        repo.Write("docs/limits.md", "Limits\nAccept 1..37\n");
        repo.Write("docs/other.md", "Accept 10037");
        using var scratch = new SimulatedTestRepo();
        scratch.Write("change.diff", "first change");
        scratch.Write("since-last-review.diff", "second change");
        scratch.Write("private.txt", "Accept 1..37");
        var diff = Path.Combine(scratch.Root, "change.diff");
        var since = Path.Combine(scratch.Root, "since-last-review.diff");
        var files = StepFiles.For(ProviderCapabilities.NeedsFileTools, StepKind.Verify, repo.Root, diff, since)!;
        repo.Write("docs/limits.md", "later edit");

        Assert.Contains("docs/limits.md", files.Read("list_files", ["docs/"], default).Text);
        Assert.Equal("docs/limits.md:2: Accept 1..37", files.Read("search_files", ["1..37", ""], default).Text.Trim());
        Assert.Contains("Accept 1..37", files.Read("read_file", ["docs/limits.md", "1"], default).Text);
        Assert.Contains("first change", files.Read("read_file", [diff, "1"], default).Text);
        Assert.Contains("second change", files.Read("read_file", [since, "1"], default).Text);
        var other = Path.Combine(scratch.Root, "private.txt");
        Assert.True(files.Read("read_file", [other, "1"], default).Refused);
        Assert.True(files.Read("read_file", [Path.GetRelativePath(repo.Root, other), "1"], default).Refused);
    }
}
