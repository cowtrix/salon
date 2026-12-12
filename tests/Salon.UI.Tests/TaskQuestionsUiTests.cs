using Bunit;
using Microsoft.Extensions.DependencyInjection;
using Salon.Core;
using Salon.UI.Components;

namespace Salon.UI.Tests;

public class TaskQuestionsUiTests : BunitContext
{
    private static readonly DateTimeOffset At = new(2026, 12, 1, 9, 0, 0, TimeSpan.Zero);

    private static readonly Workflow Planning = new()
    {
        Id = Plans.Workflow,
        Steps =
        [
            new Step { Id = "implement", Kind = StepKind.Author, Role = "x", Model = "strong", WriteScope = ["docs/**"] },
            new Step { Id = "approve", Kind = StepKind.HumanGate, Role = "" },
        ],
    };

    private readonly FakeCommands _commands = new();

    public TaskQuestionsUiTests()
    {
        var feed = new FakeFeed();
        Services.AddSingleton<ITaskFeed>(feed);
        Services.AddWorld(feed);
        JSInterop.Mode = JSRuntimeMode.Loose;
    }

    /// <summary>A planning task whose step asked question 4 and offered choices 5, both blocking, and then what is given.</summary>
    private static TaskView Asking(params TaskEvent[] more)
    {
        TaskEvent[] events =
        [
            new TaskStarted { TaskId = "t1", WorkflowId = Plans.Workflow, BaseCommit = "c0", TaskBranch = "sal/tk-1" },
            new StepStarted { StepId = "implement", Attempt = 1, BaseCommit = "c0" },
            new QuestionAsked { StepId = "implement", Attempt = 1, Question = "Who reads it?", Blocks = "Step b" },
            new ChoicesOffered { StepId = "implement", Attempt = 1, Fork = "Which table?", Options = [new("a", "One", "here", "little"), new("b", "Two", "there", "much")] },
            new StepFinished { StepId = "implement", Attempt = 1, Succeeded = false, Asking = true, Result = "asked" },
            .. more,
        ];
        return TaskView.Build("t1", Planning, [.. events.Select((e, i) => e with { Seq = i + 2, At = At.AddMinutes(i) })]) with { Repository = FakeFeed.Demo };
    }

    private IRenderedComponent<TaskDetail> Detail(TaskView task, bool commands = true)
    {
        if (commands)
        {
            Services.AddSingleton<ITaskCommands>(_commands);
        }

        return Render<TaskDetail>(p => p.Add(x => x.Task, task).Add(x => x.Folder, FakeFeed.DemoPath));
    }

    [Fact]
    public void Each_question_is_a_thread_with_its_number_and_an_open_one_takes_a_reply_or_is_withdrawn()
    {
        var cut = Detail(Asking());

        var threads = cut.FindAll(".questions li[data-question]");
        Assert.Equal(["4", "5"], threads.Select(t => t.GetAttribute("data-question")));
        Assert.Contains("#4", threads[0].TextContent, StringComparison.Ordinal);
        Assert.NotNull(threads[0].QuerySelector("article.widget.ask.open textarea"));
        Assert.NotNull(threads[1].QuerySelector("article.widget.choose.open"));
        Assert.Equal(2, cut.FindAll(".questions button.withdraw").Count);
    }

    [Fact]
    public void A_reply_is_sent_for_the_question_by_its_number()
    {
        var cut = Detail(Asking());

        cut.Find("[data-question='4'] textarea").Input("The team.");
        cut.Find("[data-question='4'] form").Submit();

        Assert.Equal((FakeFeed.Demo, "t1", 4L, "The team.", (string?)null, false), Assert.Single(_commands.Replied));
    }

    [Fact]
    public void Taking_an_option_and_withdrawing_are_sent_as_themselves()
    {
        var cut = Detail(Asking());

        cut.Find("[data-question='5'] button[aria-label='Take the option Two']").Click();
        cut.Find("[data-question='4'] button.withdraw").Click();

        Assert.Equal([(FakeFeed.Demo, "t1", 5L, "", "b", false), (FakeFeed.Demo, "t1", 4L, "", null, true)], _commands.Replied);
    }

    [Fact]
    public void A_kept_option_and_withdrawal_show_as_taken_and_not_yet_recorded()
    {
        var cut = Detail(Asking().WithKept(
        [
            new QuestionWithdrawn { Question = 4, By = "sean", At = At, KeptAs = "one" },
            new QuestionReplied { Question = 5, Option = "b", By = "sean", At = At, KeptAs = "two" },
        ]));

        Assert.Empty(cut.FindAll(".questions article.open"));
        Assert.Contains("Taken by sean", cut.Find("[data-question='5']").TextContent, StringComparison.Ordinal);
        Assert.All(cut.FindAll(".questions li[data-question]"), thread => Assert.Contains("Not yet recorded", thread.TextContent, StringComparison.Ordinal));
    }

    [Fact]
    public void A_refused_answer_says_why_in_its_thread()
    {
        _commands.Answer = new CommandOutcome(false, "Question 4 was withdrawn.");
        var cut = Detail(Asking());

        cut.Find("[data-question='4'] textarea").Input("Late.");
        cut.Find("[data-question='4'] form").Submit();

        Assert.Equal("Question 4 was withdrawn.", cut.Find("[data-question='4'] [role=alert]").TextContent);
    }

    [Fact]
    public void An_answered_question_shows_its_replies_and_takes_a_further_one()
    {
        var cut = Detail(Asking(
            new QuestionReplied { Question = 4, Text = "The team.", By = "sean" },
            new QuestionReplied { Question = 5, Option = "a", By = "sean" }));

        var ask = cut.Find("[data-question='4'] article");
        Assert.Contains("answered", ask.ClassList);
        Assert.Empty(cut.FindAll(".questions button.withdraw"));
        cut.Find("[data-question='4'] .thread-toggle").Click();
        Assert.Equal("The team.", cut.Find("[data-question='4'] .said li p").TextContent);
        Assert.Single(cut.FindAll("[data-question='4'] textarea"));

        Assert.Equal("Taken by sean", cut.Find("[data-question='5'] .tag.taken").TextContent);
        Assert.Empty(cut.FindAll("[data-question='5'] button[aria-label^='Take the option']"));
    }

    [Fact]
    public void Words_that_take_no_option_leave_the_choices_answered_with_the_words_in_their_thread()
    {
        var cut = Detail(Asking(new QuestionReplied { Question = 5, Text = "Neither: keep both.", By = "sean" }));

        var choose = cut.Find("[data-question='5'] article");
        Assert.Contains("answered", choose.ClassList);
        Assert.Contains("Answered", choose.QuerySelector("header")!.TextContent, StringComparison.Ordinal);
        cut.Find("[data-question='5'] .thread-toggle").Click();
        Assert.Equal("Neither: keep both.", cut.Find("[data-question='5'] .said li p").TextContent);
    }

    [Fact]
    public void A_withdrawn_question_takes_nothing_more()
    {
        var cut = Detail(Asking(new QuestionWithdrawn { Question = 4, By = "sean" }));

        var thread = cut.Find("[data-question='4']");
        Assert.Contains("Withdrawn", thread.QuerySelector("header")!.TextContent, StringComparison.Ordinal);
        Assert.Empty(thread.QuerySelectorAll("textarea, button.withdraw"));
    }

    [Fact]
    public void The_questions_of_a_task_that_has_ended_are_shown_and_take_nothing()
    {
        var cut = Detail(Asking(new GivenUp { By = "sean" }, new TaskFinished { Outcome = TaskOutcome.Escalated }));

        Assert.Equal(2, cut.FindAll(".questions li[data-question]").Count);
        Assert.Empty(cut.FindAll(".questions textarea, .questions button.withdraw, .questions button[aria-label^='Take the option'], .questions .commands"));
    }

    [Fact]
    public void Without_commands_the_page_says_what_to_type()
    {
        var cut = Detail(Asking(), commands: false);

        var said = cut.Find(".questions .commands").TextContent;
        // The person types the commands.
        Assert.Contains("salon answer t1 <number> \"<reply>\"", said, StringComparison.Ordinal);
        Assert.Contains("--withdraw", said, StringComparison.Ordinal);
        Assert.Contains(FakeFeed.DemoPath, said, StringComparison.Ordinal);
    }

    [Fact]
    public void A_task_that_put_nothing_to_the_person_has_no_questions_shown()
    {
        var task = TaskView.Build("t1", Planning, [new TaskStarted { TaskId = "t1", WorkflowId = Plans.Workflow, BaseCommit = "c0", TaskBranch = "sal/tk-1", Seq = 1, At = At }]);

        Assert.Empty(Detail(task).FindAll(".questions"));
    }
}
