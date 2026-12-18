---
task: 20261218-1505-reviewed
address: SAL-TK-540
workflow: reviewed
steps: SAL-PL-48a
stopped: reviewed
started: 2026-12-18T04:05:44Z
ended: 2026-12-18T04:14:15Z
branch: sal/tk-540
base: 4920c7f8b415766836172877985bd594b519fa23
tokens: 170779
by-model: claude-opus-5-5=32166, claude-sonnet-5-5=106447
budget: 0
---

# Task 20261218-1505-reviewed

## Task

> Change what the `nothing new` friction item means: an attempt that changed no content.
>
> In `src/Salon.Core/Friction.cs`, method `NothingNew` (about line 317): list the item only for a second or later attempt of an authoring step that succeeded (`StepFinished.Succeeded`) and has no commit (`StepFinished.Commit` is null). A later attempt with a commit is never listed, even if it changed only files that earlier attempts had changed (a fix after review is such an attempt). The rule no longer compares file lists, so the tracking of seen and unknown files in that method is no longer needed; remove what is dead. Keep the item's tokens (those of that attempt).
>
> Tests: in `tests/Salon.Core.Tests/FrictionTests.cs`, change the tests that expect the old rule (`A_later_attempt_that_changes_no_new_file_has_nothing_new`, `Nothing_is_guessed_of_files_an_old_log_does_not_name`, and any other) so that they cover: a later attempt that succeeded with no commit is listed with its tokens; one with a commit over the same files is not; a failed attempt with no commit is not; a first attempt is not. `tests/Salon.Engine.Tests/FrictionSummaryTests.cs` also has a `nothing new` line; check that it still passes.
>
> Docs: update both places in `docs/salon/design.md` that describe the rule: the `nothing new` row of the table under "Friction in the summary" (about line 1750), and the later "Friction" section that says "attempts that changed nothing new" (about line 2750; the phrase wraps across lines).
>
> The step's line, as the user approved it: **`nothing new` only on no change.** In `src/Salon.Core/Friction.cs`, `nothing new` is listed only for a second or later attempt of an authoring step that succeeded and has no commit. A later attempt that changes files its earlier attempts changed is no longer listed. SAL-PL-48a changes the tests in `tests/Salon.Core.Tests/FrictionTests.cs` that expect the old rule. SAL-PL-48a updates both places in `docs/salon/design.md` that describe the rule: the `nothing new` row under "Friction in the summary", and the later "Friction" section that says "attempts that changed nothing new".
>
> This is step SAL-PL-48a of the plan in docs/salon/plans/SAL-PL-48-quieter-friction.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: `nothing new` is now listed only for a second or later attempt of an authoring step that succeeded and has no commit, with that attempt's tokens. I ticked SAL-PL-48a.  - **Code:** `NothingNew` in `src/Salon.Core/Friction.cs` no longer compares file lists, so the tracking of seen and unknown files is gone. The item's text is now always "changed no file". - **Tests:** in `FrictionTests.cs`, I replaced the two tests of the old rule:   - One checks that a later successful attempt with no commit is listed with its tokens, and that one committing the same files is not.   - The other checks that a first attempt, a failed attempt and a check step with no commit are not listed. - **Docs:** I updated the `nothing new` row and the later "Friction" paragraph in `docs/salon/design.md`.  The selected friction and summary test classes passed (55 tests), including the `nothing new` line in `FrictionSummaryTests`. I did not run the whole first tier, which salon's check step runs next. I ran no process-tier tests, since nothing that starts git, salon or a server changed. | 106447 | 6785b6e1 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | passed: - note: Rule, tests and both design.md places match the step   `NothingNew` in `src/Salon.Core/Friction.cs` now lists only attempts of an Author step where `Succeeded` is true, `Commit` is null and `Attempt` is greater than 1. Each item carries that attempt's tokens. The tracking of seen and unknown files is gone, and so is the second wording of the text. In `FrictionTests`, the positive test has attempt 3 commit the same file as attempt 1, and `Assert.Single` shows that attempt 3 is not listed. That covers the fix-after-review case. The negative test covers a first attempt, a failed attempt with no commit, and a check step. The `nothing new` row in design.md and the "Friction" paragraph now both say the new rule. Ticking SAL-PL-48a is right: all the step asked for is built. - note: Old task summaries keep the old wording   Summaries under `docs/salon/tasks/` still contain "changed no file that its earlier attempts had not". They are records of past runs, and agents may not write there. They need no change. The plan's "What is there already" section (line 15) also still describes the old behaviour, which is correct for that section. | 64332 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `AFF56FF80E521B3A`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 8,512 tests passed

## Tool calls

- implement attempt 1: `read_file` 12, `search_files` 16, `test` 1, `plan_step` 1, 1 refused
- review attempt 1: `read_file` 2, `search_files` 4

## Friction

- refused: implement attempt 1: `read_file` refused once: "This file has 11 part(s)."
- review finding: review attempt 1: passed with findings: "- note: Rule, tests and both design.md places match the step   `NothingNew` in `src/Salon.Core/Friction.cs` now lists only attempts of an Author step where `Succeeded` is true, `Commit` is null and `Attempt` is greater than 1. Each item carries that attempt's tokens. The tracking of seen and unknown files is gone, and so is the second wording of the text. In `FrictionTests`, the positive test has attempt 3 commit the same file as attempt 1, and `Assert.Single` shows that attempt 3 is not listed. That covers the fix-after-review case. The negative test covers a first attempt, a failed attempt with no commit, and a check step. The `nothing new` row in design.md and the "Friction" paragraph now both say the new rule. Ticking SAL-PL-48a is right: all the step asked for is built. - note: Old task summaries keep the old wording   Summaries under `docs/salon/tasks/` still contain "changed no file that its earlier attempts had not". They are records of past runs, and agents may not write there. They need no change. The plan's "What is there already" section (line 15) also still describes the old behaviour, which is correct for that section."

## Files reported changed

- `docs/salon/design.md`
- `src/Salon.Core/Friction.cs`
- `tests/Salon.Core.Tests/FrictionTests.cs`
