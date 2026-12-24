---
task: 20261224-1522-reviewed
address: SAL-TK-807
workflow: reviewed
steps: SAL-PL-76j
stopped: reviewed
started: 2026-12-24T04:22:44Z
ended: 2026-12-24T04:27:47Z
branch: sal/tk-807
base: aaef376b3419d392c708f1629e0ba26be828de49
tokens: 124605
by-model: claude-opus-5-5=34324, claude-sonnet-5-5=55957
budget: 0
---

# Task 20261224-1522-reviewed

## Task

> This step ties each escalation the Desk passed to the person to the Desk's turn that passed it. It takes the time and the row from the Desk's own `PassedUp` event, instead of the time this server first saw it. A restart then no longer moves the escalation. The Desk's conversation stays un-`Rowed` in this step (SAL-PL-76k sets that), so the page looks the same until then; the `Row` and `Belongs` are data for that step.
>
> Starting files and members:
> - `src/Salon.UI/EscalationWidgets.cs`:
>   - `Items(repository, plans, seen, now)` (line 39) gives each waiting escalation `seen`'s earlier `At`, or `now` (line 50). This is the restart bug.
>   - It ends the ones no longer waiting (line 54) and orders by `At` (line 59).
>   - `ItemId(plan, key)` (line 18) and `Of(...)` (line 21).
> - `src/Salon.Host/DeskFeed.cs`:
>   - `Conversation(id)` calls `EscalationWidgets.Items(desk.Key, _tasks.Plans, _escalations, _time.GetUtcNow())` (about line 493) for the Desk;
>   - `_escalations` is at about line 444;
>   - the Desk's `ConversationState` is the `state` read there.
> - `src/Salon.Core/Conversation.cs`, `ConversationState.PassedAt` (about line 530; key → `PassedAtEntry(Seq, At, Turn)`) and `RowOf(int turn)` (about line 541).
> - `src/Salon.Engine/DeskRoom.cs`, `PassUp` (about lines 493–560). This answers the plan's 'Open' question about keys: for a plan's escalation the Desk records `PassedUp { Key = Escalations.DeskKey(plan, e.Key) }` (line 547/557), where `e.Key` is the escalation's key in the plan's log, the one `PlanEscalationView.Key` and `ItemId` use. Read `Escalations.DeskKey` in `src/Salon.Core/Escalations.cs` (outside territory: read only) to confirm. Say in your last message what you found.
> - `src/Salon.Mock/MockWorld.cs`, about line 360, also calls `Items`. Keep it building.
> - `docs/salon/concepts/SAL-CN-3-escalation.md`, under "In a plan", the sentence "The person answers in the command bar: an escalation that waits on the person is a pending item in the conversation of the one who passed it up…". Add that on a wide page it stands beside the Desk's message of the turn that passed it up, at that time, and with none it stands in a row of its own saying what it belongs to.
>
> Settled:
> - **Matching.** Match each escalation to its pass-up by `Escalations.DeskKey(plan.Address, escalation.Key)` in the Desk's `state.PassedAt`. If the keys turn out not to match, match by plan and task or step instead, and say so.
> - **Found.** The widget's `At` is the pass-up's `At`. The item's `Row` is `"m" + state.RowOf(turn).Seq` where the pass-up has a turn and that turn has a message, else null with a `Belongs`.
> - **Not found.**
>   - Keep today's rule (`seen`'s earlier time, else `now`), with no `Row`.
>   - The item's `Belongs` is "Escalation of X", with X the task's reference (the feed turns a task id into its reference as `EvidenceOf` does), else the step or plan.
> - **API.** Give `Items` what it needs (the Desk's `ConversationState`, or a lookup) as a new optional parameter. MockWorld may pass none, which keeps today's behaviour.
> - **Ended.** An ended escalation keeps its `Row`, `Belongs` and `At`.
> - **Unchanged.** Order and ids stay as they are. The Desk's conversation is not set `Rowed`.
>
> Tests, first tier:
> - In `tests/Salon.Host.Tests/`, copy `DeskTests.An_escalation_the_Desk_passed_to_the_person_is_open_in_the_Desks_chat_and_ended_once_the_plans_budget_is_raised` (`tests/Salon.Host.Tests/DeskTests.cs`, about line 1366). It builds a plan escalation passed to the person and reads the Desk's conversation. Write into the Desk's log a `TurnStarted`, a `Said` from the agent and the `PassedUp` with the Desk's key. Cover:
>   - the escalation's time does not change when a new `DeskFeed` (a new server) is built, and equals the pass-up's time;
>   - it has the `Row` of that turn's last message;
>   - an escalation with no pass-up has no `Row` and `Belongs` "Escalation of …";
>   - an ended escalation keeps its `Row`.
> - Unit tests of `Items` are in `tests/Salon.UI.Tests/EscalationItemsTests.cs`. Keep them passing, and add one there if it is simpler.
>
> Done when `dotnet build` and the first tier pass.
>
> The step's line, as the user approved it: **Escalation tied to the Desk's turn.** In `src/Salon.UI/EscalationWidgets.cs` `Items` and `src/Salon.Host/DeskFeed.cs`, an escalation's widget takes its time from the Desk's `PassedUp` for it (matched by key; see "Open") and its `Row` from that pass-up's turn, in place of the time the server first saw it. Where no pass-up is found it keeps `now` as the first seen, has no row, and says what it belongs to ("Escalation of SAL-TK-745"). A restart then leaves its place unchanged. `docs/salon/concepts/SAL-CN-3-escalation.md` is updated where it says where an escalation is drawn (it stands beside the Desk's message that passed it up). First-tier tests in `tests/Salon.Host.Tests/`, copying the escalation tests of the Desk feed: the time of an escalation does not change when the feed is built again by a new server; it stands beside the message of the turn that passed it up; an escalation with no pass-up has the fallback belonging; an ended escalation is a one-line item under its message.
>
> This is step SAL-PL-76j of the plan in docs/salon/plans/SAL-PL-76-actions-beside-the-message-that-prompted-them.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: An escalation the Desk passed to the person now takes its time from the Desk's `PassedUp` event and its `Row` from that turn's last message. A restart no longer moves it. `dotnet build` passes. The Desk, UI and escalation-item tests I ran pass. I did not run the whole first tier.  **Keys.** They match. `DeskRoom.PassUp` records `PassedUp { Key = Escalations.DeskKey(plan, e.Key) }`, where `e.Key` is the key in the plan's log that `PlanEscalationView.Key` and `ItemId` use. The key is `plan:{plan}:{key}`. So the lookup in `state.PassedAt` is by `DeskKey(widget.Plan, widget.Key)`, and the fallback by plan and task or step wasn't needed.  **What changed** - **`EscalationWidgets.Items`** takes two new optional parameters, `ConversationState? desk` and `Func<string,string>? referenceOf`. `MockWorld` passes none and behaves as before.   - **Found:** `At` is the pass-up's `At`, and `Row` is `"m" + RowOf(turn).Seq` when the pass-up has a turn with a message. The match is recomputed from the widget's plan and key on every call, so an ended escalation keeps its `Row` and `At` without any stored state.   - **Not found, with a Desk state passed:** it keeps the first-seen time (earlier `seen` time, else `now`) and has no `Row`. Its `Belongs` is "Escalation of X". X is the task reference if there is a task, else the plan address plus the step letter, else the plan address.   - **Order and ids:** unchanged. - **`DeskFeed.Conversation`** passes the Desk's `state` and a task-id-to-reference lookup. The Desk's conversation is still not `Rowed`, so the page looks the same until SAL-PL-76k. - **`SAL-CN-3-escalation.md`** now says that on a wide page the escalation stands beside the Desk's message of the turn that passed it up, at that time. With no such turn it stands in a row of its own saying what it belongs to. - **Tests:** three new first-tier tests in `tests/Salon.Host.Tests/DeskTests.cs`.   - A new `DeskFeed` (built with a later clock) shows the same time, equal to the pass-up's, and `Row` "m2".   - With no pass-up there is no `Row`, and `Belongs` starts "Escalation of ".   - An ended escalation keeps `Row` and `At`.  I did not add a test in `EscalationItemsTests`; the existing ones pass unchanged.  I ticked `SAL-PL-76j`. No packages or project references were added. | 55957 | 0e4f0c00 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | passed: - follow-up: Fallback test checks only the "Escalation of " prefix   `An_escalation_the_Desk_has_no_pass_up_for_has_no_row_and_says_what_it_belongs_to` in `tests/Salon.Host.Tests/DeskTests.cs` asserts `StartsWith("Escalation of ", item.Belongs)`. So the task-id-to-reference lookup that `DeskFeed.Conversation` passes to `Items` (the X in "Escalation of X") is never checked. That test would still pass if the lookup returned the raw task id, or nothing at all. Asserting the whole string, with the reference of the task `of-plan` taken from `tasks.Tasks`, would cover it. - follow-up: Concept doc describes the wide page before SAL-PL-76k   `SAL-CN-3-escalation.md` now says that on a wide page an escalation stands beside the Desk's message of its turn. The Desk's conversation is not `Rowed` until SAL-PL-76k, so until then the page still draws it as before. The task asked for this wording, and it becomes true once SAL-PL-76k lands. Nothing needs doing here unless 76k is dropped. | 68648 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `637FD942B5E592EA`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 10,290 tests passed

## Tool calls

- implement attempt 1: `read_file` 7, `search_files` 17, `test` 3, `build` 1, `plan_step` 1, 1 refused
- review attempt 1: `read_file` 3, `search_files` 3, 1 refused

## Friction

- refused: implement attempt 1: `edit_file` refused once: "Give text that occurs exactly once in this file."
- refused: review attempt 1: `read_file` refused once: "Choose part (optionally whole), line with lines, or after or offset with count."
- review finding: review attempt 1: passed with findings: "- follow-up: Fallback test checks only the "Escalation of " prefix   `An_escalation_the_Desk_has_no_pass_up_for_has_no_row_and_says_what_it_belongs_to` in `tests/Salon.Host.Tests/DeskTests.cs` asserts `StartsWith("Escalation of ", item.Belongs)`. So the task-id-to-reference lookup that `DeskFeed.Conversation` passes to `Items` (the X in "Escalation of X") is never checked. That test would still pass if the lookup returned the raw task id, or nothing at all. Asserting the whole string, with the reference of the task `of-plan` taken from `tasks.Tasks`, would cover it. - follow-up: Concept doc describes the wide page before SAL-PL-76k   `SAL-CN-3-escalation.md` now says that on a wide page an escalation stands beside the Desk's message of its turn. The Desk's conversation is not `Rowed` until SAL-PL-76k, so until then the page still draws it as before. The task asked for this wording, and it becomes true once SAL-PL-76k lands. Nothing needs doing here unless 76k is dropped."

## Files reported changed

- `docs/salon/concepts/SAL-CN-3-escalation.md`
- `src/Salon.Host/DeskFeed.cs`
- `src/Salon.UI/EscalationWidgets.cs`
- `tests/Salon.Host.Tests/DeskTests.cs`
