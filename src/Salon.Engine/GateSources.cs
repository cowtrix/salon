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
        Resolve(reference, (log, tip) => QuoteSources.ForSending(PlanState.Fold(log), tip(), reference));

    /// <inheritdoc cref="QuoteSources.ForReading"/>
    public QuoteResolution ForReading(QuoteReference reference) =>
        Resolve(reference, (log, tip) => QuoteSources.ForReading(log, tip(), reference));

    /// <summary>What the recorded passage is from, without asking git how it stands; null where it cannot be read.</summary>
    public string? SourceOf(QuoteReference reference) =>
        Resolve(reference, (log, _) => QuoteSources.ForReading(log, null, reference)).Passage?.Source;

    private QuoteResolution Resolve(QuoteReference reference, Func<IReadOnlyList<PlanEvent>, Func<string?>, QuoteResolution> resolve)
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

            var log = new PlanLog(listed.Path, reference.Plan).Read();
            return resolve(log, () => Tip(listed.Path, PlanState.Fold(log).Branch));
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
