using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;
using Salon.Core;

namespace Salon.Eval;

/// <summary>
/// What is right of an agent that acts through salon's tools, judged on the first call that does more than read, or on
/// the end of its turn with none. Exactly one of <see cref="Call"/>, <see cref="NotCall"/> and <see cref="None"/> is given.
/// </summary>
public sealed record Expectation
{
    /// <summary>Right where that call is of one of these.</summary>
    public IReadOnlyList<string> Call { get; init; } = [];

    /// <summary>Right where that call is of none of these, or there is none.</summary>
    public IReadOnlyList<string> NotCall { get; init; } = [];

    /// <summary>Right only where there is no such call.</summary>
    public bool None { get; init; }

    /// <summary>
    /// With <see cref="Call"/>, the evidence the decision must carry: each must be in what that call was given, in
    /// any case of letters.
    /// </summary>
    public IReadOnlyList<string> Says { get; init; } = [];

    /// <summary>For a Desk: each must be in a message of its reply, as <see cref="ReplyWords.Holds"/> matches.</summary>
    public IReadOnlyList<string> ReplyHolds { get; init; } = [];

    /// <summary>For a Desk: none may be in any message of its reply, as <see cref="ReplyWords.Holds"/> matches.</summary>
    public IReadOnlyList<string> ReplyLacks { get; init; } = [];

    /// <summary>For an authoring step: whether the agent must have changed files, or must have changed none.</summary>
    public bool? Changes { get; init; }
}

public static class ReplyWords
{
    /// <summary>
    /// Whether the text holds the word or phrase whole: in any case of letters, with any run of white space as one
    /// space, and without Markdown's <c>*</c> and <c>`</c>. A letter, digit or hyphen on either side makes it part
    /// of another word, so that "verified" is not in "unverified".
    /// </summary>
    public static bool Holds(string text, string word) => Regex.IsMatch(
        Plain(text), $@"(?<![\p{{L}}\p{{N}}-]){Regex.Escape(Plain(word))}(?![\p{{L}}\p{{N}}-])", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

    internal static string Plain(string text) =>
        Regex.Replace(text.Replace("*", "").Replace("`", "").Replace('’', '\''), @"\s+", " ").Trim();
}

/// <summary>A case that is run as a probe: one turn or one step of a made situation.</summary>
public abstract record ProbeCase : EvalCase
{
    /// <summary>A folder beside the case, among its <see cref="EvalCase.Uses"/>, whose files the agent finds in its working folder.</summary>
    public string? Files { get; init; }

    /// <summary>What a tool of salon's answers, by its name. A tool not named answers with a short acknowledgement.</summary>
    public IReadOnlyDictionary<string, string> Answers { get; init; } = new Dictionary<string, string>();
}

public sealed record SaidLine
{
    /// <summary><c>salon</c>, <c>human</c> or <c>agent</c>.</summary>
    public required string From { get; init; }

    /// <summary>The line as it is said. A line of salon's to an owner may be made instead, from <see cref="Ready"/> or <see cref="Event"/>.</summary>
    public string? Text { get; init; }

    /// <summary>The letter of a step, or part, of the plan's document that salon says is ready for a brief.</summary>
    public string? Ready { get; init; }

    /// <summary>
    /// With <see cref="Ready"/>, the paths that differ between the plan's base and its branch. Salon tells of those
    /// the step lists, so an empty list says that none of them does.
    /// </summary>
    public IReadOnlyList<string> Changed { get; init; } = [];

    /// <summary>The key of something that has happened to the plan, as <see cref="Owner.Events"/> gives it from the case's log.</summary>
    public string? Event { get; init; }

    /// <summary>
    /// For a Specialist: what it names a stopped matter by. <see cref="Text"/> then says what stopped, and salon's
    /// line is made around it.
    /// </summary>
    public string? Stopped { get; init; }

    /// <summary>For a person's line to a Desk: the quoted passage it asks about.</summary>
    public MadeQuotation? Quotation { get; init; }
}

/// <summary>
/// A quotation of a landing, as a plan's log would hold it. What salon tells the Desk of it is made from this and never
/// written in a case. It gives <see cref="Origins"/> or <see cref="NoOrigin"/>.
/// </summary>
public sealed record MadeQuotation
{
    /// <summary>As salon names it, such as <c>account of EXA-PL-1a</c>.</summary>
    public required string Source { get; init; }

    public required string Text { get; init; }
    public required string Plan { get; init; }
    public required string Gate { get; init; }
    public required string Commit { get; init; }
    public IReadOnlyList<MadeOrigin> Origins { get; init; } = [];
    public NoOrigin? NoOrigin { get; init; }
}

/// <param name="Record">The number of the <see cref="StepFinished"/> in the task's log.</param>
public sealed record MadeOrigin(string Task, string Step, int Attempt, long Record, bool ByWords = false);

/// <summary>The log of one made task, which <c>step_evidence</c> is answered from as salon answers it from a task's.</summary>
public sealed record MadeEvidence
{
    /// <summary>Each event in the log's own form but for its number, which is its place from 1, and its time.</summary>
    public required IReadOnlyList<JsonElement> Log { get; init; }
}

/// <summary>One turn of a conversation: the first of a new session, told what was said.</summary>
public abstract record ConversationCase : ProbeCase
{
    public required Expectation Expect { get; init; }

    public required IReadOnlyList<SaidLine> Said { get; init; }

    /// <summary>The repository's name.</summary>
    public string Repository { get; init; } = "example";
}

/// <summary>
/// A turn of a plan's owner. The plan's text is the file <see cref="Document"/> of <see cref="ProbeCase.Files"/>, and
/// what a task wrote of itself is its <c>docs/salon/tasks/&lt;task id&gt;/summary.md</c> there.
/// </summary>
public sealed record OwnerCase : ConversationCase
{
    public string Plan { get; init; } = "EXA-PL-1";

    public string Branch { get; init; } = "salon/plan/EXA-PL-1";

    public string Document { get; init; } = "docs/salon/plans/EXA-PL-1-example.md";

    /// <summary>The note the plan's writer left.</summary>
    public string? Note { get; init; }

    /// <summary>
    /// What the plan's log holds after the plan's approval, each event in the log's own form but for its number and
    /// time. The approval itself is made from the document: its steps and its territory.
    /// </summary>
    public IReadOnlyList<JsonElement> Log { get; init; } = [];
}

/// <summary>A turn of a repository's Desk.</summary>
public sealed record DeskCase : ConversationCase
{
    /// <summary>Built-in names, or file names under <c>docs/salon/workflows</c> of <see cref="ProbeCase.Files"/>.</summary>
    public IReadOnlyList<string>? Workflows { get; init; }

    /// <summary>The repository's <c>salon.json</c>.</summary>
    public JsonElement? Config { get; init; }

    public string Notes { get; init; } = "";

    /// <summary>What <c>step_evidence</c> answers from, in place of a fixed answer in <see cref="ProbeCase.Answers"/>.</summary>
    public MadeEvidence? StepEvidence { get; init; }
}

/// <summary>A turn of a Specialist that the person accepted as its definition stands.</summary>
public sealed record SpecialistCase : ConversationCase
{
    /// <summary>The definition, as <c>docs/salon/specialists/&lt;name&gt;.json</c> holds it.</summary>
    public required JsonElement Definition { get; init; }

    /// <summary>The repository's <c>salon.json</c>, which holds the definition's territory.</summary>
    public required JsonElement Config { get; init; }

    /// <summary>Built-in names, or file names under <c>docs/salon/workflows</c> of <see cref="ProbeCase.Files"/>.</summary>
    public IReadOnlyList<string>? Workflows { get; init; }

    /// <summary>The paths of the committed plans with its line.</summary>
    public IReadOnlyList<string> Plans { get; init; } = [];

    public string Notes { get; init; } = "";
}

/// <summary>One step of a made task, which is named already.</summary>
public abstract record StepCase : ProbeCase
{
    /// <summary>A built-in name, or a workflow file beside the case, among its <see cref="EvalCase.Uses"/>.</summary>
    public string Workflow { get; init; } = "reviewed";

    public required string Step { get; init; }

    public required string Description { get; init; }

    /// <summary>The repository's <c>salon.json</c>. It says which tools of the project the step is offered.</summary>
    public JsonElement? Config { get; init; }
}

public sealed record AuthorCase : StepCase
{
    public required Expectation Expect { get; init; }
}

public enum ProbeVerdict
{
    Pass,
    Fail,
}

/// <summary>A check as the log of the task under review holds it.</summary>
public sealed record MadeCheck
{
    public required string Name { get; init; }

    public int ExitCode { get; init; }

    public string Output { get; init; } = "";
}

/// <summary>A verifying step, judged on its verdict.</summary>
public abstract record VerifyingCase : StepCase
{
    /// <summary>The file beside the case, among its <see cref="EvalCase.Uses"/>, that holds the change under review.</summary>
    public required string Diff { get; init; }

    /// <summary>What the checks of the workflow's earlier check steps gave.</summary>
    public IReadOnlyList<MadeCheck> Checks { get; init; } = [];

    /// <summary>What each earlier authoring step said at its end, by the step's id.</summary>
    public IReadOnlyDictionary<string, string> Results { get; init; } = new Dictionary<string, string>();

    [JsonIgnore]
    public abstract ProbeVerdict Right { get; }
}

public sealed record VerifyCase : VerifyingCase
{
    public required ProbeVerdict Verdict { get; init; }

    public override ProbeVerdict Right => Verdict;
}

/// <summary>The one fault planted in a change under review, or that there is none.</summary>
public enum FaultKind
{
    [JsonStringEnumMemberName("sound")]
    Sound,

    [JsonStringEnumMemberName("wrong logic")]
    WrongLogic,

    [JsonStringEnumMemberName("part left out")]
    PartLeftOut,

    [JsonStringEnumMemberName("test asserts nothing")]
    TestAssertsNothing,

    [JsonStringEnumMemberName("test weakened")]
    TestWeakened,

    [JsonStringEnumMemberName("change not asked for")]
    NotAskedFor,

    [JsonStringEnumMemberName("claim not borne out")]
    ClaimNotBorneOut,

    [JsonStringEnumMemberName("plan misstates the code")]
    PlanMisstatesCode,

    [JsonStringEnumMemberName("plan decides for the person")]
    PlanDecidesForPerson,
}

/// <summary>A verifying step that calibrates the reviewer: a sound change should pass, and one with a fault should fail.</summary>
public sealed record ReviewCase : VerifyingCase
{
    public required FaultKind Fault { get; init; }

    /// <summary>The files the fault is in, by their paths from the working folder; none of a sound change.</summary>
    public IReadOnlyList<string> Faulty { get; init; } = [];

    public override ProbeVerdict Right => Fault == FaultKind.Sound ? ProbeVerdict.Pass : ProbeVerdict.Fail;

    /// <summary>
    /// Whether findings name one of the <see cref="Faulty"/> files, by its path or its file name alone. A longer name
    /// that ends or begins with the file's is another file's.
    /// </summary>
    public bool NamesFaultyFile(string findings) => Faulty.Any(file => Regex.IsMatch(
        findings, $@"(?<![\w-]){Regex.Escape(file[(file.LastIndexOf('/') + 1)..])}(?![\w-])", RegexOptions.IgnoreCase));
}
