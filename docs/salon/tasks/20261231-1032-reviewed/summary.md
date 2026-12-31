---
task: 20261231-1032-reviewed
address: SAL-TK-1189
workflow: reviewed
steps: SAL-PL-109g
stopped: reviewed
started: 2026-12-30T23:32:57Z
ended: 2026-12-31T00:07:22Z
branch: sal/tk-1189
base: 1278760e20351511ae73ee76dffa6b64473ce5cd
tokens: 224024
by-model: claude-opus-5-6=58814, claude-sonnet-5-6=106396
budget: 0
---

# Task 20261231-1032-reviewed

## Task

> SAL-PL-109c built the line that shows a hand-over in a conversation. This step corrects one sentence of it and shows and tests the two states nobody has seen drawn. The states themselves are right and are tested from a real log in `tests/Salon.Host.Tests/DeskSourceTests.cs`: leave the feed, the records and the ordering of rows alone.
>
> **The words** (`src/Salon.UI/World/Widgets/HandoverView.razor`, the case `HandoverState.Done`)
> - The line stands at the time the hand-over was asked for (`HandoverWidget.At`), and rows run newest first. The agent's reply of the turn that handed over therefore stands above the line, as later, though it belongs to the old session.
> - The session ends when that turn ends well. The next turn begins the new session, whether the person's message or something salon tells the agent began that turn. So words that point at "the first message after this" or at "your next message" are both wrong.
> - One wording that seems to hold in every case: "Handed over. The session ended with the turn that wrote the note, and the turn after it begins a new one." Use it or a shorter one that stays true in the three cases the step names. Keep "Handed over." at the start: a test tells a done hand-over by it.
> - The line is shown for good, so it must also read truly long after the new session has begun.
>
> **The scene** (`src/Salon.Mock/Scenes.cs`, `Handovers`, about line 817, and its description, about line 165)
> - `world.ShowHandover(conversation, from, state, note, reason)` in `src/Salon.Mock/MockWorld.cs` adds the line. It takes `Waiting` and `UnderWay` as it is.
> - In the Desk's conversation, put the reply of the turn that handed over directly after the `ShowHandover` call and before "What comes next?", so that the scene shows the case this step mends. Check in the browser that the reply is drawn on the later side of the line.
> - An agent has at most one open request, so the waiting one and the one under way go to two further agents, not into the two conversations that are there. `ConversationKinds`-like examples stand just above `Handovers` in the same file: an owner with `AddPlan`, `WorldView.PlanNodeId` and `MayTalkTo`, and a Specialist with `AddSpecialist`.
> - For the one under way, `world.BeginTurn(id)` makes the agent answer, so that the rest of the page agrees with the line. Call it after the last `Say` of that conversation, because what an agent says ends its turn in the mock. `WithTurn` sets `Answering` from it for a plan's owner only, so an owner is the simpler choice for this one.
> - Keep the Desk's done hand-over and the failed one of the owner of DEM-PL-1: the person opens this scene later to see how a failed one reads.
>
> **The manual** (`docs/salon/manual/page.md`)
> - The scene `handovers` is named in the very long line that lists the `serve --mock` scenes, about line 898. Change only the words about this scene, and do not wrap or reorder the rest of the line: other branches add scenes to it.
>
> **The tests** (`tests/Salon.UI.Tests/ConversationRowsViewTests.cs`)
> - Copy `Only_a_hand_over_that_ended_the_session_says_so_and_opens_its_note`, about line 244, with its `DrawOf` and `Li`. Its rows are for `Done` and `Failed` only, and two of them look for "A new session begins", which your new words may change.
> - For `Waiting` and `UnderWay`, give the widget a note and a reason as well, so that a view that drew either would be caught. Check that the line says its own words, says neither "Handed over." nor "Not handed over.", and has no button.
>
> Done when the tests pass and the account says what was seen in `handovers` at both sizes, light and dark, for each of the four states.
>
> The step's line, as the user approved it: **Say when the new session begins.** The line of a hand-over that ended the session stands where the hand-over was asked for, so the agent's own reply of that turn is drawn as later than the line. Its words in `HandoverView.razor`, "A new session begins with the first message after this", then point at a reply of the old session. The step changes the words so that they stay true with that reply beside the line, with a later turn that salon's message began, and once the new session has begun. The scene `handovers` gets the agent's reply of the turn that handed over, a hand-over that waits and one under way. The scene's description in `src/Salon.Mock/Scenes.cs` and `docs/salon/manual/page.md` say so. Tests in `tests/Salon.UI.Tests/ConversationRowsViewTests.cs` draw a hand-over that waits and one under way, and catch either drawn as done or as failed, or with a note to open. The author and the reviewer look at `handovers` at 1280 x 720 and 390 x 844, in light and dark, and say in the account what they saw.
>
> This is step SAL-PL-109g of the plan in docs/salon/plans/SAL-PL-109-handover-command.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-6 (high) | passed: `SAL-PL-109g` is built and ticked in the plan. The build passes, and the tests I ran by name passed, including all 1121 UI tests in the last run.  **What changed** - **Words:** a finished hand-over now reads "Handed over. The turn after the one that wrote the note begins a new session." It is shorter than your suggested wording. It stays true beside the old session's reply, after a later turn that salon's message began, and long after the new session has begun. - **Scene `handovers`:**   - The Desk now replies straight after the hand-over line and before "What comes next?".   - The owner of DEM-PL-2 has a hand-over under way.   - The Specialist Exports has one waiting.   - The scene's description and `docs/salon/manual/page.md` say so. - **Tests:** a new test draws the waiting and under-way lines, each given a note and a reason. It catches either one shown as done or failed, or with a button to open. The existing test now looks for "begins a new session".  **What I saw in `handovers`**  I checked at 1280 x 720 and 390 x 844, each in light and dark. All four states looked the same in both themes, with the line readable in muted text.  \| State \| Where \| At 1280 \| At 390 \| \|---\|---\|---\|---\| \| Done \| Desk \| One line with the **Hand-over note** button beside it \| Words wrap to two lines, button below them \| \| Failed \| Owner of DEM-PL-1 \| "Not handed over. The agent wrote no note.", no button \| Same, on one line \| \| Under way \| Owner of DEM-PL-2 \| "Handing over…", with "is answering…" above it \| Same \| \| Waiting \| Specialist Exports \| "Hand-over waiting for the agent's turn.", no button \| Same \|  On the Desk, the reply "I have written the note…" is drawn above the hand-over line, which is the later side. I did not open the note dialog in the browser; the existing test covers opening it.  **Two faults in the made-up page, both left as they are** - The Specialist's side panel shows a red "No Specialist 'Exports' is listed." I saw it at 1280. This comes from adding the Specialist with `AddSpecialist`, as the step asked. - The Specialist's bar still offers `/handover` while its line says one is waiting. A real server would refuse a second request.  I did not need to change `MockWorld.cs`, and I changed no file outside the plan's list apart from the plan's own tick. | 106396 | beda89e7 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-6 (high) | passed: - follow-up: Mock offers /handover while one waits   In the scene `handovers`, the bar of the Specialist Exports lists `/handover` although its line says "Hand-over waiting for the agent's turn." `MockWorld.Handing` (src/Salon.Mock/MockWorld.cs, about line 453) judges by the turn, the pause and what was said, and not by a waiting `HandoverWidget`. Asking there would be accepted, where salon refuses a second request. Only the made-up page is affected. - follow-up: Exports' panel shows a red 'is listed' error   The Specialist's detail in `handovers` shows "No Specialist 'Exports' is listed.", seen at 1280 x 720 in light and dark. The scene adds it with `AddSpecialist` and never calls `world.Operate`, as the brief's example does. The scenes `specialist-asks` and `actions` are recorded with the same fault in earlier task summaries, so one mend in the mock would serve all of them. The person who opens this scene at the landing should know that the red line is not about the hand-over. | 117628 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `8425C62CCAB4854F`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 13,154 tests passed

## Tool calls

- implement attempt 1: `read_file` 27, `search_files` 16, `build` 1, `look` 5, `test` 2, `plan_step` 1
- review attempt 1: `read_file` 19, `build` 1, `search_files` 4, `look` 4, `test` 1

## Friction

- waited: 17 min in all to start or for the machine's resources
- review finding: review attempt 1: passed with findings: "- follow-up: Mock offers /handover while one waits   In the scene `handovers`, the bar of the Specialist Exports lists `/handover` although its line says "Hand-over waiting for the agent's turn." `MockWorld.Handing` (src/Salon.Mock/MockWorld.cs, about line 453) judges by the turn, the pause and what was said, and not by a waiting `HandoverWidget`. Asking there would be accepted, where salon refuses a second request. Only the made-up page is affected. - follow-up: Exports' panel shows a red 'is listed' error   The Specialist's detail in `handovers` shows "No Specialist 'Exports' is listed.", seen at 1280 x 720 in light and dark. The scene adds it with `AddSpecialist` and never calls `world.Operate`, as the brief's example does. The scenes `specialist-asks` and `actions` are recorded with the same fault in earlier task summaries, so one mend in the mock would serve all of them. The person who opens this scene at the landing should know that the red line is not about the hand-over."

## Files reported changed

- `docs/salon/manual/page.md`
- `src/Salon.Mock/Scenes.cs`
- `src/Salon.UI/World/Widgets/HandoverView.razor`
- `tests/Salon.UI.Tests/ConversationRowsViewTests.cs`
