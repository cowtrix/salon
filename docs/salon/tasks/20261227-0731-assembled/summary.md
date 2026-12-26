---
task: 20261227-0731-assembled
address: SAL-TK-994
workflow: assembled
stopped: gate
started: 2026-12-26T20:31:03Z
ended: 2026-12-26T21:04:26Z
branch: sal/tk-994
base: 15d9ce8e7f6298ca772c575a6b5fe66f79b26b42
tokens: 704298
by-model: claude-opus-5-6=169628, claude-sonnet-5-6=365042
budget: 0
---

# Task 20261227-0731-assembled

## Task

> Five small, separate gaps that reviews found in work already merged. Each was read in the code on main and none was run. Where one turns out not to be so, say that and leave it.
>
> 1. A MENDED FAILURE COSTS EVERY ROUND
> `Pass` in `src/Salon.Engine/OwnerNews.cs` calls `_waits.Mends` for every plan with a recorded failure of a human step. `PlanState.Failures` keeps every failure ever recorded, so this goes on after the step is mended, on landed plans too. `Mends` in `src/Salon.Engine/ProposalWaits.cs` reads the Desk's whole conversation each time, past `OwnerNews.ReadConversation`, so `OwnerNewsCountsTests` does not count it. `RecordMends` then calls `log.Append` each round for a merged mend, though `state.StepMends` holds it already and nothing is written.
> Wanted: a quiet round reads no conversation and opens no log for append because of a failure that is mended and recorded, or that no longer stands. Where a failure does stand, the Desk's conversation is read again only when it has moved. The check inside the append's callback stays, since another process may record the mend first. Take states from the kept ones (`_states.Of(log)`), never from `log.State()`. `mends` is used a second time further down in `Pass`, for the escalations that stand (`Mend.Holds`): what the owner is told must not change, nor how often.
> Test: a plan with a mended failure, and a landed one, in `tests/Salon.Host.Tests/OwnerNewsCountsTests.cs`, with the conversation reads and the appends counted.
>
> 2. THE RUNNER SHARES ITS STATES WITH THE NEWS
> No test fails if `PlanRunner`'s line `news.ReadsInRounds(_reader, States(repository))` is removed. Add one: for example, append one event to a plan's log, run one round of a runner with owners, and expect exactly one more fold.
>
> 3. A CLASH OF ARGUMENTS NAMED IN PART
> In `ReadFile` of `src/Salon.Tools.Mcp/McpToolServer.cs`, `lines` without `line` is tested before any other clash. So `{part: 1, lines: 40}` is refused with "lines is given without line." alone, and an agent that adds `line` is refused a second time. Name what else was given that does not go with it (`part`, `whole`, `after`, `offset`, as the case is). Add rows to `A_read_with_arguments_that_clash_reaches_the_tool_naming_them` in `tests/Salon.Tools.Mcp.Tests/ServerTests.cs`.
>
> 4. DROPS LEFT OUT OF WHAT A REVERT TAKES BACK
> `Unticks` in `src/Salon.Core/PlanView.cs`, which the page's question before a revert counts from, counts ticked steps only. A reverted landing can take back a step the person dropped as well. First establish what a revert really takes back, then make the count, and the words where they would be untrue, agree with it. Test beside the present one in `tests/Salon.Core.Tests/PlanViewTests.cs`.
>
> 5. TESTS AND A PAGE LEFT BEHIND
> - No test calls the real `PlanMoves.DropStepAsync` (`src/Salon.Host/PlanMoves.cs`). Copy the shape of the tests of its neighbours in `tests/Salon.Host.Tests/PlanResultTests.cs`.
> - No test fails if the `Mends:` line of `src/Salon.Cli/ProposalText.cs` is lost, or the mended step that `src/Salon.Host/DeskFeed.cs` gives the page. `tests/Salon.Host.Tests/ProposalCommandTests.cs` checks `Builds:` and `Reshapes:` the same way.
> - `docs/salon/manual/page.md` lists the mock scenes under "`serve --mock <scene>`". `change-taken-back` and `behind-main` are missing, and what it says of `landing-checks` leaves out that scene's kept rows. The scenes are in `src/Salon.Mock/Scenes.cs`. Compare the whole list with that file and add any other that is missing.
>
> Keep the five apart in the account. Do not write `docs/salon/manual/server.md`: three tasks under way change it. If item 1 makes a sentence there untrue, say which in the account.
>
> It is done when the build and the first tier of tests pass, and each new test was seen to fail without its mend, or, where it guards code that is already right, with that code taken out for a moment.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-6 (high) | passed: All five gaps turned out to be real, and all five are mended. The build passes, and the 164 tests I selected pass, including some from the process tier. I left the full first tier to the check step. Each new or extended test failed with its mend, or the code it guards, taken out for a moment.  **1. Mended failures** - A quiet round no longer reads the Desk's conversation or opens the plan log for a failure that is mended and recorded, or no longer stands. - A standing failure re-reads the conversation only when it has moved. What you're told, and how often, is unchanged. - One behaviour differs: a mend that merges after the failure stops standing is no longer recorded as `stepMended`. That covers a step since ticked, dropped, reverted or failed again.  **2. Shared states** - The test you suggested would not have failed: without the shared line, the news reads into its own states, which the scheduler's count never sees. - My test adds both counts, which needed two small internal accessors.  **3. Argument clash** - `{part: 1, lines: 40}` now says "lines is given without line, and does not go with part." - It also names `whole`, `after`, `offset` and `count` when given.  **4. Revert count** - A revert takes back your own drops since the last landing as well as ticks, so "Revert N steps?" now counts them. - Drops made by an approved change are not counted, because the plan's log keeps them. - The wording on the page is still true; I updated the sentence in `page.md`.  **5. Tests and manual** - I added coverage for the real `DropStepAsync`, the `Mends:` line, and the mended step on the page. - The mock scene list in `page.md` was missing many more than `change-taken-back` and `behind-main`; I added them all and mentioned the `landing-checks` kept rows.  **Left for others** - **`server.md`:** item 1 makes its sentence about the server recording `stepMended` at its next look partly untrue. `SAL-CN-7` says the same. - **`SAL-CN-10`:** it still says a revert asks with the number of steps that lose their ticks. I can't write concept docs in this step. - **Not verified:** from reading the code, after a revert the page may show a step dropped by a change as waiting, although nothing will run it. I did not run this. | 365042 | dc7979dd |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-6 (high) | passed: - follow-up: server.md and SAL-CN-7 overstate when stepMended is written   docs/salon/manual/server.md ("At its next look the server records `stepMended` in the plan's log, once …") and docs/salon/concepts/SAL-CN-7-plan.md ("The failure is mended once that task is merged … which the plan's log records as `stepMended`") say every merged mend is recorded. After item 1, `Pass` in OwnerNews.cs records it only while the failure still stands. A mend that merges after the step was ticked, dropped, reverted or failed again is not recorded. That follows the brief. Add "while the failure still stands" to both. server.md was barred to this task, and the author reports both. - follow-up: SAL-CN-10 still says a revert counts lost ticks only   docs/salon/concepts/SAL-CN-10-gate.md, line 209: "Revert… in a menu, which asks with the number of steps that lose their ticks." The count now takes in the steps the person dropped since the last landing too, as page.md now says. The author reports it and left concept documents alone. - follow-up: A step a change dropped reads as waiting after a revert   Read in the code, not run. A revert sets the plan's branch back, so its document loses `dropped` on a step that an approved change dropped, while `PlanState.Steps` keeps it (`LandingRejected` does not touch `Steps`). `PlanView.Of` takes `Dropped` from the document only, so the step is no longer shown as dropped. `PlanSchedule` will not start it, as the approved step is dropped, and `PlanSchedule.Done` does not count it as given up, so what comes after it is held. This was so before the change. Leaving such drops out of `Unticks` agrees with what the log keeps. | 339256 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `AF815EFC57074346`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 11,679 tests passed

## Tool calls

- implement attempt 1: `read_file` 52, `search_files` 57, `test` 6, `build` 2, 2 refused
- review attempt 1: `read_file` 10, `search_files` 20, `test` 2

## Session compressions

- implement attempt 1: 1

## Friction

- refused: implement attempt 1: `read_file` refused 2 times: "More than one match. The first two start on lines 193 and 467. Give a longer anchor or read by line."
- waited: 11 min in all to start or for the machine's resources
- review finding: review attempt 1: passed with findings: "- follow-up: server.md and SAL-CN-7 overstate when stepMended is written   docs/salon/manual/server.md ("At its next look the server records `stepMended` in the plan's log, once …") and docs/salon/concepts/SAL-CN-7-plan.md ("The failure is mended once that task is merged … which the plan's log records as `stepMended`") say every merged mend is recorded. After item 1, `Pass` in OwnerNews.cs records it only while the failure still stands. A mend that merges after the step was ticked, dropped, reverted or failed again is not recorded. That follows the brief. Add "while the failure still stands" to both. server.md was barred to this task, and the author reports both. - follow-up: SAL-CN-10 still says a revert counts lost ticks only   docs/salon/concepts/SAL-CN-10-gate.md, line 209: "Revert… in a menu, which asks with the number of steps that lose their ticks." The count now takes in the steps the person dropped since the last landing too, as page.md now says. The author reports it and left concept documents alone. - follow-up: A step a change dropped reads as waiting after a revert   Read in the code, not run. A revert sets the plan's branch back, so its document loses `dropped` on a step that an approved change dropped, while `PlanState.Steps` keeps it (`LandingRejected` does not touch `Steps`). `PlanView.Of` takes `Dropped` from the document only, so the step is no longer shown as dropped. `PlanSchedule` will not start it, as the approved step is dropped, and `PlanSchedule.Done` does not count it as given up, so what comes after it is held. This was so before the change. Leaving such drops out of `Unticks` agrees with what the log keeps."

## Files reported changed

- `docs/salon/manual/page.md`
- `src/Salon.Cli/ProposalText.cs`
- `src/Salon.Core/PlanView.cs`
- `src/Salon.Engine/OwnerNews.cs`
- `src/Salon.Engine/PlanScheduler.cs`
- `src/Salon.Engine/ProposalWaits.cs`
- `src/Salon.Host/DeskFeed.cs`
- `src/Salon.Host/PlanMoves.cs`
- `src/Salon.Host/PlanRunner.cs`
- `src/Salon.Tools.Mcp/McpToolServer.cs`
- `tests/Salon.Core.Tests/PlanViewTests.cs`
- `tests/Salon.Host.Tests/DeskTests.cs`
- `tests/Salon.Host.Tests/EndedPlanCountsTests.cs`
- `tests/Salon.Host.Tests/OwnerNewsCountsTests.cs`
- `tests/Salon.Host.Tests/PlanResultTests.cs`
- `tests/Salon.Host.Tests/ProposalCommandTests.cs`
- `tests/Salon.Tools.Mcp.Tests/ServerTests.cs`
