---
task: 20261218-2045-reviewed
address: SAL-TK-562
workflow: reviewed
stopped: gate
started: 2026-12-18T09:45:24Z
ended: 2026-12-18T09:57:48Z
branch: sal/tk-562
base: 603baa196bd686742a2ea5960cc6a9e32688e698
tokens: 505799
by-model: claude-opus-5-5=72419, claude-sonnet-5-5=360961
budget: 0
---

# Task 20261218-2045-reviewed

## Task

> A task is continued by the installed build, not by the build that started it.
>
> The person, 2026-12-18: "Resuming a task should resume on the built salon version, not a pinned version."
>
> Why: NOV-TK-16 in Nova started on build 3bf3be5cf145. When the person answered its question at the page, salon handed the task over to that build, which refused the repository's current `salon.json` (a `specialist` entry in `roleModels`, valid for the installed build) and left the task with nothing driving it. The resumed task would also have missed what landed since its build. The friction is written up in `docs/salon/tasks/20261218-2010-pinned-build-resume/summary.md`: read it first.
>
> What to change:
> - Today `Program.Elsewhere` in `src/Salon.Cli/Program.cs`, with `HandOver.Choose` in `src/Salon.Cli/HandOver.cs`, hands every command that `IsHandable` lists (`resume`, `decide`, `retry`, `update`, `decline`, `budget`, `answer`) to the build named by the task's `task.json`. Every one of these continues on the build in use instead. Remove the hand-over and what only it needs (`HandOver`, `InEarlierWords` and the like, if nothing else uses them), and the tests of it.
> - Find every other path that continues a task on its starting build, such as an answer, a decision or a resume from the page or a Specialist reaching the CLI through the server, and make it use the build in use too.
> - The build in use must read a task's log and files written by an older build. A test shows it reading each kind of event a resumed task meets. Where it cannot read an older task, the refusal names the task, the build that wrote it and what it could not read, and says what to do.
> - The log records which build continued the task, so a reader can tell that attempts ran on different builds. Decide whether `task.json`'s `version` keeps the starting build or names the build now driving it, and say which in your last message.
> - `docs/salon/manual/installing.md` says: "A task stays on the build that started it. `decide` and `resume` hand over to that build." Change it to the new rule, and any concept or manual page that says the old one (`grep -rn "hand over\|hands over\|build that started" docs/salon`).
>
> Tests: first tier, on the simulated repository and the stand-ins, per AGENTS.md "What to test". A process test only where a command started as a process is what is tested, with the reason why the first tier will not do.
>
> Not in scope: Nova's config, and the follow-up in the summary.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: A task is now continued by the build in use, not the build that started it. The hand-over code and its tests are gone. The page, the server and Specialists already ran the server's own program, so nothing else needed changing there.  - **Older tasks:** if this build can't read a task's `events.jsonl`, `task.json` or `workflow.json`, it refuses and writes nothing. The message names the task, the build that wrote it, the file and the fault. It says to `salon install` that build, restart `salon serve` and continue, or to start again. A running task isn't stopped by a `decline` that gets refused. - **`task.json` `version`:** it keeps the **starting** build. - **Which build continued:** each attempt's `stepStarted` already records the build that ran it, so I added no new event. A move that runs no attempt, such as approving the last gate or declining, records no build.  **Tests:** the build passes. The 9 new tests pass, as do the install tests (including the slow ones) and the tier and architecture checks I selected. I did not run the whole suite.  **Not verified:** I had no real log from an older build. The tests use events with only their required fields, and a new log with newer fields stripped out. Plan logs and kept replies aren't covered by the new refusal.  **For you to do:** - **Docs:** I couldn't edit them from this step. In `docs/salon/manual/installing.md`, replace "A task stays on the build that started it. `decide` and `resume` hand over to that build." with:   > A task is continued by the build in use, whichever build started it: a command line by the build it runs, the page by the build `salon serve` runs, so restart the server after an install. A task whose files that build cannot read is refused, saying what to do. - **Concept page:** in `docs/salon/concepts/SAL-CN-3-escalation.md`, delete the sentence starting "Like `retry` and `resume` it is handed to the build that started the task". - **Server restarts:** a `salon serve` left running after an install still continues tasks on its old build. That falls short of "resume on the built version" until you restart it. Having the server start the installed version instead would be a sensible follow-up. | 360961 | 2b703dcf |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | passed: - follow-up: installing.md and SAL-CN-3 still state the old rule   The task asks for `docs/salon/manual/installing.md:26` ("A task stays on the build that started it. `decide` and `resume` hand over to that build.") and every concept or manual page that says the old rule to be changed. The `reviewed` workflow's implement step may write only `src/**` and `tests/**`, so the docs are unchanged. The work is not complete until they are edited, by hand or by a docs task. Two places need it: installing.md:26, and `docs/salon/concepts/SAL-CN-3-escalation.md`, in the 'In a plan' section, where "Like `retry` and `resume` it is handed to the build that started the task, and a task started by a build from before the command cannot be brought up to date." should go. Both clauses of that sentence are now wrong. The implementer's suggested wording for installing.md is accurate against the code. - follow-up: A server left running after an install keeps its old build   Moves made at the page now run on the build that `salon serve` runs (OtherSalon is this build again). A server started before `salon install` therefore still continues tasks on the old build until it is restarted. That falls short of the person's words (2026-12-18), "resume on the built salon version", for the page path, which is the one NOV-TK-16 took. Possible fixes: have the server notice a change to `salon/current` and restart, or have it start the version in use for task moves. - unverified: Changed process-tier InstallTests not run in this review   `InstallTests.A_task_started_by_another_build_is_continued_by_the_build_that_is_asked` (new row "ffffffffffff") is in the process tier and needs an installed build, so I did not run it. The implementer says it passed. Its comment gives the reason it needs a process: the version is built into the program, and only an installed build has one that differs. That reason holds. The first-tier OlderTaskTests and the tier and real-use checks passed when I ran them. | 144838 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `0043A8C18ABB9E01`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 8,533 tests passed

## Tool calls

- implement attempt 1: `read_file` 49, `search_files` 65, `delete` 1, `build` 2, `test` 3, 2 refused
- review attempt 1: `read_file` 10, `search_files` 14, `list_files` 2, `test` 1, 1 refused

## Session compressions

- implement attempt 1: 1

## Friction

- refused: implement attempt 1: `read_file` refused 2 times: "This file has 2 part(s)."
- refused: review attempt 1: `read_log` refused once: "The task's description does not cite SAL-TK-562, so its log is not given."
- review finding: review attempt 1: passed with findings: "- follow-up: installing.md and SAL-CN-3 still state the old rule   The task asks for `docs/salon/manual/installing.md:26` ("A task stays on the build that started it. `decide` and `resume` hand over to that build.") and every concept or manual page that says the old rule to be changed. The `reviewed` workflow's implement step may write only `src/**` and `tests/**`, so the docs are unchanged. The work is not complete until they are edited, by hand or by a docs task. Two places need it: installing.md:26, and `docs/salon/concepts/SAL-CN-3-escalation.md`, in the 'In a plan' section, where "Like `retry` and `resume` it is handed to the build that started the task, and a task started by a build from before the command cannot be brought up to date." should go. Both clauses of that sentence are now wrong. The implementer's suggested wording for installing.md is accurate against the code. - follow-up: A server left running after an install keeps its old build   Moves made at the page now run on the build that `salon serve` runs (OtherSalon is this build again). A server started before `salon install` therefore still continues tasks on the old build until it is restarted. That falls short of the person's words (2026-12-18), "resume on the built salon version", for the page path, which is the one NOV-TK-16 took. Possible fixes: have the server notice a change to `salon/current` and restart, or have it start the version in use for task moves. - unverified: Changed process-tier InstallTests not run in this review   `InstallTests.A_task_started_by_another_build_is_continued_by_the_build_that_is_asked` (new row "ffffffffffff") is in the process tier and needs an installed build, so I did not run it. The implementer says it passed. Its comment gives the reason it needs a process: the version is built into the program, and only an installed build has one that differs. That reason holds. The first-tier OlderTaskTests and the tier and real-use checks passed when I ran them."

## Files reported changed

- `src/Salon.Cli/Composition.cs`
- `src/Salon.Cli/EvalCommand.cs`
- `src/Salon.Cli/OtherSalon.cs`
- `src/Salon.Cli/Program.cs`
- `src/Salon.Cli/SalonHome.cs`
- `src/Salon.Engine/Driver.cs`
- `src/Salon.Engine/Setup.cs`
- `src/Salon.Engine/TaskReading.cs`
- `tests/Salon.Engine.Tests/OlderTaskTests.cs`
- `tests/Salon.Host.Tests/InstallTests.cs`
