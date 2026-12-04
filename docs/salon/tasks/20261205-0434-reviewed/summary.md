---
task: 20261205-0434-reviewed
address: SAL-TK-213
workflow: reviewed
steps: SAL-PL-18n
stopped: reviewed
started: 2026-12-04T17:34:41Z
ended: 2026-12-04T18:00:32Z
branch: sal/tk-213
base: 554d590f2672ff673d159fa07f6c325da7ba0f96
tokens: 423666
by-model: claude-opus-5-5=68300, claude-sonnet-5-5=287066
budget: 0
---

# Task 20261205-0434-reviewed

## Task

> Build your step as its line says. The line is the requirement; this is where to look. Read in the plan's branch, nothing run; line numbers are approximate. The choice is in the plan's document under "Decided", the detached commands point (read only): "(1) `task`, `resume`, `retry`, `decide`, `budget` and `answer` hand over to a process of their own, and `--wait` keeps the command in the shell with today's exit codes." The person chose it "because a closed shell should not end a task", knowing it "breaks any script that reads those exit codes without `--wait`".
>
> ## Where the tests go
> There is no project `Salon.Cli.Tests`. The command line is tested by class `CliTests` in `tests/Salon.Engine.Tests/SummaryAndCliTests.cs` (it runs `salon.dll` as a process), and `tests/Salon.Host.Tests` also references `Salon.Cli` (`TaskLauncherTests.cs`, with `StubSalon`). Put the tests there. Do not add a project: `Salon.slnx` is outside where you may write. The owner has proposed that the line say so.
>
> ## What there is
> - `src/Salon.Cli/Program.cs`: exit codes ~16-21; `Usage` ~25-102 (describes `--detached` at ~98); `Main` ~104-206, which strips a leading `--detached` into `_detachedAs`; `Detach` ~355-373 prints `driving <id>` and turns output to `driver.out`; `NewDriver` ~402-417 calls `ChildProcesses.EndWithThisProcess` and sets `Driving` only when detached; `Report` ~865-902 prints the outcome and returns the exit code.
> - `src/Salon.Cli/TaskLauncher.cs`: `LaunchAsync` ~302-360 starts a process with pipes of its own and waits for the `driving` line or the end (a minute's patience). Without `ends`, a process that ends without that line is a failure, and only its stderr is kept, not its exit code. `StartAsync` ~111 puts a description in a temp file and passes provider options from salon.json.
> - `Driver.cs` invokes `Driving` once a command has the task in hand (~354, 396, 419, 459, 489, 656, 783).
>
> ## Cases to get right
> - Not every form of the six commands drives a task: `retry --after` only records (`TaskLauncher.RetryAfterAsync` ~75 already calls it with `--detached` and `ends: [Ok]`); `retry --waited` may end the wait and run nothing; `decide <id> revise` on a merged plan task is handled in process by `PlanCheck.SendBack` (~133); `answer` may only record. Each must still report its own result and exit code. Say which return at once.
> - A refusal or setup error before the task is in hand must still reach the person, with a non-zero exit code; say what codes the returning form gives, and keep Invalid apart from SetupFailed where you can.
> - `Elsewhere` (~375) hands a command to the build that started the task, and `HandOver.Run` passes the arguments on. An older installed build does not know `--wait`: it must never be handed an argument it refuses, and both ways of calling must work for such a task. `Elsewhere`'s list of known forms matches arguments exactly.
> - The child must run in the caller's current folder, so relative `--script` and `--description-file` paths and the repository found stay the same. It must not be tied to the caller: not by `EndWithThisProcess`, not by shared standard handles, and closing the shell must not end it. Test that the task goes on after the calling process is gone.
> - A caller already passing `--detached` (server, `salon start`, Desk and owner launches) keeps working and does not start a second process. Check every place in `src` that runs one of the six commands or calls `Program.Main` with one.
> - After returning at once the person needs the task's id and how to see how it stands; output after that goes to `driver.out`.
> - `abandon`, `merge`, `update` and the `plan` commands are not among the six: leave them as they are.
> - Existing tests that run these commands and read the outcome or exit code will need `--wait`.
>
> ## Words
> The usage text and `docs/salon/design.md` (see ~1491-1500 "a task is its own process", and ~1695 "`salon task`, `decide` and `resume` in a terminal are unchanged and need no server") say which commands return at once, how to wait, and what each exit code means. Look for other texts in `src` that tell a person to run one of these (`InterveneCommands.razor`, `DecideCommands.razor`, `Desk.cs`, `PlanCheck.cs`) and change only what has become false. `CLAUDE.md` is outside where you may write: do not edit it, and say in your last message what in it should change.
>
> DONE: the line holds, tests cover both ways of calling, and the existing tests pass. Change nothing outside `src/**`, `tests/**` and `docs/salon/design.md`.
>
> The step's line, as the user approved it: **Commands outlive the shell.** `Program.cs` and `TaskLauncher.cs` in `src/Salon.Cli` do what the person chose for the detached commands point under "Decided". The usage text and `design.md` say which commands return at once, how to wait, and what each exit code means. Tests in `Salon.Cli.Tests` cover both ways of calling.
>
> This is step SAL-PL-18n of the plan in docs/salon/plans/SAL-PL-18-loose-faults.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: **Commands outlive the shell** is built and step n is ticked. `task`, `resume`, `retry`, `decide`, `budget` and `answer` now start a process of their own and return once it has the task in hand. They print `task <id>: under way`, how to see it (`salon serve`) and the path to its `driver.out`.  ## How the commands behave  - **`--wait`:** given first or last on any of the six, it keeps the command in the shell with the same exit codes as before. It is stripped before any hand-over, so an older installed build never receives it. - **Forms that drive nothing:** these return when the work is done, with their own output and exit code. They are `retry --after`, `retry --waited` when it only ends a wait, an `answer` that only records, and `decide … revise` on a merged plan task. - **Refusals and setup errors:** the message and exit code still reach the caller. 1 means the command or workflow is not valid; 4 means it was refused or salon could not be set up. - **Exit codes without `--wait`:** 0 means the task is in hand and says nothing about how it ends. Scripts that need the outcome (2, 3 or 5) must add `--wait`. - **`--detached`:** callers that already pass it, such as the server and `salon start`, do not start a second process.  The usage text and `design.md` say the same. I changed no other texts in `src` that tell a person to run these commands, since none of those I checked became false.  ## Tests  There is no `Salon.Cli.Tests` project, so the new tests are in `tests/Salon.Host.Tests/HandOffTests.cs`. They cover: - a task going on after the calling process has exited - relative `--script` and `--description-file` paths from a subfolder - `--wait` first and last - refusals - an `answer` that only records - `--wait` being refused where it does not apply  I added `--wait` to existing tests that depend on the task having stopped, and the older-build hand-over test now checks both ways of calling.  The build passes. I ran selected test classes rather than the whole suite. The first run had one failure, a new test whose assertion also matched the usage text. I fixed the assertion, and the following run of Host test classes, 102 tests, passed.  ## Not verified  - Nobody closed a real terminal window; the test only shows the task surviving the caller's exit with its output streams closed. - Leaving the terminal on Linux or macOS (`setsid`) has not been run. - A shell or CI runner that kills a whole Windows job would probably still end the task. - No real older build was tried, only a stub. It receives `--detached`, as it already does from the server. - No test runs `retry --after`, `retry --waited` or the merged-task `revise` without `--wait`. They return their result the same way as the tested `answer`. - Relayed output with non-ASCII characters might be garbled on Windows. - Pressing Ctrl+C before the command returns may not stop the task from starting.  ## For `CLAUDE.md`  I may not edit it. Under "A task that waits", after the command list, I suggest adding:  > `task`, `resume`, `retry`, `decide`, `budget` and `answer` return once a process of their own has the task in hand; closing the shell does not end it. `--wait`, first or last, keeps the command in the shell until the task stops, and only then does the exit code say how it stopped. A form that drives nothing returns with its own result. | 287066 | fcbbb81c |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | passed: - No blocking findings. Without --wait, the six commands (task, resume, retry, decide, budget, answer) now hand over to a process of their own. That process starts in the caller's current folder with pipes of its own and CreateNoWindow; KeepStandardHandles stops it inheriting the caller's handles, and elsewhere than Windows it calls setsid. The caller sees what the process says until the `driving` line, then prints the task's id, says `salon serve` shows how it stands, and gives the path of driver.out. A command that drives no task (retry --after, a wait that ends without a retry, an answer that leaves the task waiting, decide revise on a merged plan task, or any refusal) passes on the process's output and exit code. Invalid (1) and SetupFailed (4) stay apart, and HandOffTests covers this. - --wait, given first or last, is taken off before Elsewhere sees the arguments, so an older build is handed either the plain form (with --wait) or the `--detached` form (without it), never --wait itself. The InstallTests theory A_command_for_a_task_of_another_installed_build_is_handed_to_that_build checks both forms against a stub. Commands that already start with --detached (the server, start, Desk and owner launches in TaskLauncher.cs) skip the hand-over, and `--detached … --wait` is refused. abandon, merge, update and the plan commands are unchanged. - Tests ran. HandOffTests (process tier, 7 tests) passes. One of them checks that the task reaches its gate after the calling process has gone, in a driver process that is not the caller, with relative --script and --description-file paths. InstallTests.A_command_for_a…, TaskLockTests, RetryAfterCliTests and CliTests also pass (93 tests). The checks' first tier passed as well. - Usage text and design.md say which commands return at once, how to wait, what each exit code means, and what --detached is for. The plan's step n is ticked, and the step is built whole. No text in InterveneCommands.razor, DecideCommands.razor, TaskQuestions.razor, Desk.cs or PlanCheck.cs became false: they name commands that still work. Desk.cs only names `retry --after`, which returns its own result. - Not verified: that closing a real terminal leaves the task running. The tests only show that the task outlives its caller. Not a defect, for a later look: on Windows, a caller that is itself inside a kill-on-close job (such as an agent's shell under a driver that called EndWithThisProcess) would still take the new process with it. .NET's Process cannot break away from a job. The only command agents are told to run this way is `retry --after`, which drives nothing. - Left out because it lay outside where the author could write: CLAUDE.md should say that task, resume, retry, decide, budget and answer return once the task is in hand, and that a script reading how a task ended must pass --wait. Per the brief, the tests are in Salon.Engine.Tests and Salon.Host.Tests (HandOffTests.cs), not in a Salon.Cli.Tests project, because Salon.slnx could not be changed. | 136600 |  |

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 7,167 tests passed

## Tool calls

- implement attempt 1: `build` 1, `test` 2, `plan_step` 1
- review attempt 1: `test` 2

## Session compressions

- implement attempt 1: 1

## Files reported changed

- `docs/salon/design.md`
- `src/Salon.Cli/ChildProcesses.cs`
- `src/Salon.Cli/Program.cs`
- `src/Salon.Cli/TaskLauncher.cs`
- `tests/Salon.Engine.Tests/AddressEngineTests.cs`
- `tests/Salon.Engine.Tests/RetryAfterTests.cs`
- `tests/Salon.Engine.Tests/ReviewFixTests.cs`
- `tests/Salon.Engine.Tests/SummaryAndCliTests.cs`
- `tests/Salon.Host.Tests/DeskTests.cs`
- `tests/Salon.Host.Tests/DeskTurnTests.cs`
- `tests/Salon.Host.Tests/HandOffTests.cs`
- `tests/Salon.Host.Tests/InstallTests.cs`
- `tests/Salon.Host.Tests/MachineTests.cs`
- `tests/Salon.Host.Tests/TaskLockTests.cs`
- `tests/Salon.Host.Tests/TwoDriverQueueTests.cs`
