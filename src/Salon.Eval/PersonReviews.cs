using Salon.Core;
using Salon.Engine;

namespace Salon.Eval;

/// <summary>What reviews are counted by. A mark or model the log does not hold is empty; no effort asked for is null.</summary>
/// <param name="Role">The step of <see cref="StepLibrary"/> the reviewing step was taken from, or else its id.</param>
public sealed record ReviewGroup(string RoleMark, string TextsMark, string Role, string Model, string? Effort);

/// <summary>A passing review that the person sent back or declined at a gate.</summary>
/// <param name="Address">The task's address; empty where it has none.</param>
/// <param name="BackTo">The step the work was sent back to; null where it was declined.</param>
/// <param name="Reason">The person's words, which may be none.</param>
public sealed record OverruledReview(string TaskId, string Address, string StepId, int Attempt, string Gate, string? BackTo, DateTimeOffset At, string By, string Reason);

/// <summary>The reviews of one group.</summary>
/// <param name="Approved">Passed, and then approved at a gate.</param>
/// <param name="Overruled">Passed, and then sent back or declined at a gate.</param>
/// <param name="Undecided">Passed, and no decision of the person spoke of it.</param>
/// <param name="NoAnswer">The reviewer gave no answer.</param>
public sealed record ReviewTally(ReviewGroup Group, int Approved, IReadOnlyList<OverruledReview> Overruled, int Undecided, int NoAnswer);

public sealed record ReviewsRead(IReadOnlyList<ReviewTally> Tallies, IReadOnlyList<SkippedLog> Skipped);

/// <summary>
/// Sets the reviews in the tasks' logs against what the person then decided at a gate. A decision speaks of the
/// passing reviews that stand when it is made and that no earlier decision spoke of, so each attempt is counted once.
/// </summary>
public static class PersonReviews
{
    private enum Fate
    {
        Approved,
        Overruled,
        Undecided,
        NoAnswer,
    }

    private sealed record Review(ReviewGroup Group, string StepId, int Attempt);

    private sealed record Judged(ReviewGroup Group, Fate Fate, OverruledReview? Overruled = null);

    public static ReviewsRead All(TaskArchive archive)
    {
        var judged = new List<Judged>();
        var skipped = new List<SkippedLog>();
        foreach (var id in archive.TaskIds())
        {
            try
            {
                var read = archive.Events(id).ReadFrom(0);
                if (read.Problem is { } problem)
                {
                    skipped.Add(new SkippedLog(id, problem));
                }
                else if (read.Events.Count == 0)
                {
                    skipped.Add(new SkippedLog(id, "its log holds no event"));
                }
                else
                {
                    judged.AddRange(Of(id, read.Events, archive.Workflow(id)));
                }
            }
            // A log or workflow may hold anything, and one task's must not lose the rest.
            catch (Exception e)
            {
                skipped.Add(new SkippedLog(id, e.Message));
            }
        }

        var tallies = judged.GroupBy(j => j.Group)
            .OrderBy(g => g.Key.Role, StringComparer.Ordinal)
            .ThenBy(g => g.Key.Model, StringComparer.Ordinal)
            .ThenBy(g => g.Key.Effort, StringComparer.Ordinal)
            .ThenBy(g => g.Key.RoleMark, StringComparer.Ordinal)
            .ThenBy(g => g.Key.TextsMark, StringComparer.Ordinal)
            .Select(g => new ReviewTally(
                g.Key,
                g.Count(j => j.Fate == Fate.Approved),
                [.. g.Select(j => j.Overruled).OfType<OverruledReview>().OrderBy(o => o.At)],
                g.Count(j => j.Fate == Fate.Undecided),
                g.Count(j => j.Fate == Fate.NoAnswer)));
        return new ReviewsRead([.. tallies], skipped);
    }

    private static List<Judged> Of(string taskId, IReadOnlyList<TaskEvent> events, Workflow workflow)
    {
        var address = TaskState.Fold(events).Address ?? "";
        var judged = new List<Judged>();
        var started = new Dictionary<(string Step, int Attempt), StepStarted>();
        // Per reviewing step, its passing review that stands and that nothing has decided.
        var standing = new Dictionary<string, Review>(StringComparer.Ordinal);
        foreach (var e in events)
        {
            switch (e)
            {
                case StepStarted s when workflow.FindStep(s.StepId) is { Kind: StepKind.Verify }:
                    // A resumed attempt starts again, perhaps on another build: its last start is what judged.
                    started[(s.StepId, s.Attempt)] = s;
                    Undecided(s.StepId);
                    break;
                case StepFinished f when workflow.FindStep(f.StepId) is { Kind: StepKind.Verify } step && started.Remove((f.StepId, f.Attempt), out var start):
                    var review = new Review(new ReviewGroup(start.RoleMark, start.TextsMark, step.Library ?? step.Id, start.Model ?? "", start.Effort), f.StepId, f.Attempt);
                    if (f.NoAnswer)
                    {
                        judged.Add(new Judged(review.Group, Fate.NoAnswer));
                    }
                    else if (f is { Succeeded: true, Asking: false })
                    {
                        standing[f.StepId] = review;
                    }

                    break;
                case LoopIteration loop:
                    RunAgain(loop.BackTo).ForEach(Undecided);
                    break;
                case Retried { FinishOnly: false } retried:
                    RunAgain(retried.StepId).ForEach(Undecided);
                    break;
                case ConflictBegun conflict:
                    RunAgain(conflict.StepId).ForEach(Undecided);
                    break;
                // Salon's own send-back carries replies into a plan, and judges nothing.
                case GateSentBack back when back.Note.StartsWith(Questions.SendBackOpening, StringComparison.Ordinal):
                    RunAgain(back.BackTo).ForEach(Undecided);
                    break;
                case GateSentBack back:
                    RunAgain(back.BackTo).ForEach(id => Overrule(id, back.StepId, back.BackTo, back.At, back.By, back.Note));
                    break;
                case GateDecided { Approved: true }:
                    judged.AddRange(standing.Values.Select(r => new Judged(r.Group, Fate.Approved)));
                    standing.Clear();
                    break;
                case GateDecided rejected:
                    standing.Keys.ToList().ForEach(id => Overrule(id, rejected.StepId, null, rejected.At, rejected.By, rejected.Reason));
                    break;
            }
        }

        standing.Keys.ToList().ForEach(Undecided);
        return judged;

        // The reviewing steps with a standing pass among those that run again from a step on. One before it stays as it is.
        List<string> RunAgain(string from) => [.. standing.Keys.Where(id => workflow.IndexOf(id) >= workflow.IndexOf(from))];

        void Undecided(string id)
        {
            if (standing.Remove(id, out var review))
            {
                judged.Add(new Judged(review.Group, Fate.Undecided));
            }
        }

        void Overrule(string id, string gate, string? backTo, DateTimeOffset at, string by, string reason)
        {
            if (standing.Remove(id, out var review))
            {
                judged.Add(new Judged(review.Group, Fate.Overruled, new OverruledReview(taskId, address, review.StepId, review.Attempt, gate, backTo, at, by, reason)));
            }
        }
    }
}
