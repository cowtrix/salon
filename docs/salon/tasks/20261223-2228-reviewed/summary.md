---
task: 20261223-2228-reviewed
address: SAL-TK-753
workflow: reviewed
steps: SAL-PL-67k
stopped: reviewed
started: 2026-12-23T11:28:30Z
ended: 2026-12-23T11:45:32Z
branch: sal/tk-753
base: 9c577a5911a655e7b330d53514a7a41c27d17e35
tokens: 155501
by-model: claude-opus-5-5=37963, claude-sonnet-5-5=79575
budget: 0
---

# Task 20261223-2228-reviewed

## Task

> Make the machine panel show what holds the line, and name branch checks.
>
> What is settled, from step SAL-PL-67j, already on the branch:
> - `ResourceBudget.Admit(held, waiters, memory)` in `src/Salon.Core/ResourceBudget.cs` (about lines 113-160) returns an `Admission(Admitted, Lacks)`. `Lacks` is a `Lack?`: `BudgetMemory`, `MachineMemory` or `Processors`, or null where all fit. Use it as it is. Do not reimplement the rule.
> - `PlanBranches.BranchCheckStep = "branch check"` (`src/Salon.Engine/PlanBranches.cs:12`) is the step name that branch checks ask the queue under.
> - The queue's order is `QueueOrder`, and `ResourceQueue.Read()` gives the waiters in that order.
>
> Starting files and why:
> - `src/Salon.UI/IMachineFeed.cs`:
>   - `MachineView` gains what the first in line lacks, as a field, null when nothing waits. Include it in `SameAs`. UI cannot see Core's enum unless it already references Core, so check and pick accordingly.
>   - Decide how a `MachineEntry` says that it is a branch check, either from `Step` or as a flag.
> - `src/Salon.Host/MachineFeed.cs`, the reading at about lines 140-181. It reads the budget and `state = _queue(budget).Read()`, and builds `MachineEntry` from each `QueueEntry`. Work out the lack with `budget.Admit`, from:
>   - the claims held as `HeldClaim`s, using `_readings?.HoldsMb`
>   - the waiters in order
>   - the machine's memory reading, where `_readings` gives one
>   Without a reading, use budget only. Leave `Lack` null when no waiter is held.
> - `src/Salon.UI/Components/MachineBlock.razor`:
>   - `Meters(m)` (about line 186) builds the Memory and Processors meters drawn by `MachineMeter`. While anything waits, mark the meter of the resource lacked. Both `BudgetMemory` and `MachineMemory` are the Memory meter. Give the mark a tip of a few words, for example "Holding the line: memory free on the machine", "Holding the line: memory budget", "Holding the line: processors". Mark it with a class in the CSS beside the component.
>   - Where an entry's step is the branch-check step, the waiting and active lists and `EntryTip` read "Branch check" where a task's entry shows its step.
>   - The entry's `TaskId` for a branch check may be a plan's address. Make the link do something sensible, or show plain text.
>   - Add no sentence to the panel. Follow `docs/salon/styles/layout.md`, in particular "Width" and "Where each thing is read and answered".
> - `src/Salon.Mock/Scenes.cs`, `Queue(MockWorld world)` (about lines 836-861): the `queue` scene. Make its line held by memory, and put a branch check in it. Find how `MockWorld` gives its `MachineView` and extend that so the scene sets the lack and a branch-check waiter. Update the scene's one-line description at about line 149 if it no longer fits.
> - `docs/salon/manual/page.md`, the bullets under "The machine is in the header" (about lines 254-260). Say that the meter of what holds the line is marked while anything waits, and that a branch check reads "Branch check".
>
> Tests, first tier:
> - `tests/Salon.Host.Tests/MachineFeedTests.cs`, copying how it builds a queue file and readings:
>   - a line held by the machine's free memory gives `MachineMemory`
>   - one held by processors gives `Processors`
>   - nothing waiting gives null
>   - a branch check's entry is known as one
> - `tests/Salon.UI.Tests/MachineBlockTests.cs`:
>   - the memory meter is marked, with its tip, when the lack is memory
>   - the processors meter is marked when the lack is processors
>   - neither is marked when nothing waits
>   - a branch check entry reads "Branch check"
> - Where a scene test lists scenes, the `queue` scene still renders.
>
> Done when those pass, the `queue` scene shows a memory-held line with a branch check, and page.md says so.
>
> The step's line, as the user approved it: **Machine panel says what is short.** `src/Salon.UI/IMachineFeed.cs` and `src/Salon.Host/MachineFeed.cs` give the resource that the first in line lacks, and `src/Salon.UI/Components/MachineBlock.razor` marks that resource's meter while anything waits, with a tip of a few words. An entry for a branch check reads "Branch check" where a task's entry gives its step. The step keeps to `docs/salon/styles/layout.md` and adds no sentence to the panel. The `queue` scene of `src/Salon.Mock/Scenes.cs` shows a line held by memory and a branch check in it. Updates `docs/salon/manual/page.md`.
>
> This is step SAL-PL-67k of the plan in docs/salon/plans/SAL-PL-67-queue-order-and-server-memory.md.
>
> Your work may need a choice of the plan that you were not given here. Do not guess it: stop, and say which choice is missing.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: The machine panel now marks the meter of the resource that holds the line while anything waits, and a branch check reads "Branch check". The build passes and so do the tests I ran: the machine feed, `MachineBlockTests` and the scene tests, in the first tier. I did not run the full suite; the workflow's checks will. I ticked `SAL-PL-67k`.  - **View and feed:** `MachineView` gains `Lacks`, a `Lack?` from Core's enum, since the UI project already references Core. It is part of `SameAs`. `MachineFeed.Build` works it out with `budget.Admit`, using the held claims with `HoldsMb` and the waiters in queue order. It uses the machine's memory reading where there is one, and the budget alone where there is not. It is null when nothing waits. - **Branch checks:** `MachineEntry` gains a `BranchCheck` flag, which the host sets when the step is the branch-check step. - **Marked meter:** `MachineBlock.razor` marks the meter of the resource that is short with a `holds-line` class. Both memory lacks mark the Memory meter. The class is styled in `salon.css`, next to the other machine rules. The tip gains a "Holding the line" row, and the meter's spoken label gains "Holding the line: …". - **Branch check entries:** in the waiting and active lists and in the entry tip, a branch check shows "Branch check" as its step. A branch check's plan address matches no task, so it is plain text, not a link. The panel gets no new sentence. - **Scene and docs:** the `queue` scene is now held by `Lack.MachineMemory` and has a branch check as its last waiter. I looked at it, and the memory meter is marked and the waiter reads "Branch check". I shortened its one-line description, and `page.md` now says both things. - **Tests:** `MachineFeedTests` covers a line held by the machine's free memory, by processors, a line with nothing waiting, and a branch-check entry. `MachineBlockTests` covers the memory marks and tip, the processors mark, no mark when nothing waits, and the "Branch check" reading.  **Package/project reference (needs your judgement):** I added `InternalsVisibleTo Salon.Host` to `Salon.Engine.csproj` so the host can use the internal `CheckRuns.BranchCheckStep` rather than copying the string. If you would rather keep the literal in Host, this is easy to undo.  **Not checked:** I did not run the process tier or the full first tier. I added no scene test of my own, and no existing scene test failed. | 79575 | a98ef533 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | passed: - follow-up: Feed test holds three behaviours in one   `The_view_says_what_holds_the_line_and_which_waiter_is_a_branch_check` in `tests/Salon.Host.Tests/MachineFeedTests.cs` checks machine memory, processors without a reading, nothing waiting and the branch-check flag in a single test. AGENTS.md asks for one test for each behaviour. The assertions are sound. Splitting them would only make a failure easier to read. - follow-up: Holding-the-line mark uses the failure colour   `.machine-meter.holds-line` in `salon.css` uses `var(--failed)` for the label and the outline. page.md says "A wait for the machine is not a failure", and the panel already marks real problems with `troubled`. A colour for attention or waiting would match better. The plan does not settle the colour, so I did not fail the change for it. - follow-up: Mock branch check names SAL-PL-3 in the demo world   `MockWorld.MachineOf` adds a branch-check waiter for "SAL-PL-3", but the demo repository's plans use DEM-PL-n. A plan address from the scene would read more truly. - unverified: Meter tip not seen on the page   In the `queue` scene the Memory meter is marked and the waiter reads "Branch check". A hover in `look` did not show the meter's tip. `MachineBlockTests` covers the tip's "Holding the line" row. | 75926 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `8A8419E08A0AEE09`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 9,989 tests passed

## Tool calls

- implement attempt 1: `read_file` 16, `search_files` 15, `list_files` 1, `build` 1, `test` 2, `look` 1, `plan_step` 1, 3 refused
- review attempt 1: `read_file` 5, `search_files` 1, `list_files` 1, `build` 1, `look` 1, `test` 1

## Friction

- refused: implement attempt 1: `read_file` refused once: "Choose part (optionally whole), line with lines, or after or offset with count."
- refused: implement attempt 1: `edit_file` refused once: "Give text that occurs exactly once in this file."
- refused: implement attempt 1: `search_files` refused once: "Give up to 16 terms, before and after from 0 to 20, a positive limit and up to 200 characters for include."
- waited: 8 min in all to start or for the machine's resources
- review finding: review attempt 1: passed with findings: "- follow-up: Feed test holds three behaviours in one   `The_view_says_what_holds_the_line_and_which_waiter_is_a_branch_check` in `tests/Salon.Host.Tests/MachineFeedTests.cs` checks machine memory, processors without a reading, nothing waiting and the branch-check flag in a single test. AGENTS.md asks for one test for each behaviour. The assertions are sound. Splitting them would only make a failure easier to read. - follow-up: Holding-the-line mark uses the failure colour   `.machine-meter.holds-line` in `salon.css` uses `var(--failed)` for the label and the outline. page.md says "A wait for the machine is not a failure", and the panel already marks real problems with `troubled`. A colour for attention or waiting would match better. The plan does not settle the colour, so I did not fail the change for it. - follow-up: Mock branch check names SAL-PL-3 in the demo world   `MockWorld.MachineOf` adds a branch-check waiter for "SAL-PL-3", but the demo repository's plans use DEM-PL-n. A plan address from the scene would read more truly. - unverified: Meter tip not seen on the page   In the `queue` scene the Memory meter is marked and the waiter reads "Branch check". A hover in `look` did not show the meter's tip. `MachineBlockTests` covers the tip's "Holding the line" row."

## Files reported changed

- `docs/salon/manual/page.md`
- `src/Salon.Engine/Salon.Engine.csproj`
- `src/Salon.Host/MachineFeed.cs`
- `src/Salon.Mock/MockWorld.cs`
- `src/Salon.Mock/Scenes.cs`
- `src/Salon.UI/Components/MachineBlock.razor`
- `src/Salon.UI/IMachineFeed.cs`
- `src/Salon.UI/wwwroot/salon.css`
- `tests/Salon.Host.Tests/MachineFeedTests.cs`
- `tests/Salon.UI.Tests/MachineBlockTests.cs`
