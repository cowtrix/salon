---
task: 20261204-0011-reviewed
address: SAL-TK-133
workflow: reviewed
steps: SAL-PL-9c
stopped: reviewed
started: 2026-12-03T13:11:45Z
ended: 2026-12-03T13:16:12Z
branch: sal/tk-133
base: a914f16d97579a459f2b84cc6d0829d2949c11ea
tokens: 39484
budget: 0
---

# Task 20261204-0011-reviewed

## Task

> Wanted: the planner titles each step of the plans it writes. The plan is docs/salon/plans/SAL-PL-9-page-observations.md; step b, now merged, made salon read titles (src/Salon.Core/StepTitles.cs: a bold run first in the step's text, ending in a full stop, at most 40 characters, on one line; the plan check refuses one too long or over a line).
>
> What to change, in src/Salon.Core/Texts/plan.md, section "## Steps":
> 1. Where it says how a step is written, add these words, which the person approved and which are to be used exactly: "Begin each step with a title of a few words in bold, ending in a full stop, at most 40 characters: `**Retry after a merge.**`. The rest of the step says what is built and how it is shown to hold."
> 2. The example steps in the file have titles. The one example now is the form line `- [ ] [[a]] {after b, SAL-PL-2c; gate} text`: show a title in it, written after the marks and before the rest of the text. Make sure the sentence around it still reads truly (letter, marks, then text that begins with the title). Check for any other example step in the file as it stands.
>
> Change nothing else in how plans are read or shown.
>
> Done when: tests/Salon.Core.Tests/TextsTests.cs has a test that holds the approved words in the plan template, and that its example step has a title that salon would read (`StepTitles.Written` gives it and it is within `StepTitles.Longest`) if that can be tested without brittleness. Check that other tests that compare the plan template's text still pass. Build and tests pass. Write only within src/** and tests/**, apart from ticking your step with the tool given for that.
>
> The step's line, as the user approved it: **The planner writes titles.** `plan.md` tells the planner to title each step, in the words above, and its example steps have titles. `TextsTests` holds the words.
>
> This is step SAL-PL-9c of the plan in docs/salon/plans/SAL-PL-9-page-observations.md.

## Steps

| Step | Attempt | Model | Result | Tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: `plan.md` now tells the planner to title each step, and I ticked step `SAL-PL-9c`. The build passed, and so did the selected tests (129 in `Salon.Core.Tests`, 44 in `Salon.Engine.Tests`). I did not run the whole first tier; salon's check does that.  - **Template (`src/Salon.Core/Texts/plan.md`, "## Steps"):** the example step line is now `- [ ] [[a]] {after b, SAL-PL-2c; gate} **Retry after a merge.** text`. The sentence after it ends "then its text, which begins with its title.", followed by your approved words exactly. I found no other example step in the files under `Texts`. - **Tests (`tests/Salon.Core.Tests/TextsTests.cs`):** one test holds the approved words. Another takes the example line from the template and checks that `StepTitles.Written` reads its title and that it is within `StepTitles.Longest`. - **Existing test (`tests/Salon.Core.Tests/PlanWorkflowTests.cs`):** I updated its expected example line to match.  The approved words give the limit as a literal "40". It matches `StepTitles.Longest` today, but no test ties the number in the text to that constant. Nothing about how plans are read or shown has changed, and I added no package or project references. | 27336 | a5440980 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | passed: - None blocking. `src/Salon.Core/Texts/plan.md:17` now contains the approved words exactly. The form line shows the title `**Retry after a merge.**` after the marks and before the rest of the text. The sentence around it now ends 'then its text, which begins with its title', so it still reads truly. - This form line is the only example step in plan.md. `{after b; small}` is an example of the braces only, not of a step. - `TextsTests` has two new tests. One holds the approved words with an ordinal Contains. The other takes the example step out with a regex and checks that `StepTitles.Written` gives a title within `StepTitles.Longest`; if the regex stopped matching, the NotNull check would fail, so the test cannot pass silently. - `PlanWorkflowTests` was updated to the new form line. It is the other test that compares the plan template's text. - In the plan's document, step c is ticked with `by SAL-TK-133`. Nothing else in it changed, and the step is built whole. - I ran TextsTests and PlanWorkflowTests: all passed (50 in Salon.Core.Tests, 5 in Salon.Engine.Tests). The salon checks had already passed: the build, and 6,426 tests. | 12148 |  |

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 6,426 tests passed

## Tool calls

- implement attempt 1: `build` 1, `test` 1, `plan_step` 1
- review attempt 1: `test` 1

## Files reported changed

- `src/Salon.Core/Texts/plan.md`
- `tests/Salon.Core.Tests/PlanWorkflowTests.cs`
- `tests/Salon.Core.Tests/TextsTests.cs`
