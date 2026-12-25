---
task: 20261225-1138-reviewed
address: SAL-TK-861
workflow: reviewed
stopped: gate
started: 2026-12-25T00:38:53Z
ended: 2026-12-25T01:38:14Z
branch: sal/tk-861
base: 6195d0bce1891fb102f82afe069642b112dbc5a7
tokens: 581124
by-model: claude-opus-5-6=168087, claude-sonnet-5-6=244950
budget: 0
---

# Task 20261225-1138-reviewed

## Task

> Stop one heavy test run from making every other agent's small test runs wait
>
> Read `docs/salon/concepts/SAL-CN-6-claim.md` first. A command claims memory and processors before it starts: the largest of the last five runs of that kind in the repository, and a quarter more (`src/Salon.Engine/CommandRuns.cs`, `ClaimEstimate`). An agent's `test` call with a selection is one kind, "test selected", whatever it selects.
>
> Seen on 25 December 2026. The last five runs of "test selected" were:
>
> | Peak memory, MB | Processor time, s | Time taken, s |
> |---|---|---|
> | 2,456 | 2,242 | 118 |
> | 617 | 56 | 9 |
> | 657 | 56 | 10 |
> | 2,367 | 2,393 | 120 |
> | 632 | 52 | 8 |
>
> Two of them were one task's tests, run under load on purpose. So every agent's selected run claimed 21 processors, the whole budget, and 3,070 MB. Such runs then went one at a time, and small ones that take 10 seconds waited behind each other. Over that morning agents' `test` calls waited 299 minutes in all over 95 calls, with a median of 101 seconds and a longest of 914. Not all of that was from this cause: on 24 December, with no such runs, 64 calls waited 54 minutes in all.
>
> Wanted: a selected run claims about what a run like it takes, and one heavy run weighs on the runs like it and not on all.
>
> Ways to weigh, and take the smallest that serves:
> - Weigh runs of the same selection where there are any, and else what is usual among all selected runs instead of the largest.
> - Keep runs that lift the tier filter (`everyTier`) as a kind of their own, as they start processes and browsers.
> - Both.
>
> What must stay true:
> - A command that is in truth heavy is still held back. Under-claiming memory is the worse mistake, as it can exhaust the machine: say how the choice guards against it, and treat memory more carefully than processors if they need to differ.
> - Whole checks, builds and looks are claimed as now, unless you show that they need the same.
> - A `command-runs.json` written by the version now installed is still read, and an older version that reads a file written by yours does not fail.
> - The file does not grow without limit where agents select something new each time.
> - The time told to a waiting agent, and the queue's order, which use the same runs, stay sensible.
>
> Tests are of the first tier where they can be. They catch: a small selected run that claims a heavy one's processors after the runs in the table, a heavy selection that claims a small run's memory when it runs again, and a file of the version now installed that is not read.
>
> In your last message give the claims that the runs in the table lead to, before and after, for a small selection run before, for a new one and for the heavy one. Say also what `docs/salon/concepts/SAL-CN-6-claim.md` should now say, word for word, as this step cannot write there.
>
> Keep it small. Add no package and no setting.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-6 (high) | passed: The work is finished, built and reported; this is my final account. A selected `test` run now claims from its own earlier runs, so one heavy run no longer holds every other selected run to 21 processors.  **How it works** - **Selection run before:** it claims the largest of its own last five runs, and a quarter more. The names can be in any order, and an `everyTier` run is kept apart. - **New selection:** it claims the memory of the largest of the last five selected runs, but the processors of the middle one, each with a quarter more. Its expected time, used for queue order and the time told, is the middle one too. - **File:** the shape of `command-runs.json` is unchanged. Each selection is one more kind key, and only the 100 selections run last are kept per repository. The installed version should read and keep these. - **Kept queue place:** a call now reuses it only if it runs the same command or claims no more than the place asked for. Otherwise a small run's place could have carried a heavy run. - **Unchanged:** whole checks, a check's selected reruns, builds and looks are claimed as before.  I did not make `everyTier` a separate pooled kind. Weighing by selection was enough.  **Claims from the runs in your table**  \| Selected run \| Before \| After \| \|---\|---\|---\| \| Small one, run before (the 617 MB, 9 s run) \| 3,070 MB, 21 processors \| 772 MB, 8 processors \| \| Small one, run before (the 657 MB and 632 MB runs) \| 3,070 MB, 21 \| 822 MB, 7 and 790 MB, 9 \| \| New one \| 3,070 MB, 21 \| 3,070 MB, 9 (expected 10 s) \| \| Heavy one, run before (the 2,456 MB run) \| 3,070 MB, 21 \| 3,070 MB, 21 \|  Right after install no selection has runs of its own, so each counts as new until it has run once.  **How memory is guarded** - A new selection claims no less memory than it does today. - A heavy selection keeps its own figure after other runs push it out of the last five. - A failed first run (for example a build that failed) counts for its selection only if it used as much memory as any recent selected run. - The queue still checks the machine's free memory before admitting anything.  **Where it can still under-claim** - If a known selection grows, or the same names are run under load, it claims its old memory once. Today a recent heavy run would have covered it. This is the main trade-off to weigh at approval. - A new heavy selection gets the usual processors and time the first time. - If three of the last five selected runs are heavy, "usual" is heavy too.  **Tests:** the build passes and the first-tier tests I selected pass. They cover your three cases, the failed-run rule, the 100-selection limit and the kept place. I did not run the process tier or the installed version against the new file, and I can't tell how much of the 299 minutes of waiting this removes.  **`docs/salon/concepts/SAL-CN-6-claim.md`** (I can't write there)  Add after "A kind never measured claims a third of the budget, as does every command off Windows.":  > An agent's `test` call with a selection is estimated from that selection's own runs: the same names in any order, and a run with `everyTier` apart from one without. A selection with no run of its own claims the memory of the largest of the last five selected runs, and a quarter more, but the processors of the middle one, and a quarter more. It is expected to take as long as the middle one. Of two middle runs the larger is taken. A run that failed may have stopped early, so it is a selection's first measure only where it took as much memory as any of the last five selected runs. The runs of the 100 selections run last are kept for each repository.  Replace "An agent's call that waits five minutes is answered with its place and, where it can be told, about when its turn comes; its place is kept for its next call of the same kind, and held two minutes once its turn comes." with:  > An agent's call that waits five minutes is answered with its place and, where it can be told, about when its turn comes; its place is kept for its next call of the same kind that runs the same command or claims no more than the place does, and held two minutes once its turn comes. A call of that kind that asks for more leaves the place and joins the line anew. | 158408 | dffc4b0b |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-6 (high) | failed: - to fix: New kept-place test fails on a busy machine   `SelectedClaimTests.A_kept_place_is_waited_on_only_by_a_call_it_claimed_enough_for(first: "Small", second: "Heavy", asked: 2)` failed in one of my two runs of the whole first tier, and passed in one run of all of Salon.Engine.Tests and three small selections. It failed at tests/Salon.Engine.Tests/SelectedClaimTests.cs:139 with `Sequence contains no elements`: there was no `ResourceGranted`. AGENTS.md says a test fails only where the code is wrong, on a busy machine too, and this one would send tasks back from their `test` check at random.      Likely cause, from reading and not proved: the Heavy call abandons Small's place, which cancels Small's `Free.WaitAsync(cancel)` in `ToolQueueTests.FakeQueue`. The cancelled waiter leaves the semaphore on a pool thread, not at once. The test calls `_queue.Free.Release()` straight after, so the one permit can go to the abandoned waiter. `Abandon` then disposes that claim, but `FakeClaim.Dispose` releases `Released`, not `Free`, so the permit is lost. Heavy then waits its 300 ms and is answered that it still waits. `The_end_of_the_attempt_takes_a_kept_place_out_of_the_line` in ToolQueueTests notes the same race and allows for it.      A second, smaller race: the 300 ms `callWait` also applies to the second call, so in either row a pool stalled that long gives the same failure.      Mend the test, not the engine code: make sure the abandoned waiter has left (or its permit is given back) before Heavy needs the permit, and do not let the second call depend on being granted within 300 ms. A longer `callWait` alone does not cure the first race. - to fix: Waiting answer promises a place a heavier call loses   `StillWaiting` (src/Salon.Engine/StepTools.cs:1164) still tells the agent: "Its place is kept. Call test again to go on waiting in it". With this change that is not so for every call: `WaitingPlaces.Take` abandons the place where the next `test` call has another selection that claims more. An agent that changes its selection while it waits then goes to the back of the line, and nothing told it that would happen. Say in a few words that the place is for the same call, or one that claims no more. The concept text proposed for SAL-CN-6 already says this; the answer the agent reads does not. - follow-up: `declared` of ClaimEstimate.Of is now used only by a test   `MeasuredClaims.For` now returns a declared claim itself and calls `ClaimEstimate.Of(queue.Budget, own)`. No code in `src` passes `declared` to `ClaimEstimate.Of` any more. Only `ClaimEstimateTests.A_declared_claim_is_used_in_place_of_the_estimate_even_an_empty_one` does, so that test guards a path nothing takes. Either drop the parameter with that test (`ToolQueueTests` covers declared claims through the tool), or have `For` pass `declared` on as before. Small enough to do while mending the two points above. - unverified: Installed version not run against the new file   By reading, the shape of command-runs.json is unchanged and a selection is one more key of a repository, so the installed version's reader should accept it and write it back. I did not run an installed build against a file written by this one, nor the process tier. A file in the old shape is read by this version: `SelectedClaimTests` does so and passes. | 196598 |  |
| implement | 2 | claude-sonnet-5-6 (high) | passed: Both review fixes are in and the selected tests pass, so I'm writing the final account.  A selected `test` run now claims from its own earlier runs, so one heavy run no longer holds every other selected run to 21 processors. The build passes and the tests I selected pass.  **How it works** - **Selection run before:** it claims the largest of its own last five runs, and a quarter more. The names can be in any order, and an `everyTier` run is kept apart. - **New selection:** it claims the memory of the largest of the last five selected runs, but the processors of the middle one, each with a quarter more. Its expected time, used for queue order and the time told, is the middle one too. - **File:** `command-runs.json` keeps its shape. Each selection is one more kind key, and only the 100 selections run last are kept per repository. - **Kept queue place:** a call reuses it only if it runs the same command or claims no more than the place asked for. The "still waits" answer now says so. - **Unchanged:** whole checks, a check's selected reruns, builds and looks are claimed as before.  I did not make `everyTier` a separate pooled kind, because weighing by selection was enough.  **Fixes since the review** - **Flaky test:** the kept-place test now moves time by hand, so no 300 ms wait is involved. It frees the machine only after the abandoned claim has left the line. It passed in each of my runs, but I did not run the whole first tier. - **Unused parameter:** I removed `declared` from `ClaimEstimate.Of`, along with the one test that used it.  **Claims from the runs in your table**  \| Selected run \| Before \| After \| \|---\|---\|---\| \| Small one, run before (the 617 MB run) \| 3,070 MB, 21 processors \| 772 MB, 8 processors \| \| Small one, run before (the 657 MB run) \| 3,070 MB, 21 \| 822 MB, 7 \| \| Small one, run before (the 632 MB run) \| 3,070 MB, 21 \| 790 MB, 9 \| \| New one \| 3,070 MB, 21 \| 3,070 MB, 9 (expected 10 s) \| \| Heavy one, run before (the 2,456 MB run) \| 3,070 MB, 21 \| 3,070 MB, 21 \|  Right after install no selection has runs of its own, so each counts as new until it has run once.  **How memory is guarded** - A new selection claims no less memory than it does today. - A heavy selection keeps its own figure after other runs push it out of the last five. - A failed first run, such as a broken build, counts for its selection only if it used as much memory as any recent selected run. - The queue still checks the machine's free memory before admitting anything.  **Where it can still under-claim** (the main trade-off to weigh at approval) - If a known selection grows, or the same names are run under load, it claims its old memory once. Today a recent heavy run would have covered it. - A new heavy selection gets the usual processors and time the first time. - If three of the last five selected runs are heavy, "usual" is heavy too.  **Not verified:** I did not run the process tier, or an installed version against a file written by this one. I can't tell how much of the 299 minutes of waiting this removes.  **`docs/salon/concepts/SAL-CN-6-claim.md`** (I can't write there)  Add after "A kind never measured claims a third of the budget, as does every command off Windows.":  > An agent's `test` call with a selection is estimated from that selection's own runs: the same names in any order, and a run with `everyTier` apart from one without. A selection with no run of its own claims the memory of the largest of the last five selected runs, and a quarter more, but the processors of the middle one, and a quarter more. It is expected to take as long as the middle one. Of two middle runs the larger is taken. A run that failed may have stopped early, so it is a selection's first measure only where it took as much memory as any of the last five selected runs. The runs of the 100 selections run last are kept for each repository.  Replace "An agent's call that waits five minutes is answered with its place and, where it can be told, about when its turn comes; its place is kept for its next call of the same kind, and held two minutes once its turn comes." with:  > An agent's call that waits five minutes is answered with its place and, where it can be told, about when its turn comes; its place is kept for its next call of the same kind that runs the same command or claims no more than the place does, and held two minutes once its turn comes. A call of that kind that asks for more leaves the place and joins the line anew. | 86542 | 938e96d5 |
| check | 2 | driver | passed: checks passed | 0 |  |
| review | 2 | claude-opus-5-6 (high) | passed: - unverified: Installed version not run against the new file   By reading, command-runs.json keeps its shape: a selection is one more kind key ("test selected: <names>") under the repository, and the version from before this change reads any kind key and writes it back. While both versions run, the older one adds nothing under these keys and trims none, so the limit of 100 is applied at the next selected run recorded by the new one. No installed build was run on a file written by this one, and the process tier was not run. The other direction, a file as the installed version writes it, is read in SelectedClaimTests, which passes. - follow-up: SAL-CN-6 still describes the old claim and kept place   docs/salon/concepts/SAL-CN-6-claim.md still says every kind claims the largest of its last five runs, and that a place is kept for the next call of the same kind. The implement step could not write there. Its last message gives an addition on selections and a replacement for the sentence on kept places. I compared both with MeasuredClaims, ClaimEstimate, CommandRuns and WaitingPlaces, and they say what the code does. They should be put in with or soon after the merge. | 139576 |  |

## Texts that judged

- review attempt 2: role `32AC211DC710CBE4`, templates `BA6D06D093C4535A`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 10,568 tests passed
- check attempt 2: `build` exited 0: passed
- check attempt 2: `test` exited 0: 10,567 tests passed

## Tool calls

- implement attempt 1: `read_file` 13, `search_files` 13, `build` 3, `test` 2
- review attempt 1: `read_file` 9, `search_files` 7, `test` 6
- implement attempt 2: `search_files` 8, `read_file` 11, `build` 1, `test` 3
- review attempt 2: `read_file` 8, `build` 2, `search_files` 6, `test` 2

## Loops

- review back to implement, iteration 1

## Friction

- waited: 32 min in all to start or for the machine's resources
- review finding: review attempt 2: passed with findings: "- unverified: Installed version not run against the new file   By reading, command-runs.json keeps its shape: a selection is one more kind key ("test selected: <names>") under the repository, and the version from before this change reads any kind key and writes it back. While both versions run, the older one adds nothing under these keys and trims none, so the limit of 100 is applied at the next selected run recorded by the new one. No installed build was run on a file written by this one, and the process tier was not run. The other direction, a file as the installed version writes it, is read in SelectedClaimTests, which passes. - follow-up: SAL-CN-6 still describes the old claim and kept place   docs/salon/concepts/SAL-CN-6-claim.md still says every kind claims the largest of its last five runs, and that a place is kept for the next call of the same kind. The implement step could not write there. Its last message gives an addition on selections and a replacement for the sentence on kept places. I compared both with MeasuredClaims, ClaimEstimate, CommandRuns and WaitingPlaces, and they say what the code does. They should be put in with or soon after the merge."

## Files reported changed

- `src/Salon.Core/ClaimEstimate.cs`
- `src/Salon.Core/QueueForecast.cs`
- `src/Salon.Engine/CommandRuns.cs`
- `src/Salon.Engine/MeasuredClaims.cs`
- `src/Salon.Engine/PlanBranches.cs`
- `src/Salon.Engine/StepTools.cs`
- `src/Salon.Engine/WaitingPlaces.cs`
- `tests/Salon.Core.Tests/ClaimEstimateTests.cs`
- `tests/Salon.Engine.Tests/CommandRunsTests.cs`
- `tests/Salon.Engine.Tests/SelectedClaimTests.cs`
- `tests/Salon.Engine.Tests/ToolQueueTests.cs`
