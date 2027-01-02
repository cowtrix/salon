using Salon.Core;
using Salon.Engine;
using Salon.Providers;

namespace Salon.Eval;

/// <summary>What makes tools reachable by a provider whose agents call them over the tool endpoint.</summary>
public sealed record ToolServing(Func<IStepTools, ToolEndpoint> Register, Action<ToolEndpoint> Unregister);

/// <summary>Records and answers calls. File tools work on the probe's own copy.</summary>
public sealed class ProbeTools(IReadOnlyList<string> names, IReadOnlyDictionary<string, string> answers, bool author,
    StepFiles? files = null, Func<string, bool>? writable = null, Func<IReadOnlyList<string>, ToolCallResult>? evidence = null) : IStepTools
{
    public const string Acknowledgement = "Salon has taken the call.";

    /// <summary>
    /// Salon's tools that only tell the agent something. An agent that reads before it acts has not yet chosen, so these
    /// are recorded and not scored. So are a step's report, which says how the step went, and a Specialist's icon,
    /// which it may set on any first turn: neither chooses anything.
    /// </summary>
    public static IReadOnlyList<string> Reading { get; } =
    [
        Desk.ListTasks, Desk.TaskStatus, Desk.StepEvidence, Desk.TaskChanges, Desk.ListFriction, Desk.ListFeedback, Desk.ReadFeedback, Desk.RepositoryState, Desk.ReadPlanChanges, Recommendable.Read,
        ToolCommands.Build, ToolCommands.Test, ToolCommands.RunCheck, ToolCommands.Report, ToolCommands.Look, Rights.FetchTool, Rights.SearchTool, Rights.ReadLogTool,
        Rights.ReadSourcesTool, AgentReports.Tool, SpecialistAgent.OwnTasks, SpecialistAgent.SetIcon, .. ToolCommands.FileReaders, ToolCommands.EditFile, .. BranchTools.All,
    ];

    private readonly List<string> _calls = [];

    public IReadOnlyList<string> Names => names;

    /// <summary>Every call made, in order.</summary>
    public IReadOnlyList<string> Calls
    {
        get
        {
            lock (_calls)
            {
                return [.. _calls];
            }
        }
    }

    /// <summary>What <see cref="FirstAct"/> was given; empty where there is none.</summary>
    public IReadOnlyList<string> FirstActGiven { get; private set; } = [];

    private bool _acted;

    /// <summary>The findings last reported and taken; null where no report was sent.</summary>
    public IReadOnlyList<Finding>? Findings { get; private set; }

    /// <summary>The first call that is scored; null where there is none.</summary>
    public string? FirstAct => Calls.FirstOrDefault(call => !Reading.Contains(call));

    public Task<ToolCallResult> CallAsync(string tool, IReadOnlyList<string> select, CancellationToken cancellationToken)
    {
        if (!names.Contains(tool))
        {
            return Task.FromResult(new ToolCallResult("That tool is not offered.", null, Refused: true));
        }

        lock (_calls)
        {
            _calls.Add(tool);
            if (!_acted && !Reading.Contains(tool))
            {
                _acted = true;
                FirstActGiven = [.. ProposalArguments.Values(tool, select)];
            }

            if (files is not null && ToolCommands.FileReaders.Contains(tool))
            {
                return Task.FromResult(files.Read(tool, select, cancellationToken));
            }

            if (tool == ToolCommands.EditFile && files is not null && writable is not null)
            {
                return Task.FromResult(files.Edit(select, writable));
            }
        }

        // The one call whose arguments are kept: a review's findings are its result. Refused as in a run.
        if (tool == AgentReports.Tool)
        {
            var (findings, _, why) = AgentReports.Sent(select, author);
            if (findings is null)
            {
                return Task.FromResult(new ToolCallResult(why!, null, Refused: true));
            }

            Findings = findings;
        }

        if (tool == Desk.StepEvidence && evidence is not null)
        {
            return Task.FromResult(evidence(select));
        }

        return Task.FromResult(new ToolCallResult(answers.GetValueOrDefault(tool, Acknowledgement), 0));
    }
}
