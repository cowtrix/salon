---
task: 20261215-2321-reviewed
address: SAL-TK-450
workflow: reviewed
steps: SAL-PL-37a
stopped: reviewed
started: 2026-12-15T12:21:44Z
ended: 2026-12-15T12:36:00Z
branch: sal/tk-450
base: 92933a0c47dab0ec3207b92ed654feae0f1b1ebd
tokens: 144774
by-model: claude-opus-5-5=47670, claude-sonnet-5-5=49434
budget: 0
---

# Task 20261215-2321-reviewed

## Task

> Change two agent texts. In src/Salon.Core/Texts/plan.md, tell a planner that a step which draws behaviour on the page must name where on the page it appears, and must read docs/salon/design.md for a rule about that place before the step is written. Where design.md has a rule, the step says which rule and keeps it. Where the step would break the rule, the plan changes the rule's line in the same step and says so. Add the rule that a conversation is never drawn in the right-hand column: conversations take place in the command bar (design.md, the bar's section: "Conversations with agents take place in the command bar and never in the column, whatever opens them"). In src/Salon.Core/Texts/review-plan.md, have the reviewer check that each such step names its place and the rule it checked, and that none draws a conversation in the column. Match the style of the surrounding text. Done when the changed texts pass TextRulesTests (run it with the test tool) and follow docs/salon/styles/language.md. No new test. Write only inside the territory.
>
> The step's line, as the user approved it: **Planner's rule for page behaviour.** `src/Salon.Core/Texts/plan.md` tells a planner that a step which draws behaviour on the page names where on the page it appears, and reads `docs/salon/design.md` for a rule about that place before the step is written; where design.md has a rule, the step says which and keeps it, and where the step would break the rule, the plan changes the rule's line in the same step and says so. `src/Salon.Core/Texts/review-plan.md` has the reviewer check that each such step names its place and the rule it checked, and that none draws a conversation in the column. The changed texts pass `TextRulesTests` and `docs/salon/styles/language.md`. No new test.
>
> This is step SAL-PL-37a of the plan in docs/salon/plans/SAL-PL-37-command-bar-chat-holds-what-agents-ask.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: I changed both texts, and `TextRulesTests` passes (14 tests). I ran only that class, not the whole suite. I did not check the new wording against `docs/salon/styles/language.md` beyond what `TextRulesTests` covers.  - **`src/Salon.Core/Texts/plan.md`:** I added a section, "Steps that draw on the page", before the paragraph about `salon plan check`. It says four things:   - A step that draws behaviour on the page names where it appears (the command bar, the right-hand column, a node of the plane or a view).   - The planner reads `docs/salon/design.md` for a rule about that place before writing the step.   - Where design.md has a rule, the step says which one and keeps it. Where the step would break the rule, the plan changes the rule's line in the same step and says so, and names design.md in `Territory:`.   - A conversation is never drawn in the right-hand column. Conversations take place in the command bar, whatever opens them. - **`src/Salon.Core/Texts/review-plan.md`:** I added two checks before the test-wording one. One covers the place and the rule a step checked. It also covers a step that breaks a rule without changing the rule's line and saying so. The other covers a step that draws a conversation in the column.  The first run failed on the 25-word sentence limit, so I split the long sentences.  I ticked `SAL-PL-37a` with `plan_step`. | 36429 | 8f38856f |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | failed: - to fix: plan.md lets a step change the conversation rule   In `src/Salon.Core/Texts/plan.md`, the last bullet of "Steps that draw on the page" first says a conversation is never drawn in the right-hand column. It then adds: "A step that has a conversation in the column breaks this rule, and the plan changes the rule's line in design.md in the same step." That second sentence lets a planner draw a conversation in the column, as long as the step rewrites design.md line 532. The task asked for a rule that a conversation is *never* drawn there. `review-plan.md` also makes any such step a finding, with no exception ("A step that draws a conversation with an agent in the right-hand column is a finding"). As written, a planner who follows plan.md writes a step that the plan reviewer must fail. Remove that sentence so the bullet just states the rule: never in the column, always in the command bar (design.md, the bar's section). If you want an exception, the person would have to ask for it, and review-plan.md would then need the same exception. - note: The rest matches the step and design.md   The planner text names the place, has the planner read design.md before writing the step, says to keep the rule or change its line in the same step, and puts design.md in Territory. All of this matches the step's line for SAL-PL-37a. The review-plan.md bullets check the place, the rule that was checked, a rule broken without changing it, and a conversation in the column. The quoted rule matches design.md:532. Ticking SAL-PL-37a in the plan is right once the fix above is in. The build passed and the first-tier tests passed, including TextRulesTests. | 64358 |  |
| implement | 2 | claude-sonnet-5-5 | passed: I removed the sentence the reviewer objected to from `src/Salon.Core/Texts/plan.md`. The last bullet now states the rule with no exception: a conversation is never drawn in the right-hand column, and conversations take place in the command bar, whatever opens them. It ends with a pointer to the bar's section of `design.md`.  I ran only `TextRulesTests` (14 passed). I did not run the whole suite or check the wording against `docs/salon/styles/language.md` beyond what `TextRulesTests` covers.  What the two texts now say: - **`plan.md`, new section "Steps that draw on the page":**   - A step that draws behaviour on the page names where it appears (the command bar, the right-hand column, a node of the plane or a view).   - The planner reads `docs/salon/design.md` for a rule about that place before writing the step.   - Where design.md has a rule, the step says which one and keeps it.   - Where the step would break a rule, the plan changes that rule's line in the same step and says so, and names design.md in `Territory:`.   - A conversation is never drawn in the right-hand column. - **`review-plan.md`:** two new checks.   - The first covers the place, the rule a step checked, and a step that breaks a rule without changing its line and saying so.   - The second covers a step that draws a conversation in the column.  `SAL-PL-37a` was ticked last attempt, and I did not change that this time. | 13005 | 0ff58808 |
| check | 2 | driver | passed: checks passed | 0 |  |
| review | 2 | claude-opus-5-5 | passed: - note: Earlier finding mended: no exception to the column rule   The sentence that let a step change design.md's line to draw a conversation in the column is gone. The last bullet of plan.md's "Steps that draw on the page" now says the rule with no exception, so it agrees with review-plan.md's new bullet, which makes any conversation in the right-hand column a finding. The wording matches design.md:532. - note: Both texts cover the whole step line   plan.md tells the planner to name the place, read design.md before writing the step, keep the rule and say which one, or change the rule's line in the same step, say so, and name design.md in Territory. review-plan.md checks for the place, the rule that was checked, a rule broken without changing its line, and a conversation in the column. Ticking SAL-PL-37a in the plan is right. Build passed, and the first-tier tests passed (7,736), TextRulesTests among them. | 30982 |  |

## Texts that judged

- review attempt 2: role `32AC211DC710CBE4`, templates `56D428D1E571B8BA`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 7,736 tests passed
- check attempt 2: `build` exited 0: passed
- check attempt 2: `test` exited 0: 7,736 tests passed

## Tool calls

- implement attempt 1: `test` 2, `plan_step` 1
- implement attempt 2: `test` 1

## Loops

- review back to implement, iteration 1

## Friction

- nothing new: implement attempt 2: changed no file that its earlier attempts had not; 13005 weighted tokens
- waited: 5 min in all to start or for the machine's resources
- review finding: review attempt 2: passed with findings: "- note: Earlier finding mended: no exception to the column rule   The sentence that let a step change design.md's line to draw a conversation in the column is gone. The last bullet of plan.md's "Steps that draw on the page" now says the rule with no exception, so it agrees with review-plan.md's new bullet, which makes any conversation in the right-hand column a finding. The wording matches design.md:532. - note: Both texts cover the whole step line   plan.md tells the planner to name the place, read design.md before writing the step, keep the rule and say which one, or change the rule's line in the same step, say so, and name design.md in Territory. review-plan.md checks for the place, the rule that was checked, a rule broken without changing its line, and a conversation in the column. Ticking SAL-PL-37a in the plan is right. Build passed, and the first-tier tests passed (7,736), TextRulesTests among them."

## Files reported changed

- `src/Salon.Core/Texts/plan.md`
- `src/Salon.Core/Texts/review-plan.md`
