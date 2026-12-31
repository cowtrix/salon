using Salon.Core;
using Salon.UI;

namespace Salon.Host;

/// <summary>
/// Runs each command off the caller's thread, and after one that changes the list or a task asks for them to be read
/// again. The answer does not wait for that reading, so a page may have it a moment before what it changed.
/// Workflows are given as <paramref name="workflows"/> holds them. What is said to a board, and a post withdrawn
/// from it, go to <paramref name="desk"/>, which keeps the boards; null where the server has none.
/// </summary>
internal sealed class FreshCommands(ITaskCommands inner, FolderTaskFeed feed, WorkflowFeed workflows, IPlanMoves? moves, DeskFeed? desk) : ITaskCommands
{
    public IReadOnlyList<string> Workflows(string repository) => workflows.Of(repository);

    public event Action? WorkflowsChanged
    {
        add => workflows.Changed += value;
        remove => workflows.Changed -= value;
    }

    public Task<CommandOutcome> StartAsync(string repository, string description, string workflow, long? budget) =>
        FreshAsync(() => inner.StartAsync(repository, description, workflow, budget));

    public Task<CommandOutcome> DecideAsync(string repository, string taskId, bool approve, string reason, long? gate = null) =>
        FreshAsync(() => inner.DecideAsync(repository, taskId, approve, reason, gate));

    public Task<CommandOutcome> InterveneAsync(string repository, string taskId, Intervention what, string note = "", long tokens = 0, long? gate = null) =>
        FreshAsync(() => inner.InterveneAsync(repository, taskId, what, note, tokens, gate));

    public Task<CommandOutcome> RetryAfterAsync(string repository, string taskId, string after, string note = "") =>
        FreshAsync(() => inner.RetryAfterAsync(repository, taskId, after, note));

    public Task<CommandOutcome> AnswerQuestionAsync(string repository, string taskId, long question, string text, string? option = null, bool withdraw = false) =>
        FreshAsync(() => inner.AnswerQuestionAsync(repository, taskId, question, text, option, withdraw));

    public Task<CommandOutcome> AddRepositoryAsync(string path) => FreshAsync(() => inner.AddRepositoryAsync(path));

    public Task<CommandOutcome> RemoveRepositoryAsync(string repository) => FreshAsync(() => inner.RemoveRepositoryAsync(repository));

    public Task<CommandOutcome> SendAsync(string nodeId, string text) =>
        desk?.Board(nodeId) is not null ? Task.Run(() => desk.Post(nodeId, text)) : Task.Run(() => inner.SendAsync(nodeId, text));

    public Task<CommandOutcome> HandOverAsync(string nodeId, string keep) => Task.Run(() => inner.HandOverAsync(nodeId, keep));

    public Task<CommandOutcome> SendDraftAsync(string nodeId, string draftId, string text) =>
        FreshAsync(() => inner.SendDraftAsync(nodeId, draftId, text));

    public Task<CommandOutcome> DismissDraftAsync(string nodeId, string draftId) =>
        Task.Run(() => inner.DismissDraftAsync(nodeId, draftId));

    public Task<CommandOutcome> ReturnDraftAsync(string nodeId, string draftId, string text) =>
        Task.Run(() => inner.ReturnDraftAsync(nodeId, draftId, text));

    public Task<CommandOutcome> AskDeskAsync(Salon.Core.QuoteReference about, string question) =>
        Task.Run(() => inner.AskDeskAsync(about, question));

    public Task<CommandOutcome> WithdrawPostAsync(string nodeId, long post) => desk is null
        ? Task.FromResult(new CommandOutcome(false, "This server cannot do that."))
        : Task.Run(() => desk.Withdraw(nodeId, post));

    /// <summary>
    /// An answer to a plan's choice in its owner's conversation is the move <c>salon plan answer</c> makes, and one to a
    /// question in a task's conversation is the one <c>salon answer</c> makes; any other goes to the commands.
    /// </summary>
    public Task<CommandOutcome> AnswerAsync(string nodeId, string itemId, string? option, string? text)
    {
        if (feed.Tasks.FirstOrDefault(t => WorldView.TaskNodeId(t.Repository, t.TaskId) == nodeId) is { } task)
        {
            return itemId.Length > 1 && itemId[0] == 'q' && long.TryParse(itemId.AsSpan(1), out var question)
                ? AnswerQuestionAsync(task.Repository, task.TaskId, question, text ?? "", option == Widgets.Withdraw ? null : option, option == Widgets.Withdraw)
                : Task.FromResult(new CommandOutcome(false, "That cannot be answered here."));
        }

        var slash = nodeId.LastIndexOf('/');
        if (slash > 0 && Addresses.Parse(nodeId[(slash + 1)..]) is { Kind: Addresses.Plan } plan && WorldView.PlanNodeId(nodeId[..nodeId.IndexOf('/', StringComparison.Ordinal)], plan) == nodeId)
        {
            var letter = itemId.StartsWith(plan.ToString(), StringComparison.Ordinal) ? itemId[plan.ToString().Length..] : "";
            return moves is null || letter.Length == 0
                ? Task.FromResult(new CommandOutcome(false, "That cannot be answered here."))
                : moves.AnswerChoiceAsync(nodeId[..nodeId.IndexOf('/', StringComparison.Ordinal)], plan, letter, option, text);
        }

        return Task.Run(() => inner.AnswerAsync(nodeId, itemId, option, text));
    }

    public Task<CommandOutcome> ArchiveAsync(string repository, string taskId, bool archive)
    {
        if (feed.Find(repository, taskId) is not { } task)
        {
            return Task.FromResult(new CommandOutcome(false, $"There is no task '{taskId}' in a repository '{repository}'."));
        }

        return archive && !ITaskCommands.MayArchive(task)
            ? Task.FromResult(new CommandOutcome(false, ITaskCommands.ArchiveRefusal(task)))
            : FreshAsync(() => inner.ArchiveAsync(repository, taskId, archive));
    }

    private async Task<CommandOutcome> FreshAsync(Func<Task<CommandOutcome>> command)
    {
        var outcome = await Task.Run(command);
        feed.RequestRefresh();
        return outcome;
    }
}
