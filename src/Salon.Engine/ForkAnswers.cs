using Salon.Core;

namespace Salon.Engine;

/// <summary>The person's answer to a fork or question that an agent put in its conversation.</summary>
public static class ForkAnswers
{
    private static bool IsOpen(ConversationState state, string id) => state.Forks.Any(f => f.Put.Id == id && f.Open);

    /// <summary>
    /// Withdraws an open fork, unless the person has answered it first. The check and the write are one act under
    /// the log's lock, so an answer in another process cannot come between them.
    /// </summary>
    public static (bool Done, string Message) Withdraw(ConversationHost host, ConversationSettings settings, string id)
    {
        id = id.Trim();
        while (true)
        {
            if (ConversationHost.Read(settings.Directory).Forks.FirstOrDefault(f => f.Put.Id == id) is not { } fork)
            {
                return (false, $"There is no question or choice {Desk.Brief(id)}.");
            }

            if (fork.Withdrawn)
            {
                return (false, $"{fork.Put.Id} was withdrawn already.");
            }

            if (!fork.Open)
            {
                return (false, $"{fork.Put.Id} is answered, and an answered one is not withdrawn.");
            }

            if (host.RecordIf(settings, s => IsOpen(s, fork.Put.Id), new ForkWithdrawn { Id = fork.Put.Id }))
            {
                return (true, "");
            }
        }
    }

    /// <summary>
    /// Records the answer to an open fork and tells the agent of it, as the line <paramref name="saidBy"/> says it:
    /// salon's line waits for the agent's next turn, and the person's gives it one.
    /// </summary>
    public static (bool Done, string Message) Record(ConversationHost host, ConversationSettings settings, string id, string? option, string? text, string saidBy)
    {
        while (true)
        {
            if (ConversationHost.Read(settings.Directory).Forks.FirstOrDefault(f => f.Put.Id == id) is not { } fork)
            {
                return (false, $"There is no fork {Desk.Brief(id)}.");
            }

            if (fork.Withdrawn)
            {
                return (false, $"Fork {fork.Put.Id} was withdrawn.");
            }

            if (!fork.Open)
            {
                return (false, $"Fork {fork.Put.Id} is already answered.");
            }

            var words = (text ?? "").Trim();
            if (option is { Length: > 0 } && fork.Put.Options.All(o => o.Id != option))
            {
                return (false, $"Fork {fork.Put.Id} has no option {Desk.Brief(option)}.");
            }

            if (string.IsNullOrEmpty(option) && words.Length == 0)
            {
                return (false, fork.Put.Options.Count == 0 ? "A question is answered with words." : "A fork is answered with an option, with words, or with both.");
            }

            // The answer and the line that tells it are written together, so that neither is left without the other.
            var answer = new ForkAnswered { Id = fork.Put.Id, Option = string.IsNullOrEmpty(option) ? null : option, Words = words, By = ConversationState.Human };
            if (host.RecordIf(settings, s => IsOpen(s, fork.Put.Id), answer, (saidBy, Desk.ForkAnswerLine(fork.Put, answer))))
            {
                return (true, "");
            }
        }
    }
}
