using Salon.Core;
using Salon.Engine;
using Salon.Providers.Fake;
using static Salon.Engine.Tests.SimulatedTestRepo;

namespace Salon.Engine.Tests;

public class ClaimedRenameTests
{
    private const string Heading = "## Claims the changed paths do not bear out";

    private static readonly Workflow Reviewed = Templates.Load("reviewed");

    private static readonly FakeToolCall Move = new() { Tool = CopyFiles.Move, Select = ["src/existing.txt", "src/moved.txt"] };
    private static readonly FakeToolCall Delete = new() { Tool = DeleteFiles.Tool, Select = ["src/existing.txt"] };

    /// <summary>The prompts of the reviews of a task whose author's attempts are these, each review but the last failed.</summary>
    private static async Task<IReadOnlyList<string>> Reviews(params FakeAttempt[] authors)
    {
        using var repo = new SimulatedTestRepo();
        var script = Script(authors);
        script.Steps["review"] = [.. Enumerable.Repeat(new FakeAttempt { Succeeded = false, Result = "- not yet" }, authors.Length - 1), new FakeAttempt()];
        var provider = new FakeProvider(script);

        await repo.DriverWithChecks(provider).StartAsync(Reviewed, new TaskOptions());

        var reviews = provider.Requests.Where(r => r.StepId == "review").Select(r => r.Prompt).ToList();
        Assert.Equal(authors.Length, reviews.Count);
        return reviews;
    }

    private static FakeAttempt Saying(string account, params FakeToolCall[] calls) => Passing with { Result = account, ToolCalls = [.. calls] };

    [Theory]
    [InlineData("I renamed `src/existing.txt` to `src/moved.txt`.", "renamed src/existing.txt to src/moved.txt; not changed: src/existing.txt, src/moved.txt")]
    [InlineData("- **Renamed:** `existing.txt` is now renamed `moved.txt`.", "renamed existing.txt to moved.txt; not changed: existing.txt, moved.txt")]
    [InlineData("I moved `src/existing.txt` to `src/old/`.", "renamed src/existing.txt; not changed: src/existing.txt")]
    [InlineData("I renamed the file from `src/existing.txt` to `src/moved.txt`.", "renamed src/existing.txt to src/moved.txt; not changed: src/existing.txt, src/moved.txt")]
    [InlineData("- `src/moved.txt` (renamed from `src/existing.txt`)", "renamed src/existing.txt to src/moved.txt; not changed: src/existing.txt, src/moved.txt")]
    [InlineData("Renamed `src/existing.txt` → `src/moved.txt`.", "renamed src/existing.txt to src/moved.txt; not changed: src/existing.txt, src/moved.txt")]
    [InlineData("**Deleted:**\n\n- `src/existing.txt` (unused)", "deleted src/existing.txt")]
    [InlineData("I deleted the empty file `src/existing.txt` with the `delete` tool.", "deleted src/existing.txt")]
    [InlineData("The file src/existing.txt, now unused, is deleted.", "deleted src/existing.txt")]
    [InlineData("That is what it was for\n\n`src/existing.txt` is deleted.", "deleted src/existing.txt")]
    [InlineData("**Deleted:**\n- `src/ok.txt`\n- `src/existing.txt`", "deleted src/existing.txt")]
    public async Task A_reviewer_is_told_of_a_claimed_rename_or_deletion_that_did_not_happen(string account, string claim)
    {
        var review = Assert.Single(await Reviews(Saying(account)));

        Assert.Contains(Heading, review);
        Assert.Contains($"implement: {claim}", review);
        Assert.DoesNotContain("implement: deleted src/ok.txt", review);
    }

    [Theory]
    [InlineData("I renamed the test `Adds_two` to `Adds_three`.")]
    [InlineData("`Processes.Run` is deleted.")]
    [InlineData("I have not deleted `src/existing.txt`.")]
    [InlineData("The helper in `src/existing.txt` is deleted.")]
    [InlineData("`src/existing.txt` is deleted when the task ends.")]
    [InlineData("I moved the helper from `src/existing.txt` into `src/ok.txt`.")]
    [InlineData("I deleted the temporary `Probe.cs`.")]
    [InlineData("The scratch file `Probe.cs` is deleted.")]
    public async Task An_account_that_claims_no_file_was_renamed_or_deleted_adds_nothing(string account) =>
        Assert.DoesNotContain(Heading, Assert.Single(await Reviews(Saying(account))));

    [Fact]
    public async Task A_rename_that_happened_adds_nothing_also_where_a_later_attempt_tells_of_it()
    {
        const string account = "I renamed `existing.txt` to `src/moved.txt`.";

        var reviews = await Reviews(Saying(account, Move), Saying(account) with { Files = new() { ["src/ok.txt"] = "pass again" } });

        Assert.All(reviews, review => Assert.DoesNotContain(Heading, review));
    }

    [Fact]
    public async Task A_reviewer_is_told_of_a_claimed_deletion_of_a_file_only_an_earlier_attempt_changed()
    {
        var reviews = await Reviews(
            Passing with { Files = new() { ["src/existing.txt"] = "changed" } },
            Saying("I deleted `src/existing.txt`.") with { Files = new() { ["src/ok.txt"] = "pass again" } });

        Assert.Contains("implement: deleted src/existing.txt", reviews[1]);
    }

    [Fact]
    public async Task A_rename_only_of_case_that_happened_adds_nothing() =>
        Assert.DoesNotContain(Heading, Assert.Single(await Reviews(Saying(
            "I renamed `src/existing.txt` to `src/Existing.txt`.",
            new FakeToolCall { Tool = CopyFiles.Move, Select = ["src/existing.txt", "src/aside.txt"] },
            new FakeToolCall { Tool = CopyFiles.Move, Select = ["src/aside.txt", "src/Existing.txt"] }))));

    [Fact]
    public async Task A_deletion_that_happened_adds_nothing() =>
        Assert.DoesNotContain(Heading, Assert.Single(await Reviews(Saying("I deleted `src/existing.txt`.", Delete))));
}
