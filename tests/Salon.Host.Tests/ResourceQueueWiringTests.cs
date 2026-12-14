using Salon.Cli;
using Salon.Engine;

namespace Salon.Host.Tests;

public class ResourceQueueWiringTests
{
    [Fact]
    public void A_data_folder_gives_a_queue_kept_in_it()
    {
        var folder = Path.Combine(Path.GetTempPath(), "salon-tests", "queue-" + Guid.NewGuid().ToString("N")[..12]);

        var queue = Composition.NewQueue(folder, TimeProvider.System);

        Assert.Equal(Path.Combine(folder, ResourceQueue.FileName), queue.FilePath);
        Assert.True(queue.Budget.Of("memoryMb") > 0);
    }

    [Fact]
    public void A_budget_that_cannot_be_understood_is_a_setup_error_naming_the_file()
    {
        var folder = Path.Combine(Path.GetTempPath(), "salon-tests", "queue-" + Guid.NewGuid().ToString("N")[..12]);
        Directory.CreateDirectory(folder);
        File.WriteAllText(Path.Combine(folder, MachineBudget.FileName), "[1, 2");

        var e = Assert.Throws<SalonSetupException>(() => Composition.NewQueue(folder, TimeProvider.System));

        Assert.Contains(MachineBudget.FileName, e.Message);
    }
}
