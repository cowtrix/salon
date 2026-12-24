---
task: 20261224-2154-reviewed
address: SAL-TK-821
workflow: reviewed
steps: SAL-PL-77k
stopped: reviewed
started: 2026-12-24T10:54:23Z
ended: 2026-12-24T11:37:00Z
branch: sal/tk-821
base: c4417cc897d51c58da963963e857b0233f1879d5
tokens: 268196
by-model: claude-opus-5-6=63380, claude-sonnet-5-6=141436
budget: 0
---

# Task 20261224-2154-reviewed

## Task

> **What is wanted**
>
> Two things: `look` no longer hangs in the two places where it still can, and one trial says whether the scene `long-conversation` shows the freeze it was made for.
>
> **1. The two limits**
>
> Start in `src/Salon.Engine/PageLooker.cs`:
>
> - `ShootAsync` (from line 157). The tab takes one token, `limit`, for all it is asked. `TryAsync` (228) is the pattern to copy: `limit.CancelAfter(StepWait)` before, `limit.CancelAfter(Timeout.InfiniteTimeSpan)` after, and `limit.IsCancellationRequested` with `token` not cancelled means that the page did not answer.
> - The picture of a call without steps: line 181, `await PictureAsync($"{stem}.png")`. It has no limit but the tool call's.
> - The focus at the end: lines 200-210, `tab.FocusAsync()`. The same.
> - `LookAsync` (115-136), to see why this matters: when the whole call's time is used up, it answers with no pages, and the pictures already taken are lost.
> - `Unanswered` (343) and the texts beside it, for the words.
>
> The answers wanted:
>
> - Focus stopped: "Focus at the end could not be told: the page did not answer within 30 seconds." The path's pictures, title and remarks stay.
> - Picture without steps stopped: "No picture was taken: the page did not answer within 30 seconds." Nothing more is asked of that tab, because its token is spent; the focus at the end is already skipped then.
> - In both cases the call's other paths are looked at as usual. A call that is itself stopped or out of time (`token`) still ends as it does now.
>
> If one small helper can hold the limit for a step, the picture and the focus, that is better than three copies.
>
> Tests: the words come from pure internal functions, tested in `tests/Salon.Engine.Tests/LookToolTests.cs` beside `A_step_stopped_at_its_limit_is_said_to_have_had_no_answer` (line 242), which is the test to copy. The stop itself needs the headless browser and gets no test.
>
> Manual: `docs/salon/manual/workflows.md` lines 240-244 now say that these two have only the limit of the tool call. Change that passage to say that the limit holds for them too, and what the answer then says.
>
> **2. The trial**
>
> SAL-TK-804 brought in a freeze: opening a long conversation in the chat panel stopped the page for 25 seconds or more. SAL-TK-811 mended it in `size`, inside `stickMessages` of `src/Salon.UI/wwwroot/chat.js` (lines 120-135). The scene has been opened only with that mend in place, so nobody knows whether it would have shown the freeze.
>
> a. For the trial only, make `size` do as it did before: go over the cells in one loop, and for each one read its `offsetHeight` and then write its `top` at once, every time, also where the value does not change. The old text is not quoted here; by the account of SAL-TK-811 (`docs/salon/tasks/20261224-1747-reviewed/summary.md`, "Task") it comes to this, in place of the lines from `const room` to the end of the second loop:
>
> ```js
> for (const cell of cells) {
>     cell.style.top = `${Math.min(gap, list.clientHeight - cell.offsetHeight)}px`;
> }
> ```
>
> b. Call `build`, then `look` with the view `long-conversation`, the path `/plane?at=demo%2F%40desk`, width 1280, and two steps: `{"do": "click", "name": "Message", "role": "button"}` and `{"do": "picture"}`. There is no `wait` between them on purpose: a `wait` asks the page nothing, so a freeze could pass within it unsaid.
>
> c. Restore `chat.js` exactly, call `build`, and make the same `look` again.
>
> Facts that help to read the result:
>
> - `look` names a time only over 10 seconds, and stops a step at 30.
> - The freeze needs a scrollbar that takes up width. SAL-TK-811 took `--hide-scrollbars` out of `src/Salon.Engine/HeadlessBrowser.cs` for that reason, and this branch has that.
> - One run each way is enough. If the old loop does not freeze the scene, that is a result too: report it, and do not change the scene, the script or the browser to make it freeze.
>
> **What is settled**
>
> - `chat.js` has no change in the step's commit. Check that before you end.
> - `src/Salon.Mock/Scenes.cs`, `AGENTS.md` and `docs/salon/manual/page.md` are not changed.
> - The limits stay 30 seconds and 10 seconds.
>
> **How to tell it is done**
>
> - The build has no warnings and the first tier passes, with the new tests of the words.
> - `look` still works in its ordinary uses: one call without steps gives a picture, and one with steps gives its pictures and the focus at the end.
> - The report gives, for the old loop and for the restored script, what `look` said word for word: any step named slow, any step stopped at 30 seconds, or that it named none, which means 10 seconds or less.
> - The report says plainly whether the scene shows the freeze. If a step was stopped at 30 seconds, it also says whether `look` then gave its answer and ended as it should: that stop has never been seen to work against a frozen page.
> - The report says what was not seen. The new limits on the focus and on the picture without steps may well not be reached in the trial; do not say that they were seen to work unless they were.
>
> A reviewer may change no file, so the run with the old loop is taken from the author's account.
>
> The step's line, as the user approved it: **Look's last limits, and a trial freeze.** In `src/Salon.Engine/PageLooker.cs` `ShootAsync`, two things asked of the page have only the limit of the whole tool call: the picture of a call that gives no steps, and `tab.FocusAsync()` after the last step. On a frozen page either one uses up the call, and `LookAsync` then answers with no pages, so the pictures already taken are lost. Both get the limit `StepWait` (30 seconds) through the same `limit` token as a step. Where the focus at the end is stopped, the path's answer keeps its pictures and says "Focus at the end could not be told: the page did not answer within 30 seconds." Where the picture of a call without steps is stopped, the path's answer says "No picture was taken: the page did not answer within 30 seconds." In both cases the call's other paths are looked at as usual. The words are built by pure internal functions beside `PageLooker.Unanswered`, tested in the first tier as `tests/Salon.Engine.Tests/LookToolTests.cs` line 242 tests that one. The stop itself needs the headless browser and is not tested. In `docs/salon/manual/workflows.md`, the passage on the 30 seconds (lines 240–244) is changed to say that the limit holds for these two as well, and what the answer then says. The trial: the author once puts back, for the trial only, the old loop of `size` in `stickMessages` of `src/Salon.UI/wwwroot/chat.js`, which read each cell's `offsetHeight` and then wrote its `top`, builds, and serves the scene `long-conversation` with `look` at width 1280 on `/plane?at=demo%2F%40desk` with a click on "Message" and then a picture. The author then restores `chat.js`, builds, and looks again. The report says what `look` said each time: whether the scene shows the freeze of SAL-TK-804, and whether a step was named slow or stopped at 30 seconds. Where the old loop does not freeze the scene, the report says so and the scene is not changed here. `chat.js` is unchanged in the step's commit.
>
> This is step SAL-PL-77k of the plan in docs/salon/plans/SAL-PL-77-long-conversation-scene-and-advisory-landing-check.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-6 (high) | passed: `SAL-PL-77k` is built: `look` now has its last two limits, and the trial shows that **the scene `long-conversation` does show the freeze**.  **The limits** (`src/Salon.Engine/PageLooker.cs`) - The picture of a call without steps and the focus at the end now stop at 30 seconds, through one small helper that steps use too. - A stopped one says the sentence you asked for. - I added two tests of the wording, updated the passage in `docs/salon/manual/workflows.md` and ticked the plan step. - The build is clean, and `LookToolTests` and `PageLookerTests` pass, including the real-browser ones. Those cover a call without steps and a call with steps and final focus, on this branch's code.  **The trial**  The `look` tool I was given runs the installed salon, not this branch. So I also ran this branch's `PageLooker` on the scene from a temporary test, which I have deleted. "Task's steps" are click "Message" then picture. "`AGENTS.md` steps" add a 3-second wait between them.  \| `look` used \| Steps \| Old loop \| Restored `chat.js` \| \|---\|---\|---\|---\| \| Installed \| task's \| no step named or stopped (34.9 s in all) \| no step named or stopped (8.6 s in all) \| \| Installed \| `AGENTS.md` \| no step named or stopped (33.5 s in all) \| not run \| \| This branch \| task's \| no step named or stopped (35.5 s) \| none (8.1 s) \| \| This branch \| `AGENTS.md` \| **"Step 3 (picture) took 25 seconds."** (35.6 s) \| none (10.9 s) \|  - **The freeze:** I temporarily had the old loop log its own duration. A single run of `size` over 900 cells took 25 to 27 seconds. - **Why the task's steps miss it:** the picture is taken before the freeze starts, and the final focus then waits it out. That focus is limited now but not timed, so nothing is said. Leaving out the `wait` had the opposite effect to the one intended. - **Why the installed `look` misses it:** it appears not to have the slow-step naming (`SAL-PL-77b`), which is only on the plan's branch. So here, "named none" does not mean 10 seconds or less.  I ran the old loop more often than the one time asked, to find where the missing 25 seconds went. `chat.js` is back to its original text, with no logging left in it.  **Not seen** - No step, focus or picture was stopped at 30 seconds, because the freeze is shorter than that. The new limits have never been seen to stop anything, and neither has `look` answering after a stop on a frozen page. - I did not run the whole first tier; salon's checks do that.  **Worth doing next** - Time the final focus and the picture without steps, so that a slow one is named. - Install a build with `SAL-PL-77b`, so that authors and reviewers are told about a freeze like this. I posted this to the plan's owner.  I changed only the three files the plan lists, plus the plan's tick. I added no package or project reference. | 141436 | e1183aab |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-6 (high) | passed: - unverified: No 30-second stop was seen on a frozen page   The old loop held the page for 25 to 27 seconds by the author's account, under StepWait, so neither the new limits on the final focus and the picture without steps, nor the older one on a step, has been reached in a run. By reading: the tab's token cancels the waiting answer only (Cdp.SendAsync), the socket stays usable, the tab is closed with a token of its own, and LookAsync goes on to the next path. The author says the same. - unverified: The old-loop run rests on the author's account   I could not put the old loop back. The account is that this branch's PageLooker, with a 3-second wait between click and picture, said "Step 3 (picture) took 25 seconds.", and that with the task's two steps nothing was named though the call took about 35 seconds. The author ran this branch's PageLooker from a temporary test, since deleted, because the `look` tool offered is the installed salon's; that the installed one lacks the naming of slow steps is also the author's reading. With the restored chat.js I looked at the scene: click, wait of 3 seconds and picture took 11.7 seconds in all, nothing named, and the conversation was drawn. - follow-up: A slow final focus or stepless picture is not named   In src/Salon.Engine/PageLooker.cs only TryAsync times what it asks. The final focus and the picture of a call without steps are now stopped at 30 seconds, but one that takes 10 to 30 seconds is not said. The trial met this: with click then picture, the final focus waited out the 25-second freeze and `look` said nothing. Timing both, as SlowStep does for a step, would close it. The task did not ask for it. | 126760 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `3553F84D2A70BF19`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 10,346 tests passed

## Tool calls

- implement attempt 1: `read_file` 14, `search_files` 9, `list_files` 1, `build` 8, `test` 4, `look` 6, `delete` 1, `plan_step` 1, `post` 1
- review attempt 1: `read_file` 7, `build` 1, `search_files` 8, `test` 2, `look` 2, 2 refused

## Friction

- waited: 25 min in all to start or for the machine's resources
- refused: review attempt 1: `search_files` refused once: "Give up to 16 terms, before and after from 0 to 20, a positive limit and up to 200 characters for include."
- refused: review attempt 1: `read_log` refused once: "The task's description does not cite SAL-TK-821, so its log is not given."
- review finding: review attempt 1: passed with findings: "- unverified: No 30-second stop was seen on a frozen page   The old loop held the page for 25 to 27 seconds by the author's account, under StepWait, so neither the new limits on the final focus and the picture without steps, nor the older one on a step, has been reached in a run. By reading: the tab's token cancels the waiting answer only (Cdp.SendAsync), the socket stays usable, the tab is closed with a token of its own, and LookAsync goes on to the next path. The author says the same. - unverified: The old-loop run rests on the author's account   I could not put the old loop back. The account is that this branch's PageLooker, with a 3-second wait between click and picture, said "Step 3 (picture) took 25 seconds.", and that with the task's two steps nothing was named though the call took about 35 seconds. The author ran this branch's PageLooker from a temporary test, since deleted, because the `look` tool offered is the installed salon's; that the installed one lacks the naming of slow steps is also the author's reading. With the restored chat.js I looked at the scene: click, wait of 3 seconds and picture took 11.7 seconds in all, nothing named, and the conversation was drawn. - follow-up: A slow final focus or stepless picture is not named   In src/Salon.Engine/PageLooker.cs only TryAsync times what it asks. The final focus and the picture of a call without steps are now stopped at 30 seconds, but one that takes 10 to 30 seconds is not said. The trial met this: with click then picture, the final focus waited out the 25-second freeze and `look` said nothing. Timing both, as SlowStep does for a step, would close it. The task did not ask for it."

## Files reported changed

- `docs/salon/manual/workflows.md`
- `src/Salon.Engine/PageLooker.cs`
- `src/Salon.UI/wwwroot/chat.js`
- `tests/Salon.Engine.Tests/LookToolTests.cs`
- `tests/Salon.Engine.Tests/TrialScratchTests.cs`
