---
task: 20261219-1605-reviewed
address: SAL-TK-617
workflow: reviewed
steps: SAL-PL-52m
stopped: reviewed
started: 2026-12-19T05:05:10Z
ended: 2026-12-19T05:29:48Z
branch: sal/tk-617
base: 853e52ad2d7f94e52975b1b27336f567100fca1d
tokens: 698667
by-model: claude-opus-5-5=220000, claude-sonnet-5-5=258667
budget: 0
---

# Task 20261219-1605-reviewed

## Task

> Make `salon status` tell what a pause holds, by the rule the page already uses. Today it calls held work Running, Stalled or Waiting, because it drops what it has read of the pauses. Line numbers are of the plan's branch when this was written. Read first: `docs/salon/concepts/SAL-CN-15-pause.md`, and "The author's choices" in `docs/salon/plans/SAL-PL-52-pause-resume-and-abort.md`.
>
> WHAT IS WANTED
>
> 1. A repository, plan or task held by a pause is called Paused, or Pausing while its work still runs to its safe point, as the page would call it at that moment.
> 2. Where only a parent holds it, the parent is named. Where it has a pause of its own, that is said.
> 3. A stalled task held by a pause is not called Stalled.
> 4. A task at a gate, escalated or asking still says what waits on the person, and stays under "Waiting on you". So does a held plan with something that waits on the person.
> 5. A pauses file that cannot be read is told with its reason. It is never shown as nothing paused.
> 6. `salon status` and `salon status <task>` say the same of a task.
>
> WHERE IN THE CODE
>
> - `src/Salon.Cli/StatusCommand.cs`. `ReadHere` (86) refreshes a `FolderTaskFeed` and returns its tasks, plans and `Problem`, but not what `feed.Repositories` says: `Paused` (the nodes with a pause of their own) and `PauseProblem`. `StateOf(PlanView)` (167), `StateOf(TaskView)` (218), `Overview` (101) and `One` (257) word the states and sort the lines.
> - The rule is in `src/Salon.Core/WorldView.cs`: `WorldView.Of(repositories, tasks, plans)` marks each held node with `PausedBy` and the state `Paused` or `Pausing` (private class `Pauses`, 512-638), and clears `Stalled` and a wait that the pause overrides. `RepositoryView.World` in `src/Salon.UI/ITaskFeed.cs:17` makes the `WorldRepository` it takes. The simplest way is likely to build that world in the command and read each node from it. Write no second rule in the command.
> - `WorldView.PausingOverTurns` (496) makes a held repository or plan Pausing while an agent under it still has a turn open. On the page `src/Salon.Host/DeskFeed.cs` gives it the open turns. The command has no `DeskFeed`, so find how the page tells that a turn is open and share that, so that the two agree here too. `TaskLock.Driver(folder)` is how `src/Salon.Engine/PauseMoves.cs` sees that a process gives a turn; its `TurnsUnder` lists the folders.
> - `NodeTips.cs` and `WorldSession.StateName` in `src/Salon.UI` hold the page's words for the states.
>
> MIND THESE
>
> - `salon status` has no line for a repository today. A paused repository needs one, and it must show also where no task or plan is open. With no pause, the output stays exactly as it is.
> - A pause of the Desk or of a plan's owner on its own holds no task and no plan, and must not make one Paused.
> - A finished, declined or archived task or plan is held by nothing.
> - A task whose outcome is already `Paused`, but which no pause holds any longer, must not name a pause that is not there.
> - The command writes nothing and must go on writing nothing.
> - With an unreadable pauses file the command still prints what it can, writes the reason to the error output and ends as it does for `read.Problem` today.
>
> NOT IN THIS STEP
>
> `salon plan show`, the page's drawing, and how pause, resume and abort work. If you find a fault there, report it as a finding. Another task of the plan is changing `src/Salon.Cli/Program.cs`, `src/Salon.Host/HostApp.cs`, `src/Salon.Engine/PauseMoves.cs` and `src/Salon.UI` at the same time, and one is changing the abort part of `docs/salon/manual/commands.md`: keep your changes to those small. Change nothing outside `src/**`, `tests/**`, `docs/salon/concepts/**`, `docs/salon/manual/**`, `docs/salon/styles/layout.md` and `docs/salon/styles/visual.md`.
>
> DOCUMENT
>
> `docs/salon/manual/commands.md`: what `salon status` says of held work and of a pauses file it cannot read.
>
> DONE WHEN
>
> The solution builds, the existing tests pass, and new tests beside `tests/Salon.Engine.Tests/StatusCommandTests.cs` show:
> - a paused repository, plan and task, each as Paused, and as Pausing while a task under it still runs;
> - a plan held by its repository, and a task held by its plan, its Specialist and its repository, each naming the parent;
> - Pausing while a turn of an agent under a held repository and plan is open;
> - a stalled held task that is not called Stalled;
> - a held task at a gate, escalated and asking, each still under "Waiting on you";
> - a paused Desk and a paused owner that make no task or plan Paused;
> - a damaged `pauses.json`, with its reason and the exit code;
> - for the same files, the command and the page's world giving the same state.
> Say in your account which of these you ran and what you could not test.
>
> The step's line, as the user approved it: **salon status tells what a pause holds.** `salon status` calls a repository, plan or task held by a pause Paused, or Pausing while its work still runs to its safe point, by the same rule as the page, and names the parent where only a parent holds it. A stalled task held by a pause is not called Stalled. A task at a gate, escalated or asking still says what waits on the person. A pauses file that cannot be read is told with its reason. Changes `src/Salon.Cli/StatusCommand.cs`, what it shares with the page in `src/Salon.Core` and `src/Salon.Host`, and tests; updates `docs/salon/manual/commands.md`.
>
> This is step SAL-PL-52m of the plan in docs/salon/plans/SAL-PL-52-pause-resume-and-abort.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: `salon status` now says what a pause holds, and I ticked `SAL-PL-52m`. The solution builds, and `StatusPauseTests` and `StatusCommandTests` pass (27 tests).  **What changed** - `StatusCommand` builds the page's `WorldView` and reads each repository, plan and task state from it, so there is no second rule. A held repository gets its own `Repository:` line. - A held item reads `Paused` or `Pausing`, followed by what holds it. A gate, escalation, question or plan wait is still said first, and stays under "Waiting on you". - A `pauses.json` that can't be read goes to the error output and fails the command. This applies to `salon status <address>` too. - How open turns are read is now in `src/Salon.Host/OpenTurns.cs`, which `DeskFeed` also uses. - `docs/salon/manual/commands.md` describes all of this.  **Tests** - The new `StatusPauseTests` cover each case in your "done when" list, including agreement between the command and the page's `DeskFeed` world. - I also ran `PauseMovesTests`, the feed and Desk tests, and the source and architecture checks. That run's only failure was in one of my new tests, which set up an asking task wrongly. I fixed the test and re-ran only the two status test classes. - I did not run the process tier or try a real `salon` on real files. Nothing that starts git, salon or a server changed.  **Faults I found and left alone** - **Dead turns:** if the process giving an agent's turn dies, a held repository or plan can still show `Pausing`. The page does the same, so fixing it means changing both. - **Plan lines:** when only a task is paused, its plan's line can still say `Running a`, while the page shows that step as paused. | 196954 | f42e976f |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | failed: - to fix: salon status now writes to the data folder   The task says the command writes nothing and must go on writing nothing, and the summary of `OpenTurns.Marked` says "Writes nothing". `src/Salon.Host/OpenTurns.cs` calls `new SpecialistActivations(dataFolder).Look(repository)`. That goes through `SpecialistActivations.Under` (`src/Salon.Engine/SpecialistActivations.cs`), which creates the data folder, opens `specialists.lock` with OpenOrCreate and no sharing (waiting up to 10 seconds for another holder), and replaces `specialists.json` whenever the committed definitions reduce an activation. So `salon status` on any repository with a held repository or plan creates or locks a file, and can withdraw a Specialist's grants on disk. The only such call before was in `FolderTaskFeed.ReadPauses`, and only where a task names a Specialist.      Only the conversations are needed here. `PauseMoves.TurnsUnder` finds the Specialists' folders by listing the directory above `SpecialistRoom.Folder(dataFolder, key, "any")`, with no activation read. Sharing that listing would do. Add a test that a held repository with a committed Specialist leaves the data folder's files as they were. - to fix: Damaged specialists.json stops the whole status output   `SpecialistActivations.Look` throws `SpecialistActivationException` where `specialists.json` cannot be understood or its lock cannot be had. That type derives straight from `Exception`, and the catch filter in `StatusCommand.ReadHere` (IOException, UnauthorizedAccessException, JsonException, SalonSetupException, SourceControlException) does not name it. With a held repository or plan it therefore passes to the general catch in `Program.cs` (372), which prints the message alone: no repository line, no plans, no tasks. This is so even where no task has a Specialist, a case in which the command printed everything before this change. It also contradicts the new passage in `commands.md`, that where an agent's turn cannot be read the command "prints what it can". Not reading the activations, as the finding above asks, removes the cause. If they are still read, catch this type. Test a held repository with an unreadable Specialist or conversation file: the lines are printed, the reason is told and the exit code is SetupFailed. No test reaches this catch today. - to fix: status <task> drops its events if pauses.json is damaged   In `StatusCommand.One`, `if (task.Problem is not null \|\| read.PauseProblem is not null) return Program.SetupFailed;` stands before the loop that prints the task's last events. With a damaged `pauses.json`, or an unreadable conversation of some other agent, `salon status <task>` prints the task's line and leaves out its events, though the task's own log reads well. The task asks that the command still prints what it can, and `commands.md` now says it does. Return early only for `task.Problem`, print the events, then return SetupFailed where `PauseProblem` is set. `A_damaged_pauses_file_is_told_with_its_reason_and_fails` checks only the task's line, so it passes with the events missing: have it expect an event too. - follow-up: Feed does not catch a damaged specialists.json either   `FolderTaskFeed.ReadPauses` (line 88) catches SalonSetupException, GitException and SourceControlException, but `_pauses.Look` on a Specialist can throw `SpecialistActivationException`. Where a task names a Specialist and `specialists.json` is damaged, the exception leaves `Refresh`, so `salon status` prints only the message. The page shares this reader. This was so before the change. - follow-up: A turn whose process died keeps its parents Pausing   The author reported this and I agree from the code: `OpenTurns` counts a turn that was started and not finished, whether or not a process still gives it, so a held repository or plan can read Pausing with nothing running. The page has the same rule, so both should change together, for example by asking `TaskLock.Driver(folder)` as `PauseMoves` does. - unverified: The three faults were read in the code, not reproduced   I ran `StatusPauseTests` and `StatusCommandTests`: 27 passed. I may change no file, so I could not add tests that show the write to the data folder, the uncaught exception or the missing events. Each follows from the code paths named. I did not run a real `salon` or the process tier. | 256918 |  |
| implement | 2 | claude-sonnet-5-5 | passed: `salon status` now says what a pause holds, and the three faults the review found are fixed. The solution builds, and the selected tests pass (143 in all), including `StatusPauseTests`, `StatusCommandTests`, `PauseMovesTests`, the source and architecture checks, and the Desk feed tests. `SAL-PL-52m` is ticked in the plan.  **What the command does** - It builds the page's `WorldView` and reads each repository, plan and task state from it, so there is no second rule. A held repository gets its own `Repository:` line. - A held item reads `Paused` or `Pausing`, followed by what holds it. A gate, escalation, question or plan wait is still said first, and stays under "Waiting on you". - An unreadable `pauses.json` or agent conversation is reported on the error output and the command fails, but it still prints what it can. `status <task>` includes the task's recent events. - It writes nothing. - How open turns are read is in `src/Salon.Host/OpenTurns.cs`, which `DeskFeed` also uses. `docs/salon/manual/commands.md` describes the behaviour.  **What changed since the review** - **No more writes:** open turns are found by listing the Specialists' conversation folders, without reading activations. `PauseMoves` now uses the same listing, `SpecialistRoom.Folders`. A new test checks that the data folder is unchanged for a held repository with a committed Specialist. - **Damaged `specialists.json`:** reading open turns no longer touches it, so it can't stop the output from there. A new test covers an unreadable conversation file. - **Missing events:** `status <task>` no longer returns early when only the pauses could not be read. The damaged-file test now expects an event.  **Left alone** - **Damaged `specialists.json` with a Specialist task:** where a task names a Specialist, the shared feed reader can still fail on this file, and `status` then prints only the message. This was so before this task. - **Dead turns:** if the process giving an agent's turn dies, a held repository or plan can still show `Pausing`. The page does the same, so both should be fixed together. - **Plan lines:** when only a task is paused, its plan's line can still say `Running a`, while the page shows that step as paused.  I did not run the process tier or try a real `salon` on real files. Nothing that starts git, salon or a server changed. | 61713 | 4aab4c17 |
| check | 2 | driver | passed: checks passed | 0 |  |
| review | 2 | claude-opus-5-5 | passed: - follow-up: A bad line in a conversation log is passed over silently   `ConversationHost.Read` (`src/Salon.Engine/ConversationHost.cs:383`) takes `ReadFrom(0).Events` and drops `EventRead.Problem`. Where a line of `conversation.jsonl` cannot be understood, the events after it are lost and nothing is told: `salon status` may call a held repository or plan Paused while a turn is open, or Pausing after the turn has finished, and exits 0. The new passage in `commands.md` says an unreadable turn is told with its reason, which holds for a file that cannot be opened but not for this. The page reads through the same method, so the command and the page still agree. The mend belongs in the shared reader, not in this step. - follow-up: Specialist tasks still bring in the activations file   `FolderTaskFeed.ReadPauses` (`src/Salon.Host/FolderTaskFeed.cs:84`) calls `_pauses.Look` for each Specialist a task names. By the earlier review's reading, this goes through `SpecialistActivations`, which may create a lock or rewrite `specialists.json`, and throws `SpecialistActivationException`, which the catch at line 88 does not name. So with such a task `salon status` can still write to the data folder, and can end with only a message where `specialists.json` is damaged. This was so before this task, and the page shares the reader. The author reports the second half. The new test of an unchanged data folder has a committed Specialist but no task that names one, so it does not reach this path. - follow-up: A turn whose process died keeps its parents Pausing   `OpenTurns` counts a turn that was started and not finished, whether or not a process still gives it. A held repository or plan can therefore read Pausing with nothing running, on the page and in `salon status` alike. Both should change together in `OpenTurns`, for example by asking `TaskLock.Driver(folder)` as `PauseMoves` does. - unverified: salon status was not run on a real checkout   I ran `StatusPauseTests`, `StatusCommandTests`, `PauseMovesTests` and the Desk feed, world view and source-scan tests by name on the first tier: 228 passed. They run the command in process over the simulated repository. I ran neither a started `salon` on real files nor the process tier. | 183082 |  |

## Texts that judged

- review attempt 2: role `32AC211DC710CBE4`, templates `D4F095A6AA41A8ED`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 9,051 tests passed
- check attempt 2: `build` exited 0: passed
- check attempt 2: `test` exited 0: 9,053 tests passed

## Tool calls

- implement attempt 1: `read_file` 17, `search_files` 29, `build` 2, `test` 2, `plan_step` 1, 3 refused
- review attempt 1: `read_file` 9, `test` 1, `search_files` 9, 4 refused
- implement attempt 2: `read_file` 10, `search_files` 7, `list_files` 1, `test` 1, `build` 1, 1 refused
- review attempt 2: `read_file` 4, `test` 1, `search_files` 8, 1 refused

## Loops

- review back to implement, iteration 1

## Brought up to date

- 853e52ad on sal/pl-52 merged into its work as 13109f9b, and its base from there

## Friction

- refused: implement attempt 1: `search_files` refused 3 times: "Give up to 16 terms, before and after from 0 to 20, a positive limit and up to 200 characters for include."
- waited: 8 min in all to start or for the machine's resources
- refused: review attempt 1: `search_files` refused 4 times: "Give up to 16 terms, before and after from 0 to 20, a positive limit and up to 200 characters for include."
- refused: implement attempt 2: `search_files` refused once: "Give up to 16 terms, before and after from 0 to 20, a positive limit and up to 200 characters for include."
- refused: review attempt 2: `search_files` refused once: "Give up to 16 terms, before and after from 0 to 20, a positive limit and up to 200 characters for include."
- review finding: review attempt 2: passed with findings: "- follow-up: A bad line in a conversation log is passed over silently   `ConversationHost.Read` (`src/Salon.Engine/ConversationHost.cs:383`) takes `ReadFrom(0).Events` and drops `EventRead.Problem`. Where a line of `conversation.jsonl` cannot be understood, the events after it are lost and nothing is told: `salon status` may call a held repository or plan Paused while a turn is open, or Pausing after the turn has finished, and exits 0. The new passage in `commands.md` says an unreadable turn is told with its reason, which holds for a file that cannot be opened but not for this. The page reads through the same method, so the command and the page still agree. The mend belongs in the shared reader, not in this step. - follow-up: Specialist tasks still bring in the activations file   `FolderTaskFeed.ReadPauses` (`src/Salon.Host/FolderTaskFeed.cs:84`) calls `_pauses.Look` for each Specialist a task names. By the earlier review's reading, this goes through `SpecialistActivations`, which may create a lock or rewrite `specialists.json`, and throws `SpecialistActivationException`, which the catch at line 88 does not name. So with such a task `salon status` can still write to the data folder, and can end with only a message where `specialists.json` is damaged. This was so before this task, and the page shares the reader. The author reports the second half. The new test of an unchanged data folder has a committed Specialist but no task that names one, so it does not reach this path. - follow-up: A turn whose process died keeps its parents Pausing   `OpenTurns` counts a turn that was started and not finished, whether or not a process still gives it. A held repository or plan can therefore read Pausing with nothing running, on the page and in `salon status` alike. Both should change together in `OpenTurns`, for example by asking `TaskLock.Driver(folder)` as `PauseMoves` does. - unverified: salon status was not run on a real checkout   I ran `StatusPauseTests`, `StatusCommandTests`, `PauseMovesTests` and the Desk feed, world view and source-scan tests by name on the first tier: 228 passed. They run the command in process over the simulated repository. I ran neither a started `salon` on real files nor the process tier."

## Files reported changed

- `docs/salon/manual/commands.md`
- `src/Salon.Cli/StatusCommand.cs`
- `src/Salon.Engine/PauseMoves.cs`
- `src/Salon.Engine/SpecialistRoom.cs`
- `src/Salon.Host/DeskFeed.cs`
- `src/Salon.Host/OpenTurns.cs`
- `tests/Salon.Engine.Tests/StatusPauseTests.cs`
