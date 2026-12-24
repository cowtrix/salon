---
task: 20261224-2257-reviewed
address: SAL-TK-827
workflow: reviewed
steps: SAL-PL-77m
stopped: reviewed
started: 2026-12-24T11:57:37Z
ended: 2026-12-24T12:06:52Z
branch: sal/tk-827
base: a5d4f3f7b25e6625b3e2b9583b29b53284d5913c
tokens: 137228
by-model: claude-opus-5-6=40885, claude-sonnet-5-6=55458
budget: 0
---

# Task 20261224-2257-reviewed

## Task

> A small change to what `look` says, and three short text changes.
>
> ## Why
>
> `look` names a load or a step that takes more than 10 seconds, so that an agent sees a page that freezes. Two things it asks of the page are not timed: the picture of a call without steps, and the look at focus after the last step. In a trial, a click and then a picture were followed by a freeze of about 25 seconds. It fell in the look at focus, and `look` said nothing.
>
> ## The code: `src/Salon.Engine/PageLooker.cs`
>
> - `ShootAsync`: the two places are the `LimitedAsync` call around `PictureAsync($"{stem}.png")`, where `request.Steps.Count == 0`, and the `LimitedAsync` call around `tab.FocusAsync()` near the end.
> - `TryAsync`, a local function there, shows the pattern: a `Stopwatch` around `LimitedAsync`, nothing about slowness where `limit.IsCancellationRequested`, else a line added to `remarks`.
> - `SlowLoad` and `SlowStep` hold the present words and use `SlowAfter`. Put the new pure internal functions beside them.
> - Words: "The picture took N seconds." and "The look at focus at the end took N seconds." Each is said only above 10 seconds, as `SlowLoad` does.
> - Where either was stopped at its limit, add nothing: `UnansweredPicture` and `UnansweredFocus` already say it. `LimitedAsync` spends the tab's token when the limit passes, even if the answer came just then. A focus answer that came at that moment must not also be called slow.
> - `remarks` is joined when the `LookedPage` is made, after the look at focus, so a remark added there is still shown.
>
> A picture that is a step, and the picture `look` adds after a last step of another kind, already go through `TryAsync`. Leave them.
>
> ## The test: `tests/Salon.Engine.Tests/LookToolTests.cs`
>
> Copy `A_load_of_over_ten_seconds_is_said_to_have_been_slow`: a theory with one row above the limit and one at 10 seconds giving null. It needs no fixture and is in the first tier. The timing itself needs the headless browser and is not tested. Say so in your report.
>
> ## The texts
>
> 1. `docs/salon/manual/workflows.md`, the passage "A load or a step that takes more than 10 seconds is said beside the path's pictures" (near line 238): say that the picture of a call without steps and the look at focus at the end are named as well, with their words.
> 2. `AGENTS.md`, "Looking at the page": "A load alone does not show the fault, as the conversation is not open yet." becomes "A load alone does not show whether a long conversation is slow, as the conversation is not open yet." Change nothing else in that file.
> 3. `docs/salon/manual/providers.md`, line 67: "They are in the process tier." is reworded without "process tier". Say that they are among the slow tests, which start a process. See the item "Run the slow tests before installing" in `docs/salon/manual/installing.md` for the wording used there. "They" are the tests the paragraph describes. Keep that clear.
>
> ## Settled
>
> - `SlowAfter` (10 seconds) and `StepWait` (30 seconds) stay as they are, and so do the existing sentences.
> - The trial with the old page code is not repeated, and `src/Salon.UI/wwwroot/chat.js` is not touched.
> - The `look` tool offered to you may be an installed build that lacks this branch's changes. A quiet answer from it proves nothing about this code.
>
> ## Done when
>
> - Both times are named above 10 seconds, and neither is named when stopped at its limit.
> - The new test passes, and the build has no warnings.
> - `workflows.md` gives the same words as the code.
> - A search for "process tier", ignoring case and also across a line break, finds nothing in `docs/salon/manual/providers.md`.
>
> The step's line, as the user approved it: **Name a slow final focus or picture.** In `src/Salon.Engine/PageLooker.cs` `ShootAsync`, the picture of a call that gives no steps and the look at focus at the end are stopped at 30 seconds, but neither is timed. In the trial of `SAL-PL-77k` a click and then a picture were followed by a freeze of about 25 seconds that fell in the look at focus, and `look` said nothing. Time both, and where one is answered after more than `SlowAfter` (10 seconds), add to the path's remarks "The picture took N seconds." or "The look at focus at the end took N seconds." Nothing is added where it was stopped at its limit, as the answer already says so. The words are built by pure internal functions beside `PageLooker.SlowLoad`, tested in the first tier as `tests/Salon.Engine.Tests/LookToolTests.cs` tests that one. In `docs/salon/manual/workflows.md`, the passage on the 10 seconds (line 238) says that these two are named as well. In `AGENTS.md`, "Looking at the page", the sentence "A load alone does not show the fault, as the conversation is not open yet." becomes "A load alone does not show whether a long conversation is slow, as the conversation is not open yet." In `docs/salon/manual/providers.md` (line 67), "They are in the process tier." is said without the words "process tier", as `docs/salon/manual/installing.md` now does: they are among the slow tests, which start a process.
>
> This is step SAL-PL-77m of the plan in docs/salon/plans/SAL-PL-77-long-conversation-scene-and-advisory-landing-check.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-6 (high) | passed: `look` now names a slow final look at focus and a slow picture in a call without steps, and the three text changes are made. The build passed with no warnings. The selected first-tier tests passed, including the new ones, and so did the 13 `PageLookerTests` with a real browser.  **Code (`src/Salon.Engine/PageLooker.cs`)** - Above 10 seconds, the path's remarks now say "The picture took N seconds." or "The look at focus at the end took N seconds." - Neither is said where the 30-second limit passed, even if the answer arrived at that moment. - A look at focus that fails with an error after more than 10 seconds is also named as slow, as a failed step already is. - The words come from two new functions, `SlowPicture` and `SlowFocus`. Each is tested in `LookToolTests.cs` above the limit and at exactly 10 seconds.  **Texts** - `docs/salon/manual/workflows.md` gives both new sentences, worded as in the code. - `AGENTS.md` has the new sentence about a load alone, and nothing else there changed. - `docs/salon/manual/providers.md` now says "The shared tests are among the slow tests, which start a process." I named "the shared tests" instead of "They" because the sentence before is about each adapter's own tests. Some of those, such as the stream-reading ones, start no process.  All the files changed are on the step's list, and I ticked `SAL-PL-77m` in the plan.  **Not verified:** I did not see either new message come from a slow page. No test freezes a page for more than 10 seconds, so only the wording and the threshold are tested. I did not use the `look` tool, since it may be an installed build without this change. | 55458 | ffcd1c24 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-6 (high) | passed: - unverified: Neither new sentence seen from a page that freezes   That the picture of a call without steps and the look at focus at the end are timed, and that neither is called slow once the 30-second limit has passed, was checked by reading `ShootAsync` in `src/Salon.Engine/PageLooker.cs`. No test freezes a page for 10 to 30 seconds, as the task settled. `LookToolTests` holds only the words and the threshold. The 13 `PageLookerTests` with a real browser pass, but none of them reaches the new remarks. | 81770 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `3553F84D2A70BF19`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 10,377 tests passed

## Tool calls

- implement attempt 1: `search_files` 13, `read_file` 5, `build` 1, `test` 2, `plan_step` 1
- review attempt 1: `read_file` 4, `search_files` 10, `test` 2

## Friction

- review finding: review attempt 1: passed with findings: "- unverified: Neither new sentence seen from a page that freezes   That the picture of a call without steps and the look at focus at the end are timed, and that neither is called slow once the 30-second limit has passed, was checked by reading `ShootAsync` in `src/Salon.Engine/PageLooker.cs`. No test freezes a page for 10 to 30 seconds, as the task settled. `LookToolTests` holds only the words and the threshold. The 13 `PageLookerTests` with a real browser pass, but none of them reaches the new remarks."

## Files reported changed

- `AGENTS.md`
- `docs/salon/manual/providers.md`
- `docs/salon/manual/workflows.md`
- `src/Salon.Engine/PageLooker.cs`
- `tests/Salon.Engine.Tests/LookToolTests.cs`
