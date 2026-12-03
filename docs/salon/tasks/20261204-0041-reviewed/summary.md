---
task: 20261204-0041-reviewed
address: SAL-TK-137
workflow: reviewed
steps: SAL-PL-9a
stopped: reviewed
started: 2026-12-03T13:41:22Z
ended: 2026-12-03T13:48:08Z
branch: sal/tk-137
base: c7f924d86d809953b151bcf6000f52746696f13d
tokens: 155646
budget: 0
---

# Task 20261204-0041-reviewed

## Task

> Why: the person said "the resource queue did seem to work, and for a brief period I saw it display in the left panel. But this should be a persistent view that I can see at any time, and we should use graphical controls like progress bars to indicate values, with the hard numbers on hover, and status colouring for under strain."
>
> What is there now:
> - `src/Salon.UI/Layout/Sidebar.razor` renders `<MachineBlock />` only when not collapsed.
> - `src/Salon.UI/Components/MachineBlock.razor` renders nothing when `Feed?.Machine` is `Idle`; otherwise a "Using N of M MB, X of Y processors" line, the "Holding" and "Waiting" lists, and any problem. `IMachineFeed`/`MachineView` are in `src/Salon.UI/IMachineFeed.cs` (a total of 0 means unknown). `Ordinal` in MachineBlock is also used by StepDetail.razor.
> - `src/Salon.Host/MachineFeed.cs`: `Refresh()` returns early when `ResourceQueue.Stamp` equals `_stamp` and the view is idle. With no queue file both are null from the start, so the budget is never read and the totals stay 0. It also never notices a changed budget file on a quiet machine. The budget is `budget.json` in the data folder (`src/Salon.Engine/MachineBudget.cs`).
> - `src/Salon.UI/Components/UsageMeter.razor` (with `.meter`, `.near`, `.over` in `wwwroot/salon.css`) is the bar the plan's budget uses: amber from three quarters, red once used up.
>
> Build:
> 1. The sidebar shows the machine whenever there is a machine feed (the server has a data folder; registration is in `src/Salon.Host/HostApp.cs`), idle or not. With no feed, nothing, as now.
> 2. A bar each for memory and processors, filled to what is held of the budget, the figures as a tip (and readable by a screen reader). Reuse `UsageMeter` if it fits, but the colour rule differs: amber where a bar is at three quarters of the budget or more, red while anything waits. A full bar with nothing waiting is amber, not red. The plan budget bar must behave as it does now. The tip replaces the need for hard numbers on the face; handle unknown totals (0) sensibly, and keep showing a problem.
> 3. Beneath the bars, what holds and what waits, as now.
> 4. With the sidebar collapsed the two bars stay, thin, at its foot, with the same colours and tips; the lists do not. Check the CSS: `.meter` has a minimum width that may not suit the collapsed width.
> 5. The feed reads the budget on its first look and whenever the budget file changes (written, rewritten or removed), including while the queue is quiet. A quiet machine should still cost only a look at the files' sizes and times; update the class comment.
> 6. `serve --mock` has a scene showing each colour: no strain, amber and red. The mock feed is `src/Salon.Mock/MockMachineFeed.cs`; the view is built in `MockWorld.cs` (budget figures in `Scenes.cs`), and there is a "queue" scene already.
>
> Done when: tests in `Salon.UI.Tests` (see MachineBlockTests.cs, QueueSceneTests.cs) cover the idle display, each colour including a full bar with no waiter, the tips, and the collapsed sidebar; tests in `Salon.Host.Tests` (MachineFeedTests) cover the budget read on the first look with no queue file, and after the budget file changes. Update tests that expected nothing when idle. Build and tests pass. If the `look` tool is available, look at the mock scenes, with the sidebar open. Write only within src/** and tests/**, apart from ticking your step with the tool given for that.
>
> The step's line, as the user approved it: **The machine, always shown.** The sidebar shows the machine whenever the server has a data folder, idle or not: a bar each for memory and processors, filled to what is held of the budget, the figures as a tip, amber at three quarters or more and red while anything waits; beneath them what holds and what waits, as now. With the sidebar collapsed the two bars stay, thin, at its foot. The feed reads the budget on its first look and whenever the budget file changes. A scene of `serve --mock` shows each colour. Tests in `Salon.UI.Tests` and `Salon.Host.Tests`.
>
> This is step SAL-PL-9a of the plan in docs/salon/plans/SAL-PL-9-page-observations.md.

## Steps

| Step | Attempt | Model | Result | Tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: The sidebar now shows the machine whenever there is a machine feed, idle or not, and step SAL-PL-9a is ticked. The build passes, and so do the tests I selected by name (0 failures). I did not run the whole suite.  **What changed** - **Bars:** `MachineBlock` shows a Memory bar and a Processors bar, with the held and waiting lists beneath. The old "Using N of M MB…" line is gone. The figures are now each bar's tip and screen-reader label, and the tip adds ", N waiting" when something waits. An unknown total leaves the bar empty and the tip says "budget unknown". Problems still show. - **Colours:** `UsageMeter` has a new optional `Waiting` parameter. When it is given, a bar is red while anything waits and a full bar is only amber. The plan budget bar doesn't pass it, so it behaves as before. A red bar also gets a red edge, so it still shows when nothing is held. - **Collapsed sidebar:** only the two thin bars, at its foot. They are sticky, so they stay in sight on a long page. - **Feed:** `MachineFeed` reads the budget on its first look, and again when the budget file is written, rewritten or removed. This uses a new `MachineBudget.Stamp` in the engine, because the host may not touch files itself. - **Mock:** `queue` starts red, and there are two new scenes: `half-held` (no strain) and `fully-held` (amber with a full bar). Their claims are held for about 10 minutes. Scenes with no checks claiming the machine now report the mock budget as all free, rather than unknown totals.  **Checked by eye:** I looked at `queue` (red), `half-held` (no strain) and `fully-held` (amber, dark mode) with the sidebar open.  **Not verified:** I couldn't see the collapsed sidebar, because `look` can't click the toggle. Its markup, colours and tips are covered by a test, but its CSS (width, position at the foot, sticking) has not been seen in a browser. I also didn't see a tip on hover.  **Noticed and left alone:** the held and waiting lists have no styling of their own, which shows more now that the block is always there. In "Holding" the step runs into the size ("check4096 MB"), the headings aren't indented like "Machine", and waiters show two numbers ("1. 1st:"). The step asked for the lists "as now", so a small follow-up task could tidy them. | 120061 | 46a39d00 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | passed: - No blocking findings. The change builds everything step SAL-PL-9a asks for, so ticking it whole is right. - Sidebar: `Sidebar.razor` now always renders `<MachineBlock Collapsed="_collapsed" />`, and `MachineBlock` shows whenever an `IMachineFeed` is registered, idle or not. With no feed it renders nothing, and `With_no_feed_the_sidebar_shows_no_machine` covers that. - Bars: `UsageMeter` takes a new optional `Waiting` parameter. With `Waiting` true the bar is red. With `Waiting` false the bar is amber from three quarters, including a full bar. With `Waiting` left out (null) the plan budget bar works exactly as before. An unknown total (0) gives an empty bar, and its tip says 'budget unknown'. The figures are in both `data-tip` and `aria-label`, and a problem is still shown when the sidebar is open. - Collapsed sidebar: `.machine.thin` stretches the section across the narrow sidebar and sets the meter's `min-width: 0` and a height of 0.35rem. It sits at the foot through `order: 1; margin-top: auto`. The lists, labels and headings are not rendered. I could not open the collapsed sidebar with `look`, so I checked this part only by reading the CSS and through bUnit. - `MachineFeed` now compares stamps of both the queue file and the budget file. The stamp starts null, so the first look always reads both files. The class comment is updated. The new tests cover the first read with no queue file, and the budget file being written, rewritten and removed while the queue is quiet. - Mock scenes: `half-held` (no strain), `fully-held` (full bars, amber, nothing waiting) and the existing `queue` (red). I looked at all three with `look` with the sidebar open, and each shows the expected colour, with the 'Holding' and 'Waiting' lists beneath. - Checks: the build passed, and so did the first-tier tests (6,509). - Not caused by this change, and outside the step: in the 'Holding' and 'Waiting' lists the step name runs into the figures ('check4096 MB'), and the list headings are not indented to match 'MACHINE'. This could be tidied in a later step. | 35585 |  |

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 6,509 tests passed

## Tool calls

- implement attempt 1: `build` 1, `test` 1, `look` 3, `plan_step` 1
- review attempt 1: `build` 1, `look` 3

## Files reported changed

- `src/Salon.Engine/MachineBudget.cs`
- `src/Salon.Host/MachineFeed.cs`
- `src/Salon.Mock/MockMachineFeed.cs`
- `src/Salon.Mock/MockWorld.cs`
- `src/Salon.Mock/Scenes.cs`
- `src/Salon.UI/Components/MachineBlock.razor`
- `src/Salon.UI/Components/UsageMeter.razor`
- `src/Salon.UI/IMachineFeed.cs`
- `src/Salon.UI/Layout/Sidebar.razor`
- `src/Salon.UI/wwwroot/salon.css`
- `tests/Salon.Host.Tests/MachineFeedTests.cs`
- `tests/Salon.UI.Tests/MachineBlockTests.cs`
- `tests/Salon.UI.Tests/MockTests.cs`
- `tests/Salon.UI.Tests/QueueSceneTests.cs`
