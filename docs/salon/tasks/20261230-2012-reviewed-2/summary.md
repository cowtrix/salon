---
task: 20261230-2012-reviewed-2
address: SAL-TK-1157
workflow: reviewed
steps: SAL-PL-108f
stopped: reviewed
started: 2026-12-30T09:12:39Z
ended: 2026-12-30T11:13:17Z
branch: sal/tk-1157
base: afab609daa032ccaa76074eec7bbd6770ad7bd98
tokens: 620895
by-model: claude-opus-5-6=177839, claude-sonnet-5-6=265217
budget: 0
---

# Task 20261230-2012-reviewed-2

## Task

> ## Where to start
>
> - `src/Salon.Core/SpecialistInbox.cs`, `LastSample` and `DrawnSample(At, Address, Title)` with `Batch`: the last draw. `Batch` is null until a turn takes the sample. Only read these: SAL-PL-108j is changing this file, `SpecialistEvents.cs` and `SpecialistRoom.cs` at the same time.
> - `src/Salon.Engine/SpecialistPictures.cs`, `Picture` and `Conversation`: `Picture` has the grant in effect (`observed.Standing.Effective`), the inbox (`observed.Record?.Inbox`) and `config`, which is null where the configuration cannot be read. `Conversation` shows which exceptions a log that cannot be read is caught for.
> - `src/Salon.Core/SpecialistPicture.cs`: `SpecialistSpend` is the pattern for a small record held by a nullable property.
> - `src/Salon.Core/TurnMeasure.cs`, `Turns`: the pattern for folding `TurnStarted`, `TurnUsage` and `TurnFinished` by turn, and for making a `Spent` with the provider and model the turn started on. `ConversationState.Spending` carries no turn number, so it cannot give this cost.
> - `src/Salon.Core/Spending.cs`, `Spending.Weighted`.
> - `src/Salon.UI/World/SpecialistPanel.razor`, Status tab: copy the "Last turn" row for the day and the "Spending" row for `<TokenCount>`.
> - `src/Salon.Mock/Scenes.cs`, `Specialists`: the scene to extend.
>
> ## Settled
>
> - Whether the line shows goes by `samples` in the definition in effect, for an active or a paused Specialist. The picture must tell four cases apart: no samples (no line), no draw ("None yet"), a pick without a cost, and a pick with its cost.
> - **Which turns count.** Find the `OwnerTold` whose key is `SpecialistTurns.BatchKey(batch)`; its `Line` is the number of the line that told the batch. The first turn is the first `TurnStarted` with `UpTo` at or above that line and the line not in `Withheld`. The last is the first turn from there on, also told of the line, whose `TurnFinished` succeeded; where none has, the latest turn. Every turn between the two counts, whether it failed, was cut off or was ended by the provider's limit: each was paid for. Do not start from `Batch` alone: the batch is numbered before the turn starts.
> - **The cost.** Gather every `TurnUsage` of those turns and weigh them in one call of `Spending.Weighted`, which rounds up once over the whole. A turn can report more than once.
> - Show the pick with no cost where no turn has been told of it yet, where no usage has been reported, and where the configuration or the log cannot be read. Never show 0 for a cost that is not known.
> - The pictures are read every few seconds. Read the log for the cost only where the Specialist has samples and its last draw has a batch, and do not read the same log twice for one picture if that is simple to avoid.
> - After `specialists.json` is deleted the record of the draw is gone, and the line says "None yet". That is right.
>
> ## The scene
>
> - Give one Specialist of the `Specialists` scene a last sample with a cost.
> - No scene yet shows a sample that waits for its turn. Give another Specialist of the scene samples, a last sample with no cost, and among its reasons the same pick, worded as `SpecialistPictures.Reasons` words it: `sample (<address>)`. A sample that waits is always the last draw, so the address in both places is the same one.
> - If the scene's definitions feed the Listeners tab, let a Specialist with samples have the listener that samples give it there too. Update the scene's description where it lists what the scene shows.
> - The review is to look at both Specialists: the line with a cost, the line without one, and the waiting sample under "Why it will take a turn".
>
> ## Documents
>
> - `docs/salon/styles/layout.md`, "The right-hand column": the sentence that lists what Status holds.
> - `docs/salon/manual/page.md`, the bullet "A Specialist is a child of its repository's Desk": what the line shows, what the cost counts, and that a turn which answered other reasons as well counts whole.
>
> ## Tests
>
> - In `SpecialistSampleShownTests.cs`, read the pictures as `Shown` in `tests/Salon.Engine.Tests/SpecialistRoomTests.cs` does. `TestEngine.Of` builds its services anew on each call, so a second read stands for a server restart.
> - `tests/Salon.Engine.Tests/SpecialistEventsTests.cs` has the helpers to copy for drawing a sample and taking its turn: `Sampling`, `Land`, `News`, `Round` and `HandleTurn`.
> - Beside the cases the step names, cover: "None yet"; a pick whose turn has not been given, with no cost; and no line for a Specialist without samples. For the cost, give a failed try, then the turn that answers, then a turn on another batch, each with a different usage, and compare with the exact weighted sum of the first two.
>
> The step's line, as the user approved it: **The last sample in the Specialist column.** The Status tab of a Specialist's column (`src/Salon.UI/World/SpecialistPanel.razor`) shows, for a Specialist with samples, "Last sample": the day of the last draw, the address and title of the picked work, and the weighted tokens of the turns given on that sample, weighted as `Spending.Weighted` weighs them. The turns given on a sample are those from the first turn told of the batch that `DrawnSample` of `SAL-PL-108d` holds (`reasons:<batch>` in the conversation's log, `src/Salon.Engine/SpecialistRoom.cs`) to the turn that answered that batch, or to the latest turn where none has. A turn that answered other reasons with the sample counts whole. Before the first draw the line says "None yet"; before the turn has been given it names the pick with no cost. A Specialist without samples shows no line. `SpecialistPicture` and `SpecialistPictures` hold what is shown, and a scene of `src/Salon.Mock/Scenes.cs` has a Specialist with a last sample. The step adds the line to what `docs/salon/styles/layout.md` says a Specialist's column shows, and describes it in `docs/salon/manual/page.md`. A new test reads the pictures as `tests/Salon.Engine.Tests/SpecialistRoomTests.cs` does, and is to catch a cost that leaves out a failed try or counts the turns of another batch, and the line missing after a server restart. The review looks at the scene.
>
> This is step SAL-PL-108f of the plan in docs/salon/plans/SAL-PL-108-sampling-of-landed-work.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-6 (high) | passed: The work is finished and reported; here is the summary.  A Specialist with samples now shows "Last sample" under Status: the day of the draw, the picked work's address and title, and the weighted tokens of the turns given on it. Before the first draw it says "None yet". I ticked `SAL-PL-108f` in the plan.  **Checks** - The build passes. - The selected tests pass: all of the UI tests, plus the sample, Specialist events, Specialist room and mock tests I picked in the engine and host projects. They ran under the project's filter, which leaves out the slow, process, live and flaky tiers. - The new test compares the cost after a failed try, the turn that answered and a turn on another batch. It also reads the pictures afresh each time, as after a server restart. - In the `specialists` scene I looked at both Specialists: the line with a cost, the line without one, and `sample (DEM-TK-9)` under "Why it will take a turn". This fixed a missing space before the cost.  **A file outside the plan's list** - I changed `tests/Salon.UI.Tests/SpecialistTests.cs`. Both scene Specialists now ask for samples, so each has one more listener and the expected counts went up by one.  In the scene I also reworded Reports' last chat line, so it doesn't say there is nothing left while a sample waits.  **Not tested** - No test covers a paused Specialist, or a configuration or log that can't be read. - I didn't look at the scene in dark mode or at a narrow width.  **Follow-up (from reading the code, not reproduced)** If `specialists.json` is deleted, batch numbers start again at 0 while the conversation log still holds the old ones. A reused number could then be dropped without the Specialist being told, and a sample in it would show the old turns' cost. I left it alone because `SAL-PL-108j` is changing `SpecialistRoom.cs`. | 229063 | 44a2d004 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-6 (high) | failed: - to fix: A damaged log shows a partial cost as the whole   src/Salon.Engine/SpecialistPictures.cs, `Conversation`: `new EventStore(...).ReadFrom(0).Events` drops `EventRead.Problem`. `EventStore.ReadFrom` does not throw on a line it cannot read: it returns the events before that line and sets `Problem`. So the catch for IOException, UnauthorizedAccessException and JsonException is not reached, and `Cost` sums only the turns before the damaged line. Example: a failed try, then a damaged line, then the turn that answered. The column shows the failed try's tokens as the sample's cost. The task settles that the pick shows with no cost where the log cannot be read, and the new text in docs/salon/manual/page.md says so too. Keep the whole read and work out the cost only where its `Problem` is null, as PlanPricing.cs:86 does for a price. The state can still be folded from the events that were read, as before. Add a case to SpecialistSampleShownTests: with a cost shown, append a line that cannot be read to the conversation's log, and expect the pick with `Cost` null. Found by reading; not reproduced. - to fix: No space between the address and the title   src/Salon.UI/World/SpecialistPanel.razor:72-73. In the `specialists` scene both columns draw the title hard against the address badge: "DEM-TK-7" then "Name the month..." on Exports, and "DEM-TK-9" then "Write the totals row..." on Reports. `code.address` has no margin in salon.css, so the space between the two is missing. It is the same fault the author mended before the cost with `@(" ")`. Mend it here too, and look at both Specialists again. - follow-up: Batch numbers begin again after specialists.json is deleted   The author reports that a reused batch number can match an old `reasons:<n>` in the conversation, so a new sample could show the cost of old turns. `Cost` looks the batch up by that key, so this holds by reading. SAL-PL-108j, open in the same plan, numbers batches above those told, which removes the cause. Nothing is to be done in this step. | 196876 |  |
| implement | 2 | claude-sonnet-5-6 (high) | passed: Both review findings are fixed. A Specialist with samples shows "Last sample" under Status: the day of the draw, the picked work's address and title, and the weighted tokens of the turns given on it. Before the first draw it says "None yet". `SAL-PL-108f` is ticked in the plan.  **Fixed in this attempt** - **Damaged log:** the sample could show a partial cost as the whole. It now shows no cost when the conversation log has a line that can't be read. I added a test for this; it failed before the fix (it showed 31 tokens) and passes now. - **Missing space:** there is now a space between the address and the title. I checked both Specialists in the `specialists` scene.  **Checks** - The build passes. - The selected tests pass: all UI tests, plus the engine and host tests matching the sample, Specialist events, Specialist room and mock selections. They ran under the project's filter, which leaves out the slow, process, live and flaky tiers. - The tests compare the cost after a failed try, the turn that answered and a turn on another batch. They also read the pictures afresh each time, as after a server restart.  **A file outside the plan's list** - I changed `tests/Salon.UI.Tests/SpecialistTests.cs`. Both scene Specialists now ask for samples, so each has one more listener and the expected counts went up by one.  In the scene I also reworded Reports' last chat line, so it doesn't say there is nothing left while a sample waits.  **Not tested** - No test covers a paused Specialist or a configuration that can't be read. - I didn't look at the scene in dark mode or at a narrow width.  The review noted that reused batch numbers, after `specialists.json` is deleted, are being dealt with in `SAL-PL-108j`. I made no change for that here. | 36154 | bf7b8eb5 |
| check | 2 | driver | passed: checks passed | 0 |  |
| review | 2 | claude-opus-5-6 (high) | passed: - follow-up: The class specialist-sample is used by nothing   src/Salon.UI/World/SpecialistPanel.razor:68 gives the "Last sample" value the class `specialist-sample`. A search of the repository finds no stylesheet, script or test that names it, and the line draws rightly without it. Drop the class when the file is next changed. - follow-up: Two settled cases of the sample line have no test   SpecialistSampleShownTests covers neither a paused Specialist, which is to keep the line, nor a configuration that cannot be read, which is to show the pick with no cost. The author says so too. By reading, both hold in src/Salon.Engine/SpecialistPictures.cs: `Picture` takes Active or Paused, and `Conversation` works out the cost only where `config` is not null. The step's line and the brief's list of tests did not ask for either. | 158802 |  |

## Texts that judged

- review attempt 2: role `32AC211DC710CBE4`, templates `8425C62CCAB4854F`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 12,866 tests passed
- check attempt 2: `build` exited 0: passed
- check attempt 2: `test` exited 0: 12,867 tests passed

## Tool calls

- implement attempt 1: `read_file` 18, `search_files` 31, `build` 5, `test` 4, `look` 2, `plan_step` 1
- review attempt 1: `read_file` 11, `build` 3, `search_files` 8, `look` 1, `test` 1
- implement attempt 2: `read_file` 6, `search_files` 4, `build` 2, `test` 3, `look` 1
- review attempt 2: `read_file` 6, `build` 3, `search_files` 10, `test` 1, `look` 1

## Session compressions

- implement attempt 1: 1

## Loops

- review back to implement, iteration 1

## Friction

- waited: 1 h 28 min in all to start or for the machine's resources
- review finding: review attempt 2: passed with findings: "- follow-up: The class specialist-sample is used by nothing   src/Salon.UI/World/SpecialistPanel.razor:68 gives the "Last sample" value the class `specialist-sample`. A search of the repository finds no stylesheet, script or test that names it, and the line draws rightly without it. Drop the class when the file is next changed. - follow-up: Two settled cases of the sample line have no test   SpecialistSampleShownTests covers neither a paused Specialist, which is to keep the line, nor a configuration that cannot be read, which is to show the pick with no cost. The author says so too. By reading, both hold in src/Salon.Engine/SpecialistPictures.cs: `Picture` takes Active or Paused, and `Conversation` works out the cost only where `config` is not null. The step's line and the brief's list of tests did not ask for either."

## Files reported changed

- `docs/salon/manual/page.md`
- `docs/salon/styles/layout.md`
- `src/Salon.Core/SpecialistPicture.cs`
- `src/Salon.Engine/SpecialistPictures.cs`
- `src/Salon.Mock/Scenes.cs`
- `src/Salon.UI/World/SpecialistPanel.razor`
- `tests/Salon.Engine.Tests/SpecialistSampleShownTests.cs`
- `tests/Salon.UI.Tests/SpecialistTests.cs`
