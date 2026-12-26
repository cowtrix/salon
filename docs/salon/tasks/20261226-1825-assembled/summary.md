---
task: 20261226-1825-assembled
address: SAL-TK-936
workflow: assembled
stopped: gate
started: 2026-12-26T07:25:14Z
ended: 2026-12-26T09:18:38Z
branch: sal/tk-936
base: 41eaec92a623ae3f33be71eb320dbe42ea1f3abe
tokens: 1114162
by-model: claude-opus-5-6=352164, claude-sonnet-5-6=409834
budget: 0
---

# Task 20261226-1825-assembled

## Task

> The moves that are the person's are refused by the `salon` command line inside a task's step, for every kind of command and by one rule in one place. Today only `salon eval` and `salon decide` of a Desk's proposal refuse there.
>
> **What is so today (from reading the code; nothing was run)**
>
> - `StepMark` (`src/Salon.Providers.Abstractions/StepMark.cs`) is the variable `SALON_STEP`. `src/Salon.Engine/Shell.cs` sets it for every check and tool command salon runs for a task. The Claude Code and Codex adapters set it for every process they start.
> - No agent has a shell: `ClaudeCommand` gives a step no built-in tool and a conversation `Read,Glob,Grep`, and `CodexProvider` turns the shell off. What can reach the command line from inside a step is code the step wrote, such as a test, a build target or a script, when a check or the `test` or `look` tool runs it.
> - `src/Salon.Cli/EvalCommand.cs` (`RunAsync`) has a check of its own, and the command that decides a proposal has another, in `src/Salon.Cli/`. Search for `StepMark`.
>
> **What is wanted**
>
> - One place in `src/Salon.Cli/` says of a command line whether it stays open inside a step. `CommandAsync` in `src/Salon.Cli/Program.cs` asks it before anything else is done: before `pause`, `abort` and `resume`, before `Drives` hands a command to another process, and before `--detached` leaves the terminal. A leading `--detached`, and `--wait` first or last, do not change the answer.
> - It lists what is open, and refuses everything else. So a command somebody adds later and forgets to list is refused inside a step, not left open. This is the point of the design.
> - Open are the commands that only read: `validate`, `status`, `friction`, `explain`, `measure`, `profile preview`, `version`, `plan check`, `plan show`, `specialist show`, `repos` with no more words, and `reach devices`. Read each one's code and confirm that it changes no record; name in your account any that does, and leave it off the list.
> - Open too is `serve --mock`, which the `look` tool starts inside a step (`tools.look.serve` in `docs/salon/salon.json`).
> - Refused is all the rest, among them `decide`, `retry`, `resume`, `pause`, `abort`, `budget`, `allow`, `update`, `decline`, `merge`, `answer`, `task`, `start`, `commit`, `install`, plain `serve` and `serve --at-logon`, `repos add` and `remove`, `reach on`, `off`, `pair` and `forget`, all of `eval`, `desk`, `specialist` but `show`, and `plan` `approve`, `decide`, `change`, `done`, `answer`, `budget`, `recheck`, `finish`, `address`, `decline` and `owner`.
> - The two checks that exist move into this place and are removed where they are.
> - The refusal is worded as `salon eval` words it, naming the command: `salon plan approve is the person's to run, and this is inside a task's step: SALON_STEP is set.` It goes to the error output, exits with `SetupFailed`, and nothing is read, recorded, started or written first. A mistyped line inside a step may give the refusal in place of the usage.
> - The mark is read through the injected `Variables`, not from the process.
>
> **What must go on working**
>
> - The server and the drivers it starts do not carry the mark: it is set on the processes started for an agent or a check, not on salon's own. So nothing is to be removed from the environment in `TaskLauncher`, and `--detached` is no way round the refusal.
> - Tests that start the real `salon.dll` inherit the mark whenever a check or the `test` tool runs them, and would then be refused: among them `HandOffTests`, `TaskLockTests`, `TwoDriverQueueTests`, `StopTaskHostTests`, `DeskTests`, `ServeTests`, `InstallTests` and `InstallSourceTests` in `tests/Salon.Host.Tests`. Clear the variable for the whole test process in the module initializer of `tests/Salon.Engine.Tests/TestDataFolder.cs`, which `Salon.Host.Tests` compiles too. Look for a test project that starts salon without that file.
> - Most of those tests have `Tier=process`, which the task's check leaves out. Run these classes yourself with the tiers included. The `test` tool sets the mark, so such a run shows what a landing's check would meet. Say in your account which you ran and what came of it.
> - `Composition.Inside` gives a command run inside a test no variables, so those tests are not affected.
>
> **Manual**
>
> `docs/salon/manual/commands.md` gets a short part of its own: which commands stay open inside a step, that all others are the person's and refused, how the refusal reads and exits. It says that this guards against a mistake and is not a wall, since what runs in a step could clear the variable; it claims no more than that. `docs/salon/manual/evals.md` ("All are the person's to run") points to it. The usage text in `Program.cs` says it in a sentence for all commands, where today it says it of `eval` only.
>
> **Tests**
>
> Run command lines with `InProcessSalon.RunAsync` (`tests/Salon.Engine.Tests/InProcessSalon.cs`), whose `register` can replace `Variables` with one that has the mark; `SimulatedDesk` in `tests/Salon.Host.Tests/DeskCommandTests.cs` shows its use. The tests of the mark in `EvalCommandTests.cs` and `EvalTasksCommandTests.cs` call `EvalCommand` directly and have to go through the program now. The tests are to catch:
>
> - an approval that gets through with the mark set, for a task's gate, `plan approve`, `plan decide` and `plan change`, also with `--detached` or `--wait` in front; the task's or plan's log is the same afterwards;
> - a command that nobody listed being open: a made-up command word is refused, not answered with the usage;
> - a reading command, or `serve --mock`, that is refused with the mark set;
> - one of the person's commands that is refused without the mark.
>
> It is done when these pass, the process-tier classes named above pass when run with the mark set, and no other check of `StepMark` is left in `src/Salon.Cli/`.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-6 (high) | passed: Salon now refuses the person's commands inside a task's step, from one rule in `src/Salon.Cli/InsideStep.cs`. The build passes, and so do the tests I ran; I'm only writing up now.  **The change** - `CommandAsync` asks the rule before doing anything else. A leading `--detached`, and `--wait` first or last, don't change the answer. - The two old checks, in `salon eval` and in deciding a proposal, are gone. No other check of `StepMark` is left in `src/Salon.Cli/`. - The test process now clears `SALON_STEP`. I found no test project that starts salon without that file. - I added `StepRefusalTests.cs`, moved the `eval` refusal tests into it, and updated the usage text, `commands.md` and `evals.md`.  **Reading commands:** `specialist show` can rewrite `specialists.json`, so it is refused inside a step. The other reading commands on your list change no record, as far as I can tell from their code.  **Tests run, on Windows**  \| What \| Result \| \|---\|---\| \| The new tests \| 21 passed \| \| `eval`, proposal, desk and test-tier tests (first tier) \| passed, after I fixed a missing `Territory` line in one new test \| \| `HandOffTests`, `TaskLockTests`, `TwoDriverQueueTests`, `StopTaskHostTests`, `InstallTests`, `InstallSourceTests` \| passed, all tiers \| \| The classes in `DeskTests.cs` and `ServeTests.cs` \| 103 passed, all tiers \|  The classes in those last two files have other names than the files, so my first run skipped them and I ran them separately. The `look` tool also still serves the mock page from inside a step.  I did not run the whole first tier (the check step does that), or the slow, live and flaky tiers. | 280195 | b43b5025 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-6 (high) | failed: - to fix: `explain` is open in a step and can write specialists.json   The task says to confirm from each listed command's code that it changes no record, to name any that does, and to leave it off the list. `specialist show` was left off for this reason. `salon explain` makes the same write when the task it explains was dispatched by a Specialist, but it is still open.      The path, found by reading and not by a run:   - `ExplainCommand.Run` (`src/Salon.Cli/ExplainCommand.cs:59`) calls `TodaysWriting.Bounds(root, task, spending())`.   - `TodaysWriting.Bounds` (`src/Salon.Engine/TodaysWriting.cs:18`) calls `limit.Grant(delegator)` where `TaskStarted.Specialist` is set and the configuration can be read.   - `SpendingLimit.Grant` calls `Standing` (`src/Salon.Engine/SpendingLimit.cs:277`), which calls `new SpecialistActivations(...).Look(repository, name)`. `specialists` is not null here: `Program.SpendingHere` uses `SpendingLimitFactory.OfFolder(_working, _data)`, which gives it the data folder.   - `Look` runs `SpecialistActivations.Under`. That creates the data folder, takes `specialists.lock`, and replaces `specialists.json` where the committed definition reduces the accepted grant. It also adds a `definition-changed` reason to the Specialist's inbox.      So a step that runs `salon explain <a Specialist's task> <step>` can change the person's record of that Specialist.      To mend it as the task asks: take `explain` out of `InsideStep.Open`, and name it beside `specialist show` in the comment there, in the usage sentence and in the new part of `docs/salon/manual/commands.md`. In `StepRefusalTests`, move its row from `What_only_reads_runs_inside_a_step` to `What_is_not_listed_as_open_is_refused_inside_a_step`. Name it in the account too. If `explain` should stay open, its standing must first be read without the lock and the write, as `SpecialistActivations.Paused` does, with a test that `specialists.json` is unchanged after explaining a Specialist's task whose committed definition has narrowed. - follow-up: Manual says `explain` takes no lock and writes nothing   `docs/salon/manual/commands.md:287-288` says `salon explain` "takes no lock and writes nothing", and the class comment of `ExplainCommand` says it writes nothing else. For a Specialist's task it takes `specialists.lock` and may rewrite `specialists.json`. Both sentences are older than this change. Giving `SpendingLimit.Grant` a reader that keeps nothing would make them true, and `explain` could then be open inside a step. - follow-up: Two blank lines left in `DecideProposalAsync`   Removing the old check from `DecideProposalAsync` in `src/Salon.Cli/Program.cs` left two blank lines in a row. One can go when the file is next touched. | 447416 |  |
| implement | 2 | claude-sonnet-5-6 (high) | passed: The `salon` command line now refuses the person's commands inside a task's step, by one rule in `src/Salon.Cli/InsideStep.cs`. The build passes, and so do the tests I ran.  **The change** - `CommandAsync` asks the rule before doing anything else. A leading `--detached`, and `--wait` first or last, don't change the answer. - The rule lists what is open and refuses everything else, so a new command is refused until someone lists it. - The two old checks, in `salon eval` and in deciding a proposal, are gone. No other check of `StepMark` is left in `src/Salon.Cli/`. - The test process clears `SALON_STEP`. I found no test project that starts salon without that file. - The refusal tests are in `StepRefusalTests.cs`, including those that were in the two `eval` test files. The usage text, `commands.md` and `evals.md` describe the rule.  **Two commands on your open list are refused.** `specialist show` and `explain` can both rewrite `specialists.json`. `explain` does so only for a task a Specialist delegated; the review caught that one. I found this by reading the code, not by a run. The other commands on your list change no record, as far as their code shows.  **Since the review** - `explain` is off the open list, and its test now expects a refusal. - The manual and a code comment said `explain` writes nothing. Both now give the Specialist exception. - I removed the extra blank line in `DecideProposalAsync`.  **Tests run now, on Windows**  \| What \| Result \| \|---\|---\| \| Step refusal, `explain`, `eval`, desk-command, test-tier and real-use tests (first tier) \| all passed \| \| `HandOffTests`, `TaskLockTests`, `TwoDriverQueueTests`, `StopTaskHostTests`, `InstallTests`, `InstallSourceTests`, and the classes in `DeskTests.cs` and `ServeTests.cs` (all tiers) \| 157 passed, none failed \|  In my first attempt the `look` tool still served the mock page from inside a step. I didn't run it again, as `serve` hasn't changed since. I didn't run the whole first tier (the check step does that), or all of the slow, live and flaky tiers.  **Worth doing later:** `explain` could be open again if it read the Specialist's grant without writing anything. | 129639 | 8fffc743 |
| check | 2 | driver | passed: checks passed | 0 |  |
| review | 2 | claude-opus-5-6 (high) | passed: - follow-up: architecture.md still says `explain` writes nothing   `docs/salon/manual/architecture.md:278-282` ends its passage on `salon explain` and `salon measure` with "Nothing is written or started." `commands.md` now says that `explain`, for a task a Specialist delegated, takes the lock on the record of Specialists and brings that record up to date. The two pages disagree. Either give architecture.md the same exception, or make the sentence true with the next item. - follow-up: Let `explain` read a Specialist's grant without a write   `TodaysWriting.Bounds` calls `SpendingLimit.Grant`, which calls `SpecialistActivations.Look`; that takes `specialists.lock` and may replace `specialists.json`. A reader that takes no lock and keeps nothing, as `SpecialistActivations.Paused` does, would let `explain` go back on the open list in `src/Salon.Cli/InsideStep.cs`, as the task first asked, and would remove the exception from the manual. It wants a test that `specialists.json` is unchanged after explaining a Specialist's task whose committed definition has narrowed. | 256912 |  |

## Texts that judged

- review attempt 2: role `32AC211DC710CBE4`, templates `87EA5DAA4A0328F6`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 11,362 tests passed
- check attempt 2: `build` exited 0: passed
- check attempt 2: `test` exited 0: 11,362 tests passed

## Tool calls

- implement attempt 1: `search_files` 43, `read_file` 43, `list_files` 2, `build` 1, `test` 6, `look` 1, 6 refused
- review attempt 1: `read_file` 24, `search_files` 29, `list_files` 2, `test` 1, 3 refused
- implement attempt 2: `read_file` 16, `search_files` 23, `build` 1, `test` 2, 1 refused
- review attempt 2: `read_file` 14, `search_files` 17, `build` 1, `test` 2, `look` 1, 3 refused

## Session compressions

- implement attempt 1: 1
- review attempt 1: 1

## Loops

- review back to implement, iteration 1

## Friction

- refused: implement attempt 1: `search_files` refused 5 times: "Give up to 16 terms, before and after from 0 to 20, a positive limit and up to 200 characters for include."
- refused: implement attempt 1: `read_file` refused once: "Choose part (optionally whole), line with lines, or after or offset with count."
- waited: 1 h 10 min in all to start or for the machine's resources
- refused: review attempt 1: `search_files` refused 3 times: "Give up to 16 terms, before and after from 0 to 20, a positive limit and up to 200 characters for include."
- refused: implement attempt 2: `search_files` refused once: "Give up to 16 terms, before and after from 0 to 20, a positive limit and up to 200 characters for include."
- refused: review attempt 2: `search_files` refused 3 times: "Give up to 16 terms, before and after from 0 to 20, a positive limit and up to 200 characters for include."
- review finding: review attempt 2: passed with findings: "- follow-up: architecture.md still says `explain` writes nothing   `docs/salon/manual/architecture.md:278-282` ends its passage on `salon explain` and `salon measure` with "Nothing is written or started." `commands.md` now says that `explain`, for a task a Specialist delegated, takes the lock on the record of Specialists and brings that record up to date. The two pages disagree. Either give architecture.md the same exception, or make the sentence true with the next item. - follow-up: Let `explain` read a Specialist's grant without a write   `TodaysWriting.Bounds` calls `SpendingLimit.Grant`, which calls `SpecialistActivations.Look`; that takes `specialists.lock` and may replace `specialists.json`. A reader that takes no lock and keeps nothing, as `SpecialistActivations.Paused` does, would let `explain` go back on the open list in `src/Salon.Cli/InsideStep.cs`, as the task first asked, and would remove the exception from the manual. It wants a test that `specialists.json` is unchanged after explaining a Specialist's task whose committed definition has narrowed."

Said by agents, in their own words:

- implement attempt 1:
  > A `test` call for process-tier classes waited over 10 minutes for the machine's memory and processors (two calls of 5 minutes each returned without starting) in a step limited to 30. The third call ran in 71 s. Not counting queue time against the step would have spared it.

## Files reported changed

- `docs/salon/manual/commands.md`
- `docs/salon/manual/evals.md`
- `src/Salon.Cli/EvalCommand.cs`
- `src/Salon.Cli/ExplainCommand.cs`
- `src/Salon.Cli/InsideStep.cs`
- `src/Salon.Cli/Program.cs`
- `tests/Salon.Engine.Tests/TestDataFolder.cs`
- `tests/Salon.Host.Tests/EvalCommandTests.cs`
- `tests/Salon.Host.Tests/EvalTasksCommandTests.cs`
- `tests/Salon.Host.Tests/StepRefusalTests.cs`
