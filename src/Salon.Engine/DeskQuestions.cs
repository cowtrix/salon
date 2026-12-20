using System.Text.Json;
using Salon.Core;
using Salon.SourceControl;

namespace Salon.Engine;

/// <summary>A question about a quoted passage, taken into its repository's Desk conversation and told to that Desk.</summary>
public sealed class DeskQuestions(IRepositorySource repositories, ISourceControl sourceControl, TimeProvider time, string dataFolder)
{
    /// <summary>
    /// Appends the question where the landing still shows the reference's record. Null where it was appended, else
    /// why nothing was, in words the page shows. The check and the append are one act: the locks are taken in the
    /// order list of repositories, plan's log, conversation's log, and all are released on return. No turn is given.
    /// </summary>
    public string? Accept(QuoteReference about, string question)
    {
        if (string.IsNullOrWhiteSpace(question))
        {
            return "Say something.";
        }

        try
        {
            return repositories.Holding(listing => Accept(listing, about, question.Trim()));
        }
        // Json gives NotSupportedException for a line that names no kind of event.
        catch (Exception e) when (e is RepositoryListException or IOException or UnauthorizedAccessException or JsonException or NotSupportedException or ArgumentException or SalonSetupException)
        {
            return $"Not sent. {e.Message}";
        }
    }

    /// <summary>The settings of that repository's Desk turns, which tell a question only to the checkout it was asked of.</summary>
    /// <param name="root">The checkout the Desk reads.</param>
    public ConversationSettings Delivering(ConversationSettings desk, string repository, string root)
    {
        var sources = new GateSources(repositories, sourceControl);
        return desk with
        {
            Checkout = () => Holder(repository, root),
            Evidence = about =>
            {
                var (read, origins) = sources.ForTelling(about);
                return QuoteSources.Evidence(about, read, origins);
            },
        };
    }

    /// <summary>The checkout at <paramref name="root"/>, while it holds the repository's key; null where it does not, or that cannot be told.</summary>
    public string? Holder(string repository, string root)
    {
        var own = GateSources.CheckoutOf(root);
        try
        {
            return repositories.Read().FirstOrDefault(r => r.Key == repository) is { } listed && GateSources.CheckoutOf(listed.Path) == own ? own : null;
        }
        catch (RepositoryListException)
        {
            return null;
        }
    }

    private string? Accept(IReadOnlyList<ListedRepository> listing, QuoteReference about, string question)
    {
        if (listing.FirstOrDefault(r => r.Key == about.Repository) is not { } listed)
        {
            return QuoteSources.NotSent(QuoteRefusal.UnknownRepository);
        }

        if (GateSources.CheckoutOf(listed.Path) != about.Checkout)
        {
            return QuoteSources.NotSent(QuoteRefusal.OtherCheckout);
        }

        // The address names a folder, so one that is not a plan's as written is not looked for.
        if (about.Plan.Kind != Addresses.Plan || Addresses.Parse(about.Plan.ToString()) != about.Plan)
        {
            return QuoteSources.NotSent(QuoteRefusal.NoRecord);
        }

        QuoteRefusal? refused = null;
        var read = false;
        try
        {
            var log = new PlanLog(listed.Path, about.Plan);
            log.Append(time, _ =>
            {
                // Read again for the identity of the very events judged.
                var (identity, events) = log.ReadIdentified();
                var state = PlanState.Fold(events);
                read = true;
                refused = QuoteSources.ForSending(state, identity, Tip(listed.Path, state.Branch), about).Refusal;
                if (refused is null)
                {
                    var desk = new ConversationSettings(DeskRoom.Folder(dataFolder, listed.Key), listed.Path, "", "");
                    new ConversationHost(provider: null, time).Say(desk, ConversationState.Human, question, about);
                }

                // The plan's log is held for the check, and nothing is written to it.
                return null;
            });
        }
        // A line that cannot be parsed, whose own message names neither the log nor the case.
        catch (Exception e) when (!read && e is JsonException or NotSupportedException or ArgumentException)
        {
            refused = QuoteRefusal.Unreadable;
        }

        return refused is { } why ? QuoteSources.NotSent(why) : null;
    }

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
