using System.Globalization;
using Salon.Core;
using Salon.UI;

namespace Salon.Mock;

/// <summary>The events of a task that land together.</summary>
internal delegate void Beat(MockTask task);

/// <summary>
/// A made-up task: a log of events as a real task writes them, and the beats still to come. It is shown by
/// folding the log, as a real task is.
/// </summary>
internal sealed class MockTask(string repository, string taskId, string shortcode, Workflow workflow, string description, IReadOnlyList<Beat> script, long budget)
{
    private static readonly Dictionary<string, string> Models = new()
    {
        ["strong"] = "model-strong",
        ["verifier"] = "model-verifier",
        ["cheap"] = "model-cheap",
    };

    private readonly List<TaskEvent> _events = [];
    private readonly Dictionary<string, int> _attempts = [];
    private readonly Dictionary<string, int> _loops = [];
    private DateTimeOffset _now;
    private DateTimeOffset _queuedAt;
    private int _next;
    private TaskView? _view;

    public string Repository => repository;

    public string TaskId => taskId;

    public string Shortcode => shortcode;

    public Workflow Workflow => workflow;

    /// <summary>False for a task that nothing drives, which shows as stalled while it is under way.</summary>
    public bool Driven { get; set; } = true;

    /// <summary>The address of the plan the task is of; set before its last event is recorded.</summary>
    public string? OfPlan
    {
        get => _ofPlan;
        set => (_ofPlan, _view) = (value, null);
    }

    private string? _ofPlan;

    public int BeatsLeft => script.Count - _next;

    public TaskView View => _view ??= Fold();

    /// <summary>Plays the next beat at the time given, or later when the log has already gone past it. False when the script is over.</summary>
    public bool Step(DateTimeOffset at)
    {
        if (_next >= script.Count)
        {
            return false;
        }

        if (at > _now)
        {
            _now = at;
        }

        script[_next++](this);
        return true;
    }

    /// <param name="writesPlan">The address of the plan the task writes; null for a task that writes none.</param>
    /// <param name="expectedCost">The estimate of the plan's step the task does, in weighted tokens; null for none.</param>
    public void Begin(string? writesPlan = null, long? expectedCost = null)
    {
        Add(new TaskStarted
        {
            TaskId = taskId,
            WorkflowId = workflow.Id,
            BaseCommit = Commit(0),
            TaskBranch = $"salon/{taskId}",
            Description = description,
            Provider = "fake",
            Models = Models,
            Budget = budget,
            WritesPlan = writesPlan,
            ExpectedCost = expectedCost,
        });
        if (Scenes.Named.TryGetValue(description, out var named))
        {
            Add(new TaskNamed { Name = named.Name, Icon = named.Icon });
        }
    }

    /// <summary>The end of the work, which a step begins on.</summary>
    private string? _head;

    /// <param name="onto">The commit the step begins on, where the work was moved since the last one.</param>
    public void Start(Step step, string? onto = null)
    {
        var attempt = _attempts[step.Id] = _attempts.GetValueOrDefault(step.Id) + 1;
        _head = onto ?? _head ?? Commit(0);
        Add(new StepStarted { StepId = step.Id, Attempt = attempt, BaseCommit = _head, Model = step.RunsOnProvider ? Models.GetValueOrDefault(step.Model, "model-strong") : null });
        if (Rights.HeldBy(step) is { Count: > 0 } rights)
        {
            Add(new RightsGranted { StepId = step.Id, Attempt = attempt, Rights = rights });
        }
    }

    public void Say(Step step, string text) => Add(new AgentOutput { StepId = step.Id, Attempt = _attempts[step.Id], Kind = "text", Text = text });

    public void Touch(Step step, string path)
    {
        Add(new AgentOutput { StepId = step.Id, Attempt = _attempts[step.Id], Kind = "toolCall", Text = $"Edit {{\"file_path\":\"{path}\"}}" });
        Add(new FileChanged { StepId = step.Id, Attempt = _attempts[step.Id], Path = path });
    }

    public void Use(Step step, long input, long output) =>
        Add(new UsageReported { StepId = step.Id, Attempt = _attempts[step.Id], InputTokens = input, OutputTokens = output });

    /// <summary>A check ends; a failed one writes <paramref name="output"/>, or what a failed check of that name writes.</summary>
    public void Check(Step step, string name, bool passed, string? output = null) =>
        Add(new CheckResult { StepId = step.Id, Attempt = _attempts[step.Id], Name = name, ExitCode = passed ? 0 : 1, Output = passed ? "" : output ?? MockOutput.FailureOf(name) });

    /// <summary>A check cannot have its claim yet and waits in the line, as the engine records it.</summary>
    public void Queue(Step step, string check, int place, int total, int memoryMb, int cpus)
    {
        _queuedAt = _now;
        Add(new ResourceQueued
        {
            StepId = step.Id,
            Attempt = _attempts[step.Id],
            Check = check,
            Claim = new Dictionary<string, int> { ["memoryMb"] = memoryMb, ["cpus"] = cpus },
            Place = place,
            Total = total,
        });
    }

    /// <summary>The claim a check waited for is granted, and the check runs.</summary>
    public void Grant(Step step, string check, int memoryMb, int cpus) => Add(new ResourceGranted
    {
        StepId = step.Id,
        Attempt = _attempts[step.Id],
        Check = check,
        Claim = new Dictionary<string, int> { ["memoryMb"] = memoryMb, ["cpus"] = cpus },
        WaitedMs = (long)Math.Max(0, (_now - _queuedAt).TotalMilliseconds),
    });

    /// <param name="asking">True where the attempt ends to wait for the answers to what it asked.</param>
    public void Finish(Step step, bool succeeded, string result, bool asking = false)
    {
        var commit = succeeded && step.Kind == StepKind.Author ? Commit(_events.Count) : null;
        _head = commit ?? _head;
        Add(new StepFinished
        {
            StepId = step.Id,
            Attempt = _attempts[step.Id],
            Asking = asking,
            Succeeded = succeeded,
            Commit = commit,
            Result = result,
        });
    }

    public void Back(Loop loop)
    {
        var count = _loops[loop.From] = _loops.GetValueOrDefault(loop.From) + 1;
        Add(new LoopIteration { From = loop.From, BackTo = loop.BackTo, Count = count });
    }

    public void Open(Step gate)
    {
        Add(new GateOpened { StepId = gate.Id });
        Add(new SummaryRecorded { Commit = Commit(_events.Count) });
    }

    /// <summary>The step puts a choice, elevating one of its options. Returns the choice's number.</summary>
    /// <param name="meanwhile">True for a choice as earlier logs hold it, which the step went on past.</param>
    public long Offer(Step step, string fork, IReadOnlyList<ForkOption> options, string elevated, bool meanwhile = true)
    {
        Add(new ChoicesOffered { StepId = step.Id, Attempt = _attempts[step.Id], Fork = fork, Options = options, Elevated = elevated, ProceedsMeanwhile = meanwhile });
        return _events.Count;
    }

    /// <summary>The person takes an option of a choice.</summary>
    public void Take(long question, string option, string by) => Add(new QuestionReplied { Question = question, Option = option, By = by });

    private readonly List<QuestionMove> _kept = [];

    /// <summary>An option taken that is kept and not yet recorded in the log.</summary>
    public void KeepTaken(long question, string option, string by) =>
        _kept.Add(new QuestionReplied { Question = question, Option = option, By = by, At = _now, KeptAs = $"kept-{_kept.Count + 1}" });

    private readonly List<BudgetAdded> _raises = [];

    /// <summary>A raise of the budget that is kept and not yet recorded in the log.</summary>
    public void KeepRaise(long tokens, string by)
    {
        _raises.Add(new BudgetAdded { Tokens = tokens, By = by, At = _now, KeptAs = $"kept-{_raises.Count + 1}" });
        _view = null;
    }

    public void Escalate(Step step, string reason) => Add(new Escalated { StepId = step.Id, Reason = reason });

    public void GoOverBudget() => Add(new BudgetExceeded { Used = View.WeightedTokens ?? 0, Budget = View.Budget });

    /// <summary>The task is stopped at twice its step's estimate, which it was begun with.</summary>
    public void StopAtTwiceEstimate() => Add(new BudgetExceeded { Used = View.WeightedTokens ?? 0, Budget = 2 * View.ExpectedCost!.Value, Step = true });

    /// <summary>The step's agent is ended by the provider's usage limit.</summary>
    /// <param name="resetsIn">How long from now the provider says it resets; null where it does not say.</param>
    public void ReachProviderLimit(Step step, TimeSpan? resetsIn = null) =>
        Add(new ProviderLimitReached { StepId = step.Id, Attempt = _attempts[step.Id], Until = _now + resetsIn });

    /// <summary>
    /// Makes one of the human's moves in the log and starts the step it leads to, which nothing then plays out.
    /// Null when it was made, or else why not.
    /// </summary>
    public string? Intervene(Intervention what, string by, string note, long tokens, DateTimeOffset at)
    {
        if (at > _now)
        {
            _now = at;
        }

        var view = View;
        var waits = view is { Finished: false, Outcome: TaskOutcome.Escalated or TaskOutcome.BudgetExceeded or TaskOutcome.ProviderLimit };
        switch (what)
        {
            case Intervention.Resume when view is { Finished: false, Outcome: TaskOutcome.ProviderLimit, CurrentStep: { } stopped }:
                Add(new ProviderLimitResumed { By = by });
                Start(workflow.FindStep(stopped)!);
                return null;
            case Intervention.Resume when view is { Finished: false, Outcome: TaskOutcome.Running } && !Driven:
                Driven = true;
                _view = null;
                return null;
            case Intervention.Retry when view is { Finished: false, Outcome: TaskOutcome.Escalated, EscalatedStep: { } failed }:
                var state = TaskState.Fold(_events);
                var back = state.RetryStep(workflow, failed, note.Length > 0, state.FinishEscalated, marksLeft: false);
                Add(new Retried { StepId = back, From = failed, Note = note, By = by });
                Start(workflow.FindStep(back)!);
                return null;
            case Intervention.SendBack when view.Outcome == TaskOutcome.AwaitingGate && view.Steps.FirstOrDefault(s => s.Status == StepStatus.AwaitingDecision)?.Step.Id is { } gate:
                if (note.Length == 0)
                {
                    return "Say what is to change: work is sent back with a note.";
                }

                if (workflow.Steps.Take(workflow.IndexOf(gate)).LastOrDefault(s => s.Kind == StepKind.Author) is not { } author)
                {
                    return $"No step before gate '{gate}' writes.";
                }

                Add(new GateSentBack { StepId = gate, BackTo = author.Id, Note = note, By = by });
                Start(author);
                return null;
            case Intervention.RaiseBudget when view is { Finished: false, GivenUp: false, Budget: > 0 }:
                var used = view.WeightedTokens ?? 0;
                if (tokens <= 0 || view.Budget + tokens <= used)
                {
                    return $"Raise it by more than {Math.Max(0, used - view.Budget)}.";
                }

                Add(TaskState.Fold(_events).Raise(tokens, by));
                return null;
            case Intervention.Merge when view.MergeWaits:
                Add(new Merged { Into = view.Merge!.Into ?? "main", Commit = Commit(_events.Count) });
                return null;
            case Intervention.GiveUp when view.MergeWaits:
                Add(new GivenUp { By = by, Reason = note });
                Add(new SummaryRecorded());
                return null;
            case Intervention.GiveUp when view.Outcome == TaskOutcome.AwaitingGate && view.CurrentStep is { } declined:
                Add(new Escalated { StepId = declined, Reason = $"Declined at the gate, by {by}." });
                Add(new GivenUp { By = by, Reason = note });
                End(TaskOutcome.Escalated);
                return null;
            case Intervention.GiveUp when waits:
                Add(new GivenUp { By = by, Reason = note });
                End(view.Outcome);
                return null;
            default:
                return $"Task '{taskId}' is not waiting for that.";
        }
    }

    /// <summary>
    /// Records that an escalated task waits for the task at <paramref name="after"/>, which is not looked for and
    /// never lands. Null when it was recorded, or else why not.
    /// </summary>
    public string? RetryAfter(string after, string by, string note, DateTimeOffset at)
    {
        if (View is not { Finished: false, Outcome: TaskOutcome.Escalated })
        {
            return $"Task '{taskId}' is not waiting after escalating.";
        }

        if (Addresses.Parse(after) is not { Kind: Addresses.Task } address)
        {
            return $"'{after}' is not the address of a task. Only a task's address can be waited on, such as SAL-TK-7.";
        }

        if (at > _now)
        {
            _now = at;
        }

        Add(new WaitSet { Address = address.ToString(), Note = note, By = by });
        return null;
    }

    /// <summary>False when the task is not waiting at a gate.</summary>
    public bool Decide(bool approve, string by, string reason, DateTimeOffset at, bool holdMerge = false)
    {
        if (View.Outcome != TaskOutcome.AwaitingGate || View.Steps.FirstOrDefault(s => s.Status == StepStatus.AwaitingDecision)?.Step.Id is not { } gate)
        {
            return false;
        }

        if (at > _now)
        {
            _now = at;
        }

        Add(new GateDecided { StepId = gate, Approved = approve, By = by, Reason = reason });
        Add(new TaskFinished { Outcome = approve ? TaskOutcome.Approved : TaskOutcome.Rejected });
        Add(new OutcomeRecorded { Commit = approve ? Commit(_events.Count) : null });
        if (approve && holdMerge)
        {
            Add(new MergeHeld { Into = "main", Reason = "The checkout moved after the task ended: main has changes that the branch does not." });
        }
        else if (approve)
        {
            Add(new Merged { Into = "main", Commit = Commit(_events.Count) });
        }

        return true;
    }

    /// <summary>Puts any event in the log. Returns its sequence number.</summary>
    public long Record(TaskEvent e)
    {
        Add(e);
        return _events.Count;
    }

    /// <summary>The latest attempt of a step.</summary>
    public int Attempt(Step step) => _attempts[step.Id];

    /// <summary>The task's friction, newest first, worked out as a real task's is.</summary>
    public IReadOnlyList<ShownFriction> FrictionItems() =>
        [.. Salon.Core.Friction.Of(_events, workflow).Reverse().Select(item => new ShownFriction(item with { TaskId = taskId }, View.Address ?? taskId))];

    private IReadOnlyList<ForkWait> _forks = [];

    /// <summary>Forks hold the task: under way it is paused for them, and at a gate it stays there.</summary>
    public void HeldBy(params ForkWait[] forks)
    {
        _forks = forks;
        if (View.Outcome == TaskOutcome.Running)
        {
            string[] held = [.. forks.Select(one => one.Fork)];
            Add(new TaskPaused { Held = held, Forks = held });
        }

        _view = null;
    }

    private void End(TaskOutcome outcome)
    {
        Add(new TaskFinished { Outcome = outcome });
        Add(new SummaryRecorded());
    }

    private void Add(TaskEvent e)
    {
        _events.Add(e with { Seq = _events.Count + 1, At = _now });
        _now = _now.AddMilliseconds(200);
        _view = null;
    }

    private TaskView Fold()
    {
        var view = TaskView.Build(taskId, workflow, _events, MockOutput.Config, MockOutput.Config) with { Repository = repository, Plan = OfPlan };
        return view.WithKept(_kept).WithKept(_raises) with { DrivenBy = Driven && !view.Finished ? 1 : null, Forks = _forks };
    }

    /// <summary>A commit hash that says which task and which point of its log it stands for.</summary>
    private string Commit(int at)
    {
        var hash = 2166136261;
        foreach (var c in taskId)
        {
            hash = (hash ^ c) * 16777619;
        }

        return string.Create(CultureInfo.InvariantCulture, $"{hash:x8}{at:x8}");
    }
}

internal static class Scripts
{
    /// <summary>
    /// The whole life of a task under a workflow, up to its gate. <paramref name="failsOnce"/> names a step whose
    /// first try fails and is sent back by its loop; <paramref name="escalatesAt"/> one that fails and ends the
    /// task; after <paramref name="overBudgetAt"/> the task is stopped for its budget. With
    /// <paramref name="everyLoopOnce"/> each step that starts a loop fails the first time it is reached.
    /// </summary>
    public static List<Beat> Of(Workflow workflow, string? failsOnce = null, string? escalatesAt = null, string? overBudgetAt = null, string? failingCheck = null, string? checkOutput = null, bool everyLoopOnce = false)
    {
        var beats = new List<Beat> { task => task.Begin() };
        var sentBack = new HashSet<string>(StringComparer.Ordinal);
        for (var i = 0; i < workflow.Steps.Count; i++)
        {
            var step = workflow.Steps[i];
            if (step.Kind == StepKind.HumanGate)
            {
                beats.Add(task => task.Open(step));
                break;
            }

            var loop = (everyLoopOnce || step.Id == failsOnce) && !sentBack.Contains(step.Id) ? workflow.Loops.FirstOrDefault(l => l.From == step.Id) : null;
            var fails = step.Id == escalatesAt || loop is not null;
            Add(beats, step, i, !fails, failingCheck, checkOutput);
            if (step.Id == escalatesAt)
            {
                beats[^1] += task => task.Escalate(step, "Loop limit used up");
                break;
            }

            if (step.Id == overBudgetAt)
            {
                beats[^1] += task => task.GoOverBudget();
                break;
            }

            if (loop is not null)
            {
                sentBack.Add(step.Id);
                beats[^1] += task => task.Back(loop);
                i = workflow.IndexOf(loop.BackTo) - 1;
            }
        }

        return beats;
    }

    /// <summary>Every agent step of the stretch named is under way before any of them ends, as in a swarm.</summary>
    public static List<Beat> Together(Workflow workflow, string first, string last)
    {
        var from = workflow.IndexOf(first);
        var to = workflow.IndexOf(last);
        var beats = new List<Beat> { task => task.Begin() };
        for (var i = 0; i < workflow.Steps.Count; i++)
        {
            var step = workflow.Steps[i];
            if (step.Kind == StepKind.HumanGate)
            {
                beats.Add(task => task.Open(step));
                break;
            }

            if (i != from)
            {
                Add(beats, step, i, true);
                continue;
            }

            var crew = workflow.Steps.Skip(from).Take(to - from + 1).ToList();
            beats.Add(task =>
            {
                foreach (var each in crew)
                {
                    task.Start(each);
                    task.Say(each, Opening(each));
                }
            });
            foreach (var (each, n) in crew.Select((s, n) => (s, n)))
            {
                beats.Add(task =>
                {
                    task.Touch(each, Path(each, from + n));
                    task.Use(each, 900 + (150 * n), 120 + (20 * n));
                    task.Finish(each, true, $"Done: {each.Id}.");
                });
            }

            i = to;
        }

        return beats;
    }

    /// <summary>
    /// A check step that fails fails at <paramref name="failing"/>, or at its last check; the ones after it do not run.
    /// What the failing check wrote is <paramref name="output"/>, or what a failed check of its name writes.
    /// </summary>
    private static void Add(List<Beat> beats, Step step, int index, bool succeeds, string? failing = null, string? output = null)
    {
        if (step.Kind == StepKind.Check)
        {
            var failed = failing is not null && step.Checks.Contains(failing) ? failing : step.Checks.LastOrDefault();
            beats.Add(task => task.Start(step));
            beats.Add(task =>
            {
                foreach (var name in step.Checks)
                {
                    var stops = !succeeds && name == failed;
                    task.Check(step, name, !stops, stops ? output : null);
                    if (stops)
                    {
                        break;
                    }
                }

                task.Finish(step, succeeds, succeeds ? "checks passed" : $"check failed: {failed}");
            });
            return;
        }

        beats.Add(task =>
        {
            task.Start(step);
            task.Say(step, Opening(step));
        });
        beats.Add(task =>
        {
            if (step.Kind == StepKind.Author)
            {
                task.Touch(step, Path(step, index));
            }

            task.Say(step, step.Kind == StepKind.Author ? "The change is in; reading it over." : "One thing does not hold up; writing down why.");
        });
        beats.Add(task =>
        {
            task.Use(step, 1200 + (300 * index), 150 + (40 * index));
            task.Finish(step, succeeds, succeeds
                ? step.Kind == StepKind.Author ? $"Done: {step.Id}." : "Correct and complete."
                : step.Kind == StepKind.Author ? "Could not finish." : "Not yet: the change misses a case.");
        });
    }

    private static string Opening(Step step) =>
        step.Kind == StepKind.Author ? "Reading the code around the change." : "Reading the change against what was asked.";

    private static string Path(Step step, int index) => $"src/{step.Id}/part{index + 1}.cs";
}
