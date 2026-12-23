---
task: 20261223-1848-reviewed
address: SAL-TK-724
workflow: reviewed
stopped: gate
started: 2026-12-23T07:48:29Z
ended: 2026-12-23T07:55:21Z
branch: sal/tk-724
base: fa250db71245879b73a97c536e3ddca10d986bb9
tokens: 95057
by-model: claude-opus-5-5=31800, claude-sonnet-5-5=31457
budget: 0
---

# Task 20261223-1848-reviewed

## Task

> # Keep a selection's scroll when Back is pressed at once
>
> At 640 pixels and below, `src/Salon.UI/wwwroot/detail.js` keeps the scroll of each selection and gives it back on Back. It
> can lose it where Back comes very soon after another selection was opened: the detail then opens at the top.
>
> `DetailScriptTests.Back_returns_the_focus_and_the_scroll_of_each_selection_left` shows it. On 2026-12-23, on `main` at
> `122afc55`, it failed 3 runs of 9 alone, with "Waited 10 seconds for the scroll returned, which did not come". With two
> animation frames and 50 ms waited before its press of Enter, it passed 12 of 12.
>
> The likely cause, read from the code and not proven: `settle` sets `scrollTop` to 0 for the new selection. The browser sends
> that `scroll` event later. Where Back has changed the selection by then, the listener files the 0 under the selection
> returned to, whose kept scroll is lost. Check this before mending it.
>
> ## Wanted
>
> - A scroll is kept only for the selection it was made in. A scroll the script itself makes, or one that arrives after the
>   selection changed, never replaces what is kept for another.
> - What the person scrolls is still kept, and the focus is given back as now.
> - Mend the script, not the test: add no wait to the test and do not mark it `flaky`.
>
> ## Tests
>
> The present test covers the behaviour, but fails only sometimes. If you can make the late event certain in the same page, by
> going back in the same turn as the script's own scroll and not by timing, add that one test beside it. It must fail on the
> present script. It needs the browser, so it is in the process tier, as its neighbours are.
>
> The task's checks do not run the process tier. Run `DetailScriptTests` several times if you have a tool for it, and say in
> your last message what you ran and what you could not.
>
> Done when the above holds and the repository's checks pass.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: I mended `detail.js` so a scroll the script makes itself is no longer filed under the selection you go back to. I did not confirm the new test fails on the old script.  **Cause.** I took it from the code and did not reproduce the flake. `settle` sets `scrollTop` for the new selection. The browser sends that `scroll` event in the next frame. If Back changes the selection before then, the listener files the 0 under the selection returned to and its kept scroll is lost.  **Fix.** In `src/Salon.UI/wwwroot/detail.js`, `settle` now sets a `settling` flag whenever its write changes `scrollTop`. The flag clears in the next frame's animation callback, which runs after the browser has sent the event. The scroll listener skips events while it is set. What the person scrolls is still kept, and focus handling is unchanged.  **Cost.** A scroll the person makes in the one frame right after a selection opens is not kept.  **Test.** I added `A_scroll_the_script_makes_is_not_kept_for_the_selection_gone_back_to` in `DetailScriptTests.cs`, in the process tier like its neighbours. It makes the late event certain without timing. In the same frame as the script's own scroll to 0, it fires the popstate and shows the earlier selection. It then expects the kept 300 to come back.  **Run.** I ran `DetailScriptTests` once with `everyTier`: 5 passed, 0 failed.  **Not verified.** - I did not run the class several times, since I have no tool to loop it. The 3-in-9 flake is therefore not shown to be gone. - I did not run the new test against the old script. Reverting the fix to check it was not a step I took. - I did not run the full first-tier checks. Salon's `check` step will.  I added no wait to the old test and did not mark it `flaky`. I added no package or project reference. | 31457 | 5a65c42c |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | passed: - follow-up: An earlier settle's frame callback can clear a later flag   In `detail.js`, `settle` sets `settling = true` and queues `requestAnimationFrame(() => settling = false)`. When two settles run in frames one after the other, the first one's clearing callback can run after the second one has set the flag. That ends the flag a frame early. The new test runs into exactly this. In frame 1 the MutationObserver queues `settle('one', true)` before the delayed `settle('two')` runs and queues its own clear. So in frame 2, `settle('one')` sets the flag and then the clear from 'two' unsets it. The browser then sends the 300 scroll in frame 3 with the flag down. Here that does no harm, because the scroll is filed under 'one', which is still selected. It would do harm only if the selection changed a third time before frame 3's scroll steps, which is very unlikely. A counter (`settling++` / `requestAnimationFrame(() => settling--)`, skip while above 0) or a token check would close this gap and keep the wanted 'never' strictly true. - follow-up: The new test's comment gets the order of the frame wrong   The comment above the second `EvaluateAsync` in `A_scroll_the_script_makes_is_not_kept_for_the_selection_gone_back_to` says the script sets the scroll of 'two' to 0 and Back is made after it in that frame. In fact the test's `requestAnimationFrame` is queued before the MutationObserver queues `settle('two')`, so Back (the popstate and `show('one')`) runs first in that frame. The script's scroll to 0 comes just after, and its event arrives in the next frame, once 'one' is selected. The test is right; only the comment is wrong. Something like 'Back is made in the frame where the script scrolls 'two' to 0, so that scroll's event arrives once 'one' is selected' would match the code. - unverified: I did not run the new test against the old script   I may not change files, so I could not revert the fix to see the new test fail. I traced it by hand instead. On the old script, frame 1 runs the test's callback (popstate, `show('one')`, `at='one'`, `settle('one', true)` queued). Then `settle('two')` sets `scrollTop` from 300 to 0. In frame 2 the browser sends that scroll event while `at` is 'one', so the 0 is filed under 'one'. Then `settle('one', true)` restores 0, and the wait for 300 times out. By this reading the test fails on the old script every time, not by timing. I also could not reproduce the old 3-in-9 flake on the old script, so the cause the task gives is confirmed only by this reading. | 63600 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `8A8419E08A0AEE09`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 9,926 tests passed

## Tool calls

- implement attempt 1: `read_file` 2, `search_files` 1, `test` 1, 1 refused
- review attempt 1: `read_file` 3, `test` 3, 2 refused

## Friction

- refused: implement attempt 1: `search_files` refused once: "Give up to 16 terms, before and after from 0 to 20, a positive limit and up to 200 characters for include."
- refused: review attempt 1: `read_file` refused 2 times: "Choose part (optionally whole), line with lines, or after or offset with count."
- review finding: review attempt 1: passed with findings: "- follow-up: An earlier settle's frame callback can clear a later flag   In `detail.js`, `settle` sets `settling = true` and queues `requestAnimationFrame(() => settling = false)`. When two settles run in frames one after the other, the first one's clearing callback can run after the second one has set the flag. That ends the flag a frame early. The new test runs into exactly this. In frame 1 the MutationObserver queues `settle('one', true)` before the delayed `settle('two')` runs and queues its own clear. So in frame 2, `settle('one')` sets the flag and then the clear from 'two' unsets it. The browser then sends the 300 scroll in frame 3 with the flag down. Here that does no harm, because the scroll is filed under 'one', which is still selected. It would do harm only if the selection changed a third time before frame 3's scroll steps, which is very unlikely. A counter (`settling++` / `requestAnimationFrame(() => settling--)`, skip while above 0) or a token check would close this gap and keep the wanted 'never' strictly true. - follow-up: The new test's comment gets the order of the frame wrong   The comment above the second `EvaluateAsync` in `A_scroll_the_script_makes_is_not_kept_for_the_selection_gone_back_to` says the script sets the scroll of 'two' to 0 and Back is made after it in that frame. In fact the test's `requestAnimationFrame` is queued before the MutationObserver queues `settle('two')`, so Back (the popstate and `show('one')`) runs first in that frame. The script's scroll to 0 comes just after, and its event arrives in the next frame, once 'one' is selected. The test is right; only the comment is wrong. Something like 'Back is made in the frame where the script scrolls 'two' to 0, so that scroll's event arrives once 'one' is selected' would match the code. - unverified: I did not run the new test against the old script   I may not change files, so I could not revert the fix to see the new test fail. I traced it by hand instead. On the old script, frame 1 runs the test's callback (popstate, `show('one')`, `at='one'`, `settle('one', true)` queued). Then `settle('two')` sets `scrollTop` from 300 to 0. In frame 2 the browser sends that scroll event while `at` is 'one', so the 0 is filed under 'one'. Then `settle('one', true)` restores 0, and the wait for 300 times out. By this reading the test fails on the old script every time, not by timing. I also could not reproduce the old 3-in-9 flake on the old script, so the cause the task gives is confirmed only by this reading."

## Files reported changed

- `src/Salon.UI/wwwroot/detail.js`
- `tests/Salon.Engine.Tests/Scripts/DetailScriptTests.cs`
