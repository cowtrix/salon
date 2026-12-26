---
task: 20261226-1208-reviewed
address: SAL-TK-914
workflow: reviewed
steps: SAL-PL-86f
stopped: reviewed
started: 2026-12-26T01:08:05Z
ended: 2026-12-26T01:39:09Z
branch: sal/tk-914
base: 4dba710c59a7fd9bbf6d75819564e312ce9416a5
tokens: 356805
by-model: claude-opus-5-6=97343, claude-sonnet-5-6=162119
budget: 0
---

# Task 20261226-1208-reviewed

## Task

> Where to start, with what was read there:
>
> - `src/Salon.Engine/SummaryWriter.cs`, `Write`: the table under "## Steps" lists `StepFinished` events only, so an attempt that was stopped while it ran has no row. The later parts are written with the private `Section`, which leaves out a section with no items. That is the way to copy: a task with no stopped attempt keeps the summary it has now.
> - `SummaryWriter.Process`, same file: it cuts the log to the part that a summary covers. A task declined after a stop is covered whole, with its `GivenUp`.
> - `src/Salon.Core/Events.cs`: `StepStarted`, `StepFinished`, `ProviderLimitReached`, `ProviderLimitResumed`, `TaskPaused`, `TaskResumed`. The comment on `ProviderLimitReached` says that the attempt has not finished and that a resume runs it again from where it began, as an interrupted one.
> - `src/Salon.Engine/Driver.cs`: the comments that hold "interrupted" show how an attempt cut off by a pause is left in progress and run again.
>
> What to watch:
>
> - The log can hold more than one `StepStarted` with the same step and attempt number, so the number alone may not tell a stopped run from the one that followed. Read in `Driver.cs` which number a rerun gets before you choose how to pair them.
> - A driver that dies writes no event of its own. The stopped run then shows only as a `StepStarted` with no `StepFinished` before the next start or the end of the log.
> - An attempt that finished and failed was not stopped.
> - "Took up again" means that the step went on where it stopped, and "began anew" means that it was run from its beginning. Say "took up again" only where the log shows it. Where nothing in the log can show it today, say so in your account. A later step, SAL-PL-86w, builds the going on. Do not build it here.
>
> The same log must still give the same text.
>
> Tests: copy the `Log` and `Summary` helpers of `tests/Salon.Engine.Tests/HumanMovesSummaryTests.cs`, which build a summary from a list of events. Cover a stop that was resumed, a stop that ended in a decline, a stop at the provider's limit, and a task with no stop.
>
> Done when each stopped attempt has a line that says what became of it, and "The task's summary and outcome" in `docs/salon/manual/architecture.md` lists that part.
>
> The step's line, as the user approved it: **A summary tells of a stopped step.** A task's summary says of each attempt that was stopped while the attempt ran whether a later attempt took the step up again, began the step anew, or did not come. The step reads `SummaryWriter` first and copies the way it lists attempts. The step adds what became of each stopped attempt to "The task's summary and outcome" of `docs/salon/manual/architecture.md`, which lists what `summary.md` holds. A test is to catch a task that was stopped and resumed, or declined, whose summary does not say what became of the stopped step.
>
> This is step SAL-PL-86f of the plan in docs/salon/plans/SAL-PL-86-recorded-friction-fixes.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-6 (high) | passed: A task's summary now has a "Stopped attempts" section. It gives a line for each run of an attempt that was stopped while it ran:  - `- implement attempt 1: began anew` - `- implement attempt 1: no later attempt came`  A task with no stopped attempt keeps the summary it had. An attempt that finished and failed, including one stopped at its time limit, is not listed. `architecture.md` describes the section, and I ticked `SAL-PL-86f`.  **"Took up again" never appears.** Nothing in the log can show it today, because every rerun starts from the commit where the attempt began. `SAL-PL-86w` would build the going on.  **Two files the plan does not list:** `src/Salon.Core/Events.cs` and `src/Salon.Engine/Driver.cs`. Declining a task while an attempt is running or cut off makes salon write a failed `StepFinished` for it, which looked like an ordinary failure. That event now carries a `Declined` mark, so the summary can list the attempt as stopped. A log written before this change has no mark, so a decline recorded there would not be listed.  The new tests are in `StoppedAttemptSummaryTests.cs`: a resumed stop, a stop at the provider's limit, a task with no stop, and a real decline through the driver. The tests I selected by name passed (260, none failed). I left the full first tier to the `check` step and did not run the process tier. | 162119 | e772a0a9 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-6 (high) | passed: - follow-up: "From the commit it began at" is not always so   docs/salon/manual/architecture.md, "The task's summary and outcome", and the comment on SummaryWriter.StoppedAttempts say that a rerun begins from the commit the stopped attempt began at. One path differs. An attempt is stopped, the resume escalates before the run (Escalated.BeforeRun, which leaves the phase InProgress), and the person brings the task up to date. TaskState then applies BroughtUpToDate by moving CurrentBaseCommit to the new head, and the planner reruns the attempt from there. The summary's own line, "began anew", stays true, so only the wording is loose. SAL-PL-86w changes this passage and could say "from its beginning". | 194686 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `BFAD72F19A2892B0`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 11,206 tests passed

## Tool calls

- implement attempt 1: `read_file` 15, `search_files` 14, `test` 1, `plan_step` 1, 1 refused
- review attempt 1: `read_file` 9, `search_files` 13, `test` 3

## Budget

- stopped at the budget of plan SAL-PL-86: 4730662 of 4300000 weighted tokens

## What the human did

- had the task go on after it stopped at the repository's limit, a Specialist's cap or its plan's budget

## Friction

- refused: implement attempt 1: `search_files` refused once: "Give up to 16 terms, before and after from 0 to 20, a positive limit and up to 200 characters for include."
- stopped: stopped at the budget of plan SAL-PL-86
- waited: the budget stop stood 4 min until it was acted on
- waited: 14 min in all to start or for the machine's resources
- review finding: review attempt 1: passed with findings: "- follow-up: "From the commit it began at" is not always so   docs/salon/manual/architecture.md, "The task's summary and outcome", and the comment on SummaryWriter.StoppedAttempts say that a rerun begins from the commit the stopped attempt began at. One path differs. An attempt is stopped, the resume escalates before the run (Escalated.BeforeRun, which leaves the phase InProgress), and the person brings the task up to date. TaskState then applies BroughtUpToDate by moving CurrentBaseCommit to the new head, and the planner reruns the attempt from there. The summary's own line, "began anew", stays true, so only the wording is loose. SAL-PL-86w changes this passage and could say "from its beginning"."

## Files reported changed

- `docs/salon/manual/architecture.md`
- `src/Salon.Core/Events.cs`
- `src/Salon.Engine/Driver.cs`
- `src/Salon.Engine/SummaryWriter.cs`
- `tests/Salon.Engine.Tests/StoppedAttemptSummaryTests.cs`
