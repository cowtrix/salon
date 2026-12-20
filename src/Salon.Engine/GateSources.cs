using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Salon.Core;
using Salon.SourceControl;

namespace Salon.Engine;

/// <summary>
/// Resolves a recorded quotation in the checkout the machine's list has under its key. Nothing here throws for what
/// cannot be read.
/// </summary>
public sealed class GateSources(IRepositorySource repositories, ISourceControl sourceControl)
{
    /// <summary>
    /// What tells the checkout at a folder from any other, without saying where it is. Another checkout put at the
    /// same folder is not told apart.
    /// </summary>
    public static string CheckoutOf(string path)
    {
        var full = Path.TrimEndingDirectorySeparator(Path.GetFullPath(path));
        var named = OperatingSystem.IsWindows() ? full.ToUpperInvariant() : full;
        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(named))).ToLowerInvariant();
    }

    /// <inheritdoc cref="QuoteSources.ForSending"/>
    public QuoteResolution ForSending(QuoteReference reference) =>
        Resolve(reference, (_, identity, log, tip) => QuoteSources.ForSending(PlanState.Fold(log), identity, tip(), reference));

    /// <inheritdoc cref="QuoteSources.ForReading"/>
    public QuoteResolution ForReading(QuoteReference reference) =>
        Resolve(reference, (_, identity, log, tip) => QuoteSources.ForReading(log, identity, tip(), reference));

    /// <summary><see cref="ForReading"/>, and where the passage came from, from one reading of the plan's log; null where there is no passage.</summary>
    public (QuoteResolution Read, QuoteOrigins? Origins) ForTelling(QuoteReference reference)
    {
        QuoteOrigins? origins = null;
        var read = Resolve(reference, (root, identity, log, tip) =>
        {
            var found = QuoteSources.ForReading(log, identity, tip(), reference);
            if (found.Passage is not null)
            {
                var record = log.OfType<GateQuoted>().First(q => q.Seq == reference.Seq);
                origins = OriginsOf(root, reference, log, record.Quotes[reference.Position], record.Commit);
            }

            return found;
        });
        return (read, origins);
    }

    /// <summary>What the recorded passage is from, without asking git how it stands; null where it cannot be read.</summary>
    public string? SourceOf(QuoteReference reference) =>
        Resolve(reference, (_, identity, log, _) => QuoteSources.ForReading(log, identity, null, reference)).Passage?.Source;

    /// <summary>Gathers the logs <see cref="QuoteOrigins.Of"/> needs: those the references name, else those of the step's tasks.</summary>
    private QuoteOrigins OriginsOf(string root, QuoteReference reference, IReadOnlyList<PlanEvent> log, GateQuote quote, string commit)
    {
        List<OriginLog> logs = [];
        if (QuoteOrigins.StepOf(quote) is { } step)
        {
            try
            {
                var repository = SourceRepositories.Open(sourceControl, root);
                var archive = TaskArchive.OfMain(repository);
                var tasks = quote.TakenFrom is { Count: > 0 } recorded
                    ? recorded.Select(r => r.Holder).Distinct().Where(Validator.IsValidTaskId).Select(id => (Name: archive.NameOf(id), TaskId: id))
                    : GateQuoting.TasksOf(repository, archive, step.Plan == reference.Plan ? PlanState.Fold(log) : new PlanLog(root, step.Plan).State(), step, commit);
                logs = [.. tasks.Select(t => LogOf(archive, t.Name, t.TaskId))];
            }
            catch (Exception e) when (e is SourceControlException or IOException or UnauthorizedAccessException or JsonException or NotSupportedException or ArgumentException)
            {
                return new([], [.. (quote.TakenFrom ?? []).Select(r => new LostOrigin(r.Citation(), ReferenceReport.Unreadable))],
                    quote.TakenFrom is { Count: > 0 } ? null : NoOrigin.Unreadable);
            }
        }

        return QuoteOrigins.Of(quote, logs, reference.Repository, reference.Checkout);
    }

    private static OriginLog LogOf(TaskArchive archive, string name, string taskId)
    {
        string identity;
        EventRead read;
        try
        {
            (identity, read) = archive.Events(taskId).ReadIdentified();
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            return new(name, taskId, "", [], null, Unreadable: true);
        }

        // Only a match by words asks which steps are an author's, so a recorded reference resolves without the workflow.
        HashSet<string>? authors = null;
        try
        {
            authors = archive.Workflow(taskId).Steps.Where(s => s.Kind == StepKind.Author).Select(s => s.Id).ToHashSet();
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or JsonException or NotSupportedException or ArgumentException or InvalidOperationException)
        {
        }

        return new(name, taskId, identity, read.Events, authors, read.Problem is not null);
    }

    private QuoteResolution Resolve(QuoteReference reference, Func<string, string, IReadOnlyList<PlanEvent>, Func<string?>, QuoteResolution> resolve)
    {
        try
        {
            if (repositories.Read().FirstOrDefault(r => r.Key == reference.Repository) is not { } listed)
            {
                return QuoteResolution.Refused(QuoteRefusal.UnknownRepository);
            }

            if (CheckoutOf(listed.Path) != reference.Checkout)
            {
                return QuoteResolution.Refused(QuoteRefusal.OtherCheckout);
            }

            // The address names a folder, so one that is not a plan's as written is not looked for.
            if (reference.Plan.Kind != Addresses.Plan || Addresses.Parse(reference.Plan.ToString()) != reference.Plan)
            {
                return QuoteResolution.Refused(QuoteRefusal.NoRecord);
            }

            var (identity, log) = new PlanLog(listed.Path, reference.Plan).ReadIdentified();
            return resolve(listed.Path, identity, log, () => Tip(listed.Path, PlanState.Fold(log).Branch));
        }
        // Json gives NotSupportedException for a line that names no kind of event.
        catch (Exception e) when (e is RepositoryListException or IOException or UnauthorizedAccessException or JsonException or NotSupportedException or ArgumentException)
        {
            return QuoteResolution.Refused(QuoteRefusal.Unreadable);
        }
    }

    /// <summary>The commit the plan's branch is at; null where it cannot be told.</summary>
    private string? Tip(string root, string? branch)
    {
        try
        {
            return branch is null ? null : SourceRepositories.Open(sourceControl, root).ResolveBranch(branch);
        }
        catch (SourceControlException)
        {
            return null;
        }
    }
}
