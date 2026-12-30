---
task: 20261229-1345-reviewed
address: SAL-TK-1149
workflow: reviewed
steps: SAL-PL-108d
stopped: reviewed
started: 2026-12-29T02:45:24Z
ended: 2026-12-30T09:08:41Z
branch: sal/tk-1149
base: e6e4c9aa0faa3907881ba01b59a604d2c4f41d19
tokens: 1121285
by-model: claude-opus-5-6=330814, claude-sonnet-5-6=459657
budget: 0
---

# Task 20261229-1345-reviewed

## Task

> Salon picks one landed piece at random for a Specialist whose definition asks for samples, and gives one turn for it. The reading of pieces (`src/Salon.Engine/LandedPieces.cs`) and the tool `landed_changes` are on this branch already. This step adds the draw, its reason and its words. The plan's document, `docs/salon/plans/SAL-PL-108-sampling-of-landed-work.md`, gives the reasons under "Decided" and "The author's choices".
>
> ## Where to start
>
> - `src/Salon.Engine/SpecialistEvents.cs`, `HearFeedback` and `Hearing`: the pattern for the draw. It looks from what was observed, outside the lock, then judges again under `SpecialistActivations.Holding` by what is held then. `Activated` is where a new activation starts its inbox, and now keeps only the waits.
> - `src/Salon.Core/SpecialistInbox.cs`: `Add`, `Take`, `Handle`.
> - `src/Salon.Core/SpecialistListening.cs`: `Always` and `Rules` for the intrinsic rules, `WaitMerged` for assignment words that no definition can name, `Match` and `ListenerMatch`.
> - `src/Salon.Engine/OwnerNews.cs`, `SpecialistTurnsDue`, and `src/Salon.Engine/SpecialistRoom.cs`, `TakeTurnAsync`: the two callers of the draw.
> - `src/Salon.Engine/SpecialistTurns.cs`, `Say` and `Line`: the words of a turn.
> - `src/Salon.Core/SpecialistAgent.cs`, `Reading`: the pattern for standing text that only some grants get, from a template of its own.
> - `src/Salon.Engine/Factories.cs`, `OwnerNewsFactory` and `SpecialistRoomFactory`, and `src/Salon.Engine/EngineServices.cs`: the way in for `SampleDraws` and the random source.
>
> ## Settled, and easy to get wrong
>
> **Time**
> - Read the clock first, then the tip, then list the pieces. Count only pieces with `At` no later than that clock reading, and make that reading the new `SampledAt`. A merge is recorded after its branch moves, so in this order a piece that lands during the listing is neither lost nor drawn twice.
> - `everyHours` is an `int` with no upper bound, and a very large one overflows a `TimeSpan`. Compare elapsed hours instead of building a span from it.
> - To start `SampledAt` or to clear it is no draw. Do both also while the Specialist is paused or held, so that what lands during a hold is drawn from when the hold ends. Where no grant is in effect at all, change neither.
>
> **The draw**
> - Judge under the lock again: `SampledAt` is still the one looked from, the Specialist is not paused, its grant still has samples, and no sample waits. The server and `salon specialist turn` are two processes and can draw at once.
> - A sample waits where one of `Reasons` holds a `sample` match, taken in a batch or not. Do not judge it by the last draw having no batch number: a new activation drops the reasons and keeps the last draw, and no sample would ever be drawn again.
> - A sample already waiting when `samples` leaves the definition stays, as other reasons do.
> - Use the one registered `LandedPieces`. It keeps what it has read, and its first listing reads every log.
> - `LandedPieces.Since` throws `SourceControlException` where the repository cannot say what the tip holds. Then nothing is drawn, `SampledAt` stays, and the Specialist's other reasons still get their turn.
> - Empty `samples.paths` means every path. Otherwise match with `Globs`, as the listeners do.
>
> **Own tasks**
> - A `LandedPiece` has an address and no Specialist. `LandedPieces.OfTask` has already folded the task's state, which names it, so carrying the name on the piece costs no further read. `src/Salon.Engine/LandedPieces.cs` may be changed for that.
> - Only a task of no plan can be an own task here. A plan's landing stays a candidate, also where the Specialist started some of its tasks. Names are compared without case.
>
> **The reason**
> - Give the event of a sample no `Paths`. With the piece's paths on it, the Specialist's path listeners would hear the same landing a second time. Carry the sample's evidence in a member of its own on the event and the match, as `Changed` and `Pieces` are.
> - With the piece's address as the match's `Task`, `SpecialistPictures` words it `sample (<address>)` already.
> - Keep in the reason what the turn tells and no more: at most 20 of the other candidates, with the count of the rest. Changed paths are cut at 20 with a count, as `Line` does now.
> - `specialists.json` files written before this step must still load. `SpecialistActivations.Read` refuses null lists, so check there any list you add.
> - Tell each merge commit as its full id, which is what `landed_changes` takes. Put titles on one line.
>
> **The two callers**
> - In `SpecialistTurnsDue`, `SpecialistTurns.Waiting` is one of the conditions that skip a Specialist, and it sits before the cap and the repository's pause. The draw must come after every one of those checks and before `Waiting` is judged. The method runs every 5 seconds, so do not add the reading of the spending for a Specialist that has nothing waiting and no draw that could be due.
> - After a draw there, take the reasons anew, and count the write as `locked`, so that the next round finds nothing changed.
> - In `TakeTurnAsync`, draw after `HeldBack` answers null and before `host.RunTurnAsync`: its `wakes` and `Take` must both see the reason.
> - `Settle` drops a batch whose told line was already answered, and finds it by batch number. This is why `LastBatch` has to outlast an activation.
>
> **Words**
> - Keep the heading "Samples of landed work" in `docs/salon/manual/server.md` and the heading "Samples" in the new template exactly so: a later gate quotes both.
> - In that section of `server.md`, wrap the second line of the bullet "It answers", which is about 140 characters long.
> - A Specialist without samples gets the same standing text and rules as before. `src/Salon.Eval/PreparedProbe.cs` calls `SpecialistAgent.Standing` too.
> - `server.md` says "five intrinsic listeners" under "Listeners", and says what a new activation keeps under "What a Specialist hears".
>
> ## Tests
>
> - `tests/Salon.Engine.Tests/LandedPiecesTests.cs` has helpers to copy: `Start` lands a real task, and `Land` writes a plan's landing. `Land` uses the system clock, so give it the test's clock.
> - `tests/Salon.Engine.Tests/HandTime.cs` is a clock set by hand.
> - `TestEngine.Of` in `tests/Salon.Engine.Tests/TestEngine.cs` builds the registrations anew at each call, which stands for a restart. It takes a clock and no random source, and `TestEngine.SpecialistRoom` takes neither, so both need a way in.
> - `EventStore.LogsOpened(folder)` counts the logs opened. Use it to show that a round before the interval has passed opens none for sampling, and that a later listing does not open an unchanged log again. The second has no test yet.
> - Show that the pick follows the random source: with different set values, the oldest, a middle and the newest piece are each picked.
> - `tests/Salon.Host.Tests/SpecialistTurnTests.cs` has the pause tests to copy, `A_paused_specialist_is_given_no_turn_and_loses_nothing` and the one after it. Its `Tick` runs a second round that must add no turn.
>
> ## Done when
>
> Each failure that the step's line lists has a test that catches it, and the sections of `server.md` that it names describe what is built. In your report, say how long the first listing takes on real logs if you could measure it, and otherwise that it was not measured.
>
> The step's line, as the user approved it: **Draw a sample and give its turn.** `SpecialistInbox` keeps `SampledAt`, the time from which the next draw looks, and the last draw, a new record `DrawnSample` with the time of the draw, the address and title of the picked piece, and the number of the batch that took the sample. `SpecialistInbox.Take` writes that number into the last draw in the write that puts the sample's reason in a batch, so that the turns given on a sample can be found after `SpecialistInbox.Handle` has dropped the reason. A new activation keeps the last draw, clears `SampledAt`, and keeps `LastBatch` (`SpecialistEvents.Activated`), so that one conversation does not give a batch number twice. The draw is a new class, `src/Salon.Engine/SampleDraws.cs`, which takes the random source, so that the other users of `SpecialistEvents` do not change. Where the grant in effect has no `samples`, `SampledAt` is cleared; where it has samples and `SampledAt` is null, `SampledAt` becomes now, so that nothing landed earlier is drawn. The candidates are the pieces of `SAL-PL-108b` after `SampledAt` that match `samples.paths`, without the Specialist's own tasks. Once `everyHours` have passed since the oldest candidate landed, salon picks one of the candidates uniformly at random, and writes in one write under the activations' lock a reason that earns a turn, the new `SampledAt` and the last draw. No draw is made while a drawn sample still waits for its turn, nor where no turn may be given: `OwnerNews.SpecialistTurnsDue` and `SpecialistRoom.TakeTurnAsync` draw only after their checks of pause, cap, usage limit and a failed turn. Before `everyHours` have passed since `SampledAt`, a round opens no log for sampling. The random source is required and comes from the registrations. The match names the intrinsic rule `salon:sample`, which is among the rules only where the grant has samples, and hears the assignment word `sample`, which no definition or edit can name, as for `salon:waits`. `SpecialistTurns` tells the picked piece by address, title, merge commit, summary files and changed paths, then the other candidates by address, title and merge commit, at most 20 with a count of the rest, and says that the Specialist may examine another where it has grounds. A new template `src/Salon.Core/Texts/specialist-samples.md`, headed "Samples", tells a Specialist with samples in its standing text what a sample is, what `landed_changes` does, and that a sample is a spot-check and no review: nothing landed is reopened by it. `SpecialistPictures.Heard` names a waiting sample as `sample` with the picked piece's address. On the page, a waiting sample is one of the reasons on the Status tab of a Specialist's column under "Why it will take a turn" (`src/Salon.UI/World/SpecialistPanel.razor`), and `salon:sample` is one of the rules on the Listeners tab, counted with the others; neither tab's code changes. Both keep the rules of `docs/salon/styles/layout.md`, "The right-hand column": Status shows why the Specialist will take a turn "with five reasons in place", and Listeners holds its listeners. The step completes "Samples of landed work" in `docs/salon/manual/server.md` and updates "Listeners", "What a Specialist hears" and "A Specialist's turns" there. In "A Specialist's conversation", the step adds the standing text "Samples" to what a session is told. Tests copy `tests/Salon.Engine.Tests/SpecialistEventsTests.cs`, with a set clock and a set random source, and `tests/Salon.Host.Tests/SpecialistTurnTests.cs`, and are to catch: many landings in one interval giving more than one turn; only the oldest or newest piece ever being picked; a turn where nothing landed; a draw while paused or over the cap, and several turns after the hold ends; a server restart giving the same sample again or drawing before the interval; a sample drawn after a new activation being dropped as handled already; a turn that does not name the picked work; a draw that writes to a task's or a plan's log or moves a branch; and a Specialist without samples being given a sample rule or a turn.
>
> This is step SAL-PL-108d of the plan in docs/salon/plans/SAL-PL-108-sampling-of-landed-work.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-6 (high) | passed: `SAL-PL-108d` is built and ticked. A Specialist whose grant has `samples` now gets one randomly picked piece of landed work per interval, and one turn for it, only where a turn may be given. The turn names the picked work, the standing text and manual describe sampling, and each failure the step lists has a test.  The last test run, a selection of the Specialist, listener, landed-work, owner-news, text-rule and UI classes, passed with 0 failures. I did not run the whole suite; the `check` step does that.  **Not verified:** - **First listing time:** not measured on real logs. - **The page:** I did not look at the Status or Listeners tabs with a waiting sample or the sixth rule. No tab code changed. - **New activation:** archiving is the only thing that ends an activation, and it is permanent. The test for a sample after a new activation therefore sets `active` to false in the activations file and activates again.  **Changed files the plan does not list:** - `src/Salon.Engine/LandedPieces.cs`: each piece now carries its task's Specialist, so a Specialist's own tasks can be left out. - `src/Salon.Engine/SpecialistActivations.cs`: refuses null lists in the new sample record when loading `specialists.json`. - `tests/Salon.Engine.Tests/TestEngine.cs`: lets tests pass in a clock and a random source. - `tests/Salon.Engine.Tests/LandedPiecesTests.cs`: tests that a later listing does not reopen an unchanged log.  No package or project references were added. | 459657 | a8efe491 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-6 (high) | passed: - follow-up: Rounds ask git every 5 s until the oldest piece is due   `SampleDraws.Due` looks only at `SampledAt`. Once `everyHours` have passed since then, every round of `OwnerNews.SpecialistTurnsDue` reads the spending and calls `SampleDraws.Draw`, until a sample is drawn. `Draw` asks git for the checked-out branch and its tip, checks the stamp of every task and plan log and, where something has landed since, calls `IRepository.Behind([tip])`, which is a `git rev-list` of the whole history. It goes through `Git`, which keeps no answers.      Example with `everyHours` 24: if the first landing comes 10 hours after `SampledAt`, the rounds between hour 24 and hour 34 all do this, about 7,000 of them. A quiet repository does the smaller part of it for as long as nothing lands.      This stays within the step's line, which bounds only the time before `everyHours` since `SampledAt`, and no unchanged log is opened again. A small mend is to have `SampleDraws` remember in memory, for each Specialist and `SampledAt`, the time before which the oldest candidate found cannot be due. For a repository with no candidate, it could list again only after some minutes. The tip must still be asked of git itself when a draw is made, because a kept tip could lose a piece. - follow-up: Four settled rules of the draw have no test   The code follows each of these, read in `src/Salon.Engine/SampleDraws.cs` and `src/Salon.Engine/SpecialistTurns.cs`, and none is in the list of failures that the step's line says tests must catch. No test would notice if one broke:   1. `SampledAt` is cleared when `samples` leaves the grant, so that samples asked for again draw nothing that landed in between. The only assertion on it is for a Specialist that never had samples.   2. Where the repository cannot say what the tip holds, nothing is drawn, `SampledAt` stays, and the other reasons still get their turn.   3. The judgement under the lock: of two draws made from one observation, as by the server and `salon specialist turn`, only one is kept.   4. The told lines for the other candidates, with the count of the rest, and for the summary files. The tests check the kept evidence and the picked piece's line, but not that the turn tells the rest.   `SAL-PL-108f` works on the same record and could add them. - unverified: Time of the first listing on real logs   The task asks how long the first listing takes on real logs, or a statement that it was not measured. The author says it was not measured, and no tool here can measure it. It runs inside a server round, so a slow one delays that round for every repository. To check: with the landed build and a Specialist with samples, wait until `everyHours` have passed since the samples were accepted or the server first saw them, and watch how long the first round after that takes. Later rounds should be quick, since unchanged logs are not opened again. - unverified: A waiting sample and the sixth rule seen on the page   No scene of `src/Salon.Mock/` has a Specialist with samples, so `look` cannot show either one. By reading, `SpecialistPictures.Reasons` words the reason as `sample (<address>)`, and `SpecialistListening.Rules` adds `salon:sample` where the grant has samples. No page code changed. `SAL-PL-108f` adds a scene with a last sample. If that Specialist also has a waiting sample, its review can look at the Status tab, "Why it will take a turn", and at the count on the Listeners tab, which should be one higher than for a Specialist without samples. | 661628 |  |

## Stopped attempts

- review attempt 1: began anew

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `8425C62CCAB4854F`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 12,727 tests passed

## Tool calls

- implement attempt 1: `read_file` 45, `search_files` 46, `list_files` 1, `build` 1, `test` 7, `report` 1, `plan_step` 1, 2 refused
- review attempt 1: `read_file` 39, `build` 2, `search_files` 25, `test` 2, 2 refused

## Session compressions

- implement attempt 1: 2

## Friction

- refused: implement attempt 1: `read_file` refused 2 times: "Give a path listed by list_files."
- compressed: implement attempt 1: session compressed 2 times; tokens before each: 167713, 168641
- refused: review attempt 1: `read_file` refused 2 times: "Give offset from 0 to 75245 at a character boundary."
- waited: 5 min in all to start or for the machine's resources
- review finding: review attempt 1: passed with findings: "- follow-up: Rounds ask git every 5 s until the oldest piece is due   `SampleDraws.Due` looks only at `SampledAt`. Once `everyHours` have passed since then, every round of `OwnerNews.SpecialistTurnsDue` reads the spending and calls `SampleDraws.Draw`, until a sample is drawn. `Draw` asks git for the checked-out branch and its tip, checks the stamp of every task and plan log and, where something has landed since, calls `IRepository.Behind([tip])`, which is a `git rev-list` of the whole history. It goes through `Git`, which keeps no answers.      Example with `everyHours` 24: if the first landing comes 10 hours after `SampledAt`, the rounds between hour 24 and hour 34 all do this, about 7,000 of them. A quiet repository does the smaller part of it for as long as nothing lands.      This stays within the step's line, which bounds only the time before `everyHours` since `SampledAt`, and no unchanged log is opened again. A small mend is to have `SampleDraws` remember in memory, for each Specialist and `SampledAt`, the time before which the oldest candidate found cannot be due. For a repository with no candidate, it could list again only after some minutes. The tip must still be asked of git itself when a draw is made, because a kept tip could lose a piece. - follow-up: Four settled rules of the draw have no test   The code follows each of these, read in `src/Salon.Engine/SampleDraws.cs` and `src/Salon.Engine/SpecialistTurns.cs`, and none is in the list of failures that the step's line says tests must catch. No test would notice if one broke:   1. `SampledAt` is cleared when `samples` leaves the grant, so that samples asked for again draw nothing that landed in between. The only assertion on it is for a Specialist that never had samples.   2. Where the repository cannot say what the tip holds, nothing is drawn, `SampledAt` stays, and the other reasons still get their turn.   3. The judgement under the lock: of two draws made from one observation, as by the server and `salon specialist turn`, only one is kept.   4. The told lines for the other candidates, with the count of the rest, and for the summary files. The tests check the kept evidence and the picked piece's line, but not that the turn tells the rest.   `SAL-PL-108f` works on the same record and could add them. - unverified: Time of the first listing on real logs   The task asks how long the first listing takes on real logs, or a statement that it was not measured. The author says it was not measured, and no tool here can measure it. It runs inside a server round, so a slow one delays that round for every repository. To check: with the landed build and a Specialist with samples, wait until `everyHours` have passed since the samples were accepted or the server first saw them, and watch how long the first round after that takes. Later rounds should be quick, since unchanged logs are not opened again. - unverified: A waiting sample and the sixth rule seen on the page   No scene of `src/Salon.Mock/` has a Specialist with samples, so `look` cannot show either one. By reading, `SpecialistPictures.Reasons` words the reason as `sample (<address>)`, and `SpecialistListening.Rules` adds `salon:sample` where the grant has samples. No page code changed. `SAL-PL-108f` adds a scene with a last sample. If that Specialist also has a waiting sample, its review can look at the Status tab, "Why it will take a turn", and at the count on the Listeners tab, which should be one higher than for a Specialist without samples."

## Files reported changed

- `docs/salon/manual/server.md`
- `src/Salon.Core/SpecialistAgent.cs`
- `src/Salon.Core/SpecialistInbox.cs`
- `src/Salon.Core/SpecialistListening.cs`
- `src/Salon.Core/Texts/specialist-samples.md`
- `src/Salon.Core/Texts/specialist.md`
- `src/Salon.Engine/EngineServices.cs`
- `src/Salon.Engine/Factories.cs`
- `src/Salon.Engine/LandedPieces.cs`
- `src/Salon.Engine/OwnerNews.cs`
- `src/Salon.Engine/SampleDraws.cs`
- `src/Salon.Engine/SpecialistActivations.cs`
- `src/Salon.Engine/SpecialistEvents.cs`
- `src/Salon.Engine/SpecialistRoom.cs`
- `src/Salon.Engine/SpecialistTurns.cs`
- `tests/Salon.Engine.Tests/LandedPiecesTests.cs`
- `tests/Salon.Engine.Tests/SpecialistEventsTests.cs`
- `tests/Salon.Engine.Tests/TestEngine.cs`
- `tests/Salon.Host.Tests/SpecialistTurnTests.cs`
