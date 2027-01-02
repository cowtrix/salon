using Salon.Core;
using Salon.Providers;

namespace Salon.Engine;

/// <summary>What one conversation is: where its log is kept, where its agent reads, and what the agent is told it is.</summary>
/// <param name="Directory">The conversation's own folder. Its log and its locks are the only things in it.</param>
/// <param name="WorkingDirectory">Where the agent may read.</param>
/// <param name="Standing">What the agent is and how it is to behave, told once to each session.</param>
/// <param name="CompressAt">Session size in tokens at which the provider is to compress. Null leaves it to the provider.</param>
/// <param name="Aside">Given the conversation as a turn begins: what salon tells the agent at that turn only, or null.</param>
/// <param name="Opening">Given the conversation as a session begins: what that session is told after the standing text, or null.</param>
public sealed record ConversationSettings(string Directory, string WorkingDirectory, string Model, string Standing, long? CompressAt = null, Func<ConversationState, string?>? Aside = null, Func<ConversationState, string?>? Opening = null)
{
    /// <summary>
    /// The checkout that holds the repository's key, asked as each message is built. Where null, or it gives null,
    /// no question about a quoted passage is told.
    /// </summary>
    public Func<string?>? Checkout { get; init; }

    /// <summary>One of the neutral efforts, or null for the provider's default.</summary>
    public string? Effort { get; init; }

    /// <summary>What salon supplies with a question about a quoted passage.</summary>
    public Func<QuoteReference, string>? Evidence { get; init; }

    /// <summary>Whether a session that begins is told what the person said and decided that the end of the talk does not hold.</summary>
    public bool SaidAndDecided { get; init; }

    /// <summary>Whether a session that begins is told the agent's own proposals, forks and questions that still wait.</summary>
    public bool TellsStillWaiting { get; init; }

    /// <summary>
    /// The size in tokens from which a session that the provider no longer keeps is given up for a new one. Null never
    /// gives one up.
    /// </summary>
    public long? RenewFrom { get; init; }

    /// <summary>
    /// Asked of the conversation as a turn is told it: whether <see cref="RenewFrom"/> and <see cref="SaidAndDecided"/>
    /// hold for that turn. Null holds them for every turn.
    /// </summary>
    public Func<ConversationState, bool>? RenewsWhere { get; init; }

    /// <summary>
    /// Told after each turn that succeeded, with the turn's number and when it began. Not told of a turn stopped at
    /// the provider's limit. Nothing it throws fails the turn.
    /// </summary>
    public Action<int, DateTimeOffset>? TurnSucceeded { get; init; }
}

/// <summary>
/// Holds a conversation that outlives the processes that run its turns. Everything said and every turn is in
/// the conversation's log, which is the record; the provider's kept session is a copy of it, and one that has
/// been lost is begun again from the log.
/// </summary>
/// <param name="provider">Who the agent is run by. Null for a host that only records what is said and never gives a turn.</param>
/// <param name="thatHold">The names of the registered providers that can hold a conversation, which a refusal of one that cannot lists.</param>
public sealed class ConversationHost(IAgentProvider? provider, TimeProvider time, IToolServer? toolServer = null, IReadOnlyList<string>? thatHold = null)
{
    public const string LogFile = "conversation.jsonl";

    private readonly TimeProvider _time = time;

    public static ConversationState Read(string directory) => ConversationLogs.Read(directory).State;

    /// <summary>
    /// Whether a turn is open that no process gives any longer, so that a pause does not wait for it. A process holds
    /// the folder for as long as it gives a turn. Writes nothing and takes no lock.
    /// </summary>
    /// <param name="state">The conversation in <paramref name="directory"/>, as read.</param>
    public static bool Abandoned(string directory, ConversationState state) =>
        state.OpenTurn is not null && TaskLock.Driver(directory) is null;

    /// <summary>Records something said to the agent. It is answered by the next turn. Returns its number in the log.</summary>
    /// <param name="about">The quoted passage the person asks about. The caller has checked it against its record.</param>
    /// <param name="tells">The id of the proposal or fork the line tells of, so that it is hidden with it.</param>
    /// <param name="wordedBy">Who worded the line, where <paramref name="from"/> does not say (<see cref="Said.WordedBy"/>).</param>
    public long Say(ConversationSettings settings, string from, string text, QuoteReference? about = null, string? tells = null, string? wordedBy = null)
    {
        if (from is not (ConversationState.Human or ConversationState.Salon))
        {
            throw new ArgumentException("Only the person and salon say things to a conversation's agent.", nameof(from));
        }

        Directory.CreateDirectory(settings.Directory);
        return Append(Store(settings.Directory), new Said { From = from, Text = text, About = about, Tells = tells, WordedBy = wordedBy }).LastSeq;
    }

    /// <summary>Records a line that salon words itself, marked as the same words given as a string would be.</summary>
    public long Say(ConversationSettings settings, string from, StatusLine line, QuoteReference? about = null, string? tells = null, string? wordedBy = null) =>
        Say(settings, from, line.Text, about, tells, wordedBy);

    /// <summary>
    /// Records the person's words sent from a draft, marked with its id, under the log's lock. False, with nothing written,
    /// where the log already holds the id.
    /// </summary>
    public bool SayDrafted(ConversationSettings settings, string text, DraftActs.Send draft)
    {
        Directory.CreateDirectory(settings.Directory);
        var store = Store(settings.Directory);
        using var held = HoldLog(settings.Directory);
        var heard = ConversationLogs.ReadToAppend(settings.Directory);
        if (heard.Drafts.Contains(draft.Id))
        {
            return false;
        }

        Stamp(store, heard.Numbering, new Said { From = ConversationState.Human, Text = text, Draft = draft.Id, Edited = draft.Edited });
        return true;
    }

    /// <summary>Whether the conversation in <paramref name="directory"/> holds words sent from the draft <paramref name="id"/>.</summary>
    public static bool HoldsDraft(string directory, string id) => ConversationLogs.Read(directory).Drafts.Contains(id);

    /// <summary>
    /// Records that a turn was due and could not be given, by one that never held the conversation's turn. Nothing is
    /// recorded where a hand-over is asked for and the turn is held with none open in the log, as before a turn opens and
    /// before the one that asks for the note again: the refusal would end a request that the holder has.
    /// </summary>
    public void Refuse(ConversationSettings settings, string why)
    {
        Directory.CreateDirectory(settings.Directory);
        var store = Store(settings.Directory);
        using var held = HoldLog(settings.Directory);
        var state = ConversationLogs.ReadToAppend(settings.Directory).Numbering;
        if (state is { HandoverRequest: not null, OpenTurn: null } && TaskLock.Driver(settings.Directory) is not null)
        {
            return;
        }

        var refused = Stamp(store, state, new TurnRefused { Problem = why });
        // The fold keeps a request through a refusal while the log has an open turn, even one whose process died.
        if (state.HandoverRequest is not null && Abandoned(settings.Directory, state))
        {
            Stamp(store, state.Apply(refused), new HandoverUnmade { Why = why });
        }
    }

    /// <summary>Writes into the conversation's log something that is not a thing said: what the agent proposed, or what became of it.</summary>
    public void Record(ConversationSettings settings, TaskEvent e)
    {
        if (e is Said or TurnStarted or TurnFinished or TurnRefused or TurnUsage or TurnModelsReported or TurnCompressed or SessionLost or ActNudged)
        {
            throw new ArgumentException("What is said, and the events of a turn, are written by the conversation itself.", nameof(e));
        }

        Directory.CreateDirectory(settings.Directory);
        Append(Store(settings.Directory), e);
    }

    /// <summary>The same act, of a line that salon words itself.</summary>
    // `say` is required: optional in both forms, a call that omits it would name neither.
    public bool RecordIf(ConversationSettings settings, Func<ConversationState, bool> holds, TaskEvent e, (string From, StatusLine Line) say, bool owed = false) =>
        RecordIf(settings, holds, e, (say.From, say.Line.Text), owed);

    /// <summary>
    /// Writes <paramref name="e"/>, and then what <paramref name="say"/> says if it is given, as one act under the log's
    /// lock, but only where <paramref name="holds"/> is true of the log as it is under that lock. False, with nothing
    /// written, where it is not: another process settled the matter first.
    /// </summary>
    /// <param name="say">What is said is salon's wording, so a line recorded as the person's is marked as worded by salon.</param>
    /// <param name="owed">What is said is also recorded under an <see cref="Escalations.HeldKeys"/> key, so that the server gives a turn on it.</param>
    public bool RecordIf(ConversationSettings settings, Func<ConversationState, bool> holds, TaskEvent e, (string From, string Text)? say = null, bool owed = false)
    {
        if (e is Said or TurnStarted or TurnFinished or TurnRefused or TurnUsage or TurnModelsReported or TurnCompressed or SessionLost or ActNudged)
        {
            throw new ArgumentException("What is said, and the events of a turn, are written by the conversation itself.", nameof(e));
        }

        if (say is { From: not (ConversationState.Human or ConversationState.Salon) })
        {
            throw new ArgumentException("Only the person and salon say things to a conversation's agent.", nameof(say));
        }

        Directory.CreateDirectory(settings.Directory);
        var store = Store(settings.Directory);
        using var held = HoldLog(settings.Directory);
        var state = ConversationLogs.ReadToAppend(settings.Directory).Numbering;
        if (!holds(state))
        {
            return false;
        }

        state = state.Apply(Stamp(store, state, e));
        if (say is { } line)
        {
            var said = Stamp(store, state, new Said { From = line.From, Text = line.Text, Tells = (e as ForkAnswered)?.Id ?? (e as ForkWithdrawn)?.Id ?? (e as ForkReleased)?.Id, WordedBy = line.From == ConversationState.Human ? ConversationState.Salon : null });
            if (owed)
            {
                Stamp(store, state.Apply(said), new OwnerTold { Key = $"{Escalations.HeldKeys}{said.Seq}", Line = said.Seq });
            }
        }

        return true;
    }

    private TaskEvent Stamp(EventStore store, ConversationState state, TaskEvent e)
    {
        var stamped = e with { Seq = state.LastSeq + 1, At = _time.GetUtcNow() };
        store.Append(stamped);
        return stamped;
    }

    /// <summary>
    /// The agent's call of <see cref="AgentReports.Tool"/> in the turn under way: kept in the log as the report of
    /// the message it belongs to, or refused with why. A report is given as an author gives it: findings and a verdict.
    /// </summary>
    public ToolCallResult Report(ConversationSettings settings, IReadOnlyList<string> given)
    {
        var (findings, verdict, why) = AgentReports.Sent(given, author: true);
        if (findings is null || verdict is null)
        {
            return new ToolCallResult($"Refused: {why}", null, Refused: true);
        }

        if (AgentReports.Choosing(given).Chosen is not [])
        {
            return new ToolCallResult("Refused: A conversation has no `look`, so it has no picture to show. Send the report without `show`.", null, Refused: true);
        }

        if (Read(settings.Directory).OpenTurn is not { } turn)
        {
            return new ToolCallResult("Refused: No turn is under way.", null, Refused: true);
        }

        // A conversation has no task or plan to draw an act for, so none is kept.
        Record(settings, new MessageReported { Turn = turn, Verdict = verdict.Value, Findings = findings });
        return new ToolCallResult(
            given.Count > 2 && !string.IsNullOrWhiteSpace(given[2])
                ? "Kept as the report of your message, without the suggested act: a conversation has none to draw it as. Say in the message what you would have the person do."
                : "Kept as the report of your message. Calling again replaces it.",
            0);
    }

    /// <summary>
    /// Gives the agent one turn on whatever has been said to it and not yet answered. False, with no turn given,
    /// unless the person has said something, or <paramref name="wakes"/> says salon has something that cannot
    /// wait (an escalation of a task the Desk dispatched): what else salon alone has to tell waits until the person speaks.
    /// Throws <see cref="SalonSetupException"/> with <see cref="SetupError.TaskBusy"/> when a turn is already
    /// under way in another process.
    /// </summary>
    /// <param name="first">
    /// Done once the turn is this process's alone and is certain to be given, before the agent is told
    /// anything: where salon says what it has to tell.
    /// </param>
    /// <param name="needsAct">
    /// Asked with <paramref name="wakes"/>, before <paramref name="first"/>: why salon gives this turn on its own word, one of
    /// <see cref="ActCauses"/>, or null. A turn so caused that ends well with no way for the person to act is warned of once,
    /// and given one more turn in the same call.
    /// </param>
    /// <param name="subject">
    /// Asked with <paramref name="needsAct"/>: the address of the task or plan this turn is about, or null. It is written on the
    /// turn and its follow-up, and is no cause: a turn with a subject and no cause is never warned of.
    /// </param>
    /// <param name="refusal">Asked once a turn is due: why none may be given now, or null. A turn refused is recorded with the reason.</param>
    /// <param name="prepare">
    /// Done once a turn is certain to be given, while it is this process's alone: makes what the turn needs, such as
    /// the folder the agent reads, and what it returns is disposed of when the turn is over, however it ended. Where
    /// it throws, no turn is given, and the turn is recorded as refused with the exception's message.
    /// </param>
    public async Task<bool> RunTurnAsync(ConversationSettings settings, IStepTools? tools = null, CancellationToken cancellationToken = default, Action? first = null, Func<string?>? refusal = null, Func<bool>? wakes = null, Func<IDisposable>? prepare = null, Func<string?>? needsAct = null, Func<string?>? subject = null)
    {
        var conversations = provider as IConversationProvider;
        var holds = conversations is not null && provider!.Capabilities.HasFlag(ProviderCapabilities.Resume);

        // Before anything is recorded for the turn, so that what the person said is kept as said and nothing is closed or refused first.
        if (provider is not null && !holds)
        {
            throw Unable();
        }

        Directory.CreateDirectory(settings.Directory);
        using var held = HoldTurn(settings.Directory);
        var store = Store(settings.Directory);
        var state = Read(settings.Directory);

        // A turn that was cut off never finished: it is closed as failed, and what it was told of is still to be answered.
        if (state.OpenTurn is { } cutOff)
        {
            // One an abort set out to end, and could not record as cut, did not fail.
            var aborted = TaskLock.Aborting(settings.Directory);
            state = Append(store, new TurnFinished { Turn = cutOff, Succeeded = false, Aborted = aborted, Problem = aborted ? "" : "The turn was cut off before it finished." });
        }

        TaskLock.ForgetAborting(settings.Directory);

        // Ahead of everything that could record a refusal, which would end what the agent was told as a failed turn does.
        if (state.HeldAtLimit(_time.GetUtcNow()))
        {
            // A request for a hand-over lasts one turn, so one that can be given none ends here.
            if (state.HandoverRequest is not null)
            {
                Append(store, new HandoverUnmade { Why = "The provider's usage limit is reached." });
            }

            return false;
        }

        // Only the person gives a turn, unless the caller names something salon alone has to tell that cannot wait.
        // A question kept from this checkout asks for none.
        var asked = state.ToldTo(settings.Checkout?.Invoke()).Asked || state.HandoverRequest is not null;
        if (!asked && !(wakes?.Invoke() ?? false))
        {
            return false;
        }

        // Before first, which tells the Desk of the escalation and so changes what the cause is judged by.
        var cause = asked ? null : needsAct?.Invoke();
        var about = asked ? null : subject?.Invoke();

        // A turn is told of something said, so a wake with nothing yet said is for first to say.
        if (!asked && first is null)
        {
            return false;
        }

        if (refusal?.Invoke() is { } why)
        {
            Append(store, new TurnRefused { Problem = why });
            return false;
        }

        // A host without a provider only records what is refused: a caller that has none gives a refusal.
        if (!holds)
        {
            throw Unable();
        }

        first?.Invoke();
        var due = Read(settings.Directory).ToldTo(settings.Checkout?.Invoke());
        if (!due.Pending.Any() && due.HandoverRequest is null)
        {
            return false;
        }

        IDisposable? prepared;
        try
        {
            prepared = prepare?.Invoke();
        }
        catch (Exception e) when (e is not OperationCanceledException)
        {
            // Recorded as any refusal is, so that nothing waits on a turn that cannot be given.
            Append(store, new TurnRefused { Problem = e.Message });
            return false;
        }

        // Disposed of before the turn is let go of, which is declared above and so ends after.
        using var ready = prepared;
        var succeeded = await TurnAsync(conversations!, settings, store, tools, cause, about, cancellationToken, givenAgain: true);

        // A request whose session cannot be resumed has ended, and with nothing said there is no turn to give.
        if (succeeded is null)
        {
            return false;
        }

        // A session the provider had lost says nothing; the turn is given again to a new one, once.
        if (succeeded is false && Read(settings.Directory) is { SessionId: null, Limited: null })
        {
            succeeded = await TurnAsync(conversations!, settings, store, tools, cause, about, cancellationToken);
        }

        // A turn of a request that ended well with no note is followed by one more, in the same session.
        if (succeeded is true && Read(settings.Directory) is { HandoverRequest: { Turn: { } taken, Again: false }, Turns: var last } && taken == last)
        {
            await TurnAsync(conversations!, settings, store, tools, null, null, cancellationToken);
        }

        // The warning is written after ActNudged, so that a rerun after a crash between them does not warn twice.
        // Only the turn just given is warned of, and its follow-up is not followed up.
        if (succeeded is true && Read(settings.Directory) is { ActGap: { } gap, Turns: var given } && gap.Turn == given)
        {
            Append(store, new ActNudged { Turn = given, FollowUp = given + 1 });
            Append(store, new Said { From = ConversationState.Salon, Text = Desk.ActWarning() });
            await TurnAsync(conversations!, settings, store, tools, ActCauses.Nudge, about, cancellationToken);
        }

        return true;
    }

    private SalonSetupException Unable() => new(
        SetupError.ConfigInvalid,
        $"The provider '{provider?.Name ?? "none"}' cannot hold a conversation."
            + (thatHold is { Count: > 0 } ? $" The registered providers that can are {string.Join(", ", thatHold)}." : ""));

    /// <summary>
    /// Records that an abort cut the turn under way, once the process that gave it is gone. False where no turn was
    /// under way.
    /// </summary>
    /// <param name="wakes">
    /// Records what still waits as held by a pause, for a Desk: the turn that was cut may have been its only reason
    /// for one, as the word of the person's or the report of a task is.
    /// </param>
    /// <exception cref="SalonSetupException">A process holds the conversation.</exception>
    public bool Cut(string directory, bool wakes = false)
    {
        using var held = HoldTurn(directory);
        var store = Store(directory);
        if (Read(directory).OpenTurn is not { } turn)
        {
            return false;
        }

        var state = Append(store, new TurnFinished { Turn = turn, Succeeded = false, Aborted = true });
        if (wakes && state.Pending.LastOrDefault() is { } waiting && !state.Told.ContainsKey($"{Escalations.HeldKeys}{waiting.Seq}"))
        {
            Append(store, new OwnerTold { Key = $"{Escalations.HeldKeys}{waiting.Seq}", Line = waiting.Seq });
        }

        return true;
    }

    /// <summary>One turn: whether it ended well, or null where the only reason for it was a request that ended without one.</summary>
    /// <param name="givenAgain">The caller gives the turn again at once where this one fails having lost its session.</param>
    private async Task<bool?> TurnAsync(IConversationProvider conversations, ConversationSettings settings, EventStore store, IStepTools? tools, string? cause, string? subject, CancellationToken cancellationToken, bool givenAgain = false)
    {
        var state = Read(settings.Directory);

        // A session is the provider's own: where the role's provider is another, a new one begins there, as after a lost session.
        if (state.SessionId is { } held && state.SessionProvider.Length > 0 && state.SessionProvider != provider!.Name)
        {
            state = Append(store, new SessionLost { SessionId = held, MovedTo = provider.Name });
        }

        var checkout = settings.Checkout?.Invoke();
        var told = state.ToldTo(checkout);

        // Only the session in being is asked for a note: not one that would begin now.
        if (told.HandoverRequest is not null && told.SessionId is null)
        {
            state = Append(store, new HandoverUnmade
            {
                Why = state.SessionId is null
                    ? "The agent has no session to write a note from."
                    : "The session was told of another checkout's quotation, so it could not be resumed.",
            });
            told = state.ToldTo(checkout);
        }

        var handover = told.HandoverRequest;

        // The key may have gone to another checkout since the turn was found due, as between a lost session and its retry.
        if (!told.Pending.Any() && handover is null)
        {
            return null;
        }

        if (settings.RenewsWhere?.Invoke(told) == false)
        {
            settings = settings with { RenewFrom = null, SaidAndDecided = false };
        }

        // A session the provider no longer keeps is paid for whole, so that a large one costs more than a new one.
        // A request is for what that session holds, so its turn resumes it whatever it costs.
        if (handover is null && told.SessionId is { } old && settings.RenewFrom is { } size && state.SessionTokens >= size
            && state.KeptFor is { } kept && _time.GetUtcNow() - state.UsedAt > kept)
        {
            state = Append(store, new SessionLost { SessionId = old, ForAge = true });
            told = state.ToldTo(checkout);
        }

        var first = told.SessionId is null;
        var session = told.SessionId ?? Guid.NewGuid().ToString();
        var turn = state.Turns + 1;
        var mark = TextMarks.OfAsWritten(settings.Standing);
        var message = told.Message(first, settings.Standing, again: told.StandingMark != mark, aside: handover?.Turn is null ? settings.Aside?.Invoke(told) : null, opening: first ? settings.Opening?.Invoke(told) : null, evidence: settings.Evidence, saidAndDecided: settings.SaidAndDecided);
        // A request may have nothing said with it: the turn is then told of nothing past what is answered.
        var upTo = told.Pending.LastOrDefault()?.Seq ?? state.AnsweredUpTo;
        var withheld = state.Pending.Where(l => l.Seq <= upTo && l.Checkout is not null && l.Checkout != checkout).Select(l => l.Seq).ToList();
        state = Append(store, new TurnStarted
        {
            Turn = turn,
            SessionId = session,
            Fresh = first,
            UpTo = upTo,
            Standing = mark,
            Provider = provider!.Name,
            Model = settings.Model,
            Effort = settings.Effort,
            Quoting = told.TellsQuotation(first, settings.SaidAndDecided, settings.TellsStillWaiting) ? checkout : null,
            Withheld = withheld.Count > 0 ? withheld : null,
            Cause = cause,
            Subject = subject,
            Handover = handover?.Seq,
        });
        var began = state.OpenSince!.Value;

        ToolEndpoint? endpoint = null;
        var problem = "The provider ended the turn without saying how it went.";
        var succeeded = false;
        ProviderLimit? limit = null;
        try
        {
            endpoint = tools is { Names.Count: > 0 } && provider!.Capabilities.HasFlag(ProviderCapabilities.AcceptsToolServer)
                ? toolServer?.Register(tools)
                : null;
            var request = new TurnRequest
            {
                SessionId = session,
                First = first,
                Message = message,
                Model = settings.Model,
                Effort = settings.Effort,
                WorkingDirectory = settings.WorkingDirectory,
                HomeDirectory = Path.GetFullPath(settings.Directory),
                CompressAt = settings.CompressAt,
                Tools = tools is { Names.Count: > 0 } ? tools : null,
                ToolEndpoint = endpoint,
            };
            await foreach (var e in conversations.RunTurnAsync(request, cancellationToken))
            {
                switch (e)
                {
                    case AgentText text:
                        state = Append(store, new Said { From = ConversationState.Agent, Text = text.Text });
                        break;
                    case AgentUsage usage:
                        state = Append(store, new TurnUsage { Turn = turn, InputTokens = usage.InputTokens, OutputTokens = usage.OutputTokens, CachedInputTokens = usage.CachedInputTokens, SessionTokens = usage.SessionTokens, KeptFor = usage.KeptFor, FirstCallFresh = usage.FirstCallFresh });
                        break;
                    case AgentModels ran:
                        state = Append(store, new TurnModelsReported { Turn = turn, Models = ran.Models });
                        break;
                    case AgentToolCall call:
                        state = Append(store, new TurnToolCall { Turn = turn, Name = call.Name, Input = call.Input });
                        break;
                    case AgentSessionCompressed compressed:
                        state = Append(store, new TurnCompressed { Turn = turn, TokensBefore = compressed.TokensBefore, Requested = compressed.Trigger == CompressionTrigger.Requested });
                        break;
                    case AgentSessionLost:
                        state = Append(store, new SessionLost { SessionId = session });
                        break;
                    case AgentFinished finished:
                        limit = finished.Limit;
                        (succeeded, problem) = (finished.Succeeded, finished.Succeeded ? "" : finished.Result.Trim() is { Length: > 0 } why ? why : "The turn failed, and the provider did not say why.");
                        break;
                }
            }
        }
        catch (OperationCanceledException)
        {
            Append(store, new TurnFinished { Turn = turn, Succeeded = false, Problem = "The turn was stopped before it finished." });
            throw;
        }
        catch (Exception e)
        {
            (succeeded, problem) = (false, e.Message);
        }
        finally
        {
            if (endpoint is not null)
            {
                toolServer?.Unregister(endpoint);
            }
        }

        Append(store, new TurnFinished
        {
            Turn = turn,
            Succeeded = succeeded,
            Problem = problem,
            AtLimit = limit is not null,
            Until = limit?.ResetsAt,
            GivenAgain = givenAgain && !succeeded && limit is null && state.SessionId is null && state.ToldTo(checkout).Pending.Any(),
        });
        if (succeeded && limit is null)
        {
            try
            {
                settings.TurnSucceeded?.Invoke(turn, began);
            }
            catch (Exception)
            {
                // The turn is over and on record, and what may follow it is still to be given.
            }
        }

        return succeeded;
    }

    /// <summary>
    /// Appends one event with the next number. Another process may be appending to the same log, as when the
    /// person says something while a turn runs, so the number is taken from the log itself, under a lock held
    /// only for the append.
    /// </summary>
    private ConversationState Append(EventStore store, TaskEvent e)
    {
        var directory = Path.GetDirectoryName(store.Path)!;
        using var held = HoldLog(directory);
        var state = ConversationLogs.ReadToAppend(directory).Numbering;
        return state.Apply(Stamp(store, state, e));
    }

    private static TaskLock HoldTurn(string directory)
    {
        try
        {
            return TaskLock.Take(directory, "conversation");
        }
        catch (SalonSetupException e) when (e.Error == SetupError.TaskBusy)
        {
            throw new SalonSetupException(SetupError.TaskBusy, "This conversation's agent is already taking a turn. What was said will be answered by its next one.");
        }
    }

    private static FileStream HoldLog(string directory)
    {
        var path = Path.Combine(directory, "log.lock");
        var since = System.Diagnostics.Stopwatch.StartNew();
        while (true)
        {
            try
            {
                return new FileStream(path, FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None);
            }
            catch (IOException) when (since.Elapsed < LogWait)
            {
                Thread.Sleep(20);
            }
            catch (IOException)
            {
                throw new SalonSetupException(SetupError.TaskBusy, $"The conversation's log in {directory} is held by another process and could not be written to.");
            }
        }
    }

    /// <summary>How long an append waits for another process that is appending.</summary>
    internal static readonly TimeSpan LogWait = TimeSpan.FromSeconds(10);

    private static EventStore Store(string directory) => new(Path.Combine(directory, LogFile));
}
