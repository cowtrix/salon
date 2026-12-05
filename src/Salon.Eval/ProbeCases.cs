using System.Text.Json;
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

    /// <summary>For an authoring step: whether the agent must have changed files, or must have changed none.</summary>
    public bool? Changes { get; init; }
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

    /// <summary>The key of something that has happened to the plan, as <see cref="Owner.Events"/> gives it from the case's log.</summary>
    public string? Event { get; init; }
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

/// <summary>A verifying step, judged on its verdict.</summary>
public sealed record VerifyCase : StepCase
{
    /// <summary>The file beside the case, among its <see cref="EvalCase.Uses"/>, that holds the change under review.</summary>
    public required string Diff { get; init; }

    public required ProbeVerdict Verdict { get; init; }
}
