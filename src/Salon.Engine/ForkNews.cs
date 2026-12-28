using System.Text.Json;
using Salon.Core;
using Salon.SourceControl;

namespace Salon.Engine;

/// <summary>
/// Tells the Desk and the Specialists of one repository's checkout that work an open fork is about has landed or ended,
/// once for each fork and address. News of advice gives no turn. It withdraws one kind of fork: a fork that holds work,
/// once all of it has ended, unless it also says in words what waits. It writes their conversations and a Specialist's
/// inbox alone.
/// </summary>
public sealed class ForkNews(
    string dataFolder, string repository, string repositoryRoot, ProposalWaits waits, SpecialistEvents events, ISourceControl sourceControl, TimeProvider time)
{
    /// <summary>The tools' parameter for what a fork is about.</summary>
    public const string About = "about";

    /// <summary>The tools' parameter for the work that waits on a fork's answer.</summary>
    public const string Holds = "holds";

    /// <summary>
    /// The addresses a fork is to record, from what an agent gave, or why one is refused: each must be work that salon
    /// can find, and so judge when it ends. Work to be held must not have ended.
    /// </summary>
    /// <param name="parameter"><see cref="About"/> or <see cref="Holds"/>, which a refusal names.</param>
    /// <param name="given">The addresses, apart by commas or spaces.</param>
    /// <param name="desk">The Desk's conversation, whole.</param>
    /// <param name="told">The conversation of whoever asks, as this checkout is told it.</param>
    public static (IReadOnlyList<string> Read, string? Refusal) Named(
        ProposalWaits waits, string parameter, string given, ConversationState desk, ConversationState told, string? checkout)
    {
        var named = new List<string>();
        foreach (var word in given.Split([',', ';', ' ', '\r', '\n', '\t'], StringSplitOptions.RemoveEmptyEntries))
        {
            if (Addresses.ParseAfter(word) is not { } read)
            {
                return ([], $"`{parameter}` takes the addresses of tasks, plans, plan steps and proposals, and {Desk.Brief(word)} is none.");
            }

            var address = read.ToString();
            var refused = parameter == Holds ? $"{address} cannot be held" : $"{address} cannot be what this is about";
            if (read.Thing.Kind == Addresses.Proposal
                && desk.Proposals.Any(p => Addresses.Parse(p.Asked.Id) == read.Thing)
                && !desk.ToldTo(checkout).Proposals.Any(p => Addresses.Parse(p.Asked.Id) == read.Thing))
            {
                return ([], $"{refused}: it is a proposal of another checkout's Desk, which you cannot see.");
            }

            var state = waits.StateOfAbout(address, told.Proposals);
            if (state.Standing == AwaitedStanding.Unknown)
            {
                return ([], $"{refused}. {state.Reason}");
            }

            if (parameter == Holds && state.Standing is AwaitedStanding.Done or AwaitedStanding.EndedUnmerged)
            {
                return ([], $"{refused}, as its work has {(state.Standing == AwaitedStanding.Done ? "landed" : "ended")}: {state.Reason}");
            }

            if (!named.Contains(address))
            {
                named.Add(address);
            }
        }

        return (named, null);
    }

    /// <summary>
    /// The fork with the work it names recorded, or why an address is refused. One that names no work to hold, and says
    /// of none that it waits, is advice.
    /// </summary>
    /// <param name="put">With its words, and among them <see cref="ForkPut.Blocks"/>.</param>
    /// <param name="about">As <see cref="Named"/> takes it, and <paramref name="holds"/> the same.</param>
    public static (ForkPut? Put, string? Refusal) Naming(
        ProposalWaits waits, ForkPut put, string about, string holds, ConversationState desk, ConversationState told, string? checkout)
    {
        var (spoken, unfound) = Named(waits, About, about, desk, told, checkout);
        if (unfound is not null)
        {
            return (null, unfound);
        }

        var (held, unheld) = Named(waits, Holds, holds, desk, told, checkout);
        return unheld is not null
            ? (null, unheld)
            : (put with { About = spoken, Holds = held, Advice = held.Count == 0 && put.Blocks.Length == 0 }, null);
    }

    /// <summary>What a tool's answer adds for a fork that was recorded as advice.</summary>
    public const string AdviceNote = " It names no work that waits, so it is shown to them as advice.";

    /// <summary>Returns how many ends were told and forks withdrawn.</summary>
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
        SayUntold(folder, conversation, scoped);
        var told = 0;
        foreach (var fork in scoped.Forks.Where(fork => fork.Open))
        {
            // Closed before anything is told of it, so that no turn is given on a fork that is then withdrawn.
            var spent = Unread(() => Ended(specialist, scoped.Proposals, fork.Put));
            if (spent is not null && fork.Put.Blocks.Length == 0)
            {
                if (Unread(() => Close(folder, fork, spent)) is true)
                {
                    told++;
                }

                continue;
            }

            // One that says in words what waits is kept, and told of what it held as of what it is about.
            foreach (var address in spent is null ? fork.Put.About : fork.Put.About.Union(fork.Put.Holds))
            {
                var key = $"{(fork.Put.Advice ? Escalations.AdviceKeys : Escalations.ForkKeys)}{fork.Put.Id}:{address}";
                if (!conversation.Told.ContainsKey(key) && Unread(() => Tell(folder, specialist, scoped.Proposals, fork.Put, address, key)) is true)
                {
                    told++;
                }
            }
        }

        return told;
    }

    /// <summary>
    /// Says again the answer of a fork that holds work, where the turn it fell under was kept from it while another
    /// checkout held the repository's key: the work would else be held for good.
    /// </summary>
    private void SayUntold(string folder, ConversationState conversation, ConversationState scoped)
    {
        foreach (var fork in scoped.Forks.Where(fork => fork is { Answer: not null, Withdrawn: false, Put.Holds.Count: > 0 }))
        {
            if (conversation.Untold.Contains(ForkHolds.AnswerLine(conversation, fork)))
            {
                Unread(() =>
                {
                    var host = new ConversationHost(null, time);
                    var settings = new ConversationSettings(folder, repositoryRoot, "", "");
                    var line = host.Say(settings, ConversationState.Salon, Desk.ForkAnswerLine(fork.Put, fork.Answer!), tells: fork.Put.Id);
                    host.Record(settings, new OwnerTold { Key = ForkHolds.SaidAgain(fork.Put.Id), Line = line });
                    return true;
                });
            }
        }
    }

    /// <summary>
    /// What a fork holds, each with how it ended, where all of it has; null where it holds nothing or any of it has not.
    /// Work that cannot be judged has not ended.
    /// </summary>
    private string? Ended(string? specialist, IReadOnlyList<Proposal> own, ForkPut fork)
    {
        var ends = new List<string>();
        foreach (var address in fork.Holds)
        {
            var standing = waits.StateOfAbout(address, specialist is null ? [] : own).Standing;
            if (standing is not (AwaitedStanding.Done or AwaitedStanding.EndedUnmerged))
            {
                return null;
            }

            ends.Add($"{address} {(standing == AwaitedStanding.Done ? "landed" : "ended")}");
        }

        return ends.Count == 0 ? null : string.Join(", ", ends);
    }

    /// <summary>Withdraws the fork as salon, unless it has been answered or withdrawn since it was read.</summary>
    private bool Close(string folder, Fork fork, string ended)
    {
        var id = fork.Put.Id;
        var reason = $"everything it held has ended: {ended}";
        return new ConversationHost(null, time).RecordIf(
            new ConversationSettings(folder, repositoryRoot, "", ""),
            state => state.Forks.Any(f => f.Put.Id == id && f.Open),
            new ForkWithdrawn { Id = id, By = ForkWithdrawn.Salon, Reason = reason },
            (ConversationState.Salon, $"Salon withdrew your {(fork.IsQuestion ? "question" : "fork")} {id}, as {reason}."));
    }

    private bool Tell(string folder, string? specialist, IReadOnlyList<Proposal> own, ForkPut fork, string address, string key)
    {
        var state = waits.StateOfAbout(address, specialist is null ? [] : own);
        if (state.Standing is not (AwaitedStanding.Done or AwaitedStanding.EndedUnmerged))
        {
            return false;
        }

        var landed = state.Standing == AwaitedStanding.Done;
        // A Specialist may hear of a task's end from a wait or from its own tasks too.
        if (specialist is not null && waits.TaskOf(address, own) is { } task)
        {
            var repo = SourceRepositories.Open(sourceControl, repositoryRoot);
            var end = SpecialistInbox.End(task, landed);
            if (!(fork.Advice ? events.AdviceTells(repo, specialist, task, end) : events.ForkTells(repo, specialist, end)))
            {
                return false;
            }
        }

        var host = new ConversationHost(null, time);
        var settings = new ConversationSettings(folder, repositoryRoot, "", "");
        var line = host.Say(
            settings, ConversationState.Salon,
            $"Your open fork {fork.Id} is about {address}, and that work has {(landed ? "landed" : "ended")}: {state.Reason} Withdraw it with a reason, or keep it.");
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
