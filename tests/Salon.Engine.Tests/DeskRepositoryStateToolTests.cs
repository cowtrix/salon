using Salon.Core;
using Salon.Engine;
using Salon.Providers;
using Salon.SourceControl;

namespace Salon.Engine.Tests;

/// <summary>A source control that opens once, as the room does when it is made, and fails to open after that.</summary>
internal sealed class FailingAfterOpen(ISourceControl inner) : ISourceControl
{
    public bool Fail { get; set; }

    public IRepository Open(string folder, Signature author) =>
        Fail ? throw new SourceControlException("the repository is unreadable") : inner.Open(folder, author);

    public bool BelongsToRepository(string folder) => inner.BelongsToRepository(folder);

    public IReadOnlyList<string> RepositoryVariables => inner.RepositoryVariables;
}

public class DeskRepositoryStateToolTests
{
    private static string Short(string id) => id.Length > 12 ? id[..12] : id;

    [Fact]
    public async Task A_clean_folder_is_told_with_its_branch_and_last_commit()
    {
        using var desk = new NoteDesk();

        var result = await desk.Result(Desk.RepositoryState);

        Assert.False(result.Refused);
        Assert.Contains($"Branch checked out: {desk.Repo.CheckedOutBranch()}.", result.Text, StringComparison.Ordinal);
        Assert.Contains($"Last commit: {Short(desk.Repo.Head())} ", result.Text, StringComparison.Ordinal);
        Assert.Contains("no uncommitted changes", result.Text, StringComparison.Ordinal);
        Assert.DoesNotContain("middle of", result.Text, StringComparison.Ordinal);
    }

    [Fact]
    public async Task When_the_last_commit_was_made_is_told_with_its_offset()
    {
        using var desk = new NoteDesk();
        desk.Repo.Clock = new IndiaTime();
        desk.Repo.Write("src/new.txt", "x");
        desk.Repo.Commit("Add a file");

        var result = await desk.Result(Desk.RepositoryState);

        Assert.Contains("2024-03-05 06:07:08 +05:30", result.Text, StringComparison.Ordinal);
    }

    /// <summary>A clock stopped at 06:07:08 on 5 March 2024, five and a half hours ahead of UTC.</summary>
    private sealed class IndiaTime : TimeProvider
    {
        public override TimeZoneInfo LocalTimeZone { get; } = TimeZoneInfo.CreateCustomTimeZone("ahead", new TimeSpan(5, 30, 0), null, null);

        public override DateTimeOffset GetUtcNow() => new(2024, 3, 5, 0, 37, 8, TimeSpan.Zero);
    }

    [Fact]
    public async Task Uncommitted_files_are_listed()
    {
        using var desk = new NoteDesk();
        desk.Repo.Write("src/new.txt", "x");
        desk.Repo.Write("README.md", "changed\n");

        var result = await desk.Result(Desk.RepositoryState);

        Assert.Contains("- README.md", result.Text, StringComparison.Ordinal);
        Assert.Contains("- src/new.txt", result.Text, StringComparison.Ordinal);
        Assert.DoesNotContain("no uncommitted changes", result.Text, StringComparison.Ordinal);
    }

    [Fact]
    public async Task More_files_than_the_limit_are_counted_for_the_rest()
    {
        using var desk = new NoteDesk();
        for (var i = 0; i < Desk.PathsLimit + 7; i++)
        {
            desk.Repo.Write($"src/f{i:000}.txt", "x");
        }

        var result = await desk.Result(Desk.RepositoryState);

        Assert.Equal(Desk.PathsLimit, result.Text.Split('\n').Count(l => l.StartsWith("- src/f", StringComparison.Ordinal)));
        Assert.Contains("and 7 more", result.Text, StringComparison.Ordinal);
    }

    [Fact]
    public async Task A_detached_head_and_a_merge_under_way_are_told()
    {
        using var desk = new NoteDesk();
        desk.Repo.DetachHead();
        desk.Repo.MarkUnderWay("a merge");

        var result = await desk.Result(Desk.RepositoryState);

        Assert.Contains("HEAD is detached", result.Text, StringComparison.Ordinal);
        Assert.Contains("in the middle of: a merge.", result.Text, StringComparison.Ordinal);
    }

    [Fact]
    public async Task A_source_control_failure_is_a_refusal_that_says_what_failed()
    {
        using var repo = new SimulatedTestRepo();
        var source = new FailingAfterOpen(repo.Source);
        var data = Path.Combine(Path.GetTempPath(), "salon-tests", "state-" + Guid.NewGuid().ToString("N")[..12]);
        try
        {
            var room = TestEngine.DeskRoom(data, "atlas", repo.Root, ["direct"], "model-a", sourceControl: source);
            source.Fail = true;

            var result = await room.Tools(TestEngine.Conversations()).CallAsync(Desk.RepositoryState, [], CancellationToken.None);

            Assert.True(result.Refused);
            Assert.Contains("the repository is unreadable", result.Text, StringComparison.Ordinal);
        }
        finally
        {
            if (Directory.Exists(data))
            {
                Directory.Delete(data, recursive: true);
            }
        }
    }

    [Fact]
    public async Task A_steps_tools_refuse_it()
    {
        using var repo = new SimulatedTestRepo();
        var step = new Step { Id = "review", Kind = StepKind.Verify };
        var signature = new Signature("test", "test@localhost");
        var source = repo.Source.Open(repo.Root, signature);
        var folder = Directory.CreateTempSubdirectory("salon-desk-state-").FullName;
        await using var tools = new StepTools(
            SimulatedTestRepo.DefaultConfig, step, 1, source.AddWorkingCopy(folder, source.Head()),
            source, TimeSpan.FromMinutes(1), _ => [], e => e, repo.Source, new ShellCommandRunner(repo.Source), TimeProvider.System, resources: null, commands: false);

        var result = await tools.CallAsync(Desk.RepositoryState, [], CancellationToken.None);

        Assert.DoesNotContain(Desk.RepositoryState, tools.Names);
        Assert.True(result.Refused);
        Assert.Contains("There is no tool called 'repository_state'", result.Text, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Arguments_are_refused()
    {
        using var desk = new NoteDesk();

        var result = await desk.Result(Desk.RepositoryState, "main");

        Assert.Equal("Refused: That is not how this tool is called.", result.Text);
    }

    [Fact]
    public async Task The_call_is_recorded_as_a_tool_call_of_the_turn_and_changes_nothing()
    {
        using var desk = new NoteDesk();
        desk.Repo.Write("src/new.txt", "x");
        var before = desk.Repo.Head();

        await desk.Result(Desk.RepositoryState);

        var call = Assert.Single(desk.Log.OfType<TurnToolCall>());
        Assert.Equal(Desk.RepositoryState, call.Name);
        Assert.Equal("", call.Input);
        Assert.Equal(before, desk.Repo.Head());
        Assert.True(File.Exists(Path.Combine(desk.Repo.Root, "src", "new.txt")));
    }
}
