using System.Diagnostics;
using System.Text;
using Salon.SourceControl;

namespace Salon.Engine.Tests;

/// <summary>
/// A repository that a test process makes once, whole before its first copy, and that each test wanting one like it
/// copies, so that setting one up starts no git. No test writes to the template, and what git puts in its
/// configuration names no folder of its own, so none of a copy's does.
/// </summary>
internal sealed class GitTemplate
{
    private readonly Lazy<string> _folder;

    public GitTemplate(Action<string> make) => _folder = new(() =>
    {
        var folder = Path.Combine(Path.GetTempPath(), "salon-tests", "template-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(folder);
        AppDomain.CurrentDomain.ProcessExit += (_, _) => Remove(folder);
        make(folder);
        return folder;
    });

    /// <summary>A repository on <c>main</c> with a person to commit as and no commit.</summary>
    public static GitTemplate Initialised { get; } = new(folder =>
    {
        Run(folder, "init", "--quiet", "--initial-branch", "main");
        Run(folder, "config", "user.name", "test");
        Run(folder, "config", "user.email", "test@localhost");
        Run(folder, "config", "core.autocrlf", "false");
    });

    public void CopyTo(string folder)
    {
        var template = _folder.Value;
        Directory.CreateDirectory(folder);
        foreach (var directory in Directory.EnumerateDirectories(template, "*", SearchOption.AllDirectories))
        {
            Directory.CreateDirectory(Path.Combine(folder, Path.GetRelativePath(template, directory)));
        }

        // A copied file keeps the read-only mark git puts on objects.
        foreach (var file in Directory.EnumerateFiles(template, "*", SearchOption.AllDirectories))
        {
            File.Copy(file, Path.Combine(folder, Path.GetRelativePath(template, file)));
        }
    }

    /// <summary>Removes a copy or a template, as far as it can be.</summary>
    public static void Remove(string folder)
    {
        try
        {
            foreach (var file in Directory.EnumerateFiles(folder, "*", SearchOption.AllDirectories))
            {
                File.SetAttributes(file, FileAttributes.Normal);
            }

            Directory.Delete(folder, recursive: true);
        }
        catch (IOException)
        {
        }
        catch (UnauthorizedAccessException)
        {
        }
    }

    public static string Run(string folder, params string[] arguments)
    {
        var (exit, output) = TryRun(folder, arguments);
        return exit == 0 ? output : throw new InvalidOperationException($"git {string.Join(' ', arguments)}: {output}");
    }

    public static (int ExitCode, string Output) TryRun(string folder, params string[] arguments)
    {
        var info = GitProgram.Installed.StartInfo();
        info.WorkingDirectory = folder;
        info.RedirectStandardOutput = true;
        info.RedirectStandardError = true;
        info.UseShellExecute = false;
        info.StandardOutputEncoding = Encoding.UTF8;
        info.StandardErrorEncoding = Encoding.UTF8;
        foreach (var argument in arguments)
        {
            info.ArgumentList.Add(argument);
        }

        using var process = Process.Start(info)!;
        var error = process.StandardError.ReadToEndAsync();
        var output = process.StandardOutput.ReadToEnd();
        process.WaitForExit();
        return (process.ExitCode, (output + error.Result).Trim());
    }
}
