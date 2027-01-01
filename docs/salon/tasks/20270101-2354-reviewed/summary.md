---
task: 20270101-2354-reviewed
address: SAL-TK-1306
workflow: reviewed
stopped: gate
started: 2027-01-01T12:54:40Z
ended: 2027-01-01T13:17:30Z
branch: sal/tk-1306
base: 370d96e00939512c167c0437cf7227ca6dee377e
tokens: 352291
by-model: claude-opus-5-6=101728, claude-sonnet-5-6=148835
budget: 0
---

# Task 20270101-2354-reviewed

## Task

> Show the machine's memory and processor use as figures in the open machine panel.
>
> The person's words, feedback 45, 2027-01-01, given with the panel open: "In the expanded resource queue, show specific figures for RAM and CPU utilization."
>
> WHAT IS THERE (from reading the code; nothing was run)
>
> - `src/Salon.UI/Components/MachineBlock.razor` draws the header's button with two small meters, and the panel `.machine-panel` (region "Machine use"). The panel shows problems, a colour key (Salon, Other), the active claims and the waiters. It holds no total of memory or processors. The totals are only in the meters' tips (`MeterTip`) and spoken labels.
> - `MachineView` (`src/Salon.UI/IMachineFeed.cs`) has the budget (`MemoryMb`, `Processors`), what claims reserve of it (`UsedMemoryMb`, `UsedProcessors`), and `MemoryLoad` and `CpuLoad`, each a `MachineLoad(Total, Other)`. `Other` is what the rest of the machine uses.
> - What salon's commands really use is worked out in `src/Salon.Host/MachineFeed.cs` (`MemoryLoad`, `CpuLoad`, the local `salon`) and then thrown away. So the view cannot say how much of the machine is in use: a claim is a reservation, not use, and adding claims to `Other` would give a wrong figure.
>
> WHAT IS WANTED
>
> 1. At the top of the open panel, beside or in place of the colour key, one row each for Memory and Processors, as plain text that needs no hover:
>    - how much of the whole machine is in use, as an amount of the total and a percentage, such as "11.5 of 32 GB, 36%" and "6.7 of 16 processors, 42%";
>    - how that divides into Salon and Other, keeping the key's two colours;
>    - what salon has reserved of its limit, such as "4 of 8 GB reserved", named so that nobody takes it for use.
> 2. The feed gives the measured use, for instance as a further member of `MachineLoad`. The page does not guess it from claims. Where a command's own use cannot be read, the feed's existing fallback to its claim stands.
> 3. Where the machine's load was not read (`MemoryLoad` or `CpuLoad` null, as for processors before the second sample), the row leaves out the use and still gives what is reserved. It never shows 0% for what is unknown. Where the budget is unknown (0), the row leaves out the limit.
> 4. The rows show on an idle machine too, and change as the feed changes. Keep the feed's rounding, so that the page is not drawn again for every small change.
> 5. The closed button stays as it is. The rows are text a screen reader reads in the panel, with tabular figures. They fit the 22rem panel, and the sheet at 390 pixels wide. Use the CSS variables that `salon.css` has, and keep the repository's committed style rules for the page.
>
> TESTS
>
> Extend `tests/Salon.UI.Tests/MachineBlockTests.cs`, and the tests of `MachineFeed`. They are to catch: a reservation shown as use; an unread load shown as 0; a percentage of salon's budget where it should be of the machine. Look at a mock scene with the panel open, at 390 by 844 and 1280 by 720.
>
> `docs/salon/manual/page.md`, "The machine is in the header", describes the panel, and this workflow cannot write it. In your account, give the sentence that is to be added there.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-6 (high) | passed: I've finished the change and sent the report; here is the full account.  The open machine panel now starts with a row each for memory and processors, in place of the colour key. In the mock queue scene the memory row reads:  > 10.5 of 16 GB, 66% · Salon 5.5 GB · Other 5 GB · 8 of 8 GB reserved  **What changed** - **Feed:** `MachineLoad` now carries the measured use as `(Total, Used, Other)`, and `Salon` is `Used - Other`. Memory keeps its 64 MB steps and processors their 0.1 rounding. - **Claim fallback:** where a command's own use can't be read, its claim still stands in. Salon's share is never shown as more than what is in use. - **Unknown values:** if the load wasn't read, the row gives only what is reserved. If the budget is unknown, it gives no limit. - **Elsewhere:** the closed button is unchanged. I updated the mock feed, the styles, the tests and the list of older style rules.  **Checked** - The build passed and the tests I selected passed. That selection left out the `process`, `slow`, `live` and `flaky` tiers. - I looked at the open panel at 1280 by 720 and at 390 by 844, and the rows fit both.  **Not verified** - **Real readings:** the figures haven't been compared with a real machine. Run a server from this build during a check and compare the panel with Task Manager. - **Screen reader and dark theme:** I tried neither.  **Left for you** - **Manual:** this workflow can't write `docs/salon/manual/page.md`. Under "The machine is in the header", add: "The panel opens with a row each for memory and processors: how much of the whole machine is in use, with its percentage, how that divides into Salon and Other, and what salon has reserved of its budget; where the machine's load was not read the row gives only what is reserved, and where the budget is unknown it gives no limit." - **Header meters:** they still draw reservations in the Salon colour, and their tips call them "Used" or "held". In the panel that colour now means measured use, so the two can differ. A follow-up task could fix this. - **Rounding and units:** each figure is rounded on its own, so Salon plus Other can differ from the total by 0.1. The new rows use GB, while the entries below still use MB. | 148835 | e7a95b8e |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-6 (high) | passed: - unverified: Figures not compared with a real machine   The mock and the tests supply made-up readings. To check: start a server from this build, open the machine panel while a check runs, and compare it with Task Manager. Memory in use and processor use should agree closely with the Memory and CPU figures there, allowing for the 64 MB steps and the one-second sample. Salon's memory is the memory its commands have committed (CommandMeasure.HoldsMb), while the machine's is physical memory in use, so the Salon and Other split may differ somewhat from a sum of working sets. - unverified: The rows were not heard in a screen reader   By reading, the rows are a plain dl of dt and dd text inside the region "Machine use", with no aria-hidden and no hover needed. No tool here gives what a screen reader says. To check: open the panel with Narrator or NVDA and read on from the region. Expect "Memory", "10.5 of 16 GB, 66%", "Salon 5.5 GB", "Other 5 GB", "8 of 8 GB reserved" in the scene `queue`. - follow-up: Header tips call a reservation "Used"   MeterTip in src/Salon.UI/Components/MachineBlock.razor labels the claimed amount "Used", and the header's bar draws it in the Salon colour. In the scene `queue` the tip's rows are built from 8192 MB claimed, while the panel now says Salon uses 5.5 GB. The task kept the closed button as it is, so this is not a fault of the change. A later task could name the tip's row "Reserved". - follow-up: MachineLoad.Salon's comment leaves out the fallback   src/Salon.UI/IMachineFeed.cs says of Salon: "It is measured, and is not what they claim." Where a command's own use cannot be read, MachineFeed puts its claim in place of the measure, as the task asked, so the comment is not always true. Suggested: "What salon's commands use, as measured; a command whose use cannot be read counts as its claim." The behaviour is right. - follow-up: page.md and layout.md do not mention the new rows   The author's account gives the sentence for docs/salon/manual/page.md, "The machine is in the header", and it matches what the panel does. docs/salon/styles/layout.md, "The page", also describes the panel, as one "of the commands that hold the machine" and of those waiting. It should add that the panel opens with the machine's memory and processor use and what salon has reserved. | 203456 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `DF5324D104E7C1F4`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 14,099 tests passed

## Tool calls

- implement attempt 1: `read_file` 20, `search_files` 11, `list_files` 1, `build` 1, `test` 1, `look` 2
- review attempt 1: `read_file` 16, `build` 1, `search_files` 6, `look` 4, `test` 1

## Friction

- waited: 7 min in all to start or for the machine's resources
- review finding: review attempt 1: passed with findings: "- unverified: Figures not compared with a real machine   The mock and the tests supply made-up readings. To check: start a server from this build, open the machine panel while a check runs, and compare it with Task Manager. Memory in use and processor use should agree closely with the Memory and CPU figures there, allowing for the 64 MB steps and the one-second sample. Salon's memory is the memory its commands have committed (CommandMeasure.HoldsMb), while the machine's is physical memory in use, so the Salon and Other split may differ somewhat from a sum of working sets. - unverified: The rows were not heard in a screen reader   By reading, the rows are a plain dl of dt and dd text inside the region "Machine use", with no aria-hidden and no hover needed. No tool here gives what a screen reader says. To check: open the panel with Narrator or NVDA and read on from the region. Expect "Memory", "10.5 of 16 GB, 66%", "Salon 5.5 GB", "Other 5 GB", "8 of 8 GB reserved" in the scene `queue`. - follow-up: Header tips call a reservation "Used"   MeterTip in src/Salon.UI/Components/MachineBlock.razor labels the claimed amount "Used", and the header's bar draws it in the Salon colour. In the scene `queue` the tip's rows are built from 8192 MB claimed, while the panel now says Salon uses 5.5 GB. The task kept the closed button as it is, so this is not a fault of the change. A later task could name the tip's row "Reserved". - follow-up: MachineLoad.Salon's comment leaves out the fallback   src/Salon.UI/IMachineFeed.cs says of Salon: "It is measured, and is not what they claim." Where a command's own use cannot be read, MachineFeed puts its claim in place of the measure, as the task asked, so the comment is not always true. Suggested: "What salon's commands use, as measured; a command whose use cannot be read counts as its claim." The behaviour is right. - follow-up: page.md and layout.md do not mention the new rows   The author's account gives the sentence for docs/salon/manual/page.md, "The machine is in the header", and it matches what the panel does. docs/salon/styles/layout.md, "The page", also describes the panel, as one "of the commands that hold the machine" and of those waiting. It should add that the panel opens with the machine's memory and processor use and what salon has reserved."

## Files reported changed

- `src/Salon.Host/MachineFeed.cs`
- `src/Salon.Mock/MockWorld.cs`
- `src/Salon.UI/Components/MachineBlock.razor`
- `src/Salon.UI/IMachineFeed.cs`
- `src/Salon.UI/wwwroot/salon.css`
- `tests/Salon.Host.Tests/MachineFeedTests.cs`
- `tests/Salon.UI.Tests/MachineBlockTests.cs`
- `tests/Salon.UI.Tests/older-styles.txt`
