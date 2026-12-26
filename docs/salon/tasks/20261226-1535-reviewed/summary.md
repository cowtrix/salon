---
task: 20261226-1535-reviewed
address: SAL-TK-930
workflow: reviewed
steps: SAL-PL-88a
stopped: reviewed
started: 2026-12-26T04:35:24Z
ended: 2026-12-26T05:22:22Z
branch: sal/tk-930
base: 9e8b821ac83aeb0d689fbb8883e535b174e3f6a0
tokens: 639596
by-model: claude-opus-5-6=119612, claude-sonnet-5-6=400372
budget: 0
---

# Task 20261226-1535-reviewed

## Task

> Why: a standing agent sees only its own checkout, so today a person has to paste text from other branches. Salon also runs on repositories far larger than its own, so cost matters as much as the answer.
>
> Settled on cost:
> - Nothing of a branch is copied or read until an agent first calls one of the three tools in a turn. A turn that calls none of them costs nothing. So what is given as `prepare` makes no copy: it only returns what removes the folders at the turn's end.
> - One copy of a tip, and the text loaded from it, serves every call of that turn that needs a copy. Resolve the tip at each call. A moved tip gets a copy of its own.
> - Calls of one turn may come at the same time. Two of them must not make two copies, or read a half-made one.
> - A copy left by a turn that was cut off is removed before the folder is used again.
> - Where the step's line says which tools read straight from the commit, follow it.
>
> Start here:
> - `src/Salon.Engine/StepFiles.cs`, with `StepFiles.Read.cs` and `StepFiles.Search.cs`: the parts, limits and refusals to keep. `For` returns null without `NeedsFileTools`, and `Collect` loads up to 64 MiB of text at once. The refusal "Give a path listed by list_files." names a tool these agents do not have: theirs is `branch_files`.
> - `src/Salon.SourceControl.Abstractions/ISourceControl.cs`: `ResolveBranch`, `BranchExists`, `Export`, `ReadFileAt`, `ListFilesAt` (one folder only) and `ListFilesUnder` (any depth).
> - `src/Salon.Engine/OwnerRoom.cs`, `CheckOut` and `Checkout`: the pattern for a folder that lasts one turn, with `Folders.Discard`. The owner's checkout stays as it is, and both are removed at the end.
> - `src/Salon.Engine/SpecialistRoom.cs`: it calls `host.RunTurnAsync` in two places, `RunTurnAsync` and `TakeTurnAsync`. Neither gives a `prepare` today, and both need it.
> - `src/Salon.Cli/Program.cs`, the Desk's loop that calls `host.RunTurnAsync(... room.Tools(host) ...)`: the Desk's turn is given here and not in `DeskRoom`, so its `prepare` goes here. The step's `Files:` item does not list this file; the change is needed and is inside the territory.
> - `src/Salon.Engine/ConversationHost.cs`, the `prepare` parameter of `RunTurnAsync`: when it runs and when its result is disposed of. A `prepare` that throws refuses the turn.
> - `src/Salon.Engine/DeskRoom.cs`, `DeskTools.CallAsync`: the line that calls `room.Remember(Squeezed(...))` for `Desk.TaskChanges` and others is where the branch answers are kept.
> - In all three rooms, `CallAsync` passes `BoardTools.All` to one shared object, `RoomBoard`. Serve the branch tools the same way.
> - `src/Salon.Tools.Mcp/McpToolServer.cs`: `ListFiles` and `BoardTools.Read` show how a tool with optional arguments is defined.
>
> Documents: no concept of the Desk or of a Specialist exists. SAL-CN-12 (`docs/salon/concepts/SAL-CN-12-plan-owner.md`) and `docs/salon/manual/server.md` are the ones to change, beside `evals.md`.
>
> Tests to change with the tools:
> - `tests/Salon.Core.Tests/DeskTests.cs` asserts the exact list of `Desk.Tools`. Another test there requires the standing text to hold each tool's name in backticks, so the new sentence in `desk.md` names all three.
> - `tests/Salon.Engine.Tests/OwnerNewsTests.cs` asserts the exact list of `Owner.Tools`.
>
> Tests to copy, for the new `tests/Salon.Engine.Tests/BranchReadingTests.cs`: the room tests the line names; `NoteDesk` and `DeskNoteCopyTests` in `DeskNoteToolTests.cs` for a note that copies what was read. Beside what the line asks for, show that a turn that calls none of the tools makes no copy, that a second search of the same tip in one turn makes no second copy, and that no folder is left after the turn, for each kind of agent.
>
> The step's line, as the user approved it: **Agents read a plan's or task's branch.** A plan's owner, a Specialist and the Desk get three salon tools that read the files of another branch at its tip: `branch_files(of, prefix)`, `branch_read(of, path, part)` and `branch_search(of, query, prefix)`. `of` is a plan address such as SAL-PL-86, a task address such as SAL-TK-920, or a task id. A new `src/Salon.Core/BranchTools.cs` defines the three names, as `BoardTools.All` does for the board's, and each of `Desk.Tools`, `SpecialistAgent.Tools` and `Owner.Tools` includes them. A new `src/Salon.Engine/BranchReading.cs` serves them in all three rooms. It takes a plan's branch from the plan's log and a task's branch from the task's log, and resolves the tip with `IRepository.ResolveBranch`. Nothing of a branch is copied or read before an agent calls one of the three tools in a turn. `branch_read` and `branch_files` make no copy: `branch_read` reads the one file from the commit with `IRepository.ReadFileAt`, and `branch_files` lists names from the commit with `IRepository.ListFilesUnder`. `branch_search` alone exports the tip, with `IRepository.Export`, into a folder of that conversation under salon's data folder, at the first search of that tip in the turn. That one copy, and the text read from it, serves every later search of the same tip in the turn. The answers are made by `StepFiles`, so the parts, the size of an answer, the 2 MiB limit of a file and the text-only rule of a read, and what a search says it left out, are as for steps. `branch_files` opens no file, so it may name a file that `branch_read` refuses, and its answer says so in one line. `StepFiles` gains what this needs, without regard to a provider's capabilities. Each answer begins with one line that gives the branch and commit read. A call after the tip has moved reads the new tip. The folders are removed when the turn ends, through the `prepare` argument of `ConversationHost.RunTurnAsync`, beside the owner's own checkout, and no agent's working directory changes. A plan that is not approved is refused with words that say it has no branch yet. A plan or task whose branch `BranchExists` denies is refused with words that say the branch is gone. An unknown address is refused. The tools write nothing to the repository. `DeskRoom` keeps what `branch_read` and `branch_search` answer, as it keeps what `task_changes` answers, so that a Desk's note cannot copy a task's output. The three names are added to `ProbeTools.Reading` in `src/Salon.Eval/ProbeTools.cs` and to the unscored tools of `docs/salon/manual/evals.md`, so that an eval does not score a branch read as the agent's act. `McpToolServer` defines the three tools. `desk.md`, `specialist.md` and `owner.md` each gain one separate sentence that says when to use them, as `docs/salon/styles/language.md` asks. SAL-CN-12 and `docs/salon/manual/server.md` say what the tools give. The tests that hold the exact list of the Desk's tools (`DeskTests`) and of an owner's tools (`OwnerNewsTests`) gain the three names. Tests with the simulated repository call each room's tools as an agent does, copying `SpecialistRoomTests`, `OwnerRoomTests` and `DeskRoomTests`. They catch: a Specialist that cannot read a file which exists only on a running plan's branch; an owner that cannot read a file which exists only on a task's branch; an answer from the old tip after the branch moved; a read that writes to the branch or the checkout; a gone branch answered as an empty one; a copy made in a turn that searches no branch; a second copy made for a second search of the same tip in one turn; and a Desk's note that copies a file read from a task's branch. A row beside `Calls_that_only_read_are_passed_over_and_only_the_first_other_is_scored` in `tests/Salon.Eval.Tests/ProbeTests.cs` catches a `branch_read` scored as the first act.
>
> This is step SAL-PL-88a of the plan in docs/salon/plans/SAL-PL-88-branch-reading-and-plan-changes.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-6 (high) | passed: `SAL-PL-88a` is built: a plan's owner, a Specialist and the Desk now have `branch_files`, `branch_read` and `branch_search`. The build passed and the selected test classes passed, including the new `BranchReadingTests`. I did not run the whole suite; the check step does that. I ticked the step in the plan.  **Changed outside the step's file list** - `src/Salon.Cli/Program.cs`: the Desk's turns are started there, so it has to pass `prepare` to remove the search copies when a turn ends. - `src/Salon.Engine/StepFiles.Read.cs`: the part of `StepFiles` that pages and limits a read is in this file. I added the method there that applies those rules to a file read from a commit.  **Not verified** - The tools have only run against the simulated repository, not real git or a live provider. - No test makes two calls at the same time. A lock guards the copy.  **One limitation** `branch_read` also refuses a valid text file that contains the Unicode replacement character (U+FFFD). The commit read returns decoded text, so that character is the only sign the file is not UTF-8. Fixing it means reading the raw bytes from the commit, which I noted as a follow-up in the report. | 400372 | e2b8cc69 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-6 (high) | passed: - follow-up: branch_read judges size and UTF-8 on already decoded text   `StepFiles.Content` (src/Salon.Engine/StepFiles.Read.cs) gets a string, because `IRepository.ReadFileAt` returns one. Two effects follow. (1) A valid UTF-8 file that contains U+FFFD is refused with "This file is not UTF-8 text", which is false for it; a step's read and `branch_search` both accept that file. The author disclosed this one. (2) `GitSourceControl.ReadFileAt` loads the whole blob into memory before the 2 MiB limit is applied, so a very large file in a large repository is read in full only to be refused. A read in `ISourceControl` that gives raw bytes up to a limit would mend both. The approved step names `ReadFileAt`, so this change need not do it. - follow-up: branch_files lists the whole commit for a narrow prefix   `BranchReading.List` calls `ListFilesUnder(commit, "")` and filters by prefix in memory. With a prefix such as `src/Salon.Core/De`, the folder part `src/Salon.Core` could be passed instead, and git would then walk only that folder. The answer would be the same and cheaper in a very large repository. It opens no file and makes no copy, so it is within the settled rules. - follow-up: No test holds that the Desk's loop passes PrepareTurn   In `BranchReadingTests.Turn` the desk case passes `prepare: desk.PrepareTurn` itself. The Specialist and owner cases go through their rooms' own `RunTurnAsync`. So taking `prepare: room.PrepareTurn` out of src/Salon.Cli/Program.cs would leave the search copies behind with no failing test. I read the line and it is right. - unverified: Two searches of one tip at the same time   No test makes two calls of one turn at once. By reading, `BranchReading.Search` holds `_gate` over the look-up, the discard, the export, the load and the add, so a second call waits and then uses the first call's copy, and a copy that failed half-way is never added. `Remove` takes the same lock. A test with two parallel `branch_search` calls on a new tip should show one export and two whole answers. - unverified: The three tools against real git and a live agent   Everything ran on the simulated repository. By reading, the git adapter's `Export` makes the missing parent folders and uses a temporary index, and `ListFilesUnder` accepts an empty folder name. To prove it, ask the Desk of a real repository to use `branch_files`, `branch_read` and `branch_search` on a running task. Expect each answer to begin with the task's branch and its tip commit, `git status` and the branch tips to be unchanged, and no `branches` folder in the Desk's conversation folder after the turn. | 239224 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `87EA5DAA4A0328F6`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 11,295 tests passed

## Tool calls

- implement attempt 1: `read_file` 53, `search_files` 80, `list_files` 2, `build` 3, `test` 2, `plan_step` 1, 3 refused
- review attempt 1: `read_file` 13, `search_files` 15, `test` 1, 4 refused

## Session compressions

- implement attempt 1: 2

## Friction

- refused: implement attempt 1: `search_files` refused 2 times: "Give up to 16 terms, before and after from 0 to 20, a positive limit and up to 200 characters for include."
- refused: implement attempt 1: `read_file` refused once: "Give a path listed by list_files."
- compressed: implement attempt 1: session compressed 2 times; tokens before each: 171516, 171468
- waited: 24 min in all to start or for the machine's resources
- refused: review attempt 1: `read_file` refused once: "This file has 4 part(s). Give part from 1."
- refused: review attempt 1: `search_files` refused 3 times: "Give up to 16 terms, before and after from 0 to 20, a positive limit and up to 200 characters for include."
- review finding: review attempt 1: passed with findings: "- follow-up: branch_read judges size and UTF-8 on already decoded text   `StepFiles.Content` (src/Salon.Engine/StepFiles.Read.cs) gets a string, because `IRepository.ReadFileAt` returns one. Two effects follow. (1) A valid UTF-8 file that contains U+FFFD is refused with "This file is not UTF-8 text", which is false for it; a step's read and `branch_search` both accept that file. The author disclosed this one. (2) `GitSourceControl.ReadFileAt` loads the whole blob into memory before the 2 MiB limit is applied, so a very large file in a large repository is read in full only to be refused. A read in `ISourceControl` that gives raw bytes up to a limit would mend both. The approved step names `ReadFileAt`, so this change need not do it. - follow-up: branch_files lists the whole commit for a narrow prefix   `BranchReading.List` calls `ListFilesUnder(commit, "")` and filters by prefix in memory. With a prefix such as `src/Salon.Core/De`, the folder part `src/Salon.Core` could be passed instead, and git would then walk only that folder. The answer would be the same and cheaper in a very large repository. It opens no file and makes no copy, so it is within the settled rules. - follow-up: No test holds that the Desk's loop passes PrepareTurn   In `BranchReadingTests.Turn` the desk case passes `prepare: desk.PrepareTurn` itself. The Specialist and owner cases go through their rooms' own `RunTurnAsync`. So taking `prepare: room.PrepareTurn` out of src/Salon.Cli/Program.cs would leave the search copies behind with no failing test. I read the line and it is right. - unverified: Two searches of one tip at the same time   No test makes two calls of one turn at once. By reading, `BranchReading.Search` holds `_gate` over the look-up, the discard, the export, the load and the add, so a second call waits and then uses the first call's copy, and a copy that failed half-way is never added. `Remove` takes the same lock. A test with two parallel `branch_search` calls on a new tip should show one export and two whole answers. - unverified: The three tools against real git and a live agent   Everything ran on the simulated repository. By reading, the git adapter's `Export` makes the missing parent folders and uses a temporary index, and `ListFilesUnder` accepts an empty folder name. To prove it, ask the Desk of a real repository to use `branch_files`, `branch_read` and `branch_search` on a running task. Expect each answer to begin with the task's branch and its tip commit, `git status` and the branch tips to be unchanged, and no `branches` folder in the Desk's conversation folder after the turn."

## Files reported changed

- `docs/salon/concepts/SAL-CN-12-plan-owner.md`
- `docs/salon/manual/evals.md`
- `docs/salon/manual/server.md`
- `src/Salon.Cli/Program.cs`
- `src/Salon.Core/BranchTools.cs`
- `src/Salon.Core/Desk.cs`
- `src/Salon.Core/Owner.cs`
- `src/Salon.Core/SpecialistAgent.cs`
- `src/Salon.Core/Texts/desk.md`
- `src/Salon.Core/Texts/owner.md`
- `src/Salon.Core/Texts/specialist.md`
- `src/Salon.Engine/BranchReading.cs`
- `src/Salon.Engine/DeskRoom.cs`
- `src/Salon.Engine/OwnerRoom.cs`
- `src/Salon.Engine/SpecialistRoom.cs`
- `src/Salon.Engine/StepFiles.Read.cs`
- `src/Salon.Engine/StepFiles.cs`
- `src/Salon.Eval/ProbeTools.cs`
- `src/Salon.Tools.Mcp/McpToolServer.cs`
- `tests/Salon.Core.Tests/DeskTests.cs`
- `tests/Salon.Engine.Tests/BranchReadingTests.cs`
- `tests/Salon.Engine.Tests/OwnerNewsTests.cs`
- `tests/Salon.Eval.Tests/ProbeTests.cs`
