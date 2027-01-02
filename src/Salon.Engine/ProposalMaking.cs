using System.Globalization;
using System.Text.Json;
using Salon.Core;
using Salon.SourceControl;

namespace Salon.Engine;

/// <summary>Who proposes a task: all in which the Desk's proposal differs from a Specialist's.</summary>
internal sealed record Proposer
{
    /// <summary>The arguments this proposer may not give, each with why.</summary>
    public required IReadOnlyList<(Func<ProposalArguments, string?> Argument, string Refusal)> Withheld { get; init; }

    /// <summary>The workflow where neither a name nor steps are given; empty for none.</summary>
    public required string DefaultWorkflow { get; init; }

    /// <summary>A budget given empty is the repository's own, as one left out is for every proposer.</summary>
    public required bool MayGiveAnEmptyBudget { get; init; }

    public required string BudgetRefusal { get; init; }

    /// <summary>The name of a workflow the repository lacks, as the refusal quotes it.</summary>
    public required Func<string, string> Quoted { get; init; }

    /// <summary>
    /// Why a workflow with a gate that goes to the Desk is refused, from the gate's id and whether its steps were
    /// assembled; null where this proposer's workflow may have such a gate.
    /// </summary>
    public required Func<string, bool, string>? DeskGateRefusal { get; init; }

    /// <summary>The brief that is recorded, from the workflow and the description given.</summary>
    public required Func<string, string, string> Brief { get; init; }

    /// <summary>What the answer says of when the proposer hears of the person's decision.</summary>
    public required string Closing { get; init; }

    public static Proposer ForDesk { get; } = new()
    {
        Withheld = [],
        DefaultWorkflow = "",
        MayGiveAnEmptyBudget = false,
        BudgetRefusal = "A budget is a whole number of weighted tokens, or 0 for the repository's own.",
        Quoted = workflow => workflow,
        DeskGateRefusal = null,
        Brief = (_, description) => description,
        Closing = "You will be told at your next turn whether they approved it, changed it or turned it down.",
    };

    /// <summary>The grant does not bound what a Specialist proposes, as the person decides it.</summary>
    public static Proposer ForSpecialist(string name) => new()
    {
        Withheld =
        [
            (a => a.Builds, "A Specialist's task builds no steps of a plan, so leave out `builds`. The Desk proposes that."),
            (a => a.Rewrites, "A Specialist's task rewrites no plan, so leave out `rewrites`. The Desk proposes that."),
            (a => a.StepModels, "A task a Specialist proposes runs on the repository's models, so leave out `stepModels`."),
            (a => a.Reshapes, "A Specialist's task splits or rewrites no plan, so leave out `reshapes`."),
            (a => a.After, "A Specialist's proposal waits on no other work, so leave out `after`. Propose it once that work has merged."),
            (a => a.Rights, "A Specialist adds no right to a workflow's steps, so leave out `rights`."),
            (a => a.Mends, "A Specialist's task mends no failed step or follow-up, so leave out `mends`. The Desk proposes that."),
        ],
        DefaultWorkflow = SpecialistAgent.PlanWorkflow,
        MayGiveAnEmptyBudget = true,
        BudgetRefusal = "A budget is a whole number of weighted tokens, or left out for the repository's own.",
        Quoted = Desk.Brief,
        // The Desk gets a turn only at the gates of its own tasks, so such a gate here would promise a turn that never comes.
        DeskGateRefusal = (gate, assembled) => $"The gate `{gate}` goes to the Desk. In a task that a Specialist proposes, every gate goes to the person. "
            + (assembled ? "Leave `goesTo` out." : "Choose another workflow, or assemble one with `steps`."),
        Brief = (workflow, description) => SpecialistAgent.ProposedBrief(workflow, description, name),
        Closing = "You will be told at a later turn whether they approved it, changed it or turned it down, which gives you a turn.",
    };
}

/// <summary>
/// The checks a proposal of the Desk or of a Specialist passes, in one order, and the record of it. What a proposer may
/// not give is refused first, so the checks of it find nothing given.
/// </summary>
internal sealed class ProposalMaking(
    ISourceControl sourceControl, string root, SalonConfig? config, IReadOnlyList<string> workflows, TaskArchive archive,
    ProposalWaits waits, CatalogueFactory catalogues, ConversationHost host, ConversationSettings settings)
{
    /// <summary>The answer to give the proposer; where <c>Made</c> is false, why nothing was proposed.</summary>
    public (bool Made, string Text) Make(Proposer by, ProposalArguments given)
    {
        static (bool, string) No(string why) => (false, why);

        var withheld = by.Withheld.Where(w => !string.IsNullOrWhiteSpace(w.Argument(given))).Select(w => w.Refusal).ToList();
        if (withheld.Count > 0)
        {
            return No(string.Join(' ', withheld));
        }

        var (name, description, workflow, why) = (Trimmed(given.Name), Trimmed(given.Description), Trimmed(given.Workflow), Trimmed(given.Why));
        // The assembly reads the steps and loops as one document.
        var steps = string.IsNullOrWhiteSpace(given.Steps) && string.IsNullOrWhiteSpace(given.Loops)
            ? null
            : $$"""{"steps":{{Listed(given.Steps)}},"loops":{{Listed(given.Loops)}}}""";
        if (workflow.Length == 0 && steps is null)
        {
            workflow = by.DefaultWorkflow;
        }

        if (description.Length == 0)
        {
            return No("Say what the task is to do.");
        }

        if (TaskNames.NameRefusal(name) is { } unnamed)
        {
            return No($"{unnamed} Give the task a name of a few plain words, at most {TaskNames.Longest} characters.");
        }

        var (choices, unchosen) = Choices(given.StepModels);
        if (unchosen is not null)
        {
            return No(unchosen);
        }

        var (added, unadded) = AddedRights(given.Rights, assembling: steps is not null);
        if (unadded is not null)
        {
            return No(unadded);
        }

        Workflow? assembled = null;
        Workflow? named = null;
        // The named workflow as read, also where the proposal does not keep it.
        Workflow? asRead = null;
        if (steps is null)
        {
            if (!workflows.Contains(workflow))
            {
                return No($"'{by.Quoted(workflow)}' is not a workflow of this repository. There are: {string.Join(", ", workflows)}.");
            }

            (named, asRead, var unfit) = Named(workflow, added, choices);
            if (unfit is not null)
            {
                return No(unfit);
            }
        }
        else
        {
            (assembled, var unrunnable) = DeskRoom.Assemble(steps, workflow, config, workflows, choices);
            if (unrunnable is not null)
            {
                return No(unrunnable);
            }

            workflow = Assembly.Id;
        }

        var budget = given.Budget is null || (by.MayGiveAnEmptyBudget && given.Budget.Trim().Length == 0) ? "0" : given.Budget.Trim();
        if (!long.TryParse(budget, NumberStyles.None, CultureInfo.InvariantCulture, out var tokens))
        {
            return No(by.BudgetRefusal);
        }

        if (by.DeskGateRefusal is { } gated && (assembled ?? asRead)?.Steps.FirstOrDefault(s => s.GoesToDesk) is { } gate)
        {
            return No(gated(gate.Id, steps is not null));
        }

        MendedFailure? mending = null;
        if (!string.IsNullOrWhiteSpace(given.Mends))
        {
            if (Items(given.Builds).Length > 0 || !string.IsNullOrWhiteSpace(given.Rewrites) || Items(given.Reshapes).Length > 0)
            {
                return No("A task that mends a failed step or follow-up is a task of no plan. Give `mends` without `builds`, `rewrites` or `reshapes`.");
            }

            (mending, var unmendable) = Mending(given.Mends.Trim(), assembled ?? asRead);
            if (unmendable is not null)
            {
                return No(unmendable);
            }
        }

        var (building, rewriting, reshaping, unplanned) = PlansNamed(given, workflow);
        if (unplanned is not null)
        {
            return No(unplanned);
        }

        var (awaiting, unawaitable) = Awaited(given.After, building);
        if (unawaitable is not null)
        {
            return No(unawaitable);
        }

        var check = DeskRoom.CheckWrites(sourceControl, root, config, workflows, given.Writes ?? "", description, workflow, assembled ?? asRead);
        if (check.Refusal is { } unwritable)
        {
            if (check.Outside.Count + check.Protected.Count + check.Uncommitted.Count > 0)
            {
                var turn = ConversationHost.Read(settings.Directory).OpenTurn ?? 0;
                host.Record(settings, new ProposalRefused { Turn = turn, Name = name, Outside = check.Outside, Protected = check.Protected, Uncommitted = check.Uncommitted });
            }

            return No(unwritable);
        }

        // Last, once nothing else can refuse the call: a number given is not given again.
        string id;
        string? uncommitted;
        try
        {
            var main = SourceRepositories.Open(sourceControl, root).MainRootFolder;
            (var minted, uncommitted) = DeskRoom.MintProposalAddress(catalogues, main, config, ConversationHost.Read(settings.Directory));
            id = minted.ToString();
        }
        catch (Exception e) when (e is SalonSetupException or CatalogueException or SourceControlException or IOException or UnauthorizedAccessException)
        {
            return No($"The proposal could not be given an address: {e.Message}");
        }

        host.Record(settings, new TaskProposed
        {
            Id = id, Name = name, Description = by.Brief(workflow, description), Workflow = workflow, Assembled = assembled, Named = named, AddedRights = added, Budget = tokens,
            Where = Desk.Alongside, Why = why, Builds = building, Rewrites = rewriting, Reshapes = reshaping, After = awaiting.Count == 0 ? null : awaiting, Writes = check.Entries, Mends = mending,
        });
        var waiting = awaiting.Count == 0 ? "" : $" Once approved, it waits on {string.Join(", ", awaiting)} and is made when all have merged.";
        var notes = check.Notes.Count == 0 ? "" : $"\n{string.Join('\n', check.Notes.Select(n => $"- {n}"))}";
        return (true, $"Put to the user as proposal {id}. Nothing has started.{waiting} {by.Closing}{(uncommitted is null ? "" : $" {uncommitted}")}{notes}");
    }

    private static string Trimmed(string? text) => text?.Trim() ?? "";

    private static string Listed(string? json) => string.IsNullOrWhiteSpace(json) ? "[]" : json;

    private static string[] Items(string? list) => (list ?? "").Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);

    /// <summary>The model chosen for each step that <c>stepModels</c> names; null where it is not given.</summary>
    private (Dictionary<string, string>? Choices, string? Refusal) Choices(string? models)
    {
        if (string.IsNullOrEmpty(models))
        {
            return (null, null);
        }

        Dictionary<string, string> choices;
        try
        {
            using var document = JsonDocument.Parse(models);
            choices = document.RootElement.EnumerateObject().ToDictionary(p => p.Name, p => p.Value.GetString() ?? "");
        }
        catch (Exception e) when (e is JsonException or ArgumentException or InvalidOperationException)
        {
            return (null, "Give stepModels as an object mapping each agent step id to a model name, which may be followed by `:effort`.");
        }

        return config is null ? (null, "The repository's models could not be read.") : (choices, null);
    }

    /// <summary>The rights to add to the named workflow's steps, by step id; null where none are given.</summary>
    private (IReadOnlyDictionary<string, IReadOnlyList<StepRight>>? Added, string? Refusal) AddedRights(string? rights, bool assembling)
    {
        if (string.IsNullOrWhiteSpace(rights))
        {
            return (null, null);
        }

        if (assembling)
        {
            return (null, "`rights` goes with a named workflow only. Give assembled steps their rights in the steps themselves.");
        }

        IReadOnlyDictionary<string, IReadOnlyList<StepRight>>? added;
        try
        {
            added = SalonJson.ParseAddedRights(rights);
        }
        catch (JsonException)
        {
            return (null, """Give rights as an object mapping a step's id to a list of rights, such as { "plan": [ { "name": "search" } ] }. A right has a `name`, and for `web-read` either `hosts` or `any`. Give no other key, no null, and each step id and key once.""");
        }

        return config is null ? (null, "The repository's configuration could not be read, so no right can be added.") : (added, null);
    }

    /// <summary>A named workflow as the proposal keeps it, and as it was read.</summary>
    private (Workflow? Named, Workflow? AsRead, string? Refusal) Named(
        string workflow, IReadOnlyDictionary<string, IReadOnlyList<StepRight>>? added, Dictionary<string, string>? choices)
    {
        var named = DeskRoom.ReadNamed(root, workflow);
        var asRead = named;
        if (added is not null)
        {
            if (named is null)
            {
                return (null, null, $"The workflow '{workflow}' could not be read, so no right can be added.");
            }

            if (added.Keys.FirstOrDefault(step => named.FindStep(step) is null) is { } unknown)
            {
                return (null, null, $"The workflow '{workflow}' has no step '{Desk.Brief(unknown)}'. Its steps are: {string.Join(", ", named.Steps.Select(s => s.Id))}.");
            }

            named = Rights.Adding(named, added);
            var unoffered = named.Steps.SelectMany(s => Rights.Refusals(s, config!)).ToList();
            if (unoffered.Count > 0)
            {
                return (null, null, $"Those rights cannot be granted:\n{string.Join('\n', unoffered.Select(p => $"- {p}"))}");
            }
        }

        if (config is not null && named is not null)
        {
            var (bound, refused) = DeskRoom.BindNamed(named, config, choices);
            return (bound, asRead, refused);
        }

        if (choices is not null)
        {
            return (null, null, $"The workflow '{workflow}' could not be read.");
        }

        // Kept without a configuration only where the person must be shown its rights.
        return (named?.Steps.Any(s => s.Rights is { Count: > 0 }) == true ? named : null, asRead, null);
    }

    /// <summary>
    /// The plans and steps that <c>builds</c>, <c>rewrites</c> and <c>reshapes</c> name, as the proposal records them.
    /// Any plan refused refuses the proposal.
    /// </summary>
    private (IReadOnlyList<string>? Building, string? Rewriting, IReadOnlyList<string>? Reshaping, string? Refusal) PlansNamed(ProposalArguments given, string workflow)
    {
        var (built, reshaped) = (Items(given.Builds), Items(given.Reshapes));
        var rewrites = string.IsNullOrWhiteSpace(given.Rewrites) ? null : given.Rewrites;
        if (built.Length == 0 && rewrites is null && reshaped.Length == 0)
        {
            return default;
        }

        IReadOnlyList<string>? building = null;
        string? rewriting = null;
        IReadOnlyList<string>? reshaping = null;
        try
        {
            var repository = SourceRepositories.Open(sourceControl, root);
            var prefix = Addresses.PrefixFor((config ?? ConfigLoader.Load(repository.RootFolder)).Prefix, Path.GetFileName(repository.RootFolder));
            var head = repository.Head();
            if (built.Length > 0)
            {
                building = PlanTasks.ForBuilding(repository, built, prefix, head, archive);
            }

            if (rewrites is not null)
            {
                rewriting = string.Join(", ", PlanTasks.ForRewriting(repository, rewrites, workflow, prefix, head, archive).Select(r => r.Plan.ToString()));
            }

            if (reshaped.Length > 0)
            {
                reshaping = PlanTasks.ForReshaping(repository, reshaped, prefix, head);
            }
        }
        catch (SalonSetupException e)
        {
            return (null, null, null, e.Message);
        }
        catch (Exception e) when (e is SourceControlException or IOException or UnauthorizedAccessException)
        {
            return (null, null, null, $"The repository could not be read: {e.Message}");
        }

        // One another checkout's Desk left open cannot be answered here, so it holds no step back.
        if (building is not null && ConversationHost.Read(settings.Directory).ToldTo(GateSources.CheckoutOf(root)).Proposals.Where(p => p.Open || p.Waiting).FirstOrDefault(p => p.Asked.Builds?.Any(held => building.Any(step => PlanTasks.Overlaps(held, step))) == true) is { } open)
        {
            return (null, null, null, $"Proposal {open.Asked.Id}, which waits on the user or on other work, builds {string.Join(", ", open.Asked.Builds!)}.");
        }

        return (building, rewriting, reshaping, null);
    }

    /// <summary>The work that <c>after</c> names, which the proposal waits on once approved. Any refused refuses the proposal.</summary>
    private (List<string> Awaiting, string? Refusal) Awaited(string? after, IReadOnlyList<string>? building)
    {
        var awaiting = new List<string>();
        foreach (var item in Items(after))
        {
            if (Addresses.ParseAfter(item) is not { Thing.Kind: Addresses.Task or Addresses.Proposal or Addresses.Plan } read)
            {
                return (awaiting, $"'{Desk.Brief(item)}' cannot be waited on. Give a task (SAL-TK-n), a proposal (SAL-PR-n) or a plan's step or gate (SAL-PL-63f).");
            }

            var address = read.ToString();
            if (!awaiting.Contains(address, StringComparer.Ordinal))
            {
                awaiting.Add(address);
            }
        }

        foreach (var address in awaiting)
        {
            var state = waits.StateOf(address);
            if (state.Standing == AwaitedStanding.Unknown)
            {
                return (awaiting, $"The proposal cannot wait on {address}. {state.Reason}");
            }

            if (Addresses.Parse(address) is { Kind: Addresses.Proposal } proposal
                && !ConversationHost.Read(settings.Directory).ToldTo(GateSources.CheckoutOf(root)).Proposals.Any(p => Addresses.Parse(p.Asked.Id) == proposal))
            {
                return (awaiting, $"The proposal cannot wait on {address}: it is a proposal of another checkout's Desk, which this Desk cannot see.");
            }

            if (state.Standing == AwaitedStanding.Done)
            {
                return (awaiting, $"The proposal cannot wait on {address}: it is done already. {state.Reason}");
            }

            if (state.Standing == AwaitedStanding.EndedUnmerged)
            {
                return (awaiting, $"The proposal cannot wait on {address}: it ended without being merged. {state.Reason}");
            }

            if (Addresses.ParseAfter(address) is { Letter: not null } && building?.FirstOrDefault(step => PlanTasks.Overlaps(step, address)) is { } built)
            {
                return (awaiting, $"The proposal cannot wait on {address}: it builds {built} itself.");
            }
        }

        return (awaiting, null);
    }

    /// <summary>The failure that a proposal to mend this step or follow-up would mend, or why it may mend none.</summary>
    private (MendedFailure? Failure, string? Refusal) Mending(string mends, Workflow? workflow)
    {
        var record = Addresses.Parse(mends) is { Kind: Addresses.FollowUp } address ? address : (Address?)null;
        var parsed = Addresses.ParseStep(mends);
        if (parsed is null && record is null)
        {
            return (null, $"'{Desk.Brief(mends)}' is no step of a plan and no follow-up. Give `mends` the full address of a step or part, such as SAL-PL-5c, or of a follow-up, such as SAL-FU-1.");
        }

        if (workflow is null || DeskRoom.AuthorScopes(workflow).Count == 0)
        {
            return (null, "The workflow writes nothing, so its task can mend nothing. Choose one that changes files.");
        }

        if (record is { } followUp)
        {
            return MendingRecord(followUp);
        }

        var step = parsed!.Value;

        try
        {
            var state = new PlanLog(root, step.Plan).State();
            var repository = SourceRepositories.Open(sourceControl, root);
            var standing = state is { Approved: true, Declined: null } && PlanEscalations.Judged(repository, state) is { } document
                ? HumanSteps.Standing(document, state).FirstOrDefault(failure => failure.Letter == step.Letter)
                : null;
            if (standing is null || HumanSteps.MendOf(state, standing) is not null)
            {
                return (null, $"{step} has no standing failure, so there is nothing to mend.");
            }

            // A merged mend of an earlier failure is done with; any other holds the step.
            if (waits.Mends(step.Plan, state.Into).FirstOrDefault(mend => mend.Of.Step == step.ToString() && (mend.Commit is null || mend.Of.Failure == standing.Seq)) is { } other)
            {
                return (null, $"Proposal {other.Proposal} mends {step} and is still open. A step has one mend at a time.");
            }

            return (new MendedFailure(step.ToString(), standing.Seq), null);
        }
        catch (Exception e) when (e is SalonSetupException or SourceControlException or IOException or UnauthorizedAccessException or JsonException)
        {
            return (null, $"{step} could not be read: {e.Message}");
        }
    }

    private (MendedFailure? Failure, string? Refusal) MendingRecord(Address record)
    {
        try
        {
            var repository = SourceRepositories.Open(sourceControl, root);
            if (repository.ReadFileAt(repository.Head(), FollowUpRecord.PathOf(record)) is not { } text
                || FollowUpRecord.Read(record, text) is not { Standing: { } standing } read
                || read.MendOf(standing) is not null)
            {
                return (null, $"{record} has no standing failure, so there is nothing to mend.");
            }

            // A merged mend of an earlier failure is done with; any other holds the record.
            if (waits.MendsOfRecord(record, repository.CheckedOutBranch()).FirstOrDefault(mend => mend.Commit is null || mend.Of.Failure == standing) is { } other)
            {
                return (null, $"Proposal {other.Proposal} mends {record} and is still open. A follow-up has one mend at a time.");
            }

            return (new MendedFailure(record.ToString(), standing), null);
        }
        catch (Exception e) when (e is SalonSetupException or SourceControlException or IOException or UnauthorizedAccessException or JsonException)
        {
            return (null, $"{record} could not be read: {e.Message}");
        }
    }
}
