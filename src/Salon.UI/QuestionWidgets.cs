using System.Text.RegularExpressions;
using Salon.Core;

namespace Salon.UI;

/// <summary>A task's question and its thread, as the widget that draws it.</summary>
public static partial class QuestionWidgets
{
    [GeneratedRegex(@"^(?:[-*]\s+)?(?:\[([ xX])\]\s+)?(?:\[\[[^\]]+\]\]\s+)?(?:\{[^}]*\}\s+)?")]
    private static partial Regex Marks();

    /// <summary>A quoted step's words, without its list mark, box, letter and marks, and whether its box is ticked.</summary>
    public static (bool Ticked, string Words) Quoted(string line)
    {
        var marks = Marks().Match(line);
        return (marks.Groups[1].Value is "x" or "X", StepTitles.Plain(line[marks.Length..]));
    }

    public static Widget Of(QuestionThread thread) => thread.Put switch
    {
        QuestionAsked q => new AskWidget(
            q.StepId,
            q.At,
            q.Question,
            q.Background,
            q.Blocks,
            thread.Withdrawn is not null ? AskState.Withdrawn : thread.Open ? AskState.Open : AskState.Answered,
            [.. thread.Replies.Select(Message)]),
        ChoicesOffered c => new ChooseWidget(
            c.StepId,
            c.At,
            c.Fork,
            [.. c.Options.Select(o => new ChoiceOption(o.Id, o.Label, o.LeadsTo, o.CostToUndo))],
            c.Elevated,
            c.Why,
            c.Stake,
            c.ProceedsMeanwhile,
            thread.Withdrawn is not null ? ChooseState.Withdrawn : thread.Taken is not null ? ChooseState.Chosen : thread.Open ? ChooseState.Open : ChooseState.Answered,
            thread.Taken,
            thread.Replies.FirstOrDefault(r => r.Option is not null) is { } took ? Who(took) : null)
        {
            Replies = [.. thread.Replies.Where(r => r.Text.Length > 0).Select(Message)],
        },
        _ => throw new ArgumentException($"A question of kind {thread.Put.GetType().Name} has no widget.", nameof(thread)),
    };

    /// <summary>A task that has not finished and has put a question, open or answered: the bar may be pointed at it to answer or follow up.</summary>
    public static bool Asks(TaskView task) => !task.Finished && task.Questions.Count > 0;

    /// <summary>
    /// What a task's agents put to the person, a widget for each thread, its id <c>q</c> and the question's number.
    /// A question of a task that has finished can no longer be answered, and is ended as a withdrawn one is.
    /// </summary>
    public static IReadOnlyList<ConversationItem> Of(TaskView task) =>
    [
        .. task.Questions.Select(thread =>
        {
            var widget = Of(thread);
            if (task.Finished && widget.Open)
            {
                widget = widget switch
                {
                    AskWidget ask => ask with { State = AskState.Withdrawn },
                    ChooseWidget choose => choose with { State = ChooseState.Withdrawn },
                    _ => widget,
                };
            }

            var tag = task.QuestionsNotRecorded.Contains(thread.Number) ? new ItemTag("Not yet recorded", "Kept; the task's process records it")
                : task.QuestionsNotSeen.Contains(thread.Number) ? new ItemTag("Not yet seen", "The step is told at its next attempt")
                : null;
            // No message prompted it: the step that put it says where it belongs.
            var step = $"Step {thread.Put.StepId} of {task.Reference}";
            return new ConversationItem($"q{thread.Number}", Widget: widget, Tag: tag)
            {
                Belongs = thread.Put.Attempt > 1 ? $"{step}, attempt {thread.Put.Attempt}" : step,
            };
        }),
    ];

    /// <summary>
    /// A plan's choice and its answer. It has no thread, and words given as an answer are not in the widget.
    /// <paramref name="gateAt"/> is when a gate's choice was recorded, and is its time whether answered or not. A choice
    /// with none has the time of its answer, and the default, which means unknown, while open.
    /// </summary>
    public static ChooseWidget Of(PlanChoiceView choice, Address plan, DateTimeOffset? gateAt = null)
    {
        var (asked, answer) = (choice.Choice, choice.Answer);
        return new ChooseWidget(
            $"{plan}{asked.Step}",
            gateAt ?? answer?.At ?? default,
            StepTitles.Plain(asked.Text),
            [.. asked.Options.Select(o => new ChoiceOption(o.Letter, o.Label, o.LeadsTo, o.CostToUndo))],
            asked.Options.FirstOrDefault(o => o.Recommended)?.Letter,
            asked.Why,
            "",
            ProceedsMeanwhile: false,
            answer is null ? ChooseState.Open : answer.Option is null ? ChooseState.Answered : ChooseState.Chosen,
            answer?.Option,
            answer is null ? null : answer.By.Length > 0 ? answer.By : "you")
        {
            Ticks = asked.Does.Count > 0 ? asked.Ticks : null,
            Picked = answer?.Picked,
        };
    }

    /// <summary>
    /// A fork the Desk or a Specialist put, <paramref name="from"/> being its name, and its answer. A fork with no options is a
    /// question, answered in words. Words given with an option are in the widget as a reply; words alone are its answer.
    /// </summary>
    public static Widget Of(Fork fork, string from = "Desk", ForkHolding? holding = null)
    {
        var (put, answer) = (fork.Put, fork.Answer);
        var by = answer is null ? null : answer.By is ConversationState.Human or "" ? "you" : answer.By;
        var dismissed = fork.Withdrawal?.By == ForkWithdrawn.Person;
        var withdrawal = fork.Withdrawal is { By.Length: > 0 } gone
            ? $"{gone.By switch
            {
                ForkWithdrawn.Person => "Dismissed by you",
                ForkWithdrawn.Salon => "Withdrawn by salon",
                ForkWithdrawn.Desk => "Withdrawn by the Desk",
                _ => $"Withdrawn by {from}",
            }}{(gone.Reason.Length > 0 ? $": {gone.Reason}" : "")}"
            : null;
        if (fork.IsQuestion)
        {
            return new AskWidget(
                from,
                put.At,
                put.Fork,
                put.Background,
                put.Blocks,
                fork.Withdrawn ? AskState.Withdrawn : answer is null ? AskState.Open : AskState.Answered,
                answer is { Words.Length: > 0 } ? [new WorldMessage(by!, answer.Words, answer.At, Mine: true)] : [])
            {
                Sources = put.Sources,
                Withdrawal = withdrawal,
                Advice = put.Advice,
                Dismissed = dismissed,
                Holding = holding,
            };
        }

        return new ChooseWidget(
            from,
            put.At,
            put.Fork,
            [.. put.Options.Select(o => new ChoiceOption(o.Id, o.Label, o.LeadsTo, o.CostToUndo) { DraftId = o.Draft is { Id.Length: > 0 } ? o.Draft.Id : null })],
            put.Elevated,
            put.Why,
            put.Stake,
            ProceedsMeanwhile: false,
            fork.Withdrawn ? ChooseState.Withdrawn : answer is null ? ChooseState.Open : answer.Option is null ? ChooseState.Answered : ChooseState.Chosen,
            answer?.Option,
            by)
        {
            Replies = answer is { Words.Length: > 0 } ? [new WorldMessage(by!, answer.Words, answer.At, Mine: true)] : [],
            Sources = put.Sources,
            Withdrawal = withdrawal,
            Advice = put.Advice,
            Blocks = put.Blocks,
            Dismissed = dismissed,
            Holding = holding,
        };
    }

    private static WorldMessage Message(QuestionReplied reply) => new(Who(reply), reply.Text, reply.At, Mine: true);

    private static string Who(QuestionMove move) => move.By.Length > 0 ? move.By : "you";
}
