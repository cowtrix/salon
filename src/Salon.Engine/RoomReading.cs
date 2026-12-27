using Salon.Core;
using Salon.Providers;

namespace Salon.Engine;

/// <summary>
/// The person's feedback and the repository's friction as the agent of a room reads them, and the marks it makes on
/// feedback. Whether that agent may at all is its room's to judge. That the repository is still the one named to read
/// feedback is asked here, at every call.
/// </summary>
/// <param name="archive">The repository's tasks.</param>
/// <param name="listed">The repository as the machine's list has it.</param>
/// <param name="agent">Who a mark records.</param>
internal sealed class RoomReading(
    TaskArchive archive, FeedbackStore feedback, FeedbackStanding standing, ListedRepository listed, SalonConfig? config, BoardAgent agent)
{
    private delegate bool FeedbackAnswer(FeedbackListing pieces, out string told);

    /// <summary>The answer to one of the four tools; null for another tool, or for one of them not called as it is.</summary>
    public ToolCallResult? Call(string tool, IReadOnlyList<string> select) =>
        tool switch
        {
            Desk.ListFriction when select.Count == 0 => ListFriction("", "", "", ""),
            Desk.ListFriction when select is [{ } kind, { } since, { } until, { } before] => ListFriction(kind, since, until, before),
            Desk.ListFeedback when select.Count == 0 => ListFeedback("", "", ""),
            Desk.ListFeedback when select is [{ } kind, { } state, { } before] => ListFeedback(kind, state, before),
            Desk.ReadFeedback when select is [{ } number] => ReadFeedback(number),
            Desk.MarkFeedback when select is [{ } number, { } state, { } work, { } reason] => MarkFeedback(number, state, work, reason),
            _ => null,
        };

    /// <summary>
    /// Why the person's feedback may not be read from this repository, or null where it is the one named to. Asked
    /// again each time, as the person may name another at any moment.
    /// </summary>
    public string? FeedbackRefusal()
    {
        try
        {
            return feedback.ReadingRepository() is { } named && RepositoryList.Same(named, listed)
                ? null
                : "This repository is not named to read feedback.";
        }
        catch (FeedbackException e)
        {
            return e.Message;
        }
    }

    public string FrictionLine(FrictionItem item, SalonConfig? weights) => FrictionText.Line(Desk.Quotable(item), weights, config, Desk.QuotableName);

    private static ToolCallResult Refused(string why) => new($"Refused: {why}", null, Refused: true);

    private ToolCallResult ListFriction(string kind, string since, string until, string before)
    {
        var friction = FrictionReader.All(archive);
        var weights = ConfigLoader.TryWeights(archive.Root);
        return Desk.TryListFriction(
            [.. friction.Items.Select(found => (found.Item, found.Task))], [.. friction.Skipped.Select(s => (s.TaskId, s.Why))],
            kind, since, until, before, item => FrictionLine(item, weights), out var told)
                ? new ToolCallResult(told, 0)
                : Refused(told);
    }

    private ToolCallResult ListFeedback(string kind, string state, string before) =>
        ReadingFeedback((FeedbackListing pieces, out string told) => FeedbackTelling.TryList(pieces, kind, state, before, out told));

    private ToolCallResult ReadFeedback(string number) =>
        WithFeedback(() =>
        {
            var listing = standing.Of(feedback.ReadAll());
            if (!FeedbackTelling.TryRead(listing, number, out var told, out var piece))
            {
                return Refused(told);
            }

            if (piece!.PictureType is null)
            {
                return new ToolCallResult(told, 0);
            }

            try
            {
                // Null where it was removed since the list was read.
                return feedback.Picture(piece.Number) is { } picture
                    ? new ToolCallResult(told, 0) { Picture = picture.Bytes, PictureType = picture.Type }
                    : new ToolCallResult($"{told}\n{FeedbackTelling.PictureUnread}", 0);
            }
            catch (FeedbackException)
            {
                return new ToolCallResult($"{told}\n{FeedbackTelling.PictureUnread}", 0);
            }
        });

    private ToolCallResult MarkFeedback(string number, string state, string work, string reason) =>
        WithFeedback(() =>
        {
            if (!FeedbackTelling.TryMark(number, state, work, reason, out var piece, out var asked, out var refusal))
            {
                return Refused(refusal!);
            }

            if (asked!.Work is { } named)
            {
                if (Kept(named) is not { } kept)
                {
                    return Refused($"No task or plan '{Desk.Brief(named)}' was found in this repository, or its record could not be read. Give `work` as one task, by its id or address, or one plan, by its address alone, such as SAL-PL-2: not a step of a plan.");
                }

                asked = asked with { Work = kept };
            }

            // The store judges the stored state, which stays taken up on a piece that reads as done.
            var one = new FeedbackListing([.. feedback.List().Where(p => p.Number == piece)], []);
            if (standing.Of(one).Pieces is [{ State.Status: FeedbackStatus.Done }])
            {
                return Refused(FeedbackStore.NotToBeMoved(piece, FeedbackStatus.Done));
            }

            var marked = feedback.Mark(piece, asked, agent).State;
            return new ToolCallResult($"Feedback {piece} is {FeedbackTelling.Name(marked.Status)}{(marked.Work is { } by ? $" by {by}" : "")}.", 0);
        });

    /// <summary>
    /// The one form in which a task or a plan of this repository is kept, from what an agent called it. Null where
    /// none is found, which includes one whose record cannot be read.
    /// </summary>
    private string? Kept(string work)
    {
        try
        {
            if (archive.TaskIds().Select(Read).FirstOrDefault(t => t?.Is(work) == true) is { } task)
            {
                return task.Reference;
            }

            return Addresses.Parse(work) is { Kind: Addresses.Plan } plan
                && (PlanFiles.PathsOf(archive.Root, plan).Count > 0 || new PlanLog(archive.Root, plan).State().Approved)
                    ? plan.ToString()
                    : null;
        }
        // Json gives NotSupportedException for a line that names no kind of event.
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or System.Text.Json.JsonException or NotSupportedException)
        {
            return null;
        }
    }

    /// <summary>A task as its log gives it; null where the log cannot be read to its end.</summary>
    private TaskView? Read(string id)
    {
        try
        {
            var read = archive.Events(id).ReadFrom(0);
            return read.Problem is null ? TaskView.Build(id, archive.Workflow(id), read.Events) : null;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or System.Text.Json.JsonException)
        {
            return null;
        }
    }

    private ToolCallResult ReadingFeedback(FeedbackAnswer answer) =>
        WithFeedback(() => answer(standing.Of(feedback.ReadAll()), out var told) ? new ToolCallResult(told, 0) : Refused(told));

    /// <summary>Does what is asked of the machine's feedback, or refuses where this repository may not reach it now.</summary>
    private ToolCallResult WithFeedback(Func<ToolCallResult> act)
    {
        if (FeedbackRefusal() is { } why)
        {
            return Refused(why);
        }

        try
        {
            return act();
        }
        catch (FeedbackException e)
        {
            return Refused(e.Message);
        }
    }
}
