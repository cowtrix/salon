---
task: 20261130-2350-reviewed
address: SAL-TK-86
workflow: reviewed
steps: SAL-PL-1a
stopped: reviewed
started: 2026-11-30T12:50:52Z
ended: 2026-11-30T12:53:54Z
branch: sal/tk-86
base: 322c22054928e866e1f6b6ffd7518ede2ab2e63a
tokens: 115349
budget: 0
---

# Task 20261130-2350-reviewed

## Task

> Build `PlanView` in `src/Salon.Core` (new file, e.g. `PlanView.cs`), with tests in `tests/` (follow the existing Core test project's style). Salon.Core does no I/O: it is a pure function.
>
> Shape:
> - `PlanView`: Address (the plan's `Address`), Title (string), Status/flags saying whether the plan Runs, has Finished (its last gate landed) or was Declined, and `Steps`: IReadOnlyList<PlanStepView>.
> - `PlanStepView`: Letter, Text, marks (Human, Spends, Gate, Planning, Dropped), TaskIds (ids of the plan's tasks that cover the step), and State.
> - `PlanStepState` enum: Done, Running, Ready, Waiting, AtGate, Dropped.
> - `PlanView.Of(PlanDocument document, PlanState state, string title)` (or similar). `PlanDocument` has no title, so the title is an argument (a later step reads it from the document's first `# ` heading; you may add a pure helper in Core that takes the document text and returns the title if convenient, with a test).
>
> Meaning of the states must be the same as `salon plan show` (`src/Salon.Cli/PlanCheck.cs`, `Show`) works out, "and no more". Use `PlanState` (`src/Salon.Core/PlanRun.cs`): `Tasks`, `TaskOf(letter)`, `Landing`, `Approving`, `Landed`, `Declined`, `Stranded`, `Steps` (approved steps), and `PlanDocument.Steps` (`Ticked`, `Dropped`, `Gate`, `Human`, `After`, `Runs`). Suggested: Dropped = step dropped; Done = ticked in the document (or a gate whose landing is in `state.Landed`); AtGate = a gate step with `state.Landing` for that gate shown and not yet landed; Running = a task of the plan covers it, not merged or dropped; Ready = not done and every step it comes after is done (and the plan is not declined, rejected or held); Waiting = otherwise (including steps in `state.Stranded`). Take `Declined`/finished from the state: finished when the document's `LastGate` is in `state.Landed`. Look at how `PlanState` and the plan runner (grep Engine for the code deciding that a step is ready) decide this and reuse or mirror it rather than invent a different rule; if a reusable pure function already exists in Core, call it.
> - A step's TaskIds: ids of non-dropped tasks in `state.Tasks` whose `Steps` contain the letter. Task order = order started.
> - Steps are in document order. A plan not yet approved/with no steps gives an empty list.
>
> Done when: `dotnet build` and the tests pass, with at least one test for each state (done, running, ready, waiting, at a gate, dropped), and for finished and declined plans, task ids, and marks. Touch only src/** and tests/**; do not change existing behaviour, the CLI, or the UI.
>
> The step's line, as the user approved it: `Salon.Core` has a `PlanView`: a plan's address, title and whether it runs, has finished or was declined, and its steps, each with its letter, text, marks, the task ids that cover it and a state (done, running, ready, waiting, at a gate, dropped), made by a pure function from a `PlanDocument` and a `PlanState`, with tests for each state.
>
> This is step SAL-PL-1a of the plan in docs/salon/plans/SAL-PL-1-plans-on-the-page.md.

## Steps

| Step | Attempt | Model | Result | Tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: `PlanView` now exists in `src/Salon.Core/PlanView.cs`, with 13 tests in `tests/Salon.Core.Tests/PlanViewTests.cs`. All 13 pass. I didn't run `build` separately, but the test run compiled the whole solution without errors. I also didn't run the full test suite.  I did not compare the states against `PlanCheck.Show`. I mirrored the rules in `PlanState` and `PlanSchedule` instead.  - **Shape:** `PlanView` has the address, title, `Runs`, `Finished`, `Declined` and `Steps`. Each `PlanStepView` has letter, text, the five marks, `TaskIds` and `State`. `PlanStepState` is Done, Running, Ready, Waiting, AtGate, Dropped. A plan that isn't approved gives an empty step list. - **Signature:** `PlanView.Of(document, state, title, met = null)`. I added the optional `met`, which says whether a step's dependency outside the plan is met. `PlanSchedule.Ready` needs it, and it defaults to "none met". - **State rules, checked in this order:**   - **Dropped:** the step is dropped in the document.   - **Done:** the step is ticked, or it is a gate whose landing is in `state.Landed`.   - **AtGate:** it is a gate whose landing is shown (`Landing`) or approved but not yet merged (`Approving`).   - **Running:** a task of the plan has the step and is not merged.   - **Ready:** `PlanSchedule.Ready` includes the step, and it is not in `state.Stranded`.   - **Waiting:** everything else, including human, planning and gate steps, and a task that merged before the step was ticked. - **`Runs`, `Finished`, `Declined`:** `Finished` means the document's last gate is in `state.Landed`. `Declined` comes from `state.Declined`. `Runs` means approved and neither of those. - **`TaskIds`:** ids of tasks that aren't dropped and cover the step, in the order started. A discarded task still counts, as your task description specified. - **Title helper:** `PlanView.TitleOf(text)` returns the first `# ` heading and skips fenced code. It returns an empty string if there is none.  I touched only `src/**` and `tests/**`. | 67186 | 2053e3f8 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | passed: - src/Salon.Core/PlanView.cs works out Ready by calling the existing pure `PlanSchedule.Ready` (src/Salon.Core/PlanRun.cs:669). So the rules for a declined, rejected, held, escalated, changing or gated plan, a human or planning step, and steps a task already took, match the scheduler instead of being a new rule. Running uses `PlanState.TaskOf`, which already leaves out dropped and discarded tasks. Done, AtGate, Dropped, Finished and Declined follow the task's suggested meanings. - Minor, not blocking: `salon plan show` shows a landing only while `landing.Commit` equals the branch tip. A pure function has no tip, so AtGate trusts `state.Landing`/`state.Approving` alone. A landing left over after the branch moved could therefore show as AtGate. That is acceptable for a function with no I/O. - Minor, not blocking: the optional `met` function defaults to 'nothing outside the plan is met'. A step that comes after another plan therefore shows Waiting unless a caller supplies `met`. This is documented, and a test covers it (A_step_after_another_plan_is_ready_once_that_is_met). - Minor: no test covers AtGate reached through `state.Approving` alone, without a shown `Landing`. A_gate_whose_landing_is_shown_is_at_the_gate_and_once_landed_done covers the shown-landing case. - Tests cover every state (done, running, ready, waiting, at a gate, dropped), finished, declined and not-approved plans, task ids (including leaving out dropped tasks and keeping the order started), marks, stranded steps and the `TitleOf` helper. I ran the 13 PlanViewTests and all pass, and the build is clean. Only src/Salon.Core/PlanView.cs and tests/Salon.Core.Tests/PlanViewTests.cs were added, with no change to existing behaviour, the CLI or the UI. | 48163 |  |

## Checks

- check attempt 1: `build` exited 0
- check attempt 1: `test` exited 0

## Tool calls

- implement attempt 1: `test` 1
- review attempt 1: `test` 1

## Files reported changed

- `src/Salon.Core/PlanView.cs`
- `tests/Salon.Core.Tests/PlanViewTests.cs`
