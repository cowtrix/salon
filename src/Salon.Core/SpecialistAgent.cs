namespace Salon.Core;

/// <summary>The agent of one Specialist: what it is told it is, and which plans hold its work. No I/O.</summary>
public static class SpecialistAgent
{
    /// <summary>What a plan's line begins with to say that the plan holds a Specialist's work: <c>Specialist: Migration</c>.</summary>
    public const string PlanLine = "Specialist:";

    /// <summary>Starts a task of its own, once for each key.</summary>
    public const string StartTask = "start_task";

    /// <summary>Lists its own tasks and where each stands.</summary>
    public const string OwnTasks = "own_tasks";

    /// <summary>Reads what one landing changed. Offered only where the grant has samples.</summary>
    public const string LandedChanges = "landed_changes";

    /// <summary>Records that it waits on a task, or takes the wait back.</summary>
    public const string WaitOnTask = "wait_on_task";

    /// <summary>Takes back a question or choice put to the person that is not yet answered.</summary>
    public const string Withdraw = "withdraw";

    /// <summary>The workflow of a proposal that names none, and the one whose brief carries the Specialist's line.</summary>
    public const string PlanWorkflow = "plan";

    /// <summary>Sets the emoji that stands for it on the page.</summary>
    public const string SetIcon = "set_icon";

    public static IReadOnlyList<string> Tools { get; } = [Desk.Note, SpecialistListening.Tool, StartTask, OwnTasks, WaitOnTask, Owner.RetryTask, Escalations.Tool, Questions.Ask, Questions.Choose, Withdraw, Desk.ProposeTask, PlanRequests.Ask, SetIcon, Desk.HandOver, .. Recommendable.Tools, .. BoardTools.All, .. BranchTools.All];

    /// <summary>What <see cref="StartTask"/> answers where it starts no task because of posts on the project board.</summary>
    /// <param name="posts">The posts, as a turn is told them.</param>
    public static string Untold(string posts) =>
        Texts.Fill("specialist-untold", new Dictionary<string, string> { ["startTool"] = StartTask, ["readTool"] = BoardTools.Read, ["posts"] = posts });

    /// <summary>The brief with the line that makes the plan it writes the Specialist's, added where the brief has none.</summary>
    public static string WithLine(string brief, string name) =>
        Holds(brief, name) ? brief : $"{brief.TrimEnd()}\n\nWrite this line in the plan's document, on a line of its own:\n\n{PlanLine} {name}";

    /// <summary>The brief of a task the Specialist proposed. Only a planning task's carries its line, as any other task writes no plan of its own.</summary>
    public static string ProposedBrief(string workflow, string brief, string name) =>
        workflow == PlanWorkflow ? WithLine(brief, name) : brief;

    public static bool Holds(string plan, string name) =>
        Named(plan).Any(named => string.Equals(named, name, StringComparison.OrdinalIgnoreCase));

    /// <summary>The names on the document's <c>Specialist:</c> lines.</summary>
    public static IEnumerable<string> Named(string plan) =>
        plan.ReplaceLineEndings("\n").Split('\n')
            .Where(line => line.StartsWith(PlanLine, StringComparison.OrdinalIgnoreCase))
            .Select(line => line[PlanLine.Length..].Trim().TrimEnd('.'));

    /// <summary>
    /// What a session that begins is told still waits of the Specialist's own: its proposals, forks and questions,
    /// each task it waits on, and each change it asked of a plan's owner that is not yet decided. Null where none waits.
    /// </summary>
    /// <param name="waits">Each task it waits on that has not ended, by id and address.</param>
    public static string? Waiting(ConversationState conversation, IReadOnlyList<(string Id, string Address)> waits, IReadOnlyList<(Address Plan, PlanRequest Request)> requests)
    {
        var sb = new System.Text.StringBuilder();
        var own = string.Join('\n', conversation.StillWaiting());
        if (own.Length > 0)
        {
            sb.Append("\nWhat you put to the user:\n\n").Append(Owner.Fenced(own)).Append('\n');
        }

        foreach (var (id, address) in waits)
        {
            sb.Append($"\nYou wait on task {address} (task id `{id}`), which has not ended.\n");
        }

        foreach (var (plan, request) in requests)
        {
            sb.Append($"\nRequest {request.Number}, a change you asked of the owner of plan {plan}, is not yet decided. You wrote:\n\n");
            sb.Append(Owner.Fenced(request.Words)).Append('\n');
        }

        return sb.Length == 0 ? null : "## What still waits\n" + sb;
    }

    /// <summary>
    /// What a Specialist may propose a task with: each workflow of the repository with its steps and all that it writes,
    /// and how one is assembled where none fits. Empty where the repository has no workflow.
    /// </summary>
    /// <param name="workflows">The repository's workflows by name, which the grant does not narrow here.</param>
    /// <param name="writes">Per workflow, where its agents may write; a workflow left out is one whose reach is not known.</param>
    /// <param name="shapes">Per workflow, its steps and loops in a line, as <see cref="Desk.Shape"/> gives them.</param>
    public static string Proposing(IReadOnlyList<string> workflows, IReadOnlyDictionary<string, IReadOnlyList<string>> writes, IReadOnlyDictionary<string, string> shapes, SalonConfig? config) =>
        workflows.Count == 0 ? "" : "\n\n" + Texts.Fill("specialist-proposing", new Dictionary<string, string>
        {
            ["lines"] = string.Join('\n', workflows.Select(w => $"- {Desk.Named(w, writes)}{(shapes.TryGetValue(w, out var shape) ? $": {shape}." : "")}")),
            ["assembling"] = Desk.Assembling(config, specialist: true),
        });

    /// <summary>The standing text of a session, which is all a session that begins again has besides the conversation's log.</summary>
    /// <param name="folder">The checkout the agent reads.</param>
    /// <param name="grant">What the Specialist may do now, with the objective the person accepted.</param>
    /// <param name="plans">The paths of the plans that hold its work.</param>
    /// <param name="notes">Its notes already rendered, or empty for none.</param>
    /// <param name="listeners">The listeners in effect on this machine.</param>
    /// <param name="icon">The emoji it has set, or null where it has set none.</param>
    /// <param name="told">What each granted workflow is, in the order of the grant; null where it is not known, and the workflows are then named only.</param>
    /// <param name="proposing">What <see cref="Proposing"/> gave, or empty where the repository's workflows are not known.</param>
    public static string Standing(string repository, string folder, Specialist grant, IReadOnlyList<ListenerRule> listeners, IReadOnlyList<string> plans, string notes, string? icon, IReadOnlyList<WorkflowTold>? told = null, string proposing = "")
    {
        var definition = grant.Definition;
        return Texts.Fill("specialist", new Dictionary<string, string>
        {
            ["name"] = definition.Name,
            ["board"] = BoardTools.Standing().TrimEnd(),
            ["repository"] = repository,
            ["folder"] = folder,
            ["goal"] = definition.Goal,
            ["progress"] = definition.Progress,
            ["sources"] = Listed(definition.Sources),
            ["territory"] = $"{definition.Territory}: {Listed(grant.Writes)}",
            ["workflows"] = told is null || told.Count == 0
                ? Listed(definition.Workflows)
                : "\n" + string.Join('\n', told.Select(w => WorkflowLine(w, grant.Writes))),
            ["rights"] = definition.Rights.Count == 0 ? "none" : string.Join(", ", definition.Rights.Select(Right)),
            ["cap"] = definition.Cap.ToString(System.Globalization.CultureInfo.InvariantCulture),
            ["reads"] = Listed(definition.Reads),
            ["reading"] = Reading(definition.Reads),
            ["samples"] = definition.Samples is null
                ? ""
                : "\n\n" + Texts.Fill("specialist-samples", new Dictionary<string, string> { ["landedTool"] = LandedChanges }),
            ["listeners"] = string.Join('\n', listeners.Select(SpecialistListening.Line)),
            ["listenersTool"] = SpecialistListening.Tool,
            ["startTool"] = StartTask,
            ["ownTool"] = OwnTasks,
            ["waitTool"] = WaitOnTask,
            ["askTool"] = Questions.Ask,
            ["chooseTool"] = Questions.Choose,
            ["withdrawTool"] = Withdraw,
            ["proposeTool"] = Desk.ProposeTask,
            ["proposing"] = proposing,
            ["askChangeTool"] = PlanRequests.Ask,
            ["iconTool"] = SetIcon,
            ["readWaiting"] = Recommendable.Read,
            ["recommend"] = Recommendable.Recommend,
            ["withdrawRecommendation"] = Recommendable.Withdraw,
            ["reasonLimit"] = Recommendable.ReasonLimit.ToString(System.Globalization.CultureInfo.InvariantCulture),
            ["icon"] = icon is null ? "You have set no icon, so the page shows the first letter of your name." : $"Your icon is set to {icon}.",
            ["plans"] = plans.Count == 0
                ? "No committed plan has your line yet."
                : $"The committed plans with your line are:\n\n{string.Join('\n', plans.Select(p => $"- `{p}`"))}",
            ["notes"] = notes.Length == 0 ? "You have no notes yet." : notes,
        });
    }

    /// <summary>How to use the tools of what the grant reads; empty where it reads nothing.</summary>
    private static string Reading(IReadOnlyList<string> reads)
    {
        var told = "";
        if (reads.Contains(SpecialistDefinition.ReadsFriction))
        {
            told += "\n\n" + Texts.Fill("specialist-reads-friction", new Dictionary<string, string>
            {
                ["listFriction"] = Desk.ListFriction,
                ["frictionListed"] = $"{Desk.FrictionListed}",
            });
        }

        if (reads.Contains(SpecialistDefinition.ReadsFeedback))
        {
            told += "\n\n" + Texts.Fill("specialist-reads-feedback", new Dictionary<string, string>
            {
                ["listFeedback"] = Desk.ListFeedback,
                ["readFeedback"] = Desk.ReadFeedback,
                ["markFeedback"] = Desk.MarkFeedback,
            });
        }

        return told;
    }

    /// <summary>What the session is told of one granted workflow, read from where the repository has it.</summary>
    /// <param name="BuiltIn">One of salon's own workflows, where otherwise a file of the repository's.</param>
    /// <param name="Shape">Its steps and loops in a line, as <see cref="Desk.Shape"/> gives them; null where it could not be read.</param>
    /// <param name="Scopes">The write scopes of its authoring steps, as the workflow has them; null where it could not be read.</param>
    public sealed record WorkflowTold(string Name, bool BuiltIn, string? Shape, IReadOnlyList<string>? Scopes);

    /// <summary>A source and the commit that last changed it; null where it is not in the commit or no recent commit changed it.</summary>
    /// <param name="Before">What the last turn that answered was told of it: a commit, empty where it was told as older than the commits looked at, null where there was none.</param>
    /// <param name="Looked">Where there is no commit and the source exists, how many commits were looked at; 0 where it is not in the commit.</param>
    /// <param name="Changed">Where there is no commit: the two heads, compared whole, showed it changed since the last turn that answered.</param>
    public sealed record SourceTold(string Path, string? Commit, string? Before, int Looked = 0, bool Changed = false)
    {
        /// <summary>For a pattern, each file it matches, and each it matched at the last turn that answered and no longer does; null for a path.</summary>
        public IReadOnlyList<SourceTold>? Files { get; init; }

        /// <summary>A pattern's file that it did not match at the last turn that answered.</summary>
        public bool Added { get; init; }

        /// <summary>A pattern's file that is no longer there.</summary>
        public bool Gone { get; init; }

        /// <summary>How many commits back <see cref="Commit"/> is; the greatest where it is not among those looked at.</summary>
        public int Age { get; init; } = int.MaxValue;

        public bool SinceLastTurn => Added || Gone || (Commit is null ? Changed : Before is not null && Before != Commit);
    }

    /// <summary>The most files of a pattern that are all named. Beyond it, only those that changed since the last turn are.</summary>
    public const int MostNamed = 20;

    /// <summary>One granted workflow as the standing text has it: its kind, its steps, and where it writes within the grant.</summary>
    public static string WorkflowLine(WorkflowTold workflow, IReadOnlyList<string> grant)
    {
        var kind = workflow.BuiltIn ? "built in" : "a file of the repository's own";
        return workflow is { Shape: { } shape, Scopes: { } scopes }
            ? $"  - `{workflow.Name}`, {kind}. Steps: {shape}. {WritesText(scopes, grant)}"
            : $"  - `{workflow.Name}`, {kind}. It could not be read, so its steps and where it writes are not known.";
    }

    /// <summary>
    /// Where a task of the workflow writes under a Specialist's grant: a path must be within a step's scope and the
    /// grant both. Said plainly where it writes nowhere.
    /// </summary>
    public static string WritesText(IReadOnlyList<string> scopes, IReadOnlyList<string> grant)
    {
        if (scopes.Count == 0)
        {
            return "It writes nowhere: no step of it may write a file.";
        }

        var within = new List<string>();
        foreach (var scope in scopes)
        {
            foreach (var allowed in grant)
            {
                var said = Globs.Within(scope, allowed) ? $"`{scope}`"
                    : Globs.Within(allowed, scope) ? $"`{allowed}`"
                    : Globs.Overlaps(scope, allowed) ? $"`{scope}` where also within `{allowed}`"
                    : null;
                if (said is not null && !within.Contains(said))
                {
                    within.Add(said);
                }
            }
        }

        return within.Count == 0
            ? "It writes nowhere within your territory: its steps write only outside it."
            : $"It writes within your territory at {string.Join(", ", within)}.";
    }

    /// <summary>
    /// What a turn is told of where the repository stands: the branch and commit of the main checkout, and the commit
    /// that last changed each source, marked where it differs from what the previous turn was told.
    /// </summary>
    /// <param name="branch">The branch checked out, or null where a commit is.</param>
    public static string RevisionsText(string? branch, string commit, IReadOnlyList<SourceTold> sources)
    {
        var lines = new List<string>
        {
            branch is null
                ? $"At the start of this turn the main checkout is at commit `{Short(commit)}`, on no branch."
                : $"At the start of this turn the main checkout is on the branch `{branch}`, at commit `{Short(commit)}`.",
        };
        if (sources.Count > 0)
        {
            lines.Add("The commit that last changed each of your sources:");
            foreach (var source in sources)
            {
                if (source.Files is { } files)
                {
                    PatternLines(lines, source.Path, files);
                }
                else
                {
                    lines.Add(SourceLine(source));
                }
            }
        }

        return string.Join('\n', lines);
    }

    private static void PatternLines(List<string> lines, string pattern, IReadOnlyList<SourceTold> files)
    {
        var count = files.Count(f => !f.Gone);
        lines.Add(count switch
        {
            0 => $"- `{pattern}`: matches no file in this commit.",
            1 => $"- `{pattern}`: matches 1 file.",
            _ => $"- `{pattern}`: matches {count} files.",
        });

        var named = count <= MostNamed ? files : [.. files.Where(f => f.SinceLastTurn)];
        lines.AddRange(named.Select(f => "  " + SourceLine(f)));

        var rest = count <= MostNamed ? [] : files.Where(f => !f.SinceLastTurn).ToList();
        if (rest.Count > 0)
        {
            var who = rest.Count == count ? (count == 1 ? "1 file" : $"{count} files") : rest.Count == 1 ? "1 other file" : $"{rest.Count} other files";
            var newest = rest.Where(f => f.Commit is not null && f.Age < int.MaxValue).MinBy(f => f.Age);
            lines.Add(newest is null
                ? $"  - {who}, none changed within the commits looked at."
                : $"  - {who}, the newest commit among them `{Short(newest.Commit!)}`.");
        }
    }

    private static string SourceLine(SourceTold s)
    {
        if (s.Gone)
        {
            return $"- `{s.Path}`: gone since your last turn" + (string.IsNullOrEmpty(s.Before) ? "." : $", when it was `{Short(s.Before)}`.");
        }

        if (s.Commit is null)
        {
            return s.Looked == 0
                ? $"- `{s.Path}`: not in this commit."
                : s.Changed
                    ? $"- `{s.Path}`: it exists, and changed since your last turn, but its commit is not among the {s.Looked} commits looked at" +
                        (string.IsNullOrEmpty(s.Before) ? "." : $"; it was `{Short(s.Before)}`.")
                    : $"- `{s.Path}`: it exists, and last changed before the {s.Looked} commits looked at.";
        }

        var line = $"- `{s.Path}`: `{Short(s.Commit)}`";
        if (s.Added)
        {
            return line + ", added since your last turn";
        }

        return s.Before is null || s.Before == s.Commit
            ? line
            : s.Before.Length == 0
                ? line + ", changed since your last turn, when it last changed before the commits then looked at"
                : line + $", changed since your last turn, when it was `{Short(s.Before)}`";
    }

    private static string Short(string commit) => commit.Length <= 12 ? commit : commit[..12];

    private static string Listed(IReadOnlyList<string> values) =>
        values.Count == 0 ? "none" : string.Join(", ", values.Select(v => $"`{v}`"));

    private static string Right(StepRight right) =>
        right.Any ? $"{right.Name} (any host)" : right.Hosts is { Count: > 0 } hosts ? $"{right.Name} ({string.Join(", ", hosts)})" : right.Name;
}
