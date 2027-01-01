using Salon.Providers;

namespace Salon.Cli;

/// <summary>
/// Which command lines stay open inside a task's step, where <see cref="StepMark"/> is set. It lists what is open,
/// and all else is the person's: a command added later is refused there until it is listed. List only what changes
/// no record.
/// </summary>
internal static class InsideStep
{
    /// <summary>What to answer instead of running the line; null where it may run.</summary>
    public static string? Refusal(string[] args, Variables variables)
    {
        if (!StepMark.Marked(name => variables(name)))
        {
            return null;
        }

        // How a command is to be run does not change what it does.
        var line = args is [TaskLauncher.Detached, .. var attached] ? attached : args;
        line = line is [Program.Wait, .. var first] ? first : line is [.. var last, Program.Wait] ? last : line;
        return Open(line)
            ? null
            : $"salon {Named(line)} is the person's to run, and this is inside a task's step: {StepMark.Variable} is set.";
    }

    // `specialist show` and `explain` only show, and are not here: each can bring a Specialist's record up to date as it
    // looks, `explain` for a task that the Specialist delegated.
    private static bool Open(string[] line) => line is
        ["validate" or "status" or "friction" or "measure" or "version", ..]
        or ["profile", "preview", ..]
        or ["plan", "check" or "show", ..]
        or ["followup", "list", ..]
        or ["repos"]
        or ["reach", "devices"]
        // What the look tool starts: it serves made-up data.
        or ["serve", "--mock", ..];

    private static string Named(string[] line) => line switch
    {
        ["desk" or "eval" or "feedback" or "followup" or "plan" or "profile" or "reach" or "repos" or "specialist", var sub, ..] => $"{line[0]} {sub}",
        [var command, ..] => command,
        [] => "with no command",
    };
}
