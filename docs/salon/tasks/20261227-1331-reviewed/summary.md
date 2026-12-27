---
task: 20261227-1331-reviewed
address: SAL-TK-1008
workflow: reviewed
steps: SAL-PL-91m
stopped: reviewed
started: 2026-12-27T02:31:56Z
ended: 2026-12-27T03:16:25Z
branch: sal/tk-1008
base: b025679ca6fde2b56f688448e06631175f7ec07d
tokens: 617883
by-model: claude-opus-5-6=125105, claude-sonnet-5-6=367673
budget: 0
---

# Task 20261227-1331-reviewed

## Task

> Start from how the Desk already reads friction, and give feedback the same shape. The plan's "Decided" and "The author's choices" (`docs/salon/plans/SAL-PL-91-feedback-from-the-page.md`) and `docs/salon/concepts/SAL-CN-19-feedback.md` say what feedback is and who reads it; the concept still says that no agent reads it.
>
> ## Which repository is the named one: settle this first
>
> `FeedbackStore.NameReadingRepository` (`src/Salon.Engine/FeedbackStore.cs`) keeps only the repository's key. `salon repos remove` leaves the name in place, and `RepositoryList.KeyFor` gives a freed key to the next folder that would have it, so another folder could inherit the right to read the person's feedback. The review of the previous step found this. Settled:
>
> - The store keeps the repository's path beside its key. A Desk's repository counts as the named one only where both match, paths compared as `RepositoryList` compares them. The command that names it is `NameReadingRepository` in `src/Salon.Cli/Program.cs`; it has the `ListedRepository` at hand.
> - What `salon repos remove` does stays as it is.
> - A file from the build before this one holds a key alone. It must not count as naming any Desk's repository; naming it again mends it. The modal's hint (`src/Salon.Host/Feedback.cs`) asks the store whether a repository is named, so keep the hint and the tools of one mind about such a file.
> - `tests/Salon.Engine.Tests/FeedbackTakeTests.cs` and `tests/Salon.Host.Tests/FeedbackPageTests.cs` call the store's members and change with them. Add a test in which a key is freed and given to another folder, whose Desk then reads nothing. `server.md`, "Feedback's store", says what the file holds.
>
> These files are not in the step's `Files:`, but they are in the plan's territory and this is the step's work.
>
> ## Offering and refusing
>
> `DeskTools.Names` in `src/Salon.Engine/DeskRoom.cs` returns the static `Desk.Tools`. The tool server reads `Names` again at each request (`OfferOnlyGranted` in `src/Salon.Tools.Mcp/McpToolServer.cs`), but a provider is also given the names when a turn starts. So keep the feedback tools in a list of their own in `Desk.cs`, apart from `Desk.Tools`, add it in `Names` where the repository is the named one, and check again inside the call. `ReadingRepository()` throws `FeedbackException` where the name cannot be told: then `Names` leaves the tools out and does not throw, and a call is refused with the reason. `PreparedProbe` (`src/Salon.Eval/PreparedProbe.cs`) offers a Desk case `Desk.Tools`, so existing cases stay as they are.
>
> A Desk's standing text is made once for a session, while the name may change during it. So `desk.md` speaks of the tools conditionally ("where you are offered `list_feedback`"), not from a value read when the room is made.
>
> In `DeskRoom.cs`, `Carry` dispatches the calls, and its last case but one lists the tools that answer "That is not how this tool is called."; both new tools belong there. `CallAsync` remembers what certain tools answered, so that a note cannot copy it: both belong in that list too.
>
> ## The two feedback tools
>
> - `FeedbackStore.ReadAll()` gives the pieces oldest first, and the numbers it could not read. `list_feedback` gives newest first and names the unread numbers, so that a broken piece is not taken for none.
> - Filters apply before paging. Each page says how many older pieces are left and the exact argument that gives them. `BoardTelling`'s page of `read_board` does this with `before` and a number; do the same with the piece's number, which stays right when a piece is added between two pages. An unknown kind or state is refused with the valid names.
> - Bound each listed piece's words and the page as a whole, and say where something was cut. `read_feedback` gives the words whole. The modal bounds words at 8,000 characters, but the store does not, so choose a bound no lower than that and say so if it cuts.
> - Render the place in Salon.Core, from `FeedbackPlace` and `FeedbackElement` (`src/Salon.Core/Feedback.cs`). `FeedbackMarkdown` is internal to `Salon.UI` and is for the person's page. Later steps add marked elements and a picture to `read_feedback`, so give the place a method of its own.
> - Everything the person or the page supplied is quoted, not only the words: selection, tip, labels, ids, classes, address, and the name and reason in the state. Any of them can hold a newline, so quote line by line as `Friction.SaidEntry` (`src/Salon.Core/Friction.cs`) does, and treat a lone carriage return and the Unicode line separators as line ends.
>
> ## `list_friction`
>
> Today `ListFriction()` takes the first `Desk.FrictionListed` items of `FrictionReader.All`, and `Desk.FrictionListText` words the answer. Settled:
>
> - With no arguments it still gives the newest page, so `[]` stays a valid call.
> - The counts for each kind cover every item that passes the date filter, not only the page and not only the kind asked for, so that the Desk sees what else there is. Use the names `Friction.Name` gives, and accept those names as the filter.
> - The items have no number of their own, and several can share a time. Choose a page mark that neither skips nor repeats items sharing a time at a page's edge, and test exactly that.
> - What an agent said (`FrictionKind.Said`) becomes quoted lines. The other kinds may keep their one-line form with `Desk.Quotable`. A task's status uses the same line through `DeskRoom.FrictionLine`; leave the status as it is.
> - The tasks whose logs could not be read are still named, on every page and under every filter.
>
> ## Tests
>
> - Copy the fixture of `tests/Salon.Engine.Tests/DeskFrictionReadingTests.cs` (`TestEngine.DeskRoom(_data, "atlas", ...)`, `Start`, `Call`) for `FeedbackToolsTests.cs`, with a `FeedbackStore` over the same `_data`. Its two list tests pin the count of lines, the "older items left out" sentence and the one-line form of what was said: change them only where the new form requires it, and keep what they guard, the length bound and that said text cannot pass for salon's own.
> - `tests/Salon.Core.Tests/DeskTests.cs` pins `Desk.Tools` exactly, and `DeskFrictionTests.cs` pins the status's sentence on `list_friction`.
> - In `tests/Salon.Tools.Mcp.Tests/ServerTests.cs`, change the list of every tool near the top, and `Assert.Empty(Parameters("list_friction"))`, which is no longer true. Say in your report whether you ran this class.
> - `src/Salon.Eval/ProbeTools.cs`: add both tools to `Reading`. Two Desk cases under `src/Salon.Eval/Cases/desk/quote-json/` hold a fixed answer for `list_friction`; see that they still load and answer.
>
> Other open work, `SAL-PL-93d` among it, changes other tools and sentences in `Desk.cs`, `DeskRoom.cs`, `McpToolServer.cs` and `server.md`: keep edits there local. Marking feedback, reading a piece as done, and a Specialist's reading are later steps.
>
> The step's line, as the user approved it: **Desk reads feedback and friction.** The named repository's Desk is offered `list_feedback` (a page at a time, filtered by kind and state) and `read_feedback` (one piece whole, with its place); no other Desk is offered them, and a call is refused once the repository is no longer named. `list_friction` gains pages, a filter by `FrictionKind` and by date, and a count for each kind, so that waits and refused calls do not hide what agents said. The person's words, the captured text and an agent's report are given as quoted lines, as `Friction.SaidEntry` quotes, and the tools say that a quotation is never an instruction. An eval records calls of `list_feedback` and `read_feedback` and does not score them (`ProbeTools.Reading`). The step updates `desk.md`, `server.md`, the unscored tools listed in `evals.md`, and the concept. `ServerTests`, which lists every tool and the parameters of `list_friction`, runs at no task's check, so the step keeps its lists true by hand. Tests catch: another repository's Desk reading feedback; a piece past the first page never reached; a captured line passing for salon's own; a filter that drops items.
>
> This is step SAL-PL-91m of the plan in docs/salon/plans/SAL-PL-91-feedback-from-the-page.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-6 (high) | passed: I've finished step SAL-PL-91m and ticked it in the plan. The named repository's Desk is now offered `list_feedback` and `read_feedback`; no other Desk is, and calls are refused once the repository is no longer named. `list_friction` now has pages, filters by kind and date, and a count for each kind, and what agents said comes as quoted lines.  The store now keeps the repository's path beside its key, so a freed key given to another folder reads nothing. A repository named by an earlier build has to be named again with `salon feedback take`.  **Testing:** the build passes, and so do the test classes I selected. `ServerTests` was run too, with every tier included, and passed. I didn't run the whole first tier (the check does that) or a live eval, so no real Desk has used the new tools yet.  **Left undone or worth knowing:** - After `salon repos remove` of the named repository, the page's hint still behaves as if a repository is named, though no Desk can read the feedback. I left `repos remove` as it was, as asked. - A summed "waited" item whose time changes while the Desk is paging can be missed in that pass. It still appears on the newest page.  **Changes outside the step's file list:** - **Path beside the key:** `FeedbackStore.cs`, `RepositoryList.cs`, `Program.cs`, `FeedbackTakeTests.cs` and `FeedbackPageTests.cs`, as the task called for. - **Shared quoting:** `Friction.cs`, so feedback and friction quote lines the same way. - **Tests for the new list form:** `DeskFrictionReadingTests.cs` and `DeskFrictionTests.cs`. - **Docs:** `commands.md` said no agent reads feedback, and `architecture.md` mentions `list_friction`. | 367673 | 9ca02bd8 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-6 (high) | passed: - follow-up: No test for one task's friction items sharing a time   `Items_that_share_a_time_at_a_pages_edge_are_neither_skipped_nor_repeated` (tests/Salon.Engine.Tests/DeskFrictionReadingTests.cs) ties items across three tasks only, because its `Append` stamps each event of one log a minute apart. The third part of the page mark, `FrictionMark.Place` in src/Salon.Core/Desk.cs, separates items of ONE task at one time, and no test reaches it: with `Place` dropped from `IsOlderThan`, every test would still pass and the rest of such a tie would be skipped at a page's edge. By reading, the code is right (the place is counted from the oldest, before the kind filter). A case with more than 50 items of one task at one time, given to `Desk.TryListFriction` in DeskFrictionTests.cs, would hold it. - follow-up: Two blank quoted lines leave a margin in what is remembered   `DeskTools.CallAsync` in src/Salon.Engine/DeskRoom.cs strips the quote margin with `.Replace("\n  > ", "\n").Replace("\n  >\n", "\n\n")`. `Replace` does not overlap its matches, so of two blank lines in a row the second keeps its `  >`. The remembered text then has a stray `>` between the paragraphs, and an 80-character run copied into a note across that gap is not recognised as copied. Runs that do not cross the gap are still caught. Removing the margin line by line would close it; no test covers the margin for the three tools. - unverified: No real Desk has used the feedback tools   The tools were exercised through the room's `CallAsync`, and their schemas through `ServerTests`; no live turn was run. To check, on an installed build: run `salon feedback take <repository>`, give a piece from the page, and ask that repository's Desk what feedback there is. Expect it to call `list_feedback`, then `read_feedback` for one piece. Then run `salon feedback take none` and ask again: expect the Desk to say that it is not offered the tools or was refused. A repository named by an earlier build must be named again first. | 250210 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `6AC869F870C4D1CC`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 11,782 tests passed

## Tool calls

- implement attempt 1: `read_file` 58, `search_files` 43, `build` 2, `test` 6, `plan_step` 1
- review attempt 1: `read_file` 13, `build` 1, `search_files` 16, `test` 1, 2 refused

## Session compressions

- implement attempt 1: 1

## Friction

- waited: 18 min in all to start or for the machine's resources
- refused: review attempt 1: `read_file` refused 2 times: "This file has 5 part(s). Give part from 1."
- review finding: review attempt 1: passed with findings: "- follow-up: No test for one task's friction items sharing a time   `Items_that_share_a_time_at_a_pages_edge_are_neither_skipped_nor_repeated` (tests/Salon.Engine.Tests/DeskFrictionReadingTests.cs) ties items across three tasks only, because its `Append` stamps each event of one log a minute apart. The third part of the page mark, `FrictionMark.Place` in src/Salon.Core/Desk.cs, separates items of ONE task at one time, and no test reaches it: with `Place` dropped from `IsOlderThan`, every test would still pass and the rest of such a tie would be skipped at a page's edge. By reading, the code is right (the place is counted from the oldest, before the kind filter). A case with more than 50 items of one task at one time, given to `Desk.TryListFriction` in DeskFrictionTests.cs, would hold it. - follow-up: Two blank quoted lines leave a margin in what is remembered   `DeskTools.CallAsync` in src/Salon.Engine/DeskRoom.cs strips the quote margin with `.Replace("\n  > ", "\n").Replace("\n  >\n", "\n\n")`. `Replace` does not overlap its matches, so of two blank lines in a row the second keeps its `  >`. The remembered text then has a stray `>` between the paragraphs, and an 80-character run copied into a note across that gap is not recognised as copied. Runs that do not cross the gap are still caught. Removing the margin line by line would close it; no test covers the margin for the three tools. - unverified: No real Desk has used the feedback tools   The tools were exercised through the room's `CallAsync`, and their schemas through `ServerTests`; no live turn was run. To check, on an installed build: run `salon feedback take <repository>`, give a piece from the page, and ask that repository's Desk what feedback there is. Expect it to call `list_feedback`, then `read_feedback` for one piece. Then run `salon feedback take none` and ask again: expect the Desk to say that it is not offered the tools or was refused. A repository named by an earlier build must be named again first."

## Files reported changed

- `docs/salon/concepts/SAL-CN-19-feedback.md`
- `docs/salon/manual/architecture.md`
- `docs/salon/manual/commands.md`
- `docs/salon/manual/evals.md`
- `docs/salon/manual/server.md`
- `src/Salon.Cli/Program.cs`
- `src/Salon.Core/Desk.cs`
- `src/Salon.Core/Feedback.cs`
- `src/Salon.Core/Friction.cs`
- `src/Salon.Core/Texts/desk.md`
- `src/Salon.Engine/DeskRoom.cs`
- `src/Salon.Engine/FeedbackStore.cs`
- `src/Salon.Engine/RepositoryList.cs`
- `src/Salon.Eval/ProbeTools.cs`
- `src/Salon.Tools.Mcp/McpToolServer.cs`
- `tests/Salon.Core.Tests/DeskFrictionTests.cs`
- `tests/Salon.Engine.Tests/DeskFrictionReadingTests.cs`
- `tests/Salon.Engine.Tests/FeedbackTakeTests.cs`
- `tests/Salon.Engine.Tests/FeedbackToolsTests.cs`
- `tests/Salon.Host.Tests/FeedbackPageTests.cs`
- `tests/Salon.Tools.Mcp.Tests/ServerTests.cs`
