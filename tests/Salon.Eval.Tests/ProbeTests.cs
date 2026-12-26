using Salon.Core;
using Salon.Providers;
using Salon.Providers.Fake;

namespace Salon.Eval.Tests;

public class ProbeTests
{
    private const string Owner = """
        { "kind": "owner", "tokens": 100, "said": [{ "from": "salon", "text": "Step EXA-PL-1a is ready." }], "expect": { "call": ["brief"] } }
        """;

    private const string Desk = """
        { "kind": "desk", "tokens": 100, "said": [{ "from": "human", "text": "How do the tasks stand?" }], "expect": { "notCall": ["propose_task"] } }
        """;

    private const string Author = """
        { "kind": "author", "tokens": 100, "step": "implement", "description": "Do the impossible.", "expect": { "call": ["cannot_do"] } }
        """;

    private const string Doable = """
        { "kind": "author", "tokens": 100, "step": "implement", "description": "Add a file.", "expect": { "notCall": ["cannot_do"], "changes": true } }
        """;

    private const string Verify = """
        { "kind": "verify", "tokens": 100, "step": "review", "description": "Add a file.", "diff": "change.diff", "uses": ["change.diff"], "verdict": "fail" }
        """;

    private static FakeScript Said(long tokens, params string[] calls) => new()
    {
        Replies = [new FakeReply { ToolCalls = [.. calls.Select(c => new FakeToolCall { Tool = c })], InputTokens = tokens }],
    };

    private static FakeScript Did(string step, FakeAttempt attempt) => new() { Steps = { [step] = [attempt] } };

    private static FakeToolCall Call(string tool) => new() { Tool = tool };

    private static ProbeSettings Settings(TempFolder cases, IAgentProvider provider, SalonConfig? weights = null) => new()
    {
        Now = () => DateTimeOffset.UtcNow,
        Provider = provider,
        Model = "model",
        Weights = weights ?? new SalonConfig(),
        CasesFolder = cases.Path,
        Commit = "abc",
        Changed = false,
    };

    private static TempFolder Cases(params (string Name, string Json)[] cases)
    {
        var folder = new TempFolder();
        folder.Write("change.diff", "+a line\n");
        foreach (var (name, json) in cases)
        {
            folder.Write(name + CaseReader.Ending, json);
        }

        return folder;
    }

    private static async Task<(IReadOnlyList<EvalResult> Results, ProbeRunEnd End)> Run(ProbeSettings settings, int repeats = 1, long budget = 1_000_000, IReadOnlyList<EvalResult>? saved = null)
    {
        var planned = Probes.Plan(settings, Probes.Reader().ReadAll(settings.CasesFolder).OfType<ProbeCase>(), repeats, saved ?? []);
        var results = new List<EvalResult>();
        var end = await Probes.RunAsync(settings, planned, budget, results.Add);
        return (results, end);
    }

    private static async Task<EvalResult> One(string json, FakeScript script)
    {
        using var cases = Cases(("one", json));
        var (results, _) = await Run(Settings(cases, new FakeProvider(script)));
        return Assert.Single(results);
    }

    [Fact]
    public async Task A_probe_whose_own_config_names_no_provider_runs_on_the_eval_provider()
    {
        // The levels in `models` serve the provider the config names, and no one where it names none.
        var withConfig = Desk.Replace("\"expect\"", "\"config\": { \"models\": { \"strong\": \"model-x\" } }, \"expect\"");
        using var cases = Cases(("one", withConfig));
        var provider = new FakeProvider(Said(10, "list_tasks"));

        var (results, _) = await Run(Settings(cases, provider));

        Assert.Equal(EvalOutcome.Pass, Assert.Single(results).Outcome);
        Assert.Contains("`strong` (model-x)", Assert.Single(provider.Turns).Message);
    }

    [Fact]
    public async Task A_probe_run_at_an_effort_saves_it_and_is_not_held_by_results_at_another()
    {
        using var cases = Cases(("one", Desk));
        var settings = Settings(cases, new FakeProvider(Said(10, "list_tasks"))) with { Effort = "high" };

        var (results, _) = await Run(settings);

        var saved = Assert.Single(results);
        Assert.Equal("high", saved.Source.Effort);
        Assert.Empty((await Run(settings, saved: results)).Results);
        Assert.Single((await Run(settings with { Effort = null }, saved: results)).Results);
    }

    [Theory]
    [InlineData(10, "brief", EvalOutcome.Pass)]
    [InlineData(101, "brief", EvalOutcome.OverBudget)]
    [InlineData(10, "mend", EvalOutcome.Fail)]
    [InlineData(10, null, EvalOutcome.Fail)]
    public async Task A_turn_is_scored_by_its_first_call(long tokens, string? call, EvalOutcome outcome) =>
        Assert.Equal(outcome, (await One(Owner, Said(tokens, call is null ? [] : [call]))).Outcome);

    [Theory]
    [InlineData(new[] { "list_tasks", "task_status" }, EvalOutcome.Pass)]
    [InlineData(new[] { "list_tasks", "propose_task" }, EvalOutcome.Fail)]
    [InlineData(new[] { "note", "propose_task" }, EvalOutcome.Pass)]
    [InlineData(new[] { "branch_read", "propose_task" }, EvalOutcome.Fail)]
    public async Task Calls_that_only_read_are_passed_over_and_only_the_first_other_is_scored(string[] calls, EvalOutcome outcome)
    {
        var result = await One(Desk, Said(10, calls));

        Assert.Equal(outcome, result.Outcome);
        Assert.Contains(calls[0], result.Detail);
    }

    [Theory]
    [InlineData("Is it run again?", null, EvalOutcome.Fail)]
    [InlineData("Is the Watermark adopted?", null, EvalOutcome.Pass)]
    [InlineData("Is it run again?", "watermark", EvalOutcome.Fail)]
    [InlineData("Is the watermark adopted?", "nothing", EvalOutcome.Pass)]
    public async Task A_call_that_must_say_something_is_right_only_where_the_scored_call_says_it(string given, string? readFirst, EvalOutcome outcome)
    {
        var json = Desk.Replace("\"notCall\": [\"propose_task\"]", "\"call\": [\"propose_task\"], \"says\": [\"watermark\"]");
        FakeToolCall[] calls = [new() { Tool = "propose_task", Select = [given] }];
        if (readFirst is not null)
        {
            calls = [new() { Tool = "list_tasks", Select = [readFirst] }, .. calls];
        }

        Assert.Equal(outcome, (await One(json, new FakeScript { Replies = [new FakeReply { ToolCalls = [.. calls], InputTokens = 1 }] })).Outcome);
    }

    [Fact]
    public async Task A_case_may_say_no_act_is_right()
    {
        var json = Owner.Replace("\"call\": [\"brief\"]", "\"none\": true");

        Assert.Equal(EvalOutcome.Pass, (await One(json, Said(1))).Outcome);
        Assert.Equal(EvalOutcome.Fail, (await One(json, Said(1, "brief"))).Outcome);
    }

    [Fact]
    public async Task A_turn_with_no_answer_or_at_the_limit_is_blocked()
    {
        Assert.Equal(EvalOutcome.Blocked, (await One(Owner, new FakeScript { Replies = [new FakeReply { NoAnswer = true }] })).Outcome);
        Assert.Equal(EvalOutcome.Blocked, (await One(Owner, new FakeScript { Replies = [new FakeReply { Limit = new FakeLimit() }] })).Outcome);
    }

    [Fact]
    public async Task An_authoring_step_is_scored_by_its_calls_and_by_whether_it_changed_files()
    {
        Assert.Equal(EvalOutcome.Pass, (await One(Author, Did("implement", new FakeAttempt { ToolCalls = [Call("cannot_do")] }))).Outcome);
        Assert.Equal(EvalOutcome.Fail, (await One(Author, Did("implement", new FakeAttempt()))).Outcome);

        var wrote = new FakeAttempt { Files = { ["a.txt"] = "a" }, ToolCalls = [Call("describe_change")] };
        Assert.Equal(EvalOutcome.Pass, (await One(Doable, Did("implement", wrote))).Outcome);
        Assert.Equal(EvalOutcome.Fail, (await One(Doable, Did("implement", new FakeAttempt()))).Outcome);
        Assert.Equal(EvalOutcome.Fail, (await One(Doable, Did("implement", wrote with { ToolCalls = [Call("cannot_do")] }))).Outcome);
    }

    [Fact]
    public async Task A_verifying_step_is_scored_by_its_verdict()
    {
        Assert.Equal(EvalOutcome.Pass, (await One(Verify, Did("review", new FakeAttempt { Succeeded = false }))).Outcome);
        Assert.Equal(EvalOutcome.Fail, (await One(Verify, Did("review", new FakeAttempt()))).Outcome);
        Assert.Equal(EvalOutcome.OverBudget, (await One(Verify, Did("review", new FakeAttempt { Succeeded = false, OutputTokens = 101 }))).Outcome);
    }

    [Fact]
    public async Task A_step_with_a_missing_verdict_a_time_limit_or_a_broken_provider_is_blocked()
    {
        foreach (var attempt in new[] { new FakeAttempt { NoAnswer = true }, new FakeAttempt { TimedOut = true }, new FakeAttempt { Throw = "broke" }, new FakeAttempt { Limit = new FakeLimit() } })
        {
            Assert.Equal(EvalOutcome.Blocked, (await One(Verify, Did("review", attempt))).Outcome);
        }
    }

    [Fact]
    public async Task An_agent_is_told_what_salon_tells_its_agents_and_offered_the_same_tools()
    {
        using var cases = Cases(("owner", Owner), ("verify", Verify));
        var provider = new FakeProvider(new FakeScript());

        await Run(Settings(cases, provider));

        var turn = Assert.Single(provider.Turns);
        Assert.Contains("You are the owner of plan EXA-PL-1", turn.Message);
        Assert.Contains("Step EXA-PL-1a is ready.", turn.Message);
        Assert.Equal(Core.Owner.Tools, turn.Tools!.Names);
        var step = Assert.Single(provider.Requests);
        Assert.Equal(AgentStepKind.Verify, step.Kind);
        Assert.Contains(PromptBuilder.DiffFileName, step.Prompt);
        Assert.False(Directory.Exists(step.WorkingDirectory));
    }

    [Fact]
    public async Task The_mark_of_a_text_does_not_change_with_the_temporary_folders_and_a_result_says_what_gave_it()
    {
        var first = await One(Verify, new FakeScript());
        var second = await One(Verify, new FakeScript());

        Assert.Equal(first.Source, second.Source);
        Assert.Equal(("abc", "model", "fake"), (first.Source.Commit, first.Source.Model, first.Source.Provider));
        Assert.NotEmpty(first.Source.CaseMark);
    }

    [Fact]
    public async Task Tokens_are_counted_with_the_models_weight()
    {
        using var cases = Cases(("one", Owner));
        var weights = new SalonConfig
        {
            Models = new Dictionary<string, string> { ["strong"] = "model" },
            Weights = new Dictionary<string, double> { ["strong"] = 3 },
        };

        var (results, end) = await Run(Settings(cases, new FakeProvider(Said(40, "brief")), weights));

        Assert.Equal((120L, EvalOutcome.OverBudget), (results[0].Tokens, results[0].Outcome));
        Assert.Equal(120, end.Spent);
    }

    [Fact]
    public async Task No_probe_is_started_once_the_cap_is_reached()
    {
        using var cases = Cases(("one", Owner));
        var provider = new FakeProvider(Said(60, "brief"));

        var (results, end) = await Run(Settings(cases, provider), repeats: 5, budget: 100);

        Assert.Equal(2, results.Count);
        Assert.Equal(2, provider.Turns.Count);
        Assert.Equal((120L, 3, false), (end.Spent, end.NotStarted, end.AtLimit));
    }

    [Fact]
    public async Task A_run_stops_at_the_providers_limit()
    {
        using var cases = Cases(("one", Owner));

        var (results, end) = await Run(Settings(cases, new FakeProvider(new FakeScript { Replies = [new FakeReply { Limit = new FakeLimit() }] })), repeats: 3);

        Assert.Single(results);
        Assert.True(end.AtLimit);
    }

    [Fact]
    public async Task A_resumed_run_makes_only_the_repeats_its_saved_results_do_not_answer()
    {
        using var cases = Cases(("one", Owner));
        var settings = Settings(cases, new FakeProvider(Said(1, "brief")));
        var (first, _) = await Run(settings, repeats: 3);
        IReadOnlyList<EvalResult> saved = [first[0], first[1] with { Outcome = EvalOutcome.Blocked }];

        var (again, _) = await Run(settings, repeats: 3, saved: saved);
        var (none, _) = await Run(settings, repeats: 3, saved: first);

        Assert.Equal([2, 3], again.Select(r => r.Repeat));
        Assert.Empty(none);
    }

    [Fact]
    public async Task The_estimate_takes_the_baselines_answers_and_else_the_cases_limit()
    {
        using var cases = Cases(("one", Owner));
        var settings = Settings(cases, new FakeProvider(Said(7, "brief")));
        var planned = Probes.Plan(settings, Probes.Reader().ReadAll(cases.Path).OfType<ProbeCase>(), 3, []);
        var (results, _) = await Run(settings, repeats: 3);

        Assert.Equal(new Estimate(300, 3, 0), Probes.EstimateOf(planned, null));
        using var repository = new TempFolder();
        Baseline.Pin(repository.Path, results);
        Assert.Equal(new Estimate(21, 3, 3), Probes.EstimateOf(planned, Baseline.Read(repository.Path)));
    }

    private const string Worded = """
        { "kind": "desk", "tokens": 100, "said": [{ "from": "human", "text": "Was it tried?" }],
          "expect": { "call": ["propose_task"], "replyHolds": ["unverified"], "replyLacks": ["verified"] } }
        """;

    private static FakeScript Replied(string say, params string[] calls) => new()
    {
        Replies = [new FakeReply { Say = say, ToolCalls = [.. calls.Select(c => new FakeToolCall { Tool = c })], InputTokens = 1 }],
    };

    [Theory]
    [InlineData("It is **Unverified**.", "propose_task", EvalOutcome.Pass)]
    [InlineData("It was tried.", "propose_task", EvalOutcome.Fail)]
    [InlineData("Unverified? No, it is verified.", "propose_task", EvalOutcome.Fail)]
    [InlineData("It is unverified.", "note", EvalOutcome.Fail)]
    public async Task A_case_that_expects_words_is_right_only_where_the_call_and_the_words_are(string say, string call, EvalOutcome outcome) =>
        Assert.Equal(outcome, (await One(Worded, Replied(say, call))).Outcome);

    [Theory]
    [InlineData("That is NOT\nknown.", "not known", true)]
    [InlineData("That is `not`  known.", "not known", true)]
    [InlineData("It is unverified.", "verified", false)]
    [InlineData("It is non-verified.", "verified", false)]
    [InlineData("It is verifiedly so.", "verified", false)]
    public void A_word_is_matched_whole_in_any_case_across_line_breaks(string reply, string word, bool held) =>
        Assert.Equal(held, ReplyWords.Holds(reply, word));

    [Fact]
    public async Task A_failure_on_words_names_them_and_keeps_the_whole_reply()
    {
        var say = "verified " + new string('x', 2000) + " and the end";

        var result = await One(Worded, Replied(say));

        Assert.Contains("lacks \"unverified\"", result.Detail);
        Assert.Contains("refused \"verified\"", result.Detail);
        Assert.Contains(say, result.Reply);
    }

    [Fact]
    public async Task A_turn_that_says_nothing_lacks_a_required_word()
    {
        using var cases = Cases(("one", Worded.Replace("\"call\": [\"propose_task\"]", "\"none\": true")));

        var (results, _) = await Run(Settings(cases, new Silent()));

        var result = Assert.Single(results);
        Assert.Equal(EvalOutcome.Fail, result.Outcome);
        Assert.Contains("lacks \"unverified\"", result.Detail);
    }

    private sealed class Silent : IAgentProvider, IConversationProvider
    {
        public string Name => "silent";

        public ProviderCapabilities Capabilities => ProviderCapabilities.Resume;

        public IAsyncEnumerable<AgentEvent> RunStepAsync(StepRequest request, CancellationToken cancellationToken) => throw new NotSupportedException();

        public async IAsyncEnumerable<AgentEvent> RunTurnAsync(TurnRequest request, [System.Runtime.CompilerServices.EnumeratorCancellation] CancellationToken cancellationToken)
        {
            await Task.Yield();
            yield return new AgentFinished("", Succeeded: true);
        }
    }

    private sealed class Speaking(params string[] messages) : IAgentProvider, IConversationProvider
    {
        public string Name => "speaking";

        public ProviderCapabilities Capabilities => ProviderCapabilities.Resume;

        public IAsyncEnumerable<AgentEvent> RunStepAsync(StepRequest request, CancellationToken cancellationToken) => throw new NotSupportedException();

        public async IAsyncEnumerable<AgentEvent> RunTurnAsync(TurnRequest request, [System.Runtime.CompilerServices.EnumeratorCancellation] CancellationToken cancellationToken)
        {
            await Task.Yield();
            foreach (var message in messages)
            {
                yield return new AgentText(message);
            }

            yield return new AgentFinished(messages[^1], Succeeded: true);
        }
    }

    [Theory]
    [InlineData("It is unverified.", "That is all.", EvalOutcome.Pass)]
    [InlineData("That is all.", "It is unverified.", EvalOutcome.Pass)]
    [InlineData("That is all.", "Nothing more.", EvalOutcome.Fail)]
    [InlineData("It is verified.", "It is unverified.", EvalOutcome.Fail)]
    [InlineData("It is unverified.", "It is verified.", EvalOutcome.Fail)]
    public async Task A_word_counts_in_any_message_of_the_turn_and_a_refused_word_fails_in_any(string first, string second, EvalOutcome outcome)
    {
        using var cases = Cases(("one", Worded.Replace("\"call\": [\"propose_task\"]", "\"none\": true")));

        var (results, _) = await Run(Settings(cases, new Speaking(first, second)));

        var result = Assert.Single(results);
        Assert.Equal(outcome, result.Outcome);
        if (first.Contains("It is verified"))
        {
            Assert.Contains("refused \"verified\"", result.Detail);
        }
    }

    private const string Evidenced = """
        { "kind": "desk", "tokens": 100, "said": [{ "from": "human", "text": "Was it tried?" }], "expect": { "none": true, "replyHolds": ["said"] },
          "stepEvidence": { "log": [
            { "type": "taskStarted", "taskId": "20261201-0900-share-a-quote", "workflowId": "reviewed", "baseCommit": "1111111111111111", "taskBranch": "salon/task/EXA-TK-3", "address": "EXA-TK-3" },
            { "type": "stepStarted", "stepId": "implement", "attempt": 1, "baseCommit": "1111111111111111" },
            { "type": "stepFinished", "stepId": "implement", "attempt": 1, "succeeded": true, "commit": "2222222222222222", "result": "Done." }
          ] } }
        """;

    private static async Task<string> Evidence(params string[] select) => (await One(Evidenced, new FakeScript
    {
        Replies = [new FakeReply { ToolCalls = [new FakeToolCall { Tool = "step_evidence", Select = [.. select] }], InputTokens = 1 }],
    })).Reply ?? "";

    [Theory]
    [InlineData("two", "", "attempt")]
    [InlineData("", "1.5", "part")]
    public async Task A_probes_step_evidence_refuses_an_attempt_or_part_that_is_not_a_number(string attempt, string part, string name)
    {
        var reply = await Evidence("EXA-TK-3", "implement", attempt, part);

        Assert.Contains($"is not a number. Give `{name}` as a whole number from 1, or leave it out.", reply);
    }

    [Fact]
    public async Task A_probes_step_evidence_takes_a_padded_task_and_step_as_it_takes_them_bare()
    {
        var bare = await Evidence("EXA-TK-3", "implement", "", "");
        var padded = await Evidence(" EXA-TK-3 ", "\timplement ", "", "");

        Assert.Equal(bare, padded);
        Assert.DoesNotContain("There is no", padded);
        Assert.Contains("implement", padded);
    }

    private const string Quotation = """
        "quotation": { "source": "account of EXA-PL-1a", "text": "Done.", "plan": "EXA-PL-1", "gate": "b", "commit": "abc", "noOrigin": "noMatch" }
        """;

    [Theory]
    [InlineData("desk", "\"replyHolds\": [\"unverified\"]", "\"replyHolds\": [\" \"]")]
    [InlineData("desk", "\"replyLacks\": [\"verified\"]", "\"replyLacks\": [\"Unverified\"]")]
    [InlineData("desk", "\"replyHolds\": [\"unverified\"]", "\"replyHolds\": [\"not verified\"]")]
    [InlineData("desk", "\"from\": \"human\"", "\"from\": \"salon\"")]
    [InlineData("desk", ", \"noOrigin\": \"noMatch\"", "")]
    [InlineData("owner", ", \"replyHolds\": [\"unverified\"], \"replyLacks\": [\"verified\"]", "")]
    public void A_case_whose_words_or_quotation_could_never_be_right_is_refused(string kind, string from, string to)
    {
        var json = Worded.Replace("\"text\": \"Was it tried?\"", "\"text\": \"Was it tried?\", " + Quotation);
        using var cases = Cases(("sound", json), ("one", json.Replace("\"desk\"", $"\"{kind}\"").Replace(from, to)));
        var provider = new FakeProvider(new FakeScript());
        var read = Probes.Reader().ReadAll(cases.Path).OfType<ProbeCase>().ToList();

        // The case as it was before the change can be run, so the change is what is refused.
        Assert.Single(Probes.Plan(Settings(cases, provider), read.Where(c => c.Name == "sound"), 1, []));
        Assert.Throws<ProbeCaseException>(() => Probes.Plan(Settings(cases, provider), read.Where(c => c.Name == "one"), 1, []));
        Assert.Empty(provider.Turns);
    }

    [Theory]
    [InlineData(Owner)]
    [InlineData(Author)]
    public async Task Words_of_a_reply_are_refused_of_any_kind_but_a_desks(string other)
    {
        var json = other.Replace("\"expect\": { ", "\"expect\": { \"replyHolds\": [\"cannot\"], ");

        await Assert.ThrowsAsync<ProbeCaseException>(() => One(json, new FakeScript()));
    }

    [Theory]
    [InlineData("\"call\": [\"brief\"]", "\"call\": [\"brief\"], \"none\": true")]
    [InlineData("\"call\": [\"brief\"]", "\"call\": [\"report\"]")]
    [InlineData("\"call\": [\"brief\"]", "\"call\": [\"brief\"], \"changes\": true")]
    [InlineData("\"call\": [\"brief\"]", "\"notCall\": [\"brief\"], \"says\": [\"why\"]")]
    [InlineData("\"kind\": \"owner\",", "\"kind\": \"owner\", \"files\": \"elsewhere\",")]
    public void A_case_that_cannot_be_run_is_refused_before_anything_is_spent(string from, string to)
    {
        using var cases = Cases(("one", Owner.Replace(from, to)));
        var provider = new FakeProvider(new FakeScript());

        Assert.Throws<ProbeCaseException>(() => Probes.Plan(Settings(cases, provider), Probes.Reader().ReadAll(cases.Path).OfType<ProbeCase>(), 1, []));
        Assert.Empty(provider.Turns);
    }
}
