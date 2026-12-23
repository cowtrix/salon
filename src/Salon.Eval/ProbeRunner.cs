using Salon.Core;
using Salon.Providers;

namespace Salon.Eval;

/// <summary>What a run of probes is made with.</summary>
public sealed record ProbeSettings
{
    public required IAgentProvider Provider { get; init; }

    /// <summary>The concrete name of the model.</summary>
    public required string Model { get; init; }

    /// <summary>One of the neutral efforts, or null for the provider's default.</summary>
    public string? Effort { get; init; }

    /// <summary>The configuration whose weights tokens are counted with.</summary>
    public required SalonConfig Weights { get; init; }

    public required string CasesFolder { get; init; }

    /// <summary>The commit of salon that is run.</summary>
    public required string Commit { get; init; }

    public required bool Changed { get; init; }

    public ToolServing? Serving { get; init; }

    /// <summary>How long one probe may take.</summary>
    public TimeSpan Timeout { get; init; } = TimeSpan.FromMinutes(30);

    public required Func<DateTimeOffset> Now { get; init; }
}

/// <summary>One repeat of one case that a run still has to make.</summary>
public sealed record PlannedProbe(ProbeCase Case, int Repeat, EvalSource Source);

/// <param name="Tokens">The weighted tokens the repeats are thought to take.</param>
/// <param name="FromBaseline">How many of them are reckoned from the baseline's answers; the others at their case's limit.</param>
public sealed record Estimate(long Tokens, int Repeats, int FromBaseline);

/// <param name="Spent">The weighted tokens this run of the command used.</param>
/// <param name="NotStarted">The repeats that were not started.</param>
/// <param name="AtLimit">Whether it stopped because the provider's usage limit was reached.</param>
public sealed record ProbeRunEnd(long Spent, int NotStarted, bool AtLimit);

public static class Probes
{
    /// <summary>A reader that knows the kinds of probe. A new kind of case is added to it.</summary>
    public static CaseReader Reader() => new CaseReader()
        .Knowing<OwnerCase>("owner")
        .Knowing<DeskCase>("desk")
        .Knowing<SpecialistCase>("specialist")
        .Knowing<AuthorCase>("author")
        .Knowing<VerifyCase>("verify")
        .Knowing<ReviewCase>("review")
        .Knowing<TaskCase>("task");

    /// <summary>
    /// The repeats of the cases that the saved results do not hold. Each case is laid out once to take the mark of its
    /// text, so one that cannot be run throws <see cref="ProbeCaseException"/> here, before anything is spent.
    /// </summary>
    public static IReadOnlyList<PlannedProbe> Plan(ProbeSettings settings, IEnumerable<ProbeCase> cases, int repeats, IReadOnlyList<EvalResult> saved)
    {
        var planned = new List<PlannedProbe>();
        foreach (var probe in cases)
        {
            using var prepared = PreparedProbe.Of(probe, settings);
            var source = Source(settings, probe, prepared);
            planned.AddRange(Results.Missing(saved, probe.Name, source, repeats).Select(repeat => new PlannedProbe(probe, repeat, source)));
        }

        return planned;
    }

    /// <summary>
    /// Each repeat is reckoned at the mean of what the baseline's answers to its case took, on the same model and
    /// provider and from the same case file; where there are none, at the case's limit.
    /// </summary>
    public static Estimate EstimateOf(IReadOnlyList<PlannedProbe> planned, Baseline? baseline) =>
        EstimateOf([.. planned.Select(p => ((EvalCase)p.Case, p.Source))], baseline);

    internal static Estimate EstimateOf(IReadOnlyList<(EvalCase Case, EvalSource Source)> planned, Baseline? baseline)
    {
        decimal tokens = 0;
        var known = 0;
        foreach (var (made, source) in planned)
        {
            var pinned = baseline?.Results
                .Where(r => r.Case == made.Name && r.Outcome != EvalOutcome.Blocked && r.Source.CaseMark == source.CaseMark
                    && r.Source.Model == source.Model && r.Source.Provider == source.Provider
                    && r.Source.Effort == source.Effort)
                .Select(r => (decimal)r.Tokens)
                .ToList() ?? [];
            known += pinned.Count > 0 ? 1 : 0;
            tokens += pinned.Count > 0 ? pinned.Average() : made.Tokens;
        }

        return new Estimate((long)decimal.Ceiling(tokens), planned.Count, known);
    }

    /// <summary>
    /// Runs the repeats in order, giving each result as it ends. None is started once what this call has used reaches
    /// <paramref name="budget"/>, or once the provider says its limit is reached. The one under way is left to finish.
    /// </summary>
    public static Task<ProbeRunEnd> RunAsync(ProbeSettings settings, IReadOnlyList<PlannedProbe> planned, long budget, Action<EvalResult> ended, CancellationToken cancellationToken = default) =>
        UnderCapAsync(planned, budget, probe => OneAsync(settings, probe, cancellationToken), ended);

    internal static async Task<ProbeRunEnd> UnderCapAsync<T>(IReadOnlyList<T> planned, long budget, Func<T, Task<(EvalResult Result, bool AtLimit)>> one, Action<EvalResult> ended)
    {
        long spent = 0;
        for (var i = 0; i < planned.Count; i++)
        {
            if (spent >= budget)
            {
                return new ProbeRunEnd(spent, planned.Count - i, AtLimit: false);
            }

            var (result, atLimit) = await one(planned[i]);
            spent += result.Tokens;
            ended(result);
            if (atLimit)
            {
                return new ProbeRunEnd(spent, planned.Count - i - 1, AtLimit: true);
            }
        }

        return new ProbeRunEnd(spent, 0, AtLimit: false);
    }

    private static EvalSource Source(ProbeSettings settings, ProbeCase probe, PreparedProbe prepared) => new()
    {
        Commit = settings.Commit,
        Changed = settings.Changed,
        TextMark = prepared.TextMark,
        CaseMark = probe.Mark,
        Model = settings.Model,
        Provider = settings.Provider.Name,
        Effort = settings.Effort,
    };

    private static async Task<(EvalResult Result, bool AtLimit)> OneAsync(ProbeSettings settings, PlannedProbe planned, CancellationToken cancellationToken)
    {
        var probe = planned.Case;
        using var prepared = PreparedProbe.Of(probe, settings);
        var before = Snapshot(prepared.Working);
        long used = 0;
        // Each is a message the person reads, as ConversationHost records it.
        var messages = new List<string>();
        AgentFinished? finished = null;
        string? broke = null;
        ToolEndpoint? endpoint = null;
        using var deadline = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        // The provider holds the probe to its time; this is for one that does not.
        deadline.CancelAfter(settings.Timeout + TimeSpan.FromMinutes(1));
        try
        {
            if (prepared.Offered && settings.Provider.Capabilities.HasFlag(ProviderCapabilities.AcceptsToolServer))
            {
                endpoint = settings.Serving?.Register(prepared.Tools);
            }

            var tools = prepared.Offered ? prepared.Tools : null;
            var toolTimeout = TimeSpan.FromMinutes(1);
            var events = prepared.Step is { } step
                ? settings.Provider.RunStepAsync(step with { Tools = tools, ToolEndpoint = endpoint, ToolTimeout = toolTimeout }, deadline.Token)
                : ((IConversationProvider)settings.Provider).RunTurnAsync(
                    new TurnRequest
                    {
                        SessionId = Guid.NewGuid().ToString(),
                        First = true,
                        Message = prepared.Text,
                        Model = settings.Model,
                        Effort = settings.Effort,
                        WorkingDirectory = prepared.Working,
                        HomeDirectory = prepared.Home,
                        Timeout = settings.Timeout,
                        Tools = tools,
                        ToolEndpoint = endpoint,
                        ToolTimeout = toolTimeout,
                    },
                    deadline.Token);
            await foreach (var e in events.WithCancellation(deadline.Token))
            {
                switch (e)
                {
                    case AgentText text:
                        messages.Add(text.Text);
                        break;
                    case AgentUsage usage:
                        used += Spending.Uncached(usage.InputTokens, usage.CachedInputTokens) + usage.OutputTokens;
                        break;
                    case AgentFinished last:
                        finished = last;
                        break;
                }
            }
        }
        catch (Exception e) when (!cancellationToken.IsCancellationRequested)
        {
            broke = deadline.IsCancellationRequested ? "the probe ran past its time" : $"the provider failed: {e.Message}";
        }
        finally
        {
            if (endpoint is not null)
            {
                settings.Serving!.Unregister(endpoint);
            }
        }

        var unanswered = broke
            ?? (finished is null ? "the provider ended without a result"
                : finished.Limit is not null ? $"the provider's limit was reached: {finished.Result}"
                : finished.TimedOut ? "the probe ran past its time"
                : finished.NoAnswer ? $"there was no answer: {finished.Result}"
                : null);
        if (unanswered is null && probe is VerifyingCase && prepared.Tools.Findings is { } findings)
        {
            finished = finished! with { Result = AgentReports.Result(findings, finished.Succeeded, finished.Result) };
        }

        bool? right = null;
        var detail = unanswered ?? "";
        string? reply = null;
        if (unanswered is null)
        {
            (right, detail) = probe switch
            {
                VerifyingCase verify => Judge(verify, finished!),
                AuthorCase author => Judge(author.Expect, prepared.Tools, !Snapshot(prepared.Working).SetEquals(before)),
                _ => Judge(((ConversationCase)probe).Expect, prepared.Tools, changed: false),
            };
            if (probe is DeskCase { Expect: var expect } && (expect.ReplyHolds.Count > 0 || expect.ReplyLacks.Count > 0))
            {
                var wrong = Wrong(expect, messages);
                right &= wrong.Count == 0;
                // Ahead of the calls, so that the cut of the detail keeps the words.
                detail = string.Join("; ", [.. wrong, detail]);
                reply = string.Join("\n\n", messages);
            }
        }

        var tokens = Spending.Weighted([KeyValuePair.Create(settings.Model, used)], settings.Weights);
        var result = new EvalResult
        {
            Case = probe.Name,
            Repeat = planned.Repeat,
            Outcome = Outcomes.Of(right, tokens, probe.Tokens),
            Tokens = tokens,
            Limit = probe.Tokens,
            Source = planned.Source,
            At = settings.Now(),
            Detail = Clip(detail),
            Findings = probe is VerifyingCase && unanswered is null ? finished!.Result : null,
            Reply = reply,
        };
        return (result, finished?.Limit is not null);
    }

    private static (bool? Right, string Detail) Judge(VerifyingCase probe, AgentFinished finished)
    {
        var verdict = finished.Succeeded ? ProbeVerdict.Pass : ProbeVerdict.Fail;
        return (verdict == probe.Right, $"verdict {(finished.Succeeded ? "pass" : "fail")}: {finished.Result}");
    }

    private static (bool? Right, string Detail) Judge(Expectation expect, ProbeTools tools, bool changed)
    {
        var act = tools.FirstAct;
        var right = expect.None ? act is null
            : expect.Call.Count > 0 ? act is not null && expect.Call.Contains(act)
            : act is null || !expect.NotCall.Contains(act);
        right &= expect.Says.All(evidence => tools.FirstActGiven.Any(value => value.Contains(evidence, StringComparison.OrdinalIgnoreCase)));
        right &= expect.Changes is not { } wanted || wanted == changed;
        var calls = tools.Calls;
        var detail = calls.Count == 0 ? "no call" : $"calls: {string.Join(", ", calls)}";
        return (right, expect.Changes is null ? detail : $"{detail}; {(changed ? "files changed" : "no file changed")}");
    }

    /// <summary>What is wrong with the reply's words; nothing where they are as expected.</summary>
    private static IReadOnlyList<string> Wrong(Expectation expect, IReadOnlyList<string> messages)
    {
        bool Said(string word) => messages.Any(message => ReplyWords.Holds(message, word));
        return
        [
            .. expect.ReplyHolds.Where(word => !Said(word)).Select(word => $"the reply lacks \"{word}\""),
            .. expect.ReplyLacks.Where(Said).Select(word => $"the reply holds the refused \"{word}\""),
        ];
    }

    private static HashSet<(string Path, string Mark)> Snapshot(string folder) =>
        [.. Directory.EnumerateFiles(folder, "*", SearchOption.AllDirectories)
            .Select(file => (file, Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(File.ReadAllBytes(file)))))];

    private static string Clip(string text) => text.Length <= 500 ? text : text[..500] + "…";
}
