using System.Diagnostics;
using System.Text.RegularExpressions;
using Salon.Engine.Tests;

namespace Salon.Host.Tests;

/// <summary>A copy of the sources, published to a folder of its own so the tree under test is not rebuilt.</summary>
internal sealed class PublishedBuild : IDisposable
{
    private readonly string _root = Path.Combine(Path.GetTempPath(), "salon-tests", "publish-" + Guid.NewGuid().ToString("N")[..12]);

    public PublishedBuild()
    {
        var sources = Path.Combine(_root, "sources");
        CopySources(sources);

        var (exitCode, output) = Dotnet(sources, "publish", Path.Combine("src", "Salon.Cli"), "-c", "Release", "-o", Folder, "--disable-build-servers");
        if (exitCode != 0)
        {
            Dispose();
            throw new InvalidOperationException($"dotnet publish failed ({exitCode}).\n{output}");
        }
    }

    public string Folder => Path.Combine(_root, "out");

    public string Executable => Path.Combine(Folder, OperatingSystem.IsWindows() ? "salon.exe" : "salon");

    /// <summary>Windows can hold a stopped server's files for a moment after its process has ended.</summary>
    public void Dispose()
    {
        var waited = System.Diagnostics.Stopwatch.StartNew();
        while (true)
        {
            try
            {
                Directory.Delete(_root, recursive: true);
                return;
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException && waited.Elapsed < TimeSpan.FromSeconds(30))
            {
                Thread.Sleep(200);
            }
        }
    }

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

    private static (int ExitCode, string Output) Dotnet(string directory, params string[] arguments)
    {
        var info = new ProcessStartInfo("dotnet")
        {
            WorkingDirectory = directory,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
        };
        foreach (var argument in arguments)
        {
            info.ArgumentList.Add(argument);
        }

        // Set by the build that runs these tests, and not meant for another build.
        foreach (var name in info.Environment.Keys.Where(k => k.StartsWith("MSBUILD", StringComparison.OrdinalIgnoreCase)).ToList())
        {
            info.Environment.Remove(name);
        }

        using var process = Process.Start(info)!;
        var error = process.StandardError.ReadToEndAsync();
        var output = process.StandardOutput.ReadToEnd();
        process.WaitForExit();
        return (process.ExitCode, output + error.Result);
    }
}

public class PublishedBuildTests
{
    [Fact]
    [Trait("Speed", "slow")]
    public async Task A_published_build_serves_the_page_its_stylesheet_and_its_script()
    {
        using var build = new PublishedBuild();
        using var repo = new TestRepo();
        var info = new ProcessStartInfo(build.Executable)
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

            using var http = new HttpClient();
            var html = await http.GetStringAsync($"{address.Groups[1].Value}/list");
            var stylesheet = Regex.Match(html, "<link rel=\"stylesheet\" href=\"([^\"]+)\"").Groups[1].Value;
            var script = Regex.Match(html, "<script src=\"([^\"]+)\"").Groups[1].Value;

            Assert.Contains("<h1", html);
            Assert.Contains("--passed:", await http.GetStringAsync($"{address.Groups[1].Value}/{stylesheet}"));
            Assert.Contains("blazor.web", script);
            Assert.Contains("ViewSettled", await http.GetStringAsync($"{address.Groups[1].Value}/_content/Salon.UI/plane.js"));
            Assert.True((await http.GetByteArrayAsync($"{address.Groups[1].Value}/{script}")).Length > 50_000);
        }
        finally
        {
            await TestHome.StopAsync(process);
        }
    }
}
