namespace Salon.Core;

/// <summary>The tools that read the branch of a plan or of a task at its tip.</summary>
public static class BranchTools
{
    public const string Files = "branch_files";
    public const string Read = "branch_read";
    public const string Search = "branch_search";

    public static IReadOnlyList<string> All { get; } = [Files, Read, Search];
}
