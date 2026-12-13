---
task: 20261214-0114-reviewed
address: SAL-TK-365
workflow: reviewed
stopped: gate
started: 2026-12-13T14:14:23Z
ended: 2026-12-13T15:05:31Z
branch: sal/tk-365
base: 353eec70fce8627a509b8d167694bedebd33d8ee
tokens: 881820
by-model: claude-opus-5-5=235670, claude-sonnet-5-5=410480
budget: 0
---

# Task 20261214-0114-reviewed

## Task

> A plan is reviewed and approved only when every question its planner asked the person is answered.
>
> The person, 2026-12-14: "we should probably block approval on plans without necessary choices made so we don't just automatically pick the recommended option". And later that day, of a plan written on an option the person may turn down: "This is a failure in our planning - we shouldn't be building work on ambiguity. It is only when a plan's questions are answered that the work should begin. Perhaps we could consider a human choices gate between the planner and reviewer or something, so that the planner writes the first draft, sends it off to the gate, the user answers and sends it back, second draft and if there are no more open questions it skips that gate and goes to the review?"
>
> What is there: a planner's question holds the task at the end of the planner's attempt until it is answered, and the planner then goes again with the answer (`Questions.Blocks` in `src/Salon.Core/Questions.cs`). That is the gate the person describes. A choice marked `ProceedsMeanwhile` passes it, and `questions.md` tells planners to mark nearly every choice so. On 2026-12-14 SAL-TK-360 and SAL-TK-361 were reviewed, approved and merged with five and three such choices unanswered.
>
> What is wanted:
>
> 1. **Every question and choice of a planner holds the task** before the plan's checks and review. The planner's `choose` no longer offers `meanwhile`. The Desk's and a plan owner's `choose` stay as they are. Old logs that hold `proceedsMeanwhile` are still read as they were, and a task under way with one ends as it would have.
> 2. **The planner goes again once all are answered**, with the answers, and writes them under "Decided". Where it asks nothing more, the checks and review follow. Where it asks again, the task waits again. A planner the review sends back may ask too.
> 3. **Nothing is left open at the limit.** After two rounds (`Questions.Rounds`) a planner is now told to write what is undecided under "Open" (`no-more-questions.md`). That lets the same ambiguity through. Choose the simplest mend that never carries an undecided matter to the review, and say in your last message what you chose and why.
> 4. **Approve is refused** for a task that writes a plan while a question of it is open, neither answered nor withdrawn, whatever path led there. `RequireRepliesInPlan` in `src/Salon.Engine/Driver.cs` is the place. The refusal names the questions by number and the command that answers. The page shows a short label in the place of Approve, as it does for "Answers not in the plan".
> 5. **The texts agree**: `questions.md`, `no-more-questions.md`, `plan.md` and `review-plan.md` no longer speak of a plan written on an option, and the reviewer fails a plan with anything of the person's undecided. Each still asks few questions: only what the person alone can settle, all in one round where possible. An elevated option stays, as a recommendation.
> 6. Remove code that then serves nothing, with its tests, except what old logs and plans already written need. Plans with "Open" entries written on an option, such as SAL-PL-31, can still be read and approved.
>
> You may not write under `docs/`. Give in your last message the words for SAL-CN-7, the manual and `design.md`. The reviewer should not fail the work for those documents.
>
> Leave alone the gates of a running plan, which are SAL-PL-30's.
>
> Test from the first tier, on the simulated repository: a choice holds the task before the checks, the answered planner goes again, no question means no wait, approval is refused with one open, and an old log with `proceedsMeanwhile` still folds. Look at the page with `look` where a planning task waits on choices.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: A planner's questions and choices now all hold the task before the plan's checks and review, and Approve is refused while one is open.  **What changed** - The planner's `choose` no longer offers `meanwhile`. Once everything is answered, the planner runs again with the answers, and may ask again. - Approving a task that writes a plan names the open questions and the `salon answer` command. The page shows "Questions unanswered" in place of Approve. - `questions.md`, `plan.md`, `review-plan.md`, `answers.md` and `asked.md` agree with this, and `no-more-questions.md` is deleted. - Old logs with `proceedsMeanwhile` are still read, and the handling of already-written "Open" entries is kept. - The mock has a new scene, `planner-asks`. - The Desk's and plan owner's `choose` needed no change: I found only the one `choose` tool.  **Point 3: I removed the two-round limit.** Every round already waits for the person, who can answer, withdraw or decline, and the budget still applies. Any limit would need somewhere to put the undecided matter.  **One thing to check:** an old task with an unanswered `proceedsMeanwhile` choice still runs its checks and review as before. It can't be approved until the choice is answered or withdrawn, because point 4 says "whatever path led there".  **Checks** - The build passes. - The selected question, plan, text, UI and tool tests passed after fixes. - A later, broader test call was stopped at the 10-minute limit. The groups that had reported passed, but it had not finished, and I did not run the whole suite. - With `look` I saw only the overview of `planner-asks`, where the planning task counts under "Waiting on you" (its badge there reads "Running"). I did not open the task's choices, or look at a gate showing "Questions unanswered"; a component test covers that label.  **Words for the documents** (I may not write under `docs/`, and did not re-check what they say now) - **SAL-CN-7:** "A plan is checked, reviewed and approved only when every question and choice its planner put to the person is answered or withdrawn. The planner then runs again and records the answers under Decided. It may ask again, with no limit on rounds. "Open" holds only what is not the person's to decide. An elevated option is a recommendation, never a default." - **Manual:** "A planning task waits until you have answered everything it asked: `salon answer <task> <question> <text>`, `--option <letter>` for a choice, or `--withdraw` to leave it to the planner. It cannot be approved while a question is open." - **`design.md`:** "Every question and fork of a planner blocks. `ProceedsMeanwhile` is read from earlier logs only. The gate refuses approval while a thread of a plan-writing task is open. Steps have no round limit." | 330848 | 964fe902 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | failed: - `src/Salon.Core/Texts/asked.md` line 3 still tells the plan's reviewer: "Each question that still has no answer is to be under the plan's \"Open\"." The new `review-plan.md` says the reverse: an "Open" entry that only the person can settle is a finding, and so is a part of the plan that rests on an answer not given. One prompt carries both (`PromptBuilder.cs:246`). Point 5 asks that the texts agree and that the reviewer fails a plan with anything of the person's undecided. `asked.md` should say that an unanswered question is a finding, or treat the earlier-log case below as its one exception. - `src/Salon.Core/Texts/answers.md` line 5 still tells the planner: "Where a question still has no answer, put the question under \"Open\"." `plan.md` now says "Nothing that is the person's to decide goes under \"Open\"", and `questions.md` says not to write the plan on an answer the planner does not have. A new task can reach this sentence: a planner that asked and was stopped at its time runs again at once with the question open (`Planner.cs:84`). It should be told that the question still holds the work, and to leave out what depends on it. - A task under way with an unanswered `proceedsMeanwhile` choice no longer ends as it would have, which point 1 asks for. I read this from the code and did not run it. The plan check still requires an "Open" entry reading "Written on option a." for such a choice (`PlanQuestions.Refusals`, `PlanQuestions.cs:140`). The new `review-plan.md` makes that same entry a finding, so the review can fail it and send the planner back to a check that demands it again, until the loop limit escalates the task. The planner cannot mend this: only the person's answer can. The new test misses it because its fake reviewer passes whatever the texts say. Since Approve is now refused while the choice is open, the mend can be one sentence telling the reviewer not to fail an entry for a choice recorded as gone on past by an earlier salon. - Minor, not a reason to fail alone: `RecordedReplyTests.cs:158` used to assert the refusal "question N has a reply that is not in the plan" with its `salon decide ... revise` command. It now asserts the open-question refusal, and no other test under `tests/` holds the older message, though that branch remains in `RequireRepliesInPlan` (`Driver.cs:1448`). Cover it from a state that still reaches it, or say in the last message why none does. - Checked and found right: every new question and choice blocks, and `choose` no longer takes `meanwhile`. The answered planner goes again, and may ask a third time. Removing the round limit is a sound and simple answer to point 3, as every round waits on the person. `DecideAsync` is the only place in the engine that records a gate's decision, and it refuses approval while a question is open, naming the questions and the `salon answer` command. The build passes, and so do the 116 tests I selected from the question, reply, text and gate classes. With `look` on `planner-asks`, the opened task shows "Waiting on you", both choices with their recommended option, and review and approve not started. - Not verified: I did not see "Questions unanswered" on a served page, as no scene shows it; only a component test covers that label. I did not run the process tier. The documents under `docs/` are not held against the work, as the task says. | 266036 |  |
| implement | 2 | claude-sonnet-5-5 | passed: A planner's questions and choices now all hold the task before the plan's checks and review, and Approve is refused while one is open.  **What changed** - The planner's `choose` no longer offers `meanwhile`. Once everything is answered, the planner runs again with the answers, and may ask again. - Approving a task that writes a plan names the open questions and the `salon answer` command. The page shows "Questions unanswered" in place of Approve. - `questions.md`, `plan.md`, `review-plan.md`, `answers.md` and `asked.md` agree with this, and `no-more-questions.md` is deleted. `answers.md` and `asked.md` no longer say to put an unanswered question under "Open". - A new text, `went-on-past.md`, covers old logs with an open `proceedsMeanwhile` choice. The planner and reviewer are told that its "Open" entry is still required and is not a fault, so the review can't loop against the plan check. - Old logs are still read, and already-written "Open" entries are still handled. - The mock has a new scene, `planner-asks`. - The Desk's and plan owner's `choose` needed no change: I found only the one `choose` tool.  **Point 3: I removed the two-round limit.** Every round already waits for the person, who can answer or withdraw, and the budget still applies. Any limit would need somewhere to put the undecided matter.  **One thing to check:** an old task with an unanswered `proceedsMeanwhile` choice still runs its checks and review as before. It can't be approved until the choice is answered or withdrawn, because point 4 says "whatever path led there".  **Tests** - I added a test for when the reviewer gets the old-choice exception. - The "reply that is not in the plan" refusal is tested again, in `KeptReplyTests`: a reply kept just before approval reaches it. - My last broad selected run had one failure, a sentence in `asked.md` that was too long for the text rules. I fixed it and reran `TextRulesTests`, which passed. All other selected tests passed in that run. I did not run the whole suite or the process tier.  **Not verified** - I have not seen "Questions unanswered" on a served page, because no scene shows it; only a component test covers the label. The reviewer of the first attempt looked at `planner-asks` and saw the task waiting with its choices. - No test runs a real agent against the new texts.  **Words for the documents** (I may not write under `docs/`, and did not check what they say now) - **SAL-CN-7:** "A plan is checked, reviewed and approved only when every question and choice its planner put to the person is answered or withdrawn. The planner then runs again and records the answers under Decided. It may ask again, with no limit on rounds. "Open" holds only what is not the person's to decide. An elevated option is a recommendation, never a default. A choice an earlier salon went on past keeps its "Written on option" entry, and still blocks approval." - **Manual:** "A planning task waits until you have answered everything it asked: `salon answer <task> <question> <text>`, `--option <letter>` for a choice, or `--withdraw` to leave it to the planner. It cannot be approved while a question is open." - **`design.md`:** "Every question and fork of a planner blocks. `ProceedsMeanwhile` is read from earlier logs only. The gate refuses approval while a thread of a plan-writing task is open. Question rounds have no limit." | 79632 | f8de7a96 |
| check | 2 | driver | passed: checks passed | 0 |  |
| review | 2 | claude-opus-5-5 | passed: - Minor, does not block, but worth mending before or after approval: `src/Salon.Core/PromptBuilder.cs:504-507`. `WentOnPast` was inserted between `Threads` and its doc comment. `WentOnPast` now carries two `<summary>` elements and a `<param name="asker">` it does not have, and `Threads` (line 516) has no comment. Move lines 504-505 down to just above `Threads`. Nothing a user or agent meets is affected, and the build does not warn of it. - Earlier finding 1 is mended: `asked.md` no longer sends unanswered questions to "Open". It says that such a question has no entry there and that no part of the plan may rest on an answer not given, which agrees with `review-plan.md`. - Earlier finding 2 is mended: `answers.md` now tells the planner that an unanswered question still holds the work, not to ask it again, to give it no entry, and to leave out what depends on it. - Earlier finding 3 is mended: the new `went-on-past.md` goes to both the planner and the reviewer, only where the log holds an open choice that blocks nothing. It says that the `Written on option` entry the plan check asks for is not a fault, so the review and the check no longer contradict each other. `PlanWorkflowTests` covers both cases for the reviewer. That the planner is given it I read from the code only. - Earlier finding 4 is mended: `KeptReplyTests` now asserts the refusal "has a reply that is not in the plan" and its `salon decide ... revise` command, from a state that reaches that branch. - Read and found right in the whole change: a step that asked ends as asking while any blocking question lacks an answer from before its latest attempt, so a rerun after a time-out is held too. `DecideAsync` checks for open questions on every pass before it records an approval. Both places that show the gate on the page are given the open questions. Removing the round limit meets point 3, since each round waits on the person. - Checks I ran: `build` passed, and 210 selected tests passed, covering the question, reply, text, plan workflow, tool server and send-back classes. With `look` on `planner-asks`, the planning task is listed under "Waiting on you". Its badge there reads "Running"; I did not trace why, and did not open the task this time. - Not verified: "Questions unanswered" on a served page, as no scene shows it and only a component test covers it; the process tier; and how a real agent acts on the new texts. The words for SAL-CN-7, the manual and `design.md` are in the author's message and still have to be written into the documents. | 205304 |  |

## Texts that judged

- review attempt 2: role `32AC211DC710CBE4`, templates `30799FE711FB4A56`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 7,076 tests passed
- check attempt 2: `build` exited 0: passed
- check attempt 2: `test` exited 0: 7,078 tests passed

## Tool calls

- implement attempt 1: `delete` 1, `build` 2, `test` 3, `look` 2, 1 refused
- review attempt 1: `build` 1, `look` 4, `test` 1
- implement attempt 2: `test` 2
- review attempt 2: `build` 1, `test` 1, `look` 2

## Session compressions

- implement attempt 1: 1

## Loops

- review back to implement, iteration 1

## Friction

- broke off: implement attempt 1: `test` was stopped at a call's time
- refused: implement attempt 1: `look` refused once: "Give a view: the name of what the project is to serve."
- waited: 9 min in all to start or for the machine's resources
- review finding: review attempt 2: passed with findings: "- Minor, does not block, but worth mending before or after approval: `src/Salon.Core/PromptBuilder.cs:504-507`. `WentOnPast` was inserted between `Threads` and its doc comment. `WentOnPast` now carries two `<summary>` elements and a `<param name="asker">` it does not have, and `Threads` (line 516) has no comment. Move lines 504-505 down to just above `Threads`. Nothing a user or agent meets is affected, and the build does not warn of it. - Earlier finding 1 is mended: `asked.md` no longer sends unanswered questions to "Open". It says that such a question has no entry there and that no part of the plan may rest on an answer not given, which agrees with `review-plan.md`. - Earlier finding 2 is mended: `answers.md` now tells the planner that an unanswered question still holds the work, not to ask it again, to give it no entry, and to leave out what depends on it. - Earlier finding 3 is mended: the new `went-on-past.md` goes to both the planner and the reviewer, only where the log holds an open choice that blocks nothing. It says that the `Written on option` entry the plan check asks for is not a fault, so the review and the check no longer contradict each other. `PlanWorkflowTests` covers both cases for the reviewer. That the planner is given it I read from the code only. - Earlier finding 4 is mended: `KeptReplyTests` now asserts the refusal "has a reply that is not in the plan" and its `salon decide ... revise` command, from a state that reaches that branch. - Read and found right in the whole change: a step that asked ends as asking while any blocking question lacks an answer from before its latest attempt, so a rerun after a time-out is held too. `DecideAsync` checks for open questions on every pass before it records an approval. Both places that show the gate on the page are given the open questions. Removing the round limit meets point 3, since each round waits on the person. - Checks I ran: `build` passed, and 210 selected tests passed, covering the question, reply, text, plan workflow, tool server and send-back classes. With `look` on `planner-asks`, the planning task is listed under "Waiting on you". Its badge there reads "Running"; I did not trace why, and did not open the task this time. - Not verified: "Questions unanswered" on a served page, as no scene shows it and only a component test covers it; the process tier; and how a real agent acts on the new texts. The words for SAL-CN-7, the manual and `design.md` are in the author's message and still have to be written into the documents."

## Files reported changed

- `src/Salon.Core/Events.cs`
- `src/Salon.Core/PromptBuilder.cs`
- `src/Salon.Core/Questions.cs`
- `src/Salon.Core/TaskState.cs`
- `src/Salon.Core/TaskView.cs`
- `src/Salon.Core/Texts/answers.md`
- `src/Salon.Core/Texts/asked.md`
- `src/Salon.Core/Texts/plan.md`
- `src/Salon.Core/Texts/questions.md`
- `src/Salon.Core/Texts/review-plan.md`
- `src/Salon.Core/Texts/went-on-past.md`
- `src/Salon.Core/Validator.cs`
- `src/Salon.Core/Workflow.cs`
- `src/Salon.Engine/Driver.cs`
- `src/Salon.Engine/StepTools.cs`
- `src/Salon.Mock/MockTask.cs`
- `src/Salon.Mock/Scenes.cs`
- `src/Salon.Tools.Mcp/McpToolServer.cs`
- `src/Salon.UI/Components/DecideCommands.razor`
- `src/Salon.UI/Components/TaskDetail.razor`
- `src/Salon.UI/World/WorldColumn.razor`
- `tests/Salon.Core.Tests/PlanWorkflowTests.cs`
- `tests/Salon.Core.Tests/QuestionRoundTests.cs`
- `tests/Salon.Core.Tests/QuestionsTests.cs`
- `tests/Salon.Core.Tests/TextsTests.cs`
- `tests/Salon.Engine.Tests/KeptReplyTests.cs`
- `tests/Salon.Engine.Tests/PlanBehindLogTests.cs`
- `tests/Salon.Engine.Tests/PlanWorkflowTests.cs`
- `tests/Salon.Engine.Tests/QuestionAnswerTests.cs`
- `tests/Salon.Engine.Tests/QuestionToolTests.cs`
- `tests/Salon.Engine.Tests/QuestionWaitTests.cs`
- `tests/Salon.Engine.Tests/RecordedReplyTests.cs`
- `tests/Salon.Engine.Tests/SimulatedTestRepo.EarlierLogs.cs`
- `tests/Salon.Tools.Mcp.Tests/ServerTests.cs`
- `tests/Salon.UI.Tests/SendBackAndFindTests.cs`
