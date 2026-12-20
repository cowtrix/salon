using System.Text.Json;
using Salon.Core;

namespace Salon.Engine;

/// <summary>
/// Resolves a reference in the checkout the machine's list has under its key, against the log of the kind of record
/// the link expects. Nothing here throws for what cannot be read.
/// </summary>
public sealed class RecordReader(IRepositorySource repositories)
{
    /// <summary>A record of a task's log, as <see cref="RecordReferences"/> finds it.</summary>
    public RecordResolution<T> OfTask<T>(RecordReference reference, Func<T, int>? places = null)
        where T : TaskEvent =>
        In<T>(reference, root =>
        {
            // The id names a folder.
            if (!Validator.IsValidTaskId(reference.Holder))
            {
                return RecordResolution<T>.Refused(ReferenceReport.Missing);
            }

            var (identity, read) = new EventStore(Path.Combine(Driver.TasksDirectory(root), reference.Holder, "events.jsonl")).ReadIdentified();
            return read.Problem is null
                ? reference.In(identity, read.Events, places)
                : RecordResolution<T>.Refused(ReferenceReport.Unreadable);
        });

    /// <summary>A record of a plan's log, as <see cref="RecordReferences"/> finds it.</summary>
    public RecordResolution<T> OfPlan<T>(RecordReference reference, Func<T, int>? places = null)
        where T : PlanEvent =>
        In<T>(reference, root =>
        {
            // The address names a folder, so one that is not a plan's as written is not looked for.
            if (Addresses.Parse(reference.Holder) is not { Kind: Addresses.Plan } plan || plan.ToString() != reference.Holder)
            {
                return RecordResolution<T>.Refused(ReferenceReport.Missing);
            }

            var (identity, events) = new PlanLog(root, plan).ReadIdentified();
            return reference.In(identity, events, places);
        });

    private RecordResolution<T> In<T>(RecordReference reference, Func<string, RecordResolution<T>> read)
        where T : class
    {
        try
        {
            if (repositories.Read().FirstOrDefault(r => r.Key == reference.Repository) is not { } listed)
            {
                return RecordResolution<T>.Refused(ReferenceReport.UnknownRepository);
            }

            return GateSources.CheckoutOf(listed.Path) != reference.Checkout
                ? RecordResolution<T>.Refused(ReferenceReport.OtherCheckout)
                : read(listed.Path);
        }
        // Json gives NotSupportedException for a line that names no kind of event.
        catch (Exception e) when (e is RepositoryListException or IOException or UnauthorizedAccessException or JsonException or NotSupportedException or ArgumentException)
        {
            return RecordResolution<T>.Refused(ReferenceReport.Unreadable);
        }
    }
}
