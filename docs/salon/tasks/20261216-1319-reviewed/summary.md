---
task: 20261216-1319-reviewed
address: SAL-TK-471
workflow: reviewed
steps: SAL-PL-39e
stopped: reviewed
started: 2026-12-16T02:19:18Z
ended: 2026-12-16T02:48:15Z
branch: sal/tk-471
base: 17a0f041fbafb7d32f8eea1089e204d009c5e821
tokens: 417401
by-model: claude-opus-5-5=66373, claude-sonnet-5-5=284655
budget: 0
---

# Task 20261216-1319-reviewed

## Task

> Redraw the transcript in `src/Salon.UI/Components/StepDetail.razor` (the `<details class="about transcript-fold">` block and its `ol.transcript`) so that the agent's text is the main reading and tool calls stay out of the way.
>
> The entries (`TranscriptItem` in `src/Salon.Core/TaskView.cs`):
> - `text`: drawn in full-width prose with its time, as the main reading.
> - `toolCall`: one collapsed line with the tool's name and the first words of its input, opening to the whole input. Its `Text` is `"{name} {input}"`. No output of these calls is recorded anywhere (`IAgentProvider` reports none), so there is none to show: do not add a way to record it, and say this in your account.
> - `salonTool` (`item.Call`): one collapsed line with its state (including the waiting text of a queued call), opening to what the item holds now: the report or output, the report line and the paths left changed. A failed, refused or timed-out call, and one that left files changed, must be recognisable while collapsed.
>
> The view:
> - A scroll view of bounded height, still inside the `<details>`. It is at the bottom when first opened (a closed `<details>` has no height to scroll, so handle the opening), stays at the bottom while entries arrive, and does not move when the reader has scrolled up.
> - A search field that filters entries by their text, a tool call's input included. Filter the entries the component already holds for the attempt, those before the latest window too, so a match is not missed. No feed change. Say when nothing matches.
> - A button that scrolls to the bottom.
> - `TranscriptWindow`, `Show all` and the keying by place (`@key="(attempt.Number, place)"`) stay, so that what a reader has opened stays open, on its own entry, as a newer feed arrives, also while filtering.
> - The scroll behaviour is a function in a script under `src/Salon.UI/wwwroot` (`chat.js` there is an example of how one is loaded), tested in the headless browser under `tests/Salon.Engine.Tests/Scripts/`.
>
> Styles in `src/Salon.UI/wwwroot/salon.css` (the `.transcript` rules, and their narrow-window rules).
>
> Docs: update `docs/salon/manual/page.md` and `docs/salon/design.md` where they describe the transcript (design.md's "Step detail" entry).
>
> Tests catch: a filter that hides an entry whose text matches; a filter that leaves out a tool call whose input matches; a view that scrolls to the bottom when the reader has scrolled up; an opened text that closes when a new entry arrives; the script throwing in the browser.
>
> Then build, and use `look` on a scene with a long transcript of text, agent tool calls and salon tool calls in several states (add one to `src/Salon.Mock/Scenes.cs` if none has it), in light, dark and below 640px. Say in your account what you saw.
>
> The step's line, as the user approved it: **Transcript with collapsed calls.** In `src/Salon.UI/Components/StepDetail.razor`, the transcript is drawn as a scroll view of bounded height whose text entries are the main reading and whose tool calls are one collapsed line each, with the tool's name and the first words of its input, opening to input and output, and salon's tools as one collapsed line with their state. The component adds a search field that filters entries by text and a button that scrolls to the bottom; the view opens at the bottom and stays at the bottom while entries arrive, unless the reader scrolled up. The scroll behaviour is a function in `src/Salon.UI/wwwroot` tested in the headless browser under `tests/Salon.Engine.Tests/Scripts/`. `TranscriptWindow`, `Show all` and the keying by place stay, so an open text is not lost to a newer feed. `salon.css` styles it. The step updates `docs/salon/manual/page.md` and `docs/salon/design.md` where either describes the transcript. Looked at with `look` in a scene with a long transcript of text and tool calls, in light, dark and below 640px. Tests catch a filter that hides an entry whose text matches, a filter that leaves out a tool call whose input matches, a view that scrolls to the bottom when the reader has scrolled up, an open text that closes when a new entry arrives, and the script throwing in the browser.
>
> This is step SAL-PL-39e of the plan in docs/salon/plans/SAL-PL-39-left-bar-and-inspector-transcript-tree-roles-commit-history.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: I redrew the step transcript for `SAL-PL-39e` and ticked the step. The last full test run, with the project's usual filter, passed. The new browser script test ran separately with every tier on and passed.  **What changed** - **Reading:** what the agent said is shown whole, with its time. - **Calls:** each tool call is one collapsed line. A salon call that failed, was refused, timed out or left files changed shows that while collapsed. - **Scrolling:** the transcript has its own scroll view. It opens at the newest entry, follows new ones unless you've scrolled up, and has a `Bottom` button. This is in the new `transcript.js`. - **Search:** it covers all of the attempt's entries, including call input and those older than the latest 500, and says when nothing matches. - **Also:** I added a `transcript` scene to `serve --mock` and updated `page.md` and `design.md`.  **No output for agent tool calls:** none is recorded anywhere, so these calls open to their input only. I added no way to record it.  **What I saw with `look`** - **Light and dark:** text stands out and calls stay compact. Failures and "Left files changed" are in red, and the queued call shows its place in line. Opening the failed build showed its errors, scrolling up brought up `Bottom`, and searching `ResumeFrom` left only the matching `Grep` call. - **Below 640px:** at first, one long call line stretched the whole step panel to about 1,000px and cut off "Left files changed". I fixed that and checked again at 420px. - **The "salon" label:** it is hidden at this width to save room.  **Still open** - **Page width at 420px:** the task page is still a bit wider than the window, even with the transcript closed, so you have to scroll sideways slightly. I left it alone. - **Live updates:** the mock scene doesn't add entries after loading, so I haven't watched a running transcript follow new ones. Only the browser script test covers that.  **Existing tests I changed** - Some needed the test setup to accept the new script import. - Assertions about the old "Output", "Reason", "Text" and "Tool" labels now match the new layout. - The column-versus-task-page comparison now ignores Blazor's element references. - The plane's "asks the module for nothing" test no longer counts the transcript's `follow` call. | 284655 | e2224789 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | passed: - note: Checked against the task; looked at the transcript scene   I read the diff of StepDetail.razor, transcript.js, salon.css, the scene, the tests and the docs. The build passed. TranscriptScriptTests (process tier, run with everyTier) passed. In the `transcript` scene I opened DEM-TK-1's implement step (/list, then Open) and checked these. Light: the transcript opens at the newest entry, the queued `test` with its waiting text. Text reads whole with Markdown. Agent calls are one line with their name and first words. The salon calls show passed/failed, Refused, Timed out and 'Left files changed' while collapsed, the bad ones in red. Scrolling up brings up `Bottom ↓`. Dark at 420px: the call lines wrap and the search field filters to the `Grep` call whose input holds 'ResumeFrom'. - note: Text entries are no longer folded, so 'open text' is a call   The task asks for text in full prose, so the old LongText fold on what was said is gone. The test 'an opened text that closes when a new entry arrives' now opens an agent call instead (LongTextTests.An_open_entry_stays_open_while_the_transcript_grows_past_what_is_shown). Its open state is kept in `_openCalls` by (attempt, place), and FirstShown keeps an opened call inside the window. The test fails if either is lost: it grows the feed from 500 to 520 and then filters. The plan step's 'opening to input and output' is ticked whole, although agent calls open to input only. The task asked for that, because no output is recorded, and design.md and page.md say so. - follow-up: Task page slightly wider than a 420px window   At 420px the 'Decline' button and the graph run past the right edge, with the transcript closed too. This comes before this change (the author reported it as well) and is not from the transcript. - unverified: Following live entries on the served page   The mock scene adds no entries after it loads, so I could not watch the served page follow new ones. Only the headless test covers this: it adds entries to the DOM directly. | 132746 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `931B679BB9275B8B`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 7,850 tests passed

## Tool calls

- implement attempt 1: `build` 1, `look` 16, `test` 4, `plan_step` 1, 1 refused
- review attempt 1: `build` 1, `look` 7, `test` 1, 1 refused

## Session compressions

- implement attempt 1: 1

## Friction

- waited: 5 min in all to start or for the machine's resources
- refused: implement attempt 1: `look` refused once: "Step 1: `do` is missing."
- refused: review attempt 1: `read_log` refused once: "The task's description does not cite SAL-TK-471, so its log is not given."
- review finding: review attempt 1: passed with findings: "- note: Checked against the task; looked at the transcript scene   I read the diff of StepDetail.razor, transcript.js, salon.css, the scene, the tests and the docs. The build passed. TranscriptScriptTests (process tier, run with everyTier) passed. In the `transcript` scene I opened DEM-TK-1's implement step (/list, then Open) and checked these. Light: the transcript opens at the newest entry, the queued `test` with its waiting text. Text reads whole with Markdown. Agent calls are one line with their name and first words. The salon calls show passed/failed, Refused, Timed out and 'Left files changed' while collapsed, the bad ones in red. Scrolling up brings up `Bottom ↓`. Dark at 420px: the call lines wrap and the search field filters to the `Grep` call whose input holds 'ResumeFrom'. - note: Text entries are no longer folded, so 'open text' is a call   The task asks for text in full prose, so the old LongText fold on what was said is gone. The test 'an opened text that closes when a new entry arrives' now opens an agent call instead (LongTextTests.An_open_entry_stays_open_while_the_transcript_grows_past_what_is_shown). Its open state is kept in `_openCalls` by (attempt, place), and FirstShown keeps an opened call inside the window. The test fails if either is lost: it grows the feed from 500 to 520 and then filters. The plan step's 'opening to input and output' is ticked whole, although agent calls open to input only. The task asked for that, because no output is recorded, and design.md and page.md say so. - follow-up: Task page slightly wider than a 420px window   At 420px the 'Decline' button and the graph run past the right edge, with the transcript closed too. This comes before this change (the author reported it as well) and is not from the transcript. - unverified: Following live entries on the served page   The mock scene adds no entries after it loads, so I could not watch the served page follow new ones. Only the headless test covers this: it adds entries to the DOM directly."

## Files reported changed

- `docs/salon/design.md`
- `docs/salon/manual/page.md`
- `src/Salon.Mock/Scenes.cs`
- `src/Salon.UI/Components/StepDetail.razor`
- `src/Salon.UI/wwwroot/salon.css`
- `src/Salon.UI/wwwroot/transcript.js`
- `tests/Salon.Engine.Tests/Scripts/TranscriptScriptTests.cs`
- `tests/Salon.UI.Tests/ChangeSignTests.cs`
- `tests/Salon.UI.Tests/ChatTests.cs`
- `tests/Salon.UI.Tests/CommandReportUiTests.cs`
- `tests/Salon.UI.Tests/LongTextTests.cs`
- `tests/Salon.UI.Tests/PageTests.cs`
- `tests/Salon.UI.Tests/PlaneBehaviourTests.cs`
