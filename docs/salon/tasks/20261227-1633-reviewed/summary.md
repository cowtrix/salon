---
task: 20261227-1633-reviewed
address: SAL-TK-1020
workflow: reviewed
steps: SAL-PL-91r
stopped: reviewed
started: 2026-12-27T05:33:16Z
ended: 2026-12-27T05:54:55Z
branch: sal/tk-1020
base: c4fe3d0242d32b04e5b3c8b90df541fdfcf6fa46
tokens: 459262
by-model: claude-opus-5-6=124343, claude-sonnet-5-6=210576
budget: 0
---

# Task 20261227-1633-reviewed

## Task

> What exists, what is settled, and where to start. Paths are from the repository's root.
>
> **Where the pieces are**
> - `src/Salon.Core/Specialists.cs`: `SpecialistListener.Events`; `SpecialistDefinition.ReadsFeedback` and `Reads`; `CheckListener`, shared by definitions (`CheckFields`) and local edits. It sees only the listener, so it cannot yet judge the grant.
> - `src/Salon.Core/SpecialistListening.cs`: `SetRefusal(grant, edits, listener)`, `Rules`, `Match`, and the records `SpecialistEvent` and `ListenerMatch`, whose init list `Changed` is the pattern to follow. `src/Salon.Mock` also calls `SetRefusal`, so keep its signature.
> - `src/Salon.Core/SpecialistInbox.cs`: the kept reasons. The init property `Waits` is the pattern for something added to the stored record.
> - `src/Salon.Engine/SpecialistEvents.cs`: `Rescan` looks outside the lock and keeps under `_activations.Holding`. `Changed` shows how one event becomes a reason. `Activated` builds the inbox afresh at activation. It is static and has no data folder; its one caller, `SpecialistActivations.Act`, has one.
> - `src/Salon.Engine/SpecialistActivations.cs`, `Read`: null checks on what is stored.
> - `src/Salon.Engine/FeedbackStore.cs`: `ReadAll()` (pieces, and the numbers it could not read), `ReadingRepository()`, `Feedback.Number`, `Feedback.At`. Numbers are never given twice, also after a delete.
> - `src/Salon.Engine/RoomReading.cs`, `FeedbackRefusal`: how the named repository is compared, by `RepositoryList.Same` with key and path. A key alone is not enough. `IRepository.MainRootFolder` gives the path.
> - `src/Salon.Engine/SpecialistTurns.cs`, `Say` and `Line`: the turn's words.
>
> **The refusal**
> - One rule for both places: a listener that names `feedback-given` needs `feedback` in `reads`. The message names the listener and says that `reads` must have `feedback`.
> - `feedback-given` is not an intrinsic listener: leave `SpecialistListening.Always` alone.
> - A local edit may outlive a grant that is later narrowed. `HearFeedback` therefore asks the grant in effect whether it reads feedback, as well as whether a rule hears the event. `Rechecked` needs no change for this.
>
> **The mark**
> - The inbox keeps the highest piece number already heard or looked past, as a nullable init property. It is written in the same write as the reason, so a crash gives neither no turn nor two.
> - Activation sets it to the highest number then in the store, counting pieces that cannot be read.
> - Null means an inbox kept by an older build, a fresh one from `Rebaseline`, or a store that could not be read at activation. The first look that can read the store sets it to the highest number there and hears nothing.
> - While an active Specialist cannot hear (its grant does not read feedback, no rule hears the event, or its repository is not the one named), new pieces are looked past: the mark moves on and no reason is kept. Gaining the listener later then does not wake it for old pieces. A Specialist with no grant in effect changes nothing and keeps its mark.
> - Pieces that wait for the 10 or 60 minutes do not move the mark.
>
> **What is heard**
> - Age is the given time minus `Feedback.At`. When the rule is met, all unheard pieces go into one reason, also those younger than 10 minutes, and the mark moves to the highest of them.
> - A piece deleted before it is heard is not named. One edited or whose state changed before then is named once, like any other: the state is not looked at.
> - A piece that cannot be read is not named and gives no reason of its own.
> - A paused Specialist keeps the reasons it has. `SpecialistTurnsDue` skips a paused one, so pieces given during a pause stay above the mark and are heard at the first look after Resume. Where `HearFeedback` is called on a paused one all the same, it keeps the reason, and `Take` withholds it.
>
> **How `HearFeedback` works**
> - Read the store outside the activations' lock. Under `Holding`, judge again by the mark, grant and rules held then, so that two looks at once hear a piece once.
> - Write only when the mark or the reasons change. It runs at every tick of the server for every active Specialist, so ask the cheap questions (grant, rule) before reading pieces, and ask git for nothing beyond what `Holding` and `Look` do. `tests/Salon.Host.Tests/OwnerNewsCountsTests.cs` counts git calls around `SpecialistTurnsDue`.
> - Catch `FeedbackException` in it, leaving the mark as it is. The catch in `OwnerNews.SpecialistTurnsDue` does not list that exception, and an unreadable store must not cost the Specialist its other turns or fail the room's turn. At activation it must not stop the activation.
> - In `SpecialistRoom.TakeTurnAsync` one call before the first `Rescan` is enough. The calls in `first:` and `wakes:` stay as they are, and a piece that comes due during a turn waits for the next look.
>
> **What is kept and said**
> - The piece numbers go on `SpecialistEvent` and `ListenerMatch` as an init list, `[]` by default, copied in `Match`. Add the null check for the stored match beside that of `Changed` in `SpecialistActivations.Read`. A `specialists.json` without the new properties must still load.
> - The turn's line gives the numbers and says that `read_feedback` reads each one. It holds none of the piece's words, kind or place.
>
> **Texts and documents**
> - The event list stands in `src/Salon.Core/Texts/desk.md` (the `listeners` paragraph), in the `assignment` description of the `listeners` tool in `src/Salon.Tools.Mcp/McpToolServer.cs`, and in `docs/salon/manual/server.md`, in the paragraph after the table of a definition's keys that begins "A listener has a `name`". Say in each that `feedback-given` needs `reads` with `feedback`. The list of refusals below that paragraph in `server.md` gains this one.
> - 'What a Specialist hears' in `server.md` gets a point beside "A task it waits on". It says when a piece is heard, that it is heard once, and what is looked past. Its last sentences on `Preview` and rescans hold for the other events; say that feedback is kept by the look for turns and is not in a preview.
> - The concept is `docs/salon/concepts/SAL-CN-19-feedback.md`.
>
> **Tests**
> - Copy the fixture of `tests/Salon.Engine.Tests/SpecialistReadingTests.cs` (`Define` with `reads`, `Activate`, `NameReading`, `Store`, `Room`) and add a `listeners` key to its definition. Its scope is `notes/concepts/**`.
> - Give pieces through a `FeedbackStore` with a clock the test sets, and pass the present time to `HearFeedback`. No test sleeps.
> - For the server's round use `TestEngine.OwnerNews(dataFolder, key, root, sourceControl, time)` and `SpecialistTurnsDue()`, as `tests/Salon.Engine.Tests/PlanRequestOutcomeTests.cs` does. Take and handle the activation's own reason first, or every assertion that a turn is due passes without feedback.
> - `Strip` in `SpecialistReadingTests` shows how to make the record an older build wrote. Use it for the missing mark.
> - Cover also: both edges of the 10 and 60 minute rule; a refusal in a definition and one as a local edit; a local edit left after `reads` is narrowed; a store that cannot be read while another reason waits; the piece's words absent from the turn.
>
> The step's line, as the user approved it: **Feedback wakes a listening Specialist.** `SpecialistListener.Events` gains `feedback-given`, which `desk.md`, the description of the `listeners` tool and `server.md` list with the other events. A listener naming it is refused, in a definition or as a local edit, where the grant does not read `feedback`. A new method, `SpecialistEvents.HearFeedback`, takes the repository's key and the present time, and keeps for an active Specialist of the named repository a reason naming the new pieces, once the newest unheard one is 10 minutes old or the oldest 60. `OwnerNews.SpecialistTurnsDue` and `SpecialistRoom.TakeTurnAsync` call `HearFeedback` before `Rescan`, each with its own clock's time, so that the constructor of `SpecialistEvents` stays as it is. The turn's words (`SpecialistTurns.Say`) name the new pieces by number and do not quote them. Each piece is heard once, an edit or a state change wakes nothing, and nothing given before activation is heard. Friction gives no reason. The step updates `server.md` ("Listeners", "What a Specialist hears") and the concept. Tests pass the time in and catch: a turn for each piece; a piece heard twice or never; a turn that does not name the new pieces; the server's round never hearing a piece; a Specialist without the listener, or of another repository, woken; a paused Specialist losing the reason.
>
> This is step SAL-PL-91r of the plan in docs/salon/plans/SAL-PL-91-feedback-from-the-page.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-6 (high) | passed: **`SAL-PL-91r` is built and ticked: new feedback now wakes a Specialist that listens for it.** The build passes, and so do the selected tests.  **What it does** - **New event:** a listener can name `feedback-given`. It is refused, in a definition or a local edit, unless `reads` has `feedback`. - **When it wakes:** the Specialist hears once the newest unheard piece is 10 minutes old, or the oldest is 60. One reason names all the new pieces by number and quotes none of their words. - **Heard once:** editing a piece or changing its state wakes nothing. - **Never heard:** pieces given before activation, or while the Specialist can't hear. It can't hear if it has no such listener, its `reads` was narrowed, or another repository is the one named to read feedback. - **Pause:** pieces given during a pause are heard after it resumes. - **Documents:** the server manual, the feedback concept, the Desk's text and the `listeners` tool description say this.  **One file outside the plan's list:** I changed `src/Salon.Engine/FeedbackStore.cs`. Activation and the look for turns have no clock to build a feedback store with. I added a read-only way to open the store and ask for its highest piece number, without reading any pieces.  **Limits to know about** - `salon specialist rescan` and its preview don't pick up feedback; only the server's look for turns does. The manual says so. - Where a waiting reason is shown in the Specialist's picture or description, it reads `feedback-given` with no piece numbers. The step didn't ask for them; the turn itself does name them.  **Checks** - The last build passed. - The new tests in `tests/Salon.Engine.Tests/SpecialistFeedbackTests.cs` passed (15 of 15), as did the Specialist tests and the text rule tests. - Tests marked process, slow, live or flaky were not run. - I didn't try it with a running server and a real model. The server's round and the turn were tested with a test clock and a fake provider. | 210576 | 8222c6b1 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-6 (high) | passed: - follow-up: Loading a stored match without `pieces` is untested   tests/Salon.Engine.Tests/SpecialistFeedbackTests.cs:251 strips `feedbackHeard` and `pieces` and asserts that the two counts together are above 0. `Settled()` has already taken and handled the activation's batch, so no reason is stored and `Strip(records, "pieces")` gives 0. The missing mark is therefore tested, but the match an older build wrote is not. By reading, the code is right: `ListenerMatch.Pieces` has the default `[]`, as `Changed` has, and SpecialistDefinitionNewsTests.cs:165 tests that pattern for `changed`. To cover it, strip before the activation's batch is handled and assert each count by itself, or drop `pieces` from this line. - follow-up: Waiting feedback shows no piece numbers to the person   `SpecialistCommands.Describe` (src/Salon.Host/SpecialistCommands.cs:137) and the reasons in src/Salon.Engine/SpecialistPictures.cs:165 word a match from its assignment, task and paths. A waiting feedback reason therefore reads only `feedback-given`. The turn itself names the numbers, and the step asked for no more. The author says this too. - follow-up: One line of the New feedback point is not wrapped   In docs/salon/manual/server.md, 'What a Specialist hears', the line that begins 'it resumes what was given during the pause, and one with no grant in effect loses none.' runs well past the width of the lines around it. It only needs wrapping again. - unverified: Not tried with a started server and a real model   The round (`OwnerNews.SpecialistTurnsDue`) and the turn (`SpecialistRoom.TakeTurnAsync`) are tested in the first tier with a set clock and the fake provider. No run used `salon serve` starting `salon specialist turn`. To check it: name the repository to read feedback, activate a Specialist whose definition has `reads` with `feedback` and a listener for `feedback-given`, let its first turn end, give two pieces on the page and wait 10 minutes after the second. Expect one turn that names both numbers, and no further turn after one of them is edited or marked. | 248686 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `5E01B9C828036F5D`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 11,904 tests passed

## Tool calls

- implement attempt 1: `read_file` 25, `search_files` 19, `build` 2, `test` 4, `plan_step` 1, 2 refused
- review attempt 1: `read_file` 12, `search_files` 8, `test` 1

## Session compressions

- implement attempt 1: 1

## Friction

- refused: implement attempt 1: `read_file` refused 2 times: "No match for after in this file."
- review finding: review attempt 1: passed with findings: "- follow-up: Loading a stored match without `pieces` is untested   tests/Salon.Engine.Tests/SpecialistFeedbackTests.cs:251 strips `feedbackHeard` and `pieces` and asserts that the two counts together are above 0. `Settled()` has already taken and handled the activation's batch, so no reason is stored and `Strip(records, "pieces")` gives 0. The missing mark is therefore tested, but the match an older build wrote is not. By reading, the code is right: `ListenerMatch.Pieces` has the default `[]`, as `Changed` has, and SpecialistDefinitionNewsTests.cs:165 tests that pattern for `changed`. To cover it, strip before the activation's batch is handled and assert each count by itself, or drop `pieces` from this line. - follow-up: Waiting feedback shows no piece numbers to the person   `SpecialistCommands.Describe` (src/Salon.Host/SpecialistCommands.cs:137) and the reasons in src/Salon.Engine/SpecialistPictures.cs:165 word a match from its assignment, task and paths. A waiting feedback reason therefore reads only `feedback-given`. The turn itself names the numbers, and the step asked for no more. The author says this too. - follow-up: One line of the New feedback point is not wrapped   In docs/salon/manual/server.md, 'What a Specialist hears', the line that begins 'it resumes what was given during the pause, and one with no grant in effect loses none.' runs well past the width of the lines around it. It only needs wrapping again. - unverified: Not tried with a started server and a real model   The round (`OwnerNews.SpecialistTurnsDue`) and the turn (`SpecialistRoom.TakeTurnAsync`) are tested in the first tier with a set clock and the fake provider. No run used `salon serve` starting `salon specialist turn`. To check it: name the repository to read feedback, activate a Specialist whose definition has `reads` with `feedback` and a listener for `feedback-given`, let its first turn end, give two pieces on the page and wait 10 minutes after the second. Expect one turn that names both numbers, and no further turn after one of them is edited or marked."

## Files reported changed

- `docs/salon/concepts/SAL-CN-19-feedback.md`
- `docs/salon/manual/server.md`
- `src/Salon.Core/SpecialistInbox.cs`
- `src/Salon.Core/SpecialistListening.cs`
- `src/Salon.Core/Specialists.cs`
- `src/Salon.Core/Texts/desk.md`
- `src/Salon.Engine/FeedbackStore.cs`
- `src/Salon.Engine/OwnerNews.cs`
- `src/Salon.Engine/SpecialistActivations.cs`
- `src/Salon.Engine/SpecialistEvents.cs`
- `src/Salon.Engine/SpecialistRoom.cs`
- `src/Salon.Engine/SpecialistTurns.cs`
- `src/Salon.Tools.Mcp/McpToolServer.cs`
- `tests/Salon.Engine.Tests/SpecialistFeedbackTests.cs`
