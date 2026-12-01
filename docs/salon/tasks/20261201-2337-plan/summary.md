---
task: 20261201-2337-plan
address: SAL-TK-102
workflow: plan
stopped: gate
started: 2026-12-01T12:37:54Z
ended: 2026-12-01T12:45:14Z
branch: sal/tk-102
base: 9b161b9c89d9fcf0ca282883f2c002cc4ae8d95f
tokens: 367433
budget: 0
---

# Task 20261201-2337-plan

## Task

> Write a salon plan, in the same document format as SAL-PL-2 under docs/salon/plans/, that gathers the open work on what salon tells its agents, so that salon can run it as one plan. Write a plan only; change no code.
>
> Sources, each to be checked against the code before it is taken in, since ticks in the old plans are not always current:
> 1. docs/salon/plans/standing_texts_plan.md, steps 3 to 7: the Desk's, owner's and mends' texts become templates under src/Salon.Core/Texts/ giving the same text character for character; a step standing text step.md goes first in every step's prompt; contextFiles defaults to none, with a first-tier test that both ClaudeCommand commands pass --restricted; CLAUDE.md and design.md say where the texts are; a human step runs the process tier and installs. Steps 1 and 2 are done.
> 2. docs/salon/plans/desk_and_dogfooding_plan.md, R1 (a review step is given the result of each step it verifies, in reviewed, docs and assembled workflows), R2 (an author run again is given its own last result and told its account must stand whole) and R11 (the step's prompt says what it may write, how long the step and one call may take, and that analyzer warnings are errors; the Desk's text tells it not to repeat these in a brief). Read the "Found by the review" points 1, 2 and 10 there for why.
>
> Code to read: src/Salon.Core/PromptBuilder.cs, Texts.cs and Texts/, Desk.cs, Owner.cs, SalonConfig.cs; src/Salon.Engine/PlanScheduler.cs and Templates/*.json; ClaudeCommand.cs.
>
> Left out: R3, R4 and R10 (each waits on a decision of the user's), R5 to R9 and R12, turning Desk.Shapes, Conditions, Assembling or the step roles into templates, and any change to what is said beyond these steps.
>
> The plan is to settle: the steps and their order, which may run side by side without writing the same files (and, where two share a type, which defines it); the territory, and who does the documentation edits that the plan's territory may not reach (CLAUDE.md is likely outside what any step may write, so say whether it is a human step); how step 3's same-text comparison is tested and later removed; what step.md says, shown to the user before approval; what the old step 7 becomes now that the arrows tasks are merged; and a token budget, reckoning about 400k per task step plus the owner's turns. In each old plan, add a line at each step taken in saying that the new plan has it.

## Steps

| Step | Attempt | Model | Result | Tokens | Commit |
|---|---|---|---|---|---|
| plan | 1 | claude-sonnet-5-5 | passed: The plan is written: `docs/salon/plans/SAL-PL-3-what-salon-tells-its-agents.md`. I changed no code, added pointer lines at each step taken in to the two old plans, and left the owner's note. I had no way to run `salon plan check` here, so the format is checked only against my reading of `Plans.cs`.  \| Step \| What it does \| Comes after \| \|---\|---\|---\| \| a \| R1: reviewers get the author's account \| none \| \| b \| Standing step 3: Desk, owner and mend texts become templates \| none \| \| d \| Standing step 5: `contextFiles` defaults to none, plus the `--restricted` test \| none \| \| c \| Standing step 4: `step.md` goes first in every step's prompt \| d \| \| e \| R2: an author run again gets its last result \| c \| \| f \| R11: the prompt states the step's rules, and the comparison tests are deleted \| b, e \| \| g \| Gate \| a, f, and so everything above \| \| h (yours) \| `CLAUDE.md`, `design.md`, and ticks in the old plans \| g \| \| j (yours) \| Run the process tier, install, then set `warningsAreErrors` \| g \|  - **Side by side:** a, b and d write different files. c, e and f all change `PromptBuilder.cs`, so they run in order. - **Same-text test:** b compares the new text with copies of the old methods, and f deletes those tests, so they never reach the main branch. - **Budget:** 2,800,000 tokens, which is six task steps at about 400,000 plus 400,000 for the owner. Two recent single tasks used 544,000 and 635,000, so it may run short.  Please check these before approving (I asked you nothing along the way): 1. **`step.md` wording:** it is quoted in full in the plan, and approving the plan approves it. 2. **Warnings as errors:** nothing in `salon.json` says this today, so f adds a `warningsAreErrors` setting, off by default, which you turn on in step j. 3. **Reviewer's account:** only the `reviewed`, `docs` and assembled workflows change. The `plan` workflow's reviewer and your own workflow files stay as they are. 4. **What a step may write:** f also tells the step about protected paths, the plan's territory and the plan's own document, since salon enforces those too. 5. **Losing `CLAUDE.md`:** after step j, steps on this repository no longer see its invariants or test tiers, and `step.md` doesn't carry them. Naming the file in `contextFiles` would keep them. 6. **Owner briefs:** only the Desk is told not to repeat these rules; the owner, who also writes briefs, is not. | 294950 | a0cd0dc5 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | passed: pass | 72483 |  |

## Checks

- check attempt 1: `plans` exited 0

## Tool calls

- plan attempt 1: `plan_note` 1

## Session compressions

- plan attempt 1: 1

## Files reported changed

- `docs/salon/plans/SAL-PL-3-what-salon-tells-its-agents.md`
- `docs/salon/plans/desk_and_dogfooding_plan.md`
- `docs/salon/plans/standing_texts_plan.md`
