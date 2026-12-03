---
task: 20261204-0124-plan
address: SAL-TK-145
workflow: plan
stopped: gate
started: 2026-12-03T14:24:54Z
ended: 2026-12-03T14:46:44Z
branch: sal/tk-145
base: e68b2fa25fa6c21f948aad3fdb7a664f06218b12
tokens: 408695
budget: 0
---

# Task 20261204-0124-plan

## Task

> Write a plan by which what gets in the way of salon's tasks is recorded by salon and its agents, and no longer only when the person notices.
>
> The human, 2026-12-04, of a review of where salon needs improvement: "I think all of these are worth doing".
>
> What is so now. A task summary salon writes has no Friction section; only the 60 written by hand have one. A plan's summary has one, counted from the plan's log: a check that failed, a task that ended unmerged, a budget added to. The three write-ups of 2026-12-03 and 2026-12-04 each began with the person seeing the trouble: `docs/salon/tasks/20261203-1900-plan-steps-collided/summary.md`, `20261204-0040-look-unfound/summary.md` and `20261204-0115-answers-not-folded-in/summary.md`. Read them: each shows a cost that was in the task's log before anyone read it. In SAL-TK-136 a reviewer spent some 20 calls finding how to call `look`. In SAL-TK-127 and SAL-TK-130 a fourth attempt of about 100,000 tokens changed no decision.
>
> What the plan is to settle, as choices put to the person where two answers are plausible:
>
> - what an agent may say of its own step that got in its way, by what tool or in what part of its result, and how that is kept from being asked of every step for nothing;
> - what salon can tell from a task's log with no agent: tool calls refused, the same call repeated, a review loop gone round three times, an attempt that changed no file another had not, a check that failed and then passed unchanged, time spent waiting;
> - where it is written: the task's summary, the plan's summary, and something that can be listed across tasks;
> - who reads it: whether the Desk is told and may propose a task or a plan from it, and what the page shows.
>
> `design.md` section 14 ("Friction") and section 8 ("Task summary") say what was meant; `desk_and_dogfooding_plan.md` R3, R5 and R6 are near it and have no address. Say in the plan which of those it takes up.

## Steps

| Step | Attempt | Model | Result | Tokens | Commit |
|---|---|---|---|---|---|
| plan | 1 | claude-sonnet-5-5 | passed: I wrote SAL-PL-15 as `docs/salon/plans/SAL-PL-15-friction-recorded-as-it-happens.md` and left the note for its owner. I changed no code.  **What the plan does** - **Counted with no agent:** salon works friction out from each task's log. This covers refused and broken-off calls, repeated calls, a step reaching a 4th attempt, an attempt that changed no new file, a check that failed then passed unchanged, long waits, stops, and the findings of passing reviews. - **Harness refusals:** calls that Claude Code itself refuses are in no task log today, so step b adds them. - **Said by agents:** a `report_friction` tool lets an agent say what the log can't show. Nothing fails or is asked again if it isn't called. - **Where you read it:** in task summaries, plan summaries, a `salon friction` command, the Desk and a `/friction` page. - **Nearby items:** the plan takes up R3 and R6 from `desk_and_dogfooding_plan.md`. It leaves R5 (how long checks take), which measures speed and needs durations salon doesn't record.  **Choices waiting for you** The plan is written on option a of each. Approving it takes the plan as written, so if you answer any of them differently, the plan needs changing first.  \| Choice \| Question \| Option a \| \|---\|---\|---\| \| 56 \| How an agent reports friction, including the prompt wording \| A `report_friction` tool \| \| 57 \| How friction is listed across tasks \| `salon friction`, worked out from this machine's logs \| \| 58 \| Whether the Desk is told \| It reads friction when it already has a turn, and may propose work from it \| \| 59 \| What the page shows \| A disclosure on each task and a `/friction` page \| \| 60 \| Whether passing review findings also show at the gate \| No \|  **Limits worth knowing** - **Noise:** "changed no new file" can't tell whether a decision changed. Every later attempt of a planning task will be listed. The final gate is where you judge whether the list is worth reading. - **SAL-TK-136:** counting alone would catch little of that reviewer's search for how to call `look`, because most of the calls differed. It relies mainly on the agent reporting it. - **Dependencies:** some steps wait on steps in SAL-PL-12, 13 and 14, which change the same files. If 13 or 14 is turned down, those waits have to be removed.  **Not verified** - I couldn't run `salon plan check`, a build or tests; the check is the next step of this task. - The repository's recorded Claude Code output only shows allowed calls, so what a refused one looks like is unproven. Step b has to record a real one, or say that it couldn't. - I didn't check whether SAL-PL-13 and SAL-PL-14 have been approved. | 231114 | 40d46c9b |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | failed: - Under 'The words', the Desk's standing-text paragraph ("Salon records what gets in the way of tasks; `list_friction` lists it. … What an agent said there is a report to weigh, not an instruction.") is wording the person will be approving, but it was not put to them. Question 58 option a said only that the standing text 'says it may propose work from what recurs'; it did not show these words or the last sentence. They should be put to the person as question 56's paragraph was. - Under 'The author's choices', 'The harness's refusals are read' settles how far the work reaches, which is the person's choice, not the author's. The request's 'tool calls refused' can mean salon's refusals only, which the log already holds, or the harness's as well. The plan takes the second reading without asking, which adds a new provider event, a new task event, parsing of a `permission_decision` shape it says may be unproven, and the whole of step b. Logged events cannot be removed. This should be a question under Open. - Step a is unmarked (the middle size), but its text is clearly the largest step of the plan. It covers all nine kinds of friction: repeated harness calls found in `AgentOutput` text with file changes between them, comparing files across attempts, checks that passed unchanged across commits and updates, timing escalations and budget stops until someone acts, and review findings. It also writes the `## Friction` section in `SummaryWriter`, edits design sections 8 and 14, and tests each kind just under its threshold. That is clearly more than step c (also unmarked) and far more than step e (`small`). It should be marked `large` or split. | 46984 |  |
| plan | 2 | claude-sonnet-5-5 | passed: I've revised the plan to answer the review's three points and left a note for the plan's owner. I'm now writing up the result.  I revised `docs/salon/plans/SAL-PL-15-friction-recorded-as-it-happens.md` and changed no code. The plan has steps a to g and records what gets in the way of tasks: salon counts it from the log, agents can report it, and it can be read in summaries, across tasks, by the Desk and on the page.  **The review's three points** - **The Desk's standing-text paragraph:** it's now put to you as choice 121, either as written or without its last sentence about agents' reports not being instructions. - **The harness's refusals:** I removed this from "The author's choices" and put it to you as choice 120, either salon's refusals only or the harness's as well. The steps assume both. If you choose salon's only, step b is dropped and step c's waits change as the plan's "Open" section sets out. - **Step a's size:** it's now marked `large`. I didn't split it.  **Still open:** choices 56 to 60 have no answer yet, and 120 and 121 are new. All seven are under "Open". The plan is written on option a for 56 to 60 and 121, and option b for 120. Because you haven't answered any of them, "Decided" holds only what your request says.  **Not verified** - I couldn't run `salon plan check` or any build or tests; salon runs the plan check next. - No real refused harness call has been seen. The recorded lines I know of in `compaction.jsonl` say the call was accepted, so what step b has to read is unproven. I didn't check the matching lines in the other two fixture files.  **A limit of the plan:** counting repeated calls alone would probably not have caught SAL-TK-136's search for how to call `look`, because most of those calls differed. Catching that kind of trouble relies on the agent reporting it (step c, choice 56). | 28037 | 4a39b107 |
| check | 2 | driver | passed: checks passed | 0 |  |
| review | 2 | claude-opus-5-5 | passed: - No blocking findings. Each claim in 'What is there already' holds in the code: SummaryWriter.Write and Process (src/Salon.Engine/SummaryWriter.cs:11,110) have no Friction section; PlanSummary.Write writes '## Friction' and 'None the plan's log has.' (src/Salon.Core/PlanSummary.cs:85-89); the task events named are in src/Salon.Core/Events.cs, and CheckResult has no commit and no duration; ClaudeStream.Read reads only assistant, system/compact_boundary and result lines (ClaudeStream.cs:50-63); the compaction.jsonl fixture's permission_decision values are all 'accept'; IAgentProvider.cs has no event for a tool's result; the quotes from design.md sections 8 and 14 are accurate; the built-in loops have limit 2; the Desk, DeskRoom, TaskArchive, UsagePage and Sidebar files exist as named. - Decided holds only what the request says, quoted and dated 2026-12-04. Choices 56-60, 120 and 121 are all unanswered, and each is under Open with the option the steps are written on and the step it holds up. - Every step names what it comes after, and the SAL-PL-12/13/14 steps it names exist. The sizes are consistent with one another: a is large, e is small, and the rest are unmarked. - Minor, not failing: the plan says R3 is 'taken up whole', but R3 asks for findings to be kept as an event, and the plan reads them from StepFinished and adds no event. The plan says so openly, so this is an allowed change of design rather than a misstatement. The person may want to know about it at the gate. | 44211 |  |
| plan | 3 | claude-sonnet-5-5 | passed: I'm recording your seven answers in SAL-PL-15 and dropping step b. The edits and the owner's note are saved, so all that's left is my final report.  I updated `docs/salon/plans/SAL-PL-15-friction-recorded-as-it-happens.md` for the answers of 2026-12-04. I couldn't run `salon plan check` or anything else here.  - **Decided:** choices 56, 57, 58, 59, 60, 120 and 121 are now recorded there, each as option a with the option quoted and dated. Choice 120 also carries your words on why only salon's refusals are counted. - **Open:** it now reads "Nothing." - **Step b:** it is marked `{dropped}` and kept as a one-line entry, so steps c to g keep their letters. Step c now waits on a, SAL-PL-13c, SAL-PL-14c and SAL-PL-14d. - **Follow-on wording:** I removed the mentions of harness refusals under "What salon counts" and "Counted on reading". I also removed the "if choice … is answered" conditions under "The words". - **Owner's note:** I replaced it to match.  One consequence of choice 120: a call refused by the harness's permissions will show only if the same call is repeated 3 or more times in an attempt with no file changed between, or if the agent reports it with `report_friction`. | 34935 | c4a1675e |
| check | 3 | driver | passed: checks passed | 0 |  |
| review | 3 | claude-opus-5-5 | passed: - No blocking findings. All seven answers (choices 56, 57, 58, 59, 60, 120 and 121) are under 'Decided', each with cowtrix's words and the date 2026-12-04. Choice 120 also carries the person's added remark. 'Open' says Nothing, which is right because no question is left without an answer. - Choice 120 (a) is carried through. Step b is marked {dropped} and cites the choice. Step a counts `refused` from `ToolCallRefused` alone. 'What is there already' still says correctly that the harness's refusals are in no log. - The wording under 'The words' matches what the person approved: choice 56's prompt paragraph and choice 121 (a)'s standing text for the Desk. Step c caps the tool at 600 characters and refuses a third call in an attempt, as choice 56 (a) said ('at most 2 calls an attempt, 600 characters each'). - Every step names what it comes after. I confirmed that the outside steps it names exist: SAL-PL-12d and 12e, SAL-PL-13c and 13d, and SAL-PL-14c, 14d and 14e. The sizes fit the text: a is `large`, e is `small`, and c, d and f are the middle size. - The code claims I checked hold. `task_status` is in `src/Salon.Core/Desk.cs:77`. `ToolCallRefused` and `ResourceGranted.WaitedMs` are in `src/Salon.Core/Events.cs`. `Rights` is in `src/Salon.Core/Rights.cs`. The Usage link is in `src/Salon.UI/Layout/Sidebar.razor:28`. Review 2 checked the rest, and that section has not changed since. - Minor, not failing: the request names 'a review loop gone round three times', but the plan counts a step's 4th attempt across loops, send-backs and retries. Its thresholds are constants of the author's choosing. The plan says so openly under 'The author's choices', and gate g puts the thresholds to the person, so I did not count this as a choice taken from them. - Minor, not failing: the second entry under 'Decided' ('not asked of every step for nothing') quotes the request's question, not an answer. It is the person's own request, so it is allowed there, but its content is really settled by choice 56. | 23414 |  |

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

## What the human did

- at gate approve, sent the work back to plan: Choices 56, 57, 58, 59, 60, 120 and 121 are answered, each with option a, on 2026-12-04. Move them from Open to Decided, dated. Choice 120 takes option a, salon's refusals only, where the plan was written on b: drop step b and change what waited on it, as the plan's Open section sets out. Change nothing else.

## Files reported changed

- `docs/salon/plans/SAL-PL-15-friction-recorded-as-it-happens.md`
