---
plan: SAL-PL-28
outcome: finished
approved: 2026-12-11T13:45:52Z
ended: 2026-12-12T04:41:03Z
branch: sal/pl-28
into: main
base: 54b0fb6c15a089f40a996c98513b4da45a225d59
tokens: 1138160
budget: 3149278
---

# Plan SAL-PL-28

Finished: its last gate, e, landed in main.

## Steps

- **a** **A reviewer gets the author's account.** In `src/Salon.Core/PromptBuilder.cs`, every Verify step is given the result of each step it verifies that has one, beside the results of its `inputs`, and no result twice. Tests in `tests/Salon.Core.Tests/PromptTests.cs` find the author's last result in the reviewer's prompt for the `reviewed`, `docs` and `plan` workflows and for an assembled workflow whose Verify step names no `inputs`. `docs/salon/manual/workflows.md` and "A step's prompt" in `docs/salon/design.md` say what a reviewer is given.
  Size: small. SAL-TK-334 (145,114 weighted tokens): merged.
- **b** **An author is given its last account.** `TaskState` in `src/Salon.Core/TaskState.cs` keeps, for each step, every finished attempt in order, with the attempt's result, whether the attempt passed, whether and why the attempt gave no answer, and the commit the attempt began at. On attempt 2 or later, `src/Salon.Core/PromptBuilder.cs` gives an author the result of its last attempt that gave an account, under "Your account last time", with the words quoted under The author's choices, written in a template of `src/Salon.Core/Texts/`. Where the author sent itself back, the prompt holds the result once only, and still holds the words. Tests build the prompt from a `TaskState` for a send-back by a reviewer, a send-back by the author itself and a last attempt stopped at its time. `docs/salon/manual/workflows.md` and `docs/salon/design.md` say what an author run again is given.
  Size: unmarked. SAL-TK-336 (169,463 weighted tokens): merged.
- **c** **A reviewer is shown the earlier reviews.** On a Verify step's second or later review, `src/Salon.Core/PromptBuilder.cs` shows every earlier review the same step gave in the task, oldest first, each marked as passed or failed, from the attempts that `TaskState` keeps. Words in a template of `src/Salon.Core/Texts/` tell the reviewer to judge the work as the work is now, to treat an earlier finding as something to check and not as a verdict, and not to hold to a finding where the work has moved on. An attempt that gave no review is not shown. Tests build the prompt of a reviewer's second and third rounds from a `TaskState`. `docs/salon/manual/workflows.md` and `docs/salon/design.md` say what a reviewer is shown.
  Size: unmarked. SAL-TK-338 (124,312 weighted tokens): merged.
- **d** **A reviewer is given what changed since.** On a Verify step's second or later review, `src/Salon.Engine/Driver.cs` writes beside `change.diff` a second file with the change from the commit the last review began at to the commit now reviewed, cut at the same limit as `change.diff`. `src/Salon.Core/PromptBuilder.cs` names the second file, and says so where nothing changed, or where the file also holds what was merged in from the branch the task started from. Words in a template of `src/Salon.Core/Texts/` tell the reviewer to check first whether each finding of the last review is mended, to report each one that is not mended among its findings, and to read the whole change once before the reviewer passes the work. The rule holds for every Verify step. Tests find the second file's name and the words in the prompt, and check with the simulated source control that the file holds only the change since the last review. `docs/salon/manual/workflows.md` and `docs/salon/design.md` say what a later review is given.
  Size: unmarked. SAL-TK-340 (197,090 weighted tokens): merged.
- **e** **Land what a review loop is told.** The plan's branch builds and passes its tests. The person reads the new templates of `src/Salon.Core/Texts/` and the section of `docs/salon/manual/workflows.md` on what a review loop is told.
  Landed 2026-12-12T04:41:03Z.

## Mends

- SAL-TK-344: merged.

## Landings

- 2026-12-12T01:04:20Z gate e: approved by cowtrix.
- 2026-12-12T04:40:36Z gate e: approved by cowtrix.
- 2026-12-12T04:41:03Z gate e: landed.

## Carried after taking in

- 2026-12-12T01:27:33Z checks at 3492f64dbead. No check was run there. Carried: 'build' passed at 3492f64dbead (0 paths changed since); 'test' passed at 3492f64dbead (0 paths changed since).

## Escalations

Nothing went above the plan's owner.

## Budget

1,138,160 of 3,149,278 weighted tokens used: 931,123 by its tasks, 207,037 by its owner's turns.
- Approved with 3,149,278 weighted tokens by cowtrix.

## Friction

- main conflicted with the plan's branch in tests/Salon.Core.Tests/PromptTests.cs, tests/Salon.Engine.Tests/PlanConflictTests.cs.

By task, as each task's log shows it:

- SAL-TK-334: refused 1, review finding 1.
- SAL-TK-336: broke off 2, review finding 1, said 1.
- SAL-TK-338: none.
- SAL-TK-340: review finding 1.
- SAL-TK-344: nothing new 2, review finding 1.

Said by agents, in their own words:

- SAL-TK-336 implement attempt 1:
  > `test` with `select` drops the tier filter, so selecting "Salon.Core.Tests" or Engine test classes also ran process tests (e.g. GitSourceControlTests) and was stopped at 10 minutes, twice: about 21 of the step's 30 minutes. Keeping the tier filter with `select`, or saying so in the tool's text, would have spared it.
