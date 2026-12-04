---
task: 20261204-1012-reviewed
address: SAL-TK-162
workflow: reviewed
stopped: gate
started: 2026-12-03T23:12:54Z
ended: 2026-12-03T23:52:21Z
branch: sal/tk-162
base: 0947940de6070cbbbe89f24ce3d3fd475baf23cc
tokens: 214560
budget: 0
---

# Task 20261204-1012-reviewed

## Task

> Rework the "Machine" section of the page's sidebar (`src/Salon.UI/Components/MachineBlock.razor`, `UsageMeter.razor`, `Layout/Sidebar.razor`, `wwwroot/salon.css`).
>
> The human, 2026-12-04: "the colors don't really seeem to be working very well - or at least, I am not understanding what the colour is communicating, as it seems to change arbitrarily and not as a function on fill." And: "The bar should have a direct and clear relationship between load and colour. We should show salon load in one colour, and base machine load in another. A "waiting" state should instead be shown below in our "Holding" section (note also that the Holding/Waiting dot points are poorly formatted, these should be nice and structured widgets as well). We should also draw this section below the "add repository" button, perhaps at the bottom of the right column, and by default not show the Holding/Waiting data - this should pop out on a more detailed click."
>
> What is so now. Each bar is a `UsageMeter` given `Waiting`: it is red whenever any command waits in the queue, whatever its fill, and amber from three quarters. Its fill is only what salon's commands have claimed of salon's budget; what the rest of the machine uses is not shown. "Holding" and "Waiting" are plain lists, always shown. The section stands above the "Add repository" button.
>
> What is wanted:
>
> 1. A bar of two segments, for memory and for processors. One segment, in one colour, is what salon's commands hold. The other, in a second colour, is what the rest of the machine uses: memory in use and processor load that is not salon's. The bar's whole width is the machine, with a mark where salon's budget ends if that reads clearly. The colours are fixed for what they mean; if a bar warns when nearly full, that follows the total fill alone and is said in a comment. No colour says that something waits. `MachineView` does not carry the machine's own load today: add it, read where the claims are measured, keeping `Salon.Core` free of I/O and `Salon.Host` free of processes and files (see "Invariants" in AGENTS.md). Where the load cannot be read, the bar shows salon's segment alone.
> 2. Waiting is shown with the held and waiting entries, not by the bars. With the detail closed, a short count beside the bars says that something waits, such as "2 waiting".
> 3. Holding and Waiting are not shown by default. A click on the section opens them, and another closes them. Each entry is a small structured row, not a bullet: the task's address as a link, its name, the step or command, the memory and processors claimed (and held now, where known), and since when or its place in line. Long names are cut with an ellipsis, not wrapped raggedly.
> 4. The section is drawn below the "Add repository" button, at the foot of the sidebar. In the collapsed sidebar it stays the two thin bars at the foot.
> 5. Other users of `UsageMeter` (budgets, usage) keep their colours as they are: remove the `Waiting` parameter if nothing else uses it.
>
> Labels on the page are short nouns; no sentence explains the view; figures go in tips. Use `look` on a mock scene that has claims and waiters (add or extend one in `src/Salon.Mock/Scenes.cs` if none shows both, and a machine load) to see the section open, closed and collapsed. Update the tests of `MachineBlock` and `UsageMeter` and add ones for the two segments, the count and the disclosure.

## Steps

| Step | Attempt | Model | Result | Tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: I reworked the sidebar's Machine section. `dotnet build` passes, and the tests I ran by name pass, including two new process-tier reading tests on this Windows machine. I did not run the whole suite.  **What changed** - **Bars:** a new `MachineMeter` draws salon's share in the accent colour, then the rest of the machine in grey. The full width is the machine, and a mark shows where salon's budget ends. A small "Salon / Other" key sits under the bars, and the figures are in the tips. - **No warning colour:** neither bar changes colour when nearly full or when something waits. A warning was optional, so I left it out. - **Waiting:** while the section is closed, a "2 waiting" chip shows next to "Machine". - **Detail:** clicking the section opens or closes Holding and Waiting. Each entry is a small card with the task link, name, step, claim (and memory held now, where known), and "since" time or place in line. Long text is cut with an ellipsis. If nothing is held or waiting, the open section says "Idle". - **Position:** the section is below "Add repository", stays at the foot of the sidebar as the page scrolls, and is still two thin bars when the sidebar is collapsed. - **`UsageMeter`:** I removed `Waiting`; budget and usage bars keep their colours.  **How the load is measured** - Salon's segment is what its commands have **claimed**, so it can be read against the budget mark. - "Other" is the machine's use minus what salon's commands **actually** use. Where a command's own use can't be read, its claim is subtracted instead. This means unused claimed capacity still shows as salon's. - `Salon.Engine` has two new readings: the machine's processor time (`GetSystemTimes` or `/proc/stat`) and each claim's processor time from its Windows job. `MachineFeed` works out the load from these, and `MachineView` has new `MemoryLoad` and `CpuLoad` fields. The names say "Cpu" because the Host source test forbids the word "Process". - The feed now reads the load every second even when the queue is idle. Memory is rounded down to 64 MB steps and processors to 0.1, but the page will still redraw often. - Processor load needs two readings. For about the first second after the server starts, that bar shows only salon's share, scaled to the budget. A bar whose load can't be read at all stays like that.  **Checked on the page:** I used the existing `queue` scene, which now has a made-up machine load and held memory. I looked at it closed, open, and collapsed (in dark mode). `look` can't click, so for the open and collapsed pictures I temporarily changed the default state, then restored it.  **Not verified** - The Linux processor reading has not run here. - I did not look at the narrow (under 640px) layout, or at a very long open list; the list is set to scroll within 45% of the window height. - On a real server, I haven't compared the figures with Task Manager.  I added no package or project references. | 164813 | 68b9850c |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | passed: - Bars (`src/Salon.UI/Components/MachineMeter.razor`): each bar has two segments. Salon's claims use the accent colour and the rest of the machine uses a muted grey. A mark shows where salon's budget ends when the machine is larger than the budget. Neither colour changes with waiting or fill. Where no load was read, the bar is salon's budget and shows salon's segment alone. Both segments are kept within 100%. - Machine load: `MachineView` gains `MemoryLoad` and `CpuLoad` (`src/Salon.UI/IMachineFeed.cs`). They are read through `IMachineReadings` in `Salon.Engine`: `GetSystemTimes` or `/proc/stat` for the machine, and the job objects for each command's processor time. `MachineFeed` in `Salon.Host` only calls those readings, so `Salon.Core` still does no I/O and `Salon.Host` still touches no files or processes. I checked the processor sum: busy time over wall time, less each claim's measured use, falling back to its claim. Memory is rounded to 64 MB so the page is not redrawn for every small change. - Waiting: the `machine-waiting` pill shows a count such as "1 waiting" while the detail is closed. The Holding and Waiting lists sit behind a button with `aria-expanded` that opens and closes them. Each entry is a bordered row: task link, time since or place in line, the name cut with an ellipsis (full name in a tip), the step, and the size claimed and held now. - Placement: `Sidebar.razor` now draws `MachineBlock` after the Add repository button. It is sticky at the sidebar's foot. When collapsed it is the two thin bars, each focusable with its tip. - `UsageMeter`: the `Waiting` parameter is removed, and the levels for budgets and usage are as before. `UsageMeterTests` is new. `MachineBlockTests` and `QueueSceneTests` cover the two segments, the count, the disclosure, waiting leaving the bars unchanged, and the collapsed form. New `MachineFeedTests` cover the load sums. - What I looked at: `look` on the `queue` scene shows the closed section at the foot below Add repository, with the "1 waiting" pill, two-segment bars and the Salon/Other key. It reads clearly. `look` cannot click, so neither I nor `implement` saw the open or collapsed states; those rest on the bUnit tests. - Tests: my own targeted test run did not start because it was queued for the machine. I rely on the check step's 6,600 passing tests and the successful build. - Minor, not blocking: in the `queue` mock the budget mark falls exactly where salon's segment ends (50%), so it barely shows. `.machine.thin .meter { display: flex }` repeats `.machine-bar`'s `display: flex`. | 49747 |  |

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 6,600 tests passed

## Tool calls

- implement attempt 1: `build` 6, `test` 4, `look` 3
- review attempt 1: `build` 1, `look` 2, `test` 1

## Files reported changed

- `src/Salon.Core/ResourceBudget.cs`
- `src/Salon.Engine/CommandMeasure.cs`
- `src/Salon.Engine/MachineReadings.cs`
- `src/Salon.Host/MachineFeed.cs`
- `src/Salon.Mock/MockWorld.cs`
- `src/Salon.Mock/Scenes.cs`
- `src/Salon.UI/Components/MachineBlock.razor`
- `src/Salon.UI/Components/MachineMeter.razor`
- `src/Salon.UI/Components/UsageMeter.razor`
- `src/Salon.UI/IMachineFeed.cs`
- `src/Salon.UI/Layout/Sidebar.razor`
- `src/Salon.UI/wwwroot/salon.css`
- `tests/Salon.Engine.Tests/ResourceQueueTests.cs`
- `tests/Salon.Host.Tests/MachineFeedTests.cs`
- `tests/Salon.UI.Tests/MachineBlockTests.cs`
- `tests/Salon.UI.Tests/QueueSceneTests.cs`
- `tests/Salon.UI.Tests/UsageMeterTests.cs`
