namespace Salon.Core;

/// <summary>
/// The evidence of one recorded start, or why it cannot be shown. Another start or attempt never stands in for it.
/// </summary>
/// <param name="Evidence">Set with <paramref name="Start"/>, which is the start named and no other of its attempt.</param>
/// <param name="Report">Why the reference gives no record.</param>
/// <param name="Problem">Why a record that was found gives no evidence.</param>
public sealed record StartEvidence(AttemptEvidence? Evidence, EvidenceStart? Start, ReferenceReport? Report = null, string? Problem = null);
