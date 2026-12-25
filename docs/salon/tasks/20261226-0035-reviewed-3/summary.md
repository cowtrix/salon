---
task: 20261226-0035-reviewed-3
address: SAL-TK-902
workflow: reviewed
steps: SAL-PL-86c
stopped: reviewed
started: 2026-12-25T13:35:33Z
ended: 2026-12-25T14:17:14Z
branch: sal/tk-902
base: 0b77283d3dacbb47025f4bba3038a82de6ed90e3
tokens: 884333
by-model: claude-opus-5-6=233475, claude-sonnet-5-6=417383
budget: 0
---

# Task 20261226-0035-reviewed-3

## Task

> Where to start, with what was read there:
>
> - `src/Salon.Cli/SalonHome.cs`: `SalonHome.Current()` reads the file `current`, shares it with an install that is writing, and answers null where the file is missing or names no version. It is static and reads `SalonHome.Root`. `InstalledBuilds(Root)` takes any folder and has `CurrentFile`. The server runs on a data folder of its own (`_data` in `Program.cs`), so the reading should go by that folder, which a test can also set. `src/Salon.Launcher/Program.cs` calls `SalonHome.Current()` and is outside what this step may change, so keep that call working.
> - `SalonHome.Dev` is the version of a build from the source tree. For it the page says nothing.
> - `src/Salon.Cli/Program.cs`: the running build is `Program.Version`. Where the server is composed, `new PageBuild(BuildLabel(Version, Revision))` is registered; that is the pattern for handing the page something only the command-line project knows. The page reads such optional parts through `src/Salon.UI/OptionalParts.cs`.
> - `src/Salon.UI/IMachineFeed.cs`: `MachineView` has `Problem`, one string. `src/Salon.UI/Components/MachineBlock.razor` already draws it as the flag on the button, a line in the header and a line in the panel. `src/Salon.Host/MachineFeed.cs` makes the view, looks again at an interval and is composed in `src/Salon.Host/HostApp.cs`.
> - `src/Salon.Mock/MockMachineFeed.cs` also implements `IMachineFeed`, and `src/Salon.Mock` is outside what this step may change. A new member of `IMachineFeed` or `MachineView` needs a default so that the mock still compiles.
> - `src/Salon.UI/Layout/CommandBar.razor` is the command bar. It was not read for this brief. Find there how a gate and a decision are drawn.
> - `docs/salon/styles/layout.md`: read the part on the header near the top, "The page" and "The command bar".
>
> What to watch: an install happens while the server runs, so the file must be read again as time passes, not once at the start. A missing or unreadable `current` file is no difference and shows nothing. An existing problem, such as a budget file that cannot be read, must still be shown when the build differs too.
>
> Tests: `tests/Salon.Host.Tests/MachineFeedTests.cs` makes a `MachineFeed` on a temporary folder with a short interval (`Feed(...)`); copy that for a `current` file that changes under a running feed. `tests/Salon.UI.Tests/MachineBlockTests.cs` (bUnit, with its `FakeMachine`) shows how the button and the panel are tested.
>
> Done when an install under a running server shows on the button, in the panel with both builds and what to do, and in one line at a gate or a decision, when a server from the source tree shows nothing, and when the pages named in the step say so.
>
> The step's line, as the user approved it: **An old server says so.** Where the build that `salon serve` runs differs from the build in use, named by `salon/current` (`InstalledBuilds`), the page says so. The button of the machine in the header counts it as a problem, its panel names both builds and says to start the server again, and a gate or a decision in the command bar says the same in one line. `docs/salon/styles/layout.md` under "The page" keeps problems in the button of the machine, and the step keeps that rule. A server run from the source tree says nothing. The step updates `installing.md`, `server.md` and what `page.md` says under "The machine is in the header". A test is to catch an install made under a running server that the page does not tell of.
>
> This is step SAL-PL-86c of the plan in docs/salon/plans/SAL-PL-86-recorded-friction-fixes.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-6 (high) | passed: An old server now says so, and I've ticked `SAL-PL-86c`. The build passed, and so did the selected tests, including the one that starts the built host. I didn't run the whole suite.  **What you'll see** when the build `salon serve` runs differs from the one in `salon/current`: - **Header:** the machine button flags a problem. - **Panel:** it reads "This server runs build X; build Y is in use. Start the server again." A budget problem still shows beside it. - **Command bar:** the same line sits above a conversation that has something open, such as a gate choice or a waiting draft.  The server re-reads `current` every second, so an install shows without a restart. A missing or unreadable file shows nothing, and neither does a server run from the source tree. `installing.md`, `server.md`, `page.md` and `layout.md` say so.  **Outside the plan's file list:** I added one test to `tests/Salon.UI.Tests/CommandBarTests.cs`, to check the bar line appears only when something is waiting.  **Not verified:** - **Appearance:** I haven't seen the notice in a browser, because the mock server can't make an old server. - **`salon serve`:** no test runs the line in it that hands the build to the page. - **The built-host test:** it's in the `process` tier, which this task's check skips. It passed when I ran it.  **Left out:** a task's own gate is answered on its page's toolbar, not in the command bar, so the one-line notice doesn't appear there. The header button still flags the old server on that page. | 325263 | d5911b65 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-6 (high) | failed: - to fix: A plan's gate that asks no choice shows no bar line   The step says "a gate or a decision in the command bar says the same in one line", and its brief is done when it shows "in one line at a gate or a decision". `src/Salon.UI/Layout/CommandBar.razor:240` draws `OlderServerLine` only where `waiting > 0` (open widgets) or a draft is live. A plan's landing is not a widget: `DeskFeed.Conversation` adds only `plan.Landing.Choices` to the owner's conversation. So with the bar on the owner of a plan whose gate waits:      - a gate that asks no choice never shows the line;   - a gate that asks choices loses the line once the last one is answered, which is just when Approve becomes available. `CommandBarTests.An_old_server_is_told_in_one_line_where_a_gate_or_a_decision_waits` asserts that 0 as right.      Seen in the scene `landing-ask`, `/plane?at=demo%2F%40plan%2FDEM-PL-1`: gate b waits with Approve in the toolbar, and the bar's panel for "Owner of DEM-PL-1" says only "Nothing said yet.", so neither half of the condition holds. The implement result names only a task's own gate as left out, not this, and the step is ticked whole.      Mend: draw the line also where the listener is the owner of a plan whose landing waits and is not approved (`Plan.Landing is { Waits: true, Approved: false }`, as `CommandBar.Moved` already reads it). Consider the same where the selected task is at its gate. Add a test row for a waiting landing with no choice, and one for a landing whose choices are all answered. Then make the sentence in `page.md` ("above a conversation that holds something open or a draft that waits, such as a gate's choice or a decision") and the one in `server.md` fit. - to fix: layout.md says a gate is answered in the command bar   `docs/salon/styles/layout.md:17` now gives as the reason "Because a gate or a decision is answered in the command bar". That is not so, and the same file says otherwise: "Every act on a task and on its gate, merge, agents and attempts is in one toolbar", "A plan and its step have the same toolbar", and "A plan's choice is not answered from the toolbar. Approve is off while a choice of the gate has no answer." Only a gate's choices are answered in the bar; the gate itself is approved, sent back or declined in the toolbar of the right-hand column. Planners and reviewers read this file to learn where things go, so the sentence would mislead them. Say only where the line stands, or give a reason that is true. - unverified: The notice was not seen drawn in a browser   `MockMachineFeed` is in `src/Salon.Mock`, outside what the step may change, and sets no `Older`, so no scene of `look` shows the flag, the panel's text or the bar's line for an old server. I read the markup and the `.older-server` rule and ran the bUnit tests, but did not see how the line wraps at a narrow width. - unverified: No test runs ServeAsync's registration of ServedBuild   `OlderServerTests` calls `Program.Served` and registers the result itself, so the lines in `ServeAsync` (`src/Salon.Cli/Program.cs:687`) that add it to the server are held by reading only. They read right: `Version` and `_data` are the running build and the server's own data folder. - follow-up: A mock scene with an old server   A scene of `src/Salon.Mock/Scenes.cs` whose machine feed gives `MachineView.Older` would let an author and a reviewer look at the button, the panel and the bar's line. It lay outside what this step could write. - follow-up: MachineView.Idle's summary no longer holds   `src/Salon.UI/IMachineFeed.cs` says of `Idle` "Nothing held, nothing waiting and nothing wrong", but it stays true when `Older` is set, which the page now counts as a problem. The behaviour is right, as `MachineFeed.Refresh` uses `Idle` to skip reading the queue again. Only the comment should say that an old server does not count. | 301382 |  |
| implement | 2 | claude-sonnet-5-6 (high) | passed: The queue file is still unreadable after one more try, so I'm finishing now with my account of the work.  **An old server now says so, but my latest changes haven't been compiled or tested, and you need to fix a file first.** `%LOCALAPPDATA%\salon\resource-queue.json` starts with a zero byte, so every `build` and `test` call was refused. The task's `check` step will likely be refused too. Mend or delete the file, then retry.  **What you'll see** when the build `salon serve` runs differs from the one in `salon/current`: - **Header:** the machine button flags a problem. - **Panel:** it reads "This server runs build X; build Y is in use. Start the server again." A budget problem still shows beside it. - **Command bar:** the same line appears above a conversation when:   - something there is open, or a draft is waiting;   - it belongs to the owner of a plan whose gate is waiting and not yet approved;   - the selected task is at its gate.  The server re-reads `current` every second, so an install shows without a restart. A missing or unreadable file shows nothing, and neither does a server run from the source tree. `installing.md`, `server.md`, `page.md` and `layout.md` say so, and `SAL-PL-86c` is ticked.  **Changed after the review:** - **Plan gates:** the bar now shows the line for a waiting gate with no choices, or with all its choices answered. It also shows it for a selected task at its gate. - **`layout.md`:** I removed the wrong claim that a gate is answered in the command bar. - **Comment:** the one on `MachineView.Idle` now says an old server doesn't count. - **Tests:** I added tests for both gate cases, an approved plan and a task at its gate.  **Outside the plan's file list:** `tests/Salon.UI.Tests/CommandBarTests.cs`, which tests when the bar line appears.  **Not verified:** - **Latest changes:** checked by reading only. The build and selected tests passed on the earlier attempt, before these edits. - **Appearance:** I haven't seen the notice in a browser, because the mock server can't make an old server. A mock scene for that would be worth adding. - **`salon serve`:** no test runs the lines in it that hand the build to the page. | 92120 | 519a07a9 |
| check | 2 | driver | failed: check build could not be run: The resource queue at C:\Users\seand\AppData\Local\salon\resource-queue.json cannot be understood: '0x00' is an invalid start of a value. Path: $ \| LineNumber: 0 \| BytePositionInLine: 0. Mend it or delete it. | 0 |  |
| check | 3 | driver | passed: checks passed | 0 |  |
| review | 2 | claude-opus-5-6 (high) | passed: - unverified: The old-server notice was not seen drawn in a browser   No scene of `look` sets `MachineView.Older`, because `MockMachineFeed` is in `src/Salon.Mock`, outside what the step may change. The flag, the panel's text and the `.older-server` line in the bar were checked by reading the markup and by the bUnit tests only. How the line wraps at a narrow width was not seen. In the scene `landing-ask` the bar of a plan at its gate does name the plan's owner as listener, which is the condition `CommandBar.AtGate` relies on. - unverified: No test runs ServeAsync's registration of ServedBuild   `OlderServerTests` calls `Program.Served` and registers the result itself. The lines of `ServeAsync` in `src/Salon.Cli/Program.cs` that add it to the server are held by reading only. They read right: `Version` is the running build and `_data` the server's own data folder. - follow-up: A mock scene with an old server   A scene of `src/Salon.Mock/Scenes.cs` whose machine feed gives `MachineView.Older` would let an author and a reviewer look at the button, the panel and the bar's line. It lay outside what this step could write. | 165568 |  |

## Texts that judged

- review attempt 2: role `32AC211DC710CBE4`, templates `758FC2A2AAB7693E`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 11,035 tests passed
- check attempt 3: `build` exited 0: passed
- check attempt 3: `test` exited 0: 11,039 tests passed

## Tool calls

- implement attempt 1: `read_file` 52, `search_files` 54, `list_files` 1, `build` 1, `test` 3, `report` 1, `plan_step` 1, 6 refused
- review attempt 1: `read_file` 18, `search_files` 18, `build` 1, `test` 1, `look` 4
- implement attempt 2: `search_files` 38, `read_file` 17, `build` 5, `list_files` 1, `test` 2, `post` 1, 5 refused
- review attempt 2: `read_file` 6, `build` 1, `search_files` 10, `test` 2, `look` 2, 1 refused

## Session compressions

- implement attempt 1: 1

## Loops

- review back to implement, iteration 1

## Escalations

- check: check build could not be run: The resource queue at C:\Users\seand\AppData\Local\salon\resource-queue.json cannot be understood: '0x00' is an invalid start of a value. Path: $ | LineNumber: 0 | BytePositionInLine: 0. Mend it or delete it.

## What the human did

- after check escalated, had check run again

## Friction

- refused: implement attempt 1: `search_files` refused 2 times: "Give up to 16 terms, before and after from 0 to 20, a positive limit and up to 200 characters for include."
- refused: implement attempt 1: `read_file` refused 4 times: "Choose part (optionally whole), line with lines, or after or offset with count."
- refused: implement attempt 2: `search_files` refused 5 times: "Give up to 16 terms, before and after from 0 to 20, a positive limit and up to 200 characters for include."
- broke off: implement attempt 2: `build` could not be carried out: "The resource queue at C:\Users\seand\AppData\Local\salon\resource-queue.json cannot be understood: '0x00' is an invalid start of a value. Path: $ | LineNumber: 0 | BytePositionInLine: 0. Mend it or delete it."
- broke off: implement attempt 2: `build` could not be carried out: "The resource queue at C:\Users\seand\AppData\Local\salon\resource-queue.json cannot be understood: '0x00' is an invalid start of a value. Path: $ | LineNumber: 0 | BytePositionInLine: 0. Mend it or delete it."
- broke off: implement attempt 2: `test` could not be carried out: "The resource queue at C:\Users\seand\AppData\Local\salon\resource-queue.json cannot be understood: '0x00' is an invalid start of a value. Path: $ | LineNumber: 0 | BytePositionInLine: 0. Mend it or delete it."
- broke off: implement attempt 2: `build` could not be carried out: "The resource queue at C:\Users\seand\AppData\Local\salon\resource-queue.json cannot be understood: '0x00' is an invalid start of a value. Path: $ | LineNumber: 0 | BytePositionInLine: 0. Mend it or delete it."
- repeated: implement attempt 2: `build` refused or broken off 4 times for the same selection
- broke off: implement attempt 2: `test` could not be carried out: "The resource queue at C:\Users\seand\AppData\Local\salon\resource-queue.json cannot be understood: '0x00' is an invalid start of a value. Path: $ | LineNumber: 0 | BytePositionInLine: 0. Mend it or delete it."
- broke off: implement attempt 2: `build` could not be carried out: "The resource queue at C:\Users\seand\AppData\Local\salon\resource-queue.json cannot be understood: '0x00' is an invalid start of a value. Path: $ | LineNumber: 0 | BytePositionInLine: 0. Mend it or delete it."
- stopped: check attempt 2: escalated: "check build could not be run: The resource queue at C:\Users\seand\AppData\Local\salon\resource-queue.json cannot be understood: '0x00' is an invalid start of a value. Path: $ | LineNumber: 0 | BytePositionInLine: 0. Mend it or delete it."
- waited: check attempt 2: the escalation stood 1 min until it was acted on
- refused: review attempt 2: `search_files` refused once: "Give up to 16 terms, before and after from 0 to 20, a positive limit and up to 200 characters for include."
- waited: 10 min in all to start or for the machine's resources
- review finding: review attempt 2: passed with findings: "- unverified: The old-server notice was not seen drawn in a browser   No scene of `look` sets `MachineView.Older`, because `MockMachineFeed` is in `src/Salon.Mock`, outside what the step may change. The flag, the panel's text and the `.older-server` line in the bar were checked by reading the markup and by the bUnit tests only. How the line wraps at a narrow width was not seen. In the scene `landing-ask` the bar of a plan at its gate does name the plan's owner as listener, which is the condition `CommandBar.AtGate` relies on. - unverified: No test runs ServeAsync's registration of ServedBuild   `OlderServerTests` calls `Program.Served` and registers the result itself. The lines of `ServeAsync` in `src/Salon.Cli/Program.cs` that add it to the server are held by reading only. They read right: `Version` is the running build and `_data` the server's own data folder. - follow-up: A mock scene with an old server   A scene of `src/Salon.Mock/Scenes.cs` whose machine feed gives `MachineView.Older` would let an author and a reviewer look at the button, the panel and the bar's line. It lay outside what this step could write."

Said by agents, in their own words:

- implement attempt 2:
  > The resource queue file (%LOCALAPPDATA%\salon\resource-queue.json) held null bytes, so every build and test call was refused. The last round of review fixes went uncompiled and unrun. An agent cannot mend the file. Salon setting aside a queue file it cannot parse, and starting a fresh one, would have spared this.

## Files reported changed

- `docs/salon/manual/installing.md`
- `docs/salon/manual/page.md`
- `docs/salon/manual/server.md`
- `docs/salon/styles/layout.md`
- `src/Salon.Cli/Program.cs`
- `src/Salon.Cli/SalonHome.cs`
- `src/Salon.Host/HostApp.cs`
- `src/Salon.Host/MachineFeed.cs`
- `src/Salon.UI/Components/MachineBlock.razor`
- `src/Salon.UI/Components/OlderServerLine.razor`
- `src/Salon.UI/IMachineFeed.cs`
- `src/Salon.UI/Layout/CommandBar.razor`
- `src/Salon.UI/wwwroot/salon.css`
- `tests/Salon.Host.Tests/OlderServerTests.cs`
- `tests/Salon.UI.Tests/CommandBarTests.cs`
