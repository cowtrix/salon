using Salon.Core;
using Salon.Providers;
using Salon.SourceControl;

namespace Salon.Engine;

/// <summary>
/// One approved plan's owner as the engine sees it: where its conversation is kept on the machine, what it is told
/// it is, what a session of it begins with, and its tools. It starts no task and writes nothing in the repository.
/// </summary>
public sealed class OwnerRoom
{
    private readonly IRepository _repository;
    private readonly TaskArchive _archive;
    private readonly PlanLog _log;
    private readonly PlanNoteFile _note;
    private readonly SpendingLimit _spending;
    private readonly GateShowing _gates;
    private readonly int _acts;
    private readonly TimeProvider _time;
    private readonly IPauses _pauses;
    private readonly SalonConfig? _config;

    /// <param name="dataFolder">Salon's data folder on this machine.</param>
    /// <param name="repository">The repository's key on the machine's list.</param>
    /// <exception cref="SalonSetupException">The plan is not approved: it has no owner.</exception>
    internal OwnerRoom(
        string dataFolder, string repository, string repositoryRoot, Address plan, string model, ISourceControl sourceControl,
        TimeProvider time, TaskArchiveFactory archives, SpendingLimitFactory spending, GateShowing gates, IPauses pauses, SalonConfig? config)
    {
        _pauses = pauses;
        _config = config;
        _gates = gates;
        _time = time;
        _repository = SourceRepositories.OpenOrThrow(sourceControl, repositoryRoot);
        _archive = archives.For(repositoryRoot);
        _log = new PlanLog(_repository.MainRootFolder, plan);
        _note = new PlanNoteFile(PlanNoteFile.Folder(dataFolder, repository), plan);
        _spending = spending.Listed(dataFolder, repository, _repository.MainRootFolder);
        _acts = config?.EscalationActs ?? EscalationConfig.DefaultActs;
        Plan = plan;
        if (_log.State() is not { Approved: true, Branch: { } branch, Document: { } document })
        {
            throw new SalonSetupException(SetupError.NothingToActOn, Owner.Ended(plan, PlanState.Initial, null)!);
        }

        var checkout = CheckoutFolder(dataFolder, repository, plan);
        _board = new RoomBoard(
            dataFolder, repository, Folder(dataFolder, repository, plan), BoardAgent.Owner(plan.ToString()), time,
            () => (config ?? ConfigLoader.Load(_repository.MainRootFolder)).Board, () => _repository);
        _branches = new BranchReading(Folder(dataFolder, repository, plan), () => _repository);
        string? Progress() => CurrentPlans.Progress(_repository.MainRootFolder, () => _repository, own: plan);
        Settings = new ConversationSettings(
            Folder(dataFolder, repository, plan),
            checkout,
            model,
            Owner.Standing(plan, repository, checkout, branch, document, Owner.Tools),
            config?.CompressAt,
            Aside: state => DeskRoom.Joined(_board.Told(state), Progress()),
            Opening: state => DeskRoom.Joined(
                _board.Told(state) is { } posts ? $"{Opening()}\n## The project board\n\n{posts}" : Opening(), Owner.Waiting(state, _log.State()), Progress()))
        {
            Effort = config is null ? null : ModelSelection.ConversationModel(config, "owner")?.Effort,
            SaidAndDecided = true,
            TurnSucceeded = _board.TurnSucceeded,

            // The median fresh tokens of a turn that began an owner's session, 31,525 in turn-cost-baseline.md, and no less than 40,000.
            RenewFrom = 40_000,
        };
    }

    private readonly RoomBoard _board;
    private readonly BranchReading _branches;

    public Address Plan { get; }

    public ConversationSettings Settings { get; }

    /// <summary>Where the conversation of a plan's owner is kept: the folder that holds the plan's note.</summary>
    public static string Folder(string dataFolder, string repository, Address plan) =>
        Path.Combine(PlanNoteFile.Folder(dataFolder, repository), plan.ToString());

    /// <summary>The note left for a plan's owner, or null where none was left.</summary>
    /// <exception cref="PlanNoteException">There is a note and it cannot be read.</exception>
    public static string? Note(string dataFolder, string repository, Address plan) =>
        new PlanNoteFile(PlanNoteFile.Folder(dataFolder, repository), plan).Read();

    /// <summary>
    /// Where the plan's branch is checked out for the length of a turn of its owner: the same folder from turn to
    /// turn, apart from the folders of the owners' conversations.
    /// </summary>
    public static string CheckoutFolder(string dataFolder, string repository, Address plan) =>
        Path.GetFullPath(Path.Combine(dataFolder, "checkouts", repository, plan.ToString()));

    /// <summary>Why the plan has no owner to give a turn to now, or null while it has one.</summary>
    public string? Ended()
    {
        var state = _log.State();
        return Owner.Ended(Plan, state, Document(state));
    }

    /// <summary>
    /// Gives the owner one turn on what was said to it and is not answered, by the user or by salon. A plan that
    /// has ended is given none, and the conversation records why. For the length of the turn the plan's branch,
    /// as its tip is when the turn begins, is checked out in the folder the agent reads; where that cannot be done
    /// no turn is given, and the conversation records why.
    /// </summary>
    /// <param name="refusal">Another reason no turn may be given now, such as the repository's limit.</param>
    public Task<bool> RunTurnAsync(ConversationHost host, CancellationToken cancellationToken = default, Func<string?>? refusal = null) =>
        host.RunTurnAsync(Settings, new OwnerTools(this, host), cancellationToken, first: () => { }, refusal: () => Ended() ?? refusal?.Invoke(), wakes: () => true, prepare: CheckOut, subject: () => Plan.ToString());

    /// <summary>
    /// Records the person's request that the owner hand over, with their words about what to keep; its next turn
    /// takes it. Null where it was recorded, and otherwise why not, with nothing recorded. Gives no turn.
    /// </summary>
    public string? AskHandover(ConversationHost host, string keep) => HandoverMoves.Ask(host, Settings, _time, keep, () =>
    {
        var config = _config ?? ConfigLoader.Load(_repository.MainRootFolder);
        return Ended()
            ?? PauseHold.At(_pauses, _repository, PauseSubject.Owner(Plan.ToString()))?.Why
            ?? HandoverMoves.Unfit(config, "owner")
            ?? _spending.Refusal(config);
    });

    /// <summary>Writes the files of the plan's branch into the folder the agent reads. Only the holder of the conversation's turn may call it.</summary>
    private Checkout CheckOut()
    {
        var folder = Settings.WorkingDirectory;
        try
        {
            // A turn that was cut off may have left its files, none of which belong to this one.
            if (!Folders.Discard(folder))
            {
                throw new IOException($"The folder '{folder}', left by an earlier turn, could not be removed.");
            }

            var branch = _log.State().Branch ?? throw new IOException("The plan's log names no branch.");
            _repository.Export(_repository.ResolveBranch(branch), folder);
            return new Checkout(folder, _branches.Turn());
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or SourceControlException)
        {
            Folders.Discard(folder);
            throw new SalonSetupException(SetupError.NothingToActOn, $"The owner's turn could not be given: the plan's branch could not be checked out for it. {e.Message}");
        }
    }

    /// <summary>A checkout made for one turn. One a process still holds a file in is left for the next turn to remove.</summary>
    private sealed class Checkout(string folder, IDisposable branches) : IDisposable
    {
        public void Dispose()
        {
            Folders.Discard(folder);
            branches.Dispose();
        }
    }

    private sealed class OwnerTools(OwnerRoom room, ConversationHost host) : IStepTools
    {
        public IReadOnlyList<string> Names => Owner.Tools;

        public Task<ToolCallResult> CallAsync(string tool, IReadOnlyList<string> select, CancellationToken cancellationToken)
        {
            var given = string.Join(" | ", select.Select(s => s.ReplaceLineEndings(" ")));
            host.Record(room.Settings, new TurnToolCall
            {
                Turn = ConversationHost.Read(room.Settings.Directory).OpenTurn ?? 0,
                Name = tool.Length <= 40 ? tool : tool[..40],
                Input = given.Length <= 500 ? given : given[..500],
            });
            if (BoardTools.All.Contains(tool))
            {
                return Task.FromResult(room._board.Call(tool, select));
            }

            if (BranchTools.All.Contains(tool))
            {
                return Task.FromResult(room._branches.Call(tool, select, cancellationToken));
            }

            return Task.FromResult(tool switch
            {
                Owner.Brief when select is [{ } step, { } text] => Brief(step, text),
                Owner.RetryTask when select is [{ } task, { } note, { } after] => Ask(Owner.RetryTask, task, note, after),
                Owner.UpdateTask when select is [{ } task] => Ask(Owner.UpdateTask, task, "", ""),
                Owner.AddBudget when select is [{ } task, { } tokens] => Ask(Owner.AddBudget, task, "", "", tokens),
                Owner.Mend when select is [{ } text] => Mend(text),
                Owner.ProposeChange when select is [{ } lines, { } why, { } territory, { } tokens] => Propose(lines, why, territory, tokens, ""),
                Owner.ProposeChange when select is [{ } lines, { } why, { } territory, { } tokens, { } requests] => Propose(lines, why, territory, tokens, requests),
                Owner.WithdrawChange when select is [{ } why] => Withdraw(why),
                Core.PlanRequests.Decline when select is [{ } request, { } why] => Decline(request, why),
                Escalations.Tool when select is [{ } about, { } line] => PassUp(about, line, "", ""),
                Escalations.Tool when select is [{ } about, { } line, { } title, { } act] => PassUp(about, line, title, act),
                Owner.ShowAtGate when select is [{ } quotes, { } findings, { } choices] =>
                    room._gates.Add(room._repository, room._log, quotes, findings, choices) is { } why
                        ? Refused(why)
                        : new ToolCallResult("Recorded. The user sees it with the gate when this turn ends.", 0),
                AgentReports.Tool => host.Report(room.Settings, select),
                Desk.HandOver when select is [{ } note] => HandoverMoves.HandOver(host, room.Settings, note, onRequest: true),
                Owner.Brief or Owner.RetryTask or Owner.UpdateTask or Owner.AddBudget or Owner.Mend or Owner.ProposeChange or Owner.WithdrawChange or Core.PlanRequests.Decline or Owner.ShowAtGate or Escalations.Tool or Desk.HandOver => Refused("That is not how this tool is called."),
                _ => Refused($"There is no tool called '{(tool.Length <= 40 ? tool : tool[..40])}'."),
            });
        }

        private ToolCallResult Brief(string given, string text)
        {
            var state = room._log.State();
            var document = room.Document(state);
            if (Owner.Ended(room.Plan, state, document) is { } ended)
            {
                return Refused(ended);
            }

            var letter = given.Trim();
            if (letter.StartsWith(room.Plan.ToString(), StringComparison.Ordinal))
            {
                letter = letter[room.Plan.ToString().Length..];
            }

            if (letter.Length == 0)
            {
                return Refused("Name the step to brief, by its letter or its address.");
            }

            var address = new StepAddress(room.Plan, letter).ToString();
            if (document?.Find(letter) is not { } step || !ConversationHost.Read(room.Settings.Directory).Told.ContainsKey(Owner.ReadyKey(address)))
            {
                return Refused($"'{(letter.Length <= 40 ? letter : letter[..40])}' is not a step of {room.Plan} that salon has told you is ready. A step is briefed once salon has said it is ready, and not before.");
            }

            if (step.Ticked)
            {
                return Refused($"Step {address} is done.");
            }

            if (state.Tasks.FirstOrDefault(task => !task.NeverBegan && !task.Discarded && task.Steps.Contains(letter)) is { } begun)
            {
                return Refused(begun.Dropped
                    ? $"The task of step {address} ended and was not merged. Salon does not start a step again by itself: only the user does."
                    : $"A task has already begun on step {address}.");
            }

            text = text.ReplaceLineEndings("\n").Trim();
            if (text.Length == 0)
            {
                return Refused("Say what the task is to be told.");
            }

            if (text.Length > Owner.BriefLimit)
            {
                return Refused($"The brief is {text.Length} characters, and may be at most {Owner.BriefLimit}.");
            }

            host.Record(room.Settings, new OwnerBriefed { Step = address, Text = text });
            return new ToolCallResult($"Recorded. Salon starts the task of step {address} with this brief as soon as the step may start and there is room.", 0);
        }

        private ToolCallResult Ask(string kind, string given, string note, string after, string tokens = "")
        {
            var state = room._log.State();
            if (Owner.Ended(room.Plan, state, room.Document(state)) is { } ended)
            {
                return Refused(ended);
            }

            if (Find(state, given) is not { } task)
            {
                return Refused($"'{Short(given)}' is not a task of {room.Plan}. Name a task by its address or its id.");
            }

            var name = task.Address.Length > 0 ? task.Address : task.TaskId;
            var view = task.Merged is not null || task.Dropped ? null : room.View(task.TaskId);
            long more = 0;
            if (kind == Owner.AddBudget)
            {
                if (view is { Finished: false, Outcome: TaskOutcome.BudgetExceeded, BudgetStop.Step: true })
                {
                    return Refused($"Task `{name}` stopped at twice its step's estimate. Only the user may add to that, and it waits on them.");
                }

                if (view is not { Finished: false, Outcome: TaskOutcome.BudgetExceeded, BudgetStop: { Until: null, Plan: null } })
                {
                    return Refused($"Task `{name}` does not wait after stopping at a budget of its own.");
                }

                // The addition is held against what the task has used now, not what the log's stop recorded.
                SalonConfig weights;
                PlanSpent spent;
                try
                {
                    weights = ConfigLoader.Weights(room._spending.MainRoot);
                    spent = room._spending.Plan(room.Plan, state);
                }
                catch (SalonSetupException e)
                {
                    return Refused(e.Message);
                }

                var used = Spending.Weighted(view.Spending, weights);

                if (!long.TryParse(tokens.Trim(), System.Globalization.NumberStyles.None, System.Globalization.CultureInfo.InvariantCulture, out more) || more <= 0 || more <= used - view.Budget)
                {
                    return Refused($"Task `{name}` has used {used} weighted tokens of a budget of {view.Budget}. Give the weighted tokens to add as a whole number, more than {Math.Max(0, used - view.Budget)}.");
                }

                if (more > spent.Left)
                {
                    return Refused($"Plan {room.Plan} has {spent.Left} weighted tokens left of its budget of {spent.Budget}, and {more} is more than that.");
                }
            }
            else if (view is not { Finished: false, Outcome: TaskOutcome.Escalated })
            {
                return Refused($"Task `{name}` does not wait after escalating.");
            }

            var conversation = ConversationHost.Read(room.Settings.Directory);
            if (conversation.Asks.Any(ask => ask.Task == task.TaskId))
            {
                return Refused($"Salon has still to do what you last asked for task `{name}`.");
            }

            if (conversation.Acts.GetValueOrDefault(task.TaskId) >= room._acts)
            {
                return Refused((room._acts == 0
                    ? "A plan's owner may not act on a task that waits in this repository."
                    : $"You have acted on task `{name}` as often as you may since the user last acted on it.")
                    + $" Pass what waits on it up with `{Escalations.Tool}`, saying what you tried.");
            }

            note = note.ReplaceLineEndings("\n").Trim();
            if (note.Length > (view is null ? Owner.NoteLimit : Owner.NoteLimitFor(view)))
            {
                return Refused($"The note is {note.Length} characters, and may be at most {(view is null ? Owner.NoteLimit : Owner.NoteLimitFor(view))}.");
            }

            PlanTask? other = null;
            if (after.Trim().Length > 0)
            {
                other = Find(state, after);
                if (other is null || other.TaskId == task.TaskId)
                {
                    return Refused($"'{Short(after)}' is not another task of {room.Plan}.");
                }

                if (other.Dropped)
                {
                    return Refused($"Task `{(other.Address.Length > 0 ? other.Address : other.TaskId)}` ended and was not merged, so nothing comes after it.");
                }
            }

            var waits = PlanEscalations.Current(room._archive, state, room._spending.TryPlan(room.Plan, state)).FirstOrDefault(e => e.Key.StartsWith($"task:{task.TaskId}:", StringComparison.Ordinal));
            if (waits is not null && (Escalations.With(state.Passes, waits.Key) != Escalations.Owner || ConversationHost.Read(room.Settings.Directory).Passed.ContainsKey(waits.Key)))
            {
                return Refused($"You passed up what waits on task `{name}`, or it went up when your turn on it ended. It is no longer yours to act on.");
            }

            var about = waits;
            host.Record(room.Settings, new OwnerAsked { Kind = kind, Task = task.TaskId, Note = note, After = other?.TaskId ?? "", Tokens = more, About = about?.Key ?? "" });
            return new ToolCallResult(kind == Owner.AddBudget
                ? $"Recorded. Salon adds {more} weighted tokens to the budget of task `{name}` and has it go on, and tells you only if it could not."
                : kind == Owner.UpdateTask
                ? $"Recorded. Salon brings task `{name}` up to date and tells you how it went."
                : other is { Merged: null }
                    ? $"Recorded. Salon retries task `{name}` once the other is merged into the plan's branch, and tells you only if it could not."
                    : $"Recorded. Salon retries task `{name}`, and tells you only if it could not.", 0);
        }

        private ToolCallResult Mend(string text)
        {
            var state = room._log.State();
            if (Owner.Ended(room.Plan, state, room.Document(state)) is { } ended)
            {
                return Refused(ended);
            }

            text = text.ReplaceLineEndings("\n").Trim();
            if (text.Length == 0)
            {
                return Refused("Say what the mend's task is to be told.");
            }

            if (text.Length > Owner.BriefLimit)
            {
                return Refused($"The text is {text.Length} characters, and may be at most {Owner.BriefLimit}.");
            }

            if (state.Mending is { } mending)
            {
                return Refused($"The conflict of the plan's branch {(mending.Merged is null ? "is being" : "was")} mended by `{mending.Address}`.");
            }

            if (state.Fixing is { } fixing)
            {
                return Refused($"The plan's branch is being mended by `{fixing.Address}`.");
            }

            if (state.Conflict is not null && !state.Mendable)
            {
                return Refused("The conflict is in a file no task of the plan may write, in the plan's document or in a submodule's pointer. That merge is the user's to make by hand: pass it up.");
            }

            var conversation = ConversationHost.Read(room.Settings.Directory);

            // A conflict that salon is still to mend by itself is no one's to mend. What else of the branch waits
            // is, and the task for it then mends the conflict first.
            var toCome = state.MendToCome;
            var about = state.Conflict is not null && !toCome ? Escalations.Conflict : Escalations.Branch;
            var waits = PlanEscalations.Current(room._archive, state, room._spending.TryPlan(room.Plan, state)).Where(e => e.About == about).ToList();
            if (waits.Count == 0)
            {
                return Refused(toCome
                    ? "Salon's own mend of this conflict is still to start: salon starts it by itself when a step or a landing of the plan next needs the repository's branch taken in and a task may run. You have nothing to do for it."
                    : "Nothing of the plan's branch waits to be mended: no check fails on it, no landing or task of it is sent back, and it is in no conflict that no task mends.");
            }

            // One that went up does not take what came about since from the owner.
            var mine = waits.Where(e => Escalations.With(state.Passes, e.Key) == Escalations.Owner && !conversation.Passed.ContainsKey(e.Key)).ToList();
            if (mine.Count == 0)
            {
                return Refused("You passed that up, or it went up when your turn on it ended. It is no longer yours to act on.");
            }

            if (conversation.Asks.Any(ask => ask.Kind == Owner.Mend))
            {
                return Refused("Salon has still to start the mend you last asked for.");
            }

            if (conversation.Acts.GetValueOrDefault(Owner.MendSubject) >= room._acts)
            {
                return Refused((room._acts == 0
                    ? "A plan's owner may dispatch no mend in this repository."
                    : "You have dispatched as many mends as you may while the plan's branch has stood so.")
                    + $" Pass it up with `{Escalations.Tool}`, saying what you tried.");
            }

            host.Record(room.Settings, new OwnerAsked { Kind = Owner.Mend, Task = Owner.MendSubject, Note = text, About = mine[0].Key });
            return new ToolCallResult("Recorded. Salon starts one task to mend the plan's branch with this, and tells you only if it could not.", 0);
        }

        private ToolCallResult Decline(string request, string why)
        {
            var state = room._log.State();
            if (Owner.Ended(room.Plan, state, room.Document(state)) is { } ended)
            {
                return Refused(ended);
            }

            why = Escalations.OneLine(why);
            if (why.Length == 0)
            {
                return Refused("Say in a line why the request is declined.");
            }

            if (why.Length > Escalations.LineLimit)
            {
                return Refused($"The line is {why.Length} characters, and may be at most {Escalations.LineLimit}.");
            }

            if (Number(request) is not { } number)
            {
                return Refused("Name the request by its number.");
            }

            return PlanRequests.Decline(room._log, room._time, number, why, () => ConversationHost.Read(room.Settings.Directory).Asks) is { } refusal
                ? Refused(refusal)
                : new ToolCallResult($"Recorded. Request {number} is declined.", 0);
        }

        private static int? Number(string text) =>
            int.TryParse(text.Trim(), System.Globalization.NumberStyles.None, System.Globalization.CultureInfo.InvariantCulture, out var number) ? number : null;

        private ToolCallResult Propose(string lines, string why, string territory, string tokens, string requests)
        {
            var state = room._log.State();
            if (Owner.Ended(room.Plan, state, room.Document(state)) is { } ended)
            {
                return Refused(ended);
            }

            why = Escalations.OneLine(why);
            if (why.Length == 0)
            {
                return Refused("Say in a line, for the user, why the plan is to change.");
            }

            if (why.Length > Escalations.LineLimit)
            {
                return Refused($"The line is {why.Length} characters, and may be at most {Escalations.LineLimit}.");
            }

            if (lines.Length > Owner.BriefLimit)
            {
                return Refused($"The lines are {lines.Length} characters, and may be at most {Owner.BriefLimit}.");
            }

            var more = 0L;
            if (tokens.Trim().Length > 0 && (!long.TryParse(tokens.Trim(), System.Globalization.NumberStyles.None, System.Globalization.CultureInfo.InvariantCulture, out more) || more < 0))
            {
                return Refused("Give the weighted tokens to add to the plan's budget as a whole number, or leave them out.");
            }

            var answers = new List<int>();
            foreach (var given in requests.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
            {
                if (Number(given) is not { } number || !PlanRequests.MayAnswer(state, number))
                {
                    return Refused($"The change is not put to the user: there is no open request {(given.Length <= 20 ? given : given[..20])} of this plan, and the change that waits for the user answers none of that number.");
                }

                if (!answers.Contains(number))
                {
                    answers.Add(number);
                }
            }

            var paths = PlanChanges.Paths(territory);
            if (PlanChanges.Read(room._repository, room.Plan, state, lines, paths, more).Refusals is { Count: > 0 } refusals)
            {
                return Refused($"The change is not put to the user:\n{string.Join("\n", refusals.Select(r => $"- {r}"))}");
            }

            // One decision under the plan log's lock: what puts the change looks under it for the ask it read.
            var replaced = false;
            room._log.Append(room._time, now =>
            {
                var open = ConversationHost.Read(room.Settings.Directory).Asks.LastOrDefault(ask => ask.Kind == Owner.ProposeChange);
                // The new one is recorded first, so that a step both touch is held at every moment.
                host.Record(room.Settings, new OwnerAsked { Kind = Owner.ProposeChange, Task = Owner.ChangeSubject, Note = lines, Territory = string.Join(",", paths ?? []), Tokens = more, Why = why, Requests = answers });
                if (open is not null && open.Seq > now.LastAsk)
                {
                    Settle(open, "The plan's owner proposed another in its place.");
                    replaced = true;
                }

                return null;
            });
            var instead = replaced ? " It takes the place of the one salon had not yet put." : "";
            return new ToolCallResult($"Recorded.{instead} Salon puts the change to the user, and tells you what they decide.", 0);
        }

        private void Settle(OwnerAsk ask, string message) => host.Record(room.Settings, new OwnerAskSettled { Ask = ask.Seq, Done = false, Message = message });

        private ToolCallResult Withdraw(string why)
        {
            var state = room._log.State();
            if (Owner.Ended(room.Plan, state, room.Document(state)) is { } ended)
            {
                return Refused(ended);
            }

            why = Escalations.OneLine(why);
            if (why.Length == 0)
            {
                return Refused("Say in a line why the change is taken back.");
            }

            if (why.Length > Escalations.LineLimit)
            {
                return Refused($"The line is {why.Length} characters, and may be at most {Escalations.LineLimit}.");
            }

            try
            {
                return new ToolCallResult($"Recorded. {PlanChanges.Withdraw(room._log, room._time, room.Plan, why,
                    () => ConversationHost.Read(room.Settings.Directory).Asks, ask => Settle(ask, $"The plan's owner took it back: {why}"))}", 0);
            }
            catch (SalonSetupException e)
            {
                return Refused(e.Message);
            }
        }

        private ToolCallResult PassUp(string about, string line, string title, string act)
        {
            var state = room._log.State();
            if (Owner.Ended(room.Plan, state, room.Document(state)) is { } ended)
            {
                return Refused(ended);
            }

            line = Escalations.OneLine(line);
            if (line.Length == 0)
            {
                return Refused("Say in a line why you could not settle it.");
            }

            if (line.Length > Escalations.LineLimit)
            {
                return Refused($"The line is {line.Length} characters, and may be at most {Escalations.LineLimit}.");
            }

            var (note, noted) = Escalations.Noted(title, act, state.Budget > 0 ? state.Budget : null);
            if (noted is not null)
            {
                return Refused(noted);
            }

            var conversation = ConversationHost.Read(room.Settings.Directory);
            var named = PlanEscalations.Named(room._archive, state, room._spending.TryPlan(room.Plan, state), about)
                .Where(e => conversation.Told.TryGetValue(e.Key, out var told) && told > 0)
                .ToList();
            if (named.Count == 0)
            {
                return Refused($"'{Short(about.Trim())}' names nothing of {room.Plan} that salon has told you of and that still waits. Give `about` as salon gave it.");
            }

            var mine = named.Where(e => Escalations.With(state.Passes, e.Key) == Escalations.Owner && !conversation.Passed.ContainsKey(e.Key)).ToList();
            if (mine.Count == 0)
            {
                return Refused("That has already gone up.");
            }

            if (mine.Any(e => Escalations.Held(conversation, state, e)))
            {
                return Refused("You have asked salon to do something about that, and it is not passed up while that stands. Salon tells you if it could not be done.");
            }

            foreach (var escalation in mine)
            {
                host.Record(room.Settings, new PassedUp { Key = escalation.Key, Line = line, Title = note!.Title, Suggestion = note.Suggestion });
            }

            return new ToolCallResult("Recorded. It goes to the repository's Desk with your line.", 0);
        }

        private static PlanTask? Find(PlanState state, string given) =>
            state.Tasks.FirstOrDefault(task => !task.NeverBegan && (task.TaskId == given.Trim() || (task.Address.Length > 0 && task.Address == given.Trim())));

        private static string Short(string text) => text.Length <= 40 ? text : text[..40];

        private static ToolCallResult Refused(string why) => new($"Refused: {why}", null, Refused: true);
    }

    private TaskView? View(string taskId)
    {
        try
        {
            var read = _archive.Events(taskId).ReadFrom(0);
            return read.Problem is null ? TaskView.Build(taskId, _archive.Workflow(taskId), read.Events) : null;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or System.Text.Json.JsonException)
        {
            return null;
        }
    }

    private PlanDocument? Document(PlanState state) =>
        Text(state) is { } text ? Plans.Read(Plan, text) : null;

    private string? Text(PlanState state)
    {
        try
        {
            return state is { Branch: { } branch, Document: { } path } ? _repository.ReadFileAt(_repository.ResolveBranch(branch), path) : null;
        }
        catch (SourceControlException)
        {
            return null;
        }
    }

    private string Opening()
    {
        var state = _log.State();
        string? note = null;
        string? noteProblem = null;
        try
        {
            note = _note.Read();
        }
        catch (PlanNoteException e)
        {
            noteProblem = e.Message;
        }

        string? tip = null;
        try
        {
            tip = state.Branch is { } branch ? _repository.ResolveBranch(branch) : null;
        }
        catch (SourceControlException)
        {
        }

        var stalled = PlanEscalations.Waiting(_archive, state).Where(view => view.Stalled).Select(view => view.TaskId).ToHashSet(StringComparer.Ordinal);
        return Owner.Opening(Plan, state.Branch ?? "", Text(state), note, [.. state.Tasks.Where(task => !task.NeverBegan).Select(task => Summary(task, tip, stalled.Contains(task.TaskId)))], noteProblem);
    }

    /// <param name="tip">The plan's branch, which holds the summary of a task merged into it.</param>
    private OwnerTaskSummary Summary(PlanTask task, string? tip, bool stalled)
    {
        string? summary = null;
        try
        {
            summary = _archive.Record(task.TaskId, "summary.md", tip);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or SourceControlException)
        {
        }

        return Owner.TaskSummary(task, summary, stalled);
    }
}
