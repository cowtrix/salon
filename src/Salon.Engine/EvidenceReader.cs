using Salon.Core;

namespace Salon.Engine;

/// <summary>Reads the evidence behind a reference to the start of a step, anew at each call, writing nothing.</summary>
public sealed class EvidenceReader(IRepositorySource repositories, Salon.SourceControl.ISourceControl sourceControl)
{
    public StartEvidence Read(RecordReference reference) => Read<StepStarted>(reference, (_, started) => started);

    /// <summary>
    /// The evidence of the start that a finish ended: the last start of its step and attempt before it, as two starts
    /// can share an attempt's number.
    /// </summary>
    /// <param name="finished">A reference to a <see cref="StepFinished"/>.</param>
    public StartEvidence ReadFinished(RecordReference finished) => Read<StepFinished>(finished, (log, finish) =>
        log.OfType<StepStarted>().LastOrDefault(s => s.StepId == finish.StepId && s.Attempt == finish.Attempt && s.Seq < finish.Seq));

    /// <summary>Where a quotation of a landing came from, with the evidence of each attempt it was taken from.</summary>
    public QuoteEvidence Read(QuoteReference about)
    {
        var (read, origins) = new GateSources(repositories, sourceControl).ForTelling(about);
        if (origins is null)
        {
            return new([], [], QuoteSources.NotRead(read.Refusal!.Value));
        }

        return new(
            [.. origins.Found.Select(o => new OriginEvidence(o, ReadFinished(o.Finished)))],
            origins.Lost,
            origins.Why is { } why ? QuoteSources.NoneWhy(why) : null);
    }

    private StartEvidence Read<T>(RecordReference reference, Func<IReadOnlyList<TaskEvent>, T, StepStarted?> startOf)
        where T : TaskEvent
    {
        var found = new RecordReader(repositories).OfTask<T>(reference);
        if (found.Record is not { } record)
        {
            return new(null, null, found.Report);
        }

        try
        {
            if (repositories.Read().FirstOrDefault(r => r.Key == reference.Repository) is not { } listed)
            {
                return new(null, null, ReferenceReport.UnknownRepository);
            }

            var (saved, log) = new TaskArchive(listed.Path, sourceControl).SavedIdentified(reference.Holder);
            if (log != reference.Log)
            {
                return new(null, null, ReferenceReport.Replaced);
            }

            if (startOf(saved.Events, record) is not { } started)
            {
                return new(null, null, Problem: "The task's log holds no start that this finish ended.");
            }

            var evidence = AttemptEvidence.Read(saved, log, started.StepId, started.Attempt, ConfigLoader.TryWeights(listed.Path), out var refusal);
            return evidence?.Starts.FirstOrDefault(s => s.Seq == started.Seq) is { } start
                ? new(evidence, start)
                : new(null, null, Problem: refusal ?? "The records of the attempt do not hold this start.");
        }
        catch (SalonSetupException e)
        {
            return new(null, null, ReferenceReport.Unreadable, e.Message);
        }
        catch (Exception e) when (e is RepositoryListException or IOException or UnauthorizedAccessException)
        {
            return new(null, null, ReferenceReport.Unreadable);
        }
    }
}
