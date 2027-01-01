using System.Diagnostics;
using System.Text;
using Salon.Core;
using Salon.Engine;
using Salon.UI;

namespace Salon.Cli;

/// <summary>
/// Starts and decides tasks of one repository by starting salon again as a process of its own, which drives the task and goes
/// on when this one ends. The command is <paramref name="fileName"/> with <paramref name="leading"/> before the rest.
/// </summary>
internal sealed class TaskLauncher(string repositoryRoot, string fileName, IReadOnlyList<string> leading)
{
    public const string Detached = "--detached";

    /// <summary>For <c>budget</c>: only of a task that stopped at its own budget, and that nothing holds.</summary>
    public const string StoppedOnly = "--stopped";
    public const string DrivingPrefix = "driving ";
    public const string DescriptionFolderPrefix = "salon-start-";

    private static readonly TimeSpan Patience = TimeSpan.FromMinutes(1);
    private static readonly TimeSpan Drain = TimeSpan.FromMilliseconds(250);

    public string Root => repositoryRoot;

    private string WorkflowFolder => Path.Combine(repositoryRoot, "docs", "salon", "workflows");

    public IReadOnlyList<string> Workflows =>
    [
        .. Templates.Names,
        .. Directory.Exists(WorkflowFolder)
            ? Directory.GetFiles(WorkflowFolder, "*.json").Select(f => Path.GetFileName(f)!).Except(Templates.Names).Order(StringComparer.Ordinal)
            : Enumerable.Empty<string>(),
    ];

    /// <summary>
    /// The workflow to start a proposal's task with, which is what the person was shown: the one assembled for it, and
    /// otherwise the named one, as <see cref="AsShown"/> reads it.
    /// </summary>
    public (Workflow? Now, string? Refusal) Proposed(TaskProposed asked) =>
        asked.Assembled is { } assembled ? (assembled, null) : AsShown(asked.Workflow, asked.Named, asked.AddedRights);

    /// <summary>
    /// A proposal's named workflow as the repository has it now, with the rights the proposal added, to be started as read
    /// here. Refused where its steps carry other rights than the proposal showed, or it cannot be read. Neither for a name
    /// that is no workflow of the repository, which <see cref="StartAsync"/> refuses.
    /// </summary>
    /// <param name="shown">The workflow the proposal showed. Null where it showed no right.</param>
    /// <param name="added">The rights the proposal added to the file's own, by step id; null for none.</param>
    public (Workflow? Now, string? Refusal) AsShown(string name, Workflow? shown, IReadOnlyDictionary<string, IReadOnlyList<StepRight>>? added)
    {
        if (!Workflows.Contains(name))
        {
            return (null, null);
        }

        Workflow now;
        try
        {
            now = Templates.Resolve(Templates.Names.Contains(name) ? name : Path.Combine(WorkflowFolder, name));
        }
        catch (Exception e) when (e is SalonSetupException or IOException or UnauthorizedAccessException or System.Text.Json.JsonException or ArgumentException or InvalidOperationException)
        {
            return (null, $"The workflow '{name}' could not be read: {e.Message}");
        }

        var changed = $"The workflow '{name}' changed since it was shown: its steps carry other rights. Turn the proposal down and have it proposed again.";
        if (added is not null)
        {
            // A step that is gone, or whose file has since come to grant an added right itself, is a change the sets compared below cannot show.
            if (added.Any(a => now.FindStep(a.Key) is not { } step || a.Value.Any(right => step.Rights?.Any(held => held.Name == right.Name) == true)))
            {
                return (null, changed);
            }

            now = Rights.Adding(now, added);
        }

        if (!Rights.SameGrants(shown, now))
        {
            return (null, changed);
        }

        if (shown?.Steps.Any(s => s.Assignment is not null) == true)
        {
            var agents = shown.Steps.Where(s => s.RunsOnProvider).Select(s => s.Id);
            if (!agents.SequenceEqual(now.Steps.Where(s => s.RunsOnProvider).Select(s => s.Id)))
            {
                return (null, $"The agents of '{name}' changed. Have the task proposed again.");
            }

            now = now with
            {
                StepModels = shown.StepModels,
                Steps = [.. now.Steps.Select(s => s with { Assignment = shown.FindStep(s.Id)?.Assignment })],
            };
        }

        return (now, null);
    }

    /// <summary>Has the repository's Desk take its turns on whatever has been said to it, in a process of its own.</summary>
    public async Task<CommandOutcome> DeskTurnAsync(string repository) =>
        (await LaunchAsync([Detached, "desk", "turn", repository])).Outcome;

    /// <summary>Has a plan's owner take a turn on whatever has been said to it, in a process of its own.</summary>
    public async Task<CommandOutcome> OwnerTurnAsync(Address plan) =>
        (await LaunchAsync([Detached, "plan", "owner", plan.ToString()])).Outcome;

    /// <summary>Has a Specialist take a turn on everything that waits for it, in a process of its own.</summary>
    public async Task<CommandOutcome> SpecialistTurnAsync(string repository, string name) =>
        (await LaunchAsync([Detached, "specialist", "turn", repository, name])).Outcome;

    /// <summary>Has a Specialist take its turn again after one that failed or was refused, in a process of its own.</summary>
    public async Task<CommandOutcome> SpecialistRetryAsync(string repository, string name) =>
        (await LaunchAsync([Detached, "specialist", "retry", repository, name])).Outcome;

    /// <summary>Brings an escalated task up to date with its plan's branch, or with the branch the repository is on. Done when the command ends well.</summary>
    public async Task<CommandOutcome> UpdateAsync(string taskId) =>
        Validator.IsValidTaskId(taskId)
            ? (await LaunchAsync(["update", taskId], ends: [Program.Ok])).Outcome
            : new CommandOutcome(false, $"'{taskId}' is not a task id.");

    /// <summary>
    /// Why the process this would start refuses the workflow's models, or null. A workflow that cannot be read or bound is
    /// left to that process to refuse.
    /// </summary>
    private string? UnfitModelsOf(Workflow? assembled, string name, SalonConfig config, string provider)
    {
        try
        {
            var workflow = assembled ?? Templates.Resolve(Templates.Names.Contains(name) ? name : Path.Combine(WorkflowFolder, name));
            var bound = ModelSelection.Bind(workflow, config, out var refusal);
            return refusal is null ? UnfitModel.Refusal(ModelSelection.Unfit(config, provider, bound)) : null;
        }
        catch (Exception e) when (e is SalonSetupException or IOException or UnauthorizedAccessException or System.Text.Json.JsonException or ArgumentException or InvalidOperationException)
        {
            return null;
        }
    }

    /// <summary>Records that an escalated task waits for the task at <paramref name="after"/> to be merged. Done when it is recorded; nothing is run.</summary>
    public async Task<CommandOutcome> RetryAfterAsync(string taskId, string after, string note)
    {
        if (!Validator.IsValidTaskId(taskId))
        {
            return new CommandOutcome(false, $"'{taskId}' is not a task id.");
        }

        List<string> arguments = [Detached, "retry", taskId, "--after", after];
        if (!string.IsNullOrWhiteSpace(note))
        {
            arguments.AddRange(["--note", note.Trim()]);
        }

        return (await LaunchAsync(arguments, ends: [Program.Ok])).Outcome;
    }

    /// <summary>Follows a task's wait for the task at <paramref name="after"/>. Done once the task is driven on, or its wait ended.</summary>
    public async Task<CommandOutcome> FollowWaitAsync(string taskId, string after) =>
        Validator.IsValidTaskId(taskId)
            ? (await LaunchAsync([Detached, "retry", taskId, "--waited", after], ends: [Program.Ok])).Outcome
            : new CommandOutcome(false, $"'{taskId}' is not a task id.");

    /// <summary>
    /// Ends a task as <c>salon decline</c> does, and waits for that to be over: <c>decline</c> exits with the
    /// outcome the task ended with. False when it was not ended, or not within the time a command is given.
    /// </summary>
    public async Task<bool> EndAsync(string taskId, string reason) =>
        Validator.IsValidTaskId(taskId)
        && (await LaunchAsync(["decline", taskId, "--reason", reason, Program.Yes], ends: [Program.Ok, Program.Escalated, Program.BudgetExceeded, Program.ProviderLimit])).Outcome.Done;

    /// <param name="dispatchedBy">Who dispatched the task: empty for the human themselves.</param>
    /// <param name="assembled">A workflow assembled for this task, run in place of the one <paramref name="workflow"/> names.</param>
    /// <param name="steps">The steps of an approved plan the task is for, each as <c>SAL-PL-1b</c>.</param>
    /// <param name="mend">The plan whose branch, in conflict with the repository's, the task mends.</param>
    /// <param name="builds">The steps of a plan that is not approved which the task builds.</param>
    /// <param name="rewrites">The plans, not approved, that the task rewrites in place, separated by commas, the first the lead.</param>
    /// <param name="reshapes">The plans the task splits or rewrites, which the board is told of.</param>
    /// <param name="proposal">The proposal the task is started for, which its log records.</param>
    /// <param name="started">Called with the started process's id and start time as soon as it exists, before its output is read.</param>
    public async Task<CommandOutcome> StartAsync(string description, string workflow, long? budget, string dispatchedBy = "", Workflow? assembled = null, IReadOnlyList<string>? steps = null, string? mend = null, IReadOnlyList<string>? builds = null, string? rewrites = null, string? specialist = null, string? taskId = null, string? newAddress = null, IReadOnlyList<string>? reshapes = null, string? proposal = null, Action<int, DateTimeOffset?>? started = null)
    {
        if (string.IsNullOrWhiteSpace(description))
        {
            return new CommandOutcome(false, "Say what the task is to do.");
        }

        if (assembled is null && !Workflows.Contains(workflow))
        {
            return new CommandOutcome(false, $"'{workflow}' is not a workflow of this repository.");
        }

        if (budget < 0)
        {
            return new CommandOutcome(false, "A budget is a whole number of weighted tokens, zero or more.");
        }

        SalonConfig config;
        try
        {
            config = ConfigLoader.Load(repositoryRoot);
        }
        catch (SalonSetupException e)
        {
            return new CommandOutcome(false, e.Message);
        }

        if (config.Provider is not { } provider)
        {
            return new CommandOutcome(false, config.NoProviderRefusal());
        }

        if (assembled is not null && assembled.Steps.Any(s => s.Assignment is not null))
        {
            assembled = ModelSelection.Bind(assembled, config, out var refusal);
            if (refusal is not null)
            {
                return new CommandOutcome(false, refusal);
            }
        }

        if (UnfitModelsOf(assembled, workflow, config, provider) is { } unfit)
        {
            return new CommandOutcome(false, unfit);
        }

        // The description goes in a file, so that no command line carries its text; an assembled workflow beside it.
        ClearOldDescriptions();
        var folder = Directory.CreateTempSubdirectory(DescriptionFolderPrefix).FullName;
        var settled = false;
        try
        {
            var descriptionFile = Path.Combine(folder, "description.txt");
            File.WriteAllText(descriptionFile, description);
            var workflowFile = Path.Combine(folder, "workflow.json");
            if (assembled is not null)
            {
                File.WriteAllText(workflowFile, SalonJson.Serialize(assembled));
            }

            List<string> arguments =
            [
                Detached, "task", assembled is not null ? workflowFile : Templates.Names.Contains(workflow) ? workflow : Path.Combine(WorkflowFolder, workflow),
                config.Providers.Count > 0 ? "--default-provider" : "--provider", provider, "--description-file", descriptionFile,
            ];
            if (budget is { } tokens)
            {
                arguments.AddRange(["--budget", tokens.ToString(System.Globalization.CultureInfo.InvariantCulture)]);
            }

            if (dispatchedBy.Length > 0)
            {
                arguments.AddRange(["--dispatched-by", dispatchedBy]);
            }

            if (specialist is not null)
            {
                arguments.AddRange(["--specialist", specialist]);
            }

            if (proposal is not null)
            {
                arguments.AddRange(["--proposal", proposal]);
            }

            if (taskId is not null)
            {
                arguments.AddRange(["--task-id", taskId]);
            }

            if (newAddress is not null)
            {
                arguments.AddRange(["--new-address", newAddress]);
            }

            if (steps is { Count: > 0 })
            {
                arguments.AddRange(["--steps", string.Join(',', steps)]);
            }

            if (mend is not null)
            {
                arguments.AddRange(["--mend", mend]);
            }

            if (builds is { Count: > 0 })
            {
                arguments.AddRange(["--builds", string.Join(',', builds)]);
            }

            if (rewrites is not null)
            {
                arguments.AddRange(["--rewrites", rewrites]);
            }

            if (reshapes is { Count: > 0 })
            {
                arguments.AddRange(["--reshapes", string.Join(',', reshapes)]);
            }

            foreach (var (name, value) in config.ProviderOptions)
            {
                arguments.AddRange([$"--{name}", value]);
            }

            (var outcome, settled) = await LaunchAsync(arguments, started: started);
            return outcome;
        }
        finally
        {
            // A process that has not answered may not have read the description yet; a later start clears the folder.
            if (settled)
            {
                Directory.Delete(folder, recursive: true);
            }
        }
    }

    /// <summary>How a Specialist's dispatch starts and resumes its tasks: as any task is, in a process of its own.</summary>
    public SpecialistLaunching Specialists => new(
        async (start, _) =>
        {
            var outcome = await StartAsync(
                start.Description, start.Workflow, budget: null, dispatchedBy: $"Specialist {start.Specialist}",
                specialist: start.Specialist, taskId: start.TaskId, newAddress: start.NewConcept ? Addresses.Concept : null);
            return (outcome.Done, outcome.Message);
        },
        async (taskId, _) =>
        {
            var outcome = await ResumeKeepingPauseAsync(taskId);
            return (outcome.Done, outcome.Message);
        },
        async (taskId, note, _) =>
        {
            var outcome = await InterveneAsync(taskId, Intervention.Retry, note, 0);
            return (outcome.Done, outcome.Message);
        });

    /// <summary>Task folders left by a starter that was killed, or that gave up waiting.</summary>
    private static void ClearOldDescriptions()
    {
        foreach (var folder in Directory.GetDirectories(Path.GetTempPath(), DescriptionFolderPrefix + "*"))
        {
            try
            {
                if (Directory.GetCreationTimeUtc(folder) < DateTime.UtcNow.AddHours(-1))
                {
                    Directory.Delete(folder, recursive: true);
                }
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException)
            {
                // In use, or another user's; the next start tries again.
            }
        }
    }

    public async Task<CommandOutcome> DecideAsync(string taskId, bool approve, string reason, long? gate = null)
    {
        if (!Validator.IsValidTaskId(taskId))
        {
            return new CommandOutcome(false, $"'{taskId}' is not a task id.");
        }

        List<string> arguments = [Detached, "decide", taskId, approve ? "approve" : "decline"];
        if (!string.IsNullOrWhiteSpace(reason))
        {
            arguments.AddRange(["--reason", reason.Trim()]);
        }

        NameGate(arguments, gate);
        return (await LaunchAsync(arguments)).Outcome;
    }

    /// <summary>Says which gate a decision was made on, so that the command refuses it where another one waits.</summary>
    private static void NameGate(List<string> arguments, long? gate)
    {
        if (gate is { } record)
        {
            arguments.AddRange([Program.SubjectOption, record.ToString(System.Globalization.CultureInfo.InvariantCulture)]);
        }
    }

    /// <summary>
    /// A reply to a task's question, an option of it taken, or its withdrawal. Done once it is recorded, or kept for
    /// the process that holds the task, and where it leaves a task nobody holds waiting on no answer, once that is
    /// driven on.
    /// </summary>
    public async Task<CommandOutcome> AnswerAsync(string taskId, long question, string text, string? option, bool withdraw)
    {
        if (!Validator.IsValidTaskId(taskId))
        {
            return new CommandOutcome(false, $"'{taskId}' is not a task id.");
        }

        text = text.Trim();
        List<string> arguments = [Detached, "answer", taskId, question.ToString(System.Globalization.CultureInfo.InvariantCulture)];
        if (withdraw)
        {
            arguments.Add("--withdraw");
        }
        else if (option is not null)
        {
            arguments.AddRange(text.Length > 0 ? ["--option", option, text] : ["--option", option]);
        }
        else if (text.StartsWith("--", StringComparison.Ordinal))
        {
            return new CommandOutcome(false, "A reply may not begin with --.");
        }
        else
        {
            arguments.Add(text);
        }

        // A reply to a task that stands escalated, or stopped for budget or at the provider's limit, is recorded, and the command ends saying so.
        return (await LaunchAsync(arguments, ends: [Program.Ok, Program.Escalated, Program.BudgetExceeded, Program.ProviderLimit])).Outcome;
    }

    /// <summary>
    /// Resumes a task for one that is not a person resuming that task: a pause on the task itself stays, and the
    /// resume is refused.
    /// </summary>
    public async Task<CommandOutcome> ResumeKeepingPauseAsync(string taskId) => Validator.IsValidTaskId(taskId)
        ? (await LaunchAsync([Detached, "resume", taskId, Program.KeepPause])).Outcome
        : new CommandOutcome(false, $"'{taskId}' is not a task id.");

    /// <summary>Sends the landing of a plan that waits back with the words of a draft, which the landing's subject is checked against.</summary>
    public async Task<CommandOutcome> SendBackLandingAsync(Address plan, string note, DraftActs.Send draft, Action<int, DateTimeOffset?>? started = null)
    {
        List<string> arguments = [Detached, "plan", "decide", plan.ToString(), "revise", "--reason", note.Trim(), Program.SubjectOption, draft.Subject, Program.DraftOption, draft.Id];
        if (draft.Edited)
        {
            arguments.Add(Program.EditedOption);
        }

        return (await LaunchAsync(arguments, started: started)).Outcome;
    }

    /// <summary>One of the human's moves on a task that waits, or resuming one that stalled.</summary>
    public async Task<CommandOutcome> InterveneAsync(string taskId, Intervention what, string note, long tokens, DraftActs.Send? draft = null, Action<int, DateTimeOffset?>? started = null, long? gate = null, bool stoppedOnly = false)
    {
        if (!Validator.IsValidTaskId(taskId))
        {
            return new CommandOutcome(false, $"'{taskId}' is not a task id.");
        }

        note = note.Trim();
        if (draft is not null && (what is not (Intervention.SendBack or Intervention.Retry) || note.Length == 0))
        {
            return new CommandOutcome(false, "A draft is sent back or retried with its words.");
        }

        List<string> arguments = what switch
        {
            Intervention.Resume => [Detached, "resume", taskId],
            Intervention.Merge => [Detached, "merge", taskId],
            Intervention.SendBack => [Detached, "decide", taskId, "revise", "--reason", note],
            Intervention.RaiseBudget => [Detached, "budget", taskId, tokens.ToString(System.Globalization.CultureInfo.InvariantCulture)],
            Intervention.GiveUp when note.Length > 0 => [Detached, "decline", taskId, "--reason", note, Program.Yes],
            Intervention.GiveUp => [Detached, "decline", taskId, Program.Yes],
            _ when note.Length > 0 => [Detached, "retry", taskId, "--note", note],
            _ => [Detached, "retry", taskId],
        };
        if (draft is not null)
        {
            arguments.AddRange([Program.SubjectOption, draft.Subject, Program.DraftOption, draft.Id]);
            if (draft.Edited)
            {
                arguments.Add(Program.EditedOption);
            }
        }

        else if (what == Intervention.SendBack)
        {
            NameGate(arguments, gate);
        }

        if (what == Intervention.RaiseBudget && stoppedOnly)
        {
            arguments.Add(StoppedOnly);
        }

        // A merge that drives nothing is done where it merged, and where it was held again, which the task's log says.
        // A raise that drives nothing is done: it was added, or kept for the process that holds the task.
        IReadOnlyList<int>? ends = what switch
        {
            Intervention.Merge => [Program.Ok, Program.SetupFailed],
            Intervention.RaiseBudget => [Program.Ok],
            _ => null,
        };
        return (await LaunchAsync(arguments, ends: ends, started: started)).Outcome;
    }

    /// <summary>
    /// Runs a command given in a terminal in a process of its own, in <paramref name="folder"/>, which goes on when this one
    /// and its shell end. What it says is passed on until it says it is driving a task, or until it ends, however long that
    /// takes. TaskId is the task it drives; null where it drove none, and ExitCode is then the one it ended with.
    /// </summary>
    public static async Task<(string? TaskId, int ExitCode)> DetachAsync(string fileName, IReadOnlyList<string> leading, string folder, IReadOnlyList<string> arguments, TextWriter output, TextWriter error)
    {
        Process process;
        try
        {
            process = Begin(fileName, [.. leading, Detached, .. arguments], folder);
        }
        catch (System.ComponentModel.Win32Exception e)
        {
            error.WriteLine(NotStarted(fileName, e));
            return (null, Program.SetupFailed);
        }

        using (process)
        {
            var errors = PassOnAsync(process.StandardError, error);
            var said = false;
            while (await process.StandardOutput.ReadLineAsync() is { } line)
            {
                if (line.StartsWith(DrivingPrefix, StringComparison.Ordinal))
                {
                    // The error pipe stays open as long as the task is driven; what was written to it before this line is read in this time.
                    await Task.WhenAny(errors, Task.Delay(Drain));
                    return (line[DrivingPrefix.Length..].Trim(), Program.Ok);
                }

                said = true;
                output.WriteLine(line);
            }

            await process.WaitForExitAsync();
            if (!await errors && !said && process.ExitCode != Program.Ok)
            {
                error.WriteLine(SaidNothing(process.ExitCode));
            }

            return (null, process.ExitCode);
        }
    }

    /// <summary>True when there was a line to pass on.</summary>
    private static async Task<bool> PassOnAsync(StreamReader from, TextWriter to)
    {
        var any = false;
        while (await from.ReadLineAsync() is { } line)
        {
            any = true;
            to.WriteLine(line);
        }

        return any;
    }

    /// <exception cref="System.ComponentModel.Win32Exception">The program could not be started.</exception>
    private static Process Begin(string fileName, IEnumerable<string> arguments, string folder)
    {
        // The process gets pipes of its own, and on Windows no console of this one: either would tie the two together.
        var info = new ProcessStartInfo(fileName)
        {
            WorkingDirectory = folder,
            RedirectStandardInput = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            // What salon writes, whatever this process's console reads.
            StandardOutputEncoding = Encoding.UTF8,
            StandardErrorEncoding = Encoding.UTF8,
            UseShellExecute = false,
            CreateNoWindow = true,
        };
        foreach (var argument in arguments)
        {
            info.ArgumentList.Add(argument);
        }

        ChildProcesses.KeepStandardHandles();
        var process = ChildProcesses.StartLasting(() => Process.Start(info)!);
        process.StandardInput.Close();
        return process;
    }

    private static string NotStarted(string fileName, Exception e) => $"salon could not be started from {fileName}: {e.Message}";

    private static string SaidNothing(int exitCode) => $"salon ended with exit code {exitCode} and said nothing.";

    /// <summary>
    /// Starts the command and waits until it says it is driving a task, or ends, whichever is first. Settled is
    /// false when neither happened in time and the process may still be starting.
    /// </summary>
    /// <param name="ends">For a command that drives nothing: the exit codes it is done with.</param>
    /// <param name="started">Called with the process's id and start time right after it begins.</param>
    private async Task<(CommandOutcome Outcome, bool Settled)> LaunchAsync(IEnumerable<string> arguments, IReadOnlyList<int>? ends = null, Action<int, DateTimeOffset?>? started = null)
    {
        Process process;
        try
        {
            process = Begin(fileName, leading.Concat(arguments), repositoryRoot);
        }
        catch (System.ComponentModel.Win32Exception e)
        {
            return (new CommandOutcome(false, NotStarted(fileName, e)), true);
        }

        using (process)
        {
            started?.Invoke(process.Id, ProcessIdentity.StartOf(process));
            var error = process.StandardError.ReadToEndAsync();
            using var limit = new CancellationTokenSource(Patience);
            try
            {
                while (await process.StandardOutput.ReadLineAsync(limit.Token) is { } line)
                {
                    if (line.StartsWith(DrivingPrefix, StringComparison.Ordinal))
                    {
                        var taskId = line[DrivingPrefix.Length..].Trim();
                        return (new CommandOutcome(true, $"Task {taskId} is being driven.", taskId), true);
                    }
                }

                await process.WaitForExitAsync(limit.Token);
                var said = (await error).Trim();
                // A command that failed says why on its error output; one that only ended otherwise than well does not.
                if (ends?.Contains(process.ExitCode) == true && (process.ExitCode != Program.SetupFailed || said.Length == 0))
                {
                    return (new CommandOutcome(true, ""), true);
                }

                return (new CommandOutcome(false, said.Length > 0 ? said : SaidNothing(process.ExitCode)), true);
            }
            catch (OperationCanceledException)
            {
                return (new CommandOutcome(false, "salon was started and has not said in a minute that it is driving the task. It may still be starting; look for the task in the list."), false);
            }
        }
    }
}
