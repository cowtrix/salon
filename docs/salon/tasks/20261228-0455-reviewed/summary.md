---
task: 20261228-0455-reviewed
address: SAL-TK-1066
workflow: reviewed
steps: SAL-PL-96m
stopped: reviewed
started: 2026-12-27T17:55:30Z
ended: 2026-12-27T18:13:29Z
branch: sal/tk-1066
base: 60bc89b74ba8eb3842b4eb30314e80fd6a059dc1
tokens: 246542
by-model: claude-opus-5-6=66361, claude-sonnet-5-6=113820
budget: 0
---

# Task 20261228-0455-reviewed

## Task

> Start in `tests/Salon.Engine.Tests/Scripts/LostLinkTests.cs`:
> - The two failing tests, named in the step's line. Each lays a white fixed box at left 450, top 330, 300 by 140, z-index 10, opens the marking and accepts the rectangle with Enter where the keys first put it.
> - `A_full_area_in_three_byte_characters_is_marked_sent_and_listed_without_breaking_the_connection`, which lays the same box. It was not reported as failing, but judge whether it rests on the plane too.
> - The constant `Ready`, which waits for `.plane.ready .mark`. A page with no plane never meets it, so a test that opens another page needs another sign that the page is ready. Hiding or covering the plane after `Ready` does not have this problem.
>
> First settle why the Desk is found, because that says whether the page is at fault. In `src/Salon.UI/wwwroot/feedback.js`:
> - `mark` begins with a rectangle of 320 by 160 in the middle of the window. In a window of 1200 by 800 that is 440 to 760 by 320 to 480, so it reaches 10 px past the test's box on every side.
> - `inside` takes an element whose visible part has its middle in the rectangle, unless `covered` finds something opaque over that middle.
>
> So print the middle of the Desk's mark (`g#mark:demo/@desk`), worked out as `inside` does:
> - In the 10 px rim outside the box: the page is right to take the Desk, and only the tests are at fault.
> - Under the box: `covered` should have left the Desk out, and the page may be at fault. Find out why before you hide the plane, since hiding it would hide the fault.
> Say in the account which it was, with the numbers. The person who reported the failure saw that the area holds the Desk, and found no fault in the page. They did not report this measurement.
>
> A pattern to copy, if only the tests are at fault: `FeedbackScriptTests.cs` in the same folder has a test that lays `<div id="board" style="position: fixed; inset: 0; background: #fff">` over the whole page, with its elements placed inside. A box that covers the whole rectangle leaves nothing of the plane to be marked, wherever the plane draws. Hiding the plane after `Ready` is as good. If you hide it, check that it stays hidden once the connection is back, because the first test marks or lists again after that. Do not just move the box or the numbers to a place that is free today.
>
> Settled: the new layout of the plane stays as it is. The expected texts stay exact ("First here", "Second here", "Third here"): do not loosen them to let another element through.
>
> In `FeedbackScriptTests.cs` the page is the test's own markup, and the one plane I found in it by search is an empty `<div class="plane"></div>`. Confirm that none of its tests rests on a place on the plane; I expect nothing to mend there.
>
> To run both classes: `dotnet test tests/Salon.Engine.Tests --filter "FullyQualifiedName~LostLinkTests|FullyQualifiedName~FeedbackScriptTests"`. They use a headless browser, and several tests wait more than a minute for a lost connection to be noticed. The task's own `test` check leaves this tier out, so a green check says nothing of these tests. The author and the reviewer each give the counts of passed, failed and skipped from their own run. If either cannot run them, say so plainly and do not report them as passed.
>
> The step's line, as the user approved it: **Feedback tests off the plane's layout.** Three cases of `LostLinkTests` fail since the new layout, because they mark an area at a fixed place on `/plane` where the Desk now stands: `An_area_marked_or_an_element_removed_as_the_connection_drops_stays_so_in_the_draft_and_in_what_is_sent` (both rows) and `A_marking_open_as_the_connection_is_lost_takes_no_key_until_it_is_back_and_then_goes_on`. Mend them so that they no longer depend on where the plane draws anything, for example by opening a page that has no plane under the box, or by hiding the plane for the test. What each test guards stays. Look in `LostLinkTests` and `FeedbackScriptTests` for other tests that rest on a place on the plane, and mend those too. Change no code under `src` unless the page itself is at fault, and then say so in the account. The author and the reviewer each run all of `LostLinkTests` and `FeedbackScriptTests`, which carry the process tier that no check of a task runs, and say what passed.
>
> This is step SAL-PL-96m of the plan in docs/salon/plans/SAL-PL-96-plane-sections-archive-and-agent-icons.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-6 (high) | passed: `SAL-PL-96m` is done and ticked. Only the tests were at fault, so nothing under `src` changed.  **Why the Desk was taken.** I measured this in a 1200×800 window with a temporary test, using the functions from `feedback.js`, and then removed that test.  \| What \| x \| y \| \|---\|---\|---\| \| Desk's mark (`g#mark:demo/@desk`) \| 464.9 to 531.2 \| 436.8 to 519.1 \| \| Desk's middle, as `inside` works it out \| 498 \| 478 \| \| Marking rectangle \| 440 to 760 \| 320 to 480 \| \| Test's old white box \| 450 to 750 \| 330 to 470 \|  The middle was **in the rim**: 8 px below the box and 2 px inside the rectangle. `covered` was right to say nothing hid it, and the page was right to take it. The Desk was the only thing on the plane that reached the rectangle.  **What changed** (only `tests/Salon.Engine.Tests/Scripts/LostLinkTests.cs`): - A new `Board` helper lays a white box over the whole window. Its padding keeps the contents exactly where they were, within the rectangle. - Both failing tests use it, and the expected texts are unchanged. - `A_full_area_in_three_byte_characters_…` uses it too, because it also rested on the plane. By my count, the Desk plus 39 rows of 漢 came to 7,980 of the 8,000 characters allowed. A slightly longer Desk label would have dropped a row and failed it. - The `Ready` constant stays, since every test still opens the same pages. The plane isn't hidden, so there was nothing to check after a reconnect.  **Other tests.** I found no other test in `LostLinkTests` that rests on a place on the plane. In `FeedbackScriptTests` the page is the test's own markup and its `.plane` is empty, so nothing there needed mending.  **My run:** both classes together, including the `process` tier, gave **75 passed, 0 failed, 0 skipped** in 4 min 30 s. The task's own `test` check leaves these tests out, so a green check says nothing about them. | 113820 | 15b97d92 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-6 (high) | passed: pass | 132722 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `FF0C2B128DD70566`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 12,349 tests passed

## Tool calls

- implement attempt 1: `read_file` 3, `search_files` 5, `build` 1, `test` 3, `report` 1, `plan_step` 1
- review attempt 1: `read_file` 7, `test` 1, `search_files` 7, `build` 1, `look` 1

## Friction

None the log has.

## Files reported changed

- `tests/Salon.Engine.Tests/Scripts/LostLinkTests.cs`
