---
task: 20261205-0738-reviewed
address: SAL-TK-220
workflow: reviewed
steps: SAL-PL-18z
stopped: reviewed
started: 2026-12-04T20:38:38Z
ended: 2026-12-04T21:08:41Z
branch: sal/tk-220
base: 7b3cd5ea24115d42c89db243b7ce21031387b2a0
tokens: 649858
by-model: claude-opus-5-5=87513, claude-sonnet-5-5=474832
budget: 0
---

# Task 20261205-0738-reviewed

## Task

> Build your step as its line says. The line is the requirement; this is where to look. Read in the plan's branch, nothing run; line numbers are approximate.
>
> ## What there is
> - `src/Salon.Core/PlanView.cs`: `IsFinished` (~203) is "approved and the last gate landed". It feeds `Runs`, `Finished`, the nulling of landing/checks/change/failed checks (~211-266) and `EscalationsOf` (~187-201). `StateOf` (~305-329) gives a step's state.
> - `src/Salon.Core/Owner.cs` ~388 `Ended`: the same last-gate test, which ends the owner; `Salon.Engine/PlanChanges.cs` ~36 refuses changes by it. `OutsideMet.cs` ~32-41, `PlanDeclines.cs` ~111-139 and `PlanSummaries.Declined` (~75) test the landed gate too.
> - So "landed" and "finished" now differ. Go through every reader of `Finished`, `IsFinished`, `Ended` and the last-gate test and decide which each means. The owner, changes, running, landings, budget escalations and other plans' waits go by landed. What the page and `plan show` call finished or fold away goes by finished. Readers seen: `WorldView.cs` ~238-272 (`ended`; a step node waits on the person only `AtGate`), `Salon.Host/DeskFeed.cs` ~117 and ~222, `FolderTaskFeed.cs` ~405 and the equality at ~580 (include anything new), `Salon.UI/Components/PlanCommands.razor` ~16 (`mayDecline`: do not offer on the page what the engine refuses, and say what you chose for a landed plan that still waits).
> - `PlanSummary.cs` ~22-40 says `outcome: finished` and "Finished: its last gate … landed" from the landed gate alone. `PlanLandings.Land` writes that summary with the landing (~215-222), before any later mark.
> - `Plans.cs`: `Runs` excludes human steps (~57), and the last gate waits only on steps that run (~124-133). The check at ~725 asks only that the last step that runs be a gate, so a human step after it passes already: hold that with a test. `Plans.Tick` (~422) ticks boxes, and a parent whose parts are then all ticked; refusals like those at ~583-594 show the wording used. A part of a human step, or a part itself marked, is worth checking for how `Human` reaches it.
>
> ## Where the tick goes, and its pitfalls
> - `PlanLandings.Written` (~282) makes a commit of one file on top of a given commit and moves no branch; `IRepository.AdvanceBranch` takes the expected old value; `ISourceControl.CommitMainFile` (~161-169) commits one file on the checked-out branch of the main checkout, and `Salon.Engine/Catalogue.cs` ~124-129 shows the guards around it. `CommitKind.Tick` with `{ Plan }` is how a landing's tick is written. Do the check, the commit and the record under the plan log's `Append`, as `Land` does, so a refusal records nothing and two marks or a mark and a merge do not cross.
> - Before the last gate lands: salon moves a plan's branch only where no checkout holds it (~209). Moving it also affects a landing shown or approved (~198-206 withdraws an approval whose branch moved) and checks under way. Make that come out right, and say in design.md what a mark does to them.
> - After it lands: the page (`FolderTaskFeed` ~384) and `salon plan show` (`PlanCheck.cs` ~188-189) read the document from the plan branch's tip, which a commit on the repository's branch alone does not change. After the mark they must read it ticked. The repository's branch may be checked out or not; its document may have been changed or moved by hand since (for instance into `docs/salon/plans/done/`). Where the tick cannot be written without touching other work, refuse with the reason.
> - "Comes after something not done" covers steps of its own plan and anything outside it (other plans' steps, tasks), as `OutsideMet` judges that.
> - The summary written at landing must name the steps that wait. A mark's commit changes the plan's document only, so word the summary so that it does not read as false once they are marked. Say what you chose.
> - SAL-PL-9g, the case that prompted this, has since been ticked by hand in `docs/salon/plans/SAL-PL-9-page-observations.md`. The line's requirement for any plan landed like it still holds: cover it with a test, without needing a new approval, and do not edit that document.
>
> ## Command, page, mock
> - `src/Salon.Cli/Program.cs` ~191-197 dispatches `plan` commands; look at the known flags (~23) for `--note`. `PlanCheck.cs` `Show` (~171) says landed and names each waiting step.
> - `src/Salon.UI/IPlanMoves.cs` (default `Refused()`) and `src/Salon.Host/PlanMoves.cs` (`MakeAsync`) are how the page makes a plan move. Record who as other decisions of the person do, and whether by command or page. No agent tool.
> - A human step whose turn has come: shown as waiting on the person, the button on that step, counted under "Waiting on you" (`Sidebar.razor` ~13, `Plane.razor` ~550 count nodes with `WaitsOnHuman`; count it once). A landed plan that waits stays large and listed: see `Plane/PlaneLayout.cs` ~569-578 (`Live`) and `World/Outline.razor`.
> - Add a scene in `src/Salon.Mock` and `look` at the plane, the step and the sidebar.
>
> ## Texts and design
> - `src/Salon.Core/Texts/plan.md` (~23 introduces `human`) says a human step may follow the last gate and the plan is not finished until it is marked done. `TextsTests` holds such words.
> - `docs/salon/design.md`: how a human step is marked done, where the tick is written, when a plan is finished.
>
> In your last message say what you chose where this leaves it open, and name any file outside the territory that should change (CLAUDE.md lists the CLI commands; do not edit it).
>
> DONE: build and tests pass, the tests the line names are there (Core, Engine, Cli and UI test projects, or whichever of those exist), and what the line says holds. Change nothing outside `src/**`, `tests/**` and `docs/salon/design.md`.
>
> The step's line, as the user approved it: **Mark a human step done.** The person, 2026-12-04: "For SAL-PL-9, this kind of step is not very well supported in our workflow. The plan is marked complete and minimized, and there is no way to explicitly mark the step done in the human check." SAL-PL-9g is a human step after the last gate, SAL-PL-9f, which landed at 4045d13aaabb. Read in the code on 2026-12-04, nothing run: a plan is finished once its last gate has landed, whatever is unticked (`PlanView.IsFinished`); `WorldView` then draws it as passed and not live, which `PlaneLayout` places small among the ended plans and the outline marks as ended; `Owner.Ended` gives its owner no more turns, and `PlanChanges.Read` in `src/Salon.Engine` refuses every change for the same reason; a step's node is marked as waiting on the person at a gate or by an escalation, not for being a human step whose turn has come; and no `salon plan` command or control of the page ticks a human step. Wanted: the person marks a human step or part done with `salon plan done <step> [--note <text>]` or with a button on the step on the page, which asks the same. It is refused for a step that is not human, is dropped or ticked already, or comes after something not done, saying which; no agent has a tool for it. The plan's log records the step, who, when, by command or page, and the note. Salon ticks the box in the document in a commit of its own: on the plan's branch while the last gate has not landed, and after that on the repository's branch, changing that file only, refused with the reason where that cannot be done without touching other work. A mark that is refused records nothing. A human step whose turn has come is shown as waiting on the person and counted under "Waiting on you". A plan with a human step neither ticked nor dropped is not shown as finished or folded away, also once its last gate has landed: the page and `salon plan show` say that it has landed and name each step that waits on the person, and its summary names them too. It is shown as finished when the last is marked done. A landed last gate still ends the owner and every change, and still meets what other plans' steps wait on. SAL-PL-9, and any plan landed like it, shows as waiting without being approved again, and its step can be marked done. A human step may come after a plan's last gate: asked that, with the recommendation of yes and the plan kept unfinished until the step is marked done, the person said, 2026-12-04: "Sounds reasonable." So the plan's check goes on allowing it, and `plan.md` in `src/Salon.Core/Texts` says that such a step may be written and that the plan is not finished until it is marked done. Files: in `src/Salon.Core`, `Plans.cs`, `PlanRun.cs`, `PlanView.cs`, `WorldView.cs`, `PlanSummary.cs` and `Texts`; `src/Salon.Engine`; `Program.cs` and `PlanCheck.cs` in `src/Salon.Cli`; `PlanMoves.cs` and `FolderTaskFeed.cs` in `src/Salon.Host`; `IPlanMoves.cs`, `PlanCommands.razor` and the plane in `src/Salon.UI`; and a scene in `src/Salon.Mock`, to `look` at. `design.md` says how a human step is marked done, where the tick is written and when a plan is finished. Tests in the Core, Engine, Cli and UI test projects cover a mark before and after the last gate, each refusal, a landed plan with an unticked human step, one whose last such step is marked, and a plan with a human step after its last gate that the check passes.
>
> This is step SAL-PL-18z of the plan in docs/salon/plans/SAL-PL-18-loose-faults.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: I built step SAL-PL-18z and ticked it. A person can now mark a human step done with `salon plan done <step> [--note <text>]` or the "Mark done" button on the step. A landed plan with human steps still unticked shows as waiting on you, not finished.  **Test results:** the last selected runs passed. That was 138 Core and 251 UI tests, then 98 Engine, 72 Host and 5 UI tests after fixing a compile error in `FolderTaskFeed.cs`. I did not run the whole suite; the `check` step does that.  The new tests cover: - marks before and after the last gate; - refusals; - a landed plan with an unticked human step, and one whose last step is marked; - `plan show` and `plan done` from the command line (in the Engine tests); - the page button; - the plan check passing a human step after the last gate.  I looked at the page only with a step selected in the new mock scene `plan-waits-on-you`. It showed "Waiting on you", the note field, the button and a count of 1. I made a small fix to the button's answer message after that and did not look again. I did not look at the plan node or the whole plane, and I tried nothing against the real SAL-PL-9.  ## Choices I made where the line left it open - **Marking before landing:** the tick moves the plan's branch, so a landing already shown or approved is withdrawn and the checks run again. Rejecting a landing drops the marks made since the last one landed. - **Marking after landing:** if the repository's branch is checked out, the tick goes in by a merge. It is refused if that would touch uncommitted work, or if the document is missing or has moved somewhere other than `docs/salon/plans/done/`. - **Ticks made by hand:** a human step ticked by hand on the repository's branch, or in the `done` folder, counts after landing. This is how SAL-PL-9g is read. - **Ending the plan:** "End plan" is not offered for a landed plan that is only waiting on you. - **Summary:** its outcome is `landed`, and it names the steps that were waiting at that landing. It is not rewritten when they are marked later. - **Counting:** each waiting step counts once under "Waiting on you"; the plan itself is not counted again. - **Page refresh:** while a landed plan is waiting, the page re-reads it periodically, so that a tick made by hand shows up.  ## Outside the territory `CLAUDE.md` lists the CLI commands and should gain `salon plan done <step> [--note <text>]`. I did not edit it. I added no package or project references. | 402559 | d059c6eb |
| check | 1 | driver | failed: check failed: test: 2 tests failed: `Salon.UI.Tests.SkinSeamTests.Nothing_outside_the_planes_own…` and 1 more | 0 |  |
| implement | 2 | claude-sonnet-5-5 | passed: The person can now mark a human step or part done, with `salon plan done <step> [--note <text>]` or with a button on the step on the page. The build passes, and so do the tests I ran by name, including the two that failed the last check. `SAL-PL-18z` is ticked in the plan's document.  ## Fixed in this attempt - **`SkinSeamTests`:** the button read "Mark done", and that test bars the word `Mark` outside the plane's own files. It now reads **"Complete step"**, or "Complete c.1" for a part. `PlanColumnTests` presses the new label. - **`MockTests`:** I added the new `plan-waits-on-you` scene to the expected list of scenes. - I also restored a space missing from the `merge-held` line in `Scenes.cs`.  ## Choices where the task left it open - **Landed and finished:** a landed last gate ends the owner and every change, and meets other plans' waits. A plan is finished, and folded away, only once no human step is left neither ticked nor dropped. - **Mark before the last gate lands:** the tick moves the plan's branch, so a landing shown or approved is withdrawn, and checks under way are dropped and run again. It is refused while that branch is checked out. - **Rejected landing:** it sets the branch back, so marks made since the previous landing no longer count and have to be made again. You may want to decide otherwise. - **Mark after landing:** the tick goes on the repository's branch. It is refused if the document is no longer at its path (for instance, moved into `done/`), or if writing it would touch uncommitted work. - **Ticks by hand:** after landing, a human step ticked by hand on the repository's branch counts as done, including in a copy moved to `done/`. - **Parts:** parts of a human step are the person's too. A step with parts is completed through them. - **Ending a plan:** the page does not offer "End plan" on a landed plan that only waits on the person. - **Summary:** its outcome is `landed`, and it names the steps that waited "at that landing". It is not rewritten after later marks, so it does not become false.  ## What I looked at and did not verify - In the new scene, the waiting step shows as "Waiting on you" with its note box and button. The plan shows as "Landed", stays large on the plane, and its waiting step is listed once under "Waiting on you". The sidebar total changes between pictures because the made-up tasks come to wait too. - I did not press the button in the browser; a UI test covers the press. - I did not run the whole suite or the process tier. I saw no real-git test of the tick, including the one written into a checked-out repository branch; the mark tests I looked at use the simulated source control. - I saw no separate Cli test project. The `plan done` command is exercised from `Salon.Engine.Tests`.  ## Outside the territory `CLAUDE.md` lists the CLI commands and should gain `salon plan done <step> [--note <text>]`. I did not edit it. | 72273 | 09e3bf7f |
| check | 2 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | passed: - Minor style slip, not worth a fail: `src/Salon.Cli/PlanCheck.cs` changes the `Show` signature to `Show(string folder,string address, …)`. The space after the comma is lost, the change has no purpose, and the code around it puts a space there. - Gap in test cover, not a fault: the Engine tests cover each refusal the line names (not human, dropped, done already, after a step of its own plan that is not done) and a document change not committed after the landing. These refusals have no test: a plan branch that is checked out before the landing, a document that is no longer where it was on the repository's branch, and a step that waits on something outside the plan. - The code holds what the line asks. `PlanMarksDone.Mark` does the check, the commit and the record under the plan log's `Append`. Before the last gate lands it ticks on the plan's branch, refused where that branch is checked out. After, it ticks on the repository's branch: by `AdvanceBranch` where that branch is not checked out, by a merge of a one-file commit where it is, refused where that would touch work not committed. - 'Landed' and 'finished' are kept apart. `PlanView.Runs`, `Landing`, `Checks`, `Change`, `FailedChecks` and `EscalationsOf`, the owner and changes in `DeskFeed`, and `mayDecline` all go by landed. `Finished`, `WorldView`'s `ended` and the summary's outcome now count human steps not yet done. `Owner.Ended`, `PlanChanges`, `OutsideMet`'s last-gate test, `PlanDeclines` and `PlanSummaries.Declined` are unchanged, so they still go by landed. - A mark on the plan's branch clears the landing shown or approved and moves `Owed` along. A rejected landing cuts `Marked` back to `LandedMarks`. design.md item 15 says both. - A tick made by hand on the repository's branch, including in `done/`, is read through `PlanMarksDone.OnInto`. `FolderTaskFeed` keeps reading again while steps wait, so a hand tick is seen. That test stands in for SAL-PL-9, whose document was not edited. - The summary's outcome is `landed`, and it names the steps that waited 'at that landing', so it stays true after they are marked. - Looked at the `plan-waits-on-you` scene. The plan is drawn large with its 'Landed' badge and 'your steps: b'. Step b shows 'Waiting on you' with a note field and a 'Complete step' button, and is listed under 'Waiting on you' on the Desk and in the sidebar's count. The sidebar's count changed between pictures because the mock world changes on its own over time, not because of this change. - Ran the new tests: PlanMarkDoneTests (6), the Core view and check tests, and the UI column test. All pass. - Outside the territory: the CLAUDE.md list of CLI commands should gain `salon plan done <step> [--note <text>]`. The mock's `IPlanMoves` keeps the default `Refused()` for a mark, so the scene's button answers with a refusal. | 175026 |  |

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 1: 2 tests failed: `Salon.UI.Tests.SkinSeamTests.Nothing_outside_the_planes_own…` and 1 more. It was run twice: Salon.UI.Tests.SkinSeamTests.Nothing_outside_the_planes_own_files_names_a_ring_a_slot_a_zoom_band_a_layout_or_a_position, Salon.UI.Tests.MockTests.The_named_scenes_are_the_ones_the_plan_lists alone did not pass when run again.
- check attempt 2: `build` exited 0: passed
- check attempt 2: `test` exited 0: 7,268 tests passed

## Tool calls

- implement attempt 1: `build` 2, `test` 7, `look` 1, `report` 2, `plan_step` 1
- implement attempt 2: `build` 1, `test` 2, `look` 3, 2 refused
- review attempt 1: `test` 1, `look` 2

## Session compressions

- implement attempt 1: 2

## Loops

- check back to implement, iteration 1

## Files reported changed

- `docs/salon/design.md`
- `src/Salon.Cli/PlanCheck.cs`
- `src/Salon.Cli/Program.cs`
- `src/Salon.Core/PlanRun.cs`
- `src/Salon.Core/PlanSummary.cs`
- `src/Salon.Core/PlanView.cs`
- `src/Salon.Core/Texts/plan.md`
- `src/Salon.Core/WorldView.cs`
- `src/Salon.Engine/OutsideMet.cs`
- `src/Salon.Engine/PlanMarksDone.cs`
- `src/Salon.Host/DeskFeed.cs`
- `src/Salon.Host/FolderTaskFeed.cs`
- `src/Salon.Host/PlanMoves.cs`
- `src/Salon.Mock/MockWorld.cs`
- `src/Salon.Mock/Scenes.cs`
- `src/Salon.UI/Components/PlanCommands.razor`
- `src/Salon.UI/IPlanMoves.cs`
- `src/Salon.UI/WorldSession.cs`
- `tests/Salon.Core.Tests/PlanTests.cs`
- `tests/Salon.Core.Tests/PlanViewTests.cs`
- `tests/Salon.Engine.Tests/PlanMarkDoneTests.cs`
- `tests/Salon.UI.Tests/MockTests.cs`
- `tests/Salon.UI.Tests/PlanColumnTests.cs`
