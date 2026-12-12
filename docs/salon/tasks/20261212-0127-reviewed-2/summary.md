---
task: 20261212-0127-reviewed-2
address: SAL-TK-336
workflow: reviewed
steps: SAL-PL-28b
stopped: reviewed
started: 2026-12-11T14:27:48Z
ended: 2026-12-11T14:59:37Z
branch: sal/tk-336
base: f0c4dd426bc12bfeb2e333f959e5eeea5d2b03f9
tokens: 169463
by-model: claude-opus-5-5=25214, claude-sonnet-5-5=119035
budget: 0
---

# Task 20261212-0127-reviewed-2

## Task

> This is step b of plan SAL-PL-28 (`docs/salon/plans/SAL-PL-28-what-a-review-loop-is-told.md`): an author who runs again is to see what it said last time. Step a (a reviewer gets the author's result) is merged.
>
> Today `TaskState.Results` (`src/Salon.Core/TaskState.cs`) holds only the result of each step's last finished attempt, and an author sent back is given the result of the step that sent it back (`SentBack` in `src/Salon.Core/PromptBuilder.cs`), never its own, unless it sent itself back.
>
> Wanted in `TaskState`: for each step, every finished attempt in order, with its number, result, whether it passed, whether and why it gave no answer, and the commit it began at (`StepStarted.BaseCommit`). Build this from events already in the log, so that tasks begun before the change have it too; add no new event and no new event field. The endings that matter are on `StepFinished` (`src/Salon.Core/Events.cs`): `NoAnswer`, stopped at its time (`StoppedAtTime`, or `TimedOut` in older logs), `Blocked` (cannot be done) and `Asking`. Step c will read the same record to show a reviewer its earlier reviews, so keep it general, not author-only.
>
> Wanted in `PromptBuilder`: on attempt 2 or later, an author is given the result of its last attempt that gave an account, under the heading "Your account last time", fenced like other agent text, with these words, from a new template in `src/Salon.Core/Texts/`: "Your last message takes the place of that one. Make it stand whole: say all that holds of the work now, not only what changed."
>
> Which attempts give an account:
> - Not one that gave no answer, was stopped at its time or said the work cannot be done. Skip it and take the one before.
> - One that ended with a question (`Asking`) does count: its work is committed.
> - In an attempt that failed for a scope violation, `Result` is salon's reason and not the agent's words (`Violated` in `src/Salon.Engine/Driver.cs`; a `ScopeViolation` event for the same step and attempt precedes the `StepFinished`). Do not show that as the author's account.
>
> Where the author sent itself back (`SentBackBy` is its own id), the prompt already holds `Results[step]` under "Why the last attempt was sent back". If that is the same result as the account, hold it once only and still give the words. If they differ (the last attempt gave no account, an earlier one did), both are shown.
>
> Tests build the prompt from a `TaskState` for: a send-back by a reviewer, a send-back by the author itself (the result appears once, the words are there) and a last attempt stopped at its time. Cover too that attempt 1 gets nothing, and the skipped and counted endings above.
>
> `docs/salon/manual/workflows.md` and "A step's prompt" in `docs/salon/design.md` say what an author run again is given.
>
> Out of scope, as later steps do them: showing a reviewer its earlier reviews, and the file of changes since the last review.
>
> Done when the project builds, the tests pass and both documents say it.
>
> The step's line, as the user approved it: **An author is given its last account.** `TaskState` in `src/Salon.Core/TaskState.cs` keeps, for each step, every finished attempt in order, with the attempt's result, whether the attempt passed, whether and why the attempt gave no answer, and the commit the attempt began at. On attempt 2 or later, `src/Salon.Core/PromptBuilder.cs` gives an author the result of its last attempt that gave an account, under "Your account last time", with the words quoted under The author's choices, written in a template of `src/Salon.Core/Texts/`. Where the author sent itself back, the prompt holds the result once only, and still holds the words. Tests build the prompt from a `TaskState` for a send-back by a reviewer, a send-back by the author itself and a last attempt stopped at its time. `docs/salon/manual/workflows.md` and `docs/salon/design.md` say what an author run again is given.
>
> This is step SAL-PL-28b of the plan in docs/salon/plans/SAL-PL-28-what-a-review-loop-is-told.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: An author run again is now given its last account, under "Your account last time". The build passes, and so do the tests I could run, but not the whole first tier.  **What changed** - **The record:** `TaskState.AttemptHistory` keeps every finished attempt of each step: number, result, whether it passed, why it gave no account, whether it ended asking, and the commit it began at. It is built from events already logged, so older tasks have it too. - **No account:** an attempt gives none if it got no answer, was stopped at its time (including older logs), said the work cannot be done, or broke its write scope. One that ended with a question counts. - **The prompt:** from attempt 2, an author sees that account with your words, which are in the new template `Texts/last-account.md`. - **Sent itself back:** where the result is already under "Why the last attempt was sent back", it isn't repeated. The section says "It is the result above, under why the last attempt was sent back.", then gives the words. That pointer sentence is my addition. - **Documents:** `docs/salon/manual/workflows.md` and `docs/salon/design.md` say what an author run again is given. Step b of the plan is ticked.  **Tests** - `PromptTests` and `TextRulesTests` passed (81 tests). - A narrower run of the intervening, conflict, friction and architecture tests passed (8 tests, fewer than I expected from those classes). - I updated the expected prompt in two existing tests, which now include the new section.  **Not verified** - I did not get a full run of the Core, engine or eval tests. Selecting tests by name also pulls in the slow process tests, so both wider runs were stopped at 10 minutes. Salon's check will run the first tier. | 119035 | 6116e4bd |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | passed: - No blocking findings. The change builds the history from events already in the log and adds no new event or field. `StepFinished` adds a `FinishedAttempt` to `TaskState.AttemptHistory` with its number, result, whether it passed, why it gave no account (`NoAccount`), whether it ended asking, and the commit it began at (`CurrentBaseCommit` from `StepStarted`). The record is not tied to authors, so step c can read it for a reviewer's earlier reviews. - Endings are classified as the task asks. `Blocked`, `StoppedAtTime`, `TimedOut` (older logs) and `NoAnswer` each mean no account. A scope violation is caught by a private `Violating` flag: the `ScopeViolation` event sets it, and the `StepFinished` that follows it in `Driver.Violated` (src/Salon.Engine/Driver.cs:2601-2605) reads it. `StepStarted` and `StepFinished` clear it. An attempt that ended `Asking` counts. - `PromptBuilder.LastAccount` (src/Salon.Core/PromptBuilder.cs:453-467) runs only on attempt 2 or later. It gives the last attempt that has an account under "Your account last time", fenced, followed by the new template `Texts/last-account.md`, whose words are exactly those asked for. When the author sent itself back and `Results[step]` is that same text, the result is not printed again and the words still are. When they differ, both are shown. - Tests: a reviewer's send-back, now in two existing prompt tests; the author's own send-back, where the result appears once and the words are there; a last attempt stopped at its time, where both are shown; attempt 1 gets nothing; a theory with one row per ending, skipped or counted, whose expected values come from the brief; and the history keeping each attempt with its base commit. None of them would pass without the change. - `docs/salon/manual/workflows.md` and "A step's prompt" in `docs/salon/design.md` both say what an author run again is given. Step b is ticked in the plan's document, and it is built whole. - Minor, not blocking: when the account is not repeated, a short sentence takes its place in code ('It is the result above, under why the last attempt was sent back.'), not in a template. The project allows short passages in code. The `StoppedAtTime` member of `NoAccount` has no doc comment of its own, unlike the members around it. - Not verified here: I did not rerun the tests myself. I relied on the reported check results: build passed and 7,871 first-tier tests passed. | 50428 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `2BDECB6EA5400FF8`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 7,871 tests passed

## Tool calls

- implement attempt 1: `build` 1, `test` 4, `report` 1, `plan_step` 1

## Friction

- broke off: implement attempt 1: `test` was stopped at a call's time
- broke off: implement attempt 1: `test` was stopped at a call's time
- review finding: review attempt 1: passed with findings: "- No blocking findings. The change builds the history from events already in the log and adds no new event or field. `StepFinished` adds a `FinishedAttempt` to `TaskState.AttemptHistory` with its number, result, whether it passed, why it gave no account (`NoAccount`), whether it ended asking, and the commit it began at (`CurrentBaseCommit` from `StepStarted`). The record is not tied to authors, so step c can read it for a reviewer's earlier reviews. - Endings are classified as the task asks. `Blocked`, `StoppedAtTime`, `TimedOut` (older logs) and `NoAnswer` each mean no account. A scope violation is caught by a private `Violating` flag: the `ScopeViolation` event sets it, and the `StepFinished` that follows it in `Driver.Violated` (src/Salon.Engine/Driver.cs:2601-2605) reads it. `StepStarted` and `StepFinished` clear it. An attempt that ended `Asking` counts. - `PromptBuilder.LastAccount` (src/Salon.Core/PromptBuilder.cs:453-467) runs only on attempt 2 or later. It gives the last attempt that has an account under "Your account last time", fenced, followed by the new template `Texts/last-account.md`, whose words are exactly those asked for. When the author sent itself back and `Results[step]` is that same text, the result is not printed again and the words still are. When they differ, both are shown. - Tests: a reviewer's send-back, now in two existing prompt tests; the author's own send-back, where the result appears once and the words are there; a last attempt stopped at its time, where both are shown; attempt 1 gets nothing; a theory with one row per ending, skipped or counted, whose expected values come from the brief; and the history keeping each attempt with its base commit. None of them would pass without the change. - `docs/salon/manual/workflows.md` and "A step's prompt" in `docs/salon/design.md` both say what an author run again is given. Step b is ticked in the plan's document, and it is built whole. - Minor, not blocking: when the account is not repeated, a short sentence takes its place in code ('It is the result above, under why the last attempt was sent back.'), not in a template. The project allows short passages in code. The `StoppedAtTime` member of `NoAccount` has no doc comment of its own, unlike the members around it. - Not verified here: I did not rerun the tests myself. I relied on the reported check results: build passed and 7,871 first-tier tests passed."

Said by agents, in their own words:

- implement attempt 1:
  > `test` with `select` drops the tier filter, so selecting "Salon.Core.Tests" or Engine test classes also ran process tests (e.g. GitSourceControlTests) and was stopped at 10 minutes, twice: about 21 of the step's 30 minutes. Keeping the tier filter with `select`, or saying so in the tool's text, would have spared it.

## Files reported changed

- `docs/salon/design.md`
- `docs/salon/manual/workflows.md`
- `src/Salon.Core/PromptBuilder.cs`
- `src/Salon.Core/TaskState.cs`
- `src/Salon.Core/Texts/last-account.md`
- `tests/Salon.Core.Tests/PromptTests.cs`
