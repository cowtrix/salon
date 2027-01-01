---
task: 20270102-0034-assembled
address: SAL-TK-1308
workflow: assembled
stopped: gate
started: 2027-01-01T13:34:59Z
ended: 2027-01-01T13:52:00Z
branch: sal/tk-1308
base: d5d7c8cc4359a634bb824df2112f2be9731fa4b9
tokens: 402168
by-model: claude-opus-5-6=112123, claude-sonnet-5-6=177922
budget: 0
---

# Task 20270102-0034-assembled

## Task

> Draw who was given a board post as a few icons in a row, with the details in the hint of each.
>
> ## What the person said (feedback 41, of the project board in the command bar)
>
> > Specialist read receipts are poorly presented. Consider: specialists and desks have icons. Read receipts could be represented as grayed-out or full color depending on read state, and the more detailed information could be shown on tooltip. The read receipts section could therefore just be a few icons in a row.
>
> What follows was found by reading the code. Nothing was run.
>
> ## Where
>
> - `src/Salon.UI/World/BoardView.razor`: the block `board-given`, with `Listed` and `Stands`. Today it is a list of names, each with words such as "Given 14:05 · 2 turns since", "Not yet given" or "No record".
> - `src/Salon.UI/IWorldFeed.cs`: `BoardReceipt(string Agent, BoardDelivery Delivery)`. `Agent` is the text of a `BoardAgent` (`src/Salon.Core/Board.cs`), such as "the Specialist docs".
> - `src/Salon.UI/World/AgentMark.razor` and `src/Salon.UI/Plane/PersistentMark.razor`: the small mark of an agent that lasts. A Desk has a lamp, a Specialist its own icon or the initial of its name, and a plan's owner two empty rings. They are drawn from a `WorldNode`.
> - `src/Salon.Host/DeskFeed.cs`: `Entry` makes the receipts. `Signature` decides whether a board has changed, and the page is told only then.
> - `src/Salon.Mock/MockWorld.cs` (`Post`) and `src/Salon.Mock/Scenes.cs` (`Receipts`, the scene `board-receipts`) make receipts too.
> - `src/Salon.UI/wwwroot/salon.css`: the `.board-given` rules and `.agent-mark`.
>
> ## What is wanted
>
> 1. **One row of marks** after "Given to", one for each agent, in the order of today: the agents the post tags first, then the others, latest first. Use the marks that exist. Draw no new icon.
> 2. **Full colour where the post was given, grey where it was not yet given.** "No record" is not the same as "Not yet given", and must look different from it by more than a shade.
> 3. **The details in the hint** of each mark (`Tip.On`): who the agent is, and the words that stand there today (given when and the turns since, "Not yet given" or "No record").
> 4. **A plan's owner** has nothing inside its mark, so two owners would look alike. Show the plan's address beside the mark.
> 5. **Many agents.** Where a row of marks makes the count "N others" needless, take the count away and let the row wrap. Keep it if the row could still grow too long, and say why in the report.
> 6. "No one yet", "No record" for a post with nobody to name, and "Earlier receipts not recorded" stay as words.
>
> ## Take care
>
> - A receipt says that a turn shown the post succeeded, not that the agent read it (`docs/salon/concepts/SAL-CN-14-board.md`). Write "given", and never "read", although the person's words say read receipts.
> - Colour alone must not carry the state. Each mark has a spoken name with the agent and its state, and its details can be reached by keyboard and by touch as well as by pointer. `src/Salon.UI/wwwroot/tooltip.js` shows how hints open. `AgentMark` is hidden from screen readers, so the name belongs on what holds it.
> - A Specialist that has no node in the world any more, or no icon, shows the initial of its name.
> - If you put the icon into the receipt, put it into `Signature` in `DeskFeed` as well, or a changed icon would not show. If the view finds the agent's node in the world instead, `DeskFeed` may need no change. Prefer the simpler of the two. Do not find the kind of an agent by taking apart its text, if `BoardAgent` can be carried.
> - Read `docs/salon/styles/visual.md`, `layout.md` and `language.md` before you choose the look. Hints are `data-tip`, never `title`.
> - `tests/Salon.UI.Tests/older-styles.txt` lists older style declarations, among them those of `.board-given`. Delete the lines of the declarations you remove. Add none.
> - `SAL-PL-114` is changing other parts of `page.md` and `Scenes.cs` on its own branch. Change only what this needs.
>
> ## Also, in a file this task touches
>
> In `src/Salon.UI/IWorldFeed.cs`, two comments near lines 603 and 612 describe a value that may be null. Make them say that null means "not read or not available". Change no code for it.
>
> ## Document
>
> `docs/salon/manual/page.md`, the item "Each repository has one board, read and written in the command bar": the sentences from "Under "Given to" each agent reads" to those on the latest three. Also the line on the scene `board-receipts`, if its words no longer hold.
>
> ## How to tell it is done
>
> - Tests in `tests/Salon.UI.Tests/BoardBarTests.cs` show, in the scene `board-receipts`: one mark for each agent; given, not yet given and no record each told apart in the markup and in the spoken name; the hint with the time and the turns since; a Specialist without an icon by its initial; two plan owners told apart by address. The tests there of today look for the words in the text, and may be changed to look in the names and hints.
> - The facts the tests check today (the day shown for a receipt of a later day, "No one yet" against "No record", "Earlier receipts not recorded") are still checked.
> - If `BoardReceipt` changes, `tests/Salon.Host.Tests/BoardFeedTests.cs` passes with no change to which receipts it expects.
> - The scene was looked at, where the step can look, at 390 and 1280 pixels, in light and dark: grey and full colour are easy to tell apart in both.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-6 (high) | passed: Under each board post, "Given to" is now one row of agent marks that wraps, in place of the list of names. The build passes, and so do all the `Salon.UI.Tests` that the usual filter runs and the `BoardFeedTests`.  **What you see** - **Order:** tagged agents come first, then the others, latest first. - **State:** given marks are in colour and not yet given marks are grey. "No record" is grey with broken rings. - **Details:** each mark's hint and spoken name give the agent and the words that stood there before, such as "the Desk: Given 19:05 · 1 turn since". - **Plan owners:** the plan's address stands beside the mark, as the usual address badge, so pressing it selects the plan. - **Words:** "No one yet", "No record" and "Earlier receipts not recorded" are unchanged. - **"N others":** I removed the count, so every mark shows.  **Code changes** - `BoardReceipt.Agent` is now a `BoardAgent`, and the view finds the agent's node in the world. `DeskFeed`'s `Signature` needed no change. - The `board-receipts` scene now has a Specialist with an icon. Its other Specialist, critic, is not listed, so its mark shows "C". - The two `IWorldFeed` comments now say null means not read or not available. - I updated the board passage in `page.md`. The line describing the scene still holds.  I looked at the scene at 1280 and 390 pixels, in light and dark, and grey and colour are easy to tell apart in all four.  **Not verified** - I could not try a long press on a touch screen. On a phone, holding a mark should show its hint. - I ran no screen reader, and none of the process-tier tests.  **For you to consider** - `docs/salon/styles/layout.md` says an icon is never all that names an agent. The row you asked for is an exception, and I may not edit that file. - On a phone, a post given to many plan owners would make a tall row. By my estimate, 20 owners would take about 8 to 10 lines. | 177922 | b414c601 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-6 (high) | passed: - unverified: Long press on a mark opens its hint on a phone   look has no touch input. By reading, tooltip.js shows the hint of any data-tip holder after a 500 ms press, and .board-mark carries data-tip, so it should work. To check: on a phone, open the board of a repository, hold a mark after "Given to" for a second, and expect a hint such as "the Desk: Given 19:05 · 1 turn since" that stays after the finger lifts. - follow-up: layout.md does not yet allow marks without names   docs/salon/styles/layout.md, "The plane": "The icon is never all that names the agent, and a screen reader does not read it." The row of board receipts now names a Desk or a Specialist by its mark alone, with the name in the hint and the spoken name, as the person asked. The guide should name this exception. In "Where each thing is read and answered", the sentence "Under its text each post shows who was given it and the turns each has taken since" should say that the turns are in each mark's hint. The author reported that it could not edit that file. - follow-up: One line of the board passage in page.md is not wrapped   docs/salon/manual/page.md, line 200: the line beginning 'given" or "No record"; the time stands alone' runs on to 'where it is from before', well past the width at which the lines around it wrap. The words are right; only the line break is missing. | 224246 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `DF5324D104E7C1F4`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 14,101 tests passed

## Tool calls

- implement attempt 1: `read_file` 31, `search_files` 26, `list_files` 1, `build` 3, `test` 3, `look` 8
- review attempt 1: `read_file` 22, `build` 1, `look` 10, `search_files` 9, `test` 1, 2 refused

## Friction

- refused: review attempt 1: `read_file` refused 2 times: "lines is given without line. Choose part (optionally whole), line with lines, or after or offset with count."
- review finding: review attempt 1: passed with findings: "- unverified: Long press on a mark opens its hint on a phone   look has no touch input. By reading, tooltip.js shows the hint of any data-tip holder after a 500 ms press, and .board-mark carries data-tip, so it should work. To check: on a phone, open the board of a repository, hold a mark after "Given to" for a second, and expect a hint such as "the Desk: Given 19:05 · 1 turn since" that stays after the finger lifts. - follow-up: layout.md does not yet allow marks without names   docs/salon/styles/layout.md, "The plane": "The icon is never all that names the agent, and a screen reader does not read it." The row of board receipts now names a Desk or a Specialist by its mark alone, with the name in the hint and the spoken name, as the person asked. The guide should name this exception. In "Where each thing is read and answered", the sentence "Under its text each post shows who was given it and the turns each has taken since" should say that the turns are in each mark's hint. The author reported that it could not edit that file. - follow-up: One line of the board passage in page.md is not wrapped   docs/salon/manual/page.md, line 200: the line beginning 'given" or "No record"; the time stands alone' runs on to 'where it is from before', well past the width at which the lines around it wrap. The words are right; only the line break is missing."

## Files reported changed

- `docs/salon/manual/page.md`
- `src/Salon.Host/DeskFeed.cs`
- `src/Salon.Mock/MockWorld.cs`
- `src/Salon.Mock/Scenes.cs`
- `src/Salon.UI/IWorldFeed.cs`
- `src/Salon.UI/World/BoardView.razor`
- `src/Salon.UI/wwwroot/salon.css`
- `tests/Salon.Host.Tests/BoardFeedTests.cs`
- `tests/Salon.UI.Tests/BoardBarTests.cs`
- `tests/Salon.UI.Tests/older-styles.txt`
