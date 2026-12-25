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
<<<<<<< 7f4f8f7eb9dc5b1b4fb2d573794cd8888ae2871e
    ISearchFiguresFeed? searchFigures = null)
{
    public ISearchFiguresFeed? SearchFigures => searchFigures;
=======
    bool paired = false)
{
    /// <summary>
    /// Whether the page is a paired device's. What it is given here then refuses the moves that are made at the
    /// machine, and it is offered no control for one.
    /// </summary>
    public bool Paired => paired;
>>>>>>> e3b1917a6d5559aca1fe77097427a44583f0d399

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
