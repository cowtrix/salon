using Salon.Cli;

namespace Salon.Host.Tests;

public class BuildLabelTests
{
    [Theory]
    [InlineData("3d7acd64843e", null, "3d7acd64843e")]
    [InlineData("3d7acd64843e", "0123456789abcdef0123456789abcdef01234567", "3d7acd64843e")]
    [InlineData("dev", "3d7acd64843e0123456789abcdef0123456789ab", "dev 3d7acd64843e")]
    [InlineData("dev", "3d7acd6", "dev 3d7acd6")]
    [InlineData("dev", null, "dev")]
    [InlineData("dev", "", "dev")]
    public void The_page_names_an_installed_build_by_its_version_and_a_source_build_as_dev(string version, string? revision, string label) =>
        Assert.Equal(label, Program.BuildLabel(version, revision));

    [Theory]
    [InlineData("3d7acd64843e", null, "3d7acd64843e")]
    [InlineData("dev", "3d7acd6", "dev 3d7acd6")]
    [InlineData("dev", null, "")]
    [InlineData("dev", "", "")]
    public void A_task_s_log_records_no_version_for_a_build_that_knows_none(string version, string? revision, string recorded) =>
        Assert.Equal(recorded, Program.KnownBuild(version, revision));
}
