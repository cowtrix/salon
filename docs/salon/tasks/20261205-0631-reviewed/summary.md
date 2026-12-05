---
task: 20261205-0631-reviewed
address: SAL-TK-216
workflow: reviewed
steps: SAL-PL-18r
stopped: reviewed
started: 2026-12-04T19:31:22Z
ended: 2026-12-04T19:38:48Z
branch: sal/tk-216
base: 7d98c148949309221faafdc48326e5e69ddd4276
tokens: 96166
by-model: claude-opus-5-5=19851, claude-sonnet-5-5=56464
budget: 0
---

# Task 20261205-0631-reviewed

## Task

> Build your step as its line says. The line is the requirement; this is where to look. Read in the plan's branch, nothing run; line numbers are approximate.
>
> ## What was chosen
> The plan's document, under "Decided", the address in a heading point (read only): "(1) The page drops a plan's own address from the start of its heading, and `plan.md` tells the planner to leave the address out." The person chose it because "the page is right for every document, approved and hand-written ones included, and no planner is sent back for a fault that salon can mend itself". So nothing is refused: the line's sentences about `Plans.cs` and `PlanRun.cs` belong to a choice not made.
>
> ## Where
> - `src/Salon.Core/PlanView.cs`: `TitleOf` (~336-354) returns the first `#` heading as written; `Of` takes the title (~247), and `OfUnapproved` (~273) passes it on.
> - `src/Salon.Host/FolderTaskFeed.cs` ~405 and ~504 call `PlanView.Of`/`OfUnapproved` with `TitleOf(text)`.
> - `src/Salon.Core/WorldView.cs` ~244 labels a plan `{address} {title}`, which is where the address shows twice. Check what else on the page puts the address beside `PlanView.Title`.
> - `src/Salon.Engine/PlanSummaries.cs` ~104 also uses `TitleOf`, for a summary commit's message. The decision speaks of the page: do not widen to it, but say in your last message whether the address shows twice there.
> - `src/Salon.Core/Texts/plan.md`, "What a plan is here" (~7, "A title, then a few lines..."): tell the planner to leave the plan's address out of the title. `tests/Salon.Core.Tests/TextsTests.cs` holds some of that text.
> - `docs/salon/design.md`: say what a plan's heading holds and what the page does with an address in it. A search for "heading" found no such passage, so find the place where plans' documents are described.
> - `review-plan.md` changes only if the choice changes what a review holds a heading to; it adds no refusal.
>
> ## Cases
> - Only the plan's own address, at the start of the heading, with a colon or a dash after it (consider the hyphen and the longer dashes people type, with or without spaces). Another plan's address stays, and `SAL-PL-1` must not eat the start of `SAL-PL-12`.
> - An address elsewhere in the heading, or with neither colon nor dash after it, is outside what the line says: leave it, and say in your last message what a heading that is only the address, or has nothing after the dash, comes out as.
> - Approved plans read from their branches and unapproved ones in the checkout both come out the same.
> - Tests in `Salon.Core.Tests` cover a heading with the plan's address, with another plan's and with none (`PlanViewTests.cs` ~410 tests `TitleOf`).
>
> DONE: the line holds and the existing tests pass. Change nothing outside `src/**`, `tests/**` and `docs/salon/design.md`.
>
> The step's line, as the user approved it: **Show a plan's address once.** A heading that carries its plan's own address is dealt with as the person chose for the heading point under "Decided". A choice to drop the address changes `PlanView.cs` in `src/Salon.Core`, and its callers in `FolderTaskFeed.cs` as needed: the plan's own address, with a colon or dash after it, is left out of the title, and another plan's address stays. A choice to refuse changes `Plans.cs` and `PlanRun.cs`, and refuses no plan that is already approved. `plan.md`, `review-plan.md` and `design.md` say what a plan's heading holds, where the choice changes that. Tests in `Salon.Core.Tests` cover a heading with the plan's address, with another plan's and with none.
>
> This is step SAL-PL-18r of the plan in docs/salon/plans/SAL-PL-18-loose-faults.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: The page now shows a plan's address once. When a heading starts with the plan's own address followed by a colon or a dash, the title leaves both out. I ran `PlanViewTests`, `TextsTests`, `WorldViewTests` and `ArchitectureTests` by name and every selected test passed. I didn't run the whole suite or look at the page.  ## Changes - **Title:** `PlanView.Of` in `src/Salon.Core/PlanView.cs` drops the address, so approved and unapproved plans come out the same. `FolderTaskFeed.cs` needed no change. - **What counts as a dash:** the hyphen, en dash, em dash and other Unicode dash punctuation, including a double hyphen, with or without spaces. The mathematical minus sign (U+2212) doesn't count. - **Planner and design:** `plan.md` now says to leave the address out of the title, and `docs/salon/design.md` has a new point 14 in section 2. `review-plan.md`, `Plans.cs` and `PlanRun.cs` are unchanged, because nothing is refused. - **Tests:** the new cases in `PlanViewTests.cs` cover the plan's own address, another plan's (including `TST-PL-12` against `TST-PL-1`) and none. - **Plan:** step `r` is ticked.  ## Headings at the edges \| Heading for `SAL-PL-1` \| Title \| Page label \| \|---\|---\|---\| \| `SAL-PL-1 —` (nothing after the dash) \| empty \| `SAL-PL-1` \| \| `SAL-PL-1` (only the address) \| `SAL-PL-1` \| `SAL-PL-1 SAL-PL-1` \| \| `SAL-PL-1 Loose faults` (no colon or dash) \| unchanged \| address shows twice \|  The last two are outside what the step's line covers, so I left them.  ## Elsewhere - **Summary commits still show it twice.** `PlanSummaries.Message` uses the heading as written, so a heading with the address gives something like `[SAL-PL-18 summary] SAL-PL-18: …`. I didn't widen the change, because the decision speaks of the page. - **The address chip is unchanged.** On the page, `WorldView.cs` is the only place that uses `PlanView.Title`. A selected plan's column still shows the address in its label and again in the copyable chip under the heading. That happens whatever the document's heading says. | 56464 | a82c0cec |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | passed: - No faults found. `PlanView.Of` (`src/Salon.Core/PlanView.cs:249`) now passes the title through `WithoutAddress`. `OfUnapproved` and both callers in `FolderTaskFeed.cs` (~405, ~504) go through `Of`, so approved plans read from their branches and unapproved ones in the checkout come out the same. `FolderTaskFeed.cs` needed no change. - `WithoutAddress` (`PlanView.cs:362-372`) removes the plan's own address only when it opens the heading and is followed by a colon or a run of dashes (Unicode Pd: hyphen, en dash, em dash, with or without spaces). The leftover `2 - …` from `SAL-PL-12` does not start with a colon or a dash, so `SAL-PL-1` cannot strip the start of `SAL-PL-12`. Another plan's address, an address later in the heading, and an address with neither a colon nor a dash after it all stay. - Edge cases: a heading that is only the address, `TST-PL-1`, is kept as written, so `WorldView.cs:244` labels it `TST-PL-1 TST-PL-1`. That is outside what the step's line asks for. A heading with nothing after the dash, `TST-PL-1 —`, becomes an empty title, so `WorldView` shows the address alone. Both cases are tested. - Tests in `tests/Salon.Core.Tests/PlanViewTests.cs` cover a heading with the plan's own address (through both `Of` and `OfUnapproved`), with another plan's address (`TST-PL-2`, `TST-PL-12`) and with none. `PlanViewTests` and `TextsTests` pass: 70 tests. - The text changes are made. `plan.md` tells the planner to leave the address out of the title. `design.md` adds point 14 to the plans' design list, which says what a plan's heading holds and what the page does with an address in it. `review-plan.md` is left alone, which is right, because nothing is refused. - Not widened, as the brief asked: `PlanSummaries.cs:104` still uses the raw `TitleOf`. A summary commit's message is the heading as written, then the address on the next line. So a heading that carries its address shows the address twice in that commit message, though not on the same line. - Ticking the plan's step r is right: the step is built whole for the choice the person made. | 39702 |  |

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 7,193 tests passed

## Tool calls

- implement attempt 1: `test` 1, `plan_step` 1
- review attempt 1: `test` 1

## Files reported changed

- `docs/salon/design.md`
- `src/Salon.Core/PlanView.cs`
- `src/Salon.Core/Texts/plan.md`
- `tests/Salon.Core.Tests/PlanViewTests.cs`
