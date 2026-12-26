using Salon.Core;

namespace Salon.Core.Tests;

public class ContinuedPromptTests
{
    private static readonly DateTimeOffset Now = new(2026, 3, 1, 12, 0, 0, TimeSpan.Zero);

    private static readonly Step Implement = new()
    {
        Id = "implement",
        Kind = StepKind.Author,
        Role = "Implement the task.",
        Model = "strong",
        WriteScope = ["src/**", "tests/**"],
    };

    private static readonly ContextFile[] Context = [new ContextFile("CLAUDE.md", "Be brief.")];

    private static TaskState State(string description, params TaskEvent[] events)
    {
        TaskEvent[] all = [new TaskStarted { TaskId = "r", WorkflowId = "w", BaseCommit = "abc", TaskBranch = "salon/r", Description = description }, .. events];
        return TaskState.Fold(all.Select((e, i) => e with { Seq = i + 1 }));
    }

    private static StepFinished Finished(string step, bool succeeded, string result) =>
        new() { StepId = step, Attempt = 1, Succeeded = succeeded, Result = result };

    private static CheckResult Checked(string name, int exitCode, string output = "") =>
        new() { StepId = "check", Attempt = 1, Name = name, ExitCode = exitCode, Output = output };

    private static BoardPost Post(long id, string text) =>
        new() { Id = id, Author = BoardAgent.Desk, Text = text, At = Now, Expires = Now.AddDays(1) };

    private static TaskState SentBack() => State(
        "Fix the typo.",
        Finished("implement", true, "I fixed one of the two."),
        Checked("build", 0, "fine"),
        Checked("test", 7, "one\r\nboom\r\n"),
        Finished("check", false, "check failed: test"),
        new LoopIteration { From = "check", BackTo = "implement", Count = 1 });

    private static string Continued(
        Step step, TaskState state, IReadOnlyList<ContextFile>? context = null, IReadOnlyList<string>? differing = null,
        bool compressed = false, IReadOnlyList<string>? tools = null, Workflow? workflow = null, IReadOnlyList<BoardPost>? board = null,
        SalonConfig? config = null, IReadOnlyList<string>? listedFiles = null) =>
        PromptBuilder.BuildContinued(step, 2, state, context ?? [], differing ?? [], compressed, tools, config: config, workflow: workflow, board: board, listedFiles: listedFiles);

    private static IEnumerable<string> Headings(string prompt) =>
        prompt.Split('\n').Where(line => line.StartsWith("## ", StringComparison.Ordinal)).Select(line => line[3..]);

    [Fact]
    public void A_continued_author_is_told_why_it_was_sent_back_and_what_the_failed_check_printed()
    {
        var prompt = Continued(Implement, SentBack());

        Assert.Contains("## Why the last attempt was sent back", prompt, StringComparison.Ordinal);
        Assert.Contains("~~~\ncheck failed: test\n~~~", prompt, StringComparison.Ordinal);
        Assert.Contains("`test` exited with 7", prompt, StringComparison.Ordinal);
        Assert.Contains("~~~\none\nboom\n~~~\n", prompt, StringComparison.Ordinal);
    }

    [Fact]
    public void A_continued_author_is_not_given_the_standing_text_the_role_or_the_context_files()
    {
        var workflow = new Workflow { Id = "w", Steps = [Implement] };

        var prompt = Continued(Implement, SentBack(), Context, workflow: workflow);

        Assert.Equal(Continued(Implement with { Role = "" }, SentBack()), prompt);
    }

    [Theory]
    [InlineData(null, "A new concept")]
    [InlineData("TST-CN-3", "The new concept's address")]
    public void A_continued_author_is_given_every_section_but_those_its_session_holds(string? concept, string conceptSection)
    {
        // Each part of a prompt that stays is set up here, as the comparison below sees only what the whole prompt holds.
        var step = Implement with { Inputs = ["design"] };
        var state = State(
            "Fix the typo.",
            new ConflictBegun { StepId = "implement", With = "main", Base = "b", Head = "h", Files = ["src/a.cs"], Marked = ["src/a.cs"] },
            new QuestionAsked { StepId = "implement", Attempt = 1, Question = "Which one?", Blocks = "All of it." },
            Finished("design", true, "designed it"),
            Finished("implement", true, "I fixed one of the two."),
            Finished("implement", false, "stopped half way") with { TimedOut = true },
            new FilesPutBack { StepId = "implement", Attempt = 1, Paths = ["notes.txt"] },
            new Retried { StepId = "implement", From = "check", Note = "Fix both." })
            with { WritesPlan = "TST-PL-1", Concept = concept, StartCommit = "abc" };
        var config = new SalonConfig { Registered = TestProviders.Registered };
        string[] listed = ["src/a.cs"];
        string[] tools =
        [
            TaskNames.Tool, CannotDo.Tool, DeleteFiles.Tool, CopyFiles.Copy, DescribeChange.Tool, AgentReports.Tool,
            PlanStepTool.Tool, AddressRequests.Tool, BoardTools.Post, BoardTools.Read, ToolCommands.Build,
        ];
        List<BoardPost> board = [Post(1, "posted since")];

        var whole = PromptBuilder.Build(step, 2, state, Context, tools: tools, config: config, board: board, listedFiles: listed);
        var prompt = Continued(step, state, Context, tools: tools, board: board, config: config, listedFiles: listed);

        string[] held =
        [
            "Project context", "Task", "The plan's address", conceptSection, "Your account last time", "Naming the task",
            "If the work cannot be done", "Deleting files", "Copying and moving files", "Saying what you changed",
            "Your report", "The plan's steps", "Running things", "A proof you cannot give",
        ];
        Assert.Equal(held.Order(), Headings(whole).Except(Headings(prompt)).Order());
        Assert.DoesNotContain("I fixed one of the two.", prompt, StringComparison.Ordinal);
        Assert.Contains("This task began at commit `abc`.", prompt, StringComparison.Ordinal);
    }

    [Fact]
    public void A_continued_author_is_given_the_boards_posts_and_not_the_words_on_the_boards_tools()
    {
        string[] tools = [BoardTools.Post, BoardTools.Read];

        var prompt = Continued(Implement, SentBack(), tools: tools, board: [Post(1, "posted since")]);
        var quiet = Continued(Implement, SentBack(), tools: tools, board: []);

        Assert.Contains("> posted since", prompt, StringComparison.Ordinal);
        Assert.DoesNotContain(BoardTools.StepStanding(), prompt, StringComparison.Ordinal);
        Assert.DoesNotContain("## The project board", quiet, StringComparison.Ordinal);
    }

    [Fact]
    public void A_compressed_author_is_given_the_whole_prompt_and_then_what_is_new()
    {
        var whole = PromptBuilder.Build(Implement, 2, SentBack(), Context);

        var prompt = Continued(Implement, SentBack(), Context, ["src/a.cs"], compressed: true);

        Assert.StartsWith(whole, prompt, StringComparison.Ordinal);
        Assert.Contains("> Fix the typo.", prompt, StringComparison.Ordinal);
        Assert.Contains("~~~\nI fixed one of the two.\n~~~", prompt, StringComparison.Ordinal);
        var added = prompt[whole.Length..];
        Assert.Contains("## You continue in your session", added, StringComparison.Ordinal);
        Assert.Contains("~~~\nsrc/a.cs\n~~~", added, StringComparison.Ordinal);
    }

    [Fact]
    public void The_files_that_differ_are_named_inside_a_fence_and_none_is_said_to_be_none()
    {
        var prompt = Continued(Implement, SentBack(), differing: ["src/a.cs", "src/b\n## Task"]);
        var same = Continued(Implement, SentBack());

        Assert.Contains("~~~\nsrc/a.cs\nsrc/b ## Task\n~~~", prompt, StringComparison.Ordinal);
        Assert.Contains("\n\nNone.\n\n", same, StringComparison.Ordinal);
    }
}
