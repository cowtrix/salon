---
task: 20261205-0422-reviewed
address: SAL-TK-212
workflow: reviewed
steps: SAL-PL-18m
stopped: reviewed
started: 2026-12-04T17:22:04Z
ended: 2026-12-04T17:32:50Z
branch: sal/tk-212
base: a978c978790db3a4c098eb52a0cd6fefebe0940f
tokens: 216615
by-model: claude-opus-5-5=33902, claude-sonnet-5-5=148811
budget: 0
---

# Task 20261205-0422-reviewed

## Task

> Build your step as its line says. The line is the requirement; this is where to look. Read in the plan's branch, nothing run; line numbers are approximate. The choice behind it is in the plan's document under "Decided", the usage limit point (read only): the person chose that the server resumes the task, "the work was already approved, and waiting costs nothing".
>
> ## What there is
> - A step ended by the provider's limit appends `ProviderLimitReached` (`src/Salon.Core/Events.cs` ~584; `Until` is the reset time, null where unread), written in `src/Salon.Engine/Driver.cs` ~2244. `TaskState.cs` ~306 sets only `Outcome = ProviderLimit` and, as far as a search showed, keeps no reset time. `TaskView.cs` ~486 keeps it as `ProviderStop`, cleared on resume.
> - `Driver.ResumeAsync` (~358-397) holds the task, appends `ProviderLimitResumed` for a task in that outcome that is neither finished nor given up, and runs on. It allows a resume before the reset.
> - `src/Salon.Engine/RetryWaits.cs` is the pattern for the reader: it reads the logs only, incrementally, rereads a replaced log, and skips a log it cannot read without stopping the others.
> - `src/Salon.Host/PlanRunner.cs`: `RunOnceAsync` calls `FollowAsync` for every listed repository (~86-88, ~172-217). A failed ask is remembered in `_unfollowed` and left for `PlanScheduler.Patience`, by the made clock `_time`. `IPlanCommands.ResumeTaskAsync` (~33) is implemented in `src/Salon.Cli/MachineCommands.cs` ~49.
>
> ## Cases
> - `RetryWaits` skips tasks of a plan (`Plan: null`) because those retries are the owner's. The line here makes no such exception: a task stopped at the limit is due whether or not it belongs to a plan, and whether or not the repository has an approved plan or owners.
> - Not due: no reset time, reset time not yet reached, task finished or given up, task already resumed.
> - The reset time that counts is that of the latest stop. After resume and a second stop, only the new time counts; a second stop with no time waits for the person, whatever the first one said.
> - The server looks every 5 seconds, and the log may not yet show the resume, or the resume may be refused or throw (the task held by another process, say). Do not ask again at once for the same stop: leave it for a while as a failed wait is left, log why, and let no failure keep other tasks or repositories from their turn. A new stop is a new thing to ask for, not held back by the memory of the earlier one.
> - A reset time already past when the stop is written would have the task resumed at once, and again after each such stop. The Claude Code adapter reads a time of day as the next such time (`ClaudeStream.cs`, `NextReset`), but check whether another path can give a past time, and say in your last message what you found and did.
>
> ## Documents and tests
> - `docs/salon/design.md`, "The provider's usage limit" (~714-729), says "Nothing resumes the task by itself." Say what is now true, including that it is the server that resumes, and the case with no known time. The bullet on an owner's or Desk's turn is not part of this step.
> - Look at comments and summaries your change makes false (`PlanRunner`'s class summary, `ProviderLimitResumed`'s "The human had a task stopped at the provider's limit go on" and what its `By` then records). If a text shown to the person becomes false, say which in your last message; the line asks for no new wording or screens.
> - Engine tests: see `tests/Salon.Engine.Tests/RetryWaitTests.cs` for how logs and a clock are made. Host tests: `tests/Salon.Host.Tests/PlanRunnerTests.cs` has a `Clock`. `FakeProvider` can end a step at the limit with a `ResetsAt`.
>
> DONE: the line holds, design.md says so, tests with a made clock cover due, not yet due, no time, a second stop, and a refused ask, and the existing tests pass. Change nothing outside `src/**`, `tests/**` and `docs/salon/design.md`.
>
> The step's line, as the user approved it: **Resume after the limit resets.** The server resumes a task stopped at the provider's limit once the known reset time has passed, as chosen for the usage limit point under "Decided". A reader in `src/Salon.Engine`, beside `RetryWaits.cs`, says from the tasks' logs which are due. `PlanRunner.cs` in `src/Salon.Host` asks for each through `IPlanCommands.ResumeTaskAsync`, which already starts `salon resume` in a process of its own. The host starts nothing itself. A task with no known reset time waits for the person. A task that stops again waits for the new time. `design.md` says so. Tests in `Salon.Engine.Tests` and `Salon.Host.Tests` use a made clock.
>
> This is step SAL-PL-18m of the plan in docs/salon/plans/SAL-PL-18-loose-faults.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: The server now resumes a task stopped at the provider's usage limit once the reset time of its latest stop has passed, whether or not the task belongs to a plan. I ticked `SAL-PL-18m`.  ## What changed - **Reader:** `src/Salon.Engine/LimitResets.cs` reads the logs and lists the tasks that are due. A task with no known reset time, one not yet due, and one finished, given up or already resumed are all left alone. - **Shared log reading:** the incremental reading that `RetryWaits` did now lives in `TaskStates.cs`, and both readers use it. `TaskState` now keeps the latest stop as `ProviderStop`. - **Server:** `PlanRunner` asks for each due task through `IPlanCommands.ResumeTaskAsync`. After any ask, successful or not, the same stop is left for 5 minutes (`PlanScheduler.Patience`). A refusal or exception is logged and holds up no other task. A new stop is asked for on its own time. - **Docs and comments:** I updated `design.md`, the `PlanRunner` summary, the `ProviderLimitResumed` comments, and two comments in `Planner.cs` and `WorldView.cs` that said only the person moves such a task on.  ## Reset times already past - **What I found:** I saw no production path that gives a materially past time. Only `Driver` writes `ProviderLimitReached`, and the Claude Code adapter's `NextReset` always picks a time later than the moment it reads the line, including around clock changes (judged from the code). The time could be slightly past if the reset fell in the brief gap between reading the line and writing the stop. The fake provider and the mock can give any time. - **What I did:** I added a guard that the step line did not ask for. If the reset had already passed when the stop was written, the task is resumed no sooner than 5 minutes after the stop (`LimitResets.PastReset`). This stops a faulty provider time from rerunning the step over and over.  ## Things to know - `ProviderLimitResumed.By` records the repository's user name even when the server resumed the task, so the log does not show which of the two did it. - No text shown to the person became false. The CLI's "Once it may be used again: salon resume …" and the Desk's "waiting to be resumed once it may be used again" don't mention that the server will do it. The page still shows such a task as waiting on the person, including when the server will resume it.  ## Tests - I added `LimitResetTests` in `Salon.Engine.Tests`, using a made clock. It covers due, not yet due, no time, a second stop, an ask that is done, refused or throws, resumed, given up, a plan's task, and a past reset. A finished task has no separate case beyond the given-up one. - I added one test in `PlanRunnerTests` that runs a real `salon resume` process. It is in the process tier, so the workflow's `check` step will not run it. It passed here. - To give the tests a made clock, the `Driver` test helper in `SimulatedTestRepo.cs` now accepts one. - The build passed. The last runs of `LimitResetTests`, `RetryWaitTests`, `TestTierTests` and the new Host test passed. An earlier run of the other related classes passed apart from the new Host test, which I then fixed. After that I changed only two comments and rebuilt. I did not run the whole suite. | 148811 | 7fba1527 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | passed: - The step's line holds. `LimitResets` (src/Salon.Engine/LimitResets.cs) reads only the tasks' logs and says which tasks are due: those stopped at the provider's limit, not finished or given up, whose latest stop names a reset that has passed. It does this whether or not the task belongs to a plan. `TaskState.ProviderStop` keeps the latest `ProviderLimitReached` and is cleared on `ProviderLimitResumed`. So only the newest stop's reset counts, and a later stop with no reset makes the task wait for the person. - `PlanRunner.ResumeAsync` asks for each due task through `IPlanCommands.ResumeTaskAsync` and starts nothing itself. It remembers each ask by the stop's sequence number for `PlanScheduler.Patience` (5 minutes), whatever came of the ask. A new stop has a new number, so the memory of an earlier ask does not hold it back. A refused or failed ask is logged and does not stop other tasks or repositories from their turn. - A reset already past when the stop was recorded is handled for every path (`until > stop.At \|\| now >= stop.At + PastReset`). Such a task is resumed no sooner than 5 minutes after its stop, so a provider that keeps naming a past time cannot have the step run over and over. design.md says so. - Moving the incremental log reader out of `RetryWaits` into `internal TaskStates` changes no behaviour. It keeps the rereading of a replaced log and the skipping of a log that cannot be read. - The comments and summaries the change made false are corrected: the `ProviderLimitResumed` summary and its `By` (which the driver sets from `_repo.UserName()` whoever resumed), the `PlanRunner` class summary, `WaitForHuman` and the comment in `WorldView`. design.md now says the server resumes the task, says what happens with no known reset or no server, and leaves the owner/Desk bullet alone. Plan step m is ticked, and the whole line is built. - Tests: `LimitResetTests` (Engine) uses a made clock and covers a task that is due and one not yet due, no reset time, a second stop with a new time and then with none, a new stop asked for at once, a refused, thrown or done ask left for a while without blocking another task, a resumed task, a task given up, a task of a plan, and a reset already past. The Host test (process tier) resumes a task end to end through `MachineCommands`. I ran `LimitResetTests`, `RetryWaitTests` and the new Host test: all passed, including the process-tier Host test that the workflow's check does not run. - Minor, not a failure: `_resumeAsked` in `PlanRunner` is never pruned, unlike `_unfollowed`, which drops an entry once the ask succeeds. It grows by one small entry per stop resumed while the server runs, which is negligible. - I could not see the author's last message, so I cannot confirm whether it reports what was found about other paths giving a past reset time. The code handles that case for every path anyway. | 67804 |  |

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 7,167 tests passed

## Tool calls

- implement attempt 1: `build` 2, `test` 4, `report` 1, `plan_step` 1
- review attempt 1: `test` 1

## Files reported changed

- `docs/salon/design.md`
- `src/Salon.Core/Events.cs`
- `src/Salon.Core/Planner.cs`
- `src/Salon.Core/TaskState.cs`
- `src/Salon.Core/WorldView.cs`
- `src/Salon.Engine/LimitResets.cs`
- `src/Salon.Engine/RetryWaits.cs`
- `src/Salon.Engine/TaskStates.cs`
- `src/Salon.Host/PlanRunner.cs`
- `tests/Salon.Engine.Tests/LimitResetTests.cs`
- `tests/Salon.Engine.Tests/SimulatedTestRepo.cs`
- `tests/Salon.Host.Tests/PlanRunnerTests.cs`
