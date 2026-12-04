---
task: 20261204-1957-reviewed-2
address: SAL-TK-192
workflow: reviewed
steps: SAL-PL-14d
stopped: reviewed
started: 2026-12-04T08:57:37Z
ended: 2026-12-04T09:06:05Z
branch: sal/tk-192
base: 7298ce8468b29af60c69927600cee108469cd57b
tokens: 183500
by-model: claude-opus-5-5=32674, claude-sonnet-5-5=118152
budget: 0
---

# Task 20261204-1957-reviewed-2

## Task

> You are building step d of plan SAL-PL-14, `docs/salon/plans/SAL-PL-14-answered-choices-recorded-by-code.md`. Read it first, above all "What is there already" and "The words". The step's line, added with this brief, is what is to be built; the notes below help you build it and ask for nothing beyond it.
>
> Why: the `plans` check now holds a planning task's document to its questions, in a fixed form (`src/Salon.Core/PlanQuestions.cs`, built already). The planner and the reviewer must be told that form. Salon itself moving an entry on a reply is step c, which may be under way beside you; do not build it, and keep out of `Driver.cs`.
>
> Where to look:
> - `src/Salon.Engine/StepTools.cs`, `Put`: its answer to `ask` and `choose` ("Put to the person as question/choice <n>. ...") is to name the number and the task's address and give the entry's heading, `**Question N of SAL-TK-n: <title>.**` or `**Choice N of …**`, with "Written on option <letter>." (the elevated letter) for a choice put with `meanwhile`. A blocking choice and a question get no "Written on". See how `StepTools` is constructed and what it already knows of the task (its plan document handling uses the task's address) for where the address comes from. Keep what `PlanQuestions` reads and what you tell the planner in agreement: a test that reads an entry built from the answer's heading with `PlanQuestions.Read` is a good way to hold that.
> - `src/Salon.Core/Texts/plan.md`: add the paragraph quoted under "The words" after the bullet on "Open", literally.
> - `src/Salon.Core/Texts/answers.md`: replace the two sentences beginning "Write each answer" and "Where the person took" with the words quoted under "The words", literally; keep the rest.
> - `src/Salon.Core/Texts/asked.md` and `review-plan.md`: say that an answered question may have been put under "Decided" by salon from the log. Such an entry reads as `PlanQuestions.Move` writes it: option, person, date, the option's label and what it leads to. `review-plan.md` has the reviewer hold such an entry to the log (the threads in `asked.md`) and not fail it for quoting no words of the person's; its bullet on "Decided" currently demands their words.
> - `src/Salon.Core/PromptBuilder.cs` shows where these texts are used (read only).
>
> Tests: in `tests/Salon.Core.Tests` and `tests/Salon.Engine.Tests` (see `QuestionToolTests`), holding the words and the tool's answer for a question, a blocking choice and a choice put with `meanwhile`. Search for existing tests that assert the old texts or answer. Done when the build is clean and all tests pass.
>
> The step's line, as the user approved it: **The planner is told.** It is told the form. The answer `StepTools.Put` gives to `ask` and `choose` names the question's number and the task's address and gives the heading of the entry, with "Written on option <letter>." for a choice put with `meanwhile`. `plan.md` and `answers.md` hold the words under "The words". `asked.md` and `review-plan.md` say that an answered question may have been put under "Decided" by salon from the log, and `review-plan.md` has such an entry held to the log and not failed for quoting no words of the person's. Changes `src/Salon.Engine/StepTools.cs` and `src/Salon.Core/Texts/plan.md`, `answers.md`, `asked.md` and `review-plan.md`. Tests in `Salon.Core.Tests` and `Salon.Engine.Tests` hold the words and the tool's answer for a question, a blocking choice and a choice put with `meanwhile`.
>
> This is step SAL-PL-14d of the plan in docs/salon/plans/SAL-PL-14-answered-choices-recorded-by-code.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: I built step SAL-PL-14d and ticked it. The build is clean. The tests I selected by name all passed, 210 in total; I did not run the whole suite, which salon's checks do next.  **What changed** - **The tool's answer** (`src/Salon.Engine/StepTools.cs`): the reply to `ask` and `choose` now reads, for example, "Put to the person as choice 5 of SAL-TK-3. Its entry in the plan is headed `**Choice 5 of SAL-TK-3: <title>.** Written on option b.`, with a title of your own. …". "Written on" appears only for a choice put with `meanwhile`. - **Where the address comes from:** `StepTools` reads it from the task's `task.json`, so `Driver.cs` is untouched. A task with no address, or an unreadable file, gets the old short answer. - **Texts:** `plan.md` and `answers.md` hold the words under "The words", each paragraph on one line as those files are written. In `plan.md` the new paragraph is indented under the "Open" bullet so the list stays whole. `asked.md` and `review-plan.md` say salon may have put an answered question under "Decided" from the log. `review-plan.md` has the reviewer hold such an entry to the log and not fail it for quoting no words of the person's. - **One change outside the step's file list:** I made `PlanQuestions.Heading` public, so the tool's answer and the entries salon writes build the heading the same way.  **Tests** - A new test in `QuestionToolTests` checks the answer for a question, a blocking choice and a choice put with `meanwhile`. It also reads an entry built from each heading with `PlanQuestions.Read`. - A new test in `PlanWorkflowTests` holds the new words. - I updated one assertion in `QuestionRoundTests` that quoted the old sentence in `answers.md`.  I added no package or project references. | 118152 | d39e4b86 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | passed: - No defects found. The change builds step SAL-PL-14d in full, and ticking it is correct. - `StepTools.Put` (`src/Salon.Engine/StepTools.cs:897-925`) now names the question's number and the task's address. It also gives the entry's heading using `PlanQuestions.Heading`, the same code that `PlanQuestions.Read` takes, so the two cannot drift apart. It adds ` Written on option <letter>.` only for a `ChoicesOffered` with `ProceedsMeanwhile` and an elevated option; a question and a blocking choice get none. - The task's address comes from `task.json`, read through `Driver.TasksDirectory` in the same way as `Driver.cs:188`. The brief kept the author out of `Driver.cs`, and the step's `PlanDocumentChange.Task` is null for a planning task, so this is a reasonable source. Where the address cannot be read, the answer falls back to the old wording with no address and no heading. - `plan.md` and `answers.md` match the quoted words under "The words" exactly. The rest of `answers.md` is kept. `asked.md` and `review-plan.md` now say that salon may have put an answered question under "Decided" from the log, and show the form `PlanQuestions.Move` writes. `review-plan.md` has the reviewer hold such an entry to the log and not fail it for quoting none of the person's words. - Small change outside the listed files: `PlanQuestions.Heading` in `src/Salon.Core/PlanQuestions.cs` was made public so `StepTools` can reuse it. It is inside the plan's territory and avoids a second copy of the heading format. It deserves a mention but is not a defect. - Tests: `QuestionToolTests` has a theory that checks the tool's exact answer for a question, a blocking choice and a meanwhile choice. It also builds an "Open" entry from that heading and reads it back with `PlanQuestions.Read`, checking the address, number, title and `WrittenOn`. `PlanWorkflowTests` checks the new words in all four texts, and the old assertion in `QuestionRoundTests` was updated. I ran these three classes by name: 53 tests passed. Salon's checks had already passed: the build exited with 0 and 6,926 tests passed. - Not verified: the answer against a real repository's `task.json`. Only the simulated repository's was exercised. | 65348 |  |

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 6,926 tests passed

## Tool calls

- implement attempt 1: `build` 1, `test` 2, `plan_step` 1
- review attempt 1: `test` 1

## Files reported changed

- `src/Salon.Core/PlanQuestions.cs`
- `src/Salon.Core/Texts/answers.md`
- `src/Salon.Core/Texts/asked.md`
- `src/Salon.Core/Texts/plan.md`
- `src/Salon.Core/Texts/review-plan.md`
- `src/Salon.Engine/StepTools.cs`
- `tests/Salon.Core.Tests/PlanWorkflowTests.cs`
- `tests/Salon.Core.Tests/QuestionRoundTests.cs`
- `tests/Salon.Engine.Tests/QuestionToolTests.cs`
