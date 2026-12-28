using System.Diagnostics;
using System.Text.Json;
using System.Text.RegularExpressions;
using Salon.Engine.Tests;

namespace Salon.Host.Tests;

internal static class PublishedBuild
{
    /// <summary>The sources under test, without what building them left behind.</summary>
    public static void CopySources(string sources)
    {
        var repository = new DirectoryInfo(AppContext.BaseDirectory);
        while (!File.Exists(Path.Combine(repository!.FullName, "Salon.slnx")))
        {
            repository = repository.Parent;
        }

        foreach (var file in Directory.EnumerateFiles(repository.FullName).Where(f => Path.GetExtension(f) is ".props" or ".rsp" or ".config" or ".json"))
        {
            Copy(file, Path.Combine(sources, Path.GetFileName(file)));
        }

        var src = Path.Combine(repository.FullName, "src");
        foreach (var file in Directory.EnumerateFiles(src, "*", SearchOption.AllDirectories))
        {
            var relative = Path.GetRelativePath(src, file);
            var parts = relative.Split(Path.DirectorySeparatorChar);
            if (!parts.Contains("bin") && !parts.Contains("obj"))
            {
                Copy(file, Path.Combine(sources, "src", relative));
            }
        }
    }

    private static void Copy(string from, string to)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(to)!);
        File.Copy(from, to);
    }

}

[Trait("Tier", "slow")]
[Collection(InstalledSalonCollection.Name)]
public class PublishedBuildTests(InstalledSalon salon)
{
    // A browser may go on using what it holds under an address, so a new build names its files by new ones.
    [Fact]
    public async Task An_installed_build_gives_the_page_its_stylesheet_and_scripts_at_fingerprinted_addresses()
    {
        using var repo = new TestRepo();
        var info = new ProcessStartInfo(Path.Combine(salon.VersionFolder, Commands.ExecutableName))
        {
            WorkingDirectory = repo.Root,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
        };
        using var home = new TestHome().Listing(repo);
        info.Environment[TestHome.Variable] = home.Path;
        info.ArgumentList.Add("serve");
        info.ArgumentList.Add("--port");
        info.ArgumentList.Add("0");
        using var process = Process.Start(info)!;
        try
        {
            await process.StandardOutput.ReadLineAsync().WaitAsync(TimeSpan.FromSeconds(60));
            var listening = await process.StandardOutput.ReadLineAsync().WaitAsync(TimeSpan.FromSeconds(60));
            var address = Regex.Match(listening ?? "", @"^listening on (http://127\.0\.0\.1:\d+)$");
            Assert.True(address.Success, listening ?? $"The server stopped: {await process.StandardError.ReadToEndAsync()}");

            using var http = new HttpClient { BaseAddress = new Uri(address.Groups[1].Value) };
            var html = await http.GetStringAsync("/list");
            var stylesheet = Regex.Match(html, "<link rel=\"stylesheet\" href=\"([^\"]+)\"").Groups[1].Value;
            string[] scripts = [.. Regex.Matches(html, "<script[^>]* src=\"([^\"]+)\"").Select(m => m.Groups[1].Value)];

            Assert.Contains("<h1", html);
            Assert.Matches(Fingerprinted("_content/Salon.UI/salon.css"), stylesheet);
            Assert.Contains("--passed:", await http.GetStringAsync(stylesheet));
            // The pairing page names the plain one.
            Assert.Contains("--passed:", await http.GetStringAsync("_content/Salon.UI/salon.css"));

            Assert.Collection(
                scripts,
                script => Assert.Matches(Fingerprinted("_framework/blazor.web.js"), script),
                script => Assert.Matches(Fingerprinted("_content/Salon.UI/lost.js"), script),
                script => Assert.Matches(Fingerprinted("_content/Salon.UI/install.js"), script),
                script => Assert.Matches(Fingerprinted("_content/Salon.UI/feedback.js"), script));
            Assert.True((await http.GetByteArrayAsync(scripts[0])).Length > 50_000);
            // What a phone takes to add salon to its home screen, asked for by its lasting name.
            foreach (var file in new[] { "salon.webmanifest", "icons/salon.svg", "icons/salon-180.png", "icons/salon-192.png", "icons/salon-512.png", "worker.js" })
            {
                Assert.NotEmpty(await http.GetByteArrayAsync($"_content/Salon.UI/{file}"));
            }

            // Components import modules by their plain addresses, and modules import one another so.
            var map = Regex.Match(html, "<script type=\"importmap\"[^>]*>(.*?)</script>", RegexOptions.Singleline);
            Assert.True(map.Success && map.Groups[1].Value.Contains("imports"), "The page has no import map.");
            using var parsed = JsonDocument.Parse(map.Groups[1].Value);
            var imports = parsed.RootElement.GetProperty("imports");
            var modules = Directory.GetFiles(Path.Combine(salon.VersionFolder, "wwwroot", "_content", "Salon.UI"), "*.js");
            Assert.Contains(modules, m => Path.GetFileName(m) == "plane.js");
            foreach (var module in modules)
            {
                var plain = $"_content/Salon.UI/{Path.GetFileName(module)}";
                Assert.True(imports.TryGetProperty($"./{plain}", out var mapped), $"The import map does not lead {plain} elsewhere.");
                Assert.Matches(Fingerprinted($"./{plain}"), mapped.GetString());
                Assert.Equal(await File.ReadAllBytesAsync(module), await http.GetByteArrayAsync(mapped.GetString()));
            }

            // Otherwise the page's script and the component's import are two modules, each with its own listeners.
            Assert.Equal($"./{scripts[3]}", imports.GetProperty("./_content/Salon.UI/feedback.js").GetString());
        }
        finally
        {
            await TestHome.StopAsync(process);
        }
    }

    /// <summary>The address with a fingerprint before its extension.</summary>
    private static string Fingerprinted(string plain) =>
        $@"^{Regex.Escape(plain[..plain.LastIndexOf('.')])}\.[a-z0-9]+{Regex.Escape(Path.GetExtension(plain))}$";
}
