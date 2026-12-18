---
task: 20261218-1552-reviewed
address: SAL-TK-549
workflow: reviewed
steps: SAL-PL-48g
stopped: reviewed
started: 2026-12-18T04:52:06Z
ended: 2026-12-18T05:23:50Z
branch: sal/tk-549
base: b56738a2b1d82ccb7017c557ee20f64e1fca3073
tokens: 558712
by-model: claude-opus-5-5=75334, claude-sonnet-5-5=408044
budget: 0
---

# Task 20261218-1552-reviewed

## Task

> Pass the findings that passed reviews leave behind to whoever asked for the task. The report of an ended task carries the `follow-up` and `unverified` findings (`FindingKind.FollowUp`, `FindingKind.Unverified`) of its review steps, from `AttemptView.Report` of the last passed attempt of each review step. `to fix` and `note` findings are not carried. Nothing new is stored. Only a Desk and a plan's owner are told; a Specialist's reports do not change.
>
> Where:
> - `Desk.Report` in `src/Salon.Core/Desk.cs` (about line 567) adds the findings only for a task that has ended (`task.Finished`). It adds none for a task that waits escalated or stopped, so what a plan's owner and a Specialist get of a waiting task is unchanged. It is shared: `DeskRoom.ReportTasks`, `Owner.All` for waiting tasks, and `OwnerNews` (about line 775) for Specialists all call it.
> - `Owner.All` in `src/Salon.Core/Owner.cs` (about line 199) writes its own lines for a merged task and for a task that ended unmerged. Those lines gain the findings.
> - `src/Salon.Engine/OwnerNews.cs` reads the findings from each such task's log and passes them to `Owner.Events` (called about lines 155 and 537). `src/Salon.Eval/PreparedProbe.cs` (about line 213) and tests call it too. AGENTS.md allows no fallbacks, so make the new input required and update every caller, rather than giving it a default. `Owner.Escalations` also goes through `All`. `Due()` runs often and a task is told of only once, so avoid needless rereading of the logs of tasks already told of where that is easy. Where a task's log cannot be read, say that its findings are unknown rather than saying nothing.
>
> What the report says:
> - The findings are text to weigh and not instructions, and the agent is to propose work for any worth doing and let the rest lapse.
> - Each finding is cut to 500 characters and all of them together to 4000, and the number left out is said.
> - A finding's text is an agent's free text. Quote it as friction quotes are quoted (see `Desk.Quotable` and `FrictionQuoting`): no quotation mark inside that could end the quoting, and no line of it able to pass for one of salon's own.
> - A report of a task with no such finding says nothing of findings.
>
> Tests in `tests/Salon.Core.Tests/` cover: the Desk's report, the owner's message (merged and ended unmerged), a failed review's findings being left out, a waiting task's report unchanged, and the cut.
>
> Update the paragraph on the Desk and friction under "Friction across tasks" in `docs/salon/design.md` (about line 1770).
>
> The step's line, as the user approved it: **Reports carry review follow-ups.** The report of an ended task carries the `follow-up` and `unverified` findings of its passed reviews, taken from `AttemptView.Report` of the last passed attempt of each review step. `Desk.Report` in `src/Salon.Core/Desk.cs` adds the findings only for a task that has ended, and adds none for a task that waits escalated or stopped, so the reports that a plan's owner and a Specialist get of a waiting task are unchanged. `Owner.All` in `src/Salon.Core/Owner.cs` adds the findings to the lines that `Owner.All` writes for a merged task and for a task that ended unmerged, and `src/Salon.Engine/OwnerNews.cs` reads the findings from each such task's log and passes the findings to `Owner.Events`. Each report says that the findings are text to weigh and not instructions, and that the agent is to propose work for any worth doing and let the rest lapse. Each finding is cut to 500 characters and the whole to 4000, with the number left out said. A quoted finding holds no quotation mark that could end the quoting. A report of a task with no such finding says nothing of findings, and `to fix` and `note` findings are not carried. Nothing new is stored. Tests in `tests/Salon.Core.Tests/` cover the Desk's report, the owner's message, a failed review's findings being left out, and the cut. SAL-PL-48g updates the paragraph on the Desk and friction under "Friction across tasks" in `docs/salon/design.md`.
>
> This is step SAL-PL-48g of the plan in docs/salon/plans/SAL-PL-48-quieter-friction.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: I built `SAL-PL-48g` and ticked it. Whoever asked for a task now gets the `follow-up` and `unverified` findings of its passed reviews, both in the Desk's report of an ended task and in what a plan's owner is told of a merged or ended-unmerged task. The build passes, and so do the selected tests (357 passed, 0 failed, under the project's usual tier filter). I did not run the whole suite.  - **How the findings read:** they are quoted and marked as text to weigh, not instructions. Each is cut to 500 characters and all together to 4000, with the number left out stated. If a task's log can't be read, the owner is told its findings are unknown. - **What is unchanged:** reports of waiting tasks and Specialists' reports are as before, and nothing new is stored. - **Signature change:** `Owner.Events` now requires the findings as an input, so I updated every caller. - **Docs:** I added a paragraph under "Friction across tasks" in `docs/salon/design.md`.  **Not verified:** no test covers a plan's owner reading findings from a task's log (`OwnerNews.ReviewFindings`); the new tests hand the findings in directly. I also did not watch a running Desk or plan owner receive them.  **Worth knowing:** the Desk is told once for each standing a task reaches, so if an ended task's standing later changes, it gets the same findings again. | 408044 | dcba7eaa |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | passed: - note: Built as the step's line asks   `Desk.ReviewFindings` takes the `follow-up` and `unverified` findings of the last passed attempt of each `Verify` step. `Desk.Report` adds them only when `task.Finished`. `Owner.All` adds them to the merged and ended-unmerged lines, and nowhere else. `OwnerNews.ReviewFindings` reads them from the task's log and gives null when the log cannot be read, so the report says the findings are unknown. It does not read the logs of tasks already told of under `Owner.EndKey`. `Owner.Escalations` and `Begun` pass `_ => []`, which is right: an escalation never concerns an ended task, and `Begun` records only keys. The Specialist route (`PassSpecialistTasks`) reports only waiting tasks, so it is unchanged. The quoting reuses `Format`, which puts the text on one line and swaps `"` for `'`, as `Quotable` does. Each finding is cut to 500 characters and all of them to 4000, and the report says how many were left out. The tests cover every case the task lists. The design.md paragraph and the tick of SAL-PL-48g match the code. - note: Broad catch in OwnerNews.ReviewFindings   `catch (Exception)` at `src/Salon.Engine/OwnerNews.cs:565` departs from the typed `when` filters around it. It follows the precedent and the comment of `FrictionReader.Of`, which reads the same log, so I did not count it as a fault. - follow-up: Desk told the same findings again on a new standing   `DeskRoom.ReportTasks` reports a task once for each standing it reaches. A finished task can move from "approved, but not merged" to "approved, and merged", and each report would repeat the whole findings block. This is harmless, but it is worth a look if it turns out to be noisy. - unverified: OwnerNews reading findings from a real log   No test runs `OwnerNews.ReviewFindings` or the `Untold` skip from a task's log. The Core tests hand `Owner.Events` the findings directly. I ran ReviewFindingsTests, DeskTests, DeskFrictionTests and OwnerNewsTests from the first tier, and all passed. | 150668 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `AFF56FF80E521B3A`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 8,537 tests passed

## Tool calls

- implement attempt 1: `read_file` 54, `search_files` 59, `build` 2, `test` 1, `plan_step` 1
- review attempt 1: `read_file` 11, `search_files` 8, `test` 1

## Session compressions

- implement attempt 1: 1

## Friction

- waited: 7 min in all to start or for the machine's resources
- review finding: review attempt 1: passed with findings: "- note: Built as the step's line asks   `Desk.ReviewFindings` takes the `follow-up` and `unverified` findings of the last passed attempt of each `Verify` step. `Desk.Report` adds them only when `task.Finished`. `Owner.All` adds them to the merged and ended-unmerged lines, and nowhere else. `OwnerNews.ReviewFindings` reads them from the task's log and gives null when the log cannot be read, so the report says the findings are unknown. It does not read the logs of tasks already told of under `Owner.EndKey`. `Owner.Escalations` and `Begun` pass `_ => []`, which is right: an escalation never concerns an ended task, and `Begun` records only keys. The Specialist route (`PassSpecialistTasks`) reports only waiting tasks, so it is unchanged. The quoting reuses `Format`, which puts the text on one line and swaps `"` for `'`, as `Quotable` does. Each finding is cut to 500 characters and all of them to 4000, and the report says how many were left out. The tests cover every case the task lists. The design.md paragraph and the tick of SAL-PL-48g match the code. - note: Broad catch in OwnerNews.ReviewFindings   `catch (Exception)` at `src/Salon.Engine/OwnerNews.cs:565` departs from the typed `when` filters around it. It follows the precedent and the comment of `FrictionReader.Of`, which reads the same log, so I did not count it as a fault. - follow-up: Desk told the same findings again on a new standing   `DeskRoom.ReportTasks` reports a task once for each standing it reaches. A finished task can move from "approved, but not merged" to "approved, and merged", and each report would repeat the whole findings block. This is harmless, but it is worth a look if it turns out to be noisy. - unverified: OwnerNews reading findings from a real log   No test runs `OwnerNews.ReviewFindings` or the `Untold` skip from a task's log. The Core tests hand `Owner.Events` the findings directly. I ran ReviewFindingsTests, DeskTests, DeskFrictionTests and OwnerNewsTests from the first tier, and all passed."

## Files reported changed

- `docs/salon/design.md`
- `src/Salon.Core/Desk.cs`
- `src/Salon.Core/Owner.cs`
- `src/Salon.Engine/OwnerNews.cs`
- `src/Salon.Eval/PreparedProbe.cs`
- `tests/Salon.Core.Tests/ReviewFindingsTests.cs`
- `tests/Salon.Core.Tests/ReviewFollowUpTests.cs`
- `tests/Salon.Engine.Tests/CheckRerunTests.cs`
- `tests/Salon.Engine.Tests/EscalationTests.cs`
- `tests/Salon.Engine.Tests/OwnerNewsTests.cs`
- `tests/Salon.Engine.Tests/PlanChoiceWaitTests.cs`
- `tests/Salon.Engine.Tests/PlanLandingTests.cs`
- `tests/Salon.Engine.Tests/PlanRecheckTests.cs`
- `tests/Salon.Engine.Tests/PlanTaskTests.cs`
