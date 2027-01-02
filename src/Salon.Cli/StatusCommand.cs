using System.Globalization;
using Microsoft.Extensions.Logging;
using Salon.Core;
using Salon.Engine;
using Salon.Host;
using Salon.SourceControl;
using Salon.UI;

namespace Salon.Cli;

/// <summary>Makes <c>salon status</c> over what the program registered.</summary>
internal sealed class StatusCommandFactory(
    ISourceControl sourceControl, OutsideMet outside, PlanActivityReading activity, TimeProvider time, SpendingLimitFactory spending,
    RepositoryMark marked, DataFolder dataFolder, PausesMaker pauses, MergeQueuesMaker queues, ReadingRepositoryFactory readers, TaskRecordsFactory records)
{
    public StatusCommand For(string folder, Terminal terminal) =>
        new(folder, terminal, sourceControl, outside, activity, time, spending, marked, dataFolder.Path, pauses, queues, readers, records);
}

/// <summary>
/// <c>salon status</c>: where a repository's work stands. It reads through the page's own reader, so that the two
/// say the same. As the page's reader does, it writes the record of an ended task that has none, except inside a
/// step; it writes nothing else.
/// </summary>
internal sealed class StatusCommand(
    string folder, Terminal terminal, ISourceControl sourceControl, OutsideMet outside, PlanActivityReading activity,
    TimeProvider time, SpendingLimitFactory spending, RepositoryMark marked, string dataFolder,
    PausesMaker pauses, MergeQueuesMaker queues, ReadingRepositoryFactory readers, TaskRecordsFactory records)
{
    private const int LastEvents = 5;

    private static readonly TimeSpan Recent = TimeSpan.FromHours(12);

    private TextWriter Out => terminal.Out;

    public int Run(string[] args)
    {
        var since = time.GetUtcNow() - Recent;
        switch (args)
        {
            case []:
                return Overview(since);
            case ["--since", var given]:
                if (Since(given) is not { } from)
                {
                    return Fail(Program.Invalid, $"'{given}' is not a length of time such as 30m, 12h or 2d, nor a date or time such as 2026-01-31 or \"2026-01-31 18:00\".");
                }

                return Overview(from);
            case [var address] when !address.StartsWith('-'):
                return One(address);
            default:
                return Fail(Program.Invalid, "salon status [--since <length of time or date>] | salon status <address>");
        }
    }

    private int Fail(int code, string message)
    {
        terminal.Error.WriteLine(message);
        return code;
    }

    private DateTimeOffset? Since(string given)
    {
        if (given.Length > 1 && int.TryParse(given[..^1], NumberStyles.None, CultureInfo.InvariantCulture, out var count) && count <= 100_000)
        {
            TimeSpan? span = given[^1] switch
            {
                'm' => TimeSpan.FromMinutes(count),
                'h' => TimeSpan.FromHours(count),
                'd' => TimeSpan.FromDays(count),
                _ => null,
            };
            if (span is { } length)
            {
                return time.GetUtcNow() - length;
            }
        }

        return DateTimeOffset.TryParse(given, CultureInfo.InvariantCulture, DateTimeStyles.AssumeLocal, out var at) ? at : null;
    }

    /// <param name="Root">The main checkout, where the tasks were read from, whichever working copy was asked in.</param>
    /// <param name="Key">The repository's key in <paramref name="Nodes"/>, which are the page's world of it, by id.</param>
    /// <param name="PauseProblem">Why what is paused, or whose turn is open, could not be read.</param>
    private sealed record Read(
        string Root, string Key, IReadOnlyList<TaskView> Tasks, IReadOnlyList<TaskView> Archived, IReadOnlyList<PlanView> Plans,
        IReadOnlyDictionary<string, WorldNode> Nodes, string? Problem, string? PauseProblem)
    {
        /// <summary>The open follow-up records, due or not.</summary>
        public IReadOnlyList<FollowUp> Records { get; init; } = [];

        /// <summary>The Desk's conversation as this checkout may be told of it; null where the repository is not listed or it could not be read.</summary>
        public ConversationState? Desk { get; init; }

        /// <summary>Why a listed repository's Desk conversation could not be read.</summary>
        public string? DeskProblem { get; init; }

        public required ForkLook Forks { get; init; }

        /// <summary>The page's world before the open turns were marked on <see cref="Nodes"/>.</summary>
        public required WorldView Unmarked { get; init; }

        /// <summary>Whether nothing but an agent's turn is why the node reads running.</summary>
        public bool RunsForATurnAlone(string id) => Node(id) is { State: NodeState.Running } && Unmarked.Find(id) is not { State: NodeState.Running };

        /// <summary>The merge queues of the repository in which something waits.</summary>
        public IReadOnlyList<ShownQueue> Queues { get; init; } = [];

        /// <summary>Why the merge queues could not be read.</summary>
        public string? QueueProblem { get; init; }

        public WorldNode? Node(string id) => Nodes.GetValueOrDefault(id);

        public WorldNode? Node(TaskView task) => Node(WorldView.TaskNodeId(Key, task.TaskId));
    }

    private Read ReadHere()
    {
        var opened = PlanLandings.Open(folder, sourceControl);
        var root = opened.MainRootFolder;
        // A plan's owner keeps its conversation, which its spending counts, under the repository's key on the list.
        var repositories = new RepositoryList(dataFolder, sourceControl);
        var entry = repositories.Read()
            .FirstOrDefault(repository => string.Equals(Path.GetFullPath(repository.Path), Path.GetFullPath(root), StringComparison.OrdinalIgnoreCase));
        var listed = entry ?? new ListedRepository(Path.GetFileName(Path.TrimEndingDirectorySeparator(root)), root);
        ConversationState? desk = null;
        string? deskProblem = null;
        if (entry is not null)
        {
            try
            {
                desk = ConversationHost.Read(DeskRoom.Folder(dataFolder, entry.Key))
                    .ToldTo(new DeskQuestions(repositories, sourceControl, time, dataFolder).Holder(entry.Key, entry.Path));
            }
            catch (Exception e) when (e is SalonSetupException or IOException or UnauthorizedAccessException or System.Text.Json.JsonException)
            {
                deskProblem = $"The Desk's conversation could not be read: {e.Message}";
                terminal.Error.WriteLine(deskProblem);
            }
        }

        using var logs = LoggerFactory.Create(logging => logging.SetMinimumLevel(LogLevel.Warning).AddProvider(new TerminalLog(terminal)));
        using var feed = new FolderTaskFeed(
            new FixedRepositories(listed), logs.CreateLogger<FolderTaskFeed>(), sourceControl, outside, activity, time, dataFolder, spending, pauses, queues,
            readers, records, archive: new ArchivedTasks(dataFolder), isRepository: path => marked(path));
        feed.Refresh();
        var world = WorldView.Of(feed.Repositories.Select(repository => repository.World), feed.Tasks, feed.Plans, feed.FollowUps);
        var nodes = world.Nodes;
        var pauseProblem = feed.Repositories.Select(repository => repository.PauseProblem).FirstOrDefault(problem => problem is not null);
        try
        {
            nodes = OpenTurns.Marked(nodes, dataFolder, listed.Key, feed.Plans);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or System.Text.Json.JsonException)
        {
            pauseProblem = $"Whether an agent is taking a turn could not be read: {e.Message}";
        }

        if (pauseProblem is not null)
        {
            terminal.Error.WriteLine(pauseProblem);
        }

        var queueProblem = feed.Repositories.Select(repository => repository.QueueProblem).FirstOrDefault(problem => problem is not null);
        if (queueProblem is not null)
        {
            terminal.Error.WriteLine(queueProblem);
        }

        return new(
            root, listed.Key, feed.Tasks, feed.Archived, [.. feed.Plans.Select(plan => plan.Plan)],
            nodes.ToDictionary(node => node.Id, StringComparer.Ordinal), feed.Problem, pauseProblem)
        {
            Desk = desk,
            DeskProblem = deskProblem,
            Records = [.. feed.FollowUps.Select(one => one.FollowUp)],
            Unmarked = world,
            Queues = [.. feed.Repositories.SelectMany(repository => repository.Queues)],
            QueueProblem = queueProblem,
            Forks = ForkHoldsFactory.Of(sourceControl, time).For(dataFolder, listed.Key, root).Look(stalls: true),
        };
    }

    /// <summary>The forks that hold a proposal that is open or waits; empty where none does.</summary>
    private static string ForksOn(Read read, Proposal proposal) =>
        proposal.Open || proposal.Waiting ? ForkHoldWords.Of(read.Forks.On(proposal.Asked.Id)) : "";

    /// <summary>What a pause makes of a node, as the page calls it and with what holds it; null where none does.</summary>
    private static string? Held(WorldNode? node) => node is { PausedBy: { } by }
        ? $"{(node.State == NodeState.Pausing ? "Pausing" : "Paused")} · {by}"
        : null;

    private int Overview(DateTimeOffset since)
    {
        var read = ReadHere();
        if (read.Problem is not null)
        {
            terminal.Error.WriteLine(read.Problem);
        }

        if (Held(read.Node(read.Key)) is { } held)
        {
            Out.WriteLine($"Repository: {held}");
        }

        var open = read.Tasks.Where(task => !Ended(task)).OrderBy(task => task.StartedAt).ToList();
        var listed = open.Select(task => task.TaskId).ToHashSet(StringComparer.Ordinal);
        var waiting = new List<string>();
        var others = new List<string>();
        // An approved proposal that waits and is not held asks nothing of the person.
        foreach (var proposal in read.Desk?.Proposals.Where(p => p.Open || p.Waiting) ?? [])
        {
            (ProposalText.WaitsOnPerson(proposal) ? waiting : others).Add(ProposalText.Line(proposal, ForksOn(read, proposal)));
        }

        foreach (var plan in read.Plans.Where(plan => !plan.Finished && !plan.Declined).OrderBy(plan => plan.Address.ToString().Length).ThenBy(plan => plan.Address.ToString(), StringComparer.Ordinal))
        {
            var id = WorldView.PlanNodeId(read.Key, plan.Address);
            var (state, waits) = StateOf(plan, listed, read.Node(id), read.RunsForATurnAlone(id));
            (waits ? waiting : others).Add($"{plan.Address}  {plan.Title}: {state}");
        }

        foreach (var task in open)
        {
            var escalation = EscalationOf(task, read.Plans);
            var node = read.Node(task);
            // The page's node of a held task says whether it still waits: a pause stops some waits and not others.
            var waits = node is { PausedBy: not null } ? node.WaitsOnHuman : WaitRule.Task(task);
            (waits || escalation is not null ? waiting : others).Add(Line(task, escalation, node));
        }

        waiting.AddRange(read.Records.Where(one => one.WaitsOnPerson)
            .Select(one => $"{one.Address}  {one.Title}: {(one.State == FollowUpState.Failed ? "Follow-up failed" : one.Said ?? "Follow-up is due")} · follows {one.Follows}"));

        Section("Waiting on you", waiting);
        Section("Under way", others);
        foreach (var queue in read.Queues)
        {
            Section($"Merge queue into {queue.Branch}", [.. queue.Holders.Select((holder, at) =>
            {
                var said = read.Tasks.FirstOrDefault(task => task.TaskId == holder)?.Reference ?? holder;
                var head = at == 0 ? queue.Doing is { } doing ? $"  head · {doing}" : "  head" : "";
                return $"{at + 1}. {said}{head}";
            })]);
        }

        if (waiting.Count + others.Count == 0)
        {
            Out.WriteLine("Nothing waits on you and nothing is under way.");
        }

        var ended = read.Tasks.Concat(read.Archived)
            .Where(task => Ended(task) && task.LastEventAt >= since)
            .OrderByDescending(task => task.LastEventAt)
            .Select(task => Line(task, null, read.Node(task)))
            .ToList();
        Section($"Ended since {Format.Day(since)}", ended);
        if (ended.Count == 0)
        {
            Out.WriteLine($"Nothing has ended since {Format.Day(since)}.");
        }

        return read.Problem is null && read.PauseProblem is null && read.DeskProblem is null && read.QueueProblem is null
            ? Program.Ok
            : Program.SetupFailed;
    }

    private void Section(string heading, IReadOnlyList<string> lines)
    {
        if (lines.Count == 0)
        {
            return;
        }

        Out.WriteLine($"{heading}:");
        foreach (var line in lines)
        {
            Out.WriteLine($"  {line}");
        }
    }

    private static bool Ended(TaskView task) => task.Problem is null && (task.GivenUp || task.Tag is not null || (task.Finished && !task.MergeWaits && task.Queued is null));

    /// <summary>The escalation of its plan's that is about the task and has come to the person.</summary>
    private static PlanEscalationView? EscalationOf(TaskView task, IReadOnlyList<PlanView> plans) => Ended(task)
        ? null
        : plans.SelectMany(plan => plan.Escalations).FirstOrDefault(escalation => escalation.WaitsOnYou && escalation.TaskId == task.TaskId);

    private (string State, bool Waits) StateOf(PlanView plan, IReadOnlySet<string> tasksListed, WorldNode? node, bool turnAlone)
    {
        var held = Held(node);
        var waits = new List<string>();
        if (plan.Unapproved)
        {
            waits.Add("Waiting on you · to be approved");
        }

        var steps = plan.Steps.SelectMany(step => step.Parts.Prepend(step)).ToList();
        if (plan.Landing is { Refused: { } refused } landing)
        {
            waits.Add($"Landing at {landing.Gate} approved, not merged. {refused.Clears}");
        }

        waits.AddRange(steps.Where(step => step.State == PlanStepState.AtGate).Select(step => $"Gate {step.Letter} waits on you"));
        if (plan.Change is { } change)
        {
            waits.Add($"Change {change.Number} waits on you{(change.Refusals.Count > 0 ? " and can no longer be approved" : "")}");
        }

        waits.AddRange(plan.AskedOfYou.Select(choice => $"Choice {choice} waits on you"));
        waits.AddRange(steps.Where(step => step.YourTurn).Select(step => $"Your step {step.Letter} is next"));
        // A landed plan's failed step waits on the person whoever has its escalation, so it is said here and not by that.
        waits.AddRange(FollowUps.Of(plan).Where(left => left.State == FollowUpState.Failed).Select(left => $"Your step {left.Letter} failed"));
        // A used-up budget is the owner's and then the Desk's before it is the person's, so only its escalation says
        // that it waits on them. One about a task that has a line of its own is said there.
        waits.AddRange(plan.Escalations
            .Where(escalation => escalation.WaitsOnYou && !(plan.Landed && Escalations.FailureKeyed(escalation.Key))
                && (escalation.TaskId is null || !tasksListed.Contains(escalation.TaskId)))
            .Select(escalation => $"Escalated · {EscalationWidgets.NameOf(escalation)}"));
        if (waits.Count > 0)
        {
            var said = string.Join("; ", waits.Distinct());
            return (held is null ? said : $"{said} · {held}", true);
        }

        if (held is not null)
        {
            return (held, false);
        }

        var now = time.GetUtcNow();
        string Told(PlanDoing doing) => doing.Said(since => PlanDoing.Ran(now - since), Format.TimeOfDay);
        if (node is not null && IsQuiet(node))
        {
            // The cause is said with the state, so what the plan is doing is told without saying it again.
            var more = plan.Doing is { } quiet ? Told(Beside(quiet, node.Cause)).TrimStart(' ', '·') : "";
            return (more.Length > 0 ? $"{StateSaid(node)} · {more}" : StateSaid(node), false);
        }

        if (node is not null && turnAlone)
        {
            // The plan's line of what it does still tells of the wait, which the turn ends.
            var rest = plan.Doing?.UnderTurn() is { } stood ? Told(stood).TrimStart(' ', '·') : "";
            return (rest.Length > 0 ? $"{StateSaid(node)} · {rest}" : StateSaid(node), false);
        }

        var doingNow = plan.Doing is { } told ? Told(told) : null;
        if (node is { State: NodeState.AwaitingHuman })
        {
            // What waits may have a line of its own, as a task at its gate has.
            return (doingNow is null ? StateSaid(node) : $"{StateSaid(node)} · {doingNow}", false);
        }

        var running = steps.Where(step => step.State == PlanStepState.Running && step.Parts.Count == 0).Select(step => step.Letter).ToList();
        return (doingNow ?? (running.Count > 0 ? $"Running {string.Join(", ", running)}" : "Running"), false);
    }

    private static bool IsQuiet(WorldNode node) => WorldSession.StateName(node) == WorldSession.StateName(NodeState.Quiet);

    /// <summary>The node's state and cause as the page says them, begun with a capital as a line's state is.</summary>
    private static string StateSaid(WorldNode node)
    {
        var said = WorldSession.StateWithCause(node);
        return $"{char.ToUpperInvariant(said[0])}{said[1..]}";
    }

    /// <summary><paramref name="doing"/> without the words that only repeat <paramref name="cause"/>.</summary>
    private static PlanDoing Beside(PlanDoing doing, WaitCause? cause)
    {
        static string Rest(string what, string said) => what.StartsWith(said, StringComparison.Ordinal) ? what[said.Length..].TrimStart() : what;

        var what = doing.Cause != cause ? doing.What : cause switch
        {
            WaitCause.FreePlace or WaitCause.OwnerBrief => "",
            WaitCause.UsageLimit => doing.StoppedOn ?? "",
            WaitCause.ChecksDue => Rest(doing.What, "Checks due"),
            WaitCause.MergeTurn => Rest(doing.What, MergeWait.Waiting),
            _ => doing.What,
        };
        // A check that awaits its turn is the cause already.
        return doing with { What = what, AwaitsTurn = doing.AwaitsTurn && cause != WaitCause.ChecksTurn };
    }

    internal static string Line(TaskView task, PlanEscalationView? escalation, WorldNode? node)
    {
        var name = task.Name ?? Format.FirstLine(task.Description ?? "", 80);
        var what = string.Join(" ", new[] { string.Join(", ", task.PlanSteps), name }.Where(part => part.Length > 0));
        var state = StateOf(task, node);
        if (Held(node) is { } held)
        {
            // What the task asks of the person, or what is wrong with it, is still said; where it got to is not.
            state = task.Problem is not null || WaitRule.HeldTask(task) ? $"{state} · {held}" : held;
        }

        if (escalation is not null && task.Outcome != TaskOutcome.Escalated)
        {
            state = $"{state} · Escalated: {EscalationWidgets.NameOf(escalation)}";
        }

        if (task.Forks.Count > 0)
        {
            state = $"{state} · {ForkHoldWords.HeldBy(task.Forks).TrimEnd('.')}";
        }

        return $"{task.Reference}  {what}: {state}";
    }

    private static string StateOf(TaskView task, WorldNode? node)
    {
        if (task.Problem is not null)
        {
            return $"Unreadable · {Format.FirstLine(task.Problem)}";
        }

        if (node is not null && IsQuiet(node))
        {
            return task.Queued is { } place ? $"{StateSaid(node)} · {place.Said}"
                : task.CurrentStep is { } at && !task.WaitsToStart ? $"{StateSaid(node)} · step {at}"
                : StateSaid(node);
        }

        var label = Format.Label(task);
        if (task.Tag is not null && !task.GivenUp)
        {
            return $"{label} · never to be merged";
        }

        if (task.GivenUp)
        {
            return string.IsNullOrWhiteSpace(task.GivenUpReason) ? label : $"{label} · {Format.FirstLine(task.GivenUpReason)}";
        }

        var step = task.CurrentStep;
        var detail = task.Outcome switch
        {
            _ when task.Queued is { } queued => queued.Said,
            TaskOutcome.Running when task.WaitsOnAnswers => "a question",
            TaskOutcome.Running when step is not null => task.Stalled ? $"at {step}" : $"step {step}",
            TaskOutcome.AwaitingGate when step is not null => task.FollowUp is { } left ? $"gate {step}, with a follow-up: {left.Title}" : $"gate {step}",
            TaskOutcome.ProviderLimit when task.ProviderStop is { TriesAgain: null } stop => $"resets {Format.Day(stop.Until)}",
            TaskOutcome.ProviderLimit when task.ProviderStop?.TriesAgain is { } again && task.Forks.Count == 0 => $"tries again {Format.Day(again)}",
            TaskOutcome.BudgetExceeded when task.BudgetStop?.Until is { } until => $"resets {Format.Day(until)}",
            TaskOutcome.Escalated when task.EscalationReason is { } reason => Format.FirstLine(reason),
            TaskOutcome.Approved when task.Merge is { Done: true } merge => $"into {merge.Into}",
            TaskOutcome.Approved when task.MergeWaits && task.Merge?.Problem is { } problem => Format.FirstLine(problem),
            _ => null,
        };
        return detail is null ? label : $"{label} · {detail}";
    }

    private int One(string given)
    {
        var read = ReadHere();
        var address = Addresses.Parse(given);
        if (address is not null && read.Plans.Any(plan => plan.Address == address))
        {
            Out.WriteLine($"{address} is a plan: salon plan show {address} says where it stands.");
            return read.PauseProblem is null && read.QueueProblem is null ? Program.Ok : Program.SetupFailed;
        }

        // In a repository that is not listed there is no Desk to read, and the address is looked for as any other.
        if (address is { Kind: Addresses.Proposal } named && (read.Desk is not null || read.DeskProblem is not null))
        {
            return OneProposal(read, named.ToString());
        }

        if (read.Tasks.Concat(read.Archived).FirstOrDefault(found => found.Is(given)) is not { } task)
        {
            return Fail(Program.SetupFailed, $"No task or plan of this repository has the address or id {given}.");
        }

        Out.WriteLine(Line(task, EscalationOf(task, read.Plans), read.Node(task)));
        if (task.Problem is not null)
        {
            return Program.SetupFailed;
        }

        if (task.Outcome == TaskOutcome.AwaitingGate && task.FollowUp is { } left)
        {
            FollowUpCommand.Write(Out, left);
        }

        foreach (var e in new TaskArchive(read.Root, sourceControl).Events(task.TaskId).ReadFrom(0).Events.TakeLast(LastEvents))
        {
            Out.WriteLine($"  {Format.Day(e.At)}  {Said(e)}");
        }

        return read.PauseProblem is null && read.QueueProblem is null ? Program.Ok : Program.SetupFailed;
    }

    private int OneProposal(Read read, string id)
    {
        if (read.Desk is not { } desk)
        {
            return Program.SetupFailed;
        }

        if (desk.Forks.Any(fork => fork.Put.Id == id))
        {
            Out.WriteLine($"{id} is a question, which is answered on the page.");
            return Program.Ok;
        }

        if (desk.Proposals.FirstOrDefault(found => found.Asked.Id == id) is not { } proposal)
        {
            return Fail(Program.SetupFailed, $"No proposal of this repository's Desk has the address {id}. A Specialist's proposal is answered on the page.");
        }

        var task = proposal.Decided?.TaskId is { } started
            ? read.Tasks.Concat(read.Archived).FirstOrDefault(found => found.TaskId == started)?.Reference ?? started
            : null;
        foreach (var line in ProposalText.Whole(proposal, task, ForksOn(read, proposal)))
        {
            Out.WriteLine(line);
        }

        return Program.Ok;
    }

    /// <summary>An event by the name its log gives it, with the step it is of where it is of one.</summary>
    private static string Said(TaskEvent e)
    {
        using var json = System.Text.Json.JsonDocument.Parse(SalonJson.SerializeEvent(e));
        var written = json.RootElement;
        var type = written.TryGetProperty("type", out var named) ? named.GetString() : e.GetType().Name;
        return written.TryGetProperty("stepId", out var step) && step.ValueKind == System.Text.Json.JsonValueKind.String
            ? $"{type} {step.GetString()}"
            : type!;
    }
}
