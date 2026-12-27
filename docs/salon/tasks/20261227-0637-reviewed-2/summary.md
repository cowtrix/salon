---
task: 20261227-0637-reviewed-2
address: SAL-TK-988
workflow: reviewed
stopped: reviewed
started: 2026-12-26T19:37:54Z
ended: 2026-12-26T19:53:09Z
branch: sal/tk-988
base: 1ab1a44f6a4241932b876290e07bf98150b00dc3
tokens: 81204
by-model: claude-opus-5-6=24466, claude-sonnet-5-6=32272
budget: 0
---

# Task 20261227-0637-reviewed-2

## Task

> Mend the branch of plan SAL-PL-91, sal/pl-91. The person was shown what the plan's branch contains at gate SAL-PL-91f. The person sent the work back with the note below. Your worktree is the plan's branch as the branch stands. Change what the note asks. Change nothing more.
>
> Name a plan's step by its full address, such as `SAL-PL-5f1a`.
>
> The person's note:
>
> The advisory check process failed twice on this landing, the second time run alone: PlaneStartTests.The_plane_is_loaded_and_started_with_the_whole_picture_in_view in tests/Salon.Engine.Tests/Scripts/PlaneStartTests.cs, line 29. It expects plane.js to export exactly moveTo,resize,start,stop, and since SAL-PL-91c plane.js also exports keptView, which feedback.js uses. The page is not at fault. Mend the test only: have it catch what the page's code depends on, that the functions the page calls are exported, and not fail for another export. Run PlaneStartTests and the other script tests that load plane.js or feedback.js. Change nothing else; the faults the review of SAL-TK-985 named are for SAL-PL-91w.
>
> From the plan's owner:
>
> Mend one test, and change nothing else. The page is not at fault.
>
> **What fails**
> `PlaneStartTests.The_plane_is_loaded_and_started_with_the_whole_picture_in_view` in `tests/Salon.Engine.Tests/Scripts/PlaneStartTests.cs`, line 29, expects `plane.js` to export exactly `moveTo,resize,start,stop`. `SAL-PL-91c` added a fifth export, `keptView`, on purpose: `src/Salon.UI/wwwroot/feedback.js` imports it to read the plane's view. The test failed twice at the landing, the second time run alone, so it is not a matter of load.
>
> **What is wanted**
> - The test fails where a function that the page's code depends on is not exported, and names the missing one. It does not fail because `plane.js` exports something more.
> - The functions depended on are `start`, `stop`, `resize` and `moveTo`, which `src/Salon.UI/Plane/Plane.razor` calls (search it for `InvokeVoidAsync` and `TellAsync`), and `keptView`, which `feedback.js` imports.
> - Do not mend it by only adding `keptView` to the exact list: the next export would break it again.
> - The test's other assertions stay as they are: the transform, the first `ViewSettled` and the kept view.
>
> **Settled**
> - Only `PlaneStartTests.cs` changes. `plane.js`, `feedback.js` and the components stay as they are.
> - The faults that the review of `SAL-TK-985` named (long edits on `/feedback`, and a connection lost as the modal opens) belong to the later step `SAL-PL-91w`. Mend none of them here.
>
> **How to tell it is done**
> These tests are in the `process` tier, which runs at no task's check, so run them yourself:
> - `PlaneStartTests`.
> - The other script tests in `tests/Salon.Engine.Tests/Scripts/` that load `plane.js` or `feedback.js`: `PlaneStopTests`, `PlaneViewTests`, `PlanePointerTests`, `PlaneSizeTests`, `PlanePassageTests`, `PlanePinchTests`, `PlaneMotionTests` and `FeedbackScriptTests`, and `LostLinkTests` and `MockPageTests`, which drive the served page.
>
> See the mended test fail once for a missing name, for example by asking for one that `plane.js` does not export, and take that out again. Say in your summary which classes you ran and how each went. If another of them fails, report it with its output and do not mend it here.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-6 (high) | passed: I mended the test, and all 11 classes you listed passed: 170 tests, 0 failed.  **What changed** Only `tests/Salon.Engine.Tests/Scripts/PlaneStartTests.cs` changed. The test no longer expects `plane.js` to export an exact list. It now checks that these are exported as functions, and names any that are missing: - `start`, `stop`, `resize` and `moveTo`, which `Plane.razor` calls - `keptView`, which `feedback.js` imports  Other exports no longer fail it. The other assertions are unchanged.  **Seeing it fail** I temporarily asked for `notExported` as well. The test failed with `Expected: ""`, `Actual: "notExported"`. I then took that name out.  **Classes run, all passing** I ran these together, with the process tier included: `PlaneStartTests`, `PlaneStopTests`, `PlaneViewTests`, `PlanePointerTests`, `PlaneSizeTests`, `PlanePassageTests`, `PlanePinchTests`, `PlaneMotionTests`, `FeedbackScriptTests`, `LostLinkTests` and `MockPageTests`.  **Not checked** - **A missing `start`:** I didn't run this case. The test page calls `plane.start` itself, so the test should fail with the page's own error naming it, not with the list of missing names. - **The rest of the process tier:** I didn't run it, including the advisory check as a whole.  The faults from the `SAL-TK-985` review are untouched and remain for `SAL-PL-91w`. | 32272 | 32be535a |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-6 (high) | passed: pass | 48932 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `AF815EFC57074346`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 11,651 tests passed

## Tool calls

- implement attempt 1: `read_file` 3, `search_files` 4, `list_files` 1, `test` 2
- review attempt 1: `read_file` 2, `search_files` 4, `test` 1

## Friction

None the log has.

## Files reported changed

- `tests/Salon.Engine.Tests/Scripts/PlaneStartTests.cs`
