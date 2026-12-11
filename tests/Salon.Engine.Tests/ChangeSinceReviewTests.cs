using Salon.Core;
using Salon.Engine;
using Salon.Providers;
using Salon.Providers.Fake;
using static Salon.Engine.Tests.SimulatedTestRepo;

namespace Salon.Engine.Tests;

public class ChangeSinceReviewTests
{
    private static readonly Workflow Reviewed = Templates.Load("reviewed");

    private static readonly FakeAttempt Refused = new() { Succeeded = false, Result = "- not yet" };

    /// <summary>What one review was given: its prompt, where its second file would be, and that file's text if it was there.</summary>
    private sealed record Review(string Prompt, string Path, string? Since);

    /// <summary>Reads each review's files while its step still runs.</summary>
    private sealed class Spy(FakeScript script, List<Review> reviews) : IAgentProvider
    {
        private readonly FakeProvider _inner = new(script);

        public string Name => "spy";

        public ProviderCapabilities Capabilities => ProviderCapabilities.None;

        public IAsyncEnumerable<AgentEvent> RunStepAsync(StepRequest request, CancellationToken cancellationToken)
        {
            if (request.StepId == "review")
            {
                var path = System.IO.Path.Combine(request.ScratchDirectory, PromptBuilder.SinceFileName);
                reviews.Add(new Review(request.Prompt, path, File.Exists(path) ? File.ReadAllText(path) : null));
            }

            return _inner.RunStepAsync(request, cancellationToken);
        }
    }

    private static FakeAttempt Adds(string name) => new() { Files = { ["src/ok.txt"] = $"pass {name}", [$"src/{name}.txt"] = name } };

    private static Driver Watched(SimulatedTestRepo repo, FakeScript script, List<Review> reviews)
    {
        var driver = repo.Driver(new Spy(script, reviews));
        driver.Commands = new SimulatedChecks();
        return driver;
    }

    private static FakeScript Reviewing(FakeScript script, params FakeAttempt[] reviews)
    {
        script.Steps["review"] = [.. reviews];
        return script;
    }

    private static async Task<List<Review>> Run(SimulatedTestRepo repo, FakeScript script)
    {
        var reviews = new List<Review>();
        await Watched(repo, script, reviews).StartAsync(Reviewed, new TaskOptions { TaskId = "r" });
        return reviews;
    }

    [Fact]
    public async Task A_second_review_is_given_the_change_since_the_first_one_alone()
    {
        using var repo = new SimulatedTestRepo();

        var reviews = await Run(repo, Reviewing(Script(Adds("first"), Adds("second")), Refused, new FakeAttempt()));

        Assert.Equal(2, reviews.Count);
        Assert.Null(reviews[0].Since);
        Assert.DoesNotContain(PromptBuilder.SinceFileName, reviews[0].Prompt, StringComparison.Ordinal);
        Assert.DoesNotContain(Texts.Template("later-review"), reviews[0].Prompt, StringComparison.Ordinal);

        Assert.Contains($"`{reviews[1].Path}`", reviews[1].Prompt, StringComparison.Ordinal);
        Assert.Contains(Texts.Template("later-review"), reviews[1].Prompt, StringComparison.Ordinal);
        Assert.DoesNotContain("merged in", reviews[1].Prompt, StringComparison.Ordinal);
        Assert.DoesNotContain("Nothing changed", reviews[1].Prompt, StringComparison.Ordinal);
        Assert.Contains("src/second.txt", reviews[1].Since, StringComparison.Ordinal);
        Assert.DoesNotContain("src/first.txt", reviews[1].Since, StringComparison.Ordinal);
    }

    [Fact]
    public async Task The_change_is_counted_from_the_last_attempt_that_gave_a_review()
    {
        using var repo = new SimulatedTestRepo();
        var silent = new FakeAttempt { NoAnswer = true, Succeeded = false };

        var reviews = await Run(repo, Reviewing(Script(Adds("first"), Adds("second"), Adds("third")), Refused, silent, new FakeAttempt()));

        Assert.Equal(3, reviews.Count);
        Assert.Contains("src/second.txt", reviews[2].Since, StringComparison.Ordinal);
        Assert.Contains("src/third.txt", reviews[2].Since, StringComparison.Ordinal);
        Assert.DoesNotContain("src/first.txt", reviews[2].Since, StringComparison.Ordinal);
    }

    [Fact]
    public async Task A_reviewer_is_told_where_nothing_changed_since_the_last_review()
    {
        using var repo = new SimulatedTestRepo();

        var reviews = await Run(repo, Reviewing(Script(Passing, new FakeAttempt()), Refused, new FakeAttempt()));

        Assert.Equal("", reviews[1].Since);
        Assert.Contains($"`{reviews[1].Path}`", reviews[1].Prompt, StringComparison.Ordinal);
        Assert.Contains("Nothing changed", reviews[1].Prompt, StringComparison.Ordinal);
    }

    [Fact]
    public async Task A_reviewer_is_told_where_the_file_also_holds_what_a_task_was_brought_up_to_date_with()
    {
        using var repo = new SimulatedTestRepo();
        repo.ConfigureUserName("test");
        await Run(repo, Reviewing(Script(Passing), Refused));
        repo.Write("src/since.txt", "since\n");
        repo.Commit("Since the task started");
        var reviews = new List<Review>();
        var driver = Watched(repo, Script(Adds("later")), reviews);

        await driver.BringUpToDateAsync("r");
        await driver.RetryAsync("r");

        var review = Assert.Single(reviews);
        Assert.Contains("also holds what was merged in", review.Prompt, StringComparison.Ordinal);
        Assert.Contains("src/since.txt", review.Since, StringComparison.Ordinal);
        Assert.Contains("src/later.txt", review.Since, StringComparison.Ordinal);
    }
}
