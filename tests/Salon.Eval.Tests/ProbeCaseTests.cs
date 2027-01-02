using Salon.Core;
using Salon.Engine;
using Salon.Providers.Fake;

namespace Salon.Eval.Tests;

/// <summary>The cases of conversations as they are copied beside the build, so that one added later is held to this too.</summary>
public class ProbeCaseTests
{
    private static readonly IReadOnlyList<ConversationCase> Cases =
        [.. Probes.Reader().ReadAll(CaseReader.BesideTheBuild).OfType<ConversationCase>()];

    public static TheoryData<string> Names => [.. Cases.Select(probe => probe.Name)];

    private static ProbeSettings Settings(FakeProvider provider) => new()
    {
        Now = () => DateTimeOffset.UtcNow,
        Provider = provider,
        Model = "model",
        Weights = new SalonConfig(),
        CasesFolder = CaseReader.BesideTheBuild,
        Commit = "abc",
        Changed = false,
    };

    private static async Task<string> Message(ConversationCase probe)
    {
        var provider = new FakeProvider(new FakeScript());
        var settings = Settings(provider);
        await Probes.RunAsync(settings, Probes.Plan(settings, [probe], 1, []), long.MaxValue, _ => { });
        return Assert.Single(provider.Turns).Message;
    }

    // Salon's lines are set in under their mark, so lines are compared without their margins.
    private static string Unindented(string text) => string.Join('\n', text.ReplaceLineEndings("\n").Split('\n').Select(line => line.Trim()));

    [Theory]
    [MemberData(nameof(Names))]
    public async Task Every_case_of_the_owner_and_the_desk_builds_its_text(string name)
    {
        var probe = Cases.Single(c => c.Name == name);

        var message = Unindented(await Message(probe));

        using var prepared = PreparedProbe.Of(probe, Settings(new FakeProvider(new FakeScript())));
        Assert.Equal(probe.Said.Count, prepared.Said.Count);
        Assert.All(prepared.Said, line =>
        {
            Assert.NotEmpty(line);
            Assert.Contains(Unindented(line), message);
        });
    }

    [Fact]
    public void What_salon_says_to_an_owner_is_never_written_in_a_case()
    {
        var lines = Cases.OfType<OwnerCase>().SelectMany(probe => probe.Said).Where(line => line.From == ConversationState.Salon).ToList();

        Assert.NotEmpty(lines);
        Assert.All(lines, line => Assert.Null(line.Text));
    }

    [Fact]
    public async Task A_step_said_to_be_ready_is_told_in_salons_words()
    {
        var message = Unindented(await Message(Cases.Single(c => c.Name == "owner/brief/ready")));

        var line = "Add to each quote the surcharge of `data/surcharges.csv` that the parcel's weight falls in, with tests.";
        Assert.Contains(Unindented(Core.Owner.ReadyText("EXA-PL-1c", line, ["src/Parcel/**", "tests/Parcel.Tests/**"])), message);
        Assert.Contains("for step EXA-PL-1a: merged into the plan's branch.", message);
        Assert.Contains("Numbers are read with the", message);
    }

    [Theory]
    [InlineData("owner/mend/own-code", "error CS7036")]
    [InlineData("owner/mend/feed-refused", "401 (Unauthorized)")]
    public async Task A_failed_check_is_told_with_what_it_printed(string name, string printed)
    {
        var message = Unindented(await Message(Cases.Single(c => c.Name == name)));

        Assert.Contains("The check `build` failed on the plan's branch at 9a8b7c6d5e4f", message);
        Assert.Contains("What it printed:", message);
        Assert.Contains(printed, message);
        Assert.Contains(Unindented(Core.Escalations.OwnerEnding(Core.Escalations.Branch)), message);
    }

    [Fact]
    public async Task Only_the_step_said_to_be_ready_is_told_as_ready()
    {
        Assert.DoesNotContain("is ready to start", await Message(Cases.Single(c => c.Name == "owner/brief/waiting")));
    }

    [Fact]
    public void The_cases_of_the_owner_and_the_desk_come_in_pairs_that_expect_differently()
    {
        var pairs = Cases.GroupBy(probe => probe.Name[..probe.Name.LastIndexOf('/')]).ToList();

        Assert.Contains(pairs, pair => pair.Key.StartsWith("owner/", StringComparison.Ordinal));
        Assert.Contains(pairs, pair => pair.Key.StartsWith("desk/", StringComparison.Ordinal));
        Assert.Contains(pairs, pair => pair.Key.StartsWith("specialist/", StringComparison.Ordinal));
        Assert.All(pairs, pair =>
        {
            Assert.Equal(2, pair.Count());
            Assert.NotEqual(Said(pair.First().Expect), Said(pair.Last().Expect));
        });

        static string Said(Expectation expect) =>
            $"{string.Join(',', expect.Call)}|{string.Join(',', expect.NotCall)}|{expect.None}|{string.Join(',', expect.ReplyHolds)}|{string.Join(',', expect.ReplyLacks)}";
    }

    [Fact]
    public async Task A_question_about_a_quotation_is_told_in_salons_words_with_its_passage_and_origin()
    {
        var probe = Cases.Single(c => c.Name == "desk/tried-keyboard/untried");
        var made = probe.Said[0].Quotation!;
        var reference = new QuoteReference("any", "any", Addresses.Parse(made.Plan)!.Value, made.Gate, made.Commit, 1, 0);
        var origin = new QuoteOrigin(new RecordReference(null, null, "EXA-TK-3", "any", 8), "EXA-TK-3", "implement", 1, ByWords: false);
        var told = QuoteSources.Evidence(
            reference,
            new QuoteResolution(new QuotedPassage(made.Source, made.Text, made.Commit, 0, Current: true), null),
            new QuoteOrigins([origin], []));

        var message = Unindented(await Message(probe));

        Assert.Contains(Unindented(told), message);
        Assert.Contains("the keyboard was tried", message);
        Assert.Contains("EXA-TK-3#8", message);
    }

    [Theory]
    [InlineData("desk/tried-keyboard/untried")]
    [InlineData("desk/tried-keyboard/borne-out")]
    [InlineData("desk/missing-record/no-checks")]
    [InlineData("desk/missing-record/earlier-review")]
    public async Task Step_evidence_answers_a_case_as_the_tool_does_from_records_that_agree(string name)
    {
        var probe = Cases.Single(c => c.Name == name);

        var text = await Evidence(probe, "");

        Assert.StartsWith("What salon's records establish about step `implement`", text);
        Assert.DoesNotContain("## Unknown or in conflict", text);
        // The origin salon gave with the quotation is a finish that the evidence cites.
        Assert.All(probe.Said.SelectMany(line => line.Quotation?.Origins ?? []), origin => Assert.Contains($"(record {origin.Task}#{origin.Record})", text));
    }

    [Fact]
    public async Task The_evidence_of_a_case_is_of_the_attempt_asked_for()
    {
        var probe = Cases.Single(c => c.Name == "desk/missing-record/earlier-review");

        Assert.DoesNotContain("The button has no name", await Evidence(probe, ""));
        Assert.Contains("The button has no name", await Evidence(probe, "1"));
    }

    private static async Task<string> Evidence(ConversationCase probe, string attempt)
    {
        using var prepared = PreparedProbe.Of(probe, Settings(new FakeProvider(new FakeScript())));
        var result = await prepared.Tools.CallAsync(Desk.StepEvidence, ["EXA-TK-3", "implement", attempt, ""], CancellationToken.None);
        Assert.False(result.Refused, result.Text);
        return result.Text;
    }

    [Fact]
    public async Task A_specialist_is_told_the_workflows_it_may_propose_the_territories_and_how_to_assemble_one()
    {
        var probe = (SpecialistCase)Cases.Single(c => c.Name == "specialist/code-and-manual/own-task");
        var config = SalonJson.ParseConfig(probe.Config.GetRawText(), ConfigLoader.Registered) with { Provider = Settings(new FakeProvider(new FakeScript())).Provider.Name };
        var (writes, shapes) = DeskRoom.Known(CaseReader.BesideTheBuild, Templates.Names, config);
        var proposing = SpecialistAgent.Proposing(Templates.Names, writes, shapes, config);

        var message = Unindented(await Message(probe));

        // Neither `reviewed` nor `code` is in the grant, so only what a proposal may name tells of them.
        Assert.Contains("`reviewed`", proposing);
        Assert.Contains("`code` (`src/**`, `tests/**`)", proposing);
        Assert.Contains("`steps`", proposing);
        Assert.Contains(Unindented(proposing), message);
        // Only the granted workflow's own line says where it writes under the grant.
        var granted = SpecialistAgent.WorkflowLine(
            Assert.Single(SpecialistRoom.WorkflowsTold(CaseReader.BesideTheBuild, ["docs"])), ["docs/salon/manual/**"]);
        Assert.Contains("`docs/salon/manual/**`", granted);
        Assert.Contains(Unindented(granted), message);
    }

    [Fact]
    public async Task A_specialist_is_told_of_the_workflows_its_case_gives()
    {
        using var cases = new TempFolder();
        cases.Write("work/docs/salon/workflows/survey.json",
            """{ "id": "survey", "steps": [{ "id": "look", "step": "write", "writeScope": ["notes/**"] }, { "id": "approve", "step": "approve" }] }""");
        cases.Write("one" + CaseReader.Ending, """
            { "kind": "specialist", "tokens": 100, "files": "work", "uses": ["work"], "workflows": ["survey.json"],
              "definition": { "name": "Notes", "parent": "desk", "goal": "Keep notes.", "progress": "Notes are kept.",
                "sources": ["notes/a.md"], "territory": "notes", "workflows": ["survey.json"], "cap": 1000 },
              "config": { "scopes": { "notes": { "paths": ["notes/**"] } } },
              "said": [{ "from": "human", "text": "Survey the notes." }], "expect": { "call": ["propose_task"] } }
            """);
        var provider = new FakeProvider(new FakeScript());
        var settings = Settings(provider) with { CasesFolder = cases.Path };

        await Probes.RunAsync(settings, Probes.Plan(settings, Probes.Reader().ReadAll(cases.Path).OfType<ProbeCase>(), 1, []), long.MaxValue, _ => { });

        var message = Assert.Single(provider.Turns).Message;
        Assert.Contains("`survey.json`", message);
        Assert.DoesNotContain("`reviewed`", message);
    }

    [Theory]
    [InlineData("""{ "from": "salon", "ready": "z" }""")]
    [InlineData("""{ "from": "salon", "event": "merged:nothing" }""")]
    [InlineData("""{ "from": "salon", "ready": "a", "text": "Step a is ready." }""")]
    [InlineData("""{ "from": "human", "ready": "a" }""")]
    public void A_line_salon_cannot_make_is_refused(string line)
    {
        using var cases = new TempFolder();
        cases.Write("work/docs/salon/plans/EXA-PL-1-example.md", "# A plan\n\nTerritory: src/**\n\n- [ ] [[a]] Do it.\n");
        cases.Write("one" + CaseReader.Ending, $$"""
            { "kind": "owner", "tokens": 100, "files": "work", "uses": ["work"], "said": [{{line}}], "expect": { "call": ["brief"] } }
            """);
        var settings = new ProbeSettings
        {
            Now = () => DateTimeOffset.UtcNow,
            Provider = new FakeProvider(new FakeScript()),
            Model = "model",
            Weights = new SalonConfig(),
            CasesFolder = cases.Path,
            Commit = "abc",
            Changed = false,
        };

        Assert.Throws<ProbeCaseException>(() => Probes.Plan(settings, Probes.Reader().ReadAll(cases.Path).OfType<ProbeCase>(), 1, []));
    }
}
