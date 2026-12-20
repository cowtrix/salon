namespace Salon.Core;

/// <summary>
/// The evidence of one recorded start, or why it cannot be shown. Another start or attempt never stands in for it.
/// </summary>
/// <param name="Evidence">Set with <paramref name="Start"/>, which is the start named and no other of its attempt.</param>
/// <param name="Report">Why the reference gives no record.</param>
/// <param name="Problem">Why a record that was found gives no evidence.</param>
public sealed record StartEvidence(AttemptEvidence? Evidence, EvidenceStart? Start, ReferenceReport? Report = null, string? Problem = null);

/// <summary>Where a quotation of a landing came from, as the page shows it.</summary>
/// <param name="Lost">Recorded origins that do not resolve, shown beside those that do.</param>
/// <param name="Why">Why there is no origin and none recorded to report, in words the page shows.</param>
public sealed record QuoteEvidence(IReadOnlyList<OriginEvidence> Origins, IReadOnlyList<LostOrigin> Lost, string? Why = null);

/// <summary>An origin of a quotation, and the evidence of the start that its finish ended.</summary>
public sealed record OriginEvidence(QuoteOrigin Origin, StartEvidence Read);
