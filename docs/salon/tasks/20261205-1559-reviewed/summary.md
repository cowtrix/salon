---
task: 20261205-1559-reviewed
address: SAL-TK-236
workflow: reviewed
steps: SAL-PL-19n
stopped: reviewed
started: 2026-12-05T04:59:29Z
ended: 2026-12-05T05:19:22Z
branch: sal/tk-236
base: 5b44227d2f618e47bf0fe0c4b2210034af62b253
tokens: 200947
by-model: claude-opus-5-5=30637, claude-sonnet-5-5=139673
budget: 0
---

# Task 20261205-1559-reviewed

## Task

> The person asked of the resource queue display: "Rename "Holding" to "Active"" and "Show running command". The command is the command line salon runs while it holds the claim.
>
> Writing it:
> - `src/Salon.Engine/ResourceQueue.cs`: `ResourceRequest` and `QueueEntry` gain an optional command, and `ClaimAsync` copies it into the entry. Make it trailing and defaulted: many tests under `tests/Salon.Engine.Tests` and `tests/QueueProbe` construct `ResourceRequest` and should not need to change. The queue file is shared by every salon process on the machine, so a file whose entries have no command must still read (`ReadState` must not require it).
> - `src/Salon.Engine/PlanBranches.cs` (the `queue.ClaimAsync` call): what runs is `selected ?? config.Checks[name]`.
> - `src/Salon.Engine/StepTools.cs` (about lines 265-340): what runs is `plan.CommandLine`, which for `look` is the serving command. Take care with `_places.Take(kind)`: a place kept from a call that was answered "still waiting" holds that earlier call's request, and a later call of the same kind may run a different command line (a test with another selection, say). The command the queue shows for a held claim must be the one that is actually run; add a test for that case.
>
> Carrying and showing it:
> - `src/Salon.Host/MachineFeed.cs` (`Entry`) and `src/Salon.UI/IMachineFeed.cs` (`MachineEntry`, optional, null where the queue has none). `MachineView.SameAs` compares entries by record equality; keep it so that a changed command counts as a change.
> - `src/Salon.UI/Components/MachineBlock.razor`: the heading "Holding" becomes "Active". Each running claim shows its command, cut to its row and whole in the tip; an entry with no command shows nothing for it. Only running claims are asked to show it; `Rest` is shared with the waiters, so mind that. A command line can be long and may hold line breaks: the row must not grow or widen the sidebar. Use the plain `data-tip` the block already uses; the tooltip system is reworked by later steps of this plan.
>
> Mock: in `src/Salon.Mock`, the claims shown are made in `MockWorld.MachineOf` (not in the mock machine feed). Give the claims of the `half-held` scene (`Scenes.cs`) commands, long enough that the cut shows. The mock does no I/O and reads no clock.
>
> Tests: that the command is written to the queue's file from the claim (including from the tool and check paths), that a queue file without one still reads, and what the block shows (command in the row, whole in the tip, none where there is none). `tests/Salon.UI.Tests/MachineBlockTests.cs` asserts the headings `["Holding", "Waiting"]` and has to say "Active". Done when the build and the whole test suite pass.
>
> The step's line, as the user approved it: **The queue shows the command.** `ResourceRequest` and `QueueEntry` in `src/Salon.Engine/ResourceQueue.cs` gain an optional command, which `StepTools.cs` and `PlanBranches.cs` fill with the command line to be run; `MachineFeed` and `MachineEntry` carry the command to `MachineBlock.razor`, which heads running claims "Active" and shows each one's command, cut in the row and whole in the tip. Tests check that the command is written, that a queue file without one still reads, and what the block shows. `src/Salon.Mock` gives the claims of `half-held` commands.
>
> This is step SAL-PL-19n of the plan in docs/salon/plans/SAL-PL-19-observations-of-the-page.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: The queue now records the command line salon runs under each claim, and the machine block shows it. Running claims are headed "Active", and each shows its command cut to one row, with the whole line in the tip. I ticked `SAL-PL-19n`.  **What changed** - **Queue:** `ResourceRequest` and `QueueEntry` have an optional trailing `Command`. `PlanBranches.cs` fills it with `selected ?? config.Checks[name]`, and `StepTools.cs` with `plan.CommandLine`. Queue files without it still read. - **Kept places:** a place kept from an earlier "still waiting" call carries that call's command line. I added `IResourceClaim.Runs(commandLine)`, which `StepTools` calls once the claim is granted, to rewrite the held entry. It does nothing by default, so the test fakes didn't need changing. If the queue file can't be rewritten, the command still runs and only the displayed line is out of date. - **Page and mock:** `MachineFeed` and `MachineEntry` carry the command to `MachineBlock.razor`, with a `.machine-command` style in `salon.css`. Only running claims show it. The `half-held` scene has a long command. - **Tests:** they cover writing the command to the file, reading a file without one, the check, tool and look paths, and the kept-place case (granted before and after the second call arrives). They also cover the feed and what the block shows, including that a changed command counts as a changed view.  **Limits** - If a kept place is granted while no call is waiting on it, the queue shows the earlier call's command under "Active" until the next call takes it, or the two-minute grace ends. Nothing is actually running during that time. - While such a place is still waiting, its entry also keeps the earlier command. Waiting entries don't show commands, so this isn't visible. - A salon process from before this change that rewrites the shared queue file will drop other processes' commands. Those claims then show none.  **Verification:** the build passed. The tests I selected by name passed (210, none failed), but I didn't run the whole suite; salon's checks run the first tier after this step. I looked at `half-held` in the browser: the command is cut within its row, the sidebar doesn't widen, and hovering shows the whole line. | 139673 | 2c1672ec |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | passed: - The change is correct and complete. Requests and queue entries carry an optional command that is trailing and defaulted. The check path sends `selected ?? config.Checks[name]` and the tool path sends `plan.CommandLine`, which for `look` is the serving command. - Kept places are handled: once a claim is granted, `StepTools` calls `held.Runs(plan.CommandLine)`, which rewrites the held entry's command when it differs. `ToolQueueTests.The_queue_shows_the_command_that_runs_in_a_place_an_earlier_call_asked_for` tests this both when the claim is granted before the later call and when it is granted after it. - A queue file whose entries have no command still reads (`A_queue_file_whose_entries_have_no_command_still_reads`). Writing the command to the file is tested directly, and the check and tool paths are tested through the requests they make. - `MachineEntry.Command` keeps record equality, so a changed command counts as a change; tests in the host and UI check this. `MachineBlock` heads the list 'Active' and shows the command only for running claims, after `Rest`, so waiters show none. The row cuts the command with ellipsis and `white-space: nowrap`, which also flattens line breaks, and the tip holds it whole. - I looked at the `half-held` scene with the block opened: the row is cut, the tip shows the whole command, and the sidebar does not widen. - Minor, not blocking: the internal method `ResourceQueue.Rename` changes a claim's command, not its name, so `Rename` reads oddly. `IResourceClaim.Runs` has a default body that does nothing, so test fakes need no change. - Ticking SAL-PL-19n in the plan matches what was built. I ran a build, which passed. I did not rerun the tests myself; the task's check ran the first tier and all 7,396 tests passed. | 61274 |  |

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 7,396 tests passed

## Tool calls

- implement attempt 1: `build` 1, `test` 1, `look` 1, `plan_step` 1
- review attempt 1: `build` 1, `look` 1

## Friction

- review finding: review attempt 1: passed with findings: "- The change is correct and complete. Requests and queue entries carry an optional command that is trailing and defaulted. The check path sends `selected ?? config.Checks[name]` and the tool path sends `plan.CommandLine`, which for `look` is the serving command. - Kept places are handled: once a claim is granted, `StepTools` calls `held.Runs(plan.CommandLine)`, which rewrites the held entry's command when it differs. `ToolQueueTests.The_queue_shows_the_command_that_runs_in_a_place_an_earlier_call_asked_for` tests this both when the claim is granted before the later call and when it is granted after it. - A queue file whose entries have no command still reads (`A_queue_file_whose_entries_have_no_command_still_reads`). Writing the command to the file is tested directly, and the check and tool paths are tested through the requests they make. - `MachineEntry.Command` keeps record equality, so a changed command counts as a change; tests in the host and UI check this. `MachineBlock` heads the list 'Active' and shows the command only for running claims, after `Rest`, so waiters show none. The row cuts the command with ellipsis and `white-space: nowrap`, which also flattens line breaks, and the tip holds it whole. - I looked at the `half-held` scene with the block opened: the row is cut, the tip shows the whole command, and the sidebar does not widen. - Minor, not blocking: the internal method `ResourceQueue.Rename` changes a claim's command, not its name, so `Rename` reads oddly. `IResourceClaim.Runs` has a default body that does nothing, so test fakes need no change. - Ticking SAL-PL-19n in the plan matches what was built. I ran a build, which passed. I did not rerun the tests myself; the task's check ran the first tier and all 7,396 tests passed."

## Files reported changed

- `src/Salon.Engine/PlanBranches.cs`
- `src/Salon.Engine/ResourceQueue.cs`
- `src/Salon.Engine/StepTools.cs`
- `src/Salon.Host/MachineFeed.cs`
- `src/Salon.Mock/MockWorld.cs`
- `src/Salon.Mock/Scenes.cs`
- `src/Salon.UI/Components/MachineBlock.razor`
- `src/Salon.UI/IMachineFeed.cs`
- `src/Salon.UI/wwwroot/salon.css`
- `tests/Salon.Engine.Tests/CheckQueueTests.cs`
- `tests/Salon.Engine.Tests/LookToolTests.cs`
- `tests/Salon.Engine.Tests/ResourceQueueTests.cs`
- `tests/Salon.Engine.Tests/ToolQueueTests.cs`
- `tests/Salon.Host.Tests/MachineFeedTests.cs`
- `tests/Salon.UI.Tests/MachineBlockTests.cs`
