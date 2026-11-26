using Salon.Engine;

namespace Salon.Engine.Tests;

public sealed class ArchivedTasksTests : IDisposable
{
    private readonly string _home = Path.Combine(Path.GetTempPath(), "salon-tests", "home-" + Guid.NewGuid().ToString("N")[..12]);

    private ArchivedTasks Archive => new(_home);

    private string Repo => Path.Combine(_home, "repos", "one");

    public void Dispose()
    {
        if (Directory.Exists(_home))
        {
            Directory.Delete(_home, true);
        }
    }

    [Fact]
    public void A_missing_file_is_an_empty_list_and_reading_creates_nothing()
    {
        Assert.Empty(Archive.Read());

        Assert.False(Directory.Exists(_home));
    }

    [Fact]
    public void The_list_round_trips_through_its_file_in_the_data_folder()
    {
        var archive = Archive;

        Assert.True(archive.Set(Repo, "t1", true));
        Assert.True(archive.Set(Repo, "t2", true));

        Assert.Equal(Path.Combine(_home, ArchivedTasks.FileName), archive.FilePath);
        Assert.Equal([new ArchivedTask(Repo, "t1"), new ArchivedTask(Repo, "t2")], new ArchivedTasks(_home).Read());

        Assert.True(archive.Set(Repo, "t1", false));
        Assert.Equal([new ArchivedTask(Repo, "t2")], new ArchivedTasks(_home).Read());
    }

    [Fact]
    public void Setting_what_already_is_so_changes_nothing_and_says_so()
    {
        var archive = Archive;

        Assert.False(archive.Set(Repo, "t1", false));
        Assert.False(File.Exists(archive.FilePath));

        Assert.True(archive.Set(Repo, "t1", true));
        var written = File.ReadAllText(archive.FilePath);
        Assert.False(archive.Set(Repo, "t1", true));

        Assert.Equal(written, File.ReadAllText(archive.FilePath));
        Assert.Single(archive.Read());
    }

    [Fact]
    public void A_task_is_told_by_its_repository_and_its_id()
    {
        var archive = Archive;
        archive.Set(Repo, "t1", true);
        var other = Path.Combine(_home, "repos", "two");

        Assert.True(ArchivedTasks.Holds(archive.Read(), Repo, "t1"));
        Assert.False(ArchivedTasks.Holds(archive.Read(), Repo, "t2"));
        Assert.False(ArchivedTasks.Holds(archive.Read(), other, "t1"));
        Assert.False(ArchivedTasks.Holds(archive.Read(), Repo, "T1"));
    }

    [Fact]
    public void A_repository_folder_is_the_same_one_whatever_the_case_of_its_path_on_windows_and_not_elsewhere()
    {
        var archive = Archive;
        archive.Set(Repo, "t1", true);
        var shouted = Repo.ToUpperInvariant();

        Assert.Equal(OperatingSystem.IsWindows(), ArchivedTasks.Holds(archive.Read(), shouted, "t1"));
        Assert.Equal(!OperatingSystem.IsWindows(), archive.Set(shouted, "t1", true));
        Assert.Equal(OperatingSystem.IsWindows() ? 1 : 2, archive.Read().Count);

        if (OperatingSystem.IsWindows())
        {
            Assert.True(archive.Set(shouted, "t1", false));
            Assert.Empty(archive.Read());
        }
    }

    [Theory]
    [InlineData("not json at all")]
    [InlineData("{\"archived\": 3}")]
    [InlineData("{\"archived\": [{\"repository\": \"\", \"taskId\": \"t\"}]}")]
    [InlineData("{\"archived\": [{\"repository\": \"r\"}]}")]
    [InlineData("[]")]
    public void A_file_that_cannot_be_understood_is_refused_and_left_as_it_is(string text)
    {
        Directory.CreateDirectory(_home);
        var archive = Archive;
        File.WriteAllText(archive.FilePath, text);

        Assert.Throws<ArchivedTasksException>(() => archive.Read());
        Assert.Throws<ArchivedTasksException>(() => archive.Set(Repo, "t1", true));

        Assert.Equal(text, File.ReadAllText(archive.FilePath));
    }

    [Fact]
    public void A_file_that_cannot_be_opened_is_refused_not_taken_for_empty()
    {
        Directory.CreateDirectory(Archive.FilePath);

        Assert.Throws<ArchivedTasksException>(() => Archive.Read());
    }

    [Fact]
    public void A_file_held_open_exclusively_is_refused_not_taken_for_empty()
    {
        Directory.CreateDirectory(_home);
        using var held = new FileStream(Archive.FilePath, FileMode.Create, FileAccess.ReadWrite, FileShare.None);

        Assert.Throws<ArchivedTasksException>(() => Archive.Read());
    }

    [Fact]
    public void Only_the_data_folder_is_written_and_nothing_is_left_beside_the_list()
    {
        var archive = Archive;
        Directory.CreateDirectory(Repo);

        archive.Set(Repo, "t1", true);
        archive.Set(Repo, "t2", true);
        archive.Set(Repo, "t1", false);

        Assert.Empty(Directory.GetFileSystemEntries(Repo));
        Assert.Equal(
            [ArchivedTasks.FileName],
            Directory.GetFiles(_home).Select(Path.GetFileName).Where(n => n != "archived.lock").Order());
        Assert.Equal(["repos"], Directory.GetDirectories(_home).Select(Path.GetFileName));
    }

    [Fact]
    public void Two_instances_over_one_folder_see_each_others_changes()
    {
        var first = Archive;
        var second = Archive;

        first.Set(Repo, "from-first", true);
        second.Set(Repo, "from-second", true);

        Assert.Equal(["from-first", "from-second"], first.Read().Select(a => a.TaskId));
        Assert.Equal(first.Read(), second.Read());

        second.Set(Repo, "from-first", false);

        Assert.Equal(["from-second"], first.Read().Select(a => a.TaskId));
    }

    [Fact]
    public async Task Changes_made_at_once_by_several_instances_are_none_of_them_lost()
    {
        const int count = 12;

        await Task.WhenAll(Enumerable.Range(0, count).Select(i => Task.Run(() => new ArchivedTasks(_home).Set(Repo, $"t{i}", true))));

        Assert.Equal(count, Archive.Read().Select(a => a.TaskId).Distinct().Count());
    }

    [Fact]
    public void A_data_folder_path_held_by_a_file_is_refused_as_the_lists_own_exception()
    {
        Directory.CreateDirectory(Path.GetDirectoryName(_home)!);
        File.WriteAllText(_home, "in the way");
        try
        {
            var error = Assert.Throws<ArchivedTasksException>(() => Archive.Set(Repo, "t1", true));

            Assert.Contains(Archive.FilePath, error.Message);
        }
        finally
        {
            File.Delete(_home);
        }
    }

    [Fact]
    public void A_list_file_that_cannot_be_written_is_refused_as_the_lists_own_exception_and_left_as_it_was()
    {
        var archive = Archive;
        archive.Set(Repo, "t1", true);
        var written = File.ReadAllText(archive.FilePath);
        File.SetAttributes(archive.FilePath, FileAttributes.ReadOnly);
        try
        {
            var error = Assert.Throws<ArchivedTasksException>(() => archive.Set(Repo, "t2", true));

            Assert.Contains(archive.FilePath, error.Message);
            Assert.Equal(written, File.ReadAllText(archive.FilePath));
            Assert.All(Directory.GetFiles(_home), f => Assert.True(f.EndsWith(".json", StringComparison.Ordinal) || f.EndsWith(".lock", StringComparison.Ordinal), f));
        }
        finally
        {
            File.SetAttributes(archive.FilePath, FileAttributes.Normal);
        }
    }
}
