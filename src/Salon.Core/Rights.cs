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
    /// <summary>Write under the step's territories (<see cref="Step.WriteScope"/>), delete files with <see cref="DeleteFiles.Tool"/>, and copy and move them with <see cref="CopyFiles.Copy"/> and <see cref="CopyFiles.Move"/>. In a repository with a submodule, move its pointer with <see cref="MoveSubmodule.Tool"/>.</summary>
    public const string Write = "write";

    /// <summary>Run the project's build and test and ask for their reports: <c>build</c>, <c>test</c> and <c>report</c>.</summary>
    public const string Checks = "checks";

    /// <summary>Name the task, with <see cref="TaskNames.Tool"/>.</summary>
    public const string Name = "name";

    /// <summary>Say the work cannot be done as asked, with <see cref="CannotDo.Tool"/>.</summary>
    public const string GiveUp = "give-up";

    /// <summary>Say what the step's change does, for its commit message, with <see cref="DescribeChange.Tool"/>.</summary>
    public const string Describe = "describe";

    /// <summary>Leave the person something to try once the task's work has merged, with <see cref="LeaveFollowUp.Tool"/>.</summary>
    public const string FollowUp = "follow-up";

    /// <summary>Leave the note for the owner of a plan, with <see cref="PlanNotes.Tool"/>.</summary>
    public const string PlanNote = "plan-note";

    /// <summary>Tick and split the steps of a plan the task builds, with <see cref="PlanStepTool.Tool"/>.</summary>
    public const string PlanStep = "plan-step";

    /// <summary>Put questions and choices to the person, with <see cref="Questions.Ask"/> and <see cref="Questions.Choose"/>.</summary>
    public const string Question = "question";

    /// <summary>Report how a step went, with <see cref="AgentReports.Tool"/>.</summary>
    public const string SendFindings = "findings";

    /// <summary>Say what got in the step's way, with <see cref="ReportFriction.Tool"/>.</summary>
    public const string SayFriction = "friction";

    /// <summary>
    /// Read and post on the project board, with <see cref="BoardTools.All"/>. Every author holds it and no other step
    /// does, as a reviewer shares no board with the author it judges. Nothing grants it.
    /// </summary>
    public const string Board = "board";

    /// <summary>Read pages of the web, from the hosts the repository offers. Offered by <c>rights</c> in salon.json.</summary>
    public const string WebRead = "web-read";

    /// <summary>Send queries to the one search provider the repository names. Offered by <c>rights</c> in salon.json.</summary>
    public const string Search = "search";

    /// <summary>The rights salon.json may offer, which are not in <see cref="All"/> until a step can hold them.</summary>
    public static IReadOnlyList<string> Offerable { get; } = [WebRead, Search];

    /// <summary>Every right, in the order the tools they offer are listed.</summary>
    public static IReadOnlyList<Right> All { get; } =
    [
        new(Write, "Write files under the territories the step is given, delete them with `delete`, and copy and move them with `copy` and `move`."),
        new(Checks, "Run the project's build, test and other checks, and ask for the report of a failed test."),
        new(Name, "Give the task a name and an icon, once."),
        new(GiveUp, "Say the work cannot be done as asked, which ends the attempt."),
        new(Describe, "Say what the step's change does, for its commit message."),
        new(FollowUp, "Leave a follow-up for the person, in a task that belongs to no plan."),
        new(PlanNote, "Leave the note for the agent that will own a plan the step writes."),
        new(PlanStep, "Tick the steps of a plan the task builds, and split them into parts."),
        new(Question, "Ask the person a question, or put a choice to them, before the plan is written."),
        new(SendFindings, "Report the findings of a step, and an author's verdict."),
        new(SayFriction, "Say what got in the step's way."),
        new(Board, "Read the project board, post on it and withdraw a post of the step's own."),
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

    /// <summary>
    /// Why the rights a step is granted are not what the repository offers: a right it does not offer, hosts off its list,
    /// <c>any</c> while it is not offered, or a grant that says nothing of what it reaches. A narrower list is accepted;
    /// a grant never widens. Empty when none is broken.
    /// </summary>
    public static IReadOnlyList<string> Refusals(Step step, SalonConfig config)
    {
        var problems = new List<string>();
        if (step.Rights is { Count: > 0 } && step.Kind != StepKind.Author)
        {
            problems.Add($"Step '{step.Id}' writes nothing, and may not be granted rights. Only an author may.");
        }

        problems.AddRange(Refusals($"Step '{step.Id}'", step.Rights ?? [], config));
        return problems;
    }

    /// <summary>The same for the rights granted to anything else, which <paramref name="who"/> names as the start of a sentence.</summary>
    public static IReadOnlyList<string> Refusals(string who, IReadOnlyList<StepRight> rights, SalonConfig config)
    {
        var problems = new List<string>();
        var named = new HashSet<string>(StringComparer.Ordinal);
        foreach (var right in rights)
        {
            if (!named.Add(right.Name))
            {
                problems.Add($"{who} is granted the right '{right.Name}' more than once.");
                continue;
            }

            switch (right.Name)
            {
                case WebRead:
                    if (config.Rights?.WebRead is not { } offered)
                    {
                        problems.Add(NotOffered(who, right.Name, config));
                        break;
                    }

                    var hosts = right.Hosts ?? [];
                    if (right.Any && hosts.Count > 0)
                    {
                        problems.Add($"{who} is granted '{WebRead}' for both a list of hosts and any host. It may have one or the other.");
                    }
                    else if (right.Any)
                    {
                        if (!offered.Any)
                        {
                            problems.Add($"{who} is granted '{WebRead}' for any host, which the repository does not offer. It offers: "
                                + (offered.Hosts.Count == 0 ? "no host." : $"{string.Join(", ", offered.Hosts)}."));
                        }
                    }
                    else if (hosts.Count == 0)
                    {
                        problems.Add($"{who} is granted '{WebRead}' with no host, so it could read nothing. Name hosts, or any.");
                    }
                    else
                    {
                        foreach (var host in hosts.Where(h => h is null || !offered.Hosts.Contains(h, StringComparer.OrdinalIgnoreCase)))
                        {
                            problems.Add($"{who} is granted '{WebRead}' for the host '{host}', which the repository does not offer. It offers: "
                                + (offered.Hosts.Count == 0 ? "no host." : $"{string.Join(", ", offered.Hosts)}."));
                        }
                    }

                    break;

                case Search:
                    if (config.Rights?.Search is null)
                    {
                        problems.Add(NotOffered(who, right.Name, config));
                    }
                    else if (right.Any || right.Hosts is not null)
                    {
                        problems.Add($"{who} gives '{Search}' hosts, and it takes none.");
                    }

                    break;

                default:
                    problems.Add(NotOffered(who, right.Name, config));
                    break;
            }
        }

        return problems;
    }

    private static string NotOffered(string who, string name, SalonConfig config)
    {
        var offered = new List<string>();
        if (config.Rights?.WebRead is not null)
        {
            offered.Add(WebRead);
        }

        if (config.Rights?.Search is not null)
        {
            offered.Add(Search);
        }

        return $"{who} is granted the right '{name}', which the repository does not offer. "
            + (offered.Count == 0 ? "It offers none." : $"It offers: {string.Join(", ", offered)}.");
    }

    /// <summary>
    /// The workflow with rights added after its steps' own, by step id, so that <see cref="Refusals(Step, SalonConfig)"/>
    /// sees a right given twice. An id the workflow lacks adds nothing: the caller refuses it.
    /// </summary>
    public static Workflow Adding(Workflow workflow, IReadOnlyDictionary<string, IReadOnlyList<StepRight>> added) =>
        workflow with { Steps = [.. workflow.Steps.Select(s => added.TryGetValue(s.Id, out var more) ? s with { Rights = [.. s.Rights ?? [], .. more] } : s)] };

    /// <summary>The granted rights a step holds: an author's. A verifier holds none, whatever its step says.</summary>
    public static IReadOnlyList<StepRight> HeldBy(Step step) => step.Kind == StepKind.Author ? step.Rights ?? [] : [];

    /// <summary>
    /// Whether two workflows grant the same: each step the same rights, reaching the same hosts. A null workflow, and a
    /// step that holds none, grant nothing.
    /// </summary>
    public static bool SameGrants(Workflow? one, Workflow? other) => Grants(one).SetEquals(Grants(other));

    private static HashSet<string> Grants(Workflow? workflow) =>
    [
        .. from step in workflow?.Steps ?? []
           from right in step.Rights ?? []
           select string.Join('\n', [step.Id, right.Name, right.Any ? "any" : "",
               .. (right.Hosts ?? []).Select(h => h?.ToLowerInvariant() ?? "").Distinct().Order(StringComparer.Ordinal)]),
    ];

    /// <summary>
    /// The rights a step holds, given whether it is offered checks, naming and questions, whether its task builds steps
    /// of a plan and whether its task may leave a follow-up.
    /// </summary>
    public static IReadOnlyList<string> Held(Step step, bool checks, bool naming, bool asking = false, bool planSteps = false, bool followUps = false)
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
            held.Add(Describe);
        }

        if (followUps && step.Kind == StepKind.Author)
        {
            held.Add(FollowUp);
        }

        if (PlanNotes.OfferedTo(step))
        {
            held.Add(PlanNote);
        }

        if (planSteps && PlanStepTool.OfferedTo(step))
        {
            held.Add(PlanStep);
        }

        if (asking && step.Kind == StepKind.Author)
        {
            held.Add(Question);
        }

        if (step.Kind is StepKind.Author or StepKind.Verify)
        {
            held.Add(SendFindings);
            held.Add(SayFriction);
        }

        if (step.Kind == StepKind.Author)
        {
            held.Add(Board);
        }

        return held;
    }

    /// <summary>The names of salon's tools a step is offered, in a fixed order.</summary>
    /// <param name="asking">Whether the step may put questions to the person: <see cref="Questions.OfferedTo"/>.</param>
    /// <param name="planSteps">Whether the step's task builds steps of a plan, and may say so in the plan.</param>
    /// <param name="description">The task's description: what it cites decides <see cref="ReadLogTool"/>.</param>
    /// <param name="fileTools">Whether salon serves the working copy for this attempt.</param>
    /// <param name="drafting">Whether the task's workflow is the Specialist drafting workflow: <see cref="SpecialistDrafting.Is"/>.</param>
    /// <param name="sources">Whether a step the reviewer verifies holds a web right: <see cref="WebStepsVerified"/>.</param>
    /// <param name="submodules">Whether the step's folder has a submodule, whose pointer a step that writes may move.</param>
    /// <param name="runnable">The checks of the task's workflow that <c>run_check</c> may run: <see cref="ToolCommands.Runnable"/>.</param>
    /// <param name="followUps">Whether the task may leave a follow-up: <see cref="LeaveFollowUp.OfferedTo"/>.</param>
    public static IReadOnlyList<string> ToolsOf(SalonConfig config, Step step, bool checks, bool naming, bool asking = false, bool planSteps = false, string description = "", bool fileTools = false, bool drafting = false, bool sources = false, bool submodules = false, IReadOnlyList<string>? runnable = null, bool followUps = false)
    {
        var held = Held(step, checks, naming, asking, planSteps, followUps);
        var tools = new List<string>();
        foreach (var right in All)
        {
            if (!held.Contains(right.Name))
            {
                continue;
            }

            switch (right.Name)
            {
                case Write:
                    tools.Add(DeleteFiles.Tool);
                    tools.Add(CopyFiles.Copy);
                    tools.Add(CopyFiles.Move);
                    if (submodules)
                    {
                        tools.Add(MoveSubmodule.Tool);
                    }

                    break;
                case Checks:
                    tools.AddRange(ToolCommands.Available(config, step.Kind == StepKind.Author && runnable is { Count: > 0 }));
                    break;
                case Name:
                    tools.Add(TaskNames.Tool);
                    break;
                case GiveUp:
                    tools.Add(CannotDo.Tool);
                    break;
                case Describe:
                    tools.Add(DescribeChange.Tool);
                    break;
                case FollowUp:
                    tools.Add(LeaveFollowUp.Tool);
                    break;
                case PlanNote:
                    tools.Add(PlanNotes.Tool);
                    break;
                case PlanStep:
                    tools.Add(PlanStepTool.Tool);
                    break;
                case Question:
                    tools.Add(Questions.Ask);
                    tools.Add(Questions.Choose);
                    break;
                case SendFindings:
                    tools.Add(AgentReports.Tool);
                    break;
                case SayFriction:
                    tools.Add(ReportFriction.Tool);
                    break;
                case Board:
                    tools.AddRange(BoardTools.All);
                    break;
            }
        }

        var searches = SearchGrant(config, step) is not null;
        if (searches || WebReadGrant(config, step) is not null)
        {
            tools.Add(FetchTool);
        }

        if (searches)
        {
            tools.Add(SearchTool);
        }

        if (CitedLogs.Offered(step, description))
        {
            tools.Add(ReadLogTool);
        }

        if (sources && step.Kind == StepKind.Verify)
        {
            tools.Add(ReadSourcesTool);
        }

        if (AddressRequests.OfferedTo(step, config))
        {
            tools.Add(AddressRequests.Tool);
        }

        if (SpecialistDrafting.OfferedTo(step, drafting))
        {
            tools.Add(SpecialistDrafting.CheckTool);
        }

        if (fileTools && step.RunsOnProvider)
        {
            tools.AddRange(ToolCommands.FileReaders);
            if (held.Contains(Write))
            {
                tools.Add(ToolCommands.EditFile);
            }
        }

        return tools;
    }

    /// <summary>
    /// The name of the tool that reads a log the task's description cites. No right of a workflow or of the
    /// repository grants it: the citation does, to an author or a reviewer.
    /// </summary>
    public const string ReadLogTool = "read_log";

    /// <summary>
    /// The name of the tool that reads what salon kept from the web for a verified step. No right grants it, as it
    /// sends nothing out.
    /// </summary>
    public const string ReadSourcesTool = "read_sources";

    /// <summary>
    /// The steps a verifier names in <c>verifies</c> that the workflow grants a web right. Read from the grant and not
    /// from what salon.json offers now, so that what was kept can still be checked once an offer is withdrawn. Unlike
    /// elsewhere, an empty <c>verifies</c> names no step.
    /// </summary>
    public static IReadOnlyList<string> WebStepsVerified(Step step, Workflow workflow) =>
        step.Kind != StepKind.Verify
            ? []
            : [.. step.Verifies.Where(id => workflow.FindStep(id) is { } judged && HeldBy(judged).Any(r => r.Name is WebRead or Search))];

    /// <summary>The name of the tool that reads a page, offered by <see cref="WebRead"/> and by <see cref="Search"/>.</summary>
    public const string FetchTool = "fetch";

    /// <summary>
    /// The <c>web-read</c> grant of an author step, when the repository offers the right. A verifier never holds it.
    /// </summary>
    public static StepRight? WebReadGrant(SalonConfig config, Step step) =>
        step.Kind == StepKind.Author && config.Rights?.WebRead is not null
            ? step.Rights?.FirstOrDefault(r => r.Name == WebRead)
            : null;

    /// <summary>The environment variable that holds the search service's key. An agent's process is started without it.</summary>
    public const string SearchKeyVariable = "SALON_SEARCH_KEY";

    /// <summary>The name of the tool that asks the search service, offered by <see cref="Search"/>.</summary>
    public const string SearchTool = "search";

    /// <summary>The <c>search</c> grant of an author step, under the same terms as <see cref="WebReadGrant"/>.</summary>
    public static StepRight? SearchGrant(SalonConfig config, Step step) =>
        step.Kind == StepKind.Author && config.Rights?.Search is not null
            ? step.Rights?.FirstOrDefault(r => r.Name == Search)
            : null;
}
