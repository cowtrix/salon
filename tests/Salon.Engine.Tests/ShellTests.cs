namespace Salon.Engine.Tests;

// The variables are this whole process's while the test runs, and would mislead another test's git.
[CollectionDefinition(nameof(ShellTests), DisableParallelization = true)]
[Collection(nameof(ShellTests))]
public class ShellTests
{
    [Fact]
    public void A_check_is_started_without_the_repository_variables_salon_was_started_with()
    {
        string[] names = ["GIT_DIR", "GIT_WORK_TREE", "GIT_INDEX_FILE"];
        var before = names.Select(Environment.GetEnvironmentVariable).ToList();
        try
        {
            foreach (var name in names)
            {
                Environment.SetEnvironmentVariable(name, "elsewhere");
            }

            var environment = Shell.StartInfo("echo", Path.GetTempPath(), new Salon.SourceControl.GitSourceControl()).Environment;

            Assert.All(names, name => Assert.False(environment.ContainsKey(name), name));
        }
        finally
        {
            for (var i = 0; i < names.Length; i++)
            {
                Environment.SetEnvironmentVariable(names[i], before[i]);
            }
        }
    }
}
