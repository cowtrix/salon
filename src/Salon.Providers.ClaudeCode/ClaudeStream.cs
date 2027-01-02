using System.Globalization;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace Salon.Providers.ClaudeCode;

/// <summary>How the process ended, as far as the stream cannot say.</summary>
public sealed record ProcessEnd(int? ExitCode, string ErrorOutput = "", TimeSpan? TimedOutAfter = null);

/// <summary>
/// Turns the lines of a stream-json session into provider events. Reads no files and starts nothing,
/// so the same lines at the same time always give the same events.
/// </summary>
/// <param name="workingDirectory">Where the agent works: a file it changes is named relative to this.</param>
/// <param name="verdict">Whether the session is to end in a verdict, as a Verify step's does.</param>
/// <param name="clock">What the time a usage limit resets is read against.</param>
public sealed partial class ClaudeStream(string workingDirectory, bool verdict, TimeProvider clock)
{
    private const int ErrorTail = 2_000;
    private const int WrittenTail = 8_000;
    private static readonly TimeSpan JustPassed = TimeSpan.FromMinutes(10);

    /// <summary>What the harness says of a session it was asked to continue and does not have.</summary>
    private const string NoSuchSession = "No conversation found with session ID";

    /// <summary>
    /// The harness's own line for a usage limit, which is the whole line: text that only mentions a limit is none. After
    /// the limit a separator may follow with the reset, or with other words that name none.
    /// </summary>
    [GeneratedRegex(@"^\s*You(?:'|’)ve hit your (?:[\w-]+ ){0,3}limit(?:\s*[·∙•|-]\s*(?:resets\s+(?<reset>[^\r\n]+?)|[^\r\n]+?))?\s*\r?$", RegexOptions.Multiline | RegexOptions.CultureInvariant)]
    private static partial Regex LimitLine();

    /// <summary>
    /// A time of day with no date. A zone in brackets may follow it, then the end or a separator with more words. The
    /// zone is matched whole, so a hyphen inside its brackets is not a separator.
    /// </summary>
    [GeneratedRegex(@"^(?<hour>1[0-2]|0?[1-9])(?::(?<minute>[0-5]\d))?\s*(?<half>[ap]m)(?:\s*\((?<zone>[^()]+)\))?(?:\s*[·∙•|-]\s*.*)?$", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex ResetTime();

    public ClaudeStream(StepRequest request, TimeProvider clock)
        : this(request.WorkingDirectory, request.Kind == AgentStepKind.Verify, clock)
    {
    }

    private static readonly string[] FileTools = ["Edit", "Write", "MultiEdit", "NotebookEdit"];

    private JsonElement? _result;
    private long _sessionTokens;

    // Of the session's own calls only, as what a subagent writes is not in the session.
    private TimeSpan? _keptFor;
    private long? _firstCallFresh;

    // The session's model as its start named it, then any other its result counts use by.
    private readonly List<string> _models = [];

    // What the session's own agent wrote as text, a subagent's left out. Null where no verdict is to read it.
    private readonly WrittenEnd? _written = verdict ? new(WrittenTail) : null;

    // A model call comes on one line for each of its content blocks, each with the call's id and its usage.
    private readonly Dictionary<string, (long Input, long Written, long Read, long Output, long? FiveMinutes, long? Hour)> _calls = new(StringComparer.Ordinal);

    /// <summary>How many characters of the agent's text are held.</summary>
    internal int HeldCharacters => _written?.Length ?? 0;

    /// <summary>Events for one line. A line that is not a JSON object, or is of a kind not known here, gives none.</summary>
    public IReadOnlyList<AgentEvent> Read(string line)
    {
        JsonElement root;
        try
        {
            using var document = JsonDocument.Parse(line);
            root = document.RootElement.Clone();
        }
        catch (JsonException)
        {
            return [];
        }

        if (root.ValueKind != JsonValueKind.Object)
        {
            return [];
        }

        switch (Text(root, "type"))
        {
            case "assistant":
                return Assistant(root);
            case "system" when Text(root, "subtype") == "compact_boundary":
                var metadata = root.TryGetProperty("compact_metadata", out var m) && m.ValueKind == JsonValueKind.Object ? m : default;
                var trigger = Text(metadata, "trigger") == "manual" ? CompressionTrigger.Requested : CompressionTrigger.Auto;
                _sessionTokens = 0;
                long? after = metadata.ValueKind == JsonValueKind.Object && metadata.TryGetProperty("post_tokens", out _) ? Number(metadata, "post_tokens") : null;
                return [new AgentSessionCompressed(trigger, Number(metadata, "pre_tokens"), after)];
            case "system" when Text(root, "subtype") == "init":
                Ran(Text(root, "model"));
                return Text(root, "claude_code_version") is { Length: > 0 } version ? [new AgentProviderVersion(version)] : [];
            case "result":
                _result = root;
                if (root.TryGetProperty("modelUsage", out var used) && used.ValueKind == JsonValueKind.Object)
                {
                    foreach (var model in used.EnumerateObject())
                    {
                        Ran(model.Name);
                    }
                }

                return [];
            default:
                return [];
        }
    }

    private void Ran(string model)
    {
        if (model.Length > 0 && !_models.Contains(model))
        {
            _models.Add(model);
        }
    }

    /// <summary>
    /// The closing events: the models reported, usage, then the step's outcome. The usage is the result's; where the session gave none, it
    /// is what its model calls gave, which is a lower bound.
    /// </summary>
    public IReadOnlyList<AgentEvent> Finish(ProcessEnd end)
    {
        var events = new List<AgentEvent>();
        if (_models.Count > 0)
        {
            events.Add(new AgentModels([.. _models]));
        }

        if (_result is { } result && result.TryGetProperty("usage", out var usage) && usage.ValueKind == JsonValueKind.Object)
        {
            var cached = Number(usage, "cache_read_input_tokens");
            var writes = Writes(usage);
            events.Add(new AgentUsage(
                Number(usage, "input_tokens") + Number(usage, "cache_creation_input_tokens") + cached,
                Number(usage, "output_tokens"),
                cached,
                _sessionTokens,
                KeptFor: _keptFor,
                FirstCallFresh: _firstCallFresh,
                FiveMinuteWriteTokens: writes?.FiveMinutes,
                HourWriteTokens: writes?.Hour,
                Totals: Totals(result)));
        }
        else if (_calls.Count > 0)
        {
            var read = _calls.Values.Sum(c => c.Read);

            // One call that wrote without saying for how long leaves the whole run's counts unknown.
            var told = _calls.Values.Any(c => c.FiveMinutes is not null) && !_calls.Values.Any(c => c.FiveMinutes is null && c.Written > 0);
            events.Add(new AgentUsage(
                _calls.Values.Sum(c => c.Input + c.Written) + read,
                _calls.Values.Sum(c => c.Output),
                read,
                _sessionTokens,
                AtLeast: true,
                KeptFor: _keptFor,
                FirstCallFresh: _firstCallFresh,
                FiveMinuteWriteTokens: told ? _calls.Values.Sum(c => c.FiveMinutes) : null,
                HourWriteTokens: told ? _calls.Values.Sum(c => c.Hour) : null));
        }

        if (_result is { } ended && ended.TryGetProperty("errors", out var errors) && errors.ValueKind == JsonValueKind.Array
            && errors.EnumerateArray().Any(e => e.ValueKind == JsonValueKind.String && e.GetString()!.Contains(NoSuchSession, StringComparison.Ordinal)))
        {
            events.Add(new AgentSessionLost());
        }

        events.Add(Outcome(end));
        return events;
    }

    // modelUsage adds up over the whole session, unlike the line's usage, which is this run's alone.
    private static AgentSessionTotals? Totals(JsonElement result)
    {
        if (!result.TryGetProperty("modelUsage", out var used) || used.ValueKind != JsonValueKind.Object)
        {
            return null;
        }

        var models = used.EnumerateObject().Select(m => m.Value).Where(m => m.ValueKind == JsonValueKind.Object).ToArray();
        return models.Length == 0
            ? null
            : new AgentSessionTotals(
                models.Sum(m => Number(m, "inputTokens")),
                models.Sum(m => Number(m, "cacheCreationInputTokens")),
                models.Sum(m => Number(m, "cacheReadInputTokens")),
                models.Sum(m => Number(m, "outputTokens")));
    }

    private AgentFinished Outcome(ProcessEnd end)
    {
        if (end.TimedOutAfter is { } limit)
        {
            return Failed($"claude was stopped after {limit.TotalMinutes:0.##} minutes without finishing.", timedOut: true);
        }

        var succeeded = end.ExitCode == 0 && _result is { } said
            && said.TryGetProperty("is_error", out var flag) && flag.ValueKind == JsonValueKind.False;
        if (!succeeded && Limit(end) is { } reached)
        {
            return reached;
        }

        if (_result is not { } result)
        {
            // With no result and no stop of salon's, only the error stream says why.
            return Failed($"claude ended without a result (exit code {end.ExitCode}).{ErrorStreamEnd(end.ErrorOutput)}");
        }

        if (end.ExitCode != 0)
        {
            return Failed($"claude exited with code {end.ExitCode}. {Text(result, "result")}".Trim());
        }

        if (!result.TryGetProperty("is_error", out var isError) || isError.ValueKind != JsonValueKind.False)
        {
            return Failed($"claude reported an error ({Text(result, "subtype")}). {Text(result, "result")}".Trim());
        }

        return _written is { } written ? Verdict(result, written) : new AgentFinished(Text(result, "result"), Succeeded: true);
    }

    // Which of these carries the line on a real limit ending is not known, so each is read.
    private AgentFinished? Limit(ProcessEnd end)
    {
        var texts = new List<string>();
        if (_result is { } result)
        {
            texts.Add(Text(result, "result"));
            if (result.TryGetProperty("errors", out var errors) && errors.ValueKind == JsonValueKind.Array)
            {
                texts.AddRange(errors.EnumerateArray().Where(e => e.ValueKind == JsonValueKind.String).Select(e => e.GetString()!));
            }
        }

        texts.Add(end.ErrorOutput);
        foreach (var text in texts)
        {
            if (LimitLine().Match(text) is { Success: true } line)
            {
                return new AgentFinished(line.Value.Trim(), Succeeded: false, Limit: new ProviderLimit(NextReset(line.Groups["reset"].Value)), NoAnswer: true);
            }
        }

        return null;
    }

    /// <summary>
    /// The next time the clock shows what the reset names, or the last one where that passed at most
    /// <see cref="JustPassed"/> ago, as a reset does while the session ends. Null where no time of day can be read.
    /// </summary>
    private DateTimeOffset? NextReset(string reset)
    {
        if (ResetTime().Match(reset.Trim()) is not { Success: true } read)
        {
            return null;
        }

        // With InvariantGlobalization, Windows finds no zone by the IANA id the harness names, nor converts one. The
        // harness names the zone of the machine it runs on, so that one stands in; a time there beats none, which
        // would leave the task stopped.
        var zone = read.Groups["zone"] is { Success: true } named && TimeZoneInfo.TryFindSystemTimeZoneById(named.Value.Trim(), out var found)
            ? found
            : clock.LocalTimeZone;
        var hour = int.Parse(read.Groups["hour"].Value, CultureInfo.InvariantCulture) % 12
            + (read.Groups["half"].Value.Equals("pm", StringComparison.OrdinalIgnoreCase) ? 12 : 0);
        var minute = read.Groups["minute"] is { Success: true } m ? int.Parse(m.Value, CultureInfo.InvariantCulture) : 0;
        var now = TimeZoneInfo.ConvertTime(clock.GetUtcNow(), zone);
        // Counted from a little back, so that one just passed is kept, over midnight too.
        var earliest = now.DateTime - JustPassed;
        var at = earliest.Date.AddHours(hour).AddMinutes(minute);
        if (at < earliest)
        {
            at = at.AddDays(1);
        }

        // A time the clocks skip over that night is taken an hour on.
        if (zone.IsInvalidTime(at))
        {
            at = at.AddHours(1);
        }

        return new DateTimeOffset(at, zone.GetUtcOffset(at));
    }

    // The findings come by a tool, and salon puts them in the result's place. What is given here is what a review
    // that sent none leaves: for a failed one, what its agent wrote, so the author is not left with nothing.
    private static AgentFinished Verdict(JsonElement result, WrittenEnd written)
    {
        if (!result.TryGetProperty("structured_output", out var output) || output.ValueKind != JsonValueKind.Object
            || Text(output, "verdict") is not ("pass" or "fail"))
        {
            return new AgentFinished("The verdict was missing or malformed, which counts as a fail.", Succeeded: false, NoAnswer: true);
        }

        var passed = Text(output, "verdict") == "pass";
        var left = written.ToString();
        return new AgentFinished(passed ? "pass" : left.Length > 0 ? left : "fail, with no findings given", passed);
    }

    private static string ErrorStreamEnd(string errorOutput)
    {
        var error = errorOutput.Trim();
        if (error.Length > ErrorTail)
        {
            error = error[^ErrorTail..];
        }

        return error.Length == 0 ? "" : $"\nThe provider's error stream ended:\n{error}";
    }

    private static AgentFinished Failed(string reason, bool timedOut = false) =>
        new(reason, Succeeded: false, TimedOut: timedOut, NoAnswer: true);

    private IReadOnlyList<AgentEvent> Assistant(JsonElement root)
    {
        if (!root.TryGetProperty("message", out var message) || message.ValueKind != JsonValueKind.Object
            || !message.TryGetProperty("content", out var content) || content.ValueKind != JsonValueKind.Array)
        {
            return [];
        }

        if (message.TryGetProperty("usage", out var usage) && usage.ValueKind == JsonValueKind.Object)
        {
            var (input, written, read) = (Number(usage, "input_tokens"), Number(usage, "cache_creation_input_tokens"), Number(usage, "cache_read_input_tokens"));

            // A subagent's calls are used tokens as any other. A call with no id cannot be told from a repeat, so it is left out.
            if (Text(message, "id") is { Length: > 0 } id)
            {
                var kept = _calls.GetValueOrDefault(id);
                var writes = Writes(usage);
                _calls[id] = (Math.Max(kept.Input, input), Math.Max(kept.Written, written), Math.Max(kept.Read, read), Math.Max(kept.Output, Number(usage, "output_tokens")),
                    Larger(kept.FiveMinutes, writes?.FiveMinutes), Larger(kept.Hour, writes?.Hour));
            }

            // A model call made for a subagent holds the subagent's session, not this one.
            if (!root.TryGetProperty("parent_tool_use_id", out var parent) || parent.ValueKind == JsonValueKind.Null)
            {
                _sessionTokens = input + written + read;

                // A message the harness writes itself, such as of an error, is no call and counts no tokens.
                if (input + written + read > 0)
                {
                    _firstCallFresh ??= input + written;
                }

                if (usage.TryGetProperty("cache_creation", out var creation) && WrittenFor(creation) is { } time && !(_keptFor <= time))
                {
                    _keptFor = time;
                }
            }
        }

        var own = !root.TryGetProperty("parent_tool_use_id", out var of) || of.ValueKind == JsonValueKind.Null;
        var events = new List<AgentEvent>();
        foreach (var block in content.EnumerateArray().Where(b => b.ValueKind == JsonValueKind.Object))
        {
            switch (Text(block, "type"))
            {
                case "text" when Text(block, "text") is { Length: > 0 } said:
                    events.Add(new AgentText(said));
                    if (own)
                    {
                        _written?.Add(said);
                    }

                    break;
                // Salon carries its own tools out and records each call itself.
                case "tool_use" when Text(block, "name").StartsWith(ClaudeCommand.SalonToolPrefix, StringComparison.Ordinal):
                    break;
                case "tool_use":
                    var name = Text(block, "name");
                    var input = block.TryGetProperty("input", out var i) ? i : default;
                    events.Add(new AgentToolCall(name, input.ValueKind == JsonValueKind.Undefined ? "" : input.GetRawText()));
                    if (FileTools.Contains(name) && Relative(Text(input, "file_path")) is { } path)
                    {
                        events.Add(new AgentFileChanged(path));
                    }

                    break;
            }
        }

        return events;
    }

    /// <summary>
    /// The tokens a usage says were written to the cache, to be kept five minutes and an hour; null where it does not say.
    /// With no <c>cache_creation</c>, only a total of zero says both.
    /// </summary>
    private static (long FiveMinutes, long Hour)? Writes(JsonElement usage) =>
        usage.TryGetProperty("cache_creation", out var writes) && writes.ValueKind == JsonValueKind.Object
            ? (Number(writes, "ephemeral_5m_input_tokens"), Number(writes, "ephemeral_1h_input_tokens"))
            : usage.TryGetProperty("cache_creation_input_tokens", out var total) && total.ValueKind == JsonValueKind.Number && total.TryGetInt64(out var written) && written == 0
                ? (0, 0)
                : null;

    private static long? Larger(long? one, long? other) => one is { } a && other is { } b ? Math.Max(a, b) : one ?? other;

    /// <summary>The shortest time a call's usage says it wrote anything for; null where it says it wrote nothing.</summary>
    private static TimeSpan? WrittenFor(JsonElement writes) =>
        Number(writes, "ephemeral_5m_input_tokens") > 0 ? TimeSpan.FromMinutes(5)
            : Number(writes, "ephemeral_1h_input_tokens") > 0 ? TimeSpan.FromHours(1)
            : null;

    /// <summary>
    /// The path relative to the working directory, with forward slashes, or null when it is outside it.
    /// A file elsewhere, such as in the scratch directory, is not a change to the repository.
    /// </summary>
    private string? Relative(string path)
    {
        var root = workingDirectory.Replace('\\', '/').TrimEnd('/') + "/";
        var normalized = path.Replace('\\', '/');
        if (normalized.Length == 0)
        {
            return null;
        }

        string relative;
        if (normalized.StartsWith(root, StringComparison.OrdinalIgnoreCase))
        {
            relative = normalized[root.Length..];
        }
        else if (normalized.StartsWith('/') || (normalized.Length >= 2 && normalized[1] == ':'))
        {
            return null;
        }
        else
        {
            relative = normalized;
        }

        var kept = new List<string>();
        foreach (var segment in relative.Split('/', StringSplitOptions.RemoveEmptyEntries))
        {
            if (segment == ".")
            {
                continue;
            }

            if (segment == "..")
            {
                if (kept.Count == 0)
                {
                    return null;
                }

                kept.RemoveAt(kept.Count - 1);
                continue;
            }

            kept.Add(segment);
        }

        return kept.Count == 0 ? null : string.Join('/', kept);
    }

    private static string Text(JsonElement element, string name) =>
        element.ValueKind == JsonValueKind.Object && element.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.String
            ? value.GetString()!
            : "";

    private static long Number(JsonElement element, string name) =>
        element.ValueKind == JsonValueKind.Object && element.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.Number && value.TryGetInt64(out var number)
            ? number
            : 0;

    /// <summary>
    /// The end of <c>string.Join("\n\n", blocks).Trim()</c> over the blocks added, at most <paramref name="most"/> characters of it,
    /// held in room that does not grow with what is added.
    /// </summary>
    private sealed class WrittenEnd(int most)
    {
        private readonly LastCharacters _text = new(most);

        // The whitespace since the text's last other character. It is part of the text only once another such character follows.
        private readonly LastCharacters _space = new(most);

        public int Length => _text.Length + _space.Length;

        public void Add(string block)
        {
            // Before the first block this leads the whole text, so it is dropped with the rest of what does.
            Append("\n\n");
            Append(block);
        }

        public override string ToString() => _text.ToString();

        private void Append(ReadOnlySpan<char> added)
        {
            var end = added.TrimEnd().Length;
            if (end > 0)
            {
                _text.Add(_space.Characters);
                _space.Clear();
                _text.Add(_text.Length == 0 ? added[..end].TrimStart() : added[..end]);
            }

            if (_text.Length > 0)
            {
                _space.Add(added[end..]);
            }
        }
    }

    /// <summary>The last characters added, copied, so that no string added is held.</summary>
    private sealed class LastCharacters(int most)
    {
        private readonly char[] _kept = new char[most];

        public int Length { get; private set; }

        public ReadOnlySpan<char> Characters => _kept.AsSpan(0, Length);

        public void Add(ReadOnlySpan<char> added)
        {
            added = added[Math.Max(0, added.Length - _kept.Length)..];
            var over = Math.Max(0, Length + added.Length - _kept.Length);
            Characters[over..].CopyTo(_kept);
            Length -= over;
            added.CopyTo(_kept.AsSpan(Length));
            Length += added.Length;
        }

        public void Clear() => Length = 0;

        public override string ToString() => new(Characters);
    }
}
