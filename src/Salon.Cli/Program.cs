using System.Globalization;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Salon.Core;
using Salon.Engine;
using Salon.Eval;
using Salon.Host;
using Salon.Install;
using Salon.Mock;
using Salon.Providers;
using Salon.SourceControl;
using Salon.Tools.Mcp;
using Salon.UI;

namespace Salon.Cli;

/// <summary>The <c>salon</c> command line: what <see cref="Composition"/> puts together, and the commands it runs.</summary>
public sealed class Program
{
    public const int Ok = 0;
    public const int Invalid = 1;
    public const int Escalated = 2;
    public const int BudgetExceeded = 3;
    public const int SetupFailed = 4;
    public const int ProviderLimit = 5;

    /// <summary>A decline that would stop what runs was not given <see cref="Yes"/>, and nothing was done.</summary>
    public const int NotConfirmed = 6;

    /// <summary>The second action of a decline that stops what runs.</summary>
    public const string Yes = "--yes";

    private const string UsageTemplate = """
        salon validate <workflow>
        {task-providers}
        salon task <workflow> --default-provider <provider> --description <text>
                  [--budget <weighted tokens>] {provider-options} [--task-id <id>] [--steps <step>,<step> | --builds <step>,<step> | --mend <plan>]
        salon task plan --rewrites <plan>[,<plan>...] --provider <provider> --description <text> | --description-file <path>
        salon task <workflow> ... --specialist <name> [--task-id <id>] [--new-address CN]
        A task is named by its id or by its address, such as SAL-TK-7.
        salon decide <task-id> approve|decline [--reason <text>]
        salon decide <task-id> revise --reason <text> [--to <step>]
        salon decide <proposal> approve [--description-file <path>]
        salon decide <proposal> decline [--reason <text>]
        salon decide <proposal> start-now|drop-wait
        salon retry <task-id> [--note <text>]
        salon retry <task-id> --after <task address> [--note <text>]
        salon budget <task-id> <weighted tokens>
        salon update <task-id>
        salon decline <task-id> [--reason <text>] [--yes]
        salon pause <target>
        salon resume <target>
        salon abort <target>
        salon merge <task-id>
        salon answer <task-id> <question> <text>
        salon answer <task-id> <question> --option <letter> [<text>]
        salon answer <task-id> <question> --withdraw
        salon allow <weighted tokens>
        salon commit <kind> [--for <address>]... -m <what changed> [-m <more>]
        salon friction
        salon explain <task-id> <step-id> [--attempt <number>] [--role]
        salon measure [--since <date>] [--until <date>] [--build <id>]...
        salon measure --turns [--since <date>] [--until <date>]
        salon measure --attempts [--since <date>] [--until <date>] [--build <id>]... [--cache-read-share <number>]
                  [--cache-write-share <number>] [--cache-hour-write-share <number>] [--output-share <number>]
        salon profile preview <workflow> [--file <trial.json> --profile <name>]
        salon eval probes [<case>...] --provider <provider> --model <model> --budget <weighted tokens>
                  [--repeats <number>] [--resume <run>] {provider-options}
        salon eval review [<case>...], with the options of probes
        salon eval pin <run>
        salon eval reviews
        salon plan check
        salon plan address <file>
        salon plan finish <address>...
        salon plan approve <address> [--budget <weighted tokens>]
        salon plan budget <address> <weighted tokens>
        salon plan show <address>
        salon plan recheck <address> [--all]
        salon plan done <step> [--note <text>]
        salon plan fail <step> --note <text>
        salon plan drop <step> --note <text>
        salon plan answer <choice address> <letter or words>
        salon plan answer <choice address> <letters or none>
        salon plan decide <address> approve
        salon plan decide <address> revise --reason <text>
        salon plan decide <address> revert [--reason <text>]
        salon plan change <address> approve <number>
        salon plan change <address> decline <number> [--reason <text>]
        salon plan decline <address> [--reason <text>] [--yes]
        salon plan owner <address> [<text>]
        salon followup list [<address>]
        salon followup done <address> [--note <text>]
        salon followup fail <address> --note <text>
        salon followup drop <address> --note <text>
        salon desk say <repository> <text>
        salon desk turn <repository>
        salon specialist turn <repository> <name>
        salon specialist say <repository> <name> <text>
        salon specialist retry <repository> <name>
        salon specialist show <repository> <name>
        salon start <workflow> --description <text> | --description-file <path> [--budget <weighted tokens>]
        salon serve [--port <number>]
        salon serve --mock <scene> [--port <number>]
        salon serve --at-logon on|off
        salon repos
        salon repos add [<path>]
        salon repos remove <key or path>
        salon reach on https://<host name>
        salon reach off
        salon reach pair
        salon reach devices
        salon reach forget <device>
        salon feedback take <key or path>
        salon feedback take none
        salon install [<commit>] [--from <path>]
        salon status [--since <length of time or date>]
        salon status <address>
        salon version

        Inside a task's step, where SALON_STEP is set, only validate, status, friction, measure, profile preview, version,
        plan check, plan show, followup list, repos, reach devices and serve --mock run: all else is the person's, and refused.
        status says where this repository's work stands: what waits on you, what is under way, and what ended in the last
        12 hours, or since --since, such as 2d or 2026-01-31. Given a task's address, it gives its line and last events.
        Given a Desk's proposal's address, such as SAL-PR-7, it gives the whole proposal. decide of a proposal runs in
        this shell, so --wait changes nothing.
        <workflow> is a built-in name (direct, light, reviewed, docs) or a path to a workflow file.
        serve is this machine's one salon server: a local web page of the tasks of every listed repository, where tasks
        are started and gates decided. It starts in any folder, on port 5140 unless told otherwise.
        serve --mock shows a made-up world instead, on port 5141 unless told otherwise; only a build of the source tree does.
        serve --at-logon on has Windows start the installed salon serve when you log on, with no window; off ends that.
        Neither starts or stops a server. It is for an installed salon on Windows.
        --steps names the steps of one approved plan a task is for, such as SAL-PL-1a,SAL-PL-1b. The task starts from the
        plan's branch, runs without the gate at the workflow's end, and is merged into the plan's branch when its review passes.
        --builds names the steps of one plan that is not approved which a task builds, such as SAL-PL-3a. The task runs as any
        task does, and ticks those steps itself.
        --specialist starts the task as that Specialist's own, within its grant on this machine; it lands only when you approve
        it. It is how a Specialist's dispatch is started. Given again with the same --task-id, a start that was cut off before
        the task was recorded as started begins over; one that was recorded is continued with resume.
        --rewrites names a plan that is not approved, such as SAL-PL-4, or several, separated by commas, such as
        SAL-PL-4,SAL-PL-5, which a task of the plan workflow rewrites in place; the first is the lead. Each plan keeps its
        address, and what is ticked in it stays as it is.
        --reshapes names the plans the task splits or rewrites, which the board is told of when it is merged or declined.
        --proposal names the proposal, such as SAL-PR-3, that the task is started for. The task's log records it, so that a
        start cut off before the proposal was marked started can be found.
        --mend names an approved plan whose branch conflicts with the repository's, such as SAL-PL-1. The task starts from a
        merge of the two with the marks left in the files, and is merged into the plan's branch as a task of steps is.
        commit commits what is staged, by you, with a message of salon's form. <kind> is plan, write-up, docs, fix, change or
        merge. --for names what the commit serves: at most one task, and one plan or steps of one plan. The first -m is the
        line of what changed, a second is the body.
        friction lists what got in the way of this repository's tasks, newest first, as their logs on this machine show it.
        explain says why a task's step was there, what the log holds of its last started attempt or of the one --attempt
        names, what today's rules would make of it and what is unknown. --role adds the step's saved role. It changes nothing.
        measure counts, over this repository's tasks, how the first implement attempt of each 'reviewed' task read and changed
        files, by build and by size, with sample sizes and missing evidence. --since is inclusive and --until exclusive, by
        when the attempt started. Each --build names one recorded build. It changes nothing.
        measure --turns counts instead what the turns of this repository's Desk, plan owners and Specialists cost, above all
        turns after a long break, from their logs on this machine. The dates are of when a turn began. It changes nothing.
        measure --attempts counts instead the first and repeat attempts of this repository's implementer steps: their tokens,
        calls, minutes, session sizes and cost. The dates are of when an attempt started. Each share option says what a token of
        that kind costs beside a fresh input token. It changes nothing.
        profile preview shows a workflow's steps and models as a task started now would choose them, beside what the profile
        would choose: the shipped default, or with --file and --profile a trial's. It changes nothing: no profile takes effect.
        eval probes runs the probes of salon's agents and spends: it prints an estimate, starts no probe once it has used what
        --budget says, saves each result in evals/results and compares them with the pinned baseline. --repeats is 3 unless told
        otherwise. Given no names it leaves out the cases that calibrate the reviewer: eval review runs those in the same way
        and counts where the reviewer missed. eval pin pins a saved run as the baseline.
        plan check reads every plan of this repository that has an address (docs/salon/plans/SAL-PL-1-<name>.md) and says what
        its steps are refused for, and the budget worked out from the steps of each that is not approved.
        plan approve takes the budget --budget gives, else the one the plan's document names, else the worked-out one.
        plan address gives a plan's document in docs/salon/plans/ that has none the next plan address, and renames it
        SAL-PL-1-<name>.md; it refuses one plan check would refuse.
        plan finish moves the documents of plans with no step left to docs/salon/plans/done/, and commits the move.
        plan decline ends an approved plan and its tasks, or declines one not approved: its document moves to docs/salon/plans/declined/ in one commit and its tasks end.
        plan done marks a human step or part done, and ticks it: on the plan's branch until its last gate lands, then on the repository's.
        plan fail records that a human step or part you tried did not work, with what did not. It ticks nothing.
        plan drop gives up on a failed one: it marks it dropped, and nothing waits on it any more.
        followup reads and marks the follow-up records in docs/salon/follow-ups/. Each mark is one commit on the repository's branch.
        plan recheck runs the checks that failed on a plan's branch, or for its landing, again on the commit they failed at; --all runs every check at the tip, failed or not.
        repos lists the repositories the server shows; add takes the current folder unless given a path.
        reach lets paired devices use salon from away, and is off until reach on, which takes effect when the server next
        starts. pair shows a one-time code; a device stays signed in until unused for 30 days or forgotten.
        feedback take names the one listed repository whose agents read feedback, in place of any named before; none takes
        the name away. Until one is named, no agent reads it.
        retry has an escalated task run its failed work again, and the steps after it. Work that a review or a check failed
        goes back to the author, also where the workflow does not send it back by itself.
        retry --after records that an escalated task waits for another task to be merged; it runs nothing itself, and for a task
        of no plan the server retries it once that task is merged. Only a task's address is taken.
        task, resume, retry, decide, budget, answer and merge return once a process of their own has the task in hand, and the
        task goes on when the shell is closed. They print the task's id; salon serve shows how it stands, and what drives it
        writes to driver.out in the task folder. Where such a command drives no task, as retry --after, an answer that leaves
        the task waiting, a merge that meets no conflict, and decide revise for a task merged into its plan's branch do, it
        returns when it has done its work, with what it said and the exit code it has with --wait.
        --wait, given first or last to one of the seven, keeps it in the shell until the task stops.
        Exit codes: 0 done, or without --wait the task is in hand; 1 the command or the workflow is not valid; 2 the task is
        escalated; 3 its budget stopped it; 4 refused, or salon could not be set up to do it; 5 the provider's usage limit
        stopped it; 6 a decline would stop what runs, so nothing was done: give it again with --yes. Without --wait, how a
        task that was in hand ends is not in the exit code.
        <target> of pause and resume is a task's id or address, a plan's address, a Specialist's name, repository (the one
        you are in), desk (its Desk), or owner <plan address>. What is paused starts nothing new and stops at its next safe
        point. resume lifts that one pause and starts again the paused and stalled tasks nothing else holds.
        start begins a task with the provider named in salon.json and returns once it is under way; the task goes on by itself.
        --detached, given first, is for a program that starts salon with pipes of its own, as the server does: the command runs
        in that process, which prints "driving <task-id>" once the task is in hand and from then on writes to driver.out.
        install builds a commit of salon's own repository (HEAD unless told otherwise) and makes it the version in use.
        It runs in any folder: the repository is the one --from names, else the current folder's, else the last install's.
        """;

    private readonly ProviderRegistrations _providerList;
    private readonly ISourceControl _sourceControl;
    private readonly TimeProvider _clock;
    private readonly string _data;
    private readonly string _working;
    private readonly Terminal _terminal;
    private readonly QueueMaker _queues;
    private readonly ProviderMaker _providers;
    private readonly ToolServerMaker _toolServers;
    private readonly OtherSalon _salon;
    private readonly Variables _variables;
    private readonly RepositoryMark _marked;
    private readonly CancellationToken _stop;
    private readonly ProcessEffects _process;
    private readonly ServerLogging _logging;
    private readonly DriverFactory _drivers;
    private readonly DeskRoomFactory _deskRooms;
    private readonly OwnerRoomFactory _ownerRooms;
    private readonly SpecialistRoomFactory _specialistRooms;
    private readonly SpendingLimitFactory _spending;
    private readonly PlanCheckFactory _planChecks;
    private readonly StatusCommandFactory _statuses;
    private readonly FollowUpMarks _followUps;
    private readonly LandedWork _landedWork;
    private readonly TaskEvals _evals;
    private readonly ProgramRegistrations _registered;
    private readonly PausesMaker _pauses;
    private readonly PauseMovesFactory _pauseMoves;
    private readonly ILogonEntries _logon;
    private readonly ThisBuild _build;

    internal Program(
        ISourceControl sourceControl,
        TimeProvider clock,
        DataFolder data,
        WorkingFolder working,
        Terminal terminal,
        QueueMaker queues,
        ProviderMaker providers,
        ToolServerMaker toolServers,
        OtherSalon salon,
        Variables variables,
        RepositoryMark marked,
        StopSignal stop,
        ProcessEffects process,
        ServerLogging logging,
        DriverFactory drivers,
        DeskRoomFactory deskRooms,
        OwnerRoomFactory ownerRooms,
        SpecialistRoomFactory specialistRooms,
        SpendingLimitFactory spending,
        PlanCheckFactory planChecks,
        FollowUpMarks followUps,
        LandedWork landedWork,
        StatusCommandFactory statuses,
        TaskEvals evals,
        PausesMaker pauses,
        PauseMovesFactory pauseMoves,
        ProgramRegistrations registered,
        ProviderRegistrations providerList,
        ILogonEntries logon,
        ThisBuild build)
    {
        _logon = logon;
        _build = build;
        _providerList = providerList;
        _pauses = pauses;
        _pauseMoves = pauseMoves;
        _spending = spending;
        _planChecks = planChecks;
        _followUps = followUps;
        _landedWork = landedWork;
        _statuses = statuses;
        _registered = registered;
        _drivers = drivers;
        _deskRooms = deskRooms;
        _ownerRooms = ownerRooms;
        _specialistRooms = specialistRooms;
        _evals = evals;
        _logging = logging;
        _variables = variables;
        _marked = marked;
        _stop = stop.Token;
        _process = process;
        _sourceControl = sourceControl;
        _clock = clock;
        _data = data.Path;
        _working = working.Path;
        _terminal = terminal;
        _queues = queues;
        _providers = providers;
        _toolServers = toolServers;
        _salon = salon;
    }

    private string Usage => UsageTemplate
        .Replace("{task-providers}", _providerList.TaskUsage(), StringComparison.Ordinal)
        .Replace("{provider-options}", _providerList.OptionsUsage(), StringComparison.Ordinal);

    // Read at each write, since Detach turns them to another place part-way through a command.
    private TextWriter Out => _terminal.Out;

    private TextWriter Error => _terminal.Error;

    public static Task<int> Main(string[] args) => Composition.FromShellAsync(args);

    /// <summary>The commands the server starts with --detached in front; <see cref="TaskLauncher"/> may start no other so.</summary>
    internal static bool TakesDetached(string command) =>
        command is "task" or "resume" or "decide" or "retry" or "budget" or "decline" or "merge" or "answer" or "desk" or "plan" or "specialist";

    internal async Task<int> CommandAsync(string[] args)
    {
        // Before anything else, so that nothing is read, recorded, started or written for an agent.
        if (InsideStep.Refusal(args, _variables) is { } refused)
        {
            return Fail(SetupFailed, refused);
        }

        if (args is [TaskLauncher.Detached, var command, ..] && TakesDetached(command))
        {
            _detachedAs = args;
            args = args[1..];
            _process.LeaveTerminal();
        }

        var waits = _detachedAs is null ? WithoutWait(args) : null;
        args = waits ?? args;

        try
        {
            if (args is ["pause", .. var paused])
            {
                return Pause(paused);
            }

            if (args is ["abort", .. var aborted])
            {
                return Abort(aborted);
            }

            // Only what has the shape of a target: any other words are left for the usage to answer.
            if (args is ["resume", .. var resumed] && resumed is [_] or ["owner", _] && await ResumeNodeAsync(resumed) is { } went)
            {
                return went;
            }

            // A Desk's proposal is answered in this shell, which holds its claim and prints the outcome, so it is caught before the hand-off.
            if (args is ["decide", var proposed, .. var words] && Addresses.Parse(proposed) is { Kind: Addresses.Proposal })
            {
                return await DecideProposalAsync(proposed, words);
            }

            if (waits is null && _detachedAs is null && Drives(args))
            {
                return await HandOffAsync(args);
            }

            // A task may be named by its address wherever it is named by its id.
            if (args is ["decide" or "resume" or "retry" or "budget" or "decline" or "merge" or "update" or "answer", var named, ..] && Addresses.Parse(named) is { } address)
            {
                if (ArchiveHere().TaskIdOf(address) is not { } id)
                {
                    return Fail(SetupFailed, $"No task of this repository has the address {address}.");
                }

                args = [args[0], id, .. args[2..]];
                if (_detachedAs is not null)
                {
                    _detachedAs = [_detachedAs[0], .. args];
                }
            }

            return args switch
            {
                ["validate", var workflow] => Validate(workflow),
                ["task", var workflow, .. var rest] => await TaskAsync(workflow, rest),
                // What the server runs for a send of the Desk's draft: the draft's subject and id, and whether the person edited the text.
                ["decide", var taskId, "revise", "--reason", var note, SubjectOption, var subject, DraftOption, var draft, .. var edited] when DraftSend(subject, draft, edited) is { } sent =>
                    Report(await (await DriverFor(taskId)).SendBackAsync(taskId, note, draft: sent)),
                ["retry", var taskId, "--note", var note, SubjectOption, var subject, DraftOption, var draft, .. var edited] when DraftSend(subject, draft, edited) is { } sent =>
                    Report(await (await DriverFor(taskId)).RetryAsync(taskId, note, draft: sent)),
                ["plan", "decide", var plan, "revise", "--reason", var note, SubjectOption, var subject, DraftOption, var draft, .. var edited] when DraftSend(subject, draft, edited) is { } sent =>
                    PlanHere().Revise(plan, note, sent),
                // What the server runs for a decision on a task's gate: the subject is the record that opened the gate the page showed.
                ["decide", var taskId, "approve" or "decline", SubjectOption, var subject] when long.TryParse(subject, out var shown) =>
                    Report(await (await DriverFor(taskId)).DecideAsync(taskId, args[2] == "approve", shown: shown)),
                ["decide", var taskId, "approve" or "decline", "--reason", var reason, SubjectOption, var subject] when long.TryParse(subject, out var shown) =>
                    Report(await (await DriverFor(taskId)).DecideAsync(taskId, args[2] == "approve", reason, shown: shown)),
                ["decide", var taskId, "revise", "--reason", var note, SubjectOption, var subject] when long.TryParse(subject, out var shown) =>
                    Report(await (await DriverFor(taskId)).SendBackAsync(taskId, note, shown: shown)),
                ["decide", var taskId, "revise", "--reason", var note] when PlanHere().SendBack(taskId, note) is { } sentBack => sentBack,
                ["start", var workflow, .. var rest] => await StartAsync(workflow, rest),
                ["decide", var taskId, "approve" or "decline"] => Report(await (await DriverFor(taskId)).DecideAsync(taskId, args[2] == "approve")),
                ["decide", var taskId, "approve" or "decline", "--reason", var reason] => Report(await (await DriverFor(taskId)).DecideAsync(taskId, args[2] == "approve", reason)),
                ["decide", var taskId, "revise", "--reason", var note] => Report(await (await DriverFor(taskId)).SendBackAsync(taskId, note)),
                ["decide", var taskId, "revise", "--reason", var note, "--to", var step] => Report(await (await DriverFor(taskId)).SendBackAsync(taskId, note, step)),
                ["retry", var taskId] => Report(await (await DriverFor(taskId)).RetryAsync(taskId)),
                ["retry", var taskId, "--note", var note] => Report(await (await DriverFor(taskId)).RetryAsync(taskId, note)),
                ["retry", var taskId, "--after", var after] => await RetryAfterAsync(taskId, after, null),
                ["retry", var taskId, "--after", var after, "--note", var note] => await RetryAfterAsync(taskId, after, note),
                ["retry", var taskId, "--note", var note, "--after", var after] => await RetryAfterAsync(taskId, after, note),
                // What the server runs once the wait of a task of no plan is over.
                ["retry", var taskId, "--waited", var after] => await FollowWaitAsync(taskId, after),
                ["budget", var taskId, var tokens] when long.TryParse(tokens, out var more) => await BudgetAsync(taskId, more),
                // What the server runs for a plan's owner and the Desk.
                ["budget", var taskId, var tokens, TaskLauncher.StoppedOnly] when long.TryParse(tokens, out var more) => Report(await (await DriverFor(taskId)).RaiseStoppedBudgetAsync(taskId, more)),
                ["update", var taskId] => await UpdateAsync(taskId),
                ["decline", var taskId, .. var rest] when DeclineOptions(rest) is var (reason, yes) => await DeclineAsync(taskId, reason, yes),
                ["resume", var taskId] => await ResumeTaskAsync(taskId),
                ["resume", var taskId, KeepPause] => Report(await (await DriverFor(taskId)).ResumeAsync(taskId)),
                ["merge", var taskId] when await (await DriverFor(taskId)).MergeAsync(taskId) is var merged => Report(merged) is var code && code != Ok ? code : merged.Merge is { Done: true } ? Ok : SetupFailed,
                ["answer", var taskId, var question, "--withdraw"] when long.TryParse(question, out var number) => await AnswerAsync(taskId, number, "", null, withdraw: true),
                ["answer", var taskId, var question, "--option", var option] when long.TryParse(question, out var number) => await AnswerAsync(taskId, number, "", option, withdraw: false),
                ["answer", var taskId, var question, "--option", var option, var text] when long.TryParse(question, out var number) => await AnswerAsync(taskId, number, text, option, withdraw: false),
                ["answer", var taskId, var question, var text] when long.TryParse(question, out var number) && !text.StartsWith("--", StringComparison.Ordinal) => await AnswerAsync(taskId, number, text, null, withdraw: false),
                ["allow", var tokens] when long.TryParse(tokens, out var more) => Allow(more),
                ["desk", "turn", var repository] => await DeskAsync(repository, null),
                ["desk", "say", var repository, var text] => await DeskAsync(repository, text),
                ["specialist", "turn", var repository, var name] => await SpecialistAsync(repository, name, null, retry: false),
                ["specialist", "say", var repository, var name, var text] => await SpecialistAsync(repository, name, text, retry: false),
                ["specialist", "retry", var repository, var name] => await SpecialistAsync(repository, name, null, retry: true),
                ["specialist", "show", var repository, var name] => ShowSpecialist(repository, name),
                ["serve"] => await ServeAsync(HostApp.DefaultPort),
                ["serve", "--port", var port] when int.TryParse(port, out var number) && number is >= 0 and <= 65535 => await ServeAsync(number),
                ["serve", "--mock", ..] when MockArguments(args) is var (scene, port) => await ServeMockAsync(scene, port),
                ["serve", "--at-logon", "on" or "off"] => AtLogon(on: args[2] == "on"),
                ["install", .. var rest] when Installer.Arguments(rest) is var (commit, source) => await Installer.InstallAsync(new InstalledBuilds(_data), _sourceControl, _working, commit, Out, _variables, _process.EndChildrenWithIt, source is null ? null : Full(source)),
                ["repos"] => ListRepositories(),
                ["repos", "add"] => AddRepository(_working),
                ["repos", "add", var path] when !path.StartsWith('-') => AddRepository(Full(path)),
                ["repos", "remove", var keyOrPath] when !keyOrPath.StartsWith('-') => RemoveRepository(keyOrPath),
                ["reach", "on", var outside] => ReachOn(outside),
                ["reach", "off"] => ReachOff(),
                ["reach", "pair"] => PairDevice(),
                ["reach", "devices"] => ListDevices(),
                ["reach", "forget", var device] => ForgetDevice(device),
                // The word, never a folder called so.
                ["feedback", "take", "none"] => ForgetReadingRepository(),
                ["feedback", "take", var keyOrPath] when !keyOrPath.StartsWith('-') => NameReadingRepository(keyOrPath),
                ["commit", .. var rest] => new CommitCommand(_working, Out, _sourceControl).Run(rest),
                ["friction"] => new FrictionCommand(_working, Out, _sourceControl).Run(),
                ["explain", var task, var step, .. var rest] => Explain(task, step, rest),
                ["measure", "--help"] => Fail(Invalid, Usage),
                ["measure", .. var rest] => Measure(rest),
                ["profile", "preview", var workflow, .. var rest] when !workflow.StartsWith('-') => PreviewProfile(workflow, rest),
                ["status", .. var rest] => _statuses.For(_working, _terminal).Run(rest),
                ["eval", .. var rest] => await new EvalCommand(_sourceControl, _evals, EvalHere()).RunAsync(rest),
                ["followup", "list"] => FollowUpsHere().List(null),
                ["followup", "list", var followUp] => FollowUpsHere().List(followUp),
                ["followup", "done", var followUp] => FollowUpsHere().Mark(followUp, FollowUpMarkKind.Done, ""),
                ["followup", "done", var followUp, "--note", var note] => FollowUpsHere().Mark(followUp, FollowUpMarkKind.Done, note),
                ["followup", "fail", var followUp] => FollowUpsHere().Mark(followUp, FollowUpMarkKind.Failed, ""),
                ["followup", "fail", var followUp, "--note", var note] => FollowUpsHere().Mark(followUp, FollowUpMarkKind.Failed, note),
                ["followup", "drop", var followUp] => FollowUpsHere().Mark(followUp, FollowUpMarkKind.Dropped, ""),
                ["followup", "drop", var followUp, "--note", var note] => FollowUpsHere().Mark(followUp, FollowUpMarkKind.Dropped, note),
                ["plan", "check"] => _planChecks.For(ArchiveHere().Root, Out).Run(),
                ["plan", "address", var file] => PlanHere().GiveAddress(file),
                ["plan", "finish", .. var plans] => PlanHere().Finish(plans),
                ["plan", "approve", var plan, .. var rest] => PlanHere().Approve(plan, rest),
                ["plan", "show", var plan] => PlanHere().Show(plan, SpendingHere(), _data, Running(_build.Version, _data)),
                ["plan", "done", var step] => PlanHere().Done(step, ""),
                ["plan", "done", var step, "--note", var note] => PlanHere().Done(step, note),
                ["plan", "fail", var step] => PlanHere().Fail(step, ""),
                ["plan", "fail", var step, "--note", var note] => PlanHere().Fail(step, note),
                ["plan", "drop", var step] => PlanHere().Drop(step, ""),
                ["plan", "drop", var step, "--note", var note] => PlanHere().Drop(step, note),
                ["plan", "answer", var choice, .. var said] when said.Length > 0 => PlanHere().Answer(choice, said),
                ["plan", "recheck", var plan] => await RecheckAsync(plan, all: false),
                ["plan", "recheck", var plan, "--all"] => await RecheckAsync(plan, all: true),
                ["plan", "budget", var plan, var tokens] => PlanHere().Budget(plan, tokens, SpendingHere()),
                ["plan", "decide", var plan, "approve"] => PlanHere().Decide(plan, SpendingHere(), _data),
                ["plan", "decide", var plan, "revise", "--reason", var note] => PlanHere().Revise(plan, note),
                ["plan", "decide", var plan, "revert"] => PlanHere().Revert(plan, null),
                ["plan", "decide", var plan, "revert", "--reason", var reason] => PlanHere().Revert(plan, reason),
                ["plan", "change", var plan, "approve", var number] => PlanHere().Change(plan, true, number, null),
                ["plan", "change", var plan, "decline", var number] => PlanHere().Change(plan, false, number, null),
                ["plan", "change", var plan, "decline", var number, "--reason", var reason] => PlanHere().Change(plan, false, number, reason),
                ["plan", "owner", var plan] => await OwnerAsync(plan, null),
                ["plan", "owner", var plan, var text] => await OwnerAsync(plan, text),
                ["plan", "decline", var plan, .. var rest] when DeclineOptions(rest) is var (reason, yes) =>
                    !yes && PlanHere().WarnsBeforeDecline(plan, _clock.GetUtcNow())
                        ? NotConfirmed
                        : await PlanHere().DeclineAsync(plan, reason, EndTaskAsync, SpendingHere()),
                ["version"] => PrintVersion(),
                _ => Fail(Invalid, Usage),
            };
        }
        catch (SalonSetupException e)
        {
            return Fail(e.Error == SetupError.WorkflowInvalid ? Invalid : SetupFailed, e.Message);
        }
        catch (Exception e)
        {
            return Fail(SetupFailed, e.Message);
        }
        finally
        {
            if (Interlocked.Exchange(ref _toolServer, null) is { } server)
            {
                await server.DisposeAsync();
            }
        }
    }

    /// <summary>The tasks of the current folder's repository.</summary>
    private TaskArchive ArchiveHere() => new(_working, _sourceControl);

    private int Explain(string task, string step, string[] options)
    {
        if (ExplainCommand.Options(options, out var refusal) is not var (attempt, withRole))
        {
            return Fail(Invalid, refusal!);
        }

        return new ExplainCommand(ArchiveHere(), SpendingHere, ProviderToAsk, Out, Error).Run(task, step, attempt, withRole);
    }

    private int Measure(string[] options)
    {
        if (MeasureCommand.Options(options, out var refusal) is not { } request)
        {
            return Fail(Invalid, refusal!);
        }

        return new MeasureCommand(ArchiveHere(), _sourceControl, _working, _data, Out).Run(request);
    }

    private int PreviewProfile(string workflow, string[] options)
    {
        if (ProfileCommand.Options(options, out var refusal) is not var (file, profile))
        {
            return Fail(Invalid, refusal!);
        }

        // The root whose salon.json a task started here reads.
        var command = new ProfileCommand(_working, () => ArchiveHere().Root, Out, Error);
        return command.Run(workflow, file, profile);
    }

    /// <summary>The provider a Desk, owner or Specialist turn runs on, with the repository's options; null where it names no provider.</summary>
    private IAgentProvider? RoleProvider(SalonConfig config, string role) =>
        ModelSelection.ConversationProvider(config, role) is { } name ? _providers(name, FullOptions(config.ProviderOptions)) : null;

    /// <summary>The registered providers that can hold a conversation, for a refusal of <paramref name="provider"/> where it cannot; null where it can.</summary>
    private IReadOnlyList<string>? ThatHold(SalonConfig config, IAgentProvider? provider) =>
        provider is null || Holds(provider)
            ? null
            : [.. _providerList.Names.Where(n => ProviderToAsk(n, config.ProviderOptions) is { } asked && Holds(asked))];

    private static bool Holds(IAgentProvider provider) =>
        provider is IConversationProvider && provider.Capabilities.HasFlag(ProviderCapabilities.Resume);

    /// <summary>A provider made only to be asked what it can do; null where this salon cannot make it.</summary>
    private IAgentProvider? ProviderToAsk(string name, IReadOnlyDictionary<string, string> options)
    {
        try
        {
            return _providers(name, FullOptions(options));
        }
        catch (Exception e) when (e is ArgumentException or IOException or UnauthorizedAccessException or InvalidOperationException or System.Text.Json.JsonException)
        {
            return null;
        }
    }

    /// <summary>The spending limit of the current folder's repository.</summary>
    private SpendingLimit SpendingHere() => _spending.OfFolder(_working, _data);

    /// <summary>The plan commands, as run from the current folder.</summary>
    private PlanCheck PlanHere() => _planChecks.For(_working, Out);

    private FollowUpCommand FollowUpsHere() => new(
        _working, Out, _sourceControl, _followUps, _clock, Running(_build.Version, _data) is { } running ? new BuildWork(_landedWork, running) : null);

    private EvalWorld EvalHere() => new()
    {
        Root = () => ArchiveHere().Root,
        Out = Out,
        Error = Error,
        Providers = _providerList,
        Provider = (name, options) =>
        {
            var provider = _providers(name, FullOptions(options));
            _process.EndChildrenWithIt();
            return provider;
        },
        Serving = async () =>
        {
            var server = _toolServer ??= await _toolServers();
            return new Eval.ToolServing(server.Register, server.Unregister);
        },
        Salon = root => EvalCommand.Checkout(Version, root),
        BuildVersion = KnownBuild(Version, Revision),
        Now = _clock.GetLocalNow,
    };

    internal const string Wait = "--wait";

    /// <summary>On <c>resume</c> of a task: what salon gives it where no person asked for that task, so that its own pause stays.</summary>
    internal const string KeepPause = "--keep-pause";

    /// <summary>
    /// Internal options the server passes, not for the person: all three of send back and retry for a send of the Desk's
    /// draft, and the subject alone of a decision on a task's gate, which names what the page showed.
    /// </summary>
    internal const string SubjectOption = "--subject";
    internal const string DraftOption = "--draft";
    internal const string EditedOption = "--edited";

    private static DraftActs.Send? DraftSend(string subject, string draft, string[] edited) =>
        edited is [] or [EditedOption] ? new DraftActs.Send(subject, draft, edited.Length > 0) : null;

    private PauseMoves PausesHere() => _pauseMoves.For(_data, _working);

    private int Pause(string[] target)
    {
        var moves = PausesHere();
        var (node, refusal) = moves.Resolve(target);
        return node is null ? Fail(SetupFailed, refusal!.Why) : Said(moves.Pause(node));
    }

    private int Abort(string[] target)
    {
        var moves = PausesHere();
        var (node, refusal) = moves.Resolve(target);
        return node is null ? Fail(SetupFailed, refusal!.Why) : Said(moves.Abort(node, ServerLock.Running(_data)));
    }

    /// <summary>Resumes what the words name, where that is no task. Null where the command is the resume of one task.</summary>
    private async Task<int?> ResumeNodeAsync(string[] target)
    {
        PauseMoves moves;
        Core.PauseNode? node;
        PauseRefusal? refusal;
        try
        {
            moves = PausesHere();
            (node, refusal) = moves.Resolve(target);
        }
        catch (Exception) when (target is [var named] && IsTask(named))
        {
            // What is certainly a task is resumed as one, which says for itself what is wrong.
            return null;
        }

        if (node is { Kind: Core.PauseKind.Task })
        {
            return null;
        }

        if (node is null)
        {
            // A task's own resume also refuses what is no task and what is over, in its own words.
            return target is [_] && refusal!.Fault is TargetFault.Unknown or TargetFault.FinishedTask
                ? null
                : Fail(SetupFailed, refusal!.Why);
        }

        var launcher = Launcher();
        return Said(await moves.ResumeAsync(node, async taskId =>
        {
            var outcome = await launcher.ResumeKeepingPauseAsync(taskId);
            return (outcome.Done, outcome.Message);
        }));
    }

    private bool IsTask(string word)
    {
        var archive = ArchiveHere();
        return Addresses.Parse(word) is { } address ? archive.TaskIdOf(address) is not null : archive.TaskIds().Contains(word);
    }

    private int Said(PauseMove move)
    {
        if (move.Refusal is { } why)
        {
            return Fail(SetupFailed, why);
        }

        foreach (var line in move.Lines)
        {
            Out.WriteLine(line);
        }

        return move.Failed ? SetupFailed : Ok;
    }

    /// <summary>
    /// The person's answer to a Desk's proposal of this repository. It goes through the path the page's answer takes, which checks
    /// it and records it, and which needs no server: a task it starts gets a process of its own.
    /// </summary>
    private async Task<int> DecideProposalAsync(string given, string[] said)
    {
        (string? Option, string? Text, string? File) answer = said switch
        {
            [Widgets.Approve] => (Widgets.Approve, null, null),
            [Widgets.Approve, "--description-file", var path] => (Widgets.Approve, null, path),
            [Widgets.Decline] => (Widgets.Decline, null, null),
            [Widgets.Decline, "--reason", var reason] => (Widgets.Decline, reason, null),
            [Widgets.StartNow] => (Widgets.StartNow, null, null),
            [Widgets.DropWait] => (Widgets.DropWait, null, null),
            _ => (null, null, null),
        };
        if (answer.Option is not { } option)
        {
            return Fail(Invalid, Usage);
        }

        var text = answer.Text;
        if (answer.File is { } file)
        {
            text = File.ReadAllText(Full(file));
            // The answer path takes an empty text for the description as it was proposed.
            if (string.IsNullOrWhiteSpace(text))
            {
                return Fail(SetupFailed, $"{file} is empty, so nothing was approved. Leave --description-file out to approve the text as proposed.");
            }
        }

        // The list holds main checkouts, and this shell may be in a linked one.
        var root = PlanLandings.Open(_working, _sourceControl).MainRootFolder;
        if (Repositories.Read().FirstOrDefault(r => string.Equals(Path.GetFullPath(r.Path), Path.GetFullPath(root), StringComparison.OrdinalIgnoreCase)) is not { } listed)
        {
            return Fail(SetupFailed, "This repository is not on the machine's list, and its Desk's conversation is kept there. salon repos add lists it.");
        }

        var id = Addresses.Parse(given)!.Value.ToString();
        var desk = DeskRoom.Folder(_data, listed.Key);
        var state = ConversationHost.Read(desk).ToldTo(new DeskQuestions(Repositories, _sourceControl, _clock, _data).Holder(listed.Key, listed.Path));
        if (state.Forks.Any(f => f.Put.Id == id))
        {
            return Fail(SetupFailed, $"{id} is a question, which is answered on the page.");
        }

        if (state.Proposals.FirstOrDefault(p => p.Asked.Id == id) is not { } proposal)
        {
            return Fail(SetupFailed, "That is not a proposal that waits on you. A Specialist's proposal is answered on the page.");
        }

        var machine = new MachineCommands(Repositories, Repositories, _sourceControl, _ownerRooms, _deskRooms, _specialistRooms, _spending, _salon.FileName, _salon.Leading, null, _data, _pauses(_data), _clock);
        var outcome = await machine.AnswerAsync(WorldView.DeskNodeId(listed.Key), id, option, text);
        if (!outcome.Done)
        {
            return Fail(SetupFailed, outcome.Message);
        }

        if (option is Widgets.Approve or Widgets.StartNow)
        {
            foreach (var line in ProposalText.Account(proposal.Asked, outcome.TaskId is { } task ? machine.Reference(root, task) : null))
            {
                Out.WriteLine(line);
            }
        }

        // What the answer path says of one that waits, or of a record that could not be written.
        if (outcome.Message.Length > 0)
        {
            Out.WriteLine(outcome.Message);
        }

        if (outcome.TaskId is null)
        {
            if (option == Widgets.Approve && ServerLock.Running(_data) is null)
            {
                Out.WriteLine("No server runs: it starts only once a server runs.");
            }
            else if (option == Widgets.Decline)
            {
                Out.WriteLine($"Proposal {id} was turned down.");
            }
            else if (option == Widgets.DropWait)
            {
                Out.WriteLine($"The wait of proposal {id} was dropped. No task was made.");
            }
        }

        return Ok;
    }

    /// <summary>The commands that may drive a task, and so are handed to a process of their own unless told to wait.</summary>
    private static bool Drives(string[] args) => args is ["task" or "resume" or "retry" or "decide" or "budget" or "answer" or "merge", ..];

    /// <summary>A command that may drive a task without the --wait given first or last; null where none was given to one.</summary>
    private static string[]? WithoutWait(string[] args) => args switch
    {
        [Wait, .. var rest] when Drives(rest) => rest,
        [.. var rest, Wait] when Drives(rest) => rest,
        _ => null,
    };

    /// <summary>
    /// Has a process of its own run the command, which goes on when this one ends. Returns once that one has the task in
    /// hand, and where it drives none, once it has ended, with what it said and its exit code.
    /// </summary>
    private async Task<int> HandOffAsync(string[] args)
    {
        var (taskId, exitCode) = await TaskLauncher.DetachAsync(_salon.FileName, _salon.Leading, _working, args, Out, Error);
        if (taskId is null)
        {
            return exitCode;
        }

        Out.WriteLine($"task {taskId}: under way");
        Out.WriteLine($"salon serve shows how it stands; what drives it writes to {Driver.RecordPath(taskId, "driver.out")}");
        return Ok;
    }

    private async Task<int> RecheckAsync(string plan, bool all)
    {
        _process.EndChildrenWithIt();
        return await PlanHere().RecheckAsync(plan, all, _queues(_data), _data);
    }

    /// <summary>Serves step tools for the length of one command, to a provider whose agent reaches them over MCP.</summary>
    private McpToolServer? _toolServer;

    /// <summary>The whole command line when it began with --detached, which is taken off before the command is read.</summary>
    private string[]? _detachedAs;

    private TaskLauncher Launcher() => new(ArchiveHere().Root, _salon.FileName, _salon.Leading);

    /// <summary>The machine's one server: every listed repository, from whichever folder it is started in.</summary>
    private async Task<int> ServeAsync(int port)
    {
        if (Version == SalonHome.Dev && SalonHome.IsMachineFolder(_data))
        {
            return Fail(SetupFailed,
                $"A build of the source tree does not serve the machine's own data folder: it would take the installed server's place. " +
                $"Name another folder in {SalonHome.Variable}, or use the installed salon.");
        }

        var repositories = Repositories;
        repositories.Read();
        using var held = ServerLock.Take(_data, Thread.Sleep);
        var archive = new ArchivedTasks(_data);
        try
        {
            var server = new ServiceCollection().Add(_registered.All);
            server
                // The ones this command uses, not others made as they were.
                .AddSingleton(_sourceControl)
                .AddSingleton(_clock)
                .AddSingleton<IRepositorySource>(repositories)
                .AddSingleton(archive)
                .AddSingleton<IFolders>(new MachineFolders(repositories, folder => _marked(folder)))
                .AddSingleton(new PageBuild(BuildLabel(Version, Revision)))
                .AddServedCommands(new MachineCommands(repositories, repositories, _sourceControl, _ownerRooms, _deskRooms, _specialistRooms, _spending, _salon.FileName, _salon.Leading, archive, _data, _pauses(_data), _clock));
            if (Served(Version, _data) is { } served)
            {
                server.AddSingleton(served);
            }

            if (Running(Version, _data) is { } running)
            {
                server.AddSingleton(running);
            }

            if (_variables(Rights.SearchKeyVariable) is { } searchKey && !string.IsNullOrWhiteSpace(searchKey))
            {
                server.AddSingleton(new SearchKey(searchKey));
            }

            return await HostApp.RunAsync(server, port, Out, address => held.Announce(address, Version), _stop);
        }
        catch (ReachPortInUseException e)
        {
            return Fail(SetupFailed, e.Port == port
                ? $"Port {port} is the one phones reach salon on. Serve on another with --port."
                : $"Port {e.Port}, which phones reach salon on, is in use. Free it, or turn reach off: salon reach off.");
        }
        catch (IOException e) when (e.InnerException is Microsoft.AspNetCore.Connections.AddressInUseException)
        {
            return Fail(SetupFailed, $"Port {port} is in use by something that is not this salon server. Free it, or serve on another with --port.");
        }
    }

    /// <summary>
    /// What a server of this version holds against the build in use in this data folder. Null for a build of the source
    /// tree, which no install replaces.
    /// </summary>
    internal static ServedBuild? Served(string version, string data) =>
        version == SalonHome.Dev ? null : new(version, new InstalledBuilds(data).Current);

    /// <summary>
    /// The installed build of this version, with the commit it was made from. Null for a build of the source tree, which
    /// may hold what is not committed, and where the version does not tell its commit.
    /// </summary>
    internal static RunningBuild? Running(string version, string data) =>
        version != SalonHome.Dev && new InstalledBuilds(data).Commit(version) is { } commit ? new(version, commit) : null;

    private const string LogonEntry = "salon";

    /// <summary>Makes or removes the entry by which the system starts the installed <c>salon serve</c> at logon.</summary>
    private int AtLogon(bool on)
    {
        if (!_build.OnWindows)
        {
            return Fail(SetupFailed, "salon can be started at logon on Windows only. Here, start `salon serve` by the system's own means.");
        }

        if (_build.Version == SalonHome.Dev)
        {
            return Fail(SetupFailed, "A build of the source tree is not started at logon. Use the installed salon.");
        }

        // The launcher, which starts the version in use: never a version's own folder, which a later install leaves behind.
        var launcher = Path.Combine(new InstalledBuilds(_data).Bin, SalonHome.ExecutableName);
        var found = _logon.Read(LogonEntry);
        // An entry is this salon's when it starts this launcher, whatever else its command says.
        var other = found is not null && !found.Contains($"\"{launcher}\"", StringComparison.OrdinalIgnoreCase);
        if (!on)
        {
            if (found is null)
            {
                Out.WriteLine("salon was not set to start at logon; nothing to remove.");
            }
            else if (other)
            {
                Out.WriteLine($"Nothing removed: the logon entry named {LogonEntry} is not of this salon. It runs: {found}");
            }
            else
            {
                _logon.Remove(LogonEntry);
                Out.WriteLine("Removed the logon entry: from the next logon salon is not started. A server that runs now goes on.");
            }

            return Ok;
        }

        if (!File.Exists(launcher))
        {
            return Fail(SetupFailed, $"There is no launcher at {launcher}, so the entry would start nothing. Run: salon install");
        }

        if (other)
        {
            return Fail(SetupFailed,
                $"A logon entry named {LogonEntry} already runs something else: {found}. Turn it off with the salon that made it, or remove it, then try again.");
        }

        // A console program started at logon keeps a window open; the headless console host gives it a console that has none.
        _logon.Write(LogonEntry, $"\"{Path.Combine(Environment.SystemDirectory, "conhost.exe")}\" --headless \"{launcher}\" serve");
        Out.WriteLine($"""
            Made a logon entry: from the next logon, {launcher} serve is started with no window.
            No server is started or stopped now.
            """);
        return Ok;
    }

    /// <summary>Beside the machine's server, never in its place.</summary>
    public const int MockPort = HostApp.DefaultPort + 1;

    /// <summary>The scene and the port of `serve --mock`, or null when the command is not one.</summary>
    internal static (string Scene, int Port)? MockArguments(string[] args) => args switch
    {
        ["serve", "--mock", var scene] when !scene.StartsWith('-') => (scene, MockPort),
        ["serve", "--mock", var scene, "--port", var port] when !scene.StartsWith('-') && int.TryParse(port, out var number) && number is >= 0 and <= 65535 => (scene, number),
        _ => null,
    };

    /// <summary>The page over a made-up world and nothing else: its tasks, commands and folders are all the world's own.</summary>
    internal static WebApplication MockApp(MockWorld world, int port, TimeProvider time, ServerLogging? logging = null)
    {
        var shown = new ServiceCollection()
            .AddSingleton<ITaskFeed>(world)
            .AddSingleton<IWorldFeed>(world)
            .AddSingleton<ITaskCommands>(world)
            .AddSingleton<IPlanMoves>(world)
            .AddSingleton<ISpecialistCommands>(world)
            .AddSingleton<IPauseCommands>(world)
            .AddSingleton<IFolders>(world)
            .AddSingleton<IFrictionFeed>(world)
            .AddSingleton<IUnchangedPassFeed>(world)
            .AddSingleton<IUsageFeed>(world)
            .AddSingleton<IFeedback>(world)
            .AddSingleton<IMachineFeed>(new MockMachineFeed(world))
            .AddSingleton<IPageClock>(new SceneClock(world, time))
            .AddSingleton(new PageBuild(BuildLabel(Version, Revision)));
        if (logging is not null)
        {
            shown.AddSingleton(logging);
        }

        // A scene with no figures of Tavily's is as a server with no key.
        if (world.SearchCredits is not null)
        {
            shown.AddSingleton<ISearchFiguresFeed>(world);
        }

        return HostApp.BuildShown(shown, port, world.Paired);
    }

    /// <summary>The time a made-up world's page reckons by: the scene's own, in which its events are dated.</summary>
    private sealed class SceneClock(MockWorld world, TimeProvider time) : IPageClock
    {
        public DateTimeOffset Now => world.Moment;

        public IDisposable Every(TimeSpan period, Action tick) => time.CreateTimer(_ => tick(), null, period, period);
    }

    /// <summary>A made-up world on the page, for building the page. No repository is read and nothing is started.</summary>
    private async Task<int> ServeMockAsync(string scene, int port)
    {
        if (Version != SalonHome.Dev)
        {
            return Fail(SetupFailed, "An installed salon serves no made-up world. Serve one from the source tree: dotnet run --project src/Salon.Cli -- serve --mock <scene>");
        }

        if (Scenes.Load(scene) is not { } world)
        {
            return Fail(Invalid, $"There is no scene '{scene}'. The scenes are: {string.Join(", ", Scenes.All.Select(s => s.Name))}.");
        }

        if (SalonHome.IsMachineFolder(_data))
        {
            return Fail(SetupFailed,
                $"A build of the source tree does not serve the machine's own data folder: it would take the installed server's place. " +
                $"Name another folder in {SalonHome.Variable}.");
        }

        using var held = ServerLock.Take(_data, Thread.Sleep);
        using var clock = new Timer(_ => world.Advance(_clock.GetUtcNow()), null, TimeSpan.Zero, TimeSpan.FromMilliseconds(250));
        try
        {
            Out.WriteLine($"scene {world.Scene}: {world.About}");
            await using var app = MockApp(world, port, _clock, _logging);
            return await HostApp.ServeAsync(app, Out, address => held.Announce(address, Version), _stop);
        }
        catch (IOException e) when (e.InnerException is Microsoft.AspNetCore.Connections.AddressInUseException)
        {
            return Fail(SetupFailed, $"Port {port} is in use. Free it, or serve on another with --port.");
        }
    }

    private async Task<int> StartAsync(string workflow, string[] rest)
    {
        var flags = ParseFlags(rest);
        if (flags is null || flags.Keys.Any(k => k is not ("description" or "description-file" or "budget")) || flags.ContainsKey("description") == flags.ContainsKey("description-file"))
        {
            return Fail(Invalid, Usage);
        }

        long? budget = null;
        if (flags.TryGetValue("budget", out var budgetText))
        {
            if (!long.TryParse(budgetText, out var parsed) || parsed < 0)
            {
                return Fail(Invalid, $"--budget takes a whole number of weighted tokens, not '{budgetText}'.");
            }

            budget = parsed;
        }

        var description = flags.TryGetValue("description-file", out var descriptionFile) ? File.ReadAllText(Full(descriptionFile)) : flags["description"];
        var outcome = await Launcher().StartAsync(description, workflow, budget);
        if (!outcome.Done)
        {
            return Fail(SetupFailed, outcome.Message);
        }

        Out.WriteLine($"task {outcome.TaskId}: started");
        return Ok;
    }

    /// <summary>Tells the caller the task is in hand, then turns this process's output to a file in the task folder.</summary>
    private void Detach(string taskId, string taskDirectory)
    {
        try
        {
            Out.WriteLine($"{TaskLauncher.DrivingPrefix}{taskId}");
            Out.Flush();
        }
        catch (IOException)
        {
            // The caller has gone; the task carries on.
        }

        var file = new FileStream(Path.Combine(taskDirectory, "driver.out"), FileMode.Append, FileAccess.Write, FileShare.ReadWrite | FileShare.Delete);
        var output = new StreamWriter(file) { AutoFlush = true };
        output.WriteLine($"--- {_clock.GetLocalNow():yyyy-MM-dd HH:mm:ss} salon {Version}: {string.Join(' ', _detachedAs![1..]).ReplaceLineEndings(" ")}");

        // The console as well: what a library writes there itself would otherwise be lost with the caller.
        var shared = TextWriter.Synchronized(output);
        _process.TurnConsoleTo(shared);
        _terminal.TurnTo(shared, shared);
    }

    /// <summary>A path as the person gave it, which is read from the folder the command is given in.</summary>
    private string Full(string path) => Path.GetFullPath(path, _working);

    /// <summary>Provider options with their paths made whole. A bare program name is left to be looked up on the path.</summary>
    private Dictionary<string, string> FullOptions(IReadOnlyDictionary<string, string> options) => _providerList.Whole(options, Full);

    private async Task<Driver> NewDriver(IAgentProvider provider, IReadOnlyList<IAgentProvider> others)
    {
        _process.EndChildrenWithIt();
        if (others.Append(provider).Any(p => p.Capabilities.HasFlag(ProviderCapabilities.AcceptsToolServer)))
        {
            _toolServer = await _toolServers();
        }

        var driver = _drivers.For(_working, provider, _queues(_data), _data, _variables(Rights.SearchKeyVariable), _toolServer);
        foreach (var other in others)
        {
            driver.RegisterProvider(other);
        }

        driver.Driving = _detachedAs is null ? null : Detach;
        driver.BuildVersion = KnownBuild(Version, Revision);
        return driver;
    }

    /// <summary>The commit an installed build was made from, or "dev" for a build of the source tree.</summary>
    public static string Version { get; } = Metadata("SalonVersion")!;

    /// <summary>The commit checked out when this was built, where git could tell it.</summary>
    internal static string? Revision { get; } = Metadata("SalonRevision");

    /// <summary>
    /// The build as the page names it: an installed build's version, and for a build of the source tree "dev" with the
    /// commit it was built at, if known. Such a build may hold changes that are not committed.
    /// </summary>
    internal static string BuildLabel(string version, string? revision)
    {
        if (version != SalonHome.Dev || string.IsNullOrEmpty(revision))
        {
            return version;
        }

        return $"{version} {revision[..Math.Min(12, revision.Length)]}";
    }

    /// <summary>The build as a task's log records it: empty for a build of the source tree whose commit is not known.</summary>
    internal static string KnownBuild(string version, string? revision) =>
        version == SalonHome.Dev && string.IsNullOrEmpty(revision) ? "" : BuildLabel(version, revision);

    private static string? Metadata(string key) => typeof(Program).Assembly
        .GetCustomAttributes(typeof(System.Reflection.AssemblyMetadataAttribute), inherit: false)
        .Cast<System.Reflection.AssemblyMetadataAttribute>()
        .FirstOrDefault(a => a.Key == key)?.Value;

    private RepositoryList Repositories => new(_data, _sourceControl);

    private int ListRepositories()
    {
        foreach (var repository in Repositories.Read())
        {
            Out.WriteLine(Line(repository) + (RepositoryList.IsPresent(repository.Path, _sourceControl) ? "" : "  (missing)"));
        }

        return Ok;
    }

    private int AddRepository(string folder)
    {
        Out.WriteLine(Line(Repositories.Add(Full(folder))));
        return Ok;
    }

    private int RemoveRepository(string keyOrPath)
    {
        if (Repositories.Remove(KeyOrFull(keyOrPath)) is not { } removed)
        {
            return NotListed(keyOrPath);
        }

        Out.WriteLine($"removed {Line(removed)}");
        return Ok;
    }

    /// <summary>A listed key as it is, and anything else as a path.</summary>
    private string KeyOrFull(string keyOrPath) => Repositories.Read().Any(r => r.Key == keyOrPath) ? keyOrPath : Full(keyOrPath);

    private int NotListed(string keyOrPath) => Fail(SetupFailed, $"'{keyOrPath}' is not on the list. `salon repos` shows it.");

    private FeedbackStore KeptFeedback => new(_data, _clock);

    private int NameReadingRepository(string keyOrPath)
    {
        if (Repositories.Find(KeyOrFull(keyOrPath)) is not { } repository)
        {
            return NotListed(keyOrPath);
        }

        KeptFeedback.NameReadingRepository(repository);
        Out.WriteLine($"named to read feedback: {Line(repository)}");
        return Ok;
    }

    private int ForgetReadingRepository()
    {
        KeptFeedback.ForgetReadingRepository();
        Out.WriteLine("no repository is named to read feedback");
        return Ok;
    }

    private static string Line(ListedRepository repository) => $"{repository.Key}  {repository.Path}";

    private Reach Reach => new(_data, _clock);

    private int ReachOn(string address)
    {
        var host = Reach.On(address);
        Out.WriteLine($"""
            reach is on for https://{host}
            Start the salon server again: this takes effect when it next starts.
            Point the address at salon with Tailscale, on this machine:
              tailscale serve --bg http://127.0.0.1:{Reach.Port}
            """);
        return Ok;
    }

    private int ReachOff()
    {
        Reach.Off();
        Out.WriteLine("reach is off");
        return Ok;
    }

    private int PairDevice()
    {
        var code = Reach.Pair();
        Out.WriteLine(code);
        Out.WriteLine($"Enter it on the device within {Reach.CodeLife.TotalMinutes:0} minutes. It pairs one device.");
        return Ok;
    }

    private int ListDevices()
    {
        string Day(DateTimeOffset at) => TimeZoneInfo.ConvertTime(at, _clock.LocalTimeZone).ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture);

        foreach (var device in Reach.Devices())
        {
            Out.WriteLine($"{device.Id}  paired {Day(device.Paired)}, last used {Day(device.Used)}");
        }

        return Ok;
    }

    private int ForgetDevice(string id)
    {
        if (!Reach.Forget(id))
        {
            return Fail(SetupFailed, $"'{id}' is not a paired device. `salon reach devices` shows them.");
        }

        Out.WriteLine($"forgot {id}");
        return Ok;
    }

    private int PrintVersion()
    {
        Out.WriteLine(Version);
        return Ok;
    }

    private int Validate(string nameOrPath)
    {
        var violations = Validator.Validate(LoadWorkflow(nameOrPath, repositoryRoot: null), Policy.ProtectedPaths(_providerList.ForCore));
        foreach (var v in violations)
        {
            Error.WriteLine($"{v.Code} {v.Message}");
        }

        WarnOfClaims();

        if (violations.Count == 0)
        {
            Out.WriteLine("valid");
        }

        return violations.Count == 0 ? Ok : Invalid;
    }

    private async Task<int> TaskAsync(string nameOrPath, string[] rest)
    {
        var flags = ParseFlags(rest);
        if (flags is null || flags.ContainsKey("provider") == flags.ContainsKey("default-provider") || flags.Keys.Any(k => !SalonFlags.Task.Contains(k) && !_providerList.OptionNames.Contains(k)))
        {
            return Fail(Invalid, Usage);
        }

        var pinned = flags.ContainsKey("provider");
        var providerName = flags[pinned ? "provider" : "default-provider"];
        if (!_providerList.IsRegistered(providerName))
        {
            return Fail(Invalid, $"Unknown provider '{providerName}'. The registered providers are: {string.Join(", ", _providerList.Names)}.");
        }

        long? budget = null;
        if (flags.TryGetValue("budget", out var budgetText))
        {
            if (!long.TryParse(budgetText, out var parsed) || parsed < 0)
            {
                return Fail(Invalid, $"--budget takes a whole number of weighted tokens, not '{budgetText}'.");
            }

            budget = parsed;
        }

        if (flags.ContainsKey("description") && flags.ContainsKey("description-file"))
        {
            return Fail(Invalid, "Give --description or --description-file, not both.");
        }

        var description = flags.TryGetValue("description-file", out var descriptionFile) ? File.ReadAllText(Full(descriptionFile)) : flags.GetValueOrDefault("description", "");
        if (string.IsNullOrWhiteSpace(description) && _providerList.NeedsDescription(providerName))
        {
            return Fail(Invalid, $"Provider '{providerName}' needs a description: give --description <text> or --description-file <path>.");
        }

        var providerOptions = FullOptions(flags.Where(f => !SalonFlags.Task.Contains(f.Key)).ToDictionary(f => f.Key, f => f.Value));

        var steps = flags.GetValueOrDefault("steps", "").Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
        if (flags.ContainsKey("steps") && steps.Length == 0)
        {
            return Fail(Invalid, "--steps takes the steps of a plan the task is for, such as SAL-PL-1a,SAL-PL-1b.");
        }

        var builds = flags.GetValueOrDefault("builds", "").Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
        if (flags.ContainsKey("builds") && builds.Length == 0)
        {
            return Fail(Invalid, "--builds takes the steps of a plan that is not approved which the task builds, such as SAL-PL-3a.");
        }

        if (flags.TryGetValue("new-address", out var newAddress) && newAddress != Addresses.Concept)
        {
            return Fail(Invalid, $"--new-address takes {Addresses.Concept}, for a task that writes a new concept.");
        }

        var options = new TaskOptions
        {
            TaskId = flags.GetValueOrDefault("task-id"),
            Specialist = flags.GetValueOrDefault("specialist"),
            Proposal = flags.GetValueOrDefault("proposal"),
            NewAddress = newAddress,
            ProviderName = providerName,
            ProviderOptions = providerOptions,
            Budget = budget,
            Description = description.Trim(),
            DispatchedBy = flags.GetValueOrDefault("dispatched-by", ""),
            Steps = steps,
            Builds = builds,
            Rewrites = flags.GetValueOrDefault("rewrites"),
            Reshapes = flags.GetValueOrDefault("reshapes", "").Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries),
            Mend = flags.GetValueOrDefault("mend"),
            Version = Version,
        };
        var workflow = LoadWorkflow(nameOrPath, ArchiveHere().Root);
        var provider = _providers(providerName, providerOptions);
        List<IAgentProvider> others = [];
        if (!pinned)
        {
            var config = ConfigLoader.Load(_working) with { Provider = providerName };
            workflow = ModelSelection.Bind(workflow, config, out var refusal);
            if (refusal is not null)
            {
                return Fail(SetupFailed, refusal);
            }

            foreach (var name in workflow.Steps.Select(s => s.Assignment?.Provider).OfType<string>().Distinct().Where(n => n != providerName))
            {
                others.Add(_providers(name, providerOptions));
            }
        }

        var driver = await NewDriver(provider, others);
        WarnOfClaims();
        return Report(await driver.StartAsync(workflow, options));
    }

    /// <summary>Prints a warning for each claim in the repository's salon.json that the machine's budget could never grant.</summary>
    private void WarnOfClaims()
    {
        string repository;
        try
        {
            repository = SpendingHere().Root;
        }
        catch (GitException)
        {
            return;
        }

        foreach (var warning in ClaimWarnings.For(repository, _data))
        {
            Error.WriteLine($"warning: {warning}");
        }
    }

    /// <summary>How long a Desk's turn waits for one already under way before it leaves what was said to that one.</summary>
    private static readonly TimeSpan DeskPatience = TimeSpan.FromSeconds(5);

    /// <summary>Allows the current folder's repository more than its limit, for the period now.</summary>
    private int Allow(long tokens)
    {
        var limit = SpendingHere();
        Out.WriteLine(limit.Describe(limit.Allow(ConfigLoader.Load(limit.Root), tokens)));
        return 0;
    }

    private async Task<int> AnswerAsync(string taskId, long question, string text, string? option, bool withdraw)
    {
        var result = await (await DriverFor(taskId)).AnswerAsync(taskId, question, text, option, withdraw);
        Out.WriteLine($"question {question}: {(withdraw ? "withdrawn" : "replied to")}");
        if (result.KeptFor is { } holder)
        {
            Out.WriteLine($"Kept, and not yet recorded. {holder} That process records it.");
            return Ok;
        }

        return Report(result);
    }

    private async Task<int> ResumeTaskAsync(string taskId)
    {
        var result = await (await DriverFor(taskId)).ResumeAsync(taskId, liftPause: true);
        if (result.KeptFor is { } left)
        {
            Out.WriteLine($"Its pause is lifted. {left}");
            return Ok;
        }

        return Report(result);
    }

    private async Task<int> BudgetAsync(string taskId, long tokens)
    {
        var result = await (await DriverFor(taskId)).RaiseBudgetAsync(taskId, tokens);
        if (result.KeptFor is { } holder)
        {
            Out.WriteLine($"Kept, and not yet recorded. {holder} That process records it.");
            return Ok;
        }

        if (result.BoundNow is { } bound)
        {
            Out.WriteLine($"task {result.TaskId}: its budget is now {bound} weighted tokens");
            return Ok;
        }

        return Report(result);
    }

    private async Task<int> RetryAfterAsync(string taskId, string after, string? note)
    {
        var result = await (await DriverFor(taskId)).RetryAfterAsync(taskId, after, note);
        Out.WriteLine($"task {result.TaskId}: waits for {Addresses.Parse(after)} to be merged, then to be retried");
        return Ok;
    }

    private async Task<int> FollowWaitAsync(string taskId, string after)
    {
        var result = await (await DriverFor(taskId)).FollowWaitAsync(taskId, after);
        var state = TaskState.Fold(ArchiveHere().Events(taskId).ReadFrom(0).Events);
        if (state.WaitEndReason is { } ended)
        {
            Out.WriteLine($"task {taskId}: not retried. {ended}");
            return Ok;
        }

        return Report(result);
    }

    private async Task<int> UpdateAsync(string taskId)
    {
        var driver = await DriverFor(taskId);
        var before = ArchiveHere().Events(taskId).ReadFrom(0).Events.Count;
        await driver.BringUpToDateAsync(taskId);
        var events = ArchiveHere().Events(taskId).ReadFrom(0).Events;
        var state = TaskState.Fold(events);
        if (state.NotUpToDate is { } held)
        {
            return Fail(SetupFailed, held);
        }

        Out.WriteLine(events.Skip(before).OfType<BroughtUpToDate>().ToList() switch
        {
            [{ MarksTakenOut: true } fix] => $"task {taskId}: recorded the commit that takes the marks out. {fix.With} had nothing new to take in",
            [{ MarksTakenOut: true } fix, ..] => $"task {taskId}: recorded the commit that takes the marks out, and took in what {fix.With} is at",
            _ => $"task {taskId}: brought up to date",
        });
        return Ok;
    }

    /// <summary>
    /// Gives the owner of a plan of the current folder's repository a turn on what was said to it. With
    /// <paramref name="say"/>, that is said to it first, and what it answers is printed.
    /// </summary>
    private async Task<int> OwnerAsync(string address, string? say)
    {
        if (Addresses.Parse(address) is not { Kind: Addresses.Plan } plan)
        {
            return Fail(Invalid, $"'{address}' is not the address of a plan.");
        }

        if (say is not null && string.IsNullOrWhiteSpace(say))
        {
            return Fail(Invalid, "Say something.");
        }

        var root = ArchiveHere().Root;
        if (Repositories.Read().FirstOrDefault(r => string.Equals(Path.GetFullPath(r.Path), Path.GetFullPath(root), StringComparison.OrdinalIgnoreCase)) is not { } listed)
        {
            return Fail(SetupFailed, "This repository is not on the machine's list, and a plan's owner is kept there. salon repos add lists it.");
        }

        var config = ConfigLoader.Load(listed.Path);
        var noProvider = config.NoProvider();
        var model = ModelSelection.ConversationModel(config, "owner")?.Id;
        if (model is null && noProvider is null)
        {
            return Fail(SetupFailed, "The repository names no model in its salon.json for a plan's owner to use.");
        }

        var room = _ownerRooms.For(_data, listed.Key, listed.Path, plan, model ?? "", config);
        if (room.Ended() is { } ended)
        {
            return Fail(SetupFailed, ended);
        }

        var provider = RoleProvider(config, "owner");
        _process.EndChildrenWithIt();
        if (provider?.Capabilities.HasFlag(ProviderCapabilities.AcceptsToolServer) == true)
        {
            _toolServer = await _toolServers();
        }

        var host = new ConversationHost(provider, _clock, _toolServer, ThatHold(config, provider));
        var from = ConversationHost.Read(room.Settings.Directory).LastSeq;
        if (say is not null)
        {
            host.Say(room.Settings, ConversationState.Human, say.Trim());
        }

        Directory.CreateDirectory(room.Settings.Directory);
        if (_detachedAs is not null)
        {
            Detach($"owner:{plan}", room.Settings.Directory);
        }

        // Asked after the server is told of the turn, and not as a refusal: nothing records a held turn as refused.
        if (Held(listed.Path, PauseSubject.Owner(plan.ToString())) is { } paused)
        {
            CloseHandover(host, room.Settings, paused);
            return Fail(SetupFailed, Kept(paused));
        }

        try
        {
            await room.RunTurnAsync(host, refusal: () => noProvider ?? UnfitModel.Refusal(ModelSelection.UnfitForRole(config, ModelSelection.ConversationProvider(config, "owner")!, "owner")) ?? _spending.OfFolder(listed.Path, _data).Refusal(config));
        }
        catch (Exception e) when (_detachedAs is not null && e is not SalonSetupException { Error: SetupError.TaskBusy })
        {
            // The server was told a turn is under way: what waits on it must not wait on one that never began.
            host.Refuse(room.Settings, $"The owner's turn could not be given: {e.Message}");
            throw;
        }

        var state = ConversationHost.Read(room.Settings.Directory);
        foreach (var line in state.Lines.Where(l => l.Seq > from && l.From == ConversationState.Agent))
        {
            Out.WriteLine(line.Text);
        }

        return state.LastProblem is { } problem ? Fail(SetupFailed, problem) : Ok;
    }

    private PauseHold? Held(string repositoryRoot, PauseSubject subject)
    {
        try
        {
            return PauseHold.At(_pauses(_data), PlanLandings.Open(repositoryRoot, _sourceControl), subject);
        }
        catch (SalonSetupException e)
        {
            return new PauseHold(e.Message, Own: false, Parent: true);
        }
    }

    private static string Kept(PauseHold paused) => $"{paused.Why} What waits for it is kept, and answered after Resume.";

    /// <summary>A hand-over asked just before a pause is not kept for Resume: it would act long after it was typed.</summary>
    private static void CloseHandover(ConversationHost host, ConversationSettings settings, PauseHold paused) =>
        host.RecordIf(settings, state => state.HandoverRequest is { Turn: null }, new HandoverUnmade { Why = paused.Why });

    /// <summary>
    /// Has a listed repository's Desk take turns until nothing said to it is unanswered. With
    /// <paramref name="say"/>, that is said to it first and what it answers is printed.
    /// </summary>
    private async Task<int> DeskAsync(string repository, string? say)
    {
        if (Repositories.Read().FirstOrDefault(r => r.Key == repository) is not { } listed)
        {
            return Fail(SetupFailed, $"No repository '{repository}' is listed. salon repos lists them.");
        }

        var config = ConfigLoader.Load(listed.Path);
        var noProvider = config.NoProvider();
        var model = ModelSelection.ConversationModel(config, "desk")?.Id;
        if (model is null && noProvider is null)
        {
            return Fail(SetupFailed, $"The repository '{repository}' names no model in its salon.json for its Desk to use.");
        }

        var launcher = new TaskLauncher(listed.Path, _salon.FileName, _salon.Leading);
        var room = _deskRooms.For(_data, repository, listed.Path, launcher.Workflows, model ?? "", config);
        var provider = RoleProvider(config, "desk");
        _process.EndChildrenWithIt();
        if (provider?.Capabilities.HasFlag(ProviderCapabilities.AcceptsToolServer) == true)
        {
            _toolServer = await _toolServers();
        }

        var host = new ConversationHost(provider, _clock, _toolServer, ThatHold(config, provider));
        var from = ConversationHost.Read(room.Settings.Directory).LastSeq;
        if (say is not null)
        {
            if(string.IsNullOrWhiteSpace(say))
            {
                return Fail(Invalid, "Say something.");
            }

            host.Say(room.Settings, ConversationState.Human, say.Trim());
        }

        Directory.CreateDirectory(room.Settings.Directory);
        if (_detachedAs is not null)
        {
            Detach($"desk:{repository}", room.Settings.Directory);
        }

        var waited = System.Diagnostics.Stopwatch.StartNew();
        for (var turns = 0; turns < 8;)
        {
            if (Held(listed.Path, PauseSubject.Desk) is { } paused)
            {
                room.Waits(host);
                CloseHandover(host, room.Settings, paused);
                if (turns == 0)
                {
                    return Fail(SetupFailed, Kept(paused));
                }

                break;
            }

            try
            {
                // A turn that failed is not tried again by itself: what was said stays unanswered until the next is asked for.
                if (!await host.RunTurnAsync(new DeskQuestions(Repositories, _sourceControl, _clock, _data).Delivering(room.Settings, repository, listed.Path), room.Tools(host), first: () => room.ReportTasks(host), wakes: room.EscalationDue, needsAct: room.ActCause, subject: room.ActSubject, prepare: room.PrepareTurn, refusal: () => noProvider ?? UnfitModel.Refusal(ModelSelection.UnfitForRole(config, ModelSelection.ConversationProvider(config, "desk")!, "desk")) ?? _spending.OfFolder(listed.Path, _data).Refusal(config))
                    ||ConversationHost.Read(room.Settings.Directory).LastProblem is not null)
                {
                    break;
                }

                turns++;
            }
            catch (SalonSetupException e) when (e.Error == SetupError.TaskBusy && turns == 0 && waited.Elapsed < DeskPatience)
            {
                await Task.Delay(250);
            }
            catch (SalonSetupException e) when (e.Error == SetupError.TaskBusy && turns > 0)
            {
                // Another has taken up the conversation since this one's turn; what is left is its to answer.
                break;
            }
            catch (Exception e) when (_detachedAs is not null && e is not SalonSetupException { Error: SetupError.TaskBusy })
            {
                // The server was told a turn is under way: what waits on it must not wait on one that never began.
                host.Refuse(room.Settings, $"The Desk's turn could not be given: {e.Message}");
                throw;
            }
        }

        var state = ConversationHost.Read(room.Settings.Directory);
        // The key may have gone to another checkout during a turn, which is not shown what may repeat a quoted passage.
        var shown = state.ToldTo(new DeskQuestions(Repositories, _sourceControl, _clock, _data).Holder(repository, listed.Path));
        foreach (var line in shown.Lines.Where(l => l.Seq > from && l.From == ConversationState.Agent))
        {
            Out.WriteLine(line.Text);
        }

        foreach (var proposal in shown.Proposals.Where(p => p.Asked.Seq > from && p.Open))
        {
            Out.WriteLine($"proposed {proposal.Asked.Id}: {proposal.Asked.Name} ({proposal.Asked.Workflow}); approve or turn it down on the page, or with salon decide {proposal.Asked.Id} approve|decline");
        }

        return state.LastProblem is { } problem ? Fail(SetupFailed, problem) : Ok;
    }

    /// <summary>
    /// Gives a listed repository's Specialist one turn on everything that waits for it. With <paramref name="say"/>,
    /// that is said to it first, and waits for the next turn where one is under way. With <paramref name="retry"/>,
    /// the turn is given also after one that failed or was refused.
    /// </summary>
    private async Task<int> SpecialistAsync(string repository, string name, string? say, bool retry)
    {
        if (Repositories.Read().FirstOrDefault(r => r.Key == repository) is not { } listed)
        {
            return Fail(SetupFailed, $"No repository '{repository}' is listed. salon repos lists them.");
        }

        if (say is not null && string.IsNullOrWhiteSpace(say))
        {
            return Fail(Invalid, "Say something.");
        }

        var config = ConfigLoader.Load(listed.Path);
        var model = ModelSelection.ConversationModel(config, "specialist")?.Id;
        if (model is null && config.NoProvider() is null)
        {
            return Fail(SetupFailed, $"The repository '{repository}' names no model in its salon.json for its Specialists to use.");
        }

        var launcher = new TaskLauncher(listed.Path, _salon.FileName, _salon.Leading);
        var room = _specialistRooms.For(_data, listed.Key, listed.Path, name, launcher.Workflows, model ?? "", config, launcher.Specialists);
        var provider = RoleProvider(config, "specialist");
        _process.EndChildrenWithIt();
        if (provider?.Capabilities.HasFlag(ProviderCapabilities.AcceptsToolServer) == true)
        {
            _toolServer = await _toolServers();
        }

        var host = new ConversationHost(provider, _clock, _toolServer, ThatHold(config, provider));
        var from = ConversationHost.Read(room.Settings.Directory).LastSeq;
        Directory.CreateDirectory(room.Settings.Directory);
        if (say is not null)
        {
            host.Say(room.Settings, ConversationState.Human, say.Trim());
        }

        if (_detachedAs is not null)
        {
            Detach($"specialist:{repository}:{room.Name}", room.Settings.Directory);
        }

        string? held;
        try
        {
            held = await room.TakeTurnAsync(host, retry);
        }
        catch (SalonSetupException e) when (say is not null && e.Error == SetupError.TaskBusy)
        {
            Out.WriteLine("Said. A turn is under way, and the next one answers it.");
            return Ok;
        }
        catch (Exception e) when (_detachedAs is not null && e is not SalonSetupException { Error: SetupError.TaskBusy })
        {
            // The server was told a turn is under way: what waits on it must not wait on one that never began.
            host.Refuse(room.Settings, $"The Specialist's turn could not be given: {e.Message}");
            throw;
        }

        if (held is not null)
        {
            return Fail(SetupFailed, held);
        }

        var state = ConversationHost.Read(room.Settings.Directory);
        foreach (var line in state.Lines.Where(l => l.Seq > from && l.From == ConversationState.Agent))
        {
            Out.WriteLine(line.Text);
        }

        return state.ProblemAt > from && state.LastProblem is { } problem ? Fail(SetupFailed, problem) : Ok;
    }

    /// <summary>Prints what waits for a Specialist's turn and how it stands: why the last turn failed in one line, or that it is running, waiting or idle. Consumes nothing.</summary>
    private int ShowSpecialist(string repository, string name)
    {
        if (Repositories.Read().FirstOrDefault(r => r.Key == repository) is not { } listed)
        {
            return Fail(SetupFailed, $"No repository '{repository}' is listed. salon repos lists them.");
        }

        var state = ConversationHost.Read(SpecialistRoom.Folder(_data, listed.Key, name));
        foreach (var line in state.Pending)
        {
            Out.WriteLine($"waiting, from {line.From}: {line.Text}");
        }

        var opened = PlanLandings.Open(listed.Path, _sourceControl);
        var standing = new SpecialistActivations(_data).Look(opened, name);
        if (!standing.Active && state.OpenTurn is null && state.LastProblem is null)
        {
            Out.WriteLine($"{standing.Name}: {(standing.Archived ? "archived" : "not active")} on this machine, so it takes no turn");
            return Ok;
        }

        var heard = standing.Active ? SpecialistPictures.Heard(opened, _data, name).Count : 0;
        Out.WriteLine($"{name}: {SpecialistTurnLine.Standing(state, _clock.GetUtcNow(), heard)}");
        return Ok;
    }

    /// <param name="repositoryRoot">The repository a task is to start in; null where no task is started.</param>
    private Workflow LoadWorkflow(string nameOrPath, string? repositoryRoot)
    {
        try
        {
            var source = Templates.Names.Contains(nameOrPath) ? nameOrPath : Full(nameOrPath);
            return repositoryRoot is null ? Templates.Resolve(source) : Templates.Resolve(source, repositoryRoot);
        }
        catch (System.Text.Json.JsonException e)
        {
            throw new SalonSetupException(SetupError.WorkflowInvalid, $"'{nameOrPath}' is not a valid workflow document: {e.Message}");
        }
    }

    /// <summary>Ends a task as <c>salon decline</c> does, for a person who has already asked.</summary>
    private async Task<bool> EndTaskAsync(string taskId, string reason) =>
        await CommandAsync(["decline", taskId, "--reason", reason, Yes]) is Ok or Escalated or BudgetExceeded or ProviderLimit;

    /// <summary>What follows the thing to decline; null where it is not options of declining.</summary>
    private static (string? Reason, bool Yes)? DeclineOptions(string[] options) => options switch
    {
        [] => (null, false),
        [Yes] => (null, true),
        ["--reason", var reason] => (reason, false),
        ["--reason", var reason, Yes] => (reason, true),
        [Yes, "--reason", var reason] => (reason, true),
        _ => null,
    };

    private async Task<int> DeclineAsync(string taskId, string? reason, bool yes)
    {
        var driver = await DriverFor(taskId);
        if (!yes && driver.Running(taskId) is { } running)
        {
            Out.WriteLine($"Nothing was stopped, and {running.Address ?? taskId} is not declined. Declining it would stop:");
            Out.WriteLine(PlanCheck.WouldStop(taskId, running, _clock.GetUtcNow()));
            Out.WriteLine(PlanCheck.ToGoOn);
            return NotConfirmed;
        }

        return Report(await driver.GiveUpAsync(taskId, reason));
    }

    private Task<Driver> DriverFor(string taskId)
    {
        var info = Driver.ReadTaskInfo(_working, taskId, _sourceControl);
        var options = FullOptions(info.ProviderOptions);
        return NewDriver(_providers(info.ProviderName, options), [.. info.OtherProviders.Select(name => _providers(name, options))]);
    }

    private static Dictionary<string, string>? ParseFlags(string[] args)
    {
        var flags = new Dictionary<string, string>();
        for (var i = 0; i < args.Length; i += 2)
        {
            if (!args[i].StartsWith("--", StringComparison.Ordinal) || i + 1 >= args.Length)
            {
                return null;
            }

            flags[args[i][2..]] = args[i + 1];
        }

        return flags;
    }

    private int Report(TaskResult result)
    {
        var outcome = result.Outcome == TaskOutcome.Rejected ? "Declined" : result.Outcome.ToString();
        Out.WriteLine(result.Declined ? $"task {result.TaskId}: Declined (it was {outcome})" : $"task {result.TaskId}: {outcome}");
        Out.WriteLine($"branch {result.TaskBranch}");
        foreach (var check in result.SkippedChecks)
        {
            Out.WriteLine($"check {check} skipped: {CheckSkipped.Why}");
        }

        if (result.CatalogueUncommitted is { } uncommitted)
        {
            Out.WriteLine(uncommitted);
        }

        if (result.Unchecked is { } unrun)
        {
            Out.WriteLine(unrun);
        }

        if (result.Fault is { } fault)
        {
            Out.WriteLine($"{fault}. To run the check again: salon retry {result.TaskId}");
        }

        if (result.Outcome == TaskOutcome.AwaitingGate && !result.Declined
            && TaskState.Fold(ArchiveHere().Events(result.TaskId).ReadFrom(0).Events).FollowUp is { } left)
        {
            FollowUpCommand.Write(Out, left);
        }

        if (result.Outcome == TaskOutcome.Paused && !result.Declined)
        {
            var resume = $"salon resume {result.TaskId}";
            Out.WriteLine(result.Paused is not { Forks: { } forks } paused ? $"paused. Once nothing holds it: {resume}"
                : paused.ForForksAlone ? $"paused. Held by {string.Join(", ", forks)}. salon's server resumes it once no fork holds it; without the server: {resume}"
                : $"paused. Held by {string.Join(", ", forks)}, and by a pause: {string.Join(", ", paused.Held.Except(forks))}. The pause must be resumed too. Once nothing holds it: {resume}");
        }

        if (result.Outcome == TaskOutcome.ProviderLimit && !result.Declined)
        {
            Out.WriteLine($"stopped at the provider's usage limit. Once it may be used again: salon resume {result.TaskId}");
        }

        if (result.StepStop && !result.Declined)
        {
            Out.WriteLine($"stopped at twice its step's estimate. To let it go on: salon budget {result.TaskId} <weighted tokens to add>");
        }

        var summary = Path.Combine(result.TaskDirectory, "summary.md");
        if (File.Exists(summary))
        {
            Out.WriteLine($"summary {summary}");
        }
        else if (result.SummaryCommit is not null)
        {
            Out.WriteLine($"summary git show {result.TaskBranch}:{Driver.RecordPath(result.TaskId, "summary.md")}");
        }
        if (result.Merge is { } merge && !result.Declined)
        {
            Out.WriteLine(merge.Done
                ? $"merged into {merge.Into} at {merge.Commit}"
                : $"not merged: {merge.Problem} When that is seen to: salon merge {result.TaskId}");
            foreach (var why in result.LibraryBranchesLeft)
            {
                Out.WriteLine(why);
            }
        }

        return result.Outcome switch
        {
            TaskOutcome.Escalated => Escalated,
            TaskOutcome.BudgetExceeded => BudgetExceeded,
            TaskOutcome.ProviderLimit => ProviderLimit,
            _ => Ok,
        };
    }

    private int Fail(int code, string message)
    {
        Error.WriteLine(message);
        return code;
    }
}
