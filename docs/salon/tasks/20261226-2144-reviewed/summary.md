---
task: 20261226-2144-reviewed
address: SAL-TK-947
workflow: reviewed
steps: SAL-PL-90a
stopped: reviewed
started: 2026-12-26T10:44:25Z
ended: 2026-12-26T11:46:58Z
branch: sal/tk-947
base: 19ee80fe2b4d93e3be62336f9104bcbeb0a92097
tokens: 656170
by-model: claude-opus-5-6=199189, claude-sonnet-5-6=257792
budget: 0
---

# Task 20261226-2144-reviewed

## Task

> Goal: the person can record that a `human` step they tried did not work. This step covers the log, the command, `salon plan show`, the summary and the documents. The Desk's news of a failure is SAL-PL-90b and the page is SAL-PL-90c, so leave escalations, `PlanView`, `WorldView`, `src/Salon.UI` and `src/Salon.Host` alone.
>
> Start here:
> - `src/Salon.Core/PlanRun.cs`. `StepMarkedDone` (line 47) is the event to copy the shape of, without its branch and commits. Register the new type in the `JsonDerivedType` list above `PlanEvent`, as `SalonJson` refuses a type it does not know. `HumanSteps` (line 67) holds `Ticked`, `HasLanded`, `Unticked` and `Refusal`. `PlanState` holds `Marked`, `LandedMarks` and `LandedSeq` (from line 1200), and applies events near lines 1478-1512.
> - `src/Salon.Engine/PlanMarksDone.cs`. `Mark` shows how the document is read, inside `PlanLog.Append`, before `HumanSteps.Refusal` is asked: the plan's branch, then `OnInto` once the last gate has landed, and `outside.Holds` against both branches. The new act must judge from the same reading, so share it with `Mark` and do not copy it. What `Mark` does after the refusal (tick, commit, move a branch, `PlanFinishing`) has no part in a failure.
> - `src/Salon.Cli/PlanCheck.cs`. `Done` (line 261) is the command to follow. `Show` (line 286) has the "these wait on you" block at line 332.
> - `src/Salon.Cli/Program.cs`. `plan done` appears in the usage text (line 79), in its explanation (line 166) and in the dispatch (line 434).
> - `src/Salon.Core/PlanSummary.cs`. `Write` and `Became` give what became of each step.
>
> Settled:
> - A failure ticks nothing. An unticked step already holds what comes after it and keeps the plan unfinished, so add no rule to `PlanSchedule` and no new step state.
> - Whether a failure stands depends on the document as well as the log: a step may be ticked by hand, or on the repository's branch after the landing. Judge it against the document that `HumanSteps.Ticked` gives, and define it in one place in `src/Salon.Core`, because the later steps SAL-PL-90b, 90c and 90g read the same rule.
> - Only the latest failure of a step stands. Earlier ones stay readable in order.
> - On `LandingRejected`, the failures recorded since the last merged landing stop standing for good but stay in the list. Decide this when the event is applied, so that a failure recorded after the rejection stands. `Marked.Take(LandedMarks)` is the matching rule for marks, but it removes them, and a failure is not to be removed.
> - The new event leaves `Landing`, `Approving`, `HeldGate` and `Owed` as they are, since no branch moves.
> - The note is trimmed, and a note of only white space is refused with nothing recorded. `salon plan fail` without `--note` says that a note is needed and how to write the command.
> - `salon plan show` gives failures with their notes before the last gate has landed too. For a landed plan, a step with a standing failure is in the failed list and not in the "these wait on you" list. The plan is still said to be not finished where only failed steps are left. A failed step can still be marked done, so show that command with it.
> - The summary is built from the log when salon writes it now. Do not add a new time of writing.
> - `src/Salon.Cli/InsideStep.cs` refuses, inside a task's step, every command it does not list. Leave `plan fail` off its list.
>
> Documents: SAL-CN-7 "Human steps and landing" and "Finished", SAL-CN-8 where it names `salon plan done`, and in `docs/salon/manual/commands.md` the list of commands near line 669. Say only what this step builds: do not write that the Desk is told or that the page has the act.
>
> Tests: copy `tests/Salon.Engine.Tests/PlanMarkDoneTests.cs` for `PlanStepFailTests`: its plan text, `Approved()`, `LandAsync`, `View`, and `Refused`, which also checks that no event was recorded. Its `Mark` goes through a helper in `tests/Salon.Engine.Tests/TestEngine.Plans.cs` (line 118), so add one beside it for the failure. `PlanGateMovesTests.cs` has tests that reject a landing. The step is done when each fault that its line names has a test that would fail on it, and when these also hold: the repository's and the plan's branches are at the same commits after a failure as before it, a landing that was shown is still shown, and the event reads back from the log.
>
> The step's line, as the user approved it: **Record a failed step.** A new `stepFailed` event in `src/Salon.Core/PlanRun.cs` records the step, the note, who and whether by command or page. `PlanState` keeps every failure in the order made. The latest failure of a step stands while the step is neither ticked nor dropped. A failure made since the last landing stops standing on `LandingRejected`. `PlanMarksDone` defines the act that fails a step. The act is refused wherever `HumanSteps.Refusal` refuses the mark, and for an empty note. The act makes no commit and withdraws no landing. The command is `salon plan fail <step> --note <text>`. No agent gets a tool that fails a step. `salon plan show` and `PlanSummary` give each failure with its note. For a landed plan `salon plan show` lists the failed steps apart from the steps that wait on the person. Marking a failed step done works as now. The step updates SAL-CN-7 ("Human steps and landing", "Finished"), SAL-CN-8 and `docs/salon/manual/commands.md`. A new `PlanStepFailTests`, after `PlanMarkDoneTests`, catches: a later step or gate that starts after a failure; a plan finished with a failed step; a step failed that could not be marked done; an earlier note lost when the step is failed again; and a failure still standing after its landing is reverted.
>
> This is step SAL-PL-90a of the plan in docs/salon/plans/SAL-PL-90-fail-a-human-step.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-6 (high) | passed: `salon plan fail <step> --note <text>` now records that a `human` step you tried did not work. I ticked SAL-PL-90a.  **What it does** - A new `stepFailed` event keeps the step, the note, who, and whether it came by command or page. It makes no commit, moves no branch and leaves a shown landing shown. - It is refused wherever `salon plan done` would refuse the step's turn, and with an empty note. Without `--note`, the command says how to write it. - The rule for which failure stands is `HumanSteps.Standing` in `src/Salon.Core/PlanRun.cs`. - `PlanMarksDone` uses one shared reading of the plan's document for both marking and failing. - `salon plan show` lists failed steps with their notes, apart from the steps that wait on you. Older or withdrawn failures appear under "Failed before". The plan summary gives each failure under its step. - SAL-CN-7, SAL-CN-8 and `commands.md` are updated. No agent has a tool that fails a step, and `plan fail` is refused inside a task's step.  **One reading to check:** only a step's latest failure can stand. If a reverted landing takes that one back, an earlier failure of the same step does not stand again, even one made before the previous landing.  **Tests:** the new `PlanStepFailTests` and the related plan, text and architecture tests passed. After that run I renamed one local variable in `PlanCheck.Show`. The rebuild and retest were still queued behind other work on the machine, so salon's `check` step will be the first to compile it. I did not run the process tier, as nothing that starts git, salon or a server changed.  **Files the plan did not list:** I added a `Fail` helper in `tests/Salon.Engine.Tests/TestEngine.Plans.cs`, as the task asked. | 182476 | 7921e9e3 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-6 (high) | failed: - to fix: No test fails if a gate starts after a failure   The step's line names the fault "a later step or gate that starts after a failure", and the task says the step is done when each named fault has a test that would fail on it. Only the step half is covered.      In `tests/Salon.Engine.Tests/PlanStepFailTests.cs`, `A_failed_step_is_recorded_and_nothing_after_it_starts` fails step a, then calls `CheckAsync` and asserts that no `LandingChecked` was recorded. The plan's gate is `[[b]] {after f; gate}`, and f is a task's step that no task has done in this test. The gate therefore cannot be reached whatever the failure does. The assertion would pass even if a failure counted step a as done.      Mend: test a gate held by nothing but the failed step, for example a plan text with the task's step already ticked, `[[a]] {human}` and `[[b]] {after a; gate}`. Fail a, run `Next` and `CheckAsync`, and assert no `LandingChecked`. Then mark a, run them again and assert that the landing is checked, which shows that only a held the gate. Drop the present gate assertion, which shows nothing. - to fix: SAL-CN-7 says the summary gives every failure   `docs/salon/concepts/SAL-CN-7-plan.md`, "Human steps and landing", now ends: "`salon plan show` and the plan's summary give each failure." That is untrue of the summary for a step tried after the last gate, which is the case this plan was written for (`SAL-PL-87f`).      The summary is written once, in the commit of the last gate's landing (`src/Salon.Engine/PlanLandings.cs:513`), or when the plan is declined. The same concept says so near line 237. The task settled that no new time of writing is added, so the behaviour is right and the sentence is wrong. A person who fails a step of a landed plan would look in `summary.md` and not find the note.      Mend: say that `salon plan show` gives each failure, and that the summary gives those recorded before it was written. - follow-up: No test drops a step that has a standing failure   `HumanSteps.Standing` (`src/Salon.Core/PlanRun.cs`) ends a failure's standing where the step is dropped, in the document or in the approved steps. No test in `PlanStepFailTests` drops a failed step, so both conditions could be removed and every test would pass. The step's line does not name this fault, so it does not hold the change. `SAL-PL-90g` builds Drop step on this rule. A row that folds a `StepFailed` and then a `ChangeApproved` that drops the step would cover it, here or there. | 228346 |  |
| implement | 2 | claude-sonnet-5-6 (high) | passed: `salon plan fail <step> --note <text>` now records that a `human` step you tried did not work, and both of the review's faults are mended. SAL-PL-90a is ticked.  **What it does** - A new `stepFailed` event keeps the step, the note, who, and whether it came by command or page. It makes no commit, moves no branch and leaves a shown landing shown. - It is refused wherever `salon plan done` would refuse the step, and with an empty note. Without `--note`, the command says how to write it. - `HumanSteps.Standing` in `src/Salon.Core/PlanRun.cs` decides which failures stand. - Marking and failing a step share one reading of the plan's document. - `salon plan show` lists failed steps with their notes, apart from the steps that wait on you. Older or withdrawn failures appear under "Failed before". - The plan summary gives failures under their steps, but only those recorded before it was written. A step you try after the last gate has landed shows its note in `salon plan show`, not in the summary. - SAL-CN-7, SAL-CN-8 and `commands.md` are updated. No agent has a tool that fails a step, and `plan fail` is refused inside a task's step.  **Changed after review** - A new test uses a plan whose gate waits only on a `human` step. The gate is not checked while that step is failed, and is checked once it is marked done. It replaces the old assertion, which would have passed whatever a failure did. - SAL-CN-7 no longer says the summary gives every failure. - I also added the test the review suggested: a dropped step's failure no longer stands. It covers a drop in the approved steps, not a drop written only in the document.  **One reading to check:** only a step's latest failure can stand. If a reverted landing takes that one back, an earlier failure of the same step does not stand again, even one made before the previous landing.  **Tests:** `PlanStepFailTests` and the related plan, text and architecture tests passed, 116 in all. I did not run the whole first tier, which salon's `check` step does, or the process tier, as nothing that starts git, salon or a server changed.  **Files the plan did not list:** I added a `Fail` helper in `tests/Salon.Engine.Tests/TestEngine.Plans.cs`, as the task asked. | 75316 | 84a9e407 |
| check | 2 | driver | passed: checks passed | 0 |  |
| review | 2 | claude-opus-5-6 (high) | passed: - follow-up: A drop written only in the document is not tested   `A_failed_step_dropped_by_an_approved_change_no_longer_stands` in `tests/Salon.Engine.Tests/PlanStepFailTests.cs` covers the half of `HumanSteps.Standing` (`src/Salon.Core/PlanRun.cs`) that reads the approved steps. The other half, `!IsDropped(document, step)`, could be removed and every test would still pass. This is what is left of the last review's follow-up. SAL-PL-90g writes `dropped` in the document and relies on that half, so its `PlanStepDropTests` is a good place for the row: a failed step, and a failed part of a step, dropped in the document alone. - follow-up: A test method is still async with nothing awaited   `A_failed_step_is_recorded_and_nothing_after_it_starts` in `tests/Salon.Engine.Tests/PlanStepFailTests.cs` lost its only `await` when the gate assertion moved to its own test, but is still `async Task`. The build accepts it. Make it `void` when the file is next changed. | 170032 |  |

## Texts that judged

- review attempt 2: role `32AC211DC710CBE4`, templates `DC4856A0FFCAAB4B`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 11,428 tests passed
- check attempt 2: `build` exited 0: passed
- check attempt 2: `test` exited 0: 11,430 tests passed

## Tool calls

- implement attempt 1: `read_file` 17, `search_files` 23, `build` 4, `test` 4, `report` 2, `plan_step` 1, 1 refused
- review attempt 1: `read_file` 10, `search_files` 10, `test` 1, 2 refused
- implement attempt 2: `search_files` 10, `read_file` 2, `test` 2
- review attempt 2: `read_file` 10, `search_files` 7, `test` 1, `build` 1

## Loops

- review back to implement, iteration 1

## Friction

- refused: implement attempt 1: `search_files` refused once: "Give limit as a whole number of 1 or more."
- waited: 28 min in all to start or for the machine's resources
- refused: review attempt 1: `read_file` refused 2 times: "Choose part (optionally whole), line with lines, or after or offset with count."
- review finding: review attempt 2: passed with findings: "- follow-up: A drop written only in the document is not tested   `A_failed_step_dropped_by_an_approved_change_no_longer_stands` in `tests/Salon.Engine.Tests/PlanStepFailTests.cs` covers the half of `HumanSteps.Standing` (`src/Salon.Core/PlanRun.cs`) that reads the approved steps. The other half, `!IsDropped(document, step)`, could be removed and every test would still pass. This is what is left of the last review's follow-up. SAL-PL-90g writes `dropped` in the document and relies on that half, so its `PlanStepDropTests` is a good place for the row: a failed step, and a failed part of a step, dropped in the document alone. - follow-up: A test method is still async with nothing awaited   `A_failed_step_is_recorded_and_nothing_after_it_starts` in `tests/Salon.Engine.Tests/PlanStepFailTests.cs` lost its only `await` when the gate assertion moved to its own test, but is still `async Task`. The build accepts it. Make it `void` when the file is next changed."

## Files reported changed

- `docs/salon/concepts/SAL-CN-7-plan.md`
- `docs/salon/concepts/SAL-CN-8-plan-step.md`
- `docs/salon/manual/commands.md`
- `src/Salon.Cli/PlanCheck.cs`
- `src/Salon.Cli/Program.cs`
- `src/Salon.Core/PlanRun.cs`
- `src/Salon.Core/PlanSummary.cs`
- `src/Salon.Engine/PlanMarksDone.cs`
- `tests/Salon.Engine.Tests/PlanStepFailTests.cs`
- `tests/Salon.Engine.Tests/TestEngine.Plans.cs`
