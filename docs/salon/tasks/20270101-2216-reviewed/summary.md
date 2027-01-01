---
task: 20270101-2216-reviewed
address: SAL-TK-1292
workflow: reviewed
stopped: gate
started: 2027-01-01T11:16:34Z
ended: 2027-01-01T11:40:26Z
branch: sal/tk-1292
base: ad7f83da3dbb76630d6ddc3670256718855985f0
tokens: 494504
by-model: claude-opus-5-6=145155, claude-sonnet-5-6=204194
budget: 0
---

# Task 20270101-2216-reviewed

## Task

> Make salon's server keep the state of each task once per repository in its rounds, and keep it without the output of checks. What the server decides must not change.
>
> ## Cause
>
> Readings of the running server are in `docs/salon/manual/server-memory.md`, under "What the readings show" and "Ten minutes after start". Of a live heap of 560.6 MiB, `TaskStates` holds 418.5 MiB, in three equal copies of 139.4 MiB. `CheckResult` and what it holds take 86.2 MiB of each copy.
>
> The rest was found by reading the code. Nothing was run.
>
> - `src/Salon.Engine/TaskStates.cs` folds each task's log into a `TaskState` and keeps it, so that the next ask reads only the lines that were added.
> - `src/Salon.Host/PlanRunner.cs` keeps, for each repository, a `RetryWaits` (`_waits`), a `LimitResets` (`_resets`) and a `ForkHolds` (`_holds`). Each makes a `TaskStates` of its own, and each asks about every task.
>
> ## What is wanted
>
> 1. **One copy.** The `RetryWaits`, `LimitResets` and `ForkHolds` that `PlanRunner` keeps for a repository share one `TaskStates`. `PlanRunner.States(repository)` already does this for `PlanStates`: one is made for each repository and handed to what needs it. Tests make the factories one by one (see `tests/Salon.Host.Tests/RunnerCountsTests.cs`, `Runner`), so an instance that `PlanRunner` holds and hands over is shared there too, and one cached inside a factory may not be. `Salon.Host` can see the engine's internal types.
> 2. **The small users too, where it is simple.** In the same rounds, `ProposalWaits` (and the `ForkHolds` its factory gives it), `PauseChecks` (`src/Salon.Engine/Pauses.cs`), `DraftClosings` (`src/Salon.Engine/DraftSubjects.cs`) and `StalledTasks` each make a `TaskStates`. Hand them the shared one where that needs no new structure. Leave out any that does, and say which in the report.
> 3. **No check output in what is kept.** `TaskStates` keeps a state whose `Checks` hold neither `CheckResult.Output` nor the texts of the two runs in `CheckResult.Rerun` (`src/Salon.Core/Events.cs`, 756). No reader of a state from `TaskStates` was found that uses `TaskState.Checks`, and the fold in `src/Salon.Core/TaskState.cs` was not seen to read a check's output. Confirm both first. If a reader does need the output, leave this part out and say who reads it. Do it in `TaskStates` only: the driver, the page and the saved records fold their own states, and must keep the output.
>
> ## Take care
>
> - **Threads.** `TaskStates` has a plain dictionary and no lock. The rounds are one loop, but `PlanRunner` also gives its scheduler `TaskHeld` and `Forks`, which ask `ForkHolds` and `PauseChecks`, and a plan's checks run beside the round. `ForkHolds` has a lock of its own (`_reading`), which guards nothing once others use the same `TaskStates`. Put the lock where the shared state is, so that every user is covered, and remove the one in `ForkHolds` if it is then of no use. `TaskStates.Archive` is made at first use and needs the same care.
> - **Different repositories** must never share: a task's id may repeat in another one.
> - **`FolderTaskFeed`** makes `ForkHolds` of its own through `ForkHoldsFactory.Of`, and may run at the same time as `PlanRunner`. Its copies take under 3 MiB. Leave them as they are.
> - **Callers outside the server**, such as the command line and the driver, go on getting a `TaskStates` of their own from the same factories.
> - A log that cannot be read, one that was replaced by a shorter one, and one with no stamp are handled as now.
>
> ## How to tell it is done
>
> - A test runs rounds of a `PlanRunner` with a data folder over a repository with a task that the rounds ask about. It shows that a line added to the task's log is read once by `RetryWaits`, `LimitResets` and `ForkHolds` together, and not once by each. `EventStore.LogsOpened(folder)` counts the opens of task logs; `LimitResetTests.A_log_nothing_was_added_to_is_not_opened_again` shows its use. Other parts of a round may open the log for themselves, so count what these three add and not the whole round.
> - A test shows that a state read from `TaskStates` holds no check output and no rerun text, also after lines are added to a log that was read before, and that the result's other fields stand.
> - A test asks one `TaskStates` from several threads at once, and every answer is right.
> - The tests that exist for waits, limit resets, fork holds, pauses, proposals and rounds pass with no change to what they expect.
>
> ## Follow-up to leave
>
> Leave a follow-up record for the person, to do after the change is installed. They take the reading "Ten minutes after start" as `docs/salon/manual/server-memory.md` describes, one day or more after the install at their convenience.
>
> - Good: the dump shows one large `TaskStates` for each repository, and `TaskStates` holds about 50 to 60 MiB in all, where it held 418.5. That is one copy of 139.4 less its 86.2 of checks. If part 3 was left out, about 140 MiB.
> - Bad: a second `TaskStates` of like size for a repository, or `CheckResult` still among the largest holders of strings under it.
>
> Do not change `server-memory.md`. Its text is the record of a dated reading, and is brought up to date with the new one.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-6 (high) | passed: The server's rounds now keep task states once per repository, without check output. The build passes and the first test tier passes with my changes.  **What changed** - **One copy:** `PlanRunner` makes one `TaskStates` for each repository and hands it to retry waits, limit resets and fork holds. - **Smaller users:** all of them could be handed the shared one: proposal waits and their fork holds, pause checks, draft closings, stalled tasks, and also the proposal waits behind fork news. None was left out. - **No check output:** I confirmed first that no reader of a state from `TaskStates` uses `Checks`, and that the fold only stores them. `TaskStates` now drops `Output` and both rerun texts as it folds. The driver, page and saved records are unchanged. - **Threads:** `TaskStates` has its own lock, covering reads and the first use of `Archive`. `ForkHolds` no longer has one.  **Choices to check** - `TaskStates` is now `public`, because the public classes take it in their constructors. - Some factory methods now take a `TaskStates`. Where the command line or other non-server code uses them, the old forms remain and make their own. - The few places that build `ProposalWaits` directly (`PlanCheck`, `FolderTaskFeed`) make their own, as before. - After a failed proposal start, `PlanRunner` now asks the fork holds it already has instead of making new ones. - I changed how some existing tests construct these objects, but not what any of them expects.  **New tests** - A line added to a log is opened once by the three users together. - A kept state holds no check text, including for lines added later. - Eight threads asking at once all get right answers.  I broke the sharing and the lock on purpose: the first test then counted 3 opens instead of 1, and the third failed on a corrupted dictionary. Both are restored.  **Left undone** `OwnerNews` also runs in these rounds and still keeps its own `TaskStates` for its proposal waits and pause checks. The task didn't list it, and sharing there needs more rewiring. From reading the code, those copies should stay small.  **Not verified** I haven't measured the memory saving on a running server. I left the follow-up for that reading, due a day after the work lands, and did not edit `server-memory.md`. The process test tier was not run. | 204194 | e9496243 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-6 (high) | passed: - unverified: The memory saved on a running server is not measured   No tool here runs the installed server. By reading, PlanRunner now makes one TaskStates for each repository path, and CheckResult.Output and both rerun texts are dropped before the fold. One day or more after the install, the person takes the reading "Ten minutes after start" of docs/salon/manual/server-memory.md. Expected: one large TaskStates for each repository, about 50 to 60 MiB in all where it was 418.5, and CheckResult no longer among the largest holders of strings under it. - unverified: The follow-up record for the reading was not seen   The author says the follow-up was left. It is not in the diff or in the files of this worktree, so its text could not be read. Before approving, the person can check on the task that it names the reading "Ten minutes after start", one day or more after the install, with the good result (one large TaskStates for each repository, about 50 to 60 MiB in all) and the bad one (a second of like size, or CheckResult still among the largest holders of strings). - follow-up: OwnerNews still keeps task states of its own   OwnerNews runs in the same rounds and gets its ProposalWaits and PauseChecks from the factory forms that make a TaskStates each. The task did not list it, and the reading of the server showed only three large copies, so this change need not do it. If the new reading shows a further TaskStates of some size under OwnerNews, PlanRunner can hand it the shared one where it already hands over the plan states (ReadsInRounds). | 290310 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `DF5324D104E7C1F4`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 14,097 tests passed

## Tool calls

- implement attempt 1: `read_file` 25, `search_files` 23, `build` 5, `test` 3
- review attempt 1: `read_file` 9, `search_files` 11, `list_files` 2, `test` 1

## Friction

- review finding: review attempt 1: passed with findings: "- unverified: The memory saved on a running server is not measured   No tool here runs the installed server. By reading, PlanRunner now makes one TaskStates for each repository path, and CheckResult.Output and both rerun texts are dropped before the fold. One day or more after the install, the person takes the reading "Ten minutes after start" of docs/salon/manual/server-memory.md. Expected: one large TaskStates for each repository, about 50 to 60 MiB in all where it was 418.5, and CheckResult no longer among the largest holders of strings under it. - unverified: The follow-up record for the reading was not seen   The author says the follow-up was left. It is not in the diff or in the files of this worktree, so its text could not be read. Before approving, the person can check on the task that it names the reading "Ten minutes after start", one day or more after the install, with the good result (one large TaskStates for each repository, about 50 to 60 MiB in all) and the bad one (a second of like size, or CheckResult still among the largest holders of strings). - follow-up: OwnerNews still keeps task states of its own   OwnerNews runs in the same rounds and gets its ProposalWaits and PauseChecks from the factory forms that make a TaskStates each. The task did not list it, and the reading of the server showed only three large copies, so this change need not do it. If the new reading shows a further TaskStates of some size under OwnerNews, PlanRunner can hand it the shared one where it already hands over the plan states (ReadsInRounds)."

## Files reported changed

- `src/Salon.Cli/PlanCheck.cs`
- `src/Salon.Engine/DraftSubjects.cs`
- `src/Salon.Engine/Factories.cs`
- `src/Salon.Engine/ForkHolds.cs`
- `src/Salon.Engine/LimitResets.cs`
- `src/Salon.Engine/Pauses.cs`
- `src/Salon.Engine/ProposalWaits.cs`
- `src/Salon.Engine/RetryWaits.cs`
- `src/Salon.Engine/StalledTasks.cs`
- `src/Salon.Engine/TaskStates.cs`
- `src/Salon.Host/FolderTaskFeed.cs`
- `src/Salon.Host/PlanRunner.cs`
- `tests/Salon.Engine.Tests/ForkNewsTests.cs`
- `tests/Salon.Engine.Tests/SpecialistEventsTests.cs`
- `tests/Salon.Engine.Tests/TaskStatesTests.cs`
- `tests/Salon.Engine.Tests/TestEngine.cs`
- `tests/Salon.Host.Tests/DraftClosingTests.cs`
- `tests/Salon.Host.Tests/RunnerCountsTests.cs`
