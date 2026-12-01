using Salon.Core;

namespace Salon.UI;

/// <summary>A task's question and its thread, as the widget that draws it.</summary>
public static class QuestionWidgets
{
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

    private static WorldMessage Message(QuestionReplied reply) => new(Who(reply), reply.Text, reply.At, Mine: true);

    private static string Who(QuestionMove move) => move.By.Length > 0 ? move.By : "you";
}
