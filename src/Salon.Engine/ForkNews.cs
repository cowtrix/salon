using System.Text.Json;
using Salon.Core;
using Salon.SourceControl;

namespace Salon.Engine;

/// <summary>
/// Tells the Desk and the Specialists of one repository's checkout that work an open fork is about has landed or ended,
/// once for each fork and address. It closes nothing, and writes their conversations and a Specialist's inbox alone.
/// </summary>
public sealed class ForkNews(
    string dataFolder, string repository, string repositoryRoot, ProposalWaits waits, SpecialistEvents events, ISourceControl sourceControl, TimeProvider time)
{
    /// <summary>
    /// What a fork is to be recorded as about, from the addresses an agent gave, or why one is refused: each must be
    /// work that salon can find, and so judge when it ends.
    /// </summary>
    /// <param name="given">The addresses, apart by commas or spaces.</param>
    /// <param name="desk">The Desk's conversation, whole.</param>
    /// <param name="told">The conversation of whoever asks, as this checkout is told it.</param>
    public static (IReadOnlyList<string> About, string? Refusal) About(
        ProposalWaits waits, string given, ConversationState desk, ConversationState told, string? checkout)
    {
        var about = new List<string>();
        foreach (var word in given.Split([',', ';', ' ', '\r', '\n', '\t'], StringSplitOptions.RemoveEmptyEntries))
        {
            if (Addresses.ParseAfter(word) is not { } read)
            {
                return ([], $"`about` takes the addresses of tasks, plans, plan steps and proposals, and {Desk.Brief(word)} is none.");
            }

            var address = read.ToString();
            if (read.Thing.Kind == Addresses.Proposal
                && desk.Proposals.Any(p => Addresses.Parse(p.Asked.Id) == read.Thing)
                && !desk.ToldTo(checkout).Proposals.Any(p => Addresses.Parse(p.Asked.Id) == read.Thing))
            {
                return ([], $"{address} cannot be what this is about: it is a proposal of another checkout's Desk, which you cannot see.");
            }

            if (waits.StateOfAbout(address, told.Proposals) is { Standing: AwaitedStanding.Unknown } unknown)
            {
                return ([], $"{address} cannot be what this is about. {unknown.Reason}");
            }

            if (!about.Contains(address))
            {
                about.Add(address);
            }
        }

        return (about, null);
    }

    /// <summary>Returns how many ends were told.</summary>
    public int Tell()
    {
        var checkout = GateSources.CheckoutOf(repositoryRoot);
        var told = TellIn(DeskRoom.Folder(dataFolder, repository), checkout, specialist: null);
        foreach (var folder in SpecialistRoom.Folders(dataFolder, repository))
        {
            told += TellIn(folder, checkout, Path.GetFileName(folder));
        }

        return told;
    }

    /// <param name="specialist">The Specialist whose conversation this is; null for the Desk's.</param>
    private int TellIn(string folder, string? checkout, string? specialist)
    {
        if (Unread(() => ConversationHost.Read(folder)) is not { } conversation)
        {
            return 0;
        }

        var scoped = conversation.ToldTo(checkout);
        var told = 0;
        foreach (var fork in scoped.Forks.Where(fork => fork.Open))
        {
            foreach (var address in fork.Put.About)
            {
                var key = $"{Escalations.ForkKeys}{fork.Put.Id}:{address}";
                if (!conversation.Told.ContainsKey(key) && Unread(() => Tell(folder, specialist, scoped.Proposals, fork.Put.Id, address, key)) is true)
                {
                    told++;
                }
            }
        }

        return told;
    }

    private bool Tell(string folder, string? specialist, IReadOnlyList<Proposal> own, string fork, string address, string key)
    {
        var state = waits.StateOfAbout(address, specialist is null ? [] : own);
        if (state.Standing is not (AwaitedStanding.Done or AwaitedStanding.EndedUnmerged))
        {
            return false;
        }

        var landed = state.Standing == AwaitedStanding.Done;
        // A Specialist may hear of a task's end from a wait or from its own tasks too.
        if (specialist is not null && waits.TaskOf(address, own) is { } task
            && !events.ForkTells(SourceRepositories.Open(sourceControl, repositoryRoot), specialist, SpecialistInbox.End(task, landed)))
        {
            return false;
        }

        var host = new ConversationHost(null, time);
        var settings = new ConversationSettings(folder, repositoryRoot, "", "");
        var line = host.Say(
            settings, ConversationState.Salon,
            $"Your open fork {fork} is about {address}, and that work has {(landed ? "landed" : "ended")}: {state.Reason} Withdraw it with a reason, or keep it.");
        host.Record(settings, new OwnerTold { Key = key, Line = line });
        return true;
    }

    /// <summary>What cannot be read or written tells nothing, and keeps no other fork from being told of.</summary>
    private static T? Unread<T>(Func<T> read)
    {
        try
        {
            return read();
        }
        catch (Exception e) when (e is SalonSetupException or CatalogueException or SourceControlException or IOException or UnauthorizedAccessException or JsonException or ArgumentException)
        {
            return default;
        }
    }
}
