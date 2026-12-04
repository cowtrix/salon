using Salon.SourceControl;
using Salon.SourceControl.Simulated;

namespace Salon.Engine.Tests;

/// <summary>A repository of the in-memory source control in a temporary folder, and a data folder beside it. Nothing here starts a process.</summary>
public sealed class SimulatedWorld : IDisposable
{
    private readonly string _folder = Path.Combine(Path.GetTempPath(), "salon-engine-sim", Guid.NewGuid().ToString("N"));

    public SimulatedWorld(IReadOnlyDictionary<string, string>? files = null, string name = "repo")
    {
        Source = new SimulatedSourceControl();
        Root = Source.AddRepository(Path.Combine(_folder, name), files ?? new Dictionary<string, string> { ["README.md"] = "hello" }, Author);
        Data = Path.Combine(_folder, "data");
    }

    public static Signature Author { get; } = new("Test", "test@example.com");

    public SimulatedSourceControl Source { get; }

    /// <summary>The repository's main checkout.</summary>
    public string Root { get; }

    /// <summary>A folder for a machine's data; not made.</summary>
    public string Data { get; }

    /// <summary>A folder in no repository of the simulation, made.</summary>
    public string Outside()
    {
        var path = Path.Combine(_folder, "outside");
        Directory.CreateDirectory(path);
        return path;
    }

    public IRepository Open(string? folder = null) => Source.Open(folder ?? Root, Author);

    /// <summary>A working copy of the head with one file written and committed in it; returns the new commit.</summary>
    public string CommitInCopy(string name, string path, string content)
    {
        var repository = Open();
        var copy = repository.AddWorkingCopy(Path.Combine(_folder, "copies", name), repository.Head());
        var full = Path.Combine(copy.Folder, path.Replace('/', Path.DirectorySeparatorChar));
        Directory.CreateDirectory(Path.GetDirectoryName(full)!);
        File.WriteAllText(full, content);
        return repository.CommitAll(copy, TestMessages.Said("change a file"))!;
    }

    public void Dispose()
    {
        Source.Dispose();
        if (Directory.Exists(_folder))
        {
            Directory.Delete(_folder, true);
        }
    }
}
