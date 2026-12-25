using Salon.Providers.ClaudeCode;

namespace Salon.Providers.ClaudeCode.Tests;

public sealed class SessionRemovalTests : IDisposable
{
    private readonly string _profile = Path.Combine(Path.GetTempPath(), "salon-tests", Guid.NewGuid().ToString("N")[..12]);

    public SessionRemovalTests() => Directory.CreateDirectory(_profile);

    public void Dispose() => Directory.Delete(_profile, recursive: true);

    private string Project(string name) => Path.Combine(_profile, ".claude", "projects", name);

    /// <summary>Writes a session as the harness keeps one, giving its file and its folder.</summary>
    private (string File, string Folder) Keep(string id, string project = "C--work-repo", bool file = true, bool folder = true)
    {
        var kept = (File: Path.Combine(Project(project), id + ".jsonl"), Folder: Path.Combine(Project(project), id));
        Directory.CreateDirectory(Project(project));
        if (file)
        {
            System.IO.File.WriteAllText(kept.File, "{}");
        }

        if (folder)
        {
            Directory.CreateDirectory(Path.Combine(kept.Folder, "tool-results"));
            System.IO.File.WriteAllText(Path.Combine(kept.Folder, "tool-results", "one.txt"), "x");
        }

        return kept;
    }

    private Task RemoveAsync(string id) => new ClaudeSessions(_profile).RemoveAsync(id, CancellationToken.None);

    [Theory]
    [InlineData(true, true)]
    [InlineData(true, false)]
    [InlineData(false, true)]
    public async Task A_removed_session_leaves_neither_its_file_nor_its_folder(bool file, bool folder)
    {
        var kept = Keep(Turns.Id, file: file, folder: folder);

        await RemoveAsync(Turns.Id);

        Assert.False(File.Exists(kept.File));
        Assert.False(Directory.Exists(kept.Folder));
        Assert.True(Directory.Exists(Project("C--work-repo")));
    }

    [Fact]
    public async Task A_session_is_found_under_whichever_project_folder_holds_it()
    {
        Keep("0d0d0d0d-0000-4000-8000-000000000000", "C--a");
        var kept = Keep(Turns.Id, "C--work-other");

        await RemoveAsync(Turns.Id);

        Assert.False(File.Exists(kept.File));
        Assert.False(Directory.Exists(kept.Folder));
    }

    [Fact]
    public async Task Another_sessions_file_and_folder_are_left_even_where_its_id_begins_alike()
    {
        var alike = Keep(Turns.Id[..^1] + "c");
        var other = Keep("0d0d0d0d-0000-4000-8000-000000000000");
        Keep(Turns.Id);

        await RemoveAsync(Turns.Id);

        Assert.All([alike, other], kept =>
        {
            Assert.True(File.Exists(kept.File));
            Assert.True(Directory.Exists(kept.Folder));
        });
    }

    [Fact]
    public async Task Where_nothing_of_the_session_is_left_removing_it_is_no_error()
    {
        await RemoveAsync(Turns.Id);
        Directory.CreateDirectory(Project("C--work-repo"));
        await RemoveAsync(Turns.Id);
    }

    [Theory]
    [InlineData("")]
    [InlineData("*")]
    [InlineData("..")]
    [InlineData("6f1c2f3e-4b5a-4c6d-8e7f-*")]
    [InlineData("6f1c2f3e4b5a4c6d8e7f0123456789ab")]
    [InlineData("../C--work-repo/6f1c2f3e-4b5a-4c6d-8e7f-0123456789ab")]
    public async Task An_id_that_is_not_a_whole_uuid_is_refused_and_nothing_is_deleted(string id)
    {
        var kept = Keep(Turns.Id);

        await Assert.ThrowsAsync<ArgumentException>(() => RemoveAsync(id));

        Assert.True(File.Exists(kept.File));
        Assert.True(Directory.Exists(kept.Folder));
    }

    [Fact]
    public async Task A_file_that_stays_held_is_told_to_the_caller()
    {
        // Elsewhere a file that is open can be deleted, so there is nothing to tell.
        if (!OperatingSystem.IsWindows())
        {
            return;
        }

        var kept = Keep(Turns.Id, folder: false);
        using var held = new FileStream(kept.File, FileMode.Open, FileAccess.Read, FileShare.None);

        await Assert.ThrowsAsync<IOException>(() => RemoveAsync(Turns.Id));
    }
}
