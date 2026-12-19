namespace Salon.Engine.Tests;

public sealed class TrialFileTests : IDisposable
{
    private readonly TempFolder _folder = new();

    public void Dispose() => _folder.Dispose();

    [Fact]
    public void The_named_file_is_read_and_recorded_as_the_source()
    {
        var path = Path.Combine(_folder.Path, "trial.json");
        File.WriteAllText(path, """{ "version": 1, "plugins": [], "profiles": [{ "id": "p", "parent": "default", "enable": [] }] }""");

        var reading = TrialFile.Read(path);

        Assert.Equal(path, Assert.Single(reading.Document!.Profiles).Source.File);
    }

    [Theory]
    [InlineData("missing.json")]
    [InlineData("missing/trial.json")]
    [InlineData("")]
    public void A_missing_file_or_a_folder_is_reported_by_path(string name)
    {
        var path = Path.Combine(_folder.Path, name);

        var reading = TrialFile.Read(path);

        Assert.Null(reading.Document);
        Assert.Equal(path, reading.Diagnostic!.File);
        Assert.Contains(path, reading.Diagnostic.ToString(), StringComparison.Ordinal);
    }
}
