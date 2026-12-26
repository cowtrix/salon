using System.Text.Json;
using Salon.Core;
using Salon.SourceControl;

namespace Salon.Engine;

/// <summary>
/// The questions a plan's document lists as open that the log of the task that put them holds a reply to. A log is
/// only on the machine that ran its task, so an entry whose task or log cannot be read here refuses nothing.
/// </summary>
public static class AnsweredOpen
{
    /// <param name="document">The plan's text.</param>
    /// <param name="archive">The tasks of the repository's main checkout, asked for only where there is an entry to look up.</param>
    /// <param name="heldElsewhere">A task whose entries are left out: <see cref="PlanQuestions.Refusals"/> holds the document to what it asked.</param>
    public static IReadOnlyList<string> Refusals(Address plan, string document, Func<TaskArchive> archive, Address? heldElsewhere = null)
    {
        var refusals = new List<string>();
        foreach (var entries in PlanQuestions.Read(document).Where(e => e.Section == QuestionSection.Open && e.Task != heldElsewhere).GroupBy(e => e.Task))
        {
            var threads = ThreadsOf(entries.Key, archive);
            refusals.AddRange(entries.Select(e => e.Number).Distinct()
                .Where(number => threads.Any(t => t.Put.Seq == number && t.Replies.Count > 0))
                .Select(number => $"{plan} lists question {number} of {entries.Key} under \"Open\", and that task's log holds a reply to it. Write the reply under \"Decided\" and take the entry out of \"Open\"."));
        }

        return refusals;
    }

    private static IReadOnlyList<QuestionThread> ThreadsOf(Address task, Func<TaskArchive> archive)
    {
        try
        {
            var tasks = archive();
            return tasks.TaskIdOf(task) is { } taskId && tasks.Events(taskId).ReadFrom(0) is { Problem: null } read
                ? TaskState.Fold(read.Events).Threads
                : [];
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or SourceControlException or GitException or JsonException or SalonSetupException)
        {
            return [];
        }
    }
}
