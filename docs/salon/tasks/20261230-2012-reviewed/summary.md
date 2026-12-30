---
task: 20261230-2012-reviewed
address: SAL-TK-1156
workflow: reviewed
steps: SAL-PL-108j
stopped: reviewed
started: 2026-12-30T09:12:13Z
ended: 2026-12-30T09:52:37Z
branch: sal/tk-1156
base: afab609daa032ccaa76074eec7bbd6770ad7bd98
tokens: 319207
by-model: claude-opus-5-6=92301, claude-sonnet-5-6=134605
budget: 0
---

# Task 20261230-2012-reviewed

## Task

> ## Why
>
> `specialists.json` holds a Specialist's activation and its inbox; its conversation lives in its own folder and outlives that file. When the file is deleted and the Specialist is activated again, `LastBatch` starts from 0, the first batch is number 1, and the conversation already holds `reasons:1` as told and answered. `SpecialistRoom.Settle` then drops the batch, so the Specialist never hears that it was activated. `Activated` tries to prevent this by carrying `LastBatch` over, but in the only case that occurs there is no record to carry it from.
>
> ## Where to start
>
> - `src/Salon.Core/SpecialistInbox.cs`, `Take()`: returns a batch already taken with its own number, and only otherwise numbers a new one `LastBatch + 1`. The new number also goes into `LastBatch` and, where a sample waits, into `LastSample`.
> - `src/Salon.Engine/SpecialistEvents.cs`, `Take(IRepository, string)`: calls `inbox.Take()` under the lock. `Activated`, below it: the `LastSample = activation.Inbox?.LastSample` and `LastBatch = activation.Inbox?.LastBatch ?? 0` lines and the comment on batch numbers are the keeping that goes.
> - `src/Salon.Engine/SpecialistRoom.cs`, `TakeTurnAsync`: inside `first` it calls `Settle`, then `events.Take`, then says and records `OwnerTold` only where `Told` lacks the key.
> - `src/Salon.Engine/SpecialistTurns.cs`, `BatchKey`: the only place that forms `reasons:<n>`.
>
> ## Settled
>
> - Read the highest told number in `TakeTurnAsync`, inside `first` and after `Settle`, from `Told` of `ConversationHost.Read(Settings.Directory)`. `Told` holds other keys too; ignore any that is not `reasons:<number>`.
> - `SpecialistTurns.cs` is outside this step's files. Put the reading of the number from a key in `SpecialistRoom.cs`, and take the prefix from `BatchKey` instead of writing it a second time if that stays simple.
> - A new batch is `max(LastBatch, highest told) + 1`, worked out in `SpecialistInbox.Take` under the lock that `SpecialistEvents.Take` holds. A batch already taken returns its own number whatever was told: that is what stops a cut-off turn being told twice.
> - Many tests call `SpecialistEvents.Take(repository, name)`, some in files outside this step's. Give the new argument a default of 0 so that they stay as they are.
> - In `Activated`, only `LastSample` and `LastBatch` stop being kept. `Waits` stays kept, and so does the manual's sentence "A new activation keeps the waits."
>
> ## Words that rest on the keeping
>
> - The comment on `SampleWaits` in `SpecialistInbox.cs` says that a new activation drops the reasons and keeps the last draw. State why the property is needed as the code then stands. Keep the property.
> - `docs/salon/manual/server.md`, "What a Specialist hears": the bullet "A sample of landed work" says that a new activation keeps the record of the last draw and goes on numbering the batches. Take that out, and keep what is still true of when the next draw looks from. Say how a batch is numbered in the paragraph that begins with a turn that "**takes** every waiting reason at once, as a batch".
>
> ## Tests
>
> - `tests/Salon.Host.Tests/SpecialistTurnTests.cs`: `A_sample_drawn_after_a_new_activation_is_given_its_turn` reaches a new activation by writing `"active": false` into the file, a state salon never makes, and rests on the keeping. Remove it.
> - The new test goes in the same file. Copy the constructor for activating (`activations.Activate(repository, Name, activations.Look(repository, Name).Difference!)`), and use `Tick()`, `Told` and `Path.Combine(_data.Path, SpecialistActivations.FileName)`. `Told` holds every line since the start, so the first `activated` is still in it after the second activation: check the number of lines that tell of it, or only what was added, or the test passes without the change.
> - In `tests/Salon.Engine.Tests/SpecialistEventsTests.cs`, a small test that a batch already taken keeps its number when `Take` is given a higher told number, and that the next new batch is numbered above that told number.
>
> ## Done when
>
> The new host test fails with the change to `Take` taken out and passes with it, and the existing tests of batches, cut-off turns and samples pass. Say in your summary that you saw the test fail without the change.
>
> The step's line, as the user approved it: **Number batches above those told.** A new batch is numbered above both the inbox's `LastBatch` and the highest `reasons:<n>` that the conversation was told. `SpecialistRoom.TakeTurnAsync` reads that number from the conversation and passes it through `SpecialistEvents.Take` to `SpecialistInbox.Take`. The conversation outlives `specialists.json`, so a Specialist activated again after that file was deleted no longer gets a number that its conversation holds as told and answered, which dropped the reasons unheard. A batch already taken keeps its number, so that a turn that was cut off is still not told twice. `SpecialistEvents.Activated` no longer keeps `LastBatch` or the last draw of `SAL-PL-108d` over a new activation: only an archived Specialist's record is inactive, and an archived Specialist is not activated again, so there is never a record to keep them from. The tests and words of `SAL-PL-108d` that rest on that keeping go with it. The step updates "What a Specialist hears" in `docs/salon/manual/server.md`, where batches are described. A test in `tests/Salon.Host.Tests/SpecialistTurnTests.cs` gives a Specialist a turn that is answered, deletes `specialists.json`, activates the Specialist again, and expects the next turn to tell of `activated`; it is to fail without the change.
>
> This is step SAL-PL-108j of the plan in docs/salon/plans/SAL-PL-108-sampling-of-landed-work.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-6 (high) | passed: A Specialist activated again after `specialists.json` was deleted now hears that it was activated. `SAL-PL-108j` is ticked.  **What changed** - A new batch is numbered `max(LastBatch, highest told) + 1`. `SpecialistRoom.TakeTurnAsync` reads the highest `reasons:<n>` from the conversation and passes it through `SpecialistEvents.Take` to `SpecialistInbox.Take`. A batch already taken keeps its number. - A new activation no longer keeps `LastBatch` or the last draw. It still keeps the waits. - I updated the `SampleWaits` comment and the two passages in `docs/salon/manual/server.md`. - I removed `A_sample_drawn_after_a_new_activation_is_given_its_turn` and added one host test and one engine test.  **One file the plan doesn't list: `src/Salon.Engine/OwnerNews.cs`** The numbering change alone was not enough: the new host test still failed with it. The running server asks for a turn only once for each state of a Specialist, identified partly by the last reason number. A new activation starts that number at 1 again, so the server saw a state it had already tried and asked for no turn until it was restarted.  That identity (`SpecialistTurnDue`) now also includes the highest batch the conversation was told. It only changes when a turn is told a new batch, so it shouldn't make the server ask repeatedly for an unchanged state.  **Checks** - With the server fix in place, I took the change to `Take` out and saw the new host test fail (expected 1 turn, got 0). It passes with the change. - The build passes, as do the selected Specialist, sample, server-runner and text-rule tests, which include the existing batch, cut-off turn and sample tests. I didn't run the slower `process` tier, as nothing that starts git, `salon` or a server changed.  **One narrow case remains** Say the first turn was refused before any batch was told, and `specialists.json` is then deleted and the Specialist activated again while the server keeps running. The server can still treat this as the state it already tried. A server restart or any new reason gets the turn. I found this by reading the code and didn't test it. | 134605 | b3230dc9 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-6 (high) | passed: - unverified: New host test not seen to fail without `Take`   The author says that A_specialist_activated_again_after_its_activation_was_deleted_is_told_so fails (expected 1 turn, got 0) with the change to `Take` taken out. I did not see this: a reviewer may change no file, and my own run of the Specialist tests waited 15 minutes in the machine's queue without starting. The code bears the author out. Without the change the second activation takes batch 1, `Told` already holds `reasons:1`, so nothing is said, and `ConversationHost.RunTurnAsync` returns false because nothing is pending. The workflow's `test` check passed on the code as changed. To see the failure, put `LastBatch + 1` back in `SpecialistInbox.Take` and run that test: `Tick()` should give 0 where 1 is expected. - follow-up: Reactivation can go unasked if no batch was told   The author reports this case and I agree with it from reading; no test covers it. `PlanRunner._specialistAsked` skips a Specialist whose `SpecialistTurnDue` equals the one last asked for. The new `Told` field in `src/Salon.Engine/OwnerNews.cs` tells a new activation from the old one only where a batch was told in between. Where the first turn was refused or held before `first` ran, and `specialists.json` is then deleted and the Specialist activated again under the same running server, both states read reason 1 and told 0, so no turn is asked for until a new reason comes or the server restarts. The gap was there before this change, which narrows it. Forgetting the asked state of a Specialist that is no longer active would not close it by itself, as the file can be deleted and written again between two rounds; something that marks the activation, such as its time, would. - follow-up: Step j's file list leaves out `OwnerNews.cs`   The change to `SpecialistTurnDue` in `src/Salon.Engine/OwnerNews.cs` is needed: without it the server sees the new activation as the state it already asked for (same name, reason 1, nothing pending) and asks for no turn, so the step's own test could not pass. It is within the plan's territory. The `Files` line of SAL-PL-108j does not name the file, and its `Same file` line says that the step changes only how a batch gets its number and what a new activation keeps. The plan's owner may want to add the file, so that other steps that touch it are ordered against this one. | 184602 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `8425C62CCAB4854F`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 12,864 tests passed

## Tool calls

- implement attempt 1: `read_file` 13, `search_files` 10, `test` 5, `build` 3, `plan_step` 1
- review attempt 1: `read_file` 9, `search_files` 6, `test` 3

## Friction

- waited: 12 min in all to start or for the machine's resources
- review finding: review attempt 1: passed with findings: "- unverified: New host test not seen to fail without `Take`   The author says that A_specialist_activated_again_after_its_activation_was_deleted_is_told_so fails (expected 1 turn, got 0) with the change to `Take` taken out. I did not see this: a reviewer may change no file, and my own run of the Specialist tests waited 15 minutes in the machine's queue without starting. The code bears the author out. Without the change the second activation takes batch 1, `Told` already holds `reasons:1`, so nothing is said, and `ConversationHost.RunTurnAsync` returns false because nothing is pending. The workflow's `test` check passed on the code as changed. To see the failure, put `LastBatch + 1` back in `SpecialistInbox.Take` and run that test: `Tick()` should give 0 where 1 is expected. - follow-up: Reactivation can go unasked if no batch was told   The author reports this case and I agree with it from reading; no test covers it. `PlanRunner._specialistAsked` skips a Specialist whose `SpecialistTurnDue` equals the one last asked for. The new `Told` field in `src/Salon.Engine/OwnerNews.cs` tells a new activation from the old one only where a batch was told in between. Where the first turn was refused or held before `first` ran, and `specialists.json` is then deleted and the Specialist activated again under the same running server, both states read reason 1 and told 0, so no turn is asked for until a new reason comes or the server restarts. The gap was there before this change, which narrows it. Forgetting the asked state of a Specialist that is no longer active would not close it by itself, as the file can be deleted and written again between two rounds; something that marks the activation, such as its time, would. - follow-up: Step j's file list leaves out `OwnerNews.cs`   The change to `SpecialistTurnDue` in `src/Salon.Engine/OwnerNews.cs` is needed: without it the server sees the new activation as the state it already asked for (same name, reason 1, nothing pending) and asks for no turn, so the step's own test could not pass. It is within the plan's territory. The `Files` line of SAL-PL-108j does not name the file, and its `Same file` line says that the step changes only how a batch gets its number and what a new activation keeps. The plan's owner may want to add the file, so that other steps that touch it are ordered against this one."

## Files reported changed

- `docs/salon/manual/server.md`
- `src/Salon.Core/SpecialistInbox.cs`
- `src/Salon.Engine/OwnerNews.cs`
- `src/Salon.Engine/SpecialistEvents.cs`
- `src/Salon.Engine/SpecialistRoom.cs`
- `tests/Salon.Engine.Tests/SpecialistEventsTests.cs`
- `tests/Salon.Host.Tests/SpecialistTurnTests.cs`
