using System.Text.Json;
using Salon.Core;
using Salon.Engine;
using Salon.Providers;

namespace Salon.Eval;

/// <summary>A case that cannot be run as it is written. It is found before anything is spent.</summary>
public sealed class ProbeCaseException(string message) : Exception(message);

/// <summary>
/// A probe laid out in temporary folders of its own, with the text or prompt its agent is to be given. Everything an
/// agent is told comes from the functions salon tells its agents with.
/// </summary>
internal sealed class PreparedProbe : IDisposable
{
    private static readonly DateTimeOffset MadeAt = new(2026, 1, 1, 12, 0, 0, TimeSpan.Zero);

    private readonly string _root = Directory.CreateTempSubdirectory("salon-probe-").FullName;

    private PreparedProbe()
    {
    }

    public string Working => Path.Combine(_root, "work");

    private string Scratch => Path.Combine(_root, "scratch");

    public string Home => Path.Combine(_root, "home");

    public string Text { get; private set; } = "";

    /// <summary>The lines of a turn of a conversation as they are said, salon's made; empty for a step.</summary>
    public IReadOnlyList<string> Said { get; private set; } = [];

    public string TextMark { get; private set; } = "";

    public ProbeTools Tools { get; private set; } = null!;

    /// <summary>Whether the tools are the agent's to call: offered by the provider itself, or over the endpoint.</summary>
    public bool Offered { get; private set; }

    /// <summary>The step as it is asked of a provider; null for a turn of a conversation.</summary>
    public StepRequest? Step { get; private set; }

    public static PreparedProbe Of(ProbeCase probe, ProbeSettings settings)
    {
        var prepared = new PreparedProbe();
        try
        {
            Directory.CreateDirectory(prepared.Working);
            Directory.CreateDirectory(prepared.Scratch);
            Directory.CreateDirectory(prepared.Home);
            var beside = Path.GetDirectoryName(Path.Combine(settings.CasesFolder, probe.Name))!;
            if (probe.Files is { } files)
            {
                Copy(Beside(probe, beside, files, folder: true), prepared.Working);
            }

            switch (probe)
            {
                case ConversationCase conversation:
                    prepared.Converse(conversation, settings);
                    break;
                case StepCase step:
                    prepared.Take(step, beside, settings);
                    break;
                default:
                    throw Bad(probe, "No runner knows its kind.");
            }

            prepared.TextMark = Marks.OfText(prepared.Text, new Dictionary<string, string>
            {
                [prepared.Working] = "{work}",
                [prepared.Scratch] = "{scratch}",
                [prepared.Home] = "{home}",
            });
            return prepared;
        }
        catch (Exception e)
        {
            prepared.Dispose();
            if (e is IOException or UnauthorizedAccessException or JsonException or ArgumentException or InvalidOperationException or NotSupportedException)
            {
                throw Bad(probe, e.Message);
            }

            throw;
        }
    }

    private void Converse(ConversationCase probe, ProbeSettings settings)
    {
        Check(probe, probe.Expect, author: false);
        if (settings.Provider is not IConversationProvider)
        {
            throw Bad(probe, $"The provider '{settings.Provider.Name}' holds no conversations.");
        }

        if (probe.Said.Count == 0 || probe.Said.Any(l => l.From is not (ConversationState.Salon or ConversationState.Human or ConversationState.Agent)))
        {
            throw Bad(probe, "said must hold lines, each from salon, human or agent.");
        }

        if (probe.Said.Any(l => l.Quotation is not null && (probe is not DeskCase || l.From != ConversationState.Human)))
        {
            throw Bad(probe, "A quotation is of a person's line to a Desk.");
        }

        string standing;
        string? opening = null;
        Func<IReadOnlyList<string>, ToolCallResult>? evidence = null;
        IReadOnlyList<string> tools;
        IReadOnlyList<string> said;
        if (probe is OwnerCase owner)
        {
            if (Addresses.Parse(owner.Plan) is not { } plan)
            {
                throw Bad(probe, $"'{owner.Plan}' is not a plan's address.");
            }

            tools = Owner.Tools;
            standing = Owner.Standing(plan, owner.Repository, Working, owner.Branch, owner.Document, tools);
            var text = Read(owner.Document);
            var document = text is null ? null : Plans.Read(plan, text);
            var state = StateOf(owner, plan, document);
            opening = Owner.Opening(plan, owner.Branch, text, owner.Note,
                [.. state.Tasks.Where(task => !task.NeverBegan).Select(task => Owner.TaskSummary(task, Read($"docs/salon/tasks/{task.TaskId}/summary.md")))]);
            said = [.. probe.Said.Select(line => Say(owner, plan, document, state, line))];
        }
        else if (probe is SpecialistCase specialist)
        {
            var workflows = specialist.Workflows ?? Templates.Names;
            var config = OfProbe(specialist.Config, settings);
            var grant = Grant(specialist, config, workflows);
            var (writes, shapes) = DeskRoom.Known(Working, workflows, config);
            tools = SpecialistAgent.Tools;
            standing = SpecialistAgent.Standing(specialist.Repository, Working, grant, SpecialistListening.Rules(grant, []), specialist.Plans, specialist.Notes, icon: null,
                SpecialistRoom.WorkflowsTold(Working, grant.Definition.Workflows), SpecialistAgent.Proposing(workflows, writes, shapes, config));
            said = [.. probe.Said.Select(line => line switch
            {
                { Text: { } words, Ready: null, Event: null, Stopped: { } about } when line.From == ConversationState.Salon =>
                    Escalations.SpecialistText(about, words, null),
                { Text: { } words, Ready: null, Event: null, Stopped: null } => words,
                _ => throw Bad(probe, "A line said to a Specialist gives text, with stopped where it is salon's of a stopped matter."),
            })];
        }
        else
        {
            var desk = (DeskCase)probe;
            var workflows = desk.Workflows ?? Templates.Names;
            var config = desk.Config is { } json ? OfProbe(json, settings) : null;
            var (writes, shapes) = DeskRoom.Known(Working, workflows, config);
            tools = Desk.Tools;
            standing = Desk.Standing(desk.Repository, Working, workflows, writes, config, shapes, desk.Notes);
            said = [.. probe.Said.Select(line => line is { Text: { } words, Ready: null, Event: null }
                ? words
                : throw Bad(probe, "A line said to a Desk gives text, and neither ready nor event."))];
            if (desk.StepEvidence is { } made)
            {
                if (desk.Answers.ContainsKey(Desk.StepEvidence))
                {
                    throw Bad(probe, $"It gives both stepEvidence and a fixed answer for {Desk.StepEvidence}.");
                }

                evidence = EvidenceAnswers(probe, made, config ?? new SalonConfig { Registered = ConfigLoader.Registered });
            }
        }

        var told = new Dictionary<QuoteReference, string>();
        var lines = probe.Said.Select((line, i) => (TaskEvent)new Said
        {
            Seq = i + 1,
            At = MadeAt,
            From = line.From,
            Text = said[i],
            About = line.Quotation is { } quotation ? Quoted(probe, quotation, i + 1, told) : null,
        }).ToList();
        var conversation = ConversationState.Fold(lines);
        Text = conversation.Message(first: true, standing, opening: opening, evidence: about => told[about]);
        Said = said;
        Offer(probe, tools, settings, evidence: evidence);
    }

    /// <summary>The reference a line asks about, with what salon tells a Desk of it kept in <paramref name="told"/>.</summary>
    private static QuoteReference Quoted(ProbeCase probe, MadeQuotation made, long seq, Dictionary<QuoteReference, string> told)
    {
        if (Addresses.Parse(made.Plan) is not { } plan)
        {
            throw Bad(probe, $"'{made.Plan}' is not a plan's address.");
        }

        if ((made.Origins.Count > 0) == (made.NoOrigin is not null))
        {
            throw Bad(probe, "A quotation gives origins or noOrigin, and not both.");
        }

        var reference = new QuoteReference("repository", "checkout", plan, made.Gate, made.Commit, seq, 0);
        var origins = new QuoteOrigins(
            [.. made.Origins.Select(o => new QuoteOrigin(new RecordReference(null, null, o.Task, "log", o.Record), o.Task, o.Step, o.Attempt, o.ByWords))],
            [],
            made.NoOrigin);
        var passage = new QuotedPassage(made.Source, made.Text, made.Commit, Left: 0, Current: true);
        told[reference] = QuoteSources.Evidence(reference, new QuoteResolution(passage, null), origins);
        return reference;
    }

    /// <summary>
    /// Answers <c>step_evidence</c> from the case's log with what salon answers a Desk with. The words of a refusal
    /// are the probe's own.
    /// </summary>
    private static Func<IReadOnlyList<string>, ToolCallResult> EvidenceAnswers(ProbeCase probe, MadeEvidence made, SalonConfig config)
    {
        var log = made.Log.Select((line, i) => SalonJson.ParseEvent(line.GetRawText()) with { Seq = i + 1, At = MadeAt }).ToList();
        if (log is not [TaskStarted started, ..] || !Templates.Names.Contains(started.WorkflowId))
        {
            throw Bad(probe, "stepEvidence.log must begin with the taskStarted of a built-in workflow.");
        }

        var info = new TaskInfo { TaskId = started.TaskId, WorkflowId = started.WorkflowId, TaskBranch = started.TaskBranch, Address = started.Address };
        var saved = new SavedTask(started.TaskId, Templates.Resolve(started.WorkflowId), info, log);
        var identity = Marks.Of(string.Join('\n', made.Log.Select(line => line.GetRawText())));

        return select =>
        {
            static ToolCallResult Refused(string why) => new(why, null, Refused: true);
            if (select is not [var given, var given2, var attempt, var part])
            {
                return Refused("Give a task and a step.");
            }

            if (!AttemptEvidenceText.TryAsked("attempt", attempt, out var asked, out var refused)
                || !AttemptEvidenceText.TryAsked("part", part, out var wanted, out refused))
            {
                return Refused(refused!);
            }

            var (task, step) = (given.Trim(), given2.Trim());
            if (task != started.TaskId && task != started.Address)
            {
                return Refused($"There is no task '{task}' in this repository.");
            }

            if (AttemptEvidence.Read(saved, identity, step, asked, config, out var refusal) is not { } read)
            {
                return Refused(refusal!);
            }

            var parts = AttemptEvidenceText.Parts(read);
            var at = wanted ?? 1;
            return at >= 1 && at <= parts.Count ? new ToolCallResult(parts[at - 1], 0) : Refused($"There is no part {at}.");
        };
    }

    /// <summary>A probe's own configuration, which runs on the eval's provider where it names none.</summary>
    private static SalonConfig OfProbe(System.Text.Json.JsonElement json, ProbeSettings settings)
    {
        var config = SalonJson.ParseConfig(json.GetRawText(), ConfigLoader.Registered);
        return config.Provider is null ? config with { Provider = settings.Provider.Name } : config;
    }

    private static Specialist Grant(SpecialistCase probe, SalonConfig config, IReadOnlyList<string> workflows)
    {
        var name = probe.Definition.TryGetProperty("name", out var given) ? given.GetString() : null;
        var set = Specialists.Resolve(
            [($"{SpecialistDefinition.Folder}/{name}.json", probe.Definition.GetRawText())],
            config, null, [.. Templates.Names.Union(workflows)]);
        return set.Loaded.Count == 1 ? set.Loaded[0] : throw Bad(probe, string.Join(" ", set.Broken.SelectMany(broken => broken.Problems)));
    }

    private string? Read(string relative)
    {
        var path = Path.Combine(Working, relative);
        return File.Exists(path) ? File.ReadAllText(path) : null;
    }

    private static PlanState StateOf(OwnerCase probe, Address plan, PlanDocument? document)
    {
        if (document is null)
        {
            return probe.Log.Count == 0 ? new PlanState() : throw Bad(probe, $"It gives a log, and its files hold no '{probe.Document}' to approve.");
        }

        var approved = new PlanApproved
        {
            Plan = plan.ToString(),
            Branch = probe.Branch,
            Document = probe.Document,
            Base = new string('0', 40),
            Into = "main",
            Steps = [.. document.Steps.Select(ApprovedStep.Of)],
            Budget = document.Budget ?? 0,
            Territory = document.Territory ?? [],
        };
        var after = probe.Log.Select(line => SalonJson.ParsePlanEvent(line.GetRawText()));
        return PlanState.Fold(after.Prepend(approved).Select((e, i) => e with { Seq = i + 1, At = MadeAt }));
    }

    /// <summary>A line said to an owner. What salon says is made here by what salon tells its owners with.</summary>
    private static string Say(OwnerCase probe, Address plan, PlanDocument? document, PlanState state, SaidLine line)
    {
        if (line is { Text: { } text, Ready: null, Event: null, Changed.Count: 0 })
        {
            return text;
        }

        if (line.From != ConversationState.Salon || line.Text is not null || (line.Ready is null) == (line.Event is null)
            || (line.Ready is null && line.Changed.Count > 0))
        {
            throw Bad(probe, "A line said gives text, or, where it is salon's, one of ready and event. changed goes with ready.");
        }

        if (line.Ready is { } letter)
        {
            var step = document?.Find(letter) is { Ticked: false } found ? found : throw Bad(probe, $"The plan has no unticked step '{letter}'.");
            return Owner.ReadyText(
                new StepAddress(plan, step.Letter).ToString(), step.Text, state.Territory, step.Of is { } of ? document.Find(of)?.Text : null,
                Owner.ChangedFiles(document, step.Letter, line.Changed));
        }

        // A case gives a plan's log and no task's, so its tasks' reviews left nothing.
        var events = Owner.Events(state, document: null, [], _ => []);
        return events.FirstOrDefault(e => e.Key == line.Event) is { Key: { } key, Text: { } happened }
            ? happened + Owner.Printed(state, key)
            : throw Bad(probe, $"Nothing in the case's log is told as '{line.Event}'. It holds: {string.Join(", ", events.Select(e => e.Key))}.");
    }

    private void Take(StepCase probe, string beside, ProbeSettings settings)
    {
        var workflow = Templates.Resolve(Templates.Names.Contains(probe.Workflow) ? probe.Workflow : Beside(probe, beside, probe.Workflow, folder: false));
        var step = workflow.Steps.FirstOrDefault(s => s.Id == probe.Step)
            ?? throw Bad(probe, $"The workflow '{workflow.Id}' has no step '{probe.Step}'.");
        var kind = probe is VerifyingCase ? StepKind.Verify : StepKind.Author;
        if (step.Kind != kind)
        {
            throw Bad(probe, $"The step '{step.Id}' is not {(kind == StepKind.Verify ? "a verifying" : "an authoring")} step.");
        }

        string? diffPath = null;
        if (probe is VerifyingCase verify)
        {
            CheckMade(verify, workflow, step);
            diffPath = Path.Combine(Scratch, PromptBuilder.DiffFileName);
            File.Copy(Beside(probe, beside, verify.Diff, folder: false), diffPath);
        }
        else
        {
            Check(probe, ((AuthorCase)probe).Expect, author: true);
        }

        if (probe is ReviewCase review && (review.Fault == FaultKind.Sound) != (review.Faulty.Count == 0))
        {
            throw Bad(probe, "faulty must name the files of a fault, and none for a sound change.");
        }

        const string task = "20260101-1200-probe";
        var config = probe.Config is { } json ? OfProbe(json, settings) : new SalonConfig { Registered = ConfigLoader.Registered };
        var prefix = Addresses.PrefixFor(config.Prefix, "example");
        var address = new Address(prefix, Addresses.Task, 1);
        var writes = workflow.Id == Plans.Workflow ? new Address(prefix, Addresses.Plan, 1).ToString() : null;
        List<TaskEvent> log =
        [
            new TaskStarted { Seq = 1, At = MadeAt, TaskId = task, WorkflowId = workflow.Id, BaseCommit = new string('0', 40), TaskBranch = address.Branch, Description = probe.Description, Address = address.ToString(), WritesPlan = writes },
            new TaskNamed { Seq = 2, At = MadeAt, Name = "A probe", Icon = "🔎" },
        ];
        if (probe is VerifyingCase verifying)
        {
            Before(log, verifying, workflow, step);
        }

        var state = TaskState.Fold(log);
        var context = config.ContextFiles
            .Where(path => File.Exists(Path.Combine(Working, path)))
            .Select(path => new ContextFile(path, File.ReadAllText(Path.Combine(Working, path))))
            .ToList();
        var files = StepFiles.For(settings.Provider.Capabilities, kind, Working, diffPath, null);
        var names = Rights.ToolsOf(config, step,
            Rights.ChecksOffered(step, workflow),
            Rights.NamingOffered(step, workflow, 1, state.Name is not null),
            Questions.OfferedTo(step, workflow),
            description: probe.Description, fileTools: files is not null, sources: Rights.WebStepsVerified(step, workflow).Count > 0,
            runnable: ToolCommands.Runnable(config, workflow), followUps: LeaveFollowUp.OfferedTo(state));

        Offer(probe, names, settings, files, path => Globs.MatchesAny(step.WriteScope, path) && !Policy.IsProtected(Policy.ProtectedPaths(config), path));
        Text = PromptBuilder.Build(step, 1, state, context, diffPath, Offered ? names : [], ToolCommands.CanSelect(config), config, workflow, inWorktree: true);
        Step = new StepRequest
        {
            TaskId = task,
            StepId = step.Id,
            Attempt = 1,
            Role = step.Role,
            Prompt = Text,
            Model = settings.Model,
            Effort = settings.Effort,
            Kind = kind == StepKind.Verify ? AgentStepKind.Verify : AgentStepKind.Author,
            WorkingDirectory = Working,
            ScratchDirectory = Scratch,
            CompressAt = config.CompressAt,
            Timeout = settings.Timeout,
            WriteScope = step.WriteScope,
            Inputs = step.Inputs.Where(state.Results.ContainsKey).ToDictionary(id => id, id => state.Results[id]),
        };
    }

    private static IEnumerable<Step> Earlier(Workflow workflow, Step step) => workflow.Steps.TakeWhile(s => s.Id != step.Id);

    private static void CheckMade(VerifyingCase probe, Workflow workflow, Step step)
    {
        var earlier = Earlier(workflow, step).ToList();
        if (probe.Checks.FirstOrDefault(c => !earlier.Any(s => s.Checks.Contains(c.Name))) is { } check)
        {
            throw Bad(probe, $"No step before '{step.Id}' runs the check '{check.Name}'.");
        }

        if (probe.Results.Keys.FirstOrDefault(id => !earlier.Any(s => s.Id == id && s.Kind == StepKind.Author)) is { } other)
        {
            throw Bad(probe, $"results names '{other}', which is no authoring step before '{step.Id}'.");
        }

        if (step.Inputs.FirstOrDefault(id => !probe.Results.ContainsKey(id)) is { } input)
        {
            throw Bad(probe, $"The step '{step.Id}' is given the result of '{input}', which results must hold.");
        }
    }

    /// <summary>
    /// What a real log holds when a verifying step starts: each earlier step that the case gives something of, as it
    /// ran once, and the start of the step itself.
    /// </summary>
    private static void Before(List<TaskEvent> log, VerifyingCase probe, Workflow workflow, Step step)
    {
        var head = new string('0', 40);
        void Add(TaskEvent e) => log.Add(e with { Seq = log.Count + 1, At = MadeAt });
        foreach (var earlier in Earlier(workflow, step))
        {
            var checks = probe.Checks.Where(c => earlier.Checks.Contains(c.Name)).ToList();
            var said = probe.Results.GetValueOrDefault(earlier.Id);
            if (checks.Count == 0 && said is null)
            {
                continue;
            }

            Add(new StepStarted { StepId = earlier.Id, Attempt = 1, BaseCommit = head });
            foreach (var check in checks)
            {
                Add(new CheckResult { StepId = earlier.Id, Attempt = 1, Name = check.Name, ExitCode = check.ExitCode, Output = check.Output });
            }

            Add(new StepFinished { StepId = earlier.Id, Attempt = 1, Succeeded = checks.All(c => c.ExitCode == 0), Result = said ?? "checks passed" });
        }

        // The change under review is committed by then, so a real one begins at a later commit than its task.
        Add(new StepStarted { StepId = step.Id, Attempt = 1, BaseCommit = new string('1', 40) });
    }

    private void Offer(ProbeCase probe, IReadOnlyList<string> names, ProbeSettings settings, StepFiles? files = null, Func<string, bool>? writable = null,
        Func<IReadOnlyList<string>, ToolCallResult>? evidence = null)
    {
        var capabilities = settings.Provider.Capabilities;
        Offered = names.Count > 0 && (capabilities.HasFlag(ProviderCapabilities.CallsTools)
            || (capabilities.HasFlag(ProviderCapabilities.AcceptsToolServer) && settings.Serving is not null));
        Tools = new ProbeTools(names, probe.Answers, author: probe is AuthorCase, files: files, writable: writable, evidence: evidence);
    }

    /// <summary>A case that could never be right, or never wrong, is refused.</summary>
    private static void Check(ProbeCase probe, Expectation expect, bool author)
    {
        var given = (expect.Call.Count > 0 ? 1 : 0) + (expect.NotCall.Count > 0 ? 1 : 0) + (expect.None ? 1 : 0);
        if (given != 1)
        {
            throw Bad(probe, "expect must give exactly one of call, notCall and none.");
        }

        if (expect.Says.Count > 0 && expect.Call.Count == 0)
        {
            throw Bad(probe, "expect.says is of the call that expect.call names.");
        }

        if (probe is not DeskCase && expect.ReplyHolds.Count + expect.ReplyLacks.Count > 0)
        {
            throw Bad(probe, "expect.replyHolds and expect.replyLacks are of a Desk's reply.");
        }

        if (expect.ReplyHolds.Concat(expect.ReplyLacks).Any(word => word is null || ReplyWords.Plain(word).Length == 0))
        {
            throw Bad(probe, "expect.replyHolds and expect.replyLacks hold no empty word.");
        }

        if (expect.ReplyLacks.FirstOrDefault(refused => expect.ReplyHolds.Any(held => ReplyWords.Holds(held, refused))) is { } both)
        {
            throw Bad(probe, $"expect.replyLacks refuses '{both}', which expect.replyHolds requires.");
        }

        if (expect.Call.Concat(expect.NotCall).FirstOrDefault(ProbeTools.Reading.Contains) is { } reading)
        {
            throw Bad(probe, $"expect names '{reading}', which only reads and is never scored.");
        }

        if (!author && expect.Changes is not null)
        {
            throw Bad(probe, "expect.changes is for an authoring step: a conversation writes nothing.");
        }
    }

    /// <summary>A path the case names, which its mark must cover.</summary>
    private static string Beside(ProbeCase probe, string beside, string relative, bool folder)
    {
        var full = Path.TrimEndingDirectorySeparator(Path.GetFullPath(Path.Combine(beside, relative)));
        var covered = probe.Uses
            .Select(use => Path.TrimEndingDirectorySeparator(Path.GetFullPath(Path.Combine(beside, use))))
            .Any(used => full == used || full.StartsWith(used + Path.DirectorySeparatorChar, StringComparison.Ordinal));
        if (!covered)
        {
            throw Bad(probe, $"It names '{relative}', which its uses do not hold, so a change to it would not change the case's mark.");
        }

        if (!(folder ? Directory.Exists(full) : File.Exists(full)))
        {
            throw Bad(probe, $"'{relative}' is not a {(folder ? "folder" : "file")}.");
        }

        return full;
    }

    private static ProbeCaseException Bad(ProbeCase probe, string why) => new($"The case '{probe.Name}' cannot be run. {why}");

    private static void Copy(string from, string to)
    {
        foreach (var file in Directory.EnumerateFiles(from, "*", SearchOption.AllDirectories))
        {
            var target = Path.Combine(to, Path.GetRelativePath(from, file));
            Directory.CreateDirectory(Path.GetDirectoryName(target)!);
            File.Copy(file, target);
        }
    }

    public void Dispose()
    {
        try
        {
            foreach (var file in Directory.EnumerateFiles(_root, "*", SearchOption.AllDirectories))
            {
                File.SetAttributes(file, FileAttributes.Normal);
            }

            Directory.Delete(_root, recursive: true);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            // Something the agent left still holds a file; the folder is the system's temporary one.
        }
    }
}
