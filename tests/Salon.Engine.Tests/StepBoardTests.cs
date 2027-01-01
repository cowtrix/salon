using Salon.Core;
using Salon.Engine;
using Salon.Providers;
using Salon.Providers.Fake;

namespace Salon.Engine.Tests;

/// <summary>The project board as the steps of a task have it: authors read and post, reviewers never.</summary>
public sealed class StepBoardTests : IDisposable
{
    private static readonly Workflow Docs = Templates.Load("docs");

    private readonly TempFolder _data = new();
    private readonly SimulatedTestRepo _repo = new();
    private readonly string _key;

    public StepBoardTests() => _key = new RepositoryList(_data.Path, _repo.Source).Add(_repo.Root).Key;

    public void Dispose()
    {
        _repo.Dispose();
        _data.Dispose();
    }

    private ProjectBoard Board => new(_data.Path, _key, new BoardConfig(), TimeProvider.System);

    private static FakeToolCall Posts(string text) => new() { Tool = BoardTools.Post, Select = [text, "", "", "", "", ""] };

    private static FakeToolCall Withdraws(long id) => new() { Tool = BoardTools.Withdraw, Select = [$"{id}"] };

    private static FakeAttempt Writing(params FakeToolCall[] calls) => new() { Files = { [$"docs/salon/manual/{Guid.NewGuid():N}.md"] = "x" }, ToolCalls = [.. calls] };

    private async Task<FakeProvider> Run(string task, FakeAttempt[] write, params FakeAttempt[] review)
    {
        var provider = new FakeProvider(new FakeScript { Steps = { ["write"] = [.. write], ["review"] = [.. review] } });
        var driver = _repo.Driver(provider);
        driver.DataFolder = _data.Path;
        await driver.StartAsync(Docs, new TaskOptions { TaskId = task });
        return provider;
    }

    private string[] Refusals(string task, string step) =>
        [.. _repo.Events(task).OfType<ToolCallRefused>().Where(r => r.StepId == step).Select(r => r.Reason)];

    [Fact]
    public async Task A_post_by_one_tasks_author_is_given_to_anothers_and_no_reviewer_has_the_board()
    {
        await Run("one", [Writing(Posts("The parser drops tabs."))], new FakeAttempt());

        var reads = new FakeToolCall { Tool = BoardTools.Read, Select = ["", ""] };
        var provider = await Run("two", [Writing(reads)], new FakeAttempt { ToolCalls = [Posts("From the reviewer."), Withdraws(1)] });

        // A step reads the board and is given nothing by it.
        Assert.Empty(Refusals("two", "write"));
        Assert.Empty(Board.ReadingSince().Receipts.Turns);
        Assert.False(File.Exists(Path.Combine(ProjectBoard.Folder(_data.Path, _key), ProjectBoard.MarksFileName)));

        var author = provider.Requests.Single(r => r.StepId == "write");
        Assert.Contains("by the step write of one", author.Prompt);
        Assert.Contains("> The parser drops tabs.", author.Prompt);
        Assert.All(BoardTools.All, tool => Assert.Contains(tool, author.Tools!.Names));
        var reviewer = provider.Requests.Single(r => r.StepId == "review");
        Assert.DoesNotContain("The parser drops tabs.", reviewer.Prompt);
        Assert.DoesNotContain("## The project board", reviewer.Prompt);
        Assert.All(BoardTools.All, tool => Assert.DoesNotContain(tool, reviewer.Tools!.Names));
        Assert.Equal(2, Refusals("two", "review").Length);
        var post = Assert.Single(Board.Active());
        Assert.Equal(BoardAgent.TaskStep("one", "write"), post.Author);
    }

    [Fact]
    public async Task An_attempt_posts_three_times_and_a_later_one_may_post_again_and_withdraw_the_steps_post()
    {
        var provider = await Run("t",
            [Writing(Posts("one"), Posts("two"), Posts("three"), Posts("four")), Writing(Withdraws(1), Posts("five"))],
            new FakeAttempt { Succeeded = false, Result = "not yet" }, new FakeAttempt());

        Assert.Contains("at most 3 times in an attempt", Assert.Single(Refusals("t", "write")));
        Assert.Equal(["two", "three", "five"], Board.Active().Select(p => p.Text));
        // Its own posts are not posts by others.
        Assert.DoesNotContain("> two", provider.Requests.Last(r => r.StepId == "write").Prompt);
    }

    [Fact]
    public async Task A_board_that_cannot_be_read_stops_no_step_and_the_tool_says_why()
    {
        // A folder where the log belongs can be neither read nor written.
        Directory.CreateDirectory(Path.Combine(ProjectBoard.Folder(_data.Path, _key), ProjectBoard.LogFileName));

        var provider = await Run("t", [Writing(Posts("Lost."), new FakeToolCall { Tool = BoardTools.Read, Select = ["", ""] })], new FakeAttempt());

        Assert.All(_repo.Events("t").OfType<StepFinished>(), f => Assert.True(f.Succeeded));
        Assert.DoesNotContain("by others", provider.Requests.Single(r => r.StepId == "write").Prompt);
        var refusals = Refusals("t", "write");
        Assert.Equal(2, refusals.Length);
        Assert.All(refusals, r => Assert.Contains("could not be", r));
    }
}
