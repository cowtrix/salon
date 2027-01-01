---
task: 20261229-1539-reviewed
address: SAL-TK-1151
workflow: reviewed
steps: SAL-PL-111a
stopped: reviewed
started: 2026-12-29T04:39:26Z
ended: 2026-12-30T08:30:08Z
branch: sal/tk-1151
base: f8bcce2a57e6c62ff983f4c17c444b9bd70c5496
tokens: 950700
by-model: claude-opus-5-6=193222, claude-sonnet-5-6=564256
budget: 0
---

# Task 20261229-1539-reviewed

## Task

> Build the world-model side only. The control, dialog and column that draw the new nodes are the next step, SAL-PL-111b, so draw nothing in `src/Salon.UI` here. Read "Decided" and "The author's choices" in `docs/salon/plans/SAL-PL-111-follow-ups-and-landed-plans.md` first.
>
> **Where to start**
>
> - `src/Salon.Core/WorldView.cs`: `Of` makes a plan's node (`Live`, `Landed`, `WaitingFor`) and its steps' nodes (`WaitsOnHuman`, `Live`, `State`). `Place` puts escalations on nodes. `Stays` is the rule for what stays.
> - `src/Salon.Core/WaitRule.cs`: `Counted`, `Step` and `Inside`.
> - `src/Salon.Core/PlanView.cs`: `WorldView.Of` is given `PlanView`s and no document. The view already holds what a follow-up needs: `LeftToYou` (which is `HumanSteps.Unticked`, empty for a declined plan), and on each step or part `Standing`, `Mend`, `Failures`, `YourTurn` and `Build`.
> - `src/Salon.Host/PhoneNotices.cs`: `Waiting` filters by node kind, then builds each notice.
> - `src/Salon.Host/DeskFeed.cs`: `World` rebuilds the node list, and `Shown` takes a plan's `Live` as "has an owner that may be talked to". Its comment already says that a landed plan has none.
> - `src/Salon.Cli/StatusCommand.cs`: `Overview` and `StateOf` are the status that the Desk and the person read. They list every plan that is not finished, by its `YourTurn` steps and its escalations.
> - `src/Salon.Core/PlanDoing.cs`: near its end it says "Your step … is next" from `YourTurn`. Check what it says of a landed plan.
>
> **Settled**
>
> - Node ids follow the others in `WorldView`: an `@` part under the repository's key, so that none can equal a task's id. The follow-ups node's parent is the repository. A follow-up's parent is the follow-ups node. A follow-up made from a step or part keeps that step's address, such as `SAL-PL-79s`. Each open part is a follow-up of its own.
> - A follow-up with a standing failure and no mend is failed, whatever else is true of it.
> - A step of a landed plan may still come after something undone, such as another `human` step, so that its turn has not come (`YourTurn` and `MayMark` are false). List it as not yet due. It does not wait on the person, as it does not now.
> - A failed follow-up waits on the person from the failure on, also while the Desk has the matter.
>
> **Traps**
>
> - `PlanView.EscalationsOf` keeps a failed step's escalation open after the landing, and `Place` then marks the step's node as waiting. That would keep the plan on the plane through `WaitsInside` and count the failure twice. For a landed plan the mark belongs to the follow-up's node. The escalation must still reach the Desk and be readable on the plan.
> - `Toolbar.razor` and `PlanCommands.razor` offer Complete, Fail and Drop by `MayMark`, and `BuildWork.With` (`src/Salon.Engine/BuildWork.cs`) gives the build line by `YourTurn`. Both must go on working for a step of a landed plan.
> - `FolderTaskFeed` reads a landed plan again while `LeftToYou` is not empty, because a mark made on the repository's branch moves neither the log nor the tip. Keep that.
> - Notices are recorded by id. Today a step's turn is `<step's node id> turn`, and a part's is `<step's node id> turn:<part>`. A step can be notified while its plan runs and become a follow-up when the plan lands, and steps that wait now are already recorded. Keep those ids for the same turn, so that neither the landing nor the upgrade sends a second notice. Keep what the notice rests on too (the plan and `FolderTaskFeed.AfterOf`), or a plan that cannot be read would end the wait.
> - A ready follow-up sends a notice. A failure sends none of its own, and a mend that makes the follow-up ready again sends one. `A_step_is_told_again_after_its_failure_is_mended` in `tests/Salon.Host.Tests/PhoneNoticeTests.cs` shows this for a step.
> - `salon status` must still list a ready or failed follow-up of a landed plan under "Waiting on you", once.
> - Whether another plan's wait is met is decided in `src/Salon.Engine/OutsideMet.cs`, from the document and the log. It needs no change.
>
> **Tests**
>
> Beside `tests/Salon.Core.Tests/WorldViewTests.cs`, copy these:
>
> - `A_mend_of_a_plans_branch_is_beneath_the_plan_and_under_none_of_its_steps`, for the mend that keeps its plan.
> - `A_failed_step_is_shown_on_its_step_and_its_plan_and_marks_only_the_step_as_waiting`, for the failure that is counted once.
> - `What_waits_is_counted_at_itself_and_everything_holding_it_waits_inside`, for the counts.
>
> For notices, copy `PhoneNoticeTests.cs`, and include one step that is told while its plan runs and not again when the plan lands. Existing tests that list every node of a repository, such as `With_no_tasks_there_is_a_node_for_each_repository_and_its_desk_and_nothing_else`, change because the follow-ups node is always there.
>
> **Documents**
>
> - `docs/salon/styles/layout.md`: the rule on which plans stay is the bullet that begins "A finished task and an ended plan have no mark at the top".
> - `docs/salon/concepts/SAL-CN-7-plan.md`: "Human steps and landing" says that a failed step of a landed plan waits on the person. That now holds of the follow-up.
> - The follow-up concept describes what this step builds: open `human` steps and parts of landed plans. Records, due dates and follow-ups of tasks come in later steps, so do not describe them as there.
>
> The step's line, as the user approved it: **Landed plans leave; follow-ups listed.** A new pure `src/Salon.Core/FollowUps.cs` defines a follow-up: its address, title, text, what it follows, its failures and mend, and whether it is ready, not yet due or failed. This step fills the list from the open `human` steps and parts of landed plans, which `HumanSteps.Unticked` (`src/Salon.Core/PlanRun.cs`) already gives. A standing failure with no mend is failed. A mended one is ready and says "Mended, try again". `WorldView` (`src/Salon.Core/WorldView.cs`) gives each repository a follow-ups node, always, and under it a node of a new kind for each follow-up. The node of a ready or failed follow-up waits on the person. `WaitRule.Counted` (`src/Salon.Core/WaitRule.cs`) counts each such node and never the follow-ups node, so that the sidebar, the plane and the phone notices count each follow-up once. A landed plan is no longer `Live`, and `WaitRule.Step` no longer makes a step of a landed plan wait. The follow-ups of a landed plan make neither the plan nor anything in the plan wait or stay. A plan with a mend task that runs or waits still stays, because `WorldView.Stays` keeps what holds a task that stays. A `human` step of a plan that is not landed is unchanged, and so is every wait by another plan. `PlanView`, the Desk's status and `PhoneNotices` (`src/Salon.Host/PhoneNotices.cs`) follow the same rule, so that one follow-up is counted and notified once. The step writes the concept of a follow-up, whose address comes from `request_address`, lists the concept in `docs/salon/README.md`, and updates `SAL-CN-7-plan.md` ("Human steps and landing"), the rule in `docs/salon/styles/layout.md` on which plans stay, and what "Notices when something waits" in `docs/salon/manual/server.md` says of a landed plan's steps. Tests copy `tests/Salon.Core.Tests/WorldViewTests.cs`. They catch a landed plan that stays only for an untried step, a follow-up lost from the list, a plan that leaves while its mend runs, a follow-up counted twice, and a wait by another plan that changes.
>
> This is step SAL-PL-111a of the plan in docs/salon/plans/SAL-PL-111-follow-ups-and-landed-plans.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-6 (high) | passed: I built step SAL-PL-111a and ticked it. Landed plans now leave the plane, and their open `human` steps and parts are follow-ups (SAL-CN-21), each counted and notified once.  **What changed** - The new `src/Salon.Core/FollowUps.cs` defines a follow-up as ready, not yet due or failed. - Every repository has a follow-ups node, with a node under it for each follow-up. A running or waiting mend still keeps its plan on the plane. - The wait rules, phone notices and `salon status` treat follow-ups the same way. - I wrote the follow-up concept and updated the README, the plan concept, the layout rule and the server and page manuals.  **Checks** - The first full run of the selected tests had two failures in `PlanViewTests`. I moved their checks to the follow-up node, and those tests and `WorldViewTests` then passed. The other test projects had no failures. - The final build passed. - I didn't run the process, slow, live or flaky tiers, look at the page in a browser, or send a real phone notice.  **Changed outside the plan's file list** - `src/Salon.Cli/StatusCommand.cs`: without this, `salon status` would not list a failed follow-up correctly under "Waiting on you". - `src/Salon.UI/WorldSession.cs`: this hides the new follow-ups node from the list and keyboard, because drawing it belongs to step b. Step b must remove that filter. - `docs/salon/manual/page.md`: two sentences there needed to match the new behaviour.  **Until step b lands** - The sidebar and plane counts include follow-ups that the waiting column doesn't list. - Opening a follow-up's phone notice reaches a node with no controls. - A landed plan's step reads "waiting" rather than "waiting on you". | 564256 | 20b0b271 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-6 (high) | passed: - follow-up: List folds a landed plan away while its mend runs   For SAL-PL-111b. A landed plan with a mend task that runs but does not wait stays on the plane, but WorldSession.GroupOf finds it neither live nor needing attention, so the list puts it in the folded Finished group. WorldColumn.razor:278 lists plans under way by Live: true and leaves it out too. Read from the code, not seen in a picture. - follow-up: Until step b, counts name more than the column lists   Follow-ups now count as waiting, but src/Salon.UI does not draw them yet. In the look at plan-waits-on-you the sidebar says 5 while Waiting on you lists 2. A follow-up's own page shows only its title, state and address, with the kind written FOLLOWUP and no controls; the landed plan's step still offers Complete, Fail and Drop. SAL-PL-111b must draw them and remove the filter on NodeKind.FollowUps in WorldSession.Children. The plan does not land before the gate after b. - follow-up: Two documents still say a failure is held back   For SAL-PL-111f. SAL-CN-3-escalation.md (about line 146) and docs/salon/manual/page.md (about line 548) say a failed human step does not wait on the person while its mend is proposed or under way. On a landed plan its follow-up now waits from the failure on, as the plan settled. Neither passage was among this step's documents. - unverified: No real phone notice was sent   PhoneNoticeTests cover that a step told while the plan ran is not told again on landing, and that the notice opens the follow-up. No tool here can send to a phone. To check: with a paired phone, let a plan land with a human step whose turn was already told. Expected: no second notice on landing, and a notice for a step that comes due after landing opens its follow-up. - unverified: Process-tier tests were not run   Neither the author nor this review ran the process tier. The build passed, and the first-tier tests of the classes the change touches passed (788, none failed). To check: run the project's tests with the process tier included. Expected: all pass. | 386444 |  |

## Stopped attempts

- implement attempt 1: began anew

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `8425C62CCAB4854F`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 12,680 tests passed

## Tool calls

- implement attempt 1: `read_file` 66, `search_files` 80, `request_address` 1, `list_files` 2, `build` 2, `test` 11, `plan_step` 1, 1 refused
- review attempt 1: `read_file` 32, `search_files` 20, `build` 1, `test` 1, `look` 1

## Session compressions

- implement attempt 1: 3
- review attempt 1: 1

## Friction

- refused: implement attempt 1: `read_file` refused once: "Give a path listed by list_files."
- compressed: implement attempt 1: session compressed 3 times; tokens before each: 158910, 168407, 166598
- review finding: review attempt 1: passed with findings: "- follow-up: List folds a landed plan away while its mend runs   For SAL-PL-111b. A landed plan with a mend task that runs but does not wait stays on the plane, but WorldSession.GroupOf finds it neither live nor needing attention, so the list puts it in the folded Finished group. WorldColumn.razor:278 lists plans under way by Live: true and leaves it out too. Read from the code, not seen in a picture. - follow-up: Until step b, counts name more than the column lists   Follow-ups now count as waiting, but src/Salon.UI does not draw them yet. In the look at plan-waits-on-you the sidebar says 5 while Waiting on you lists 2. A follow-up's own page shows only its title, state and address, with the kind written FOLLOWUP and no controls; the landed plan's step still offers Complete, Fail and Drop. SAL-PL-111b must draw them and remove the filter on NodeKind.FollowUps in WorldSession.Children. The plan does not land before the gate after b. - follow-up: Two documents still say a failure is held back   For SAL-PL-111f. SAL-CN-3-escalation.md (about line 146) and docs/salon/manual/page.md (about line 548) say a failed human step does not wait on the person while its mend is proposed or under way. On a landed plan its follow-up now waits from the failure on, as the plan settled. Neither passage was among this step's documents. - unverified: No real phone notice was sent   PhoneNoticeTests cover that a step told while the plan ran is not told again on landing, and that the notice opens the follow-up. No tool here can send to a phone. To check: with a paired phone, let a plan land with a human step whose turn was already told. Expected: no second notice on landing, and a notice for a step that comes due after landing opens its follow-up. - unverified: Process-tier tests were not run   Neither the author nor this review ran the process tier. The build passed, and the first-tier tests of the classes the change touches passed (788, none failed). To check: run the project's tests with the process tier included. Expected: all pass."

## Files reported changed

- `docs/salon/README.md`
- `docs/salon/concepts/SAL-CN-21-follow-up.md`
- `docs/salon/concepts/SAL-CN-7-plan.md`
- `docs/salon/manual/page.md`
- `docs/salon/manual/server.md`
- `docs/salon/styles/layout.md`
- `src/Salon.Cli/StatusCommand.cs`
- `src/Salon.Core/FollowUps.cs`
- `src/Salon.Core/WaitRule.cs`
- `src/Salon.Core/WorldView.cs`
- `src/Salon.Host/PhoneNotices.cs`
- `src/Salon.UI/WorldSession.cs`
- `tests/Salon.Core.Tests/PlanViewTests.cs`
- `tests/Salon.Core.Tests/WorldViewTests.cs`
- `tests/Salon.Engine.Tests/StatusCommandTests.cs`
- `tests/Salon.Host.Tests/PhoneNoticeTests.cs`
- `tests/Salon.UI.Tests/OutlineTests.cs`
- `tests/Salon.UI.Tests/PlanColumnTests.cs`
- `tests/Salon.UI.Tests/PlaneKeyTests.cs`
- `tests/Salon.UI.Tests/PlaneTests.cs`
