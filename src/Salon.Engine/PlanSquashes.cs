using Salon.Core;
using Salon.SourceControl;

namespace Salon.Engine;

/// <summary>
/// What finishes a squashed landing once its commit is on the repository's branch. Ancestry does not show that it
/// got there, so the plan's log records the landing's commits before any branch moves.
/// </summary>
internal static class PlanSquashes
{
    /// <summary>What begins the tag of a squashed landing's stretch, before the plan branch's name.</summary>
    public const string Tags = "salon/landed/";

    /// <summary>Whether a recorded squash is on the repository's branch with its landing not recorded.</summary>
    public static bool CutOff(IRepository repository, PlanState state) =>
        state is { Squashing: { } squash, Into: { } into, Branch: not null }
        && repository.IsAncestor(squash.Commit, repository.ResolveBranch(into));

    /// <summary>
    /// Moves the plan's branch to the join, tags the stretch, and gives the record of the landing. Null, with why,
    /// where the branch cannot be moved. To be called as no other write to the plan can come between.
    /// </summary>
    public static LandingMerged? Finish(IRepository repository, Address plan, PlanState state, out string? blocked)
    {
        blocked = null;
        var squash = state.Squashing!;
        var branch = state.Branch!;
        var at = repository.ResolveBranch(branch);
        var message = CommitLines.Message(CommitKind.Land, $"join gate {squash.Gate}") with { Plan = plan };
        string? moved;
        try
        {
            moved = repository.MergeCommits(at, squash.Join, message);
        }
        catch (UnresolvedLibrariesException e)
        {
            blocked = $"Gate {squash.Gate} has landed, and {branch} is not yet joined to the landing. {e.Message}";
            return null;
        }

        if (moved is null)
        {
            blocked = $"Gate {squash.Gate} has landed, and {branch} at {at} cannot be merged with {squash.Join}, which joins it to the landing.";
            return null;
        }

        if (moved != at)
        {
            if (repository.CheckedOutBranch() == branch)
            {
                blocked = $"Gate {squash.Gate} has landed, and branch {branch} is checked out: salon moves a plan's branch only where no checkout holds it. Switch to {state.Into}.";
                return null;
            }

            repository.AdvanceBranch(branch, moved, at);
        }

        TagStretch(repository, $"{Tags}{branch}", squash.Stretch);
        return new LandingMerged
        {
            Gate = squash.Gate,
            Commit = squash.Commit,
            From = squash.From,
            Stretch = squash.Stretch,
            Join = squash.Join,
            NotTicked = squash.NotTicked,
        };
    }

    /// <summary>
    /// Tags the stretch unless <paramref name="name"/>, or a numbered form of it, tags it already: a landing cut off
    /// after its tag, with an earlier tag of the series deleted since, would otherwise be given a second.
    /// </summary>
    private static void TagStretch(IRepository repository, string name, string stretch)
    {
        bool OfSeries(string tag) => tag == name
            || (tag.StartsWith($"{name}-", StringComparison.Ordinal) && tag[(name.Length + 1)..] is var number && number.Length > 0 && number.All(char.IsAsciiDigit));

        if (!repository.TagsBeginning(name).Any(tag => OfSeries(tag) && repository.ResolveCommit(tag) == stretch))
        {
            repository.Tag(name, stretch);
        }
    }

    /// <summary>
    /// Appends what <paramref name="decide"/> says, a cut-off landing being finished first. Where that cannot be
    /// done, <paramref name="blocked"/> is told why and nothing is decided. The board is told of a landing finished
    /// here. Gives what was recorded of <paramref name="decide"/>'s event; null where nothing was.
    /// </summary>
    public static PlanEvent? AppendAfterLanding(
        this PlanLog log, IRepository repository, TimeProvider time, BoardPosts posts, LookSweep looks, Func<PlanState, PlanEvent?> decide,
        Action<string> blocked)
    {
        while (true)
        {
            LandingMerged? finished = null;
            string? into = null;
            var recorded = log.Append(time, state =>
            {
                if (!CutOff(repository, state))
                {
                    return decide(state);
                }

                into = state.Into;
                finished = Finish(repository, log.Plan, state, out var why);
                if (why is not null)
                {
                    blocked(why);
                }

                return finished;
            });

            if (finished is null)
            {
                return recorded;
            }

            LibraryBranches.OfLanding(repository, log, time, into!);
            posts.Landed(repository, log.Plan, finished);
            looks.Sweep(repository.MainRootFolder);
        }
    }
}
