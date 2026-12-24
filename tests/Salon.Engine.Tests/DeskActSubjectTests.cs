using Salon.Core;
using Salon.Engine;

namespace Salon.Engine.Tests;

/// <summary>What the Desk's turn from salon is said to be about: the address of the task or plan behind its cause.</summary>
public sealed class DeskActSubjectTests : IDisposable
{
    private static readonly DateTimeOffset Noon = new(2026, 12, 4, 12, 0, 0, TimeSpan.Zero);

    private readonly SimulatedTestRepo _repo = new();
    private readonly string _data = Path.Combine(Path.GetTempPath(), "salon-tests", "desk-" + Guid.NewGuid().ToString("N")[..12]);
    private readonly DeskRoom _room;
    private readonly ConversationHost _host = TestEngine.Conversations();

    public DeskActSubjectTests() => _room = TestEngine.DeskRoom(_data, "atlas", _repo.Root, ["direct"], "model-a", sourceControl: _repo.Source);

    public void Dispose()
    {
        _repo.Dispose();
        if (Directory.Exists(_data))
        {
            Directory.Delete(_data, recursive: true);
        }
    }

    private void Start(string id, Workflow workflow, params TaskEvent[] events)
    {
        var folder = Path.Combine(_repo.TasksDirectory, id);
        Directory.CreateDirectory(folder);
        File.WriteAllText(Path.Combine(folder, "workflow.json"), SalonJson.Serialize(workflow));
        var log = new EventStore(Path.Combine(folder, "events.jsonl"));
        var seq = 0;
        TaskEvent started = new TaskStarted { TaskId = id, WorkflowId = workflow.Id, BaseCommit = "1111111111", TaskBranch = $"salon/{id}", DispatchedBy = Desk.Dispatcher };
        foreach (var e in new[] { started }.Concat(events))
        {
            log.Append(e with { Seq = ++seq, At = Noon.AddMinutes(seq) });
        }
    }

    private void Tell(string key, long line = 5) => _host.Record(_room.Settings, new OwnerTold { Key = key, Line = line });

    [Fact]
    public void An_escalated_task_is_named_by_its_id()
    {
        Start("SAL-TK-1", Templates.Load("reviewed"), new Escalated { StepId = "implement", Reason = "stuck" });

        Assert.Equal(ActCauses.Escalation, _room.ActCause());
        Assert.Equal("SAL-TK-1", _room.ActSubject());
    }

    [Fact]
    public void A_plan_the_desk_waits_on_is_named_by_its_address()
    {
        Tell("plan:SAL-PL-7:task:SAL-TK-2:escalated:1");

        Assert.Equal(ActCauses.Escalation, _room.ActCause());
        Assert.Equal("SAL-PL-7", _room.ActSubject());
    }

    [Fact]
    public void The_oldest_plan_told_is_the_one_named()
    {
        Tell("plan:SAL-PL-9:x", 6);
        Tell("plan:SAL-PL-8:x", 5);

        Assert.Equal("SAL-PL-8", _room.ActSubject());
    }

    [Fact]
    public void A_task_at_a_gate_that_goes_to_the_desk_is_named_by_its_id()
    {
        var gate = new Step { Id = "approve", Kind = StepKind.HumanGate, GoesTo = GateTo.Desk };
        Start("SAL-TK-3", new Workflow { Id = "gated", Steps = [gate, new Step { Id = "last", Kind = StepKind.HumanGate }] }, new GateOpened { StepId = "approve" });

        Assert.Equal(ActCauses.Gate, _room.ActCause());
        Assert.Equal("SAL-TK-3", _room.ActSubject());
    }

    [Fact]
    public void A_task_a_specialist_raised_is_named_by_its_id_and_not_by_the_rest_of_its_key()
    {
        Tell("specialist:task:SAL-TK-5:waiting:2");

        Assert.Equal(ActCauses.Specialist, _room.ActCause());
        Assert.Equal("SAL-TK-5", _room.ActSubject());
    }

    [Fact]
    public void A_specialists_own_matter_and_a_desk_with_nothing_due_have_no_subject()
    {
        Assert.Null(_room.ActSubject());

        Tell("specialist:docs:gap:1");

        Assert.Equal(ActCauses.Specialist, _room.ActCause());
        Assert.Null(_room.ActSubject());
    }
}
