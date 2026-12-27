using System.ComponentModel;
using System.Diagnostics;
using System.Text;

namespace Salon.SourceControl;

/// <summary>What a run of git said. <see cref="Output"/> is standard output with standard error after it; <see cref="Stdout"/> is the first alone.</summary>
internal sealed record GitResult(int ExitCode, string Output, string Stdout);

/// <summary>
/// Starts the <c>git</c> executable: an argument list, no shell, standard input closed, after what is given there, output read.
/// <paramref name="intercept"/> is for tests: it may answer a call itself, and answers null to let git have it.
/// So are <paramref name="program"/>, in place of the installed git, and <paramref name="inherited"/>, which is
/// given to <see cref="GitProgram.StartInfo"/>.
/// </summary>
internal sealed class GitProcess(
    Func<IReadOnlyList<string>, GitResult?>? intercept = null,
    GitProgram? program = null,
    Action<IDictionary<string, string?>>? inherited = null)
{
    public GitResult Run(IReadOnlyList<string> arguments, string workingDirectory, IReadOnlyDictionary<string, string>? environment = null, string? input = null)
    {
        if (intercept?.Invoke(arguments) is { } answered)
        {
            return answered;
        }

        var (exitCode, stdout, error) = Start(arguments, workingDirectory, environment, output => output.ReadToEnd(), input);
        return new GitResult(exitCode, error.Length == 0 ? stdout : stdout + error, stdout);
    }

    /// <summary>As <see cref="Run"/>, with standard output as the bytes git wrote, which decoding it would lose.</summary>
    public (int ExitCode, byte[] Stdout, string Error) RunForBytes(IReadOnlyList<string> arguments, string workingDirectory, string? input = null)
    {
        if (intercept?.Invoke(arguments) is { } answered)
        {
            return (answered.ExitCode, Encoding.UTF8.GetBytes(answered.Stdout), answered.Output);
        }

        return Start(
            arguments,
            workingDirectory,
            null,
            output =>
            {
                // The stream beneath the reader, which has read nothing yet: it would take a byte order mark for its own.
                var bytes = new MemoryStream();
                output.BaseStream.CopyTo(bytes);
                return bytes.ToArray();
            },
            input);
    }

    private (int ExitCode, T Stdout, string Error) Start<T>(
        IReadOnlyList<string> arguments,
        string workingDirectory,
        IReadOnlyDictionary<string, string>? environment,
        Func<StreamReader, T> read,
        string? input = null)
    {
        var info = (program ?? GitProgram.Installed).StartInfo(inherited);
        info.WorkingDirectory = workingDirectory;
        info.RedirectStandardOutput = true;
        info.RedirectStandardError = true;
        info.RedirectStandardInput = true;
        info.UseShellExecute = false;
        info.CreateNoWindow = true;
        info.StandardOutputEncoding = Encoding.UTF8;
        info.StandardErrorEncoding = Encoding.UTF8;

        // No byte order mark, which git would take for part of the first line.
        info.StandardInputEncoding = new UTF8Encoding(encoderShouldEmitUTF8Identifier: false);

        foreach (var argument in arguments)
        {
            info.ArgumentList.Add(argument);
        }

        foreach (var (key, value) in environment ?? new Dictionary<string, string>())
        {
            info.Environment[key] = value;
        }

        try
        {
            using var process = Process.Start(info) ?? throw new SourceControlException("Could not start 'git'.");
            var stderr = process.StandardError.ReadToEndAsync();

            // git answers while it is still reading: written apart from the reading, or a long list blocks both sides.
            var writing = Task.CompletedTask;
            if (input is null)
            {
                process.StandardInput.Close();
            }
            else
            {
                writing = Task.Run(() => Write(process.StandardInput, input));
            }

            var stdout = read(process.StandardOutput);
            writing.GetAwaiter().GetResult();
            process.WaitForExit();
            return (process.ExitCode, stdout, stderr.GetAwaiter().GetResult());
        }
        catch (Win32Exception e)
        {
            throw new SourceControlException($"Could not start 'git' in '{workingDirectory}': {e.Message}");
        }
    }

    private static void Write(StreamWriter standardInput, string input)
    {
        try
        {
            standardInput.Write(input);
            standardInput.Close();
        }
        catch (IOException)
        {
            // git ended before it had read all: its exit code and standard error say why.
        }
    }
}

/// <summary>Deleting a folder an agent may have written in, by salon and never through a link.</summary>
internal static class Folders
{
    /// <summary>
    /// Deletes a directory salon is done with. One a process still holds a file in is left where it is: false is returned.
    /// </summary>
    public static bool Discard(string path, TimeSpan? wait = null)
    {
        var until = DateTime.UtcNow + (wait ?? TimeSpan.FromSeconds(3));
        while (true)
        {
            try
            {
                if (Directory.Exists(path))
                {
                    DeleteDirectory(path);
                }

                return true;
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException)
            {
                if (DateTime.UtcNow >= until)
                {
                    return false;
                }

                Thread.Sleep(100);
            }
        }
    }

    /// <summary>Links are removed, never followed.</summary>
    public static void DeleteDirectory(string path)
    {
        var directory = new DirectoryInfo(path);
        if (!directory.Attributes.HasFlag(FileAttributes.ReparsePoint))
        {
            foreach (var entry in directory.EnumerateFileSystemInfos())
            {
                if (entry is DirectoryInfo)
                {
                    DeleteDirectory(entry.FullName);
                }
                else
                {
                    if (!entry.Attributes.HasFlag(FileAttributes.ReparsePoint))
                    {
                        entry.Attributes = FileAttributes.Normal;
                    }

                    entry.Delete();
                }
            }
        }

        directory.Attributes &= ~FileAttributes.ReadOnly;
        directory.Delete();
    }
}
