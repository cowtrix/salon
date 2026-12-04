---
task: 20261205-0203-reviewed
address: SAL-TK-203
workflow: reviewed
steps: SAL-PL-18a
stopped: reviewed
started: 2026-12-04T15:03:49Z
ended: 2026-12-04T15:14:04Z
branch: sal/tk-203
base: a5e9974112ee6f2ecdd397aa27fcb2b1d5665d58
tokens: 140698
by-model: claude-opus-5-5=28800, claude-sonnet-5-5=83098
budget: 0
---

# Task 20261205-0203-reviewed

## Task

> Build your step as its line says; the line is the requirement, this is where to look. Read in the plan's branch, nothing run.
>
> - `src/Salon.Core/Plans.cs`: where a step is read, `TitleBroken` (declared near line 51, set near line 405) is true where no single line of the document holds the whole bold run. `Plans.Check` (near line 695) then refuses `BadTitle`, "is not on one line", also when the title text holds a line break.
> - `src/Salon.Core/StepTitles.cs`: `Form` says "on one line". `Run`, `RunOf`, `Written`, `Of` and `Beneath` read the run; see that a wrapped title comes out joined, as one line, wherever it is shown or measured, and that the 40-character limit (`StepTitles.Longest`) counts the joined title.
> - Ticking (`Plans.Tick`) and splitting must keep a document with a wrapped title right; so must a part's wrapped title.
> - `tests/Salon.Core.Tests/StepTitlesTests.cs` (near line 61) expects the one-line refusal and must change with it.
> - `docs/salon/design.md`: find what it says of a step's line and title, including the numbered point that says a step "is one line", and make it hold with a wrapped title. Keep it to what this step changes. `src/Salon.Core/Texts/plan.md` also speaks of titles; check that it stays true.
>
> Done when the tests in `Salon.Core.Tests` show a wrapped title accepted, ticked and split, and a wrapped title over the limit refused, and the existing tests pass.
>
> The step's line, as the user approved it: **A title may wrap.** `Plans.Read` and `Plans.Check` in `src/Salon.Core/Plans.cs` accept a title whose bold run continues on a following line of the same step. The 40-character limit applies to the joined title. `StepTitles.Form` and `design.md` no longer ask for one line. Tests in `Salon.Core.Tests` show a wrapped title accepted, ticked and split, and a wrapped title over the limit refused.
>
> This is step SAL-PL-18a of the plan in docs/salon/plans/SAL-PL-18-loose-faults.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: A step's or part's title may now wrap onto following lines. The build passes, and all 2305 tests in `Salon.Core.Tests` pass. I ticked step a of SAL-PL-18. I didn't run the other test projects here.  **What changed** - **Reading and checking (`src/Salon.Core/Plans.cs`):** `Plans.Read` already joined a step's lines with a space, so I only had to remove the refusal. `PlanStep.TitleBroken` and the "is not on one line" problem are gone, including the case where the title text itself holds a line break. The 40-character limit now applies to the joined title. - **Form (`src/Salon.Core/StepTitles.cs`):** `StepTitles.Form` no longer says "on one line". The code that reads and shows titles works on the joined text, so it needed no change. - **Ticking and splitting:** these needed no code change. - **Tests (`StepTitlesTests.cs`):** the old refusal test is replaced. The new tests cover:   - a wrapped title accepted, with both LF and CRLF line endings;   - a joined title of 40 characters passing and one of 41 refused;   - a wrapped step and a wrapped part ticked;   - a wrapped step and a wrapped part split. - **`docs/salon/design.md`, point 8:** a step may now run over indented lines, and a title may wrap. The old wording also said bold carries nothing salon reads, which isn't true of titles. It now says bold carries none of the step's *structure*, and describes the title as part of the text.  I left `src/Salon.Core/Texts/plan.md` unchanged. It never says a title must be on one line. Its "Steps: one line each" and "A step is a line" still work as advice to planners, and steps could already run over several lines. | 83098 | ae1bbc6d |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | passed: - The change is correct and complete. `Plans.Read` already joins a step's indented lines into one line, with spaces (`src/Salon.Core/Plans.cs:285`). So a wrapped title reaches `Title`, `Written`, `Beneath` and the 40-character check already joined. Removing `TitleBroken` and the 'not on one line' refusal is enough to accept such a title. No other code used `TitleBroken`. - `Plans.Check` still refuses a title over 40 characters, and it measures the joined title (`Plans.cs:678`). `StepTitles.Form` no longer says 'on one line'. - The tests in `tests/Salon.Core.Tests/StepTitlesTests.cs` cover what the step asks for. A wrapped title is accepted, for a step and for a part, with both \n and \r\n line endings. A wrapped title over the limit is refused with the right message and line. Ticking, through `PlanStepTool.Ticking`, works on a step and on a part, keeps the title and adds no lines. Splitting works on a step with a wrapped title (the parts go beneath its last line) and on a part with a wrapped title. I ran StepTitlesTests, PlanReadingTests and PlanStepTool: 107 passed. - The `design.md` change to point 8 is accurate and kept to this step. It now says a step may run on over indented lines, read joined as one, and that a title may wrap, with its 40-character limit counting the joined title. - Ticking step a in the plan's document is right: the whole step is built. - Left alone, and not a fault of this change: `CLAUDE.md:129` still says 'A step is one line'. That file was outside the author's territory. `src/Salon.Core/Texts/plan.md:16` ('"Steps": one line each') and line 20 ('A step is a line') are guidance to plan writers. They ask for no one-line title, and steps could already run on before this change, so they stay true enough. Loosening their wording could be a small follow-up. | 57600 |  |

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 7,069 tests passed

## Tool calls

- implement attempt 1: `build` 1, `test` 1, `plan_step` 1
- review attempt 1: `test` 1

## Files reported changed

- `docs/salon/design.md`
- `src/Salon.Core/Plans.cs`
- `src/Salon.Core/StepTitles.cs`
- `tests/Salon.Core.Tests/StepTitlesTests.cs`
