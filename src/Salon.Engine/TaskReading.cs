using System.Text.Json;
using System.Text.RegularExpressions;
using Salon.Core;

namespace Salon.Engine;

/// <summary>
/// A task is continued by whichever build is in use, so one that another build wrote may hold what this one cannot
/// read. It is then refused before anything is written to it: a move made on a log read only in part would be wrong.
/// </summary>
internal static partial class TaskReading
{
    /// <summary>Refuses a task whose files this build cannot read in full. A file that is not there is not refused here.</summary>
    public static void Require(string directory, string taskId)
    {
        Require(directory, taskId, "workflow.json", SalonJson.ParseWorkflow);
        Require(directory, taskId, "task.json", TaskInfoJson.Read);
        if (new EventStore(Path.Combine(directory, "events.jsonl")).ReadFrom(0).Problem is { } problem)
        {
            throw Refusal(directory, taskId, "events.jsonl", problem);
        }
    }

    /// <summary>What <paramref name="parse"/> makes of a file of the task, which must be there.</summary>
    public static T Read<T>(string directory, string taskId, string file, Func<string, T> parse)
    {
        try
        {
            return parse(File.ReadAllText(Path.Combine(directory, file)));
        }
        catch (Exception e) when (e is JsonException or NotSupportedException)
        {
            throw Refusal(directory, taskId, file, e.Message);
        }
    }

    private static void Require<T>(string directory, string taskId, string file, Func<string, T> parse)
    {
        if (File.Exists(Path.Combine(directory, file)))
        {
            Read(directory, taskId, file, parse);
        }
    }

    public static SalonSetupException Refusal(string directory, string taskId, string file, string fault)
    {
        var cannot = $"and this build cannot read its {file}: {fault.TrimEnd('.')}.";
        return new SalonSetupException(SetupError.TaskUnreadable, WrittenBy(directory) is { } build
            ? $"Task '{taskId}' was written by salon {build.Named}, {cannot} Make that build the one in use with 'salon install {build.Commit}', restart 'salon serve' and continue the task again, or start the work again as a new task."
            : $"Task '{taskId}' was written by a build of salon it does not name, {cannot} Start the work again as a new task.");
    }

    /// <summary>The build of the last attempt the log tells of, or else the one that started the task. Null where neither names a commit.</summary>
    private static (string Named, string Commit)? WrittenBy(string directory)
    {
        var named = LastAttemptBy(directory) ?? StartedBy(directory);

        // The files are not to be trusted to hold a commit, and what is named here is offered as a command.
        return named is not null && Build().Match(named) is { Success: true } match ? (named, match.Groups[1].Value) : null;
    }

    private static string? LastAttemptBy(string directory)
    {
        try
        {
            return new EventStore(Path.Combine(directory, "events.jsonl")).ReadFrom(0).Events
                .OfType<StepStarted>().LastOrDefault(s => s.BuildVersion.Length > 0)?.BuildVersion;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            return null;
        }
    }

    private static string? StartedBy(string directory)
    {
        try
        {
            using var info = JsonDocument.Parse(File.ReadAllText(Path.Combine(directory, "task.json")));
            return info.RootElement.ValueKind == JsonValueKind.Object
                && info.RootElement.TryGetProperty("version", out var version) && version.ValueKind == JsonValueKind.String
                ? version.GetString()
                : null;
        }
        catch (Exception e) when (e is JsonException or IOException or UnauthorizedAccessException)
        {
            return null;
        }
    }

    [GeneratedRegex(@"\A(?:dev )?([0-9a-f]{7,40})\z")]
    private static partial Regex Build();
}
