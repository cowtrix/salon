---
task: 20261226-1825-assembled-2
address: SAL-TK-937
workflow: assembled
stopped: gate
started: 2026-12-26T07:25:16Z
ended: 2026-12-26T09:02:32Z
branch: sal/tk-937
base: 9096deb90aaad5176a1a017bb72e319114045097
tokens: 463162
by-model: claude-opus-5-6=112956, claude-sonnet-5-6=237250
budget: 0
---

# Task 20261226-1825-assembled-2

## Task

> Five small parts left over from gate SAL-PL-86v, which landed on main on 26 December 2026 as 96fb2db02dca. The user has agreed to all five. What is said of the code below comes from reading it, not from running it. Line numbers may have moved.
>
> 1. A step that stopped for lack of a path can ask for it alone.
> Today `PlanChanges.Unreached` in `src/Salon.Engine/PlanChanges.cs` (about lines 132-170) counts any step with an undropped, undiscarded task as "started". So a plan change that widens the territory with a `For: <letter>` line naming only that step is refused ("Step a is already started, so the change cannot hold it..."). But a stopped task does take the plan's new territory when it is continued (SAL-CN-8, recorded as `TerritoryTaken`), so that step should be allowed.
> The rule wanted:
> - A step is allowed where it is not ticked, no task of it is merged, and every unmerged, undropped, undiscarded task of it has escalated, as `Owner.Escalated(TaskView)` in `src/Salon.Core/Owner.cs` says. A task of a part of the step counts as a task of the step, as `PlanTasks.Overlaps` does now.
> - Everything else is refused as now, with the same words: a step that is ticked or merged ("done"), and one whose task runs, waits its turn, is at a gate, asks, is at a provider's or the repository's limit, or whose log is missing or cannot be read ("started").
> The plan's own log does not say that a task escalated. `PlanEscalations.Waiting(TaskArchive, PlanState)` in `src/Salon.Engine/PlanEscalations.cs` reads each unmerged task's view from its own log and leaves out one that cannot be read. `TaskArchive.OfMain(repository)` gives the archive from the `IRepository` that `PlanChanges.Read` already has, so the callers of `Read` and `Propose` should not need to change.
> Keep as they are: a change may not alter the line of a step that an unmerged task is doing; and `Unreached` is not asked again while a change waits, so a retry made meanwhile does not make the change unapprovable.
> `docs/salon/concepts/SAL-CN-11-plan-change.md` (about lines 21-28) and `src/Salon.Core/Texts/owner-tool-propose-change.md` say the old rule. Change both with the code. Both should also say that the task is retried after the change is approved, because a retry before that runs with the old territory.
> Tests:
> - In `tests/Salon.Engine.Tests/TerritoryTakenTests.cs`, end to end: step a's task has escalated, a change adds a path with `For: a` only, it is approved, and the retry may write the new path. This is refused today. The `Approve` helper there adds a made-up step d only to get round the old rule; use the new rule where that makes the tests simpler.
> - In `tests/Salon.Engine.Tests/TerritoryChangeTests.cs`: a step whose task still runs, and one that is merged or ticked, are refused as now. Add only the cases not covered there already.
>
> 2. A test that the reasons a waiting change can no longer be approved reach the page's view and `salon status`.
> `PlanActivityReading.Tell` (`src/Salon.Engine/PlanActivityReading.cs`, about lines 19-22) fills `view.Change.Refusals`, and no test covers it. Add a case to `tests/Salon.Engine.Tests/PlanActivityReadingTests.cs` that a waiting change which can no longer be approved has its reasons in the view. Add a case to `tests/Salon.Engine.Tests/StatusCommandTests.cs`, by the theory `An_approved_plan_waits_on_the_person_only_where_something_has_come_to_them`, that `salon status` prints "Change N waits on you and can no longer be approved". One way to make such a change is one that alters a step an unmerged task is doing. Each test must fail if `Tell` stops filling the reasons.
>
> 3. A test that a Confirm, or a withdrawal, of a Specialist's changed definition goes through the server's runner to a turn that names what changed.
> Put it in `tests/Salon.Host.Tests/SpecialistTurnTests.cs`, by the pattern of `Activation_and_a_later_commit_each_give_a_turn_...`. For the Confirm: activate, commit a changed goal, call `SpecialistActivations.Confirm` with the pending difference, and expect a turn that names the goal, old and new. For the withdrawal: commit a definition that takes something away, such as its workflows, and expect one turn that names it. `tests/Salon.Engine.Tests/SpecialistDefinitionNewsTests.cs` has the same cases up to the words of the turn, without the runner; do not repeat what it proves.
>
> 4. Two descriptions in `src/Salon.Tools.Mcp/McpToolServer.cs`.
> - The `lines` argument of `propose_change` (about line 605) does not mention the `For:` line. Say that a change which adds to the territory names the steps the paths are for in a line `For: <letters>`, in the form the code reads.
> - The `assignment` argument of `listeners` (about line 780) lists the assignment events but not `definition-changed`, which `Specialists.cs` has. Name it, and check that what the description says of it is what `src/Salon.Engine/SpecialistListening.cs` does.
>
> 5. A mock scene with a waiting change that can no longer be approved.
> Add a scene to `src/Salon.Mock/Scenes.cs`, by the pattern of `PlanToolbars`, whose waiting `PlanChangeView` has `Refusals`, in the words salon really gives. The page then shows the warning above Approve and Decline (`PlanCommands.razor`, about lines 169-173). Add the scene's name to the list of scenes in `docs/salon/manual/page.md`, under `serve --mock <scene>`. The tests that run over `Scenes.All` cover the new scene; it needs no test of its own.
> The author and the reviewer each look at the scene at desktop width and at 390 px, and say in their account what they saw. If the look shows a fault in the page itself, report it as a follow-up and do not mend it here.
>
> Left out on purpose: the turn given for a difference in letter case only, found by the review of SAL-PL-86r. It is rare and harmless.
>
> Done when: the five parts are in, the new test of part 1 fails on the old rule, build and tests pass, and the scene has been looked at in both widths.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-6 (high) | passed: All five parts are in, and the selected tests pass. I did not run the full first-tier suite, which the check step runs.  **What changed** 1. **Stopped steps:** a `For:` line may now name a step whose unmerged tasks have all escalated. Ticked or merged steps are still refused as "done", and everything else as "started". SAL-CN-11 and the `propose_change` owner text give the new rule and say to retry after approval. 2. **Refusal reasons:** there is a new test for the page's view and a new `salon status` case in the theory you named. 3. **Specialist definitions:** two new tests in `SpecialistTurnTests`, one for a Confirm and one for a definition that takes something away. 4. **Tool descriptions:** `lines` now explains the `For:` line, and `assignment` names `definition-changed`. I checked that wording against `SpecialistListening.cs`, which is in `src/Salon.Core`, not `Salon.Engine` as the task says. 5. **Mock scene:** `change-refused` is added and listed in the manual.  No package or project reference was added.  **Checks** - **Tests fail without the change:** I briefly put back the old "started" rule and stopped `Tell` filling the reasons. Six tests failed, including the new part 1 test and both part 2 cases. I restored both lines and the tests passed again. - **Final runs:** the plan change, status, Specialist turn and text rule tests passed (81), as did the UI scene tests (762) and the MCP `ServerTests` (33). The build passed.  **What the scene looks like** - **Desktop (1440 px):** the plane shows step a done, b running and gate c. The plan column shows Change 1 with its reason and differences, then "Can no longer be approved" and both reasons in red. The reason field, Approve and Decline sit below, all without scrolling. - **390 px:** the same content wraps cleanly, with no sideways overflow that I could see. Approve and Decline are below the fold on an 844 px high screen and showed in full at 1100 px.  I found no fault in the page to report as a follow-up. Approve stays enabled and is still the blue main button under the warning. I left that alone, since a block such as a running task might lift. I did not press it. | 237250 | ee114263 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-6 (high) | passed: - follow-up: A plan change's Approve and Decline buttons touch   On the scene change-refused, at 1440 px and at 390 px, the Reason field, Approve and Decline under Change 1 stand edge to edge with no gap, while the plan's own buttons above (Add budget, Check all again, Pause, Abort) are spaced. The markup is `<div class="commands">` in `section.plan-change` of src/Salon.UI/Components/PlanCommands.razor (about line 178), and a search of salon.css found no rule that spaces it. Two opposite acts side by side are easy to press by mistake, above all on a phone. The fault was there before this change, and the task says to report a fault of the page and not mend it here. The author's account says no fault was seen. | 225912 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `87EA5DAA4A0328F6`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 11,362 tests passed

## Tool calls

- implement attempt 1: `read_file` 28, `search_files` 48, `list_files` 2, `test` 9, `build` 4, `look` 3, 5 refused
- review attempt 1: `read_file` 15, `build` 1, `search_files` 11, `look` 3, `test` 1, 1 refused

## Session compressions

- implement attempt 1: 1

## Friction

- refused: implement attempt 1: `search_files` refused 3 times: "Give up to 16 terms, before and after from 0 to 20, a positive limit and up to 200 characters for include."
- waited: 1 h 15 min in all to start or for the machine's resources
- refused: implement attempt 1: `read_file` refused 2 times: "Give a path listed by list_files."
- refused: review attempt 1: `search_files` refused once: "Give up to 16 terms, before and after from 0 to 20, a positive limit and up to 200 characters for include."
- review finding: review attempt 1: passed with findings: "- follow-up: A plan change's Approve and Decline buttons touch   On the scene change-refused, at 1440 px and at 390 px, the Reason field, Approve and Decline under Change 1 stand edge to edge with no gap, while the plan's own buttons above (Add budget, Check all again, Pause, Abort) are spaced. The markup is `<div class="commands">` in `section.plan-change` of src/Salon.UI/Components/PlanCommands.razor (about line 178), and a search of salon.css found no rule that spaces it. Two opposite acts side by side are easy to press by mistake, above all on a phone. The fault was there before this change, and the task says to report a fault of the page and not mend it here. The author's account says no fault was seen."

## Files reported changed

- `docs/salon/concepts/SAL-CN-11-plan-change.md`
- `docs/salon/manual/page.md`
- `src/Salon.Core/Texts/owner-tool-propose-change.md`
- `src/Salon.Engine/PlanActivityReading.cs`
- `src/Salon.Engine/PlanChanges.cs`
- `src/Salon.Mock/Scenes.cs`
- `src/Salon.Tools.Mcp/McpToolServer.cs`
- `tests/Salon.Engine.Tests/PlanActivityReadingTests.cs`
- `tests/Salon.Engine.Tests/StatusCommandTests.cs`
- `tests/Salon.Engine.Tests/TerritoryChangeTests.cs`
- `tests/Salon.Engine.Tests/TerritoryTakenTests.cs`
- `tests/Salon.Host.Tests/SpecialistTurnTests.cs`
