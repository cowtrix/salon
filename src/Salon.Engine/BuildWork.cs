using System.Collections.Concurrent;
using Salon.Core;
using Salon.SourceControl;

namespace Salon.Engine;

/// <summary>The build that asks: the name it goes by, and the whole hash of the commit it was made from.</summary>
public sealed record RunningBuild(string Name, string Commit);

/// <summary>Whether the running build holds the work a human step or a follow-up record is to try.</summary>
public sealed class BuildWork(LandedWork landedWork, RunningBuild build)
{
    /// <summary>
    /// By repository and work: what a commit holds never changes, so each is asked once. Null is that a commit is not
    /// there. A question that failed is not kept.
    /// </summary>
    private readonly ConcurrentDictionary<(string Repository, string Work), bool?> _kept = new();

    /// <summary>The full id of each abbreviated one a record gave, by repository: it is asked of git until it names a commit.</summary>
    private readonly ConcurrentDictionary<(string Repository, string Commit), string> _whole = new();

    /// <summary>The view with each step and part that waits on the person told whether the build holds its work.</summary>
    /// <param name="document">One <see cref="HumanSteps.Ticked"/> gave.</param>
    public PlanView With(IRepository repository, PlanDocument document, PlanState state, PlanView view)
    {
        PlanStepView Told(PlanStepView step) => step with
        {
            Build = step.YourTurn ? Of(repository, document, state, step.Letter) : null,
            Parts = [.. step.Parts.Select(Told)],
        };

        return view with { Steps = [.. view.Steps.Select(Told)] };
    }

    /// <summary>
    /// Null where the step has no landed work and no mend, where the build's commit or one of the work is not in the
    /// repository, and where git fails.
    /// </summary>
    public BuildHolding? Of(IRepository repository, PlanDocument document, PlanState state, string letter) =>
        Holding(repository, HumanSteps.Work(document, state, letter));

    /// <summary>
    /// A follow-up with the line of its record's work, where the record waits on the person to be tried: its commits and
    /// the mend of its latest failure. Nothing is said where there is no such work, where one of it or the build's commit
    /// is not in the repository, and where git fails.
    /// </summary>
    public FollowUp With(IRepository repository, FollowUp followUp)
    {
        if (followUp is not { State: FollowUpState.Ready, Record: { } record })
        {
            return followUp;
        }

        try
        {
            // A record's commits may be abbreviated, and only a full id is found in what lies behind the build.
            string?[] work = [.. record.Commits.Append(followUp.Mend?.Commit).OfType<string>().Select(commit => Whole(repository, commit))];
            return work.Any(commit => commit is null) ? followUp : followUp with { Build = Holding(repository, [.. work.OfType<string>()]) };
        }
        catch (SourceControlException)
        {
            return followUp;
        }
    }

    private string? Whole(IRepository repository, string commit)
    {
        if (commit.Length == 40)
        {
            return commit;
        }

        var key = (repository.MainRootFolder, commit);
        if (_whole.TryGetValue(key, out var known))
        {
            return known;
        }

        var found = repository.ResolveCommit(commit);
        if (found is not null)
        {
            _whole[key] = found;
        }

        return found;
    }

    private BuildHolding? Holding(IRepository repository, IReadOnlyList<string> work)
    {
        if (work.Count == 0)
        {
            return null;
        }

        var key = (repository.MainRootFolder, string.Join(' ', work.Order(StringComparer.Ordinal)));
        if (!_kept.TryGetValue(key, out var holds))
        {
            try
            {
                // LandedWork passes over a tip that is not there, and would then find nothing in it.
                string[] asked = [.. work.Append(build.Commit).Distinct()];
                var present = repository.Present(asked);
                if (asked.All(present.Contains))
                {
                    var judged = landedWork.Judge(repository, work, build.Commit);
                    if (judged.Values.Any(found => found is null))
                    {
                        return null;
                    }

                    holds = judged.Values.All(found => found is true);
                }

                _kept[key] = holds;
            }
            catch (SourceControlException)
            {
                return null;
            }
        }

        return holds is { } known ? new BuildHolding(build.Name, known) : null;
    }
}
