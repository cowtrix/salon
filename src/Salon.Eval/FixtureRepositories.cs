namespace Salon.Eval;

/// <summary>Makes a folder of fixture files a repository, which the run's source control then opens.</summary>
public interface IFixtureRepositories
{
    /// <summary>Every file in the folder is in the repository's first commit, on the branch that is checked out.</summary>
    void Make(string folder);
}

public sealed class GitFixtureRepositories : IFixtureRepositories
{
    public void Make(string folder)
    {
        Git(folder, "init", "--quiet", "--initial-branch=main");
        Git(folder, "config", "user.name", "salon eval");
        Git(folder, "config", "user.email", "eval@salon.invalid");
        Git(folder, "config", "core.autocrlf", "false");
        Git(folder, "config", "commit.gpgsign", "false");
        Git(folder, "add", "--all");
        Git(folder, "commit", "--quiet", "--message", "The fixture");
    }

    private static void Git(string folder, params string[] arguments)
    {
        var (exit, output) = TaskEvals.RunCommandAsync(folder, ["git", .. arguments], TimeSpan.FromMinutes(1), CancellationToken.None).GetAwaiter().GetResult();
        if (exit != 0)
        {
            throw new InvalidOperationException($"git {arguments[0]} failed: {output}");
        }
    }
}
