---
task: 20261229-1322-reviewed
address: SAL-TK-1148
workflow: reviewed
steps: SAL-PL-108c
stopped: reviewed
started: 2026-12-29T02:22:53Z
ended: 2026-12-29T02:42:33Z
branch: sal/tk-1148
base: 168594a75bfa0dcb4b316368bdb6f59aa1aceb2d
tokens: 325836
by-model: claude-opus-5-6=89075, claude-sonnet-5-6=147686
budget: 0
---

# Task 20261229-1322-reviewed

## Task

> **Where to start**
>
> - `src/Salon.Engine/SpecialistRoom.cs`: the nested `SpecialistTools`. `Names` adds the tools that the grant in effect allows, and `CallAsync` dispatches. `Reads()` and `Read(tool, select)` are the pattern to copy: the grant is looked up again at each call, so a grant narrowed during a session refuses the next call. Do the same with `Effective?.Definition.Samples`.
> - `src/Salon.Core/SpecialistAgent.cs`: the constant for the tool's name goes here, beside `OwnTasks`. Keep it out of `Tools`, which every Specialist is offered.
> - `src/Salon.Tools.Mcp/McpToolServer.cs`: `BranchRead` is the method to copy. It has an optional `part` and passes it on with `Digits(part ?? 1)`.
> - `src/Salon.Engine/LandedPieces.cs`: `LandedPiece` has `Commit`, `From` and `To`; the diff is `IRepository.ReadDiff(From, To)`. Nothing uses the class or registers it yet. It keeps what it read between calls, so one instance must be shared: register it in `src/Salon.Engine/EngineServices.cs` as `LandedWork` is, and hand it to the room through `SpecialistRoomFactory` in `src/Salon.Engine/Factories.cs`.
>
> **What the code there does that matters here**
>
> - `LandedPieces.Since` asks the repository several questions for every landing after the given time. Called with the earliest time to find one commit, it would do that for the whole history. Add to `LandedPieces` a lookup by merge commit that reads the logs through the same cache and works out only the landings with that commit.
> - `Since` passes over a landing whose commits cannot be read. The tool should say that the changes could not be read, and not that the commit is no landing. `ReadDiff` returns null where it can produce no diff; refuse that too.
> - `TaskArchive.Change`, which the Desk's `task_changes` uses, cuts a diff at 200,000 characters. Parts taken from it would lose the end of a large landing, so read the diff from the repository.
> - `StepFiles.Page` in `src/Salon.Engine/StepFiles.Read.cs` divides a text into parts, says "Part 1 of 3" and does not split a surrogate pair. It is private and its refusal says "This file". Reuse or copy its arithmetic, whichever is smaller, with `Desk.ChangesLimit` as the size of a part.
>
> **Settled**
>
> - The diff is the whole difference between `From` and `To`. It includes salon's records under `docs/salon/tasks/` and `docs/salon/plan-runs/`, which `LandedPiece.Paths` leaves out. Do not filter them out; say so in the manual.
> - The commit is given as its full id. The landing need not be on the branch now checked out: being recorded as a landing is enough.
> - Two landings can have the same merge commit, because a task whose work was found merged already records the commit that the branch was at. Then answer with the diff of each, one after the other, each under its address and title, and divide the whole into parts.
> - The Specialist's standing text about samples is written by a later step, as are the draw and its turn. In the manual, "Samples of landed work" describes only the tool for now. Keep that heading exactly, as a later gate quotes the section by it.
>
> **Tests**
>
> Extend `tests/Salon.Engine.Tests/SpecialistReadingTests.cs`. Its `Define` writes the definition and needs a way to give `samples`, such as `"samples": { "everyHours": 24 }`. Copy these cases for the grant: `A_specialist_whose_definition_has_no_reads_is_offered_no_reading_and_refused_it`, `A_widened_reads_gives_nothing_until_the_person_is_shown_it_and_confirms` and `A_reads_narrowed_while_a_session_is_under_way_refuses_the_next_call`.
>
> For a landing, copy the helpers `Change` and `Land` of `tests/Salon.Engine.Tests/LandedPiecesTests.cs`: `Land` appends a `LandingMerged` to a plan's log, with no task to run. For the parts, land a file of well over 200,000 characters, read every part, and check that the parts without their headings join to exactly what `ReadDiff` gives. For the refusal, use an ordinary commit that is on the branch and that no log names.
>
> **Done when** those tests pass, a Specialist without `samples` is still offered exactly `SpecialistAgent.Tools`, and both places in `docs/salon/manual/server.md` are written.
>
> The step's line, as the user approved it: **Tool to read a landing's changes.** A Specialist whose grant in effect has `samples` is offered `landed_changes`, which takes a landing's merge commit and optionally a part number, and answers with the diff that `SAL-PL-108b` defines for that piece, in parts no longer than the Desk's `task_changes` answers (`Desk.ChangesLimit`). It refuses a commit that is not the merge commit of a recorded landing, so that it does not read arbitrary history, and refuses where the grant in effect no longer has `samples`, also within a session that began with them. A Specialist without samples is offered the tools it was offered before. The tool is served as the other Specialist tools are (`SpecialistRoom.SpecialistTools`, `src/Salon.Tools.Mcp/McpToolServer.cs`). The step begins a section "Samples of landed work" in `docs/salon/manual/server.md` that describes the tool, and adds `landed_changes`, for a Specialist with samples, to the list of the tools salon gives a Specialist under "A Specialist's conversation" there. Tests copy `tests/Salon.Engine.Tests/SpecialistReadingTests.cs` and are to catch: a diff whose later parts cannot be read; a commit of no landing being answered; and the tool being offered or answering without the grant.
>
> This is step SAL-PL-108c of the plan in docs/salon/plans/SAL-PL-108-sampling-of-landed-work.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-6 (high) | passed: `SAL-PL-108c` is built and ticked. A Specialist whose grant in effect has `samples` is now offered `landed_changes`, which returns the diff of a landing by its merge commit, in parts.  **What it does** - A commit that no log records as a landing is refused. So is a landing that changed only salon's records, or a plan's merge found already made. - A landing whose commits can't be read is reported as unreadable, not as "not a landing". - The grant is checked at every call, so removing `samples` also refuses calls in a session that began with them. A Specialist without `samples` is offered exactly `SpecialistAgent.Tools`. - Two landings with the same merge commit are answered together, each under its address and title. - `docs/salon/manual/server.md` has the new "Samples of landed work" section, and lists the tool under "A Specialist's conversation".  **Files the plan didn't list** - `LandedPieces.cs`: added a lookup by merge commit that shares the existing cache. - `EngineServices.cs` and `Factories.cs`: register `LandedPieces` once and pass it to the Specialist's room. - `StepFiles.Read.cs`: its paging method is now `internal`, so the tool reuses it instead of copying it.  **Checks:** the build passes, and so do the test classes I selected, including `SpecialistReadingTests` with the new cases and `LandedPiecesTests`. I didn't run the process tier, as nothing that starts git, salon or a server changed.  **Not verified:** no test calls `landed_changes` over the MCP server itself; the tests go through the room's tools.  **Part size:** the parts use the existing paging, so a part can be one character over 30,000 where an emoji or similar character falls on the boundary. The manual says "about 30,000". | 147686 | 882f3473 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-6 (high) | passed: - unverified: landed_changes was not called over the MCP server   Every new test calls the tool through `SpecialistRoom.Tools`. None goes through `LandedChanges` in `src/Salon.Tools.Mcp/McpToolServer.cs`. By reading, that method matches `BranchRead`: it passes `[commit, Digits(part ?? 1)]`, and the room takes exactly two arguments. The list of tools a session sees is filtered by `Names`. What to run: in the trial of `SAL-PL-108h`, have the Specialist call `landed_changes` with only the merge commit, then with `part` 2 on a landing whose diff is over 30,000 characters. Expect answers headed `Part 1 of <n>` and `Part 2 of <n>`. - follow-up: One line of the new manual section is not wrapped   In `docs/salon/manual/server.md`, "Samples of landed work", the second line of the bullet "It answers" runs to about 140 characters, while the rest of the section wraps at about 100. `SAL-PL-108d` completes this section and can wrap it then. The words are right. | 178150 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `D6FCBA3692F9235D`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 12,709 tests passed

## Tool calls

- implement attempt 1: `read_file` 13, `search_files` 17, `build` 1, `test` 2, `plan_step` 1
- review attempt 1: `read_file` 8, `search_files` 10, `test` 1

## Friction

- waited: 6 min in all to start or for the machine's resources
- review finding: review attempt 1: passed with findings: "- unverified: landed_changes was not called over the MCP server   Every new test calls the tool through `SpecialistRoom.Tools`. None goes through `LandedChanges` in `src/Salon.Tools.Mcp/McpToolServer.cs`. By reading, that method matches `BranchRead`: it passes `[commit, Digits(part ?? 1)]`, and the room takes exactly two arguments. The list of tools a session sees is filtered by `Names`. What to run: in the trial of `SAL-PL-108h`, have the Specialist call `landed_changes` with only the merge commit, then with `part` 2 on a landing whose diff is over 30,000 characters. Expect answers headed `Part 1 of <n>` and `Part 2 of <n>`. - follow-up: One line of the new manual section is not wrapped   In `docs/salon/manual/server.md`, "Samples of landed work", the second line of the bullet "It answers" runs to about 140 characters, while the rest of the section wraps at about 100. `SAL-PL-108d` completes this section and can wrap it then. The words are right."

## Files reported changed

- `docs/salon/manual/server.md`
- `src/Salon.Core/SpecialistAgent.cs`
- `src/Salon.Engine/EngineServices.cs`
- `src/Salon.Engine/Factories.cs`
- `src/Salon.Engine/LandedPieces.cs`
- `src/Salon.Engine/SpecialistRoom.cs`
- `src/Salon.Engine/StepFiles.Read.cs`
- `src/Salon.Tools.Mcp/McpToolServer.cs`
- `tests/Salon.Engine.Tests/SpecialistReadingTests.cs`
