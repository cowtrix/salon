using System.Text.Json;
using System.Threading.Channels;
using Salon.Core;
using Salon.Engine;
using Salon.UI;

namespace Salon.Host;

/// <summary>How notices reach a push service.</summary>
public sealed record PushTransport(HttpMessageHandler Handler);

/// <summary>A paired device's own notices: the id is the sign-in's, so a page can subscribe no device but its own.</summary>
internal sealed class DeviceNotices(WebPush push, Reach reach, string device, ILogger<DeviceNotices> logger) : IPhoneNotices
{
    public string? Key()
    {
        try
        {
            return push.PublicKey();
        }
        catch (ReachException e)
        {
            logger.LogWarning(e, "No device can ask for notices.");
            return null;
        }
    }

    public bool Subscribe(string endpoint, string p256dh, string auth)
    {
        try
        {
            return reach.Subscribe(device, new PushSubscription(endpoint, p256dh, auth));
        }
        catch (ReachException e)
        {
            logger.LogWarning("Device {Device} was not subscribed to notices: {Why}", device, e.Message);
            return false;
        }
    }
}

/// <summary>
/// Sends one notice for each thing that comes to wait on the person, by <see cref="WaitRule"/> and the open items of the
/// chats. A notice says the kind of thing, the repository and a name, and no other text of the work.
/// </summary>
internal sealed class PhoneNotices(DeskFeed feed, FolderTaskFeed tasks, NoticeRecord record, WebPush push, ILogger<PhoneNotices> logger) : BackgroundService
{
    /// <param name="Of">What it is read from, as <see cref="ReadSource.Unread"/> names it.</param>
    /// <param name="Silent">It is told by another notice, and is only recorded.</param>
    internal sealed record Notice(string Id, string Source, string Of, string Kind, string Repository, string Name, string Url, bool Silent = false);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var changes = Channel.CreateBounded<bool>(new BoundedChannelOptions(1) { FullMode = BoundedChannelFullMode.DropWrite });
        void Changed() => changes.Writer.TryWrite(true);
        feed.Changed += Changed;
        Changed();
        try
        {
            await foreach (var _ in changes.Reader.ReadAllAsync(stoppingToken))
            {
                await LookAsync(stoppingToken);
            }
        }
        finally
        {
            feed.Changed -= Changed;
        }
    }

    /// <summary>The text of each notice that is due now. Each is recorded as taken before it is returned.</summary>
    internal IReadOnlyList<string> Due()
    {
        try
        {
            // Taken before the world, so that no source counts as read whose things the world does not hold yet.
            var read = feed.ReadSources();
            var waiting = Waiting(feed.World, tasks.Tasks, tasks.Plans, feed.Conversation);
            var taken = record.Take([.. waiting.Select(notice => new WaitingThing(notice.Id, notice.Source, notice.Of))], read).ToHashSet(StringComparer.Ordinal);
            return
            [
                .. waiting.Where(notice => !notice.Silent && taken.Remove(notice.Id))
                    .Select(notice => JsonSerializer.Serialize(new { title = notice.Kind, body = $"{notice.Repository} · {notice.Name}", url = notice.Url })),
            ];
        }
        catch (Exception e)
        {
            logger.LogWarning(e, "What waits could not be read for notices.");
            return [];
        }
    }

    private async Task LookAsync(CancellationToken stopping)
    {
        foreach (var text in Due())
        {
            try
            {
                foreach (var failure in await push.SendAsync(text, stopping))
                {
                    logger.LogWarning("A notice was not sent to device {Device}: {Reason}", failure.Device, failure.Reason);
                }
            }
            catch (Exception e) when (!stopping.IsCancellationRequested)
            {
                logger.LogWarning(e, "A notice was not sent.");
            }
        }
    }

    /// <summary>Everything that waits on the person, each as its notice and by an identity of its own.</summary>
    internal static List<Notice> Waiting(
        WorldView world, IReadOnlyList<TaskView> tasks, IReadOnlyList<RepositoryPlan> repositoryPlans, Func<string, Conversation?> conversation)
    {
        var views = tasks.DistinctBy(t => WorldView.TaskNodeId(t.Repository, t.TaskId))
            .ToDictionary(t => WorldView.TaskNodeId(t.Repository, t.TaskId), StringComparer.Ordinal);
        var plans = repositoryPlans.DistinctBy(p => WorldView.PlanNodeId(p.Repository, p.Plan.Address))
            .ToDictionary(p => WorldView.PlanNodeId(p.Repository, p.Plan.Address), p => p.Plan, StringComparer.Ordinal);
        var repositories = world.Nodes.Where(n => n.Kind == NodeKind.Repository)
            .DistinctBy(n => n.Repository ?? "")
            .ToDictionary(n => n.Repository ?? "", n => n.Label, StringComparer.Ordinal);

        List<Notice> waiting = [];
        // The tasks whose stop the person is told of by the task itself, so that its escalation passed up is not told again.
        var stopped = new HashSet<string>(StringComparer.Ordinal);

        // Tasks first, so that the stopped ones are known when the Desk's escalations are read.
        foreach (var node in world.Nodes.OrderBy(n => n.Kind == NodeKind.Task ? 0 : 1))
        {
            if (node.Kind is not (NodeKind.Task or NodeKind.Desk or NodeKind.Specialist or NodeKind.Plan or NodeKind.PlanStep))
            {
                continue;
            }

            var key = node.Repository ?? "";
            var source = node.Kind == NodeKind.Specialist ? DeskFeed.SpecialistSource(key) : key;
            var repository = repositories.GetValueOrDefault(key, key);
            var view = views.GetValueOrDefault(node.Id);
            var planId = node.Kind == NodeKind.PlanStep ? node.Parent : node.Id;
            var plan = planId is null ? null : plans.GetValueOrDefault(planId);
            var name = node.Kind switch
            {
                NodeKind.Desk => "Desk",
                NodeKind.Task => view is null ? node.Label : NameOf(view),
                NodeKind.Plan or NodeKind.PlanStep when plan is not null => NameOf(plan),
                _ => node.Label,
            };

            var open = node.Kind == NodeKind.PlanStep ? [] : conversation(node.Id)?.OpenWidgets.ToList() ?? [];
            foreach (var item in open)
            {
                var about = name;
                var silent = false;
                // A task's questions are read with the task, and a plan's choices with the plan.
                var read = node.Kind == NodeKind.Task || plan is not null && item.Id.StartsWith(plan.Address.ToString(), StringComparison.Ordinal)
                    ? node.Id
                    : DeskFeed.TalkOf(node.Id);
                if (item.Widget is EscalationWidget escalation)
                {
                    var task = escalation.TaskId is { } taskId ? WorldView.TaskNodeId(key, taskId) : null;
                    var planNode = WorldView.PlanNodeId(key, escalation.Plan);
                    about = task is not null && views.TryGetValue(task, out var of) ? NameOf(of)
                        : plans.TryGetValue(planNode, out var whose) ? NameOf(whose)
                        : escalation.Plan.ToString();
                    silent = task is not null && stopped.Contains(task);
                    read = FolderTaskFeed.EscalationsOf(planNode);
                }

                // A held proposal waits again, having waited when it was asked, and so may a plan's choice.
                var again = item.Widget is ProposalWidget { State: ProposalState.Held } ? " held"
                    : plan is not null ? AskedAgain(plan, item.Id)
                    : "";
                waiting.Add(new Notice($"{node.Id} {item.Id}{again}", source, read, item.Widget!.Label, repository, about, Address("talk", node.Id), silent));
            }

            if (!WaitRule.Counted(node))
            {
                continue;
            }

            var readFrom = node.Kind == NodeKind.PlanStep ? planId! : node.Id;
            void Add(string id, string kind) => waiting.Add(new Notice($"{node.Id} {id}", source, readFrom, kind, repository, name, Address("at", node.Id)));

            var before = waiting.Count;
            if (node.Kind == NodeKind.Task && view is not null)
            {
                if (view.Outcome == TaskOutcome.AwaitingGate)
                {
                    Add($"gate:{view.GateRecord}", "Gate");
                }

                if (view.MergeWaits)
                {
                    Add($"merge:{view.ApprovedRecord}", "Merge");
                }

                if (view.LeftStalled)
                {
                    Add($"stalled:{view.DiedRecord}", "Stalled task");
                }

                if (view is { Finished: false, GivenUp: false, Outcome: TaskOutcome.Escalated or TaskOutcome.BudgetExceeded or TaskOutcome.ProviderLimit })
                {
                    stopped.Add(node.Id);
                    var (id, kind) = view.Outcome switch
                    {
                        TaskOutcome.Escalated => ($"escalated:{view.EscalationRecord}", "Escalation"),
                        TaskOutcome.BudgetExceeded => ($"budget:{view.BudgetRecord}", "Out of budget"),
                        _ => ($"limit:{view.LimitRecord}", "Usage limit"),
                    };
                    Add(id, kind);
                }

                if (waiting.Count == before && open.Count == 0 && WaitRule.Task(view))
                {
                    // The last question asked: the log grows while the task waits, and this does not.
                    Add($"waits:{view.Questions.Select(question => question.Number).DefaultIfEmpty().Max()}", "Waiting");
                }
            }
            else if (node.Kind == NodeKind.Plan && plan is not null)
            {
                if (plan.Unapproved)
                {
                    Add("approve", "Plan to approve");
                }

                if (plan.Change is { } change)
                {
                    Add($"change:{change.Number}", "Plan change");
                }

                // A choice asked of the person is told as the item of the owner's conversation that it also is.
                if (waiting.Count == before && open.Count == 0 && WaitRule.Plan(plan))
                {
                    // Each under the identity of its item, so the conversation read later does not tell it again.
                    foreach (var letter in plan.AskedOfYou)
                    {
                        var item = $"{plan.Address}{letter}";
                        Add($"{item}{AskedAgain(plan, item)}", "Choice");
                    }
                }
            }
            else if (node.Kind == NodeKind.PlanStep && plan is not null && plan.Steps.FirstOrDefault(s => s.Letter == node.Letter) is { } step)
            {
                // A gate whose branch has moved off the shown commit displays no landing until it is shown again.
                if (step.State == PlanStepState.AtGate && plan.Landing is { Waits: true } shown && shown.Gate == step.Letter)
                {
                    Add($"gate:{shown.Since}", "Gate");
                }

                if (plan.Landing is { Refused: not null } landing && landing.Gate == step.Letter)
                {
                    Add($"refused:{landing.Since}", "Landing");
                }

                if (step.YourTurn)
                {
                    Add($"turn:{TurnSince(plan, step)}", "Your step");
                }

                foreach (var part in step.Parts.Where(part => part.YourTurn))
                {
                    Add($"turn:{part.Letter}:{TurnSince(plan, part)}", "Your step");
                }
            }
        }

        return waiting;
    }

    // A step is the person's again after its failure is mended, or after a reverted landing takes back what they did.
    private static long TurnSince(PlanView plan, PlanStepView step) =>
        Math.Max(plan.UndoneAt.GetValueOrDefault(step.Letter), step.Mend is null ? 0 : step.Standing!.Seq);

    // A choice is asked again after a reverted landing takes back its answer, or once it changes so that the answer no
    // longer fits.
    private static string AskedAgain(PlanView plan, string item)
    {
        var address = plan.Address.ToString();
        if (!item.StartsWith(address, StringComparison.Ordinal))
        {
            return "";
        }

        var letter = item[address.Length..];
        var reverted = plan.UndoneAt.TryGetValue(letter, out var since) ? $" {since}" : "";
        var choice = plan.Choices.Concat(plan.Landing?.Choices ?? []).FirstOrDefault(c => c.Choice.Step == letter);
        return choice?.OutgrownAnswer is { } answer ? $"{reverted} changed:{answer}" : reverted;
    }

    private static string NameOf(TaskView task) => task.Name is { Length: > 0 } name ? name : task.Reference;

    private static string NameOf(PlanView plan) => plan.Title is { Length: > 0 } title ? title : plan.Address.ToString();

    // A question or a choice is answered in the command bar, and everything else on the page, at its node.
    private static string Address(string parameter, string node) => $"/plane?{parameter}={Uri.EscapeDataString(node)}";
}
