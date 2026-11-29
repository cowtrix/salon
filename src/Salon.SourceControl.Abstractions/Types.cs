namespace Salon.SourceControl;

/// <summary>
/// What an operation of source control could not do: a folder that is in no repository, a commit or branch
/// that is not there, a branch that is not where it was expected, or a repository that cannot be read.
/// Each member of the contract says which of these it throws this for, and which it reports otherwise.
/// </summary>
public sealed class SourceControlException(string message) : Exception(message);

/// <summary>A name and an email: who a commit is made by.</summary>
public sealed record Signature(string Name, string Email);

/// <summary>What a commit says of itself. <see cref="Parents"/> are commit ids, none for a first commit.</summary>
public sealed record CommitInfo(IReadOnlyList<string> Parents, Signature Author, string Subject);

/// <summary>
/// A working copy of a commit in a folder of its own, made by <see cref="IRepository.AddWorkingCopy"/>.
/// <see cref="Folder"/> is where it is. <see cref="Token"/> is what the implementation recorded when it was made, so that
/// nothing written into the folder afterwards can redirect later operations; callers keep it and pass it back whole.
/// </summary>
public sealed record WorkingCopy(string Folder, string Token);
