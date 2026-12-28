namespace Salon.Engine.Tests;

public class TempFolderTests
{
    [Fact]
    public void A_temp_folder_goes_with_the_read_only_files_in_it()
    {
        var folder = new TempFolder();
        var file = Path.Combine(Directory.CreateDirectory(Path.Combine(folder.Path, "objects")).FullName, "packed");
        File.WriteAllText(file, "kept by git");
        File.SetAttributes(file, FileAttributes.ReadOnly);

        folder.Dispose();

        Assert.False(Directory.Exists(folder.Path));
    }
}
