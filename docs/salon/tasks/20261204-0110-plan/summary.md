---
task: 20261204-0110-plan
address: SAL-TK-141
workflow: plan
stopped: gate
started: 2026-12-03T14:10:41Z
ended: 2026-12-03T14:16:42Z
branch: sal/tk-141
base: c29aea0deb6aeb5a19e8ae48d42a7c537d57ea9f
tokens: 244840
budget: 0
---

# Task 20261204-0110-plan

## Task

> Write a plan by which a person's answer to a planner's choice is recorded in the plan's document by code, so that no plan is approved whose document still lists an answered choice as open.
>
> The human, 2026-12-04: "note that this is not the first time this intervention has been needed. We should review how we fold in feedback to ensure that the status of that choice has been properly recorded." Then: "Yes, start the fold-in fix through the planner".
>
> Read `docs/salon/tasks/20261204-0115-answers-not-folded-in/summary.md` first: it says what happened with SAL-PL-11, SAL-PL-12 and SAL-PL-13, what it cost, and three things that would make it hold. In short: a planner offers choices with `proceedsMeanwhile`, writes the plan on the option it elevates, and lists each choice under "Open" in prose. `salon answer <task> <question> --option <letter>` records the reply in the task's log only. The document is unchanged and the gate stays shown, so the answers were moved to "Decided" by sending the gate back with a note, twice, or by hand, once, after the plan was approved with them still open.
>
> The human has said, of an earlier fault of the same kind, that salon should rely on code rather than on an agent's attention: "relying on inference, instead of hard code" (2026-12-04). So the plan should prefer that salon writes the record itself, from the reply and the choice as logged, over asking the planner to do it.
>
> The write-up's three ideas are a start, not a decision: a fixed form for each open choice, keyed by its question's number, which salon moves to "Decided" with the option, the person and the date when a reply takes the option the plan was written on, sending the task back to the planner only where the reply takes another option or adds text; a reply at the gate withdrawing the gate until the document records it; and `salon plan check`, and so `salon plan approve`, refusing a plan with an answered question still under "Open". Put to the person what the code does not settle, such as what a reply that takes another option does to the steps written on the first, and whether a choice answered before the gate is folded in at once or at the gate.
>
> Read the code before you say what it does: where choices and replies are recorded, `salon answer`, the gate, the plan's check, and the planner's texts `src/Salon.Core/Texts/plan.md` and `review-plan.md`. Name for each step the files it changes, and order steps that change the same files, across plans too: SAL-PL-9, SAL-PL-11 and SAL-PL-12 are approved and running, and SAL-PL-13 is written and not yet approved. SAL-PL-11e changes `plan.md` and `review-plan.md`.
>
> The territory is `src/**, tests/**`. The budget is worked out from the steps' sizes: write no `Budget:` line.

## Steps

| Step | Attempt | Model | Result | Tokens | Commit |
|---|---|---|---|---|---|
| plan | 1 | claude-sonnet-5-5 | passed: I wrote `SAL-PL-14` in `docs/salon/plans/SAL-PL-14-answered-choices-recorded-by-code.md` and left it a note for its future owner. I changed no code, and I haven't run `salon plan check` or anything else.  **What the code does now:** a reply is only added to the task's log. Approving the gate never looks at the task's questions, and neither `salon plan check` nor `salon plan approve` reads them.  ## Steps  \| Step \| What it does \| Waits on \| \|---\|---\|---\| \| a \| Gives each question a fixed entry form in the plan's document, keyed by task and question number, with the code that moves entries and finds faults \| nothing \| \| b \| The planning task's check, `salon plan check` and `salon plan approve` refuse a document that is behind the log \| a, SAL-PL-9b, 11f, 12d, 13b \| \| c \| Salon writes the replies it can and commits them; it refuses gate approval while any reply is missing, and sends other replies back to the planner \| b, SAL-PL-13c \| \| d \| The planner and reviewer are told the form \| b, SAL-PL-9c, 11e, 13c \| \| e \| The page shows why a gate can't be approved \| c, SAL-PL-9d, 12e \| \| f \| Gate: the work lands \| a–e \|  ## Choices for you  The plan is written on option a of each:  - **61, when a reply made before the gate is recorded:** as soon as it's made, rather than only at the gate. - **62, when a reply salon can't record sends the task back** (another option, or any added words): once no choice the plan was written on is left unanswered. Sending back at the first such reply would block your remaining answers while the planner runs. - **63, the words and form:** includes the entry headings, a new `record` commit kind added to SAL-PL-13's set, the gate's refusal and the page label.  Salon can't yet record your answers to these itself, so check that they are under "Decided" before you approve the plan.  ## Things to weigh before approving  - **The fix will be slow to arrive.** As you asked, steps that share files are ordered, so b to f wait on SAL-PL-13 (not yet approved) and on much of SAL-PL-9, 11 and 12. Only a can start at once. Until c lands, answers still have to be moved by hand or by sending the gate back. - **Unanswered choices can still be approved**, as they can now. Only answered ones are refused. - **Another machine:** task logs aren't in git, so `salon plan check` and `salon plan approve` refuse nothing for an entry whose task log is missing.  ## Not verified  I couldn't build or run anything. I didn't read every file the running plans change: the `after` marks on SAL-PL-9 steps rest on their step text, since that plan doesn't name files. | 188982 | 288a2b87 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | passed: - No failing findings. I checked each claim under "What is there already" against the code, and each holds: `Questions.Blocks` and `Fork` (`src/Salon.Core/Questions.cs:55,120`), `ReplyRefusal`, `Driver.AnswerAsync`, `DecideAsync` and `SendBackAsync` (`src/Salon.Engine/Driver.cs:384-498`), the reply of `StepTools.Put` (`StepTools.cs:860`), where `PromptBuilder` uses `answers` and `asked`, `PlanCheck.Run` reading no task's questions and `salon plan approve` not running the check (`src/Salon.Cli/PlanCheck.cs`), `PlanApprovals.Approve` refusing for `PlanRuns.Refusals` and for uncommitted files (`PlanLog.cs:203-224`), `docs/salon/.gitignore` leaving out a task's log, and `DecideCommands.razor` being used only by `TaskDetail.razor` and `WorldColumn.razor`. - Decided and Open hold up. None of questions 61, 62 and 63 has an answer, and each is under "Open" in the form the plan itself proposes, with the steps it holds up. "Decided" holds only the person's quoted words and the request, with dates. - Ordering holds. Every step in another plan that this plan names after itself exists: SAL-PL-9b/c/d, 11e/f, 12d/e and 13b/c. Where two steps change the same file, the later one comes after the earlier: StepTools.cs and the texts after 13c and 11e, Driver.cs, Events.cs and TaskState.cs after 13b/13c, and PlanCheck.cs and PlanLog.cs after 11f and 12d. `CommitKind` is indeed defined in SAL-PL-13a. The plan says openly that it depends on SAL-PL-13, which is not yet approved. - Each step's size fits its text. a and b, left unmarked as middle-sized, each add a new file and change a few. c, marked large, touches the driver, events, state and commits, with many tests. d and e, marked small, are a tool reply and four texts, and a view flag with a button. - Note, not a failure: under "The author's choices", "`docs/salon/design.md` is brought in line after the plan is carried out" names no step and nobody to do it, so no reviewer could tell when it is done. design.md is outside the territory, so this is outside the plan. It would be clearer to say it is left to the person or the Desk. - Note, not a failure: "The words" replaces two sentences of `answers.md` and keeps the second word for word. Choice 63 shows the person replacing only the first. The result is the same text. - Note, not a failure: `PlanCommands.razor:62` already greys out the page's plan Approve when `PlanView.Refusals` has any. The plan's choice to show the new refusal only when Approve is pressed is stated correctly, but a reader may expect the button to be greyed out as it is for other refusals. | 55858 |  |

## Checks

- check attempt 1: `plans` exited 0

## Tool calls

- plan attempt 1: `plan_note` 1

## Files reported changed

- `docs/salon/plans/SAL-PL-14-answered-choices-recorded-by-code.md`
