---
task: 20261224-2111-reviewed
address: SAL-TK-815
workflow: reviewed
steps: SAL-PL-77b
stopped: reviewed
started: 2026-12-24T10:11:35Z
ended: 2026-12-24T10:20:02Z
branch: sal/tk-815
base: 7c16ac90542851bfae917b4997742de5db537410
tokens: 209317
by-model: claude-opus-5-6=64511, claude-sonnet-5-6=80295
budget: 0
---

# Task 20261224-2111-reviewed

## Task

> **What is wanted.** `look` must say when a page answered slowly, and must give an answer when a page freezes during a step. Today a reviewer can be shown a page that froze for many seconds as an ordinary picture, or wait until the tool call's own limit.
>
> **Start here**
> - `src/Salon.Engine/PageLooker.cs`: `ShootAsync` (the load, the loop over the steps, the implied last picture, the focus at the end), its local functions `TryAsync` and `PictureAsync`, the limits `ServeWait`, `LoadWait` and `LastWait`, the record `LookedPage`, and both `Said` functions. All the code of the step goes in this file.
> - `src/Salon.Engine/HeadlessBrowser.cs`, to read only (outside the plan's territory): `BrowserTab` takes one cancellation token when the tab is opened (`OpenTabAsync`) and uses it for every command. No method takes a token of its own. `Cdp.SendAsync` gives up the wait for an answer when that token is cancelled. `BrowserTab.DisposeAsync` does not use that token, so a tab whose token was cancelled is still closed.
> - `src/Salon.Engine/StepTools.cs`, `Looked`, to read only (outside the territory): it writes the answer of `look`. For each page it prints `Undone`, `Failure`, each line of `Focus` and each of `Errors`, and nothing else.
> - `tests/Salon.Engine.Tests/LookToolTests.cs`: copy `A_step_whose_target_cannot_be_acted_on_is_said_with_why` (about line 215), a theory over the pure `PageLooker.Said`.
> - `docs/salon/manual/workflows.md`: the passage on `look`, about lines 222 to 241.
>
> **What follows from that code**
> - A new property on `LookedPage` would never be printed, because `StepTools.cs` may not be changed. `Failure` already carries a sentence beside pictures ("The page had not finished loading when its picture was taken."), and it does not change the exit code where there are pictures. The sentences on slowness can go there, joined with that one where both apply. Do not put them in `Undone`: that makes the call count as failed and ends the steps.
> - One way to stop a step: open the tab with a token source linked to the call's token, have it cancel after `StepWait` for the length of each step, and take the limit off when the step ends. The time of one step must not count against the next, nor against the load.
> - `TryAsync` does not catch `OperationCanceledException` today, and the catch in `LookAsync` takes it only where the whole call's deadline was cancelled. A step stopped at its limit must therefore be caught in `TryAsync`, and only where the call's own token is not cancelled. A call that was stopped or timed out must still end as it does now.
> - After a step was stopped, the tab's token is spent, so `tab.FocusAsync()` at the end of `ShootAsync` would throw a cancellation that nothing there catches. The path must still return its pictures and its `Undone` line, and the other paths must go on.
> - A `wait` step may ask for up to 10,000 ms (`ToolCommands.LongestWait`), so its own delay can measure just over 10 seconds. That is not a slow page: do not report the time a `wait` was asked to take as slowness.
>
> **Settled**
> - Over 10 seconds is slow. `StepWait` is 30 seconds, beside `LoadWait`.
> - The sentences: "The load took N seconds.", "Step 3 (click) took N seconds." and "Step 3 (click): the page did not answer within 30 seconds." The last is made through `Said` and is the step's `Undone`; later steps are not done.
> - `LoadWait` and how a load is waited for do not change; the load is only timed.
> - The limit is for steps. The picture of a call that gives no steps is not a step and gets no new limit here. If you find that it or the final focus can still hang, say so in your last message.
>
> **Tests.** First tier only, in `LookToolTests.cs`, on the pure internal functions that build the words: a time over 10 seconds names the load, or the step with its number and action; a time under it gives nothing; a step stopped at its limit gives the sentence of the limit. The stop itself needs the headless browser and gets no test: say in your last message that it is untested. `tests/Salon.Engine.Tests/PageLookerTests.cs` (process tier, needs Edge or Chrome) holds the behaviour that must not change: a step that cannot be done keeps the pictures taken, other paths go on, and `Failure` is null for a quick page. Run that class if your tools allow it; otherwise say that it was not run.
>
> **Manual.** In the passage on `look` in `workflows.md`, say what the answer says of a slow load or step and of a step that did not answer, with both limits (10 and 30 seconds), and that the later steps are then not done and the pictures already taken are kept.
>
> **Done when** the build has no warnings, the first tier passes, the three sentences come from tested pure functions and reach the answer of `look` with no change to `StepTools.cs`, and the manual says the same as the code.
>
> The step's line, as the user approved it: **Page looker: step timing and limit.** In `src/Salon.Engine/PageLooker.cs` `ShootAsync`, the load (`tab.LoadAsync`) and each step of `TryAsync` are timed. Where the load or a step took more than 10 seconds, the result of `look` says which one: "The load took N seconds." or "Step 3 (click) took N seconds.", beside the pictures; a quicker one says nothing new. A step that does not finish within a new limit `StepWait` (30 seconds, beside `LoadWait`) is stopped by cancelling it after that time, and `TryAsync` answers "Step 3 (click): the page did not answer within 30 seconds." through `Said`, so that `look` gives an answer that says so and does not hang; the later steps are not done, as with any step that is refused. The tab is still closed and the pictures already taken kept. The step also updates `docs/salon/manual/workflows.md`, the passage on `look` and what its answer says (about lines 222–240), with the sentences and the two limits. The words are built by pure internal functions next to `PageLooker.Said`, so that the first tier tests them as `tests/Salon.Engine.Tests/LookToolTests.cs` line 224 tests `Said`: a time over 10 seconds names the load or the step, a time under it gives none, and a step stopped at its limit gives the sentence of the limit. The stop itself needs the headless browser and is not tested. A fault caught: a reviewer is shown a page that froze while a step opened the chat panel as a pleasant picture, or waits for ever on it.
>
> This is step SAL-PL-77b of the plan in docs/salon/plans/SAL-PL-77-long-conversation-scene-and-advisory-landing-check.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-6 (high) | passed: `look` now says when a load or a step was slow, and stops a step that hasn't answered within 30 seconds, so a frozen step no longer leaves the call waiting. The stop itself is untested.  **What changed** - **Slow pages:** a load or step over 10 seconds adds "The load took N seconds." or "Step 3 (click) took N seconds." beside the pictures. The time a `wait` step asks for isn't counted. - **Frozen steps:** after 30 seconds (`StepWait`) the answer says "Step 3 (click): the page did not answer within 30 seconds." Later steps aren't done, the pictures already taken are kept and the other paths go on. That path's answer also leaves out what holds focus at the end, because its tab can't be asked anything more. - **Where:** the code is in `src/Salon.Engine/PageLooker.cs`, with no change to `StepTools.cs`. The three sentences come from new pure functions with tests in `LookToolTests.cs`, and the manual's passage on `look` matches. - **Plan:** I ticked `SAL-PL-77b`.  **Checks** - The build passes. - `LookToolTests` and `PageLookerTests` pass, including the process tier, which uses a real browser. I didn't run the rest of the first tier; the workflow's `check` step does that.  **Not verified** - **The stop:** no test covers it and I didn't try it against a frozen page. - **Other paths after a freeze:** I also haven't checked that a later path still loads in the same browser after an earlier page has frozen.  **Can still hang** The picture of a call with no steps, and the focus check at the end, have no limit of their own. If the page is frozen at either point, `look` waits until the tool call's limit and returns no pictures for any path. I left both alone because the task limits only steps. This comes from reading the code, and it would be worth a follow-up task. | 80295 | da5ab243 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-6 (high) | passed: - unverified: The stop at 30 seconds was never seen to work   No test covers it, as the task settled, and neither the author nor I ran it against a page that freezes. By reading: the tab is opened with the linked source `limit`; `Cdp.SendAsync` gives up its wait when that token is cancelled; `TryAsync` catches the cancellation only where the call's own token is not cancelled; the final focus is skipped once the token is spent; the tab is closed without that token, within 5 seconds. Also not seen: that a later path loads in the same browser after an earlier path's page froze, which workflows.md states ("the other paths are looked at as usual"). SAL-PL-77a's scene may give a chance to see both. - follow-up: Final focus or a picture without steps can still hang   In `ShootAsync` (src/Salon.Engine/PageLooker.cs), `tab.FocusAsync()` at the end and the `PictureAsync` of a call without steps have only the tool call's limit. A page that freezes just after its last picture step therefore ends the whole call as timed out, and `LookAsync` then returns no pages, so the pictures already taken on every path are not told. The task put this outside the step and the manual says it. Putting the same limit on both would close it. - follow-up: A freeze can hide in a wait step   A `wait` is only a delay on salon's side and does not ask the page anything, so a freeze that begins after a click has been answered is measured only by the step after the wait. With the plan's steps for the long conversation (click, wait 3000, picture), a freeze of up to about 13 seconds from the click can pass with nothing said, as the picture then takes under 10. This follows from the settled design and is no fault of this change. SAL-PL-77a and SAL-PL-77c could take a picture or `focus` step straight after the click, so that the time is seen. | 129022 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `3553F84D2A70BF19`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 10,322 tests passed

## Tool calls

- implement attempt 1: `read_file` 6, `search_files` 4, `build` 1, `test` 1, `plan_step` 1, 1 refused
- review attempt 1: `read_file` 6, `search_files` 4, `test` 1

## Friction

- refused: implement attempt 1: `search_files` refused once: "Give up to 16 terms, before and after from 0 to 20, a positive limit and up to 200 characters for include."
- review finding: review attempt 1: passed with findings: "- unverified: The stop at 30 seconds was never seen to work   No test covers it, as the task settled, and neither the author nor I ran it against a page that freezes. By reading: the tab is opened with the linked source `limit`; `Cdp.SendAsync` gives up its wait when that token is cancelled; `TryAsync` catches the cancellation only where the call's own token is not cancelled; the final focus is skipped once the token is spent; the tab is closed without that token, within 5 seconds. Also not seen: that a later path loads in the same browser after an earlier path's page froze, which workflows.md states ("the other paths are looked at as usual"). SAL-PL-77a's scene may give a chance to see both. - follow-up: Final focus or a picture without steps can still hang   In `ShootAsync` (src/Salon.Engine/PageLooker.cs), `tab.FocusAsync()` at the end and the `PictureAsync` of a call without steps have only the tool call's limit. A page that freezes just after its last picture step therefore ends the whole call as timed out, and `LookAsync` then returns no pages, so the pictures already taken on every path are not told. The task put this outside the step and the manual says it. Putting the same limit on both would close it. - follow-up: A freeze can hide in a wait step   A `wait` is only a delay on salon's side and does not ask the page anything, so a freeze that begins after a click has been answered is measured only by the step after the wait. With the plan's steps for the long conversation (click, wait 3000, picture), a freeze of up to about 13 seconds from the click can pass with nothing said, as the picture then takes under 10. This follows from the settled design and is no fault of this change. SAL-PL-77a and SAL-PL-77c could take a picture or `focus` step straight after the click, so that the time is seen."

## Files reported changed

- `docs/salon/manual/workflows.md`
- `src/Salon.Engine/PageLooker.cs`
- `tests/Salon.Engine.Tests/LookToolTests.cs`
