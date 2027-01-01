namespace Salon.UI;

/// <summary>
/// What a server may not have, each null where the server registers none. The defaults are what lets the container
/// build this where a service is missing.
/// </summary>
public sealed class OptionalParts(
    ITaskCommands? commands = null,
    IPlanMoves? moves = null,
    IFolders? folders = null,
    IWorldFeed? world = null,
    IUsageFeed? usage = null,
    ISpendingCommands? spending = null,
    IUnchangedPassFeed? passes = null,
    IFrictionFeed? friction = null,
    IMachineFeed? machine = null,
    IPageClock? clock = null,
    PageBuild? build = null,
    WorldSession? session = null,
    ISpecialistCommands? specialists = null,
    IPauseCommands? pauses = null,
    ISearchFiguresFeed? searchFigures = null,
    IFeedback? feedback = null,
    bool paired = false,
    IPhoneNotices? notices = null,
    ITaskFeed? tasks = null)
{
    /// <summary>For what is drawn also where there is no feed, as a text's Markdown is, and links only where there is one.</summary>
    public ITaskFeed? Tasks => tasks;

    /// <summary>A paired device's own notices; null on the machine's page and on a server that sends none.</summary>
    public IPhoneNotices? Notices => notices;

    /// <summary>
    /// Whether the page is a paired device's. What it is given here then refuses the moves that are made at the
    /// machine, and it is offered no control for one.
    /// </summary>
    public bool Paired => paired;

    public ISearchFiguresFeed? SearchFigures => searchFigures;

    public IFeedback? Feedback => feedback;

    public ISpecialistCommands? Specialists => specialists;

    public IPauseCommands? Pauses => pauses;

    public ITaskCommands? Commands => commands;

    public IPlanMoves? Moves => moves;

    public IFolders? Folders => folders;

    public IWorldFeed? World => world;

    public IUsageFeed? Usage => usage;

    public ISpendingCommands? Spending => spending;

    public IUnchangedPassFeed? Passes => passes;

    public IFrictionFeed? Friction => friction;

    public IMachineFeed? Machine => machine;

    public IPageClock? Clock => clock;

    public PageBuild? Build => build;

    public WorldSession? Session => session;
}
