---
task: 20261228-1119-reviewed
address: SAL-TK-1075
workflow: reviewed
steps: SAL-PL-96f
stopped: reviewed
started: 2026-12-28T00:19:51Z
ended: 2026-12-28T01:14:05Z
branch: sal/tk-1075
base: 30023d49e06d40ccc069a44a517e11743dfa94e5
tokens: 355461
by-model: claude-opus-5-6=76592, claude-sonnet-5-6=202277
budget: 0
---

# Task 20261228-1119-reviewed

## Task

> Start here. The drawing is done: SAL-PL-96e's `PersistentMark` in `src/Salon.UI` already draws a Specialist's `WorldNode.Icon` on the plane, in its key, in the list, in the column heading and in the conversation header, and draws the first letter of the name where the node has no icon. This step sets, keeps and carries the icon. Nothing in `src/Salon.UI` needs to change.
>
> ## The tool
>
> - `src/Salon.Core/SpecialistAgent.cs`: the names of a Specialist's tools are constants here, and `Tools` lists them. `Standing` fills `src/Salon.Core/Texts/specialist.md` from a dictionary with a key for each tool name (`withdrawTool`, `waitTool`). Add a key for the new tool in the same way.
> - `src/Salon.Tools.Mcp/McpToolServer.cs`: copy the form of `WaitOnTask` or `OwnTasks`, whose descriptions begin "For a Specialist:" and end "Refused from anything else." `NameTask` shows how an emoji argument is described.
> - `src/Salon.Engine/SpecialistRoom.cs`, the inner class `SpecialistTools`: `Names` spreads `SpecialistAgent.Tools`, so the tool is granted from the first turn. `CallAsync` ends in a switch: add an arm beside `Desk.Note`, and add the name to the arm that answers "That is not how this tool is called."; without that, a call with the wrong number of arguments is told that there is no such tool. `Refused` makes a refusal.
> - `src/Salon.Core/TaskNames.cs`: `IsOneEmoji` is the check, and the refusal text for a task's icon stands near the top of the file.
> - `src/Salon.Eval/PreparedProbe.cs` takes `SpecialistAgent.Tools` too, so a probe of a Specialist is offered the tool. See whether the probe has to answer it.
>
> ## Keeping it
>
> - `room.Settings.Directory` is the Specialist's folder, the same path as `SpecialistRoom.Folder`. The icon set last replaces the one before.
> - `DeskNotes.cs` (around line 340) writes a pending file and moves it over the old one. Write the icon in that way, since the page reads the folder while a turn runs.
>
> ## Carrying it to the page
>
> - `src/Salon.Core/SpecialistPicture.cs`: add the icon as an init property, null until one is set.
> - `src/Salon.Engine/SpecialistPictures.cs`: `Picture` calls `Conversation` where the folder exists, in every phase. Read the icon beside the notes there. This class writes nothing. An icon file that cannot be read, or that does not hold one emoji, gives no icon, and leaves the rest of the picture as it is.
> - `src/Salon.Core/WorldView.cs`: `SpecialistNode` builds its node in `Unheld`; set `Icon` there, so that a paused Specialist keeps it. The comment on `WorldNode.Icon` names only a task's emoji: correct it.
> - `src/Salon.Host/DeskFeed.cs`: `RefreshSpecialists` reads the pictures again every `SpecialistLook` (3 seconds), also during a turn, and compares them as serialized JSON. An ordinary property of the record is therefore noticed with no change to this file. Prove it with the test below.
>
> ## Words
>
> - `src/Salon.Core/Texts/specialist.md`: a few sentences, in the form of its other sections. Say that the icon stands for the Specialist on the page, that the page shows the first letter of its name until it sets one, that it can set one on its first turn, and that it need not change it later without a reason.
> - `docs/salon/manual/page.md`, the item "An agent that lasts is a circle with a second ring inside it" (line 37): "Nothing sets a Specialist's emoji yet." becomes untrue. Put the new behaviour in its place.
> - `docs/salon/manual/server.md`, "A Specialist's conversation" (line 1009).
>
> ## The mock
>
> `src/Salon.Mock/Scenes.cs`, `Specialists` (line 514), has two Specialists, Exports and Reports. Give Exports an icon and leave Reports without. `AddSpecialist` in `MockWorld.cs` and `MockWorld.Specialists.cs` (line 292) both build the node with `WorldView.SpecialistNode`, so the icon follows from the picture. If a drawing test now expects the letter for Exports, correct what it expects.
>
> ## Tests
>
> - `tests/Salon.Engine.Tests/SpecialistRoomTests.cs`: copy the helper `Note`, which calls a tool through `room.Tools(...)`, and `A_refused_note_is_said_of_the_specialists_notes_and_not_of_the_desks` for the refusals. A refused call leaves the icon set before as it was. Two Specialists keep their own icons, as in `Sibling_specialists_and_the_desk_each_keep_their_own_history_and_notes`.
> - `tests/Salon.Host.Tests/SpecialistFeedTests.cs`: its `Look()` moves the clock and refreshes the feed. Set the icon by the tool while a turn is open, after the feed has already read the Specialist without one, and expect it on the node in `_feed.World`. For the restart, make a second `DeskFeed` over the same data folder, as the constructor does, and expect the icon there.
> - `tests/Salon.Tools.Mcp.Tests/ServerTests.cs`: besides `EveryTool`, the tests near line 372 check a tool's parameters.
>
> ## Look at it
>
> SAL-PL-96e's reviews found that nobody had seen an emoji in the mark in a browser, since no scene had one, nor the signs of waiting and stalled on a Specialist's mark. If you can open the mock server in a browser, look at the scene with Exports and Reports on the plane, in the list, in the column heading and in the conversation header. The emoji should stand once in each place, inside the inner ring and clear of the signs of state. Look also at a waiting and a stalled Specialist. Say in your report what you saw and what you could not see. If the drawing itself is wrong, report it as a finding and do not work round it.
>
> The phone's Selected strip shows the name without the mark. That is known and is not part of this step.
>
> The step's line, as the user approved it: **A Specialist sets its icon.** A Specialist gets a tool `set_icon`, in `SpecialistAgent.Tools`, `McpToolServer` and the dispatch of `SpecialistRoom`, usable on its first turn or any later one. The tool refuses anything but exactly one emoji (`TaskNames.IsOneEmoji`). The icon is kept in `SpecialistRoom.Folder` on the machine, is not part of the definition file, and needs no merge and no confirmation. `SpecialistPictures.Read` carries the icon on `SpecialistPicture` to `WorldView.SpecialistNode`, which sets `WorldNode.Icon`, so that every place of SAL-PL-96e shows the icon. `specialist.md` tells the Specialist of the tool and when to use it, by the rules of `docs/salon/styles/language.md`. Give a mock scene a Specialist with an icon beside one without. Say in `docs/salon/manual/page.md` that the icon is kept by the machine and may differ between machines. In `docs/salon/manual/server.md`, "A Specialist's conversation", add the icon's file to the sentence that says what a Specialist's folder holds, and `set_icon` to the list of the only tools salon gives a Specialist. Add `set_icon` to `EveryTool` in `tests/Salon.Tools.Mcp.Tests/ServerTests.cs`, which lists by hand every tool the server offers. Tests are to catch an icon lost when the server restarts, an icon set during a turn that the page does not show, and a text of two emoji or a word that is accepted.
>
> This is step SAL-PL-96f of the plan in docs/salon/plans/SAL-PL-96-plane-sections-archive-and-agent-icons.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-6 (high) | passed: `SAL-PL-96f` is built and ticked: a Specialist can set its emoji with `set_icon`. One corrected drawing test has not been run again.  **What changed** - **Tool:** `set_icon` accepts exactly one emoji. Two emoji or a word are refused and the earlier icon stays. - **Keeping and showing it:** the icon is stored as `icon.txt` in the Specialist's folder, so it survives a restart. The page shows it even if it is set during a turn. An unreadable or invalid file gives no icon and leaves the rest of the Specialist's details alone. - **Words and mock:** the Specialist's standing text, `page.md` and `server.md` describe the icon. In the mock, Exports has one and Reports does not. No packages or references were added. - **Probes:** `src/Salon.Eval/ProbeTools.cs` now records `set_icon` without scoring it. Otherwise a Specialist setting its icon on a first turn would be scored as its first act.  **Tests** - The last completed run had one failure: a drawing test in `tests/Salon.UI.Tests/SpecialistTests.cs` still expected the letter "E" for Exports. Everything else passed (Core 14, UI 419, Engine 10, Tools.Mcp 43, Host 25), including the server tests that the workflow's test filter leaves out. - I corrected both expectations in that test. The rerun waited 10 minutes for the machine and never started, so the check step will be its first run. The build was not repeated after that edit either. - That test file is not among those the plan lists, so it will be reported at the plan's gate.  **What I saw in the browser** - On the plane, in the column heading and in the conversation header, the emoji appeared once beside or inside the mark. On the plane it sat inside the inner ring, clear of the state sign. - I checked the list row and the waiting sign by temporarily giving another mock scene's Specialist an icon, then removed it. The sign stayed clear of the emoji. - I found no drawing fault, though the emoji is very small and hard to make out in the headings. - A stalled Specialist could not be seen because none exists: only tasks and plan steps can be stalled. - I did not look at the plane's key, phone width or dark mode.  **Left for others** - `docs/salon/manual/evals.md`, which I may not edit, lists the tools that probes do not score. It should now include `set_icon`. - A Specialist is not told which icon it has already set, so a fresh session could replace it without knowing the old one. Adding it to the standing text would fix that. | 202277 | 8e5d0e69 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-6 (high) | passed: - follow-up: evals.md omits set_icon from the unscored tools   src/Salon.Eval/ProbeTools.cs now records set_icon without scoring it. docs/salon/manual/evals.md (the paragraph at about line 40 to 47 that begins "A turn or an authoring step is scored by the first call") lists the tools that are not scored and does not name it. The file lay outside what the author could write. Add `set_icon` beside `own_tasks`, or beside `send_report` and `edit_file`. - follow-up: A Specialist is not told which icon it has set   src/Salon.Core/Texts/specialist.md says to change the icon later only with a reason, but neither the standing text nor any tool tells a fresh session whether an icon is set, or which. A Specialist whose session was lost may set another without knowing that it replaces one. The step did not ask for this. The icon could be read with SpecialistIcon.Read and given to SpecialistAgent.Standing. - unverified: A real model has not called set_icon   The tests call the tool through SpecialistRoom and through the MCP server with a recording stand-in, not from a live Specialist's turn. After an install, message an active Specialist and ask it to set its icon. Expect the emoji in its mark on the plane within a few seconds, while the turn may still run, and the same emoji after the server restarts. - unverified: Waiting sign beside an emoji rests on the author's look   No scene has a Specialist that both has an icon and waits on the person: Exports, the one with an icon, shows the sign for not started. I saw that sign clear of the emoji. The author reports seeing the waiting sign clear of it too, by a temporary change to another scene that is not in the diff. The author also reports that no Specialist can be stalled, which I did not check. To see the waiting sign, let a Specialist with an icon ask a question and look at its mark on the plane: the emoji should stay inside the inner ring, clear of the sign. | 153184 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `FF0C2B128DD70566`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 12,362 tests passed

## Tool calls

- implement attempt 1: `read_file` 28, `search_files` 29, `build` 3, `test` 5, `look` 4, `plan_step` 1
- review attempt 1: `read_file` 11, `build` 1, `search_files` 7, `test` 2, `look` 3

## Session compressions

- implement attempt 1: 1

## Friction

- waited: 21 min in all to start or for the machine's resources
- review finding: review attempt 1: passed with findings: "- follow-up: evals.md omits set_icon from the unscored tools   src/Salon.Eval/ProbeTools.cs now records set_icon without scoring it. docs/salon/manual/evals.md (the paragraph at about line 40 to 47 that begins "A turn or an authoring step is scored by the first call") lists the tools that are not scored and does not name it. The file lay outside what the author could write. Add `set_icon` beside `own_tasks`, or beside `send_report` and `edit_file`. - follow-up: A Specialist is not told which icon it has set   src/Salon.Core/Texts/specialist.md says to change the icon later only with a reason, but neither the standing text nor any tool tells a fresh session whether an icon is set, or which. A Specialist whose session was lost may set another without knowing that it replaces one. The step did not ask for this. The icon could be read with SpecialistIcon.Read and given to SpecialistAgent.Standing. - unverified: A real model has not called set_icon   The tests call the tool through SpecialistRoom and through the MCP server with a recording stand-in, not from a live Specialist's turn. After an install, message an active Specialist and ask it to set its icon. Expect the emoji in its mark on the plane within a few seconds, while the turn may still run, and the same emoji after the server restarts. - unverified: Waiting sign beside an emoji rests on the author's look   No scene has a Specialist that both has an icon and waits on the person: Exports, the one with an icon, shows the sign for not started. I saw that sign clear of the emoji. The author reports seeing the waiting sign clear of it too, by a temporary change to another scene that is not in the diff. The author also reports that no Specialist can be stalled, which I did not check. To see the waiting sign, let a Specialist with an icon ask a question and look at its mark on the plane: the emoji should stay inside the inner ring, clear of the sign."

Said by agents, in their own words:

- implement attempt 1:
  > A rerun of the UI tests after a two-line test fix waited over 10 minutes in the machine's queue (3 of 6, then 3 of 8) and was given up to stay within the step's time limit, so the fix went to the check step unproven. Running a small selection ahead of large ones, or not counting queue time against the step, would have spared it.

## Files reported changed

- `docs/salon/manual/page.md`
- `docs/salon/manual/server.md`
- `src/Salon.Core/SpecialistAgent.cs`
- `src/Salon.Core/SpecialistPicture.cs`
- `src/Salon.Core/Texts/specialist.md`
- `src/Salon.Core/WorldView.cs`
- `src/Salon.Engine/SpecialistIcon.cs`
- `src/Salon.Engine/SpecialistPictures.cs`
- `src/Salon.Engine/SpecialistRoom.cs`
- `src/Salon.Eval/ProbeTools.cs`
- `src/Salon.Mock/Scenes.cs`
- `src/Salon.Tools.Mcp/McpToolServer.cs`
- `tests/Salon.Engine.Tests/SpecialistRoomTests.cs`
- `tests/Salon.Host.Tests/SpecialistFeedTests.cs`
- `tests/Salon.Tools.Mcp.Tests/ServerTests.cs`
- `tests/Salon.UI.Tests/SpecialistTests.cs`
