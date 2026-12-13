using Salon.SourceControl;

namespace Salon.Core.Tests.SourceControl;

/// <summary>
/// What an implementation of source control gives the contract suite so that it can be held to the contract: a way to
/// make a repository and the few things the contract itself cannot do. One fixture per test; <see cref="IDisposable.Dispose"/>
/// removes every folder it made.
/// </summary>
public interface ISourceControlFixture : IDisposable
{
    /// <summary>The implementation under test. The same object for every repository the fixture makes.</summary>
    ISourceControl SourceControl { get; }

    /// <summary>The name of the branch a repository is made with, checked out.</summary>
    string FirstBranch { get; }

    /// <summary>A path under the fixture's own temp folder that does not exist yet, different each call. The folder is not made.</summary>
    string NewFolder(string name);

    /// <summary>
    /// Makes a repository in a new folder of the fixture, holding exactly <paramref name="files"/> (paths from the top with
    /// forward slashes) as its first commit, by <paramref name="author"/>, on <see cref="FirstBranch"/>, with that checked out
    /// in the folder. Returns the folder.
    /// </summary>
    string MakeRepository(IReadOnlyDictionary<string, string> files, Signature author);

    /// <summary>Configures the name the person has for their own commits in the repository made in <paramref name="repositoryFolder"/>.</summary>
    void ConfigureUserName(string repositoryFolder, string name);

    /// <summary>Configures who the person's own commits are by in the repository made in <paramref name="repositoryFolder"/>.</summary>
    void ConfigurePerson(string repositoryFolder, Signature person);

    /// <summary>Stages files of a checkout (the main one or a working copy) as they are on disk, a deletion included, as no member of the contract can.</summary>
    void Stage(string checkoutFolder, params string[] paths);

    /// <summary>Begins merging a commit into a checkout and stops before the commit, with the conflicts, if any, left to be settled.</summary>
    void BeginMerge(string checkoutFolder, string commit);

    /// <summary>
    /// Makes a commit on top of <paramref name="parent"/> with the files it has, the message as given and that author,
    /// as no member of the contract can. No branch moves. Returns its id. The commit is made at <paramref name="at"/>,
    /// or now where none is given.
    /// </summary>
    string CommitByHand(string repositoryFolder, string parent, string message, Signature author, DateTimeOffset? at = null);

    /// <summary>
    /// Leaves the main checkout of the repository made in <paramref name="repositoryFolder"/> in the middle of something
    /// (a merge that stopped, say), so that the suite can see <see cref="IRepository.UnderWay"/> and what is refused then.
    /// The contract has no way to do it.
    /// </summary>
    void LeaveUnderWay(string repositoryFolder);

    /// <summary>Damages the repository made in <paramref name="repositoryFolder"/> so that it cannot be opened.</summary>
    void Break(string repositoryFolder);

    /// <summary>
    /// The environment variables, each with a value, that would point a command started elsewhere at the repository
    /// made in <paramref name="repositoryFolder"/>. Empty where the implementation is found by no command.
    /// </summary>
    IReadOnlyDictionary<string, string> PointingAt(string repositoryFolder);

    /// <summary>
    /// What a command started in <paramref name="folder"/> with those environment variables says of the repository
    /// and checkout it is in: the same text for the same ones.
    /// </summary>
    string AnswerIn(string folder, IReadOnlyDictionary<string, string> environment);

    /// <summary>
    /// Called after the suite moved the checked-out branch (<see cref="IRepository.AdvanceBranch"/>) and wrote the new commit's
    /// files into the main checkout by hand, so that an implementation that keeps its own record of what the checkout holds
    /// (an index) can bring it in line. The contract does not say that moving a branch updates the checkout. Nothing by default.
    /// </summary>
    void SettleCheckout(string repositoryFolder)
    {
    }
}
