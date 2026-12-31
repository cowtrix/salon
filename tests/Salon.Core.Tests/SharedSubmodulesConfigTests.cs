using System.Text.Json;

namespace Salon.Core.Tests;

public class SharedSubmodulesConfigTests
{
    private const string Given = """{ "sharedSubmodules": { "Modules/X": { "repository": "x" } } }""";

    [Fact]
    public void A_shared_submodule_is_read_and_written_back()
    {
        var config = SalonJson.ParseConfig(Given);

        var written = SalonJson.ParseConfig(SalonJson.Serialize(config));

        Assert.Equal("x", config.SharedSubmodules!["Modules/X"].Repository);
        Assert.Equal("x", written.SharedSubmodules!["Modules/X"].Repository);
    }

    [Fact]
    public void A_configuration_without_the_setting_is_written_without_it()
    {
        var written = SalonJson.Serialize(SalonJson.ParseConfig("{}"));

        // A build that does not know the setting, and a person reading the file, see it as before.
        Assert.DoesNotContain("sharedSubmodules", written);
    }

    [Theory]
    [InlineData("""{ "sharedSubmodules": null }""")]
    [InlineData("""{ "sharedSubmodules": { "Modules/X": null } }""")]
    [InlineData("""{ "sharedSubmodules": { "Modules/X": "x" } }""")]
    [InlineData("""{ "sharedSubmodules": { "Modules/X": {} } }""")]
    [InlineData("""{ "sharedSubmodules": { "Modules/X": { "repository": " " } } }""")]
    [InlineData("""{ "sharedSubmodules": { "": { "repository": "x" } } }""")]
    [InlineData("""{ "sharedSubmodules": { "../X": { "repository": "x" } } }""")]
    public void A_setting_that_cannot_name_a_library_is_refused(string json)
    {
        var error = Assert.ThrowsAny<JsonException>(() => SalonJson.ParseConfig(json));

        Assert.StartsWith("$.sharedSubmodules", error.Path);
    }
}
