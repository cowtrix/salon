using System.Text.RegularExpressions;

namespace Salon.Core.Tests;

/// <summary>
/// Reads the source of every test. A folder that <c>Directory</c> makes under the machine's temp folder stays
/// there unless each test remembers to delete it, so only the shared <c>TempFolder</c> asks for one.
/// </summary>
public partial class TempFolderUseTests
{
    // In two halves here and where it is used, so that the scan does not find its own text.
    private const string Method = "CreateTemp" + "Subdirectory";

    private const string Shared = "tests/Salon.Engine.Tests/TempFolder.cs";

    [GeneratedRegex(@"\b" + Method + @"\s*\(")]
    private static partial Regex Call();

    [Fact]
    public void Only_the_shared_temp_folder_makes_one()
    {
        var root = Root();
        var found = Directory.EnumerateFiles(Path.Combine(root, "tests"), "*.cs", SearchOption.AllDirectories)
            .Select(path => Path.GetRelativePath(root, path).Replace('\\', '/'))
            .Where(file => file != Shared && !file.Split('/').Any(part => part is "bin" or "obj"))
            .SelectMany(file => Calls(file, File.ReadAllText(Path.Combine(root, file))))
            .ToList();

        Assert.True(found.Count == 0,
            $"These make a temp folder that nothing may delete. Use TempFolder ({Shared}), linked into the project by <Compile Include>:\n"
            + string.Join('\n', found));
    }

    [Fact]
    public void The_scan_finds_a_call_in_made_up_source_and_passes_clean_source()
    {
        var offending = $$"""
            public class MadeTests
            {
                private readonly string _data = Directory.{{Method}}("salon-").FullName;
            }
            """;

        Assert.Equal(["Made.cs:3"], Calls("Made.cs", offending));
        Assert.Empty(Calls("Made.cs", """
            public class MadeTests
            {
                private readonly string _data = TempFolder.Make();
            }
            """));
    }

    private static IEnumerable<string> Calls(string file, string source) =>
        source.Split('\n')
            .Select((line, i) => (line, number: i + 1))
            .Where(l => Call().IsMatch(l.line))
            .Select(l => $"{file}:{l.number}");

    private static string Root()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (!File.Exists(Path.Combine(directory!.FullName, "Salon.slnx")))
        {
            directory = directory.Parent;
        }

        return directory.FullName;
    }
}
