---
task: 20261212-0037-plan
address: SAL-TK-332
workflow: plan
stopped: gate
started: 2026-12-11T13:37:16Z
ended: 2026-12-11T13:44:44Z
branch: sal/tk-332
base: 4cf2ca42c83f5ffa107d469ac820bef2f38da4ef
tokens: 322008
by-model: claude-opus-5-5=38959, claude-sonnet-5-5=244090
budget: 0
---

# Task 20261212-0037-plan

## Task

> Write one plan: what the steps of a review loop are told of each other.
>
> The person asked for it on 2026-12-12 ("Yes, please do"), of the proposal to gather the review group of `docs/salon/plans/standing_texts_plan.md` and `docs/salon/plans/open_steps_triage.md` into one plan with an address.
>
> ## What is still missing
>
> Each was read from the code on 2026-12-12.
>
> 1. **A reviewer is not given the author's account.** In `src/Salon.Engine/Templates/reviewed.json` and `docs.json`, the `review` step names `implement` in `verifies` but has no `inputs`. `PromptBuilder.Build` gives a step the result of each of its `inputs` only (about line 312). So the reviewer is told where the author could write (`CouldWrite`), but not what the author says it did. The same holds for the Verify steps of an assembled workflow (`Assembly.Build`). This is step 9 of `standing_texts_plan.md`, R1 of `desk_and_dogfooding_plan.md`, and row R1 of `open_steps_triage.md`.
> 2. **An author run again is not given its own last account.** It is given why it was sent back (`## A note on why this step runs again`, `RetryNotes`). It is not given what it said last time. Its new last message often says only what changed, and the reviewer and the person at the gate then see half the story. Step 10 of `standing_texts_plan.md`: the author is given its last result under "Your account last time". It is told that its last message takes that one's place and must stand whole. Where it sent itself back, this is shown once. R2 of `desk_and_dogfooding_plan.md`.
> 3. **A reviewer sent round the loop again is not shown the earlier reviews.** The person, 2026-12-02: "We should also consider that a reviewer might benefit from being able to see the previous review iterations message back to the Implementer". Step 13 of `standing_texts_plan.md`. Together with 1, the reviewer sees what it asked for and what the author says it did.
> 4. **A second `docs` review is given nothing of the first.** R10 of `desk_and_dogfooding_plan.md`: it should be given what changed since the review before it, and that review's findings. It should be asked first whether each finding is mended.
>
> ## Points to settle with the person
>
> Ask these with `choose`, each with a recommendation:
>
> - Does a reviewer see every earlier review of the work, or the last only?
> - Is it told not to hold to an earlier finding where the work has moved on?
> - After a send-back, does a `docs` review still read the whole once more before it passes, or only what changed and the earlier findings? (R10's open point.)
> - Are 3 and 4 one rule for every Verify step, or does `docs` differ?
>
> ## Shape
>
> - Steps change what a prompt carries: `PromptBuilder`, the templates of `src/Salon.Core/Texts/`, and the built-in workflows in `src/Salon.Engine/Templates/`. Steps that change the same files come one after another, with `after`.
> - Tests build a step's prompt from a `TaskState` and find in it what was asked for: the author's last result in the reviewer's prompt, the first attempt's result in a second attempt's, and the earlier review in a reviewer's second round. They run in the first tier and start no process.
> - A changed template passes `TextRulesTests` and `docs/salon/styles/language.md`.
> - The concept or manual that says what a step is told changes with the code. That is `docs/salon/manual/workflows.md`, and the concepts of a step and a loop where they say it.
> - The plan ends with a gate for the person.
> - When the plan lands, step 9, 10 and 13 of `standing_texts_plan.md` and R1, R2 and R10 of `desk_and_dogfooding_plan.md` are done. Say so in the plan. Do not tick them; the person does.
>
> ## Not this plan
>
> - R3, what a passing review found, kept so it can be listed. SAL-PL-15 took it up.
> - R4, what the gate is for. That is a juncture for the person.
> - Step 14 of `standing_texts_plan.md`, naming steps by address.
>
> ## Budget
>
> Prompts grow by one account each. Say what that adds to a review loop of `reviewed` at its limit of two send-backs, in raw tokens, from the sizes of results in recent tasks' `events.jsonl`.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| plan | 1 | claude-sonnet-5-5 | passed: I wrote the plan, `docs/salon/plans/SAL-PL-28-what-a-review-loop-is-told.md`, with its note for the owner.  **Steps**, each after the one before:  \| Step \| What it does \| \|---\|---\| \| SAL-PL-28a \| A reviewer is given the author's account. \| \| SAL-PL-28b \| An author run again is given its own last account. \| \| SAL-PL-28c \| A reviewer is shown the earlier reviews. \| \| SAL-PL-28d \| A reviewer is given what changed since the last review. \| \| SAL-PL-28e \| Your gate. \|  **For you to settle.** The plan is written on option a of each, which is the one I recommend:  \| Choice \| Option a \| \|---\|---\| \| 74 \| A reviewer sees every earlier review, not only the last. \| \| 75 \| It judges the work as it is now, and does not hold to a finding the work has moved past. \| \| 76 \| A later `docs` review checks the findings and changes first, then reads the whole once before passing. \| \| 77 \| One rule covers every Verify step. \|  **One difference from an earlier plan.** Step 9 of `standing_texts_plan.md` would add the author's step to each review step's `inputs`. SAL-PL-28a instead has the prompt builder go by `verifies`. This also reaches the plan review, repositories' own workflows and tasks already under way, and leaves the existing review eval cases valid.  **What prompts grow by.** A usual `reviewed` task sent back twice gains about 4,500 raw tokens across its six prompts, or about 8,000 where results are long. Showing only the last review would save about 500. The reported input rises by more, since each model call reads the prompt again.  **Not verified** - The sizes come from the task summaries, not `events.jsonl`, which I could not read. Tokens are estimated at four characters each. - I read the code but built and tested nothing, and I have not run the `plans` check on the new file.  **A gap the plan does not cover:** when you send work back at a gate, the reviewer that runs afterwards still isn't told what you asked for. I recorded this in the owner's note; it could be added as a step if you want it. | 217838 | 7f095c49 |
| check | 1 | driver | failed: check failed: plans | 0 |  |
| plan | 2 | claude-sonnet-5-5 | passed: The plan is `docs/salon/plans/SAL-PL-28-what-a-review-loop-is-told.md`, with its note for the plan's owner. I changed no code.  **What it builds**, one step after another: - `SAL-PL-28a`: a reviewer gets the author's account. - `SAL-PL-28b`: an author run again is given its last account. - `SAL-PL-28c`: a reviewer is shown the earlier reviews. - `SAL-PL-28d`: a reviewer is given what changed since the last review. - `SAL-PL-28e`: the gate where the work lands.  **What the check refused:** choices 74 to 77 had no entry in the form `salon plan check` reads. All four have since been answered with option a, so they are now recorded under "Decided" with the words given, and "Open" is empty. I also shortened the title of step `a`, which looked to be one character over the limit.  **Check before approving:** each of the four answers says it was given by Claude in your absence, not by you. The plan records those words as they stand. Each choice is cheap to change, so overrule any you would have decided differently.  **Added prompt size:** in a `reviewed` task sent back twice, a usual task gains about 4,500 raw tokens across its six prompts, and one with long results about 8,000. These are estimates from the results in `docs/salon/tasks/*/summary.md`, at four characters to a token. The task asked for sizes from `events.jsonl`, but I could not read those from my copy.  **Not verified:** nothing was built or run, and I have not re-run the plan check myself.  When the plan lands, it completes steps 9, 10 and 13 of `standing_texts_plan.md`, and R1, R2 and R10 of `desk_and_dogfooding_plan.md`. I ticked none of them; that is yours to do. | 26252 | 5bef1094 |
| check | 2 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | passed: pass | 77918 |  |

## Texts that judged

- review attempt 1: role `165CE6B9C51EF98E`, templates `2BDECB6EA5400FF8`

## Checks

- check attempt 1: `plans` exited 1
- check attempt 2: `plans` exited 0

## Tool calls

- plan attempt 1: `plan_note` 1
- plan attempt 2: `plan_note` 1

## Session compressions

- plan attempt 1: 1

## Loops

- check back to plan, iteration 1

## Friction

- nothing new: plan attempt 2: changed no file that its earlier attempts had not; 26252 weighted tokens

Said by agents, in their own words:

- plan attempt 1:
  > The task asked for result sizes from recent tasks' events.jsonl, which are not in the step's worktree and cannot be read from the main checkout. I sized from the Steps tables of docs/salon/tasks/*/summary.md instead, by counting regex matches by length: several searches. A listing of result sizes, or the logs readable, would have spared it.

## Files reported changed

- `docs/salon/plans/SAL-PL-28-what-a-review-loop-is-told.md`
