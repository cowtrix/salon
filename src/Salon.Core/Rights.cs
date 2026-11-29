namespace Salon.Core;

/// <summary>
/// A named ability of a step beyond the baseline. Reading and writing the step's own worktree are the baseline and
/// are not rights.
/// </summary>
/// <param name="Name">What the right is called.</param>
/// <param name="Lets">What it lets a step do.</param>
public sealed record Right(string Name, string Lets);

/// <summary>
/// The rights salon knows, and the one place that says which tool names a step is offered. No I/O.
/// </summary>
public static class Rights
{
    /// <summary>Write under the step's territories (<see cref="Step.WriteScope"/>). Offers no tool of salon's.</summary>
    public const string Write = "write";

    /// <summary>Run the project's build and test and ask for their reports: <c>build</c>, <c>test</c> and <c>report</c>.</summary>
    public const string Checks = "checks";

    /// <summary>Name the task, with <see cref="TaskNames.Tool"/>.</summary>
    public const string Name = "name";

    /// <summary>Say the work cannot be done as asked, with <see cref="CannotDo.Tool"/>.</summary>
    public const string GiveUp = "give-up";

    /// <summary>Read pages of the web, from the hosts the repository offers. Offered by <c>rights</c> in salon.json.</summary>
    public const string WebRead = "web-read";

    /// <summary>Send queries to the one search provider the repository names. Offered by <c>rights</c> in salon.json.</summary>
    public const string Search = "search";

    /// <summary>The rights salon.json may offer, which are not in <see cref="All"/> until a step can hold them.</summary>
    public static IReadOnlyList<string> Offerable { get; } = [WebRead, Search];

    /// <summary>Every right, in the order the tools they offer are listed.</summary>
    public static IReadOnlyList<Right> All { get; } =
    [
        new(Write, "Write files under the territories the step is given."),
        new(Checks, "Run the project's build and test, and ask for the report of a failed test."),
        new(Name, "Give the task a name and an icon, once."),
        new(GiveUp, "Say the work cannot be done as asked, which ends the attempt."),
    ];

    /// <summary>
    /// Whether the step is offered the project's build and test: false for an author that writes only under docs/, and
    /// for a verifier of nothing but such authors.
    /// </summary>
    public static bool ChecksOffered(Step step, Workflow workflow) => ToolCommands.OfferedTo(step, workflow);

    /// <summary>
    /// Whether the step may name the task: it is the workflow's first provider step, on the task's first attempt, and
    /// the task has no name.
    /// </summary>
    public static bool NamingOffered(Step step, Workflow workflow, int attempt, bool taskNamed) =>
        attempt == 1 && !taskNamed && workflow.Steps.FirstOrDefault(s => s.RunsOnProvider)?.Id == step.Id;

    /// <summary>The rights a step holds, given whether it is offered checks and naming.</summary>
    public static IReadOnlyList<string> Held(Step step, bool checks, bool naming)
    {
        var held = new List<string>();
        if (step.Kind == StepKind.Author && step.WriteScope.Count > 0)
        {
            held.Add(Write);
        }

        if (checks)
        {
            held.Add(Checks);
        }

        if (naming)
        {
            held.Add(Name);
        }

        if (step.Kind == StepKind.Author)
        {
            held.Add(GiveUp);
        }

        return held;
    }

    /// <summary>The names of salon's tools a step is offered, in a fixed order.</summary>
    public static IReadOnlyList<string> ToolsOf(SalonConfig config, Step step, bool checks, bool naming)
    {
        var held = Held(step, checks, naming);
        var tools = new List<string>();
        foreach (var right in All)
        {
            if (!held.Contains(right.Name))
            {
                continue;
            }

            switch (right.Name)
            {
                case Checks:
                    tools.AddRange(ToolCommands.Available(config));
                    break;
                case Name:
                    tools.Add(TaskNames.Tool);
                    break;
                case GiveUp:
                    tools.Add(CannotDo.Tool);
                    break;
            }
        }

        return tools;
    }
}
