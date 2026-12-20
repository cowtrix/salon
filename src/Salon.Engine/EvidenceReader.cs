using Salon.Core;

namespace Salon.Engine;

/// <summary>Reads the evidence behind a reference to the start of a step, anew at each call, writing nothing.</summary>
public sealed class EvidenceReader(IRepositorySource repositories, Salon.SourceControl.ISourceControl sourceControl)
{
    public StartEvidence Read(RecordReference reference)
    {
        var found = new RecordReader(repositories).OfTask<StepStarted>(reference);
        if (found.Record is not { } started)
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

            var evidence = AttemptEvidence.Read(saved, log, started.StepId, started.Attempt, ConfigLoader.TryWeights(listed.Path), out var refusal);
            return evidence?.Starts.FirstOrDefault(s => s.Seq == reference.Record) is { } start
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
