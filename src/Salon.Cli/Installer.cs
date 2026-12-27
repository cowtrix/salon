using System.Diagnostics;
using System.IO.Compression;
using System.Text;
using System.Text.RegularExpressions;
using Salon.Engine;
using Salon.Install;
using Salon.SourceControl;

namespace Salon.Cli;

/// <summary>Builds a commit of salon into a version folder of its own and makes it the version in use.</summary>
internal static class Installer
{
    private static string LauncherBuiltAs => OperatingSystem.IsWindows() ? "salon-launcher.exe" : "salon-launcher";

    /// <summary>Reads "[&lt;commit&gt;] [--from &lt;path&gt;]" in either order; null when it is something else.</summary>
    public static (string Commit, string? From)? Arguments(string[] arguments)
    {
        string? commit = null;
        string? from = null;
        for (var i = 0; i < arguments.Length; i++)
        {
            if (arguments[i] == "--from" && from is null && i + 1 < arguments.Length)
            {
                from = arguments[++i];
            }
            else if (commit is null && !arguments[i].StartsWith('-'))
            {
                commit = arguments[i];
            }
            else
            {
                return null;
            }
        }

        return (commit ?? "HEAD", from);
    }

    /// <summary>
    /// Salon's repository: the one named, else the one this folder is in, else the one the last install was made from.
    /// </summary>
    public static string Source(InstalledBuilds builds, string directory, string? from)
    {
        if (from is not null)
        {
            return Repository(from) ?? throw new InvalidOperationException($"{Path.GetFullPath(from)} is not salon's repository: it has no src/Salon.Cli.");
        }

        if (Repository(directory) is { } here)
        {
            return here;
        }

        var kept = File.Exists(builds.SourceFile) ? File.ReadAllText(builds.SourceFile).Trim() : "";
        if (kept.Length == 0)
        {
            throw new InvalidOperationException($"{directory} is not salon's repository, and no install has yet recorded where that is. Name it: salon install --from <path>");
        }

        return Repository(kept) ?? throw new InvalidOperationException($"The last install was made from {kept}, which is no longer salon's repository. Name it: salon install --from <path>");
    }

    /// <summary>The main working tree of the repository a folder is in, when what is checked out there is salon.</summary>
    private static string? Repository(string folder)
    {
        if (!Directory.Exists(folder))
        {
            return null;
        }

        var (found, top, _) = Run("git", folder, "rev-parse", "--show-toplevel");
        if (found != 0 || !Directory.Exists(Path.Combine(top.Trim(), "src", "Salon.Cli")))
        {
            return null;
        }

        // A task's working tree is removed when the task is; the repository it belongs to stays.
        const string prefix = "worktree ";
        var (listed, trees, _) = Run("git", folder, "worktree", "list", "--porcelain");
        var main = listed == 0 ? trees.Split('\n').FirstOrDefault(l => l.StartsWith(prefix, StringComparison.Ordinal)) : null;
        return Path.GetFullPath(main is null ? top.Trim() : main[prefix.Length..].Trim());
    }

    public static async Task<int> InstallAsync(InstalledBuilds builds, ISourceControl sourceControl, string directory, string commit, TextWriter output, Variables variables, Action endChildrenWithIt, string? from = null)
    {
        var repository = Source(builds, directory, from);
        output.WriteLine($"from {repository}");

        // HEAD is the folder's own, which in a working tree added to the repository is not the repository's.
        var here = from is null && Repository(directory) is not null ? directory : repository;
        var (resolved, hash, _) = Run("git", here, "rev-parse", "--verify", "--quiet", commit + "^{commit}");
        if (resolved != 0)
        {
            throw new InvalidOperationException($"'{commit}' does not name a commit in {repository}.");
        }

        var version = hash.Trim()[..12];
        if (commit == "HEAD" && Run("git", here, "status", "--porcelain").Output.Trim().Length > 0)
        {
            output.WriteLine("note: uncommitted changes are not installed; the build is made from the commit.");
        }

        Directory.CreateDirectory(builds.Versions);
        FileStream held;
        try
        {
            held = new FileStream(Path.Combine(builds.Root, "install.lock"), FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None);
        }
        catch (IOException)
        {
            throw new InvalidOperationException($"Another install is at work in {builds.Root}. Try again when it has finished.");
        }

        // An install that is killed takes the build and the server it started with it.
        endChildrenWithIt();

        var launcherPath = Path.Combine(builds.Bin, SalonHome.ExecutableName);
        using (held)
        {
            ClearLeftovers(builds);
            var target = Path.Combine(builds.Versions, version);
            var built = File.Exists(Path.Combine(target, SalonHome.CompleteMarker));
            var hasLauncher = File.Exists(launcherPath);
            if (!built || !hasLauncher)
            {
                var work = Path.Combine(builds.Root, ".work-" + Guid.NewGuid().ToString("N")[..12]);
                Directory.CreateDirectory(work);
                var staging = Path.Combine(builds.Versions, ".staging-" + Guid.NewGuid().ToString("N")[..12]);
                var launcherStaging = Path.Combine(builds.Root, ".bin-" + Guid.NewGuid().ToString("N")[..12]);
                try
                {
                    var sources = Export(sourceControl, repository, hash.Trim(), work, output);
                    if (!built)
                    {
                        output.WriteLine($"building {version}");
                        Publish(sources, "Salon.Cli", staging, $"-p:SalonVersion={version}");
                        await CheckAsync(Path.Combine(staging, SalonHome.ExecutableName), repository, version, Path.Combine(work, "home"));
                        File.WriteAllText(Path.Combine(staging, SalonHome.CompleteMarker), hash.Trim() + "\n");
                    }

                    var launcherBuilt = !hasLauncher && Directory.Exists(Path.Combine(sources, "src", "Salon.Launcher"));
                    if (launcherBuilt)
                    {
                        Publish(sources, "Salon.Launcher", launcherStaging);

                        // The executable finds its assembly by the name it was built with, whatever it is called itself.
                        File.Move(Path.Combine(launcherStaging, LauncherBuiltAs), Path.Combine(launcherStaging, SalonHome.ExecutableName));
                    }

                    // Nothing is put in place until everything is built.
                    if (!built)
                    {
                        Remove(target);
                        Persistently(() => Directory.Move(staging, target));
                    }

                    if (launcherBuilt)
                    {
                        Remove(builds.Bin);
                        Persistently(() => Directory.Move(launcherStaging, builds.Bin));
                        output.WriteLine($"launcher {builds.Bin}");
                    }
                }
                finally
                {
                    Remove(staging);
                    Remove(launcherStaging);
                    Remove(work);
                }
            }

            var pending = Path.Combine(builds.Root, "current-" + Guid.NewGuid().ToString("N")[..12]);
            try
            {
                File.WriteAllText(pending, version + "\n");
                Persistently(() => File.Move(pending, builds.CurrentFile, overwrite: true));
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException)
            {
                throw new InvalidOperationException($"{version} is built, and {builds.CurrentFile} could not be replaced to put it in use: {e.Message}");
            }
            finally
            {
                File.Delete(pending);
            }

            if (!File.Exists(builds.SourceFile) || File.ReadAllText(builds.SourceFile).Trim() != repository)
            {
                File.WriteAllText(builds.SourceFile, repository + "\n");
            }

            output.WriteLine($"current {version}");
        }

        if (!File.Exists(launcherPath))
        {
            output.WriteLine($"No launcher was installed: this commit has none. Run this version as {builds.Executable(version)}");
        }
        else if (!OnPath(builds.Bin, variables("PATH")))
        {
            output.WriteLine(OperatingSystem.IsWindows()
                ? $"To run it as `salon`, add the launcher's folder to your path, in PowerShell.\nFor terminals opened from now on:\n  [Environment]::SetEnvironmentVariable('Path', [Environment]::GetEnvironmentVariable('Path', 'User') + ';{builds.Bin}', 'User')\nFor this terminal:\n  $env:Path += ';{builds.Bin}'"
                : $"To run it as `salon`, add the launcher's folder to your path:\n  export PATH=\"$PATH:{builds.Bin}\"");
        }

        return Program.Ok;
    }

    private static bool OnPath(string folder, string? path) =>
        (path ?? "")
            .Split(Path.PathSeparator, StringSplitOptions.RemoveEmptyEntries)
            .Any(p => string.Equals(p.TrimEnd(Path.DirectorySeparatorChar), folder, OperatingSystem.IsWindows() ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal));

    /// <summary>The commit's files and its submodules' in a folder of their own, with nothing registered in the repository.</summary>
    internal static string Export(ISourceControl sourceControl, string repository, string hash, string work, TextWriter output)
    {
        var archive = Path.Combine(work, "sources.zip");
        var (exitCode, _, error) = Run("git", repository, "archive", "--format=zip", "-o", archive, hash);
        if (exitCode != 0)
        {
            throw new InvalidOperationException($"git archive failed.\n{error}");
        }

        var sources = Path.Combine(work, "sources");
        ZipFile.ExtractToDirectory(archive, sources);
        if (!Directory.Exists(Path.Combine(sources, "src", "Salon.Cli")))
        {
            throw new InvalidOperationException($"{repository} at {hash[..12]} has no src/Salon.Cli: it is not salon's repository.");
        }

        // The archive holds a submodule's folder and none of its files.
        foreach (var submodule in PlanLandings.Open(repository, sourceControl).FillSubmodules(sources, hash))
        {
            if (!submodule.Filled)
            {
                output.WriteLine($"note: the submodule {submodule.Path} is not initialised in {repository}; the build is made without its files.");
            }
        }

        return sources;
    }

    private static void Publish(string sources, string project, string into, params string[] more)
    {
        // A build server left running would hold the exported sources open.
        string[] arguments = ["publish", Path.Combine("src", project), "-c", "Release", "-o", into, "--nologo", "--disable-build-servers", .. more];
        var (exitCode, output, error) = Run("dotnet", sources, arguments);
        if (exitCode != 0)
        {
            var lines = (output + error).Split('\n');
            throw new InvalidOperationException($"{project} did not build.\n{string.Join('\n', lines.TakeLast(30))}");
        }
    }

    /// <summary>The new build names itself rightly, validates a workflow and serves the page with its files.</summary>
    private static async Task CheckAsync(string executable, string repository, string version, string home)
    {
        var named = Run(executable, repository, "version");
        if (named.ExitCode != 0 || named.Output.Trim() != version)
        {
            throw new InvalidOperationException($"The new build did not name itself {version}.\n{named.Output}{named.Error}");
        }

        var validated = Run(executable, repository, "validate", "direct");
        if (validated.ExitCode != 0)
        {
            throw new InvalidOperationException($"The new build did not validate the direct workflow.\n{validated.Output}{validated.Error}");
        }

        // A data folder of its own: the machine's server may be running, and holds the real one's lock.
        var serve = StartInfo(executable, repository, "serve", "--port", "0");
        serve.Environment[SalonHome.Variable] = home;
        using var process = Process.Start(serve)!;
        using var limit = new CancellationTokenSource(TimeSpan.FromSeconds(60));
        try
        {
            string? address = null;
            while (address is null && await process.StandardOutput.ReadLineAsync(limit.Token) is { } line)
            {
                const string prefix = "listening on ";
                address = line.StartsWith(prefix, StringComparison.Ordinal) ? line[prefix.Length..] : null;
            }

            if (address is null)
            {
                throw new InvalidOperationException($"The new build did not serve.\n{await process.StandardError.ReadToEndAsync(limit.Token)}");
            }

            using var http = new HttpClient();
            var html = await http.GetStringAsync(address, limit.Token);
            foreach (var pattern in new[] { "<link rel=\"stylesheet\" href=\"([^\"]+)\"", "<script src=\"([^\"]+)\"" })
            {
                var link = Regex.Match(html, pattern);
                if (!link.Success)
                {
                    throw new InvalidOperationException("The new build's page names no stylesheet or no script.");
                }

                using var response = await http.GetAsync($"{address}/{link.Groups[1].Value}", limit.Token);
                if (!response.IsSuccessStatusCode)
                {
                    throw new InvalidOperationException($"The new build answered {(int)response.StatusCode} for {link.Groups[1].Value}.");
                }
            }
        }
        catch (OperationCanceledException)
        {
            throw new InvalidOperationException("The new build did not serve its page within a minute.");
        }
        finally
        {
            if (!process.HasExited)
            {
                process.Kill(entireProcessTree: true);
            }

            await process.WaitForExitAsync();
        }
    }

    private static void Remove(string folder)
    {
        try
        {
            if (Directory.Exists(folder))
            {
                Persistently(() => Directory.Delete(folder, recursive: true));
            }
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            // The next install clears it; this one's result stands.
        }
    }

    /// <summary>What an install that was killed left in the data folder.</summary>
    private static void ClearLeftovers(InstalledBuilds builds)
    {
        foreach (var folder in Directory.GetDirectories(builds.Versions, ".staging-*")
            .Concat(Directory.GetDirectories(builds.Root, ".bin-*"))
            .Concat(Directory.GetDirectories(builds.Root, ".work-*")))
        {
            Remove(folder);
        }

        foreach (var file in Directory.GetFiles(builds.Root, "current-*"))
        {
            try
            {
                File.Delete(file);
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException)
            {
                // Held by something else; it names no version and does no harm where it is.
            }
        }
    }

    /// <summary>
    /// A program that has just ended, or a scanner, may hold a file for a moment longer, so a move or removal is
    /// tried for a few seconds.
    /// </summary>
    private static void Persistently(Action move)
    {
        for (var attempt = 1; ; attempt++)
        {
            try
            {
                move();
                return;
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException && attempt < 20)
            {
                Thread.Sleep(250);
            }
        }
    }

    private static ProcessStartInfo StartInfo(string fileName, string directory, params string[] arguments)
    {
        var info = new ProcessStartInfo(fileName)
        {
            WorkingDirectory = directory,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            RedirectStandardInput = true,
            // salon, git and dotnet all write UTF-8, whatever this process's console reads.
            StandardOutputEncoding = Encoding.UTF8,
            StandardErrorEncoding = Encoding.UTF8,
            UseShellExecute = false,
            CreateNoWindow = true,
        };
        foreach (var argument in arguments)
        {
            info.ArgumentList.Add(argument);
        }

        // Settings of a build that started this one would be applied to the build made here.
        foreach (var name in info.Environment.Keys.Where(k => k.StartsWith("MSBUILD", StringComparison.OrdinalIgnoreCase)).ToList())
        {
            info.Environment.Remove(name);
        }

        return info;
    }

    /// <summary>Output is what the program wrote as its result; warnings and errors come apart from it.</summary>
    private static (int ExitCode, string Output, string Error) Run(string fileName, string directory, params string[] arguments)
    {
        using var process = Process.Start(StartInfo(fileName, directory, arguments))!;
        process.StandardInput.Close();
        var error = process.StandardError.ReadToEndAsync();
        var output = process.StandardOutput.ReadToEnd();
        process.WaitForExit();
        return (process.ExitCode, output, error.Result);
    }
}
