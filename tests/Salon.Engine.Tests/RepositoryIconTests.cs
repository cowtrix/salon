using Salon.Engine;

namespace Salon.Engine.Tests;

public sealed class RepositoryIconTests : IDisposable
{
    private readonly string _root = Path.Combine(Path.GetTempPath(), "salon-tests", "icon-" + Guid.NewGuid().ToString("N")[..12]);

    public RepositoryIconTests() => Directory.CreateDirectory(_root);

    public void Dispose() => Directory.Delete(_root, recursive: true);

    private string Write(string extension, byte[] content)
    {
        var file = Path.Combine(_root, "docs", "salon", "icon" + extension);
        Directory.CreateDirectory(Path.GetDirectoryName(file)!);
        File.WriteAllBytes(file, content);
        return file;
    }

    private static string Address(string type, byte[] content) => $"data:{type};base64,{Convert.ToBase64String(content)}";

    [Fact]
    public void A_repository_without_an_icon_has_none()
    {
        Assert.Null(RepositoryIcon.DataAddress(_root));

        Directory.CreateDirectory(Path.Combine(_root, "docs", "salon"));
        File.WriteAllText(Path.Combine(_root, "docs", "salon", "icon.gif"), "not a kind that is read");
        File.WriteAllText(Path.Combine(_root, "icon.svg"), "not where it is looked for");

        Assert.Null(RepositoryIcon.DataAddress(_root));
        Assert.Null(RepositoryIcon.DataAddress(Path.Combine(_root, "no-such-folder")));
    }

    [Theory]
    [InlineData(".svg", "image/svg+xml")]
    [InlineData(".png", "image/png")]
    [InlineData(".jpg", "image/jpeg")]
    [InlineData(".webp", "image/webp")]
    public void An_icon_is_given_as_a_data_address_of_its_kind(string extension, string type)
    {
        byte[] content = [1, 2, 3, 250, 251, 252];
        Write(extension, content);

        Assert.Equal(Address(type, content), RepositoryIcon.DataAddress(_root));
    }

    [Fact]
    public void Of_several_icons_the_first_of_svg_png_jpg_and_webp_is_taken()
    {
        Write(".webp", [4]);
        Assert.Equal(Address("image/webp", [4]), RepositoryIcon.DataAddress(_root));

        Write(".jpg", [3]);
        Assert.Equal(Address("image/jpeg", [3]), RepositoryIcon.DataAddress(_root));

        Write(".png", [2]);
        Assert.Equal(Address("image/png", [2]), RepositoryIcon.DataAddress(_root));

        Write(".svg", [1]);
        Assert.Equal(Address("image/svg+xml", [1]), RepositoryIcon.DataAddress(_root));
    }

    [Fact]
    public void An_icon_over_256_kilobytes_is_passed_over_and_one_of_exactly_that_is_read()
    {
        // A person's icon up to this size is relied on to show.
        Assert.Equal(256 * 1024, RepositoryIcon.Largest);
        Write(".svg", new byte[RepositoryIcon.Largest + 1]);
        Assert.Null(RepositoryIcon.DataAddress(_root));

        Write(".png", [2]);
        Assert.Equal(Address("image/png", [2]), RepositoryIcon.DataAddress(_root));

        var largest = new byte[RepositoryIcon.Largest];
        Write(".svg", largest);
        Assert.Equal(Address("image/svg+xml", largest), RepositoryIcon.DataAddress(_root));
    }

    [Fact]
    public void An_empty_icon_is_passed_over()
    {
        Write(".svg", []);
        Assert.Null(RepositoryIcon.DataAddress(_root));

        Write(".jpg", [3]);
        Assert.Equal(Address("image/jpeg", [3]), RepositoryIcon.DataAddress(_root));
    }

    [Fact]
    public void An_icon_that_changes_or_goes_is_read_again()
    {
        var file = Write(".svg", [1, 1]);
        Assert.Equal(Address("image/svg+xml", [1, 1]), RepositoryIcon.DataAddress(_root));
        Assert.Equal(Address("image/svg+xml", [1, 1]), RepositoryIcon.DataAddress(_root));

        Write(".svg", [2, 2, 2]);
        Assert.Equal(Address("image/svg+xml", [2, 2, 2]), RepositoryIcon.DataAddress(_root));

        var written = File.GetLastWriteTimeUtc(file);
        Write(".svg", [3, 3, 3]);
        File.SetLastWriteTimeUtc(file, written.AddSeconds(2));
        Assert.Equal(Address("image/svg+xml", [3, 3, 3]), RepositoryIcon.DataAddress(_root));

        File.Delete(file);
        Assert.Null(RepositoryIcon.DataAddress(_root));
    }
}
