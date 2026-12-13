---
task: 20261214-0019-plan
address: SAL-TK-360
workflow: plan
stopped: gate
started: 2026-12-13T13:19:42Z
ended: 2026-12-13T13:31:58Z
branch: sal/tk-360
base: 37bcafa0911bfb1fb4cd6555cc4cc4b92beb2bd3
tokens: 1052180
by-model: claude-opus-5-5=366160, claude-sonnet-5-5=319860
budget: 0
---

# Task 20261214-0019-plan

## Task

> Write one plan: a gate shows what it asks the person to read, and offers its decisions as choices.
>
> The person, 2026-12-14, of SAL-PL-29's gate n: "I think this is friction though, on the human side: 'The person reads what SAL-PL-29g wrote under R9 and any test it marked flaky, and decides which of R9, R12, H2, A1, B2, B3 and B5 to tick in their own plans.' Optimally, a gate which has a 'please read' note presents said information to the user in that one spot, and the decisions offerred should really be through our choice flow." And, of the plan that answers it: "Yes please."
>
> ## What went wrong at SAL-PL-29n
>
> Read on 2026-12-14 from `docs/salon/plans/done/SAL-PL-29-small-mends-and-source-control-seam.md`, its log in `docs/salon/plan-runs/SAL-PL-29/`, and the owner's output in the machine's data folder. Read each again before you write a step for it.
>
> 1. **What to read is not shown at the gate.** The gate's line, SAL-PL-29n, asks the person to read "what SAL-PL-29g wrote under R9", a passage in another plan's document. The owner listed it under "To read" in its last message to the person. That message reaches the feed and the Desk, not the gate. At the gate, the page shows approve, revise and reject, and the landing's diff (`landing-n.diff`). The person has to go and find the passage.
> 2. **Choices left open stayed open.** SAL-TK-347, the plan task, put choices 76 and 77 to the person with `choose`. The plan was written on option a of each, under "Open" (see `PlanQuestions.cs`, `QuestionSection.Open`). The task was approved with both unanswered, and the plan ran to its gate on option a. At the gate the owner could only say they were "still open as far as I was told". Nothing puts such a choice in front of the person again before the work it decides lands.
> 3. **Steps of other plans are left for the person to tick.** SAL-PL-29 did R9, R12 and H2 of `desk_and_dogfooding_plan.md`, A1 of `command_reports_plan.md`, and B2, B3 and B5 of `test_tiers_plan.md`. No agent may tick another plan's steps, so the planner made the gate a chore: go and tick them by hand.
>
> This bears on R4 of `desk_and_dogfooding_plan.md`: "what the gate is for now that most approvals are given unread". A gate that shows what it holds and asks real questions answers part of that. Do not try to settle all of R4. Say in the plan what this does and does not answer.
>
> ## What is wanted
>
> - **At a gate, the person sees what it asks them to read, in that one spot.** The passages and findings it names are quoted at the gate, not pointed to. Examples are a section of a document on the plan's branch, the tests a step marked `flaky`, or a step's account of what it found. Work out who gathers them: the plan's line, the plan owner, or salon from the steps' results. Work out where they are kept so that the page and `salon plan show` both show them.
> - **The decisions a gate asks for are choices, made with salon's choice flow.** Use the same flow as `choose` and the question widgets (`src/Salon.UI/QuestionWidgets.cs`). An answer is recorded as answers are now, and is folded into the plan's document under "Decided".
> - **Choices left open reach the person again.** A choice under "Open" that the plan was written on is put to the person again at the latest by the first gate whose landing holds work that rests on it. The plan says what happens when the answer is not the option the plan was written on.
> - **A plan can say which steps of other plans it does.** When it lands, the gate offers to tick them as one choice that can take several answers. Salon makes the ticks the person picks, in the landing or in a commit after it, and the person ticks nothing by hand. A plan without an address is moved to `done/` by hand today. Say whether salon offers to move one whose last open step it ticks, or leaves that alone.
> - **The planner's texts change.** The planner and the plan owner are told not to write a gate line that sends the person elsewhere to read or to tick. They write what the gate shows and what it asks instead. These are the texts of `src/Salon.Core/Texts/` that tell them about gates.
>
> ## Points to settle with the person
>
> Ask these with `choose`, each with a recommendation:
>
> - Who gathers what a gate shows? The planner, as part of the gate's line (fixed when the plan is written); the owner, when the gate is reached (it knows what the steps found); or both?
> - If a choice the plan was written on is answered at the gate with another option, is the landing held until a mend is made, or does it land and a mend follow?
> - Do the ticks of other plans' steps go in the landing's own merge, or in a commit of their own after it?
>
> ## Shape
>
> - Read SAL-CN-10 (gate), SAL-CN-12 (plan owner), SAL-CN-7 (plan, "Finished"), SAL-CN-8 (plan step) and `docs/salon/manual/page.md` first. Each change to what salon does changes its concept or the manual in the same step.
> - Where the page shows something new, a step looks at it with `look` on a mock scene. Add a scene with a gate that has something to read and a choice, if no scene has one.
> - Tests run in the first tier, on the simulated repository. Test what the person meets: what the page and `salon plan show` show at a reached gate, and what an answer does to the plan's document and the ticks. Follow "What to test" in `AGENTS.md`.
> - Steps that change the same files come one after another, with `after`.
> - The plan ends with a gate for the person, and that gate uses what this plan builds wherever it can.
> - Changed templates pass `TextRulesTests` and `docs/salon/styles/language.md`.
>
> ## Not this plan
>
> - The rest of R4: which work may be merged on its review alone.
> - What a task's final gate shows. This plan is about plan gates. Say in the plan if the same things should follow for tasks later.
>
> ## Budget
>
> Give each step a budget, in raw tokens, based on the cost of recent tasks of a similar size in `docs/salon/tasks/*/events.jsonl`.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| plan | 1 | claude-sonnet-5-5 | passed: The plan is written and the five choices are with you. I'm finishing with my report.  I wrote the plan as `docs/salon/plans/SAL-PL-30-gates-show-and-ask.md`, with steps SAL-PL-30a to SAL-PL-30k, and left a note for its owner. I changed no code.  **The plan** - Indented lines under a gate name what to read, what to choose and which other plans' steps the work does. - Salon quotes the reading on the page and in `salon plan show`, and the owner can add what the work found. - Choices left under "Open" come back at the first gate. - SAL-PL-30k, the last gate, is written in the new form.  **Choices for you** (the plan is written on option a of each):  \| Choice \| Question \| Option a \| \|---\|---\|---\| \| 51 \| Who gathers what a gate shows? \| The plan's line names it, and the owner adds findings \| \| 52 \| What if you answer otherwise than the plan was written? \| The landing is held until it is mended \| \| 53 \| Where do the ticks go? \| In the landing's own merge \| \| 54 \| Can you approve with a choice unanswered? \| No \| \| 55 \| How do you answer from the terminal? \| A new command, `salon plan answer` \|  **Budgets** - You asked for raw tokens worked out from the task logs. I couldn't read those logs, so the figures are weighted-token estimates from two plan-run summaries, `SAL-PL-27` and `SAL-PL-29`. - They total about 5.15 million and are listed under "The author's choices". The plan has no `Budget:` line, because salon works that out from the step sizes.  **Not verified** - I ran no plan check, build or tests, as this step has no tool for them. - I did not reread the owner's output from SAL-PL-29, which I couldn't reach either. - If your installed salon is still the old one when SAL-PL-30k is reached, its new lines will show as plain text.  I also filed one friction report about the unreadable logs. | 225521 | 08f1abab |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | failed: - SAL-PL-30d adds the command `salon plan answer` and makes `salon plan decide <address> approve` refuse while a choice is unanswered. SAL-PL-30f extends the command with several letters and `none`. `docs/salon/manual/commands.md` lists every `salon plan` command, including `show` and `decide ... approve` (lines 25-39). Neither step says that it updates that file: SAL-PL-30d names only SAL-CN-10 and SAL-CN-7, and SAL-PL-30f only SAL-CN-10 and SAL-CN-8. The territory already allows the file. Both steps should name it. - SAL-PL-30a changes how a step's indented lines are read, and the plan leaves out a document that describes this. `docs/salon/design.md` section 2, point 8 (lines 159-166) says that a step may run on over indented lines, "which salon reads joined as one", and says which parts of a step carry its structure. With SAL-PL-30a, indented lines beneath a gate carry structure of their own (`Read:`, `Does:`, `Choose:`). `docs/salon/design.md` is missing from the `Territory:` line, and SAL-PL-30a does not say that it updates the document. - SAL-PL-30e and SAL-PL-30h have nothing between them and both change how the page draws the gate. SAL-PL-30e comes after SAL-PL-30c and SAL-PL-30d and changes the landing section of `src/Salon.UI/Components/PlanCommands.razor`. SAL-PL-30h comes only after SAL-PL-30f, and has the owner's findings "marked on the page as the owner's", which needs the same landing section. SAL-PL-30h also leaves that page work out of the files it lists, and does not say that `docs/salon/manual/page.md` is updated. SAL-PL-30h should come after SAL-PL-30e, or the page work should move to a step that does. - SAL-PL-30a contradicts itself, so it cannot be checked as written. It lets `(recommended)` mark one option of a `Choose:` line, and it refuses a `Choose:` that the rules of `Questions.cs` refuse. `Questions.Fork` (`src/Salon.Core/Questions.cs` lines 110-113) refuses an elevated option that has no reason: "Say why the elevated option is elevated." The form in SAL-PL-30a has no place for a reason. Every `Choose:` with a recommended option would be refused, including the one in this plan's own gate, SAL-PL-30k. The step must give the form a reason, or say that this rule does not apply. - "What is there already" says that `PlanQuestions.cs` "moves one as it is answered". That is true only in part. `PlanQuestions.Move` (`src/Salon.Core/PlanQuestions.cs` lines 54-87) moves an entry to "Decided" only where the first reply takes the option the plan was written on and adds no words. For another option, or a reply with words, it returns the text unchanged. SAL-PL-30d relies on `PlanQuestions.cs` to move every answered entry, including answers other than the one written on. The plan should state the limit, so that the step's agent knows this has to be built. | 300786 |  |
| plan | 2 | claude-sonnet-5-5 | passed: I've made the reviewer's five fixes to the plan (`SAL-PL-30`), renewed the owner's note and recorded the change description. All that's left is my final report. | 53219 | 8753035b |
| check | 2 | driver | passed: checks passed | 0 |  |
| review | 2 | claude-opus-5-5 | failed: - SAL-PL-30h changes behaviour that `docs/salon/design.md` describes, and does not say that the step updates the document. Section 2, point 13 (lines 225-236) says of a landing's checks: "Where the landing passed, its gate is shown and the taking in waits for the approval." With SAL-PL-30h, a landing whose checks pass is not shown at once: "The gate is held from being shown for that one owner turn". SAL-PL-30h names only SAL-CN-12, SAL-CN-10 and `docs/salon/manual/page.md`. The `Territory:` line already allows `docs/salon/design.md`, so only the step's text needs to change. SAL-PL-30h should say that it updates point 13, including whether the repository's branch is taken in while the gate is held for the owner's turn. The five findings of the earlier review are all mended, and this is the only finding that remains. | 264846 |  |
| plan | 3 | claude-sonnet-5-5 | passed: I've fixed the reviewer's one remaining finding in `SAL-PL-30h`, renewed the owner's note and recorded the change description. All that's left is my final report, which follows.  I wrote the plan `SAL-PL-30`, in `docs/salon/plans/SAL-PL-30-gates-show-and-ask.md`; no code changed.  **What the plan does** - A gate's indented lines say what to read (`Read:`), what to decide (`Choose:`) and which other plans' steps the plan does (`Does:`). - Salon quotes the passages at the gate, on the page and in `salon plan show`. - Decisions are answered as choices, and choices still open come back at the first gate. - You tick other plans' steps from one choice that takes several answers. - It has steps `SAL-PL-30a` to `SAL-PL-30k`, and `SAL-PL-30k` is the gate for you, built on what the plan adds.  **This attempt's change:** `SAL-PL-30h` now says it updates section 2, point 13 of `docs/salon/design.md`. While a gate is held for the plan owner's turn, the repository's branch is not taken in, just as for a gate already shown. A test covers that.  **Still for you to answer:** choices 51 to 55 of `SAL-TK-360` are unanswered and listed under "Open". The plan is written on option a of each:  \| Choice \| Option a \| Waiting on it \| \|---\|---\|---\| \| 51, who gathers what a gate shows \| the plan's line names it, and the owner adds what the work found \| `SAL-PL-30h` \| \| 52, you answer differently from what the plan was written on \| the landing is held until a mend is made \| `SAL-PL-30d` \| \| 53, where the ticks of other plans' steps go \| in the landing's own merge \| `SAL-PL-30f` \| \| 54, approving with a choice unanswered \| approve is refused \| `SAL-PL-30d`, `SAL-PL-30e` \| \| 55, answering from the terminal \| a new command, `salon plan answer` \| `SAL-PL-30d` \|  Approving the plan does not answer these, so settle any you disagree with before you approve.  **Left undone:** you asked for a budget for each step in raw tokens, and the plan doesn't give that. It has estimates in weighted tokens, about 5.15 million in all, under "The author's choices". I based them on the task costs in the logs of `SAL-PL-27` and `SAL-PL-29`, because I couldn't read the task logs you pointed to. My instructions also say salon calculates the plan's budget from the step sizes, so the steps carry sizes and no budgets.  **Not verified:** I could not run `salon plan check` or any build or test; salon runs the plan check next. | 41120 | f10ac913 |
| check | 3 | driver | passed: checks passed | 0 |  |
| review | 3 | claude-opus-5-5 | passed: pass | 166688 |  |

## Texts that judged

- review attempt 3: role `08CBA4E4FD3F427B`, templates `30799FE711FB4A56`

## Checks

- check attempt 1: `plans` exited 0
- check attempt 2: `plans` exited 0
- check attempt 3: `plans` exited 0

## Tool calls

- plan attempt 1: `plan_note` 1
- plan attempt 2: `plan_note` 1
- plan attempt 3: `plan_note` 1

## Session compressions

- plan attempt 1: 1

## Loops

- review back to plan, iteration 1
- review back to plan, iteration 2

## Friction

- nothing new: plan attempt 2: changed no file that its earlier attempts had not; 53219 weighted tokens
- nothing new: plan attempt 3: changed no file that its earlier attempts had not; 41120 weighted tokens

Said by agents, in their own words:

- plan attempt 1:
  > The task asked for per-step budgets in raw tokens from docs/salon/tasks/*/events.jsonl, and to reread the owner's output in the data folder. Neither is readable from the step's worktree. I spent reads looking and gave weighted-token estimates from plan-runs summaries instead. Putting the needed figures in the worktree or the task text would have spared it.

## Files reported changed

- `docs/salon/plans/SAL-PL-30-gates-show-and-ask.md`
