---
task: 20261227-0521-reviewed
address: SAL-TK-986
workflow: reviewed
steps: SAL-PL-90g
stopped: reviewed
started: 2026-12-26T18:22:07Z
ended: 2026-12-26T19:36:40Z
branch: sal/tk-986
base: 263603cabec45751f37e3241780ef3e6754fa939
tokens: 1324057
by-model: claude-opus-5-6=352078, claude-sonnet-5-6=619901
budget: 0
---

# Task 20261227-0521-reviewed

## Task

> Drop step ends a `human` step the person tried and gives up on. Marking done and failing exist already: build the drop as a third act beside them.
>
> ## Settled
> - A drop is refused wherever `PlanMarksDone.Mark` would refuse the step (`AtItsTurn`), and also where the step has no failure in `HumanSteps.Standing`. A mended failure still stands, so a mended step can be dropped.
> - The note is required, as for `plan fail`: empty is refused, and the command without `--note` says how to write it.
> - A step split into parts is dropped by its parts, as it is marked by them.
> - Only the latest failure of a step can stand. Do not change that.
>
> ## Engine and log
> - `src/Salon.Engine/PlanMarksDone.cs`: `Mark` holds the whole path: which branch, the commit, a checked-out branch, squashed landings, the event, then `PlanFinishing.OfItself`. Share it with the drop, do not copy it. Its refusals say "ticked", so word the drop's own.
> - `src/Salon.Core/Plans.cs`: `TickBy` and `UntickBy` show how a mark is written into a step's first line, or the step written again whole where its marks are on a line beneath. Write `dropped` the same way and leave the box unticked.
> - `src/Salon.Core/PlanRun.cs`:
>   - Register the new event above `PlanEvent` beside `StepFailed`; `SalonJson` refuses an unknown type.
>   - Fold it as both `StepMarkedDone` cases are folded. A drop on the plan's branch moves that branch, so `Landing`, `HeldGate`, `Approving` and `Owed` change as they do for a mark.
>   - `LandingMerged` counts `LandedMarks` and `LandingRejected` takes `Marked` back to it. Drops need the same.
>   - `HumanSteps.Ticked` overlays the log's marks on the document. After the last gate a drop is written on the repository's branch only, so overlay drops there too. `Standing`, `Unticked`, `Refusal`, `PlanView`, `PlanCheck.Show` and `PlanScheduler` then follow, since they read `Dropped` from that document.
>
> ## What a wait counts as met
> `PlanSchedule.Done` reads only `Ticked`. A dropped `human` step or part is to count too.
>
> Watch parts. `HumanSteps.Ticked` and `Plans.Tick` tick a split step only when every part is ticked. With one part dropped and the rest ticked, the whole is never ticked, and what waits on it, a gate included, would never start. This holds also where the whole is a task's step with one `human` part. Such a whole must count as met once each part is ticked or is a dropped `human` one. One helper in `HumanSteps`, used by `Done`, `OutsideMet` and `ProposalWaits`, keeps them in step. `PlanView.StateOfSplit` should not show such a whole as waiting.
>
> - `src/Salon.Engine/OutsideMet.cs`, the branch for a human step no gate waits on (about line 50), and `src/Salon.Engine/ProposalWaits.cs`, `OfPlan` (about line 197), both ask `Ticked` and `IsHuman`. The landing that `OutsideMet` also asks for stays.
> - `Plans.cs` has two `DroppedStep` refusals: in `Check`, for a wait inside the plan, and in the check of plans together, for a wait from another plan. Only a wait on a `human` step or part is let through. A wait on a dropped task step, gate or choice is refused as now. In the second, a step let through falls to the `NoGateAfter` branch, which is the check's answer for a step no gate carries, dropped or not: leave that rule alone.
>
> ## Command
> `Done` and `Fail` in `src/Salon.Cli/PlanCheck.cs`; usage, explanation and dispatch of `plan fail` in `src/Salon.Cli/Program.cs`. Print why a finished plan was not moved, as `Done` does with `Say(notFinished)`. `InsideStep` refuses every command it does not list, so it needs no change.
>
> ## Page
> - `src/Salon.UI/Acts.cs`: `For(PlanActState)` adds Complete and Fail for each letter of `Yours`. `Yours` comes from `MayMark` in `Toolbar.razor`'s `PlanStands`; Drop needs its own letters, those with `MayMark` and a `Standing` failure. Add it at the end of the list, after Message, labelled as the others are ("Drop step", or "Drop c.1" for a part). `Act.Ends` is what draws an act last and apart, and is true by default only for Decline. Drop step must never take `Main`.
> - `src/Salon.UI/Components/Toolbar.razor`:
>   - The asking form in `PlanRow` serves Revert and Decline and finds its act by `Kind` alone. Drop also needs `_part`, or two failed parts would be confused.
>   - `ConfirmPlanAsync` closes the form before it sends, and treats every act but Revert as a decline of the plan. Drop must not fall into that branch.
>   - An empty note is refused with the form left open, and a refused drop keeps what was typed, as `FailAsync` does. Clear the note when the form opens.
>   - Add the act to `MoveOf` and to the prefixes in `mine`, so that its sent mark shows.
> - `src/Salon.UI/IPlanMoves.cs`, `src/Salon.Host/PlanMoves.cs`: follow `MarkStepDoneAsync`, whose `Moved` carries the warning when a finished plan was not moved.
> - `src/Salon.Host/PairedPage.cs` passes the act on, and `tests/Salon.Host.Tests/PairedPageTests.cs` lists allowed moves by name near line 22.
>
> ## Documents
> - `docs/salon/styles/layout.md`, "The toolbar": the line beginning "The main act is first" (what ends the thing, last and apart) and the line beginning "A note's field appears" (what asks again).
> - SAL-CN-7, "Human steps and landing" and the paragraph on a finished plan: when a drop is offered, where it is written, that it holds nothing, and that a reverted landing takes back a drop made since the last landing. Correct any sentence that says a wait on a dropped step is refused, for `human` steps.
> - SAL-CN-8: the sentence that names `salon plan done` and `salon plan fail`.
> - `commands.md`: beside the `plan fail` line, and the sentence near line 227 on commands that move a checked-out branch.
> - `page.md`: the bullets on Complete step and Fail step, about lines 426 to 451.
> - `server.md`: the paired device's list near line 121, "mark a `human` step done or failed".
>
> ## Tests
> New `tests/Salon.Engine.Tests/PlanStepDropTests.cs`. Copy the fixture of `PlanStepFailTests` (`Approved`, `Fail`, `Mark`, `Refused`, `Standing`, `Show`, `ShowAsync`, `LandAsync`), which itself follows `PlanMarkDoneTests`; the static helpers they call are in `tests/Salon.Engine.Tests/TestEngine.Plans.cs`. Besides the faults the step's line names, cover:
> - a drop before the last gate, written on the plan's branch, after which the next task step or gate starts;
> - a split step with one part dropped and the others ticked, and a step waiting on the whole;
> - a drop taken back by a reverted landing, and one made before the last landing kept;
> - a wait from another plan and a proposal's wait, both met by a dropped step;
> - a wait on a dropped step that is not `human`, still refused by the plan check.
>
> For the page, copy the Fail step tests in `tests/Salon.UI.Tests/PlanColumnTests.cs` (about lines 166 to 221) and the rows of `ToolbarTests.cs` (about line 45): Drop step is absent with no failure, last where there is one, asks again, and refuses an empty note.
>
> Two follow-ups from SAL-PL-90a's review belong here:
> 1. `HumanSteps.Standing` has a half, `!IsDropped(document, step)`, that no test holds. Add rows for a failed step, and a failed part of a step, dropped in the document alone, with the approved steps not dropped. `A_failed_step_dropped_by_an_approved_change_no_longer_stands` covers the other half.
> 2. In `PlanStepFailTests`, `A_failed_step_is_recorded_and_nothing_after_it_starts` is `async Task` and awaits nothing. Make it `void`.
>
> ## Done when
> Each fault above has a test that fails without its code, and the documents say what the code does. Report anything you could only read and not run, such as a drop on a running server or from a paired phone.
>
> The step's line, as the user approved it: **Drop a failed step.** Drop step is offered only on a step with a standing failure, on the page and as `salon plan drop <step> --note <text>`, and a paired device may use Drop step. Drop step writes the `dropped` mark on the step in a commit, on the branch that a mark of done would be written on, and records a new event with the note. `src/Salon.Core/Plans.cs` defines how the mark is written. A drop on a landed plan is read from the log, as a mark is, and finishes the plan where nothing else is left. A dropped `human` step holds nothing: `PlanSchedule.Done`, the plan check (both refusals of `DroppedStep`, for `human` steps only), `OutsideMet` and `ProposalWaits` count a wait on it as met. A drop made since the last landing is undone by `LandingRejected`. The page sets the Drop step button last and apart in the toolbar and asks again. The step adds Drop step to both lines of "The toolbar" in `docs/salon/styles/layout.md` that name such acts: the act that ends the thing, last and apart, and the acts that ask again. No agent gets a tool for Drop step. The step also updates SAL-CN-7, SAL-CN-8, `commands.md`, `page.md` and `server.md`. Tests after `PlanMarkDoneTests` catch: a step dropped that had not failed; a landed plan not finished after its last step is dropped; a step after the dropped one that never starts; a document that the plan check refuses after a drop; and a drop refused to a paired device.
>
> This is step SAL-PL-90g of the plan in docs/salon/plans/SAL-PL-90-fail-a-human-step.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-6 (high) | passed: Drop step is built, and `SAL-PL-90g` is ticked.  **What it does** - `salon plan drop <step> --note <text>` and the page's Drop step give up a `human` step or part whose failure still stands, mended or not. Paired devices may use it too. - The drop writes `dropped` in a commit, on the same branch a mark of done would use, and records `stepDropped` with the note. A landed plan finishes if nothing else is left. - A dropped `human` step holds nothing. A split step is also met once each part is ticked or is a dropped `human` one. - A reverted landing takes back drops made since the last landing. - I did the two follow-ups from the `SAL-PL-90a` review.  **Choices to check at review** - The plan parser refused any dropped part, so I changed it to allow a dropped `human` part. Without that, a part could not be dropped. - A wait on a dropped `human` step now counts as met however it was dropped, including by an approved change or by hand. - Work that comes after a dropped step still takes in the outside work that step waited on, as with a ticked one.  **Checks** - The last test run was a selection, not the whole suite: 1412 passed, none failed, without the `process`, `slow`, `live` and `flaky` tiers. - I did not remove code to confirm that each new test fails without it.  **Not verified** - I did not run a drop on a running server or from a paired phone, and no test drives the CLI command itself. - I did not look at the new form or the button layout in a browser.  **Files changed outside the plan's list**  \| File \| Why \| \|---\|---\| \| `src/Salon.UI/wwwroot/salon.css` \| Keeps two Drop buttons together when two parts have failed. \| \| `tests/Salon.Engine.Tests/TestEngine.Plans.cs` \| Adds a `Drop` test helper. \| \| `tests/Salon.Engine.Tests/PlanStepFailTests.cs` \| Holds the two review follow-ups. \| \| `tests/Salon.UI.Tests/PlanColumnTests.cs`, `ToolbarTests.cs` \| Page tests the task asked for. \| \| `docs/salon/concepts/SAL-CN-10-gate.md` \| Adds `salon plan drop` to the commands that move a checked-out branch. \| | 449940 | 7465a7f8 |
| check | 1 | driver | failed: check failed: test: 1 test failed: `Salon.UI.Tests.ActsTests.Each_state_of_a_plan_offers_its_ac…` | 0 |  |
| implement | 2 | claude-sonnet-5-6 (high) | passed: Drop step is built, and `SAL-PL-90g` is ticked. The check failed last time on one test row I had written wrongly: it left "Complete step" out of what a failed step offers. The code was right, and I fixed the row.  **What it does** - `salon plan drop <step> --note <text>` and the page's Drop step give up a `human` step or part whose failure still stands, mended or not. Paired devices may use it too. - The drop writes `dropped` in a commit, on the same branch a mark of done would use, and records `stepDropped` with the note. A landed plan finishes if nothing else is left. - A dropped `human` step holds nothing. A split step is also met once each part is ticked or is a dropped `human` one. - A reverted landing takes back drops made since the last landing. - I did the two follow-ups from the `SAL-PL-90a` review.  **Choices to check at review** - The plan parser refused any dropped part, so I changed it to allow a dropped `human` part. Without that, a part could not be dropped. - A wait on a dropped `human` step counts as met however it was dropped, including by an approved change or by hand. - Work that comes after a dropped step still takes in the outside work that step waited on, as with a ticked one.  **Checks** - The build passes. The last test run was a selection, not the whole suite: 380 passed, none failed, without the `process`, `slow`, `live` and `flaky` tiers. Since the last full check, I have changed only the one test row. - I broke the code on purpose and saw the drop tests fail for each of these, then put it back:     - dropping a step that had not failed     - a landed plan not finishing after its last drop     - the plan check refusing a document after a drop     - later steps never starting after a drop - I did not do that for the paired device's test or the other new tests. - On the made-up page (`plan-waits-on-you`), Drop step sits last and apart. It asks again, and it refuses an empty note with the form left open.  **Not verified** - I did not run a drop on a running server or from a paired phone. - No test goes through the command's dispatch in `Program.cs`. - I did not see two Drop buttons together in a browser, because no made-up scene has two failed parts.  **Files changed outside the plan's list**  \| File \| Why \| \|---\|---\| \| `src/Salon.UI/wwwroot/salon.css` \| Keeps two Drop buttons together when two parts have failed. \| \| `tests/Salon.Engine.Tests/TestEngine.Plans.cs` \| Adds a `Drop` test helper. \| \| `tests/Salon.Engine.Tests/PlanStepFailTests.cs` \| Holds the two review follow-ups. \| \| `tests/Salon.UI.Tests/PlanColumnTests.cs`, `ToolbarTests.cs` \| Page tests the task asked for. \| \| `docs/salon/concepts/SAL-CN-10-gate.md` \| Adds `salon plan drop` to the commands that move a checked-out branch. \| | 99326 | 461940ba |
| check | 2 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-6 (high) | failed: - to fix: A revert does not undo a drop once a change was approved   The task says a drop made since the last landing is undone by `LandingRejected`. That fails where a plan change was approved between the drop and the revert.      `PlanChanges.Approve` (src/Salon.Engine/PlanChanges.cs:324) takes `Steps` from the branch's document. It guards `Ticked` against marks made since approval (`with { Ticked = state.Steps.Any(was => ... was.Ticked) }`) but not `Dropped`, so the drop mark is baked into `ApprovedStep.Dropped`. `LandingRejected` (src/Salon.Core/PlanRun.cs:1672) then cuts `Marked` to `LandedMarks` and leaves `Steps` alone.      After the revert the branch's document no longer has the step dropped, but `HumanSteps.Refusal` (PlanRun.cs:221) still says it `is dropped`, and `Unticked` (PlanRun.cs:171) and `Standing` (PlanRun.cs:182) leave it out. The person can neither mark the step done nor fail it until another change is approved, which reads `Steps` afresh.      To mend: keep a drop recorded by `StepDropped` out of the approved steps, as is done for a tick, while a step the change itself drops stays dropped. Add a test that drops, approves a change, reverts, and finds the step open again.      Found by reading; I did not run this case. - to fix: Broken indentation in PairedPage.cs and Program.cs   src/Salon.Host/PairedPage.cs:103-106: the body `inner.DropStepAsync(...)` stands at 8 spaces where its neighbours have 12, and the existing line `public Task<CommandOutcome> FailStepAsync(...)` was moved from 8 spaces to 4, which the change had no need to touch.      src/Salon.Cli/Program.cs, the two `["plan", "drop", ...]` lines in the dispatch: 12 spaces where every neighbour has 16.      AGENTS.md: "Write as the code around you writes: its names, its layout, its density." - follow-up: The revert's count leaves out the drops it takes back   `Unticks` in src/Salon.Core/PlanView.cs, the count behind "Revert N steps?", counts ticks only. A revert that also takes back a drop does not say so. The task did not ask for it. - follow-up: A choice reached only through a dropped part   `WithParts` in src/Salon.Core/PlanChoices.cs leaves out dropped parts. By reading, a step whose text names a choice, and that waits on it only through a part since dropped, would be told it does not wait on that choice. A rare case, not run. - unverified: A drop on a running server, a paired phone or the CLI   I pressed Drop step on the page only as far as the form and its refusal of an empty note. No drop was sent to a running server or from a paired phone; `PairedPageTests` covers the paired route in code. No test goes through the two `plan drop` dispatch lines in src/Salon.Cli/Program.cs; I only read them. - unverified: Two Drop buttons at once in a browser   No demo scene has two failed parts, so I did not see the toolbar with two Drop step buttons side by side. | 396478 |  |
| implement | 3 | claude-sonnet-5-6 (high) | passed: Drop step is built, and both things the last review sent back are fixed. `SAL-PL-90g` is ticked.  **What it does** - `salon plan drop <step> --note <text>` and the page's Drop step give up a `human` step or part whose failure still stands, mended or not. Paired devices may use it too. - The drop writes `dropped` in a commit, on the same branch a mark of done would use, and records `stepDropped` with the note. A landed plan finishes if nothing else is left. - A dropped `human` step holds nothing. A split step is also met once each part is ticked or is a dropped `human` one. - A reverted landing takes back drops made since the last landing. - I did the two follow-ups from the `SAL-PL-90a` review.  **Fixed in this attempt** - **Revert after a plan change:** approving a change copied the drop into the approved steps, so after a revert the step still read as dropped. Approval now leaves your drops to the log, as it does ticks. A step the change itself drops stays dropped. A new test fails without the fix, with `TST-PL-1h is dropped.`, and passes with it. - **Indentation:** fixed in `PairedPage.cs` and `Program.cs`.  **Choices to check at review** - The plan parser refused any dropped part, so it now allows a dropped `human` part. Without that, a part could not be dropped. - A wait on a dropped `human` step counts as met however it was dropped, including by an approved change or by hand. - Work that comes after a dropped step still takes in the outside work that step waited on, as with a ticked one.  **Checks** - The build passes. A broad selection of tests passed with no failures, without the `process`, `slow`, `live` and `flaky` tiers. I did not run the whole suite; the workflow's check does. - Earlier I broke the code on purpose and saw the drop tests fail for each of these:     - dropping a step that had not failed     - a landed plan not finishing after its last drop     - the plan check refusing a document after a drop     - later steps never starting after a drop - I did not do that for the paired device's test or most of the other new tests. - In an earlier attempt I looked at the made-up page (`plan-waits-on-you`). Drop step sat last and apart, asked again, and refused an empty note with the form left open. I did not look again, as nothing on the page has changed.  **Not verified** - I did not run a drop on a running server or from a paired phone. To check, run `salon plan drop` on a failed step and press Drop step on a paired phone. Each should commit `dropped` and clear the failure. - No test goes through the command's dispatch in `Program.cs`. - I did not see two Drop buttons together in a browser, because no made-up scene has two failed parts.  **Left for later** - The count in "Revert N steps?" covers ticks only, not the drops the revert also takes back. - By reading only: a step that waits on a choice only through a part since dropped would be told it does not wait on that choice.  **Files changed outside the plan's list**  \| File \| Why \| \|---\|---\| \| `src/Salon.Engine/PlanChanges.cs` \| Holds the revert fix. \| \| `src/Salon.UI/wwwroot/salon.css` \| Keeps two Drop buttons together when two parts have failed. \| \| `tests/Salon.Engine.Tests/TestEngine.Plans.cs` \| Adds a `Drop` test helper. \| \| `tests/Salon.Engine.Tests/PlanStepFailTests.cs` \| Holds the two review follow-ups. \| \| `tests/Salon.UI.Tests/PlanColumnTests.cs`, `ToolbarTests.cs` \| Page tests the task asked for. \| \| `docs/salon/concepts/SAL-CN-10-gate.md` \| Adds `salon plan drop` to the commands that move a checked-out branch. \| | 70635 | c76e95df |
| check | 3 | driver | passed: checks passed | 0 |  |
| review | 2 | claude-opus-5-6 (high) | passed: - follow-up: A later change's difference lists the person's own drop   Found by reading, not run. `PlanChanges.Read` (src/Salon.Engine/PlanChanges.cs:88 and 112) compares `Plans.AsApproved(plan, state.Steps)` with the branch's document. A drop recorded by `StepDropped` is in the document and never in the approved steps, so every change proposed after a drop on the plan's branch gives the line `Dropped: - [ ] [[h]] {human} Try.`, though the change does not touch h. Before this attempt's mend the line went away once one change was approved; now it stays until the last gate lands. Ticks do not show there, because `Difference` leaves them out.      SAL-CN-11 calls this the difference from what was approved, and parts a task added already show in the same way as `Added:`, so it is no breach of the documents. It may still make the person think the owner asks to drop the step. Reading `before` with the drops of `state.Marked` laid over it would end it. - follow-up: No test calls PlanMoves.DropStepAsync   tests/Salon.Host.Tests/PlanResultTests.cs calls the real `MarkStepDoneAsync` (line 134, the warning that a finished plan was not moved) and `FailStepAsync` (lines 144 to 146). `DropStepAsync` in src/Salon.Host/PlanMoves.cs has no such call: the page's tests use a fake and `PairedPageTests` checks only what is passed on. If the move left out `notFinished`, or `PlanCheck.Drop` left out `Say(notFinished)`, every test would still pass. By reading, both are right. - follow-up: The revert's count leaves out the drops it takes back   `Unticks` in src/Salon.Core/PlanView.cs:486, the number behind "Revert N steps?", still counts ticks only. The task did not ask for it. The author names it as left for later. - follow-up: A choice reached only through a dropped part   `WithParts` in src/Salon.Core/PlanChoices.cs:524 leaves out dropped parts. By reading, a step whose text names a choice, and that waits on it only through a part since dropped, would be told that it does not wait on that choice. Rare, and not run. - unverified: A drop on a running server, a paired phone or the CLI   On the made-up page I opened the Drop step form of DEM-PL-3c and sent nothing. The two `plan drop` lines of src/Salon.Cli/Program.cs:444 were only read. To check: run `salon plan drop <step> --note <text>` on a failed step, and press Drop step on another from a paired phone. Each should commit `dropped` on the step's line, record `stepDropped` in the plan's log, and leave the step no longer failed. - unverified: Two Drop buttons at once in a browser   No made-up scene has two failed parts, so the rule `.toolbar button.ends ~ button.ends` in src/Salon.UI/wwwroot/salon.css was only read. Expected: "Drop c.1" and "Drop c.2" stand side by side at the right end of the toolbar. | 307678 |  |

## Texts that judged

- review attempt 2: role `32AC211DC710CBE4`, templates `AF815EFC57074346`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 1: 1 test failed: `Salon.UI.Tests.ActsTests.Each_state_of_a_plan_offers_its_ac…`
- check attempt 2: `build` exited 0: passed
- check attempt 2: `test` exited 0: 11,573 tests passed
- check attempt 3: `build` exited 0: passed
- check attempt 3: `test` exited 0: 11,574 tests passed

## Tool calls

- implement attempt 1: `read_file` 66, `search_files` 56, `build` 1, `test` 3, `plan_step` 1, 1 refused
- implement attempt 2: `read_file` 10, `search_files` 10, `build` 2, `test` 4, `look` 1
- review attempt 1: `read_file` 36, `build` 1, `search_files` 11, `test` 1, `look` 1, 2 refused
- implement attempt 3: `search_files` 7, `read_file` 8, `build` 2, `test` 3
- review attempt 2: `read_file` 20, `build` 1, `search_files` 13, `test` 2, `look` 1, 1 refused

## Session compressions

- implement attempt 1: 2
- review attempt 1: 1

## Loops

- check back to implement, iteration 1
- review back to implement, iteration 1

## Friction

- refused: implement attempt 1: `read_file` refused once: "Choose part (optionally whole), line with lines, or after or offset with count."
- compressed: implement attempt 1: session compressed 2 times; tokens before each: 165133, 162622
- waited: 33 min in all to start or for the machine's resources
- refused: review attempt 1: `read_file` refused 2 times: "This file has 6 part(s). Give part from 1."
- refused: review attempt 2: `read_file` refused once: "This file has 6 part(s). Give part from 1."
- review finding: review attempt 2: passed with findings: "- follow-up: A later change's difference lists the person's own drop   Found by reading, not run. `PlanChanges.Read` (src/Salon.Engine/PlanChanges.cs:88 and 112) compares `Plans.AsApproved(plan, state.Steps)` with the branch's document. A drop recorded by `StepDropped` is in the document and never in the approved steps, so every change proposed after a drop on the plan's branch gives the line `Dropped: - [ ] [[h]] {human} Try.`, though the change does not touch h. Before this attempt's mend the line went away once one change was approved; now it stays until the last gate lands. Ticks do not show there, because `Difference` leaves them out.      SAL-CN-11 calls this the difference from what was approved, and parts a task added already show in the same way as `Added:`, so it is no breach of the documents. It may still make the person think the owner asks to drop the step. Reading `before` with the drops of `state.Marked` laid over it would end it. - follow-up: No test calls PlanMoves.DropStepAsync   tests/Salon.Host.Tests/PlanResultTests.cs calls the real `MarkStepDoneAsync` (line 134, the warning that a finished plan was not moved) and `FailStepAsync` (lines 144 to 146). `DropStepAsync` in src/Salon.Host/PlanMoves.cs has no such call: the page's tests use a fake and `PairedPageTests` checks only what is passed on. If the move left out `notFinished`, or `PlanCheck.Drop` left out `Say(notFinished)`, every test would still pass. By reading, both are right. - follow-up: The revert's count leaves out the drops it takes back   `Unticks` in src/Salon.Core/PlanView.cs:486, the number behind "Revert N steps?", still counts ticks only. The task did not ask for it. The author names it as left for later. - follow-up: A choice reached only through a dropped part   `WithParts` in src/Salon.Core/PlanChoices.cs:524 leaves out dropped parts. By reading, a step whose text names a choice, and that waits on it only through a part since dropped, would be told that it does not wait on that choice. Rare, and not run. - unverified: A drop on a running server, a paired phone or the CLI   On the made-up page I opened the Drop step form of DEM-PL-3c and sent nothing. The two `plan drop` lines of src/Salon.Cli/Program.cs:444 were only read. To check: run `salon plan drop <step> --note <text>` on a failed step, and press Drop step on another from a paired phone. Each should commit `dropped` on the step's line, record `stepDropped` in the plan's log, and leave the step no longer failed. - unverified: Two Drop buttons at once in a browser   No made-up scene has two failed parts, so the rule `.toolbar button.ends ~ button.ends` in src/Salon.UI/wwwroot/salon.css was only read. Expected: "Drop c.1" and "Drop c.2" stand side by side at the right end of the toolbar."

## Files reported changed

- `docs/salon/concepts/SAL-CN-10-gate.md`
- `docs/salon/concepts/SAL-CN-7-plan.md`
- `docs/salon/concepts/SAL-CN-8-plan-step.md`
- `docs/salon/manual/commands.md`
- `docs/salon/manual/page.md`
- `docs/salon/manual/server.md`
- `docs/salon/styles/layout.md`
- `src/Salon.Cli/PlanCheck.cs`
- `src/Salon.Cli/Program.cs`
- `src/Salon.Core/PlanRun.cs`
- `src/Salon.Core/PlanView.cs`
- `src/Salon.Core/Plans.cs`
- `src/Salon.Engine/OutsideMet.cs`
- `src/Salon.Engine/PlanChanges.cs`
- `src/Salon.Engine/PlanMarksDone.cs`
- `src/Salon.Engine/ProposalWaits.cs`
- `src/Salon.Host/PairedPage.cs`
- `src/Salon.Host/PlanMoves.cs`
- `src/Salon.UI/Acts.cs`
- `src/Salon.UI/Components/Toolbar.razor`
- `src/Salon.UI/IPlanMoves.cs`
- `src/Salon.UI/wwwroot/salon.css`
- `tests/Salon.Engine.Tests/PlanStepDropTests.cs`
- `tests/Salon.Engine.Tests/PlanStepFailTests.cs`
- `tests/Salon.Engine.Tests/TestEngine.Plans.cs`
- `tests/Salon.Host.Tests/PairedPageTests.cs`
- `tests/Salon.UI.Tests/PlanColumnTests.cs`
- `tests/Salon.UI.Tests/ToolbarTests.cs`
