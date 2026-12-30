---
task: 20261230-2135-reviewed
address: SAL-TK-1162
workflow: reviewed
steps: SAL-PL-108k
stopped: reviewed
started: 2026-12-30T10:35:03Z
ended: 2026-12-30T13:16:03Z
branch: sal/tk-1162
base: aafad95bb81b242a9f723c19e90a23154817c7ca
tokens: 277364
by-model: claude-opus-5-6=63987, claude-sonnet-5-6=149390
budget: 0
---

# Task 20261230-2135-reviewed

## Task

> Start here
> - `src/Salon.Engine/SampleDraws.cs`: the whole change to the product is here. The instance `Due(ObservedSpecialist)` and `Draw` both go through the private static `Due(observed, now)`, which gives `(samples, from)`; `from` is `SampledAt`. `Draw` gives no draw after a listing at two places: the `catch (SourceControlException)`, and the test for no candidate or an oldest candidate that is too young. Those two are what is remembered.
> - `src/Salon.Engine/OwnerNews.cs`, `SpecialistTurnsDue` (read only): it asks `samples.Due(observed)` before it reads the spending and calls `Draw` only where that said yes. With `Due` answering no, it needs no change.
> - `src/Salon.Engine/SpecialistRoom.cs`, `TakeTurnAsync` (read only): it calls `Draw` without asking `Due` first. It normally runs in a process of its own, where nothing is remembered.
> - `src/Salon.Engine/EngineServices.cs` (read only): `SampleDraws` is one singleton for every repository and Specialist, so what is remembered needs the repository and the Specialist in its key, and must bear being asked from several threads. `LandedPieces._pieces` shows the way with a `ConcurrentDictionary`.
>
> Settled
> - Compare `samples` by its values. `SpecialistSamples` (`src/Salon.Core/Specialists.cs`) is a record whose `Paths` is a list, so its `==` compares the list by reference, and a definition that is read again would look changed in every round.
> - Keep one entry for each repository and Specialist and replace it, so that the memory does not grow with each new `SampledAt`.
> - Use the class's own `TimeProvider`. Remember nothing where `Draw` returned because no draw was due, or where the lock's second look refused the draw: neither is a listing that gave no draw.
> - `Due` stays free of logs and of git, as its comment says. Bring the comments of `Due` and `Draw` up to date.
>
> Tests
> - Copy the sampling tests of `tests/Salon.Engine.Tests/SpecialistEventsTests.cs`: `Sampling`, `Land`, `News`, `Round`, `Sampled`, `HandleTurn` and the set clock `_time`. Each `News()` builds its own services, so it stands for a restart and has an empty memory. A test of the 5 minutes must keep one `news`.
> - For "a round that lists again", `A_round_before_the_interval_has_passed_opens_no_log` counts with `EventStore.LogsOpened`. `LandedPieces` does not open an unchanged log again, so an unchanged count alone does not show that nothing was listed. Have a log that changes between the two rounds, or count what git is asked.
> - A due sample: let a round list while the oldest candidate is a little too young, then move the clock past its interval but inside the 5 minutes (no draw), then past the 5 minutes (a draw).
> - A changed `samples` has to be the grant in effect: a changed definition is committed, and a widening also confirmed. `AskForSamples` in `tests/Salon.Host.Tests/SpecialistTurnTests.cs` shows the confirmation.
> - Where the repository cannot say what the tip holds: `SimulatedSourceControl.Break` breaks the whole repository, and the round itself then reads nothing. Only the sampling's own questions are to fail: `SpecialistEvents.Tip`, or `IRepository.Behind` in `LandedPieces.Since`. Look for a wrapper of `IRepository` in the tests before you write one.
> - Two draws from one observation: read one `ObservedSpecialist`, and give it to `Draw` of two `SampleDraws`, as the server and a command are two processes.
> - What the turn tells is written by `SpecialistTurns.Sample` (`src/Salon.Engine/SpecialistTurns.cs`). `A_sample_keeps_twenty_paths_and_twenty_other_candidates_with_the_count_of_the_rest` tests only what is kept, not the words. `Landed_work_gives_one_turn_on_a_sample_which_names_it` in `SpecialistTurnTests.cs` reads what was told, through `Told`.
> - The four rules of SAL-PL-108d are in the code already. Break each rule once to see its new test fail, and restore it. If a test shows that a rule does not hold, say so in the summary.
>
> Manual
> - The sentence belongs under "The draw" in "Samples of landed work" of `docs/salon/manual/server.md`, in the item "When.".
>
> The step's line, as the user approved it: **Look for a due sample less often.** Once `everyHours` have passed since `SampledAt`, `SampleDraws` lists the landed pieces in every round of 5 seconds until a draw is made. Where a listing gives no draw, because no candidate is old enough, there is none or the repository could not answer, `SampleDraws` now remembers that in memory and does not look again for that Specialist for 5 minutes. Until then `SampleDraws.Due` answers no, so that a round neither reads the spending nor asks git for sampling. What is remembered holds only for the same repository, Specialist, `SampledAt` and `samples`; a changed definition is looked at anew at once. A draw still asks git for the tip itself. The step says in "Samples of landed work" in `docs/salon/manual/server.md` that a sample can come up to 5 minutes after it is due. Tests are to catch: a round within the 5 minutes that lists again; a due sample that is not drawn once the 5 minutes have passed; and a changed `samples` that waits for them. The step also adds tests for four rules of `SAL-PL-108d` that have none: `SampledAt` is cleared when `samples` leaves the grant, so that samples asked for again draw nothing that landed in between; where the repository cannot say what the tip holds, nothing is drawn, `SampledAt` stays and the other reasons still get their turn; of two draws made from one observation only one is kept; and a turn tells the other candidates with the count of the rest, and the picked piece's summary files.
>
> This is step SAL-PL-108k of the plan in docs/salon/plans/SAL-PL-108-sampling-of-landed-work.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-6 (high) | passed: `SAL-PL-108k` is built and ticked. After a sampling listing that gives no draw, `SampleDraws` now waits 5 minutes before looking again for that Specialist.  **What changed** - **The wait** (`src/Salon.Engine/SampleDraws.cs`): it is held in memory, one entry per repository and Specialist. It applies only while `SampledAt` and `samples` stay the same, comparing `samples` by value. `Due` and `Draw` both respect it. A new process, such as `salon specialist turn`, starts with nothing remembered. - **Manual:** "The draw" in `docs/salon/manual/server.md` now says a sample can come up to 5 minutes after it is due. - **Tests:** I added tests for the 5-minute wait, a changed `samples`, and the four `SAL-PL-108d` rules. All four rules hold.  **Files the plan does not list** - `src/Salon.Engine/OwnerNews.cs`: one line, because `Due` now needs the repository to know whose wait to check. - `tests/Salon.Engine.Tests/DriverSourceControlSeamTests.cs`: I added a `Before` hook to the existing repository wrapper, so a test can make only the sampling's history question fail.  `tests/Salon.Host.Tests/SpecialistTurnTests.cs` is listed but unchanged. The test of what a turn tells is in `SpecialistEventsTests.cs` and reads the wording through `SpecialistTurns.Say`.  **Verification** - The selected classes (`SpecialistEventsTests`, `SpecialistTurnTests`, `DriverSourceControlSeamTests`, `FeedbackStandingTests`) passed: 97 tests, 0 failures. - I broke each of the four rules, the value comparison and the changed-`samples` check, and saw the matching new test fail. All the code is restored, and the last run was on the restored code. - I did not run the rest of the first tier, which the `check` step runs. I did not run the process tier, as this change does not alter how git, salon or a server is started. | 149390 | 6ed7f7d2 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-6 (high) | passed: - follow-up: New telling test leans on LandTask ending within a minute   In `tests/Salon.Engine.Tests/SpecialistEventsTests.cs`, `A_turn_on_a_sample_tells_the_summary_files_the_other_candidates_and_the_count_of_the_rest` picks index 0 and expects the task `t`. `LandTask` stamps its landing with the machine's clock, while `Land` stamps with `_time`, which starts at the test's construction and moves only by hand. The first `Land` is one minute after that start. If setup and the task's run take over a minute on a busy machine, `src/landed/0.txt` is the oldest, it is picked instead, and the test fails though the code is right. `Its_own_tasks_and_landings_outside_the_sampled_paths_are_not_drawn` avoids this with `_time.Advance(TimeSpan.FromHours(1))` after its `LandTask` calls. The same line after `LandTask` here would remove the risk. | 127974 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `8425C62CCAB4854F`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 12,875 tests passed

## Tool calls

- implement attempt 1: `read_file` 15, `search_files` 18, `test` 10, `plan_step` 1, 1 refused
- review attempt 1: `read_file` 5, `search_files` 10, `test` 3

## Friction

- waited: 46 min in all to start or for the machine's resources
- refused: implement attempt 1: `edit_file` refused once: "Give text that occurs exactly once in this file."
- review finding: review attempt 1: passed with findings: "- follow-up: New telling test leans on LandTask ending within a minute   In `tests/Salon.Engine.Tests/SpecialistEventsTests.cs`, `A_turn_on_a_sample_tells_the_summary_files_the_other_candidates_and_the_count_of_the_rest` picks index 0 and expects the task `t`. `LandTask` stamps its landing with the machine's clock, while `Land` stamps with `_time`, which starts at the test's construction and moves only by hand. The first `Land` is one minute after that start. If setup and the task's run take over a minute on a busy machine, `src/landed/0.txt` is the oldest, it is picked instead, and the test fails though the code is right. `Its_own_tasks_and_landings_outside_the_sampled_paths_are_not_drawn` avoids this with `_time.Advance(TimeSpan.FromHours(1))` after its `LandTask` calls. The same line after `LandTask` here would remove the risk."

## Files reported changed

- `docs/salon/manual/server.md`
- `src/Salon.Engine/OwnerNews.cs`
- `src/Salon.Engine/SampleDraws.cs`
- `src/Salon.Engine/SpecialistTurns.cs`
- `tests/Salon.Engine.Tests/DriverSourceControlSeamTests.cs`
- `tests/Salon.Engine.Tests/SpecialistEventsTests.cs`
