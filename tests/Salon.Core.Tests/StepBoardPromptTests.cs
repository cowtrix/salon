using Salon.Core;

namespace Salon.Core.Tests;

public sealed class StepBoardPromptTests
{
    private static readonly DateTimeOffset Now = new(2026, 3, 1, 12, 0, 0, TimeSpan.Zero);

    private static readonly Step Author = new() { Id = "implement", Kind = StepKind.Author, Model = "strong", Role = "Do it." };

    private static BoardPost Post(long id, string text) =>
        new() { Id = id, Author = BoardAgent.Desk, Text = text, At = Now, Expires = Now.AddDays(1) };

    private static string Prompt(TaskState state, IReadOnlyList<BoardPost> posts) =>
        PromptBuilder.Build(Author, 1, state, [], board: posts);

    [Fact]
    public void Posts_that_name_the_steps_task_or_plan_come_before_newer_ones_and_the_rest_are_counted()
    {
        var state = TaskState.Fold([]) with { TaskId = "t1", Address = "TST-TK-4", PlanSteps = ["TST-PL-1a"], Reshapes = ["TST-PL-2"] };
        List<BoardPost> posts =
        [
            Post(1, "tags the task") with { Tags = [BoardAgent.TaskStep("t1", "plan")] },
            Post(2, "names the task by address") with { Tasks = ["TST-TK-4"] },
            Post(3, "names the built plan") with { Plans = ["TST-PL-1"] },
            Post(4, "tags the reshaped plan's owner") with { Tags = [BoardAgent.Owner("TST-PL-2")] },
            .. Enumerable.Range(5, 10).Select(i => Post(i, $"other {i:00}")),
        ];

        var prompt = Prompt(state, posts);

        int At(string text) => prompt.IndexOf($"> {text}", StringComparison.Ordinal);
        Assert.All(posts.Take(4), p => Assert.InRange(At(p.Text), 0, At("other 14") - 1));
        Assert.True(At("other 14") < At("other 13"));
        Assert.Equal(-1, At("other 08"));
        Assert.Contains("4 more posts are not shown here.", prompt);
    }

    [Fact]
    public void The_posts_of_a_prompt_stay_within_their_characters()
    {
        var posts = Enumerable.Range(1, 10).Select(i => Post(i, new string('a', BoardRules.MaxTextLength))).ToList();

        var prompt = Prompt(TaskState.Fold([]), posts);

        var shown = posts.Count(p => prompt.Contains($"Post {p.Id}, by the Desk", StringComparison.Ordinal));
        Assert.InRange(shown, 1, BoardTelling.MostCharacters / BoardRules.MaxTextLength - 1);
        Assert.Contains($"{10 - shown} more posts are not shown here.", prompt);
    }
}
