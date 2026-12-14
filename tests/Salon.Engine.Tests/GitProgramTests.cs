using Salon.SourceControl;

namespace Salon.Engine.Tests;

public sealed class GitProgramTests : IDisposable
{
    private readonly string _root = Path.Combine(Path.GetTempPath(), "salon-tests", "program-" + Guid.NewGuid().ToString("N")[..12]);

    public void Dispose()
    {
        if (Directory.Exists(_root))
        {
            Directory.Delete(_root, recursive: true);
        }
    }

    private string Program(string relative)
    {
        var file = Path.Combine(_root, relative);
        Directory.CreateDirectory(Path.GetDirectoryName(file)!);
        File.WriteAllText(file, "");
        return file;
    }

    [Theory]
    [InlineData("cmd", true)]
    [InlineData("bin", true)]
    [InlineData("shims", false)]
    public void The_launcher_on_the_path_gives_way_to_the_real_program_and_another_git_is_started_as_named(string folder, bool launcher)
    {
        if (!OperatingSystem.IsWindows())
        {
            return;
        }

        var found = Program(Path.Combine(folder, "git.exe"));
        var real = Program(Path.Combine("mingw64", "bin", "git.exe"));

        Assert.Equal(launcher ? real : "git", GitProgram.Find(Path.GetDirectoryName(found)).FileName);
    }

    [Fact]
    public void A_launcher_with_no_real_program_beside_it_is_started_as_named()
    {
        var launcher = Program(Path.Combine("cmd", "git.exe"));

        Assert.Equal("git", GitProgram.Find(Path.GetDirectoryName(launcher)).FileName);
    }
}
