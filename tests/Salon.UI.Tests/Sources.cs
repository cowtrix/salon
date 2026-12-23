namespace Salon.UI.Tests;

internal static class Sources
{
    private static string Root()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (!File.Exists(Path.Combine(dir!.FullName, "Salon.slnx")))
        {
            dir = dir.Parent;
        }

        return dir.FullName;
    }

    public static string Wwwroot(string name) => File.ReadAllText(Path.Combine(Root(), "src", "Salon.UI", "wwwroot", name));

    public static string Component(string name) => File.ReadAllText(Path.Combine(Root(), "src", "Salon.UI", "Components", name));
}
