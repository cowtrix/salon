using Salon.Engine;
using Salon.Engine.Tests;

namespace Salon.Host.Tests;

public class PauseFeedTests
{
    [Fact]
    public void A_pauses_file_that_cannot_be_understood_is_shown_with_its_reason()
    {
        using var repo = new SimulatedTestRepo();
        var data = Directory.CreateTempSubdirectory("salon-pause-").FullName;
        try
        {
            File.WriteAllText(Path.Combine(data, PauseFile.FileName), "not json");
            var feed = repo.Source.FeedOf(FixedRepositories.Of(repo.Root, repo.Source), dataFolder: data);

            feed.Open();
            Until.True(() => { feed.Refresh(); return feed.Problem is not null; }, "the pauses to be read");

            Assert.Contains("cannot be understood", feed.Problem);
            Assert.Contains("cannot be understood", Assert.Single(feed.Repositories).PauseProblem);
        }
        finally
        {
            Directory.Delete(data, recursive: true);
        }
    }
}
