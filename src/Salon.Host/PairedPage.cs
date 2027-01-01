using System.Security.Claims;
using Salon.Core;
using Salon.UI;
using Salon.UI.World;

namespace Salon.Host;

/// <summary>
/// The page a paired device is given. A move it asks for is refused unless the move is on the list: the wrappers
/// here pass on what is listed and refuse all else before anything is asked of the server's own.
/// </summary>
internal static class PairedPage
{
    public const string Refusal = "That move is made at the machine.";

    private const string Mark = "salon:paired-device";

    /// <summary>The user of a request that a paired device made, set by the server alone.</summary>
    public static ClaimsPrincipal Device(string id) => new(new ClaimsIdentity([new Claim(Mark, id)]));

    /// <summary>The id the sign-in gave the device; null for a page of the machine's own.</summary>
    public static string? Id(ClaimsPrincipal user) => user.FindFirst(Mark)?.Value;

    public static bool Is(ClaimsPrincipal user) => user.HasClaim(claim => claim.Type == Mark);

    public static OptionalParts Limit(OptionalParts own, ITaskFeed feed, IPhoneNotices? notices = null) => new(
        own.Commands is { } commands ? new PairedCommands(commands) : null,
        own.Moves is { } moves ? new PairedPlanMoves(moves, feed) : null,
        own.Folders is null ? null : new PairedFolders(),
        own.World,
        own.Usage,
        own.Spending is null ? null : new PairedSpending(),
        own.Passes,
        own.Friction,
        own.Machine,
        own.Clock,
        own.Build,
        own.Session,
        own.Specialists is { } specialists ? new PairedSpecialists(specialists) : null,
        own.Pauses is { } pauses ? new PairedPauses(pauses) : null,
        own.SearchFigures,
        own.Feedback,
        paired: true,
        notices: notices,
        tasks: own.Tasks);

    private static Task<CommandOutcome> Refused() => Task.FromResult(new CommandOutcome(false, Refusal));

    // A default body in the interface answers for a member left out of a wrapper, so every listed move is
    // written out here.
    private sealed class PairedCommands(ITaskCommands inner) : ITaskCommands
    {
        public event Action? WorkflowsChanged
        {
            add => inner.WorkflowsChanged += value;
            remove => inner.WorkflowsChanged -= value;
        }

        public IReadOnlyList<string> Workflows(string repository) => inner.Workflows(repository);

        public Task<CommandOutcome> StartAsync(string repository, string description, string workflow, long? budget) => Refused();

        public Task<CommandOutcome> DecideAsync(string repository, string taskId, bool approve, string reason, long? gate = null) =>
            inner.DecideAsync(repository, taskId, approve, reason, gate);

        public Task<CommandOutcome> InterveneAsync(string repository, string taskId, Intervention what, string note = "", long tokens = 0, long? gate = null) =>
            what is Intervention.Resume or Intervention.Retry or Intervention.SendBack or Intervention.GiveUp or Intervention.Merge && tokens <= 0
                ? inner.InterveneAsync(repository, taskId, what, note, tokens, gate)
                : Refused();

        public Task<CommandOutcome> RetryAfterAsync(string repository, string taskId, string after, string note = "") =>
            inner.RetryAfterAsync(repository, taskId, after, note);

        public Task<CommandOutcome> AddRepositoryAsync(string path) => Refused();

        public Task<CommandOutcome> RemoveRepositoryAsync(string repository) => Refused();

        public Task<CommandOutcome> GiveDeskTurnAsync(string repository) => Refused();

        public Task<CommandOutcome> SendAsync(string nodeId, string text) => inner.SendAsync(nodeId, text);

        // A hand-over spends one turn and starts no work, as a sent message does.
        public Task<CommandOutcome> HandOverAsync(string nodeId, string keep) => inner.HandOverAsync(nodeId, keep);

        public Task<CommandOutcome> AskDeskAsync(QuoteReference about, string question) => inner.AskDeskAsync(about, question);

        public Task<CommandOutcome> SendDraftAsync(string nodeId, string draftId, string text) => inner.SendDraftAsync(nodeId, draftId, text);

        public Task<CommandOutcome> DismissDraftAsync(string nodeId, string draftId) => inner.DismissDraftAsync(nodeId, draftId);

        public Task<CommandOutcome> ReturnDraftAsync(string nodeId, string draftId, string text) => inner.ReturnDraftAsync(nodeId, draftId, text);

        public Task<CommandOutcome> WithdrawPostAsync(string nodeId, long post) => Refused();

        public Task<CommandOutcome> AnswerAsync(string nodeId, string itemId, string? option, string? text) =>
            inner.AnswerAsync(nodeId, itemId, option, text);

        public Task<CommandOutcome> AnswerQuestionAsync(string repository, string taskId, long question, string text, string? option = null, bool withdraw = false) =>
            inner.AnswerQuestionAsync(repository, taskId, question, text, option, withdraw);

        public Task<CommandOutcome> ArchiveAsync(string repository, string taskId, bool archive) => inner.ArchiveAsync(repository, taskId, archive);
    }

    private sealed class PairedPlanMoves(IPlanMoves inner, ITaskFeed feed) : IPlanMoves
    {
        public Task<CommandOutcome> ApprovePlanAsync(string repository, Address plan, long? budget) =>
            budget is null ? inner.ApprovePlanAsync(repository, plan, budget) : Refused();

        public Task<CommandOutcome> MarkStepDoneAsync(string repository, Address plan, string letter, string note) =>
            inner.MarkStepDoneAsync(repository, plan, letter, note);

        public Task<CommandOutcome> DropStepAsync(string repository, Address plan, string letter, string note) =>
            inner.DropStepAsync(repository, plan, letter, note);

        public Task<CommandOutcome> FailStepAsync(string repository, Address plan, string letter, string note) =>
            inner.FailStepAsync(repository, plan, letter, note);

        public Task<CommandOutcome> MarkFollowUpAsync(string repository, Address followUp, FollowUpMarkKind kind, string note) =>
            inner.MarkFollowUpAsync(repository, followUp, kind, note);

        public Task<CommandOutcome> ApproveLandingAsync(string repository, Address plan, string? shown = null) =>
            inner.ApproveLandingAsync(repository, plan, shown);

        public Task<CommandOutcome> AnswerChoiceAsync(string repository, Address plan, string choice, string? option, string? words) =>
            inner.AnswerChoiceAsync(repository, plan, choice, option, words);

        public Task<CommandOutcome> SendBackLandingAsync(string repository, Address plan, string note, string? shown = null) =>
            inner.SendBackLandingAsync(repository, plan, note, shown);

        public Task<CommandOutcome> RejectLandingAsync(string repository, Address plan, string reason, string? shown = null) =>
            inner.RejectLandingAsync(repository, plan, reason, shown);

        // A change that adds to the plan's budget is one way of raising it; one that cannot be read may be.
        public Task<CommandOutcome> ApproveChangeAsync(string repository, Address plan, int number) =>
            feed.Plans.FirstOrDefault(p => p.Repository == repository && p.Plan.Address == plan)?.Plan.Change is { Budget: <= 0 } change
                && change.Number == number
                    ? inner.ApproveChangeAsync(repository, plan, number)
                    : Refused();

        public Task<CommandOutcome> RejectChangeAsync(string repository, Address plan, int number, string reason) =>
            inner.RejectChangeAsync(repository, plan, number, reason);

        public Task<CommandOutcome> RecheckAsync(string repository, Address plan) => inner.RecheckAsync(repository, plan);

        public Task<CommandOutcome> RecheckAllAsync(string repository, Address plan) => Refused();

        public Task<CommandOutcome> AddPlanBudgetAsync(string repository, Address plan, long tokens) => Refused();

        public Task<CommandOutcome> DeclineAsync(string repository, Address plan, string reason) => inner.DeclineAsync(repository, plan, reason);
    }

    private sealed class PairedPauses(IPauseCommands inner) : IPauseCommands
    {
        public Task<CommandOutcome> PauseAsync(string repository, PauseNode node) => inner.PauseAsync(repository, node);

        public Task<CommandOutcome> ResumeAsync(string repository, PauseNode node) => inner.ResumeAsync(repository, node);

        public Task<CommandOutcome> AbortAsync(string repository, PauseNode node) => inner.AbortAsync(repository, node);
    }

    private sealed class PairedSpecialists(ISpecialistCommands inner) : ISpecialistCommands
    {
        public Task<(SpecialistControlState? State, string? Problem)> LookAsync(string repository, string specialist) =>
            inner.LookAsync(repository, specialist);

        public Task<(ListenerView? View, string? Problem)> ListenersAsync(string repository, string specialist) =>
            inner.ListenersAsync(repository, specialist);

        // These three accept the committed definition's rights and spending cap, as the person decided for a phone.
        public Task<CommandOutcome> ActivateAsync(string repository, string specialist, SpecialistDifference shown) =>
            inner.ActivateAsync(repository, specialist, shown);

        public Task<CommandOutcome> ConfirmAsync(string repository, string specialist, SpecialistDifference shown) =>
            inner.ConfirmAsync(repository, specialist, shown);

        public Task<CommandOutcome> DeclineAsync(string repository, string specialist, SpecialistDifference shown) =>
            inner.DeclineAsync(repository, specialist, shown);

        public Task<CommandOutcome> SetListenerAsync(string repository, string specialist, SpecialistListener listener) => Refused();

        public Task<CommandOutcome> RemoveListenerAsync(string repository, string specialist, string listener) => Refused();

        public Task<CommandOutcome> PromoteAsync(string repository, string specialist, IReadOnlyList<string> listeners) => Refused();

        public Task<(IReadOnlyList<string> Lines, string? Problem)> PreviewAsync(string repository, string specialist, string? since) =>
            Task.FromResult<(IReadOnlyList<string>, string?)>(([], Refusal));

        public Task<CommandOutcome> RetryTurnAsync(string repository, string specialist) => inner.RetryTurnAsync(repository, specialist);

        public Task<CommandOutcome> PauseAsync(string repository, string specialist) => inner.PauseAsync(repository, specialist);

        public Task<CommandOutcome> ResumeAsync(string repository, string specialist) => inner.ResumeAsync(repository, specialist);

        public Task<CommandOutcome> AbortAsync(string repository, string specialist) => inner.AbortAsync(repository, specialist);

        public Task<CommandOutcome> RescanAsync(string repository, string specialist) => Refused();

        public Task<CommandOutcome> ArchiveAsync(string repository, string specialist) => Refused();
    }

    private sealed class PairedSpending : ISpendingCommands
    {
        public Task<string?> AllowAsync(string repository, long tokens) => Task.FromResult<string?>(Refusal);
    }

    private sealed class PairedFolders : IFolders
    {
        public Task<FolderListing> ListAsync(string? path) => Task.FromResult(new FolderListing("", null, [], Problem: Refusal));
    }
}
