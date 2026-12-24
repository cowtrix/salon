---
task: 20261224-2135-assembled
address: SAL-TK-818
workflow: assembled
stopped: gate
started: 2026-12-24T10:36:00Z
ended: 2026-12-24T11:03:59Z
branch: sal/tk-818
base: c5b5a153aa44bbd0a6996ab5169ac7428e562190
tokens: 479953
by-model: claude-opus-5-6=133230, claude-sonnet-5-6=213493
budget: 0
---

# Task 20261224-2135-assembled

## Task

> **What is wanted.** When nothing may run on a Specialist, salon says "Its committed definition does not hold." The user met it by selecting a Specialist and called it terrible: it says "Its", it does not say what went wrong, and it suggests nothing to do. Replace it everywhere with a message that names the Specialist, says which of the cases below it is, and says what the person can do next.
>
> **The cause.** An active Specialist has `SpecialistStanding.Effective == null` in three different cases, and the code words all three as the first:
> 1. **The committed definition is broken.** `Problems` is not empty. The reasons are there, but come after the vague sentence, and several places leave them out.
> 2. **There is no committed definition.** `Problems` is empty and `Difference` is null: the file was deleted, renamed, or is not on the branch checked out. Today the message stands alone, with no reason.
> 3. **The definition is sound and waits for the person to confirm it.** `Problems` is empty and `Difference` is not null. After a definition was gone or broken, `SpecialistGrants.Reduced` has dropped what was accepted, so its return waits for confirmation (`docs/salon/manual/server.md`, "Activation on this machine"). Today's message is false here. The person may also have declined that difference (`Declined`), and may still confirm it.
>
> A Specialist that is not active and whose definition is broken is also shown as `NotHolding` by `SpecialistPictures`: there the person mends the file, and then activates it.
>
> **Start here**
> - `src/Salon.Core/SpecialistActivation.cs`: `SpecialistStanding` (all that is needed to tell the cases apart), `SpecialistGrants.Reduced` and `Standing`, and `SpecialistControlState.Of`, which words the refusal of Rescan. Put the one function that words the reason here, in Core, pure, and have every place below use it.
> - The other places that write the sentence: `src/Salon.Engine/SpecialistPictures.cs` (`Picture`, the banner the user saw), `src/Salon.Engine/SpecialistRoom.cs` (`NothingRuns`), `src/Salon.Engine/SpendingLimit.cs` (`Standing`), `src/Salon.Engine/SpecialistEvents.cs` (`Preview` and `Unable`), `src/Salon.Engine/SpecialistListeners.cs` (`View`), `src/Salon.Mock/MockWorld.Specialists.cs` (`Listeners`) and `src/Salon.Mock/Scenes.cs` (`SpecialistStates`, the Specialist "Broken").
> - `src/Salon.Core/Specialists.cs`: the problems as they are worded today. Each is a full sentence, and there may be several. `SpecialistDefinition.Folder` gives the file's folder.
> - `src/Salon.UI/World/SpecialistPanel.razor` (draws `Picture.Why` as the banner) and `src/Salon.UI/World/SpecialistOperations.razor` (lists `standing.Problems` again, and holds the Confirm and Activate buttons, in the same column).
> - `src/Salon.UI/WorldSession.cs`, `SpecialistStateName`: the state name "not holding".
>
> **Settled**
> - The message names the Specialist and never begins with "Its". It names the file, `docs/salon/specialists/<name>.json`, in cases 1 and 2.
> - It does not say that a definition "does not hold". That is salon's own jargon, and it goes from the state name "not holding" too: use plain words that are true in all the cases, such as "cannot run".
> - Each case ends with what to do. Suggested wording, to improve where you can:
>   1. "Exports cannot run: its definition, docs/salon/specialists/exports.json, has a problem. The cap of 3000000 is above the repository's limit of 2000000. Correct the file and commit it, then confirm it here."
>   2. "Exports cannot run: its definition, docs/salon/specialists/exports.json, is not committed on the branch checked out. Restore the file or check out a branch that has it, then confirm it here. If Exports is no longer wanted, archive it."
>   3. "Exports cannot run until you confirm its definition. The definition was missing or had a problem, so what you had accepted no longer counts. Review it below and press Confirm."
> - Some of these sentences are also read by agents and in a terminal, where "here", "below" and a button mean nothing. Word the shared text so that it is true wherever it is shown, or give the page its own last sentence.
> - Before you write that a correction must be confirmed or activated, check in `Reduced`, `Standing` and `SpecialistActivations.Act` that this is so for that case. A broken `salon.json` is also reported as a problem of every definition: do not then tell the person that the definition's file is what to correct.
> - The column does not show the same problems twice, in the banner and in the list under it.
> - Only the words change. What may run, when a confirmation is needed and which moves are refused stay as they are.
>
> **Tests.** First tier.
> - In `tests/Salon.Core.Tests/SpecialistGrantsTests.cs`, whose tests already build standings through `Reduced` and `Standing`: each case gives its own reason and its own next act, and a sound definition that waits for confirmation is never said to be faulty.
> - In `tests/Salon.Engine.Tests/SpecialistActivationsTests.cs` (the test near line 151 has a definition with a problem): the problem reaches the person's message.
> - `tests/Salon.UI.Tests/SpecialistTests.cs`, `The_states_that_do_not_work_each_show_their_own_banner...`, must still pass. Do not assert whole sentences or CSS classes.
>
> **Look at the page.** Use `look` on the scene `specialist-states` with the Specialist "Broken" selected. Where it is cheap, let the scene show case 3 as well, since that is the one that was false.
>
> **Manual**, in the same change: `docs/salon/manual/page.md` (the Specialist bullet, "Inactive, paused, archived and not holding are told apart by the banner and the state name") and `docs/salon/manual/server.md` ("While a definition is gone or does not hold, the Specialist stays active and nothing runs on it"). Say what the message tells in each case.
>
> **Done when** no text shown to a person or an agent says that a definition "does not hold", all the places use the one function, the three cases read differently and each says what to do, the checks pass, and the manual says the same as the code.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-6 (high) | passed: A Specialist that cannot run now gets a message that names it, says why, and says what to do. It no longer says "Its committed definition does not hold". The build passed, and the last runs of the selected tests had no failures. I didn't run the full first-tier suite; the `check` step does that.  **The three cases** all come from one function, `SpecialistStanding.CannotRun`:  \| Case \| What the message says to do \| \|---\|---\| \| The definition has a problem \| Shows the problem and the file. Correct what is wrong, commit it, then confirm, or activate if the Specialist isn't active. \| \| The definition isn't committed on the checked-out branch \| Restore and commit the file, or check out a branch that has it, then confirm. Or archive the Specialist. \| \| The definition is sound but waits for you \| Review it and press Confirm. It doesn't say the file is faulty, and it mentions if you had declined it. \|  **Other changes** - The state is now called "cannot run". - The column shows the problem once, in the banner. - The `specialist-states` scene now has a broken Specialist and one waiting to be confirmed. - Both manual pages are updated. - I updated what a few existing tests expect to match the new wording.  **Wording choices** - The message ends with "on salon's page", so it also makes sense to agents and in a terminal. It reads a little oddly on the page itself. - A broken `salon.json` also shows up as a problem with every definition. So the first case says "correct what is wrong" rather than telling you to fix the Specialist's file.  **Not checked on the page:** I looked at the broken and waiting-to-confirm cases. The missing-file, declined and inactive-but-broken messages are covered only by a unit test. | 213493 | 2fd2a598 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-6 (high) | passed: - follow-up: Manual overstates what an inactive, broken one is told   docs/salon/manual/server.md, "Why a Specialist cannot run", says that wherever salon refuses for want of a usable definition it gives the one message, and that only a Specialist "not active with no problem in its definition" is told of as not active. For a Specialist that is not active and whose definition has a problem, only the banner and Preview give CannotRun. SpecialistRoom.NothingRuns (a message, a turn, a dispatch), SpecialistControlState.Of (Rescan), SpecialistEvents.Unable and SpecialistListeners.View all still say it is not active. That behaviour is as it was before and is true, so the code need not change. The manual's last sentence could say that such a Specialist's moves and messages are refused as not active, while its banner and a preview name the problem. - follow-up: The file named can differ in case from the committed one   SpecialistStanding.CannotRun builds the path from Name. The identity check lets a definition's name differ from its file's in case, so an active Specialist "Exports" kept in exports.json is told of docs/salon/specialists/Exports.json, taken from the activation record's name. The task's own example has this shape. It does no harm on Windows, but the path is wrong where paths are case-sensitive, for example when it is pasted into git to restore the file. BrokenSpecialist.Path and the accepted Specialist.Path hold the true path, but SpecialistStanding does not carry it. Carrying it is a small change of its own. | 266460 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `3553F84D2A70BF19`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 10,317 tests passed

## Tool calls

- implement attempt 1: `search_files` 21, `read_file` 30, `build` 1, `look` 2, `test` 2, 1 refused
- review attempt 1: `read_file` 16, `search_files` 16, `build` 1, `look` 4, `list_files` 1, `test` 1

## Session compressions

- implement attempt 1: 1

## Friction

- refused: implement attempt 1: `search_files` refused once: "Give up to 16 terms, before and after from 0 to 20, a positive limit and up to 200 characters for include."
- waited: 16 min in all to start or for the machine's resources
- review finding: review attempt 1: passed with findings: "- follow-up: Manual overstates what an inactive, broken one is told   docs/salon/manual/server.md, "Why a Specialist cannot run", says that wherever salon refuses for want of a usable definition it gives the one message, and that only a Specialist "not active with no problem in its definition" is told of as not active. For a Specialist that is not active and whose definition has a problem, only the banner and Preview give CannotRun. SpecialistRoom.NothingRuns (a message, a turn, a dispatch), SpecialistControlState.Of (Rescan), SpecialistEvents.Unable and SpecialistListeners.View all still say it is not active. That behaviour is as it was before and is true, so the code need not change. The manual's last sentence could say that such a Specialist's moves and messages are refused as not active, while its banner and a preview name the problem. - follow-up: The file named can differ in case from the committed one   SpecialistStanding.CannotRun builds the path from Name. The identity check lets a definition's name differ from its file's in case, so an active Specialist "Exports" kept in exports.json is told of docs/salon/specialists/Exports.json, taken from the activation record's name. The task's own example has this shape. It does no harm on Windows, but the path is wrong where paths are case-sensitive, for example when it is pasted into git to restore the file. BrokenSpecialist.Path and the accepted Specialist.Path hold the true path, but SpecialistStanding does not carry it. Carrying it is a small change of its own."

## Files reported changed

- `docs/salon/manual/page.md`
- `docs/salon/manual/server.md`
- `src/Salon.Core/SpecialistActivation.cs`
- `src/Salon.Core/SpecialistPicture.cs`
- `src/Salon.Engine/SpecialistEvents.cs`
- `src/Salon.Engine/SpecialistListeners.cs`
- `src/Salon.Engine/SpecialistPictures.cs`
- `src/Salon.Engine/SpecialistRoom.cs`
- `src/Salon.Engine/SpendingLimit.cs`
- `src/Salon.Mock/MockWorld.Specialists.cs`
- `src/Salon.Mock/Scenes.cs`
- `src/Salon.UI/World/SpecialistOperations.razor`
- `src/Salon.UI/WorldSession.cs`
- `tests/Salon.Core.Tests/SpecialistGrantsTests.cs`
- `tests/Salon.Engine.Tests/DelegatedAuthorityTests.cs`
- `tests/Salon.Engine.Tests/SpecialistActivationsTests.cs`
- `tests/Salon.Engine.Tests/SpecialistDispatchTests.cs`
- `tests/Salon.UI.Tests/SpecialistTests.cs`
