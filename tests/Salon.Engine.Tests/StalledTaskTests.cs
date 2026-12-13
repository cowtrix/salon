namespace Salon.Engine.Tests;

public class StalledTaskTests
{
    [Trait("Tier", "process")]
    [Fact]
    public void A_directory_with_a_held_file_is_left_and_nothing_is_thrown()
    {
        var directory = Directory.CreateTempSubdirectory("salon-held-").FullName;
        var held = Path.Combine(directory, "inner", "held.dll");
        Directory.CreateDirectory(Path.GetDirectoryName(held)!);
        File.WriteAllText(Path.Combine(directory, "free.txt"), "");

        bool whileHeld;
        using (new FileStream(held, FileMode.Create, FileAccess.ReadWrite, FileShare.None))
        {
            whileHeld = Folders.Discard(directory, TimeSpan.FromMilliseconds(300));
        }

        var after = Folders.Discard(directory);

        if (OperatingSystem.IsWindows())
        {
            Assert.False(whileHeld);
        }

        Assert.True(after);
        Assert.False(Directory.Exists(directory));
    }

    [Trait("Tier", "process")]
    [Fact]
    public async Task A_file_let_go_of_while_waiting_is_deleted()
    {
        var directory = Directory.CreateTempSubdirectory("salon-held-").FullName;
        var stream = new FileStream(Path.Combine(directory, "held.dll"), FileMode.Create, FileAccess.ReadWrite, FileShare.None);
        var letGo = Task.Run(async () =>
        {
            await Task.Delay(300);
            stream.Dispose();
        });

        Assert.True(Folders.Discard(directory, TimeSpan.FromSeconds(30)));
        Assert.False(Directory.Exists(directory));
        await letGo;
    }

    [Fact]
    public void The_last_words_of_a_task_are_what_its_process_wrote_after_the_line_that_says_how_it_was_started()
    {
        using var repo = new SimulatedTestRepo();
        var archive = repo.Archive();
        string Said(string taskId, string? text)
        {
            var folder = Path.Combine(repo.TasksDirectory, taskId);
            Directory.CreateDirectory(folder);
            if (text is not null)
            {
                File.WriteAllText(Path.Combine(folder, "driver.out"), text);
            }

            return archive.LastWords(taskId) ?? "(none)";
        }

        Assert.Equal("(none)", Said("no-file", null));
        Assert.Equal("(none)", Said("only-started", "--- 2026-11-28 13:54:24 salon abc: task reviewed\r\n"));
        Assert.Equal("Access to the path 'a.dll' is denied.", Said("crashed", "--- 2026-11-28 13:54:24 salon abc: task reviewed\r\nUnhandled\r\nAccess to the path 'a.dll' is denied.\r\n\r\n"));
        Assert.Equal("(none)", Said("resumed", "--- first\nbroke\n--- 2026-11-28 15:00:00 salon abc: resume resumed\n"));
        Assert.Equal(301, Said("long", "--- first\n" + new string('x', 5_000)).Length);
    }
}
