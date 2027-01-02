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
/// Sends one notice for each wait that begins, of a thing that waits on the person by <see cref="WaitRule"/> and the open
/// items of the chats. A notice says the kind of thing, the repository and a name, and no other text of the work.
/// </summary>
internal sealed class PhoneNotices(DeskFeed feed, FolderTaskFeed tasks, NoticeRecord record, WebPush push, ILogger<PhoneNotices> logger) : BackgroundService
{
    /// <param name="On">What it rests on, as <see cref="ReadSource.Unread"/> names it.</param>
    /// <param name="Silent">It is told by another notice, and is only recorded.</param>
    /// <param name="Keeps">As <see cref="WaitingThing.Keeps"/> says it.</param>
    internal sealed record Notice(
        string Id, string Source, IReadOnlyList<string> On, string Kind, string Repository, string Name, string Url, bool Silent = false, bool Keeps = false);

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

    /// <summary>The text of each notice that is due now. Each wait is recorded as begun before its text is returned.</summary>
    internal IReadOnlyList<string> Due()
    {
        try
        {
            var found = tasks.Found;
            // Taken before the world, so that no source counts as read whose things the world does not hold yet, and
            // the conversations are those of the reading that says which were read.
            var chats = feed.LastRead;
            var read = feed.ReadSources(chats);
            var waiting = Waiting(feed.World, tasks.Tasks, tasks.Plans, id => feed.Conversation(id, chats));
            // A wait ends only on what was read and left out of the same world. The change that moved it brings another look.
            if (!ReferenceEquals(found, tasks.Found))
            {
                return [];
            }

            var taken = record.Take([.. waiting.Select(notice => new WaitingThing(notice.Id, notice.Source, notice.On, notice.Keeps))], read)
                .ToHashSet(StringComparer.Ordinal);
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

    /// <summary>
    /// Everything that waits on the person, each as its notice and by a name of its own. A number that a log or a chat
    /// gives a thing is part of its name, so that two waits of it with no look between them are told apart.
    /// </summary>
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
            if (node.Kind is not (NodeKind.Task or NodeKind.Desk or NodeKind.Specialist or NodeKind.Plan or NodeKind.PlanStep or NodeKind.FollowUp))
            {
                continue;
            }

            var key = node.Repository ?? "";
            var source = node.Kind == NodeKind.Specialist ? DeskFeed.SpecialistSource(key) : key;
            var repository = repositories.GetValueOrDefault(key, key);
            var view = views.GetValueOrDefault(node.Id);
            var followUp = node.FollowUp;
            // A record's follow-up is of no plan's step, whatever it follows.
            var planId = followUp is { Record: not null } ? null
                : followUp is not null ? WorldView.PlanNodeId(key, followUp.Follows)
                : node.Kind == NodeKind.PlanStep ? node.Parent
                : node.Id;
            var plan = planId is null ? null : plans.GetValueOrDefault(planId);
            var name = node.Kind switch
            {
                NodeKind.Desk => "Desk",
                NodeKind.Task => view is null ? node.Label : NameOf(view),
                NodeKind.Plan or NodeKind.PlanStep or NodeKind.FollowUp when plan is not null => NameOf(plan),
                NodeKind.FollowUp when followUp is { Record: { } record } => record.Title,
                _ => node.Label,
            };

            // What the node's conversation rests on: a task's questions are read with the task. A plan owner's holds the
            // plan's choices too, which may rest on what the plan comes after outside it.
            string[] talk = node.Kind switch
            {
                NodeKind.Task => [node.Id],
                NodeKind.Plan => [DeskFeed.TalkOf(node.Id), node.Id, FolderTaskFeed.AfterOf(node.Id)],
                _ => [DeskFeed.TalkOf(node.Id)],
            };
            var open = node.Kind is NodeKind.PlanStep or NodeKind.FollowUp ? [] : conversation(node.Id)?.OpenWidgets.ToList() ?? [];
            foreach (var item in open)
            {
                var about = name;
                var silent = false;
                var on = talk;
                if (item.Widget is EscalationWidget escalation)
                {
                    var task = escalation.TaskId is { } taskId ? WorldView.TaskNodeId(key, taskId) : null;
                    var planNode = WorldView.PlanNodeId(key, escalation.Plan);
                    about = task is not null && views.TryGetValue(task, out var of) ? NameOf(of)
                        : plans.TryGetValue(planNode, out var whose) ? NameOf(whose)
                        : escalation.Plan.ToString();
                    silent = task is not null && stopped.Contains(task);
                    on = task is null ? [.. talk, FolderTaskFeed.EscalationsOf(planNode)] : [.. talk, FolderTaskFeed.EscalationsOf(planNode), task];
                }
                else if (item.Widget is PassedWidget)
                {
                    on = [.. talk, DeskFeed.SpecialistSource(key)];
                }

                waiting.Add(new Notice($"{node.Id} {item.Id}", source, on, item.Widget!.Label, repository, about, Address("talk", node.Id), silent));
            }

            // A resume ends the stop and not the wait, so an attempt that meets the limit again is not told again.
            if (node.Kind == NodeKind.Task && view is { Finished: false, LimitRecord: > 0 and var limited })
            {
                var stands = WaitRule.Counted(node) && view is { Outcome: TaskOutcome.ProviderLimit, GivenUp: false };
                waiting.Add(new Notice(
                    $"{node.Id} limit:{limited}", source, [node.Id], "Usage limit", repository, name, Address("at", node.Id), Keeps: !stands));
            }

            if (!WaitRule.Counted(node))
            {
                continue;
            }

            string[] restsOn = followUp is { Record: not null } ? [node.Id, FolderTaskFeed.RecordsOf(key)]
                : node.Kind is NodeKind.PlanStep or NodeKind.FollowUp ? [planId!]
                : [node.Id];
            if (plan is { Unapproved: true })
            {
                restsOn = [.. restsOn, FolderTaskFeed.UnapprovedOf(key)];
            }

            // A follow-up's turn goes by the name of its step's, so that neither a landing nor an upgrade tells it again.
            var named = followUp is { Letter: { } ofStep } ? WorldView.PlanStepNodeId(key, followUp.Follows, ofStep.Split('.')[0]) : node.Id;

            void Add(string id, string kind, params string[] also) =>
                waiting.Add(new Notice($"{named} {id}", source, [.. restsOn, .. also], kind, repository, name, Address("at", node.Id)));

            var before = waiting.Count;
            if (node.Kind == NodeKind.Task && view is not null)
            {
                if (view.Outcome == TaskOutcome.AwaitingGate)
                {
                    Add($"gate:{view.GateRecord}", "Gate");
                }

                if (view.MergeWaits && view.Queued is null)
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
                    // A stop at the limit is told above.
                    if (view.Outcome == TaskOutcome.Escalated)
                    {
                        Add($"escalated:{view.EscalationRecord}", "Escalation");
                    }
                    else if (view.Outcome == TaskOutcome.BudgetExceeded)
                    {
                        Add($"budget:{view.BudgetRecord}", "Out of budget");
                    }
                }

                if (waiting.Count == before && open.Count == 0 && !stopped.Contains(node.Id) && WaitRule.Task(view))
                {
                    Add("waits", "Waiting");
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
                    // Each under the name of its item, so the conversation read later does not tell it again.
                    foreach (var letter in plan.AskedOfYou)
                    {
                        Add($"{plan.Address}{letter}", "Choice", DeskFeed.TalkOf(node.Id), FolderTaskFeed.AfterOf(node.Id));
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

                // Whose turn it is rests also on what the step comes after outside its plan.
                if (step.YourTurn)
                {
                    Add("turn", "Your step", FolderTaskFeed.AfterOf(planId!));
                }

                foreach (var part in step.Parts.Where(part => part.YourTurn))
                {
                    Add($"turn:{part.Letter}", "Your step", FolderTaskFeed.AfterOf(planId!));
                }
            }
            // A failed one sends none of its own.
            else if (followUp is { State: FollowUpState.Ready, Letter: { } of })
            {
                Add(of.Contains('.') ? $"turn:{of}" : "turn", "Your step", FolderTaskFeed.AfterOf(planId!));
            }
            else if (followUp is { State: FollowUpState.Ready })
            {
                Add("due", "Follow-up");
            }
        }

        return waiting;
    }

    private static string NameOf(TaskView task) => task.Name is { Length: > 0 } name ? name : task.Reference;

    private static string NameOf(PlanView plan) => plan.Title is { Length: > 0 } title ? title : plan.Address.ToString();

    // A question or a choice is answered in the command bar, and everything else on the page, at its node.
    private static string Address(string parameter, string node) => $"/plane?{parameter}={Uri.EscapeDataString(node)}";
}
