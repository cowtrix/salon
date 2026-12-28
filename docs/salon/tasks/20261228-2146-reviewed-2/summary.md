---
task: 20261228-2146-reviewed-2
address: SAL-TK-1104
workflow: reviewed
steps: SAL-PL-85m
stopped: reviewed
started: 2026-12-28T10:46:28Z
ended: 2026-12-28T11:03:02Z
branch: sal/tk-1104
base: 3acb7a131f16efb68c29fefa98a99282d8d0ed7a
tokens: 553203
by-model: claude-opus-5-6=147575, claude-sonnet-5-6=258053
budget: 0
---

# Task 20261228-2146-reviewed-2

## Task

> `fresh`, `kept` and `compressed` are built. This step adds `trial`, which gives each task one of the three, and measures them apart. The plan's "The author's choices" gives the reasons.
>
> **Start here**
> - `src/Salon.Core/StepSessions.cs` (`Keeps`, `Compresses`, `CompressionLine`), and `KeepsAuthorSessions` and `CompressesAuthorSessions` in `src/Salon.Core/SalonConfig.cs`. These two answer for the whole repository; under `trial` the task's arm must answer. The draw belongs in `StepSessions.cs`. `SalonJson.cs` refuses `trial` today.
> - `src/Salon.Engine/Driver.cs`: `RunStepAsync` appends `StepStarted` and asks `Compresses`; `NextSession` returns at once where the setting keeps no session, so a fresh attempt records no `Session`.
> - `src/Salon.Core/Events.cs`: `StepStarted.Session` is the shape for a field left out of the log when null. `UsageReported.Compression` marks a compression's report. `GateSentBack.ForReplies` marks salon's own send-back.
> - `src/Salon.Core/AttemptMeasure.cs`: `Measure`, `AttemptGroupFigures.Of`, and `AttemptFigures.Of`, which already takes any set of attempts. `src/Salon.Cli/MeasureCommand.cs`: `RunAttempts`, `Attempted`, `Group`, `AttemptDefinitions`.
> - `src/Salon.Core/Planner.cs`, the default case (from line 84): when a loop's limit is used up. `TaskState.LoopCounts` and `TaskState.ReviewsBy` show how a log's loops and reviews are counted.
>
> **Settled: the arm**
> - Draw with a hash that gives the same answer in every process and build; `string.GetHashCode` does not. Every author step and attempt of a task has the task's arm.
> - Under `trial`, record the arm on every author attempt, also in the fresh arm and where the provider cannot resume. Under any other setting leave the field out.
> - The fresh arm runs exactly as `fresh` does, the kept arm as `kept`, the compressed arm as `compressed`.
> - The measure reads the recorded arm and never draws it again. An attempt that records none is in no arm.
>
> **Settled: the figures**
> - Sent back means by a loop or at a gate. It is not salon's own send-back (`ForReplies`), an answered question, a time-out, a retry or a conflict. This is the rule behind `AuthorSession.SentBack`, but read it from the events: the fresh arm has no `AuthorSession`. `Repeat` is wider, and keeps its meaning in the figures there are now.
> - Over the line: a sent-back attempt whose attempt before ended at or over `StepSessions.CompressionLine` (`SessionBefore`). Count it in every arm, so that the arms can be compared.
> - Compression calls are the attempt's `UsageReported` with `Compression`, not its `SessionCompressed`, which a provider's own compression makes too. Their tokens and time are already in the attempt's `Usage` and `Time`. Keep that, and test it.
> - Next review: the first review of the step that gave a verdict after the attempt and before the step's next one. An attempt with none, such as one a check sent back, is left out of the share, and the number of those is shown.
> - Reached its loop's limit: the task escalated because the loop that goes back to the step was used up. A decline, a blocked step, a check's fault, a failure of the base and a time-out are not that. Count a step once.
> - Repeated findings: titles in the last `ReportSent` of a review's attempt that the same review step's attempt before also gave.
> - Cost, minutes, passes and compression calls are of the arm's sent-back attempts. Dates, builds and unfinished attempts are treated as in the rest of `--attempts`. Show the number behind each median and share, and show an unknown figure as unknown, not as 0.
>
> **Tests**
> - `tests/Salon.Core.Tests/AttemptMeasureTests.cs`: copy its `Log` builder and `Figures`, and extend the builder with the arm, a review and a send-back.
> - `tests/Salon.Core.Tests/StepSessionsTests.cs`: the theories on `Keeps` and `Compresses`. `A_setting_salon_does_not_act_on_is_refused` still lists `trial`.
> - `tests/Salon.Engine.Tests/CompressedSessionTests.cs` for the driver under `trial` (its `SendBack` and `Provider`), and `MeasureCommandTests.cs` beside it for what is printed (`Section`, `Measured`).
>
> **Manual**
> - `commands.md`, "Measuring repeat attempts". `architecture.md`, "An author that goes on", which names the setting's values. `docs/salon/README.md`: the row for `manual/turn-cost-baseline.md` is the shape to copy.
> - `session-trial.md` is new. Word the heading "What the trial showed" exactly so, as a later gate quotes it, and write nothing under it.
>
> The step's line, as the user approved it: **Trial arms, measured apart.** With `authorSessions` set to `trial`, salon draws each task's arm (fresh, kept or compressed) from the task's id, a third to each, and each author attempt records its arm in its `StepStarted`, which `Driver.cs` fills. `salon measure --attempts` gives for each arm: the builds, sent-back attempts, those that went on in a session, those over the line, cost as SAL-PL-85c counts it and weighted tokens beside it, compression calls, median minutes with the compression included, the share whose next review passed, steps that reached their loop's limit, and findings whose title repeats one of the review before, which undercounts repeats. An attempt is counted in its task's arm even where it began fresh. Tests catch an attempt counted in another arm, a task whose attempts are spread over arms and a compression call left out of its arm's cost. `commands.md` says the figures and `architecture.md` the setting's value. The step makes `docs/salon/manual/session-trial.md`, which says the arms and how they are measured and has an empty heading "What the trial showed", and gives the file a row under "The manual" in `docs/salon/README.md`.
>
> This is step SAL-PL-85m of the plan in docs/salon/plans/SAL-PL-85-persistent-implementers.md.
>
> The choices this step waits on, each with the person's answer:
>
> - SAL-PL-85f: **Compression line.** From what session size is a sent-back author's session compressed before it goes on? The figures of SAL-PL-85e give the share of sent-back sessions at or over each size offered.
>   Answer: option d, "150,000 tokens"
>
> Your work may need a choice of the plan that you were not given here. Do not guess it: stop, and say which choice is missing.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-6 (high) | passed: SAL-PL-85m is built whole and ticked. The last build passed, and so did the selected UI, core and engine tests (180 in all). I didn't run the full suite or the slower `process` tests.  **What it does** - `authorSessions` now accepts `trial`. Each task's arm comes from a SHA-256 of its id, so every build draws the same one. - Every author attempt records its arm in `StepStarted`, including in the fresh arm and where the provider can't resume a session. - `salon measure --attempts` now prints the figures for each arm. - `commands.md` and `architecture.md` describe this, `session-trial.md` is new with "What the trial showed" left empty, and the README has its row.  **How to read the figures** - Loop limits reached and repeated findings cover all of an arm's finished attempts. The other sent-back figures cover only its sent-back attempts. - A share with nothing to divide by prints `n/a`, as the command already does. A median of nothing prints `unknown`.  **Changes outside the plan's file list** - `src/Salon.Core/SalonConfig.cs`: says whether the repository is on `trial`. - `src/Salon.Core/Planner.cs`: the wording of the loop-limit escalation is now shared with the measure, which finds those escalations by it. The text is the same. - `tests/Salon.Engine.Tests/CompressedSessionTests.cs` and `MeasureCommandTests.cs`: the task named them for the driver and output tests.  I also changed one existing test: `trial` is no longer a refused setting, so that case now checks `Trial` and `Kept`.  **Not verified:** no trial was run, and I didn't run the new measure on the repository's real logs. The first real output will come with SAL-PL-85p. | 258053 | d390370a |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-6 (high) | passed: - unverified: `measure --attempts` not run on this repository's logs   No tool here runs the command. Run `salon measure --attempts` from this build in the main checkout. Before `authorSessions` is `trial`, expect the figures for first and repeat attempts as the installed build gives them, then the line `Trial arms: no attempt records one.` After some tasks under `trial`, expect three arms whose attempts, with the number in no arm, add up to the finished attempts. - follow-up: No test of a review without a verdict or a lost session   In `src/Salon.Core/AttemptMeasure.cs`, `GaveVerdict` passes over a review that was blocked, asked, timed out, gave no answer or broke its scope, and `WentOn` leaves out a start with a `StepSessionLost`. Reading shows both are right, but every review the `Log` builder of `AttemptMeasureTests` makes gives a verdict, and no log there holds a lost session. If either condition were dropped, all tests would still pass and the pass share or the count of sessions gone on in would be wrong. Two cases would hold them: a review that timed out followed by one that passed, before the author's next attempt (1 reviewed, 1 passed), and a sent-back attempt with `WentOn` true and a `StepSessionLost` (0 went on). - follow-up: A review restarted after a scope violation is not counted   `GaveVerdict` in `AttemptMeasure.cs` rejects a finish where any `ScopeViolation` has the same step and attempt number. `TaskState` clears `Violating` at each `StepStarted`, because an attempt cut off after its violation was recorded runs again under the same number. So where the driver dies between a review's violation and its finish, and the rerun gives a proper verdict, `ReviewsBy` counts the review and the measure does not, though its comment says the two count alike. It needs a crash in that short window, and the attempt is then shown as left out for no review. Looking only at violations after the review's last start would mend it. - follow-up: Examples of `--attempts` now sit under "The trial arms"   In `docs/salon/manual/commands.md` the new heading `### The trial arms` was put before the example commands and the table of refusals. Both are about the whole of `salon measure --attempts`, and now read as part of the arms' section. Moving the subsection below the line that ends "A refusal ends with exit code 1." would put them back under "Measuring repeat attempts". | 295150 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `FF0C2B128DD70566`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 12,575 tests passed

## Tool calls

- implement attempt 1: `read_file` 25, `search_files` 21, `build` 3, `test` 3, `plan_step` 1
- review attempt 1: `read_file` 18, `search_files` 9, `test` 1, 1 refused

## Session compressions

- implement attempt 1: 1

## Friction

- refused: review attempt 1: `read_file` refused once: "whole does not go with line and lines. Choose part (optionally whole), line with lines, or after or offset with count."
- review finding: review attempt 1: passed with findings: "- unverified: `measure --attempts` not run on this repository's logs   No tool here runs the command. Run `salon measure --attempts` from this build in the main checkout. Before `authorSessions` is `trial`, expect the figures for first and repeat attempts as the installed build gives them, then the line `Trial arms: no attempt records one.` After some tasks under `trial`, expect three arms whose attempts, with the number in no arm, add up to the finished attempts. - follow-up: No test of a review without a verdict or a lost session   In `src/Salon.Core/AttemptMeasure.cs`, `GaveVerdict` passes over a review that was blocked, asked, timed out, gave no answer or broke its scope, and `WentOn` leaves out a start with a `StepSessionLost`. Reading shows both are right, but every review the `Log` builder of `AttemptMeasureTests` makes gives a verdict, and no log there holds a lost session. If either condition were dropped, all tests would still pass and the pass share or the count of sessions gone on in would be wrong. Two cases would hold them: a review that timed out followed by one that passed, before the author's next attempt (1 reviewed, 1 passed), and a sent-back attempt with `WentOn` true and a `StepSessionLost` (0 went on). - follow-up: A review restarted after a scope violation is not counted   `GaveVerdict` in `AttemptMeasure.cs` rejects a finish where any `ScopeViolation` has the same step and attempt number. `TaskState` clears `Violating` at each `StepStarted`, because an attempt cut off after its violation was recorded runs again under the same number. So where the driver dies between a review's violation and its finish, and the rerun gives a proper verdict, `ReviewsBy` counts the review and the measure does not, though its comment says the two count alike. It needs a crash in that short window, and the attempt is then shown as left out for no review. Looking only at violations after the review's last start would mend it. - follow-up: Examples of `--attempts` now sit under "The trial arms"   In `docs/salon/manual/commands.md` the new heading `### The trial arms` was put before the example commands and the table of refusals. Both are about the whole of `salon measure --attempts`, and now read as part of the arms' section. Moving the subsection below the line that ends "A refusal ends with exit code 1." would put them back under "Measuring repeat attempts"."

## Files reported changed

- `docs/salon/README.md`
- `docs/salon/manual/architecture.md`
- `docs/salon/manual/commands.md`
- `docs/salon/manual/session-trial.md`
- `src/Salon.Cli/MeasureCommand.cs`
- `src/Salon.Core/AttemptMeasure.cs`
- `src/Salon.Core/Events.cs`
- `src/Salon.Core/Planner.cs`
- `src/Salon.Core/SalonConfig.cs`
- `src/Salon.Core/SalonJson.cs`
- `src/Salon.Core/StepSessions.cs`
- `src/Salon.Engine/Driver.cs`
- `tests/Salon.Core.Tests/AttemptMeasureTests.cs`
- `tests/Salon.Core.Tests/StepSessionsTests.cs`
- `tests/Salon.Engine.Tests/CompressedSessionTests.cs`
- `tests/Salon.Engine.Tests/MeasureCommandTests.cs`
