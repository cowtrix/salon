using Salon.Core;
using Salon.SourceControl;

namespace Salon.Engine;

/// <summary>
/// Sets the libraries' branches (<see cref="IRepository.SetLibraryBranches"/>) once a branch of the repository has moved,
/// or as a task starts from it. A branch that is not set stops nothing: it is recorded, and its reason answered.
/// </summary>
internal static class LibraryBranches
{
    /// <summary>For a task of no plan, each reason recorded in the task's log by <paramref name="record"/>.</summary>
    public static void OfTask(IRepository repository, string branch, Action<TaskEvent> record) =>
        Set(repository, branch, left => record(new LibraryBranchLeft { Path = left.Path, Branch = branch, Reason = left.Why }));

    /// <summary>For a plan's landing into <paramref name="branch"/>, each reason recorded in the plan's log.</summary>
    public static IReadOnlyList<string> OfLanding(IRepository repository, PlanLog log, TimeProvider time, string branch) =>
        Set(repository, branch, left => log.Append(time, _ => new LandingLibraryLeft { Path = left.Path, Branch = branch, Reason = left.Why }));

    // What the caller recorded before stands whatever fails here, so no failure leaves: one that did would be taken for
    // a failure of the merge.
    private static IReadOnlyList<string> Set(IRepository repository, string branch, Action<LibraryBranchNotSet> record)
    {
        var reasons = new List<string>();
        try
        {
            foreach (var left in repository.SetLibraryBranches(branch))
            {
                reasons.Add(left.Why);
                record(left);
            }
        }
        catch (Exception e) when (e is GitException or SourceControlException or SalonSetupException or IOException or UnauthorizedAccessException)
        {
        }

        return reasons;
    }
}
