---
task: 20261202-0013-plan
address: SAL-TK-103
workflow: plan
stopped: escalated
started: 2026-12-01T13:13:33Z
ended: 2026-12-01T13:52:09Z
branch: sal/tk-103
base: ce88f34a6a4ee26de86eff5ebd8268c52118aeaf
tokens: 390153
budget: 0
---

# Task 20261202-0013-plan

## Task

> Write afresh the plan for what salon tells its agents. It replaces SAL-PL-3 (written by SAL-TK-102), which was written before the planner was required to put the user's decisions to the user: it asked nothing, made choices that were the user's, and recorded some under "Decided". The user, 2026-12-02: "Our planning agent was not strict enough in requiring clarification. This has been remedied. Can we rewrite" it "under this new workflow." Write the new plan under the address this task is given. Write a plan only; change no code.
>
> Nothing in SAL-PL-3 is decided because it is written there. Its account of the code may help, once checked against the code. Its choices, bounds, step text, step.md wording and budget are open. If its document (docs/salon/plans/SAL-PL-3-what-salon-tells-its-agents.md) is still there, do not edit its steps as though it were yours; tell the user in your account that it is to be removed, so that it is not approved by mistake. The old plans have "Taken into SAL-PL-3" lines at the steps below: make each one name the new plan's step, or remove it where the new plan does not take that step.
>
> Sources, each to be checked against the code, since ticks in old plans are not always current:
> 1. docs/salon/plans/standing_texts_plan.md. It holds the user's own words on why: salon's texts kept in salon as Markdown templates, and the repository's CLAUDE.md not ingested. Steps 1 and 2 are done; 3 to 7 are open.
> 2. docs/salon/plans/desk_and_dogfooding_plan.md, R1, R2 and R11, with points 1, 2 and 10 of "Found by the review".
>
> Code to read: src/Salon.Core/PromptBuilder.cs, Texts.cs and Texts/, Desk.cs, Owner.cs, SalonConfig.cs, Assembly.cs; src/Salon.Engine/PlanScheduler.cs, Driver.cs and Templates/*.json; the ClaudeCommand class of the Claude Code provider.
>
> The scope above is the Desk's suggestion and not the user's decision. The earlier description also left out, on the Desk's own judgment, R3, R4 and R10 (each says it is to be settled with the user), R5 to R9, R12, making templates of the Desk's built parts and the step roles, and any other change to what is said. Put how far the work reaches to the user.
>
> The plan is to settle, with the user wherever the choice is theirs: its scope; the steps, their order and which may run side by side without writing the same files; where two steps share a thing, which defines it; the territory, and who makes the edits no step may write (CLAUDE.md, and design.md); how a move of texts into templates is shown to change no word; the words of any standing text a step is to be given; any setting, file or behaviour the plan adds or takes away, among them what reaches a step in place of CLAUDE.md; what becomes of old step 7, whose arrows task is merged (SAL-TK-99, SAL-TK-101); and the token budget. For the budget: SAL-PL-2's reviewed steps took 183k to 382k and more each, and its owner about 329k.

## Steps

| Step | Attempt | Model | Result | Tokens | Commit |
|---|---|---|---|---|---|
| plan | 1 | claude-sonnet-5-5 | asked: I've put nine questions to you on this task (49 to 57). The plan can't be finished until they're answered, because nearly every step depends on them.  \| No. \| What it asks \| My suggestion \| \|---\|---\|---\| \| 49 \| How far the plan reaches \| Old steps 3–7, plus R1, R2 and R11 \| \| 50 \| What reaches a step in place of `CLAUDE.md` \| Nothing by default; salon's repository names a new short file for agents \| \| 51 \| How moving texts into templates is shown to change no word \| Temporary tests comparing old and new, then deleted \| \| 52 \| The exact words of `step.md` and the other new sentences \| Draft included for your approval or changes \| \| 53 \| How a step is told that warnings are errors \| A new `warningsAreErrors` setting in `salon.json` \| \| 54 \| Which reviewers read the author's account \| `reviewed`, `docs` and assembled workflows \| \| 55 \| Who edits `CLAUDE.md` and `design.md` \| A `docs` task for `design.md`; you edit `CLAUDE.md` \| \| 56 \| What happens to old step 7 (the arrows work is already merged) \| A last step for you: run the process tier and install \| \| 57 \| Token budget \| 2,800,000 \|  **The draft** is in `docs/salon/plans/SAL-PL-4-what-salon-tells-its-agents.md` and is marked not to be approved. Its account of the code is written. Its two steps, territory and budget are placeholders. I also left the note for the plan's owner. I changed no code, and I haven't run the plan check.  **Please remove `docs/salon/plans/SAL-PL-3-what-salon-tells-its-agents.md`** so it isn't approved by mistake. I didn't edit it.  **Still to do:** the "Taken into `SAL-PL-3`" lines in `standing_texts_plan.md` and `desk_and_dogfooding_plan.md` are unchanged. Once the scope is settled, I'll point each at its new step or remove it. | 172612 | e49fd5eb |
| plan | 2 | claude-sonnet-5-5 | asked: I've written `SAL-PL-4` in `docs/salon/plans/SAL-PL-4-what-salon-tells-its-agents.md`. It isn't ready to approve until questions 114–116 are answered.  **Remove `docs/salon/plans/SAL-PL-3-what-salon-tells-its-agents.md`**, so that it isn't approved by mistake. I didn't edit it.  **The plan** - **Scope:** steps 3–6 of `standing_texts_plan.md`, plus R1, R2 and R11. Old step 7 is dropped. - **Limits:** territory is `src/**, tests/**`, with a budget of 2,800,000 tokens.  \| Step \| What it does \| Waits for \| \|---\|---\|---\| \| a \| Reviewers get the author's account \| – \| \| b \| Desk, owner and mend texts move to templates, shown unchanged by temporary tests \| – \| \| d \| `contextFiles` defaults to none \| – \| \| c \| Every step gets the standing text `step.md` \| a, d \| \| e \| An author run again gets its last account \| c \| \| f \| Prompts state each step's rules; the comparison tests are deleted \| b, e \| \| g \| Gate: the work lands \| a, f \| \| h (yours) \| Write the rules file, name it in `salon.json`, edit `CLAUDE.md` \| g \| \| j (yours) \| Start a docs task to update `design.md` and tick the old plans \| g \|  Do **h** before you install the new build. Otherwise steps on this repository get no project file at all.  **Still open**  \| Question \| What it settles \| Holds up \| \|---\|---\|---\| \| 114 \| How the rules reach salon's agents; I elevated one shared `docs/salon/agents.md` that `CLAUDE.md` imports \| h \| \| 115 \| The words of `step.md`, reworked with your question 52 changes \| c \| \| 116 \| The filled-in words, the account sentence, the rule lines and the Desk's new sentence \| c, e, f \|  The proposed words are in the plan under "The words of a step", marked as not approved. If your answers change them, that section needs to change to match.  In `standing_texts_plan.md` and `desk_and_dogfooding_plan.md`, the "Taken into" lines now name the `SAL-PL-4` steps, and old step 7 is marked overtaken. I also left the plan's owner a note.  I checked the plan's account of the code by reading it. I had no shell, so nothing was built or tested, and I didn't run `salon plan check`. | 217541 | 118fd10b |

## Tool calls

- plan attempt 1: `plan_note` 1
- plan attempt 2: `plan_note` 1, 1 refused

## Session compressions

- plan attempt 2: 1

## Escalations

- plan: Declined while it waited on answers, by cowtrix.

## What the human did

- declined the task: Built by hand instead

## Files reported changed

- `docs/salon/plans/SAL-PL-4-what-salon-tells-its-agents.md`
- `docs/salon/plans/desk_and_dogfooding_plan.md`
- `docs/salon/plans/standing_texts_plan.md`
