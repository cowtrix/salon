---
task: 20261219-1639-reviewed
address: SAL-TK-620
workflow: reviewed
steps: SAL-PL-52p
stopped: reviewed
started: 2026-12-19T05:39:08Z
ended: 2026-12-19T06:02:55Z
branch: sal/tk-620
base: 45e131d7a33f0f4d4204666c8ae1407d9b195fba
tokens: 856092
by-model: claude-opus-5-5=246957, claude-sonnet-5-5=362178
budget: 0
---

# Task 20261219-1639-reviewed

## Task

> Salon can pause a repository, Specialist, plan, task, Desk or plan's owner. The page and `salon status` show held work as Paused, or Pausing while its work still runs to a safe point. Two faults remain in how they read this. Both were found by reading the code and have not been reproduced: write a failing test for each first. Line numbers are of the plan's branch when this was written. Read first: `docs/salon/concepts/SAL-CN-15-pause.md` and the remarks on `IPauses` in `src/Salon.Engine/Pauses.cs`.
>
> 1. A DAMAGED `specialists.json` STOPS THE READING
>
> Wanted:
> - Where `specialists.json` in salon's data folder cannot be read, the page and `salon status` go on showing every repository, task and plan, and tell the reason as they do for a `pauses.json` that cannot be read.
> - `IPauses.Look` then fails in the one way its remarks promise, with a `SalonSetupException`.
> - Reading the pauses for the page or for `salon status` creates no lock and writes nothing, also where a task names a Specialist.
>
> Today:
> - `PauseFile.Look` (`Pauses.cs:136`) asks `SpecialistActivations.Look` for a Specialist's pause. That goes through `Under` (`src/Salon.Engine/SpecialistActivations.cs:202`), which makes the data folder, takes `specialists.lock` for itself alone, waiting up to 10 seconds, may rewrite `specialists.json`, and throws `SpecialistActivationException`.
> - `FolderTaskFeed.ReadPauses` (`src/Salon.Host/FolderTaskFeed.cs:70`) calls `Look` for each Specialist that a task names, and its `catch` does not name that exception. It leaves `Refresh` (248) before the new snapshot is made, so nothing new is shown of any repository.
> - `StatusCommand.ReadHere` (`src/Salon.Cli/StatusCommand.cs:94`) uses the same feed and meets the same exception.
>
> Mind:
> - The file is replaced whole (`QueueFiles.Replace`), so it can be read without the lock, as `PauseFile.Read` reads its own. The answer whether a Specialist is paused must stay the one that `Standing` gives today.
> - Damage is never read as "nothing is paused". Whatever starts work or gives turns goes on holding it, with the reason.
> - `ReadPauses` sets what it read all at once, so a fault with the Specialists also loses what `pauses.json` says. Keep showing the pauses that could be read: on the first reading, as in `salon status`, there is no earlier one to fall back on.
> - Follow the same damage through what else the page reads, such as `src/Salon.Engine/SpecialistPictures.cs:18` and the part of `src/Salon.Host/DeskFeed.cs` that asks for it, so that the page really goes on.
> - Look at each caller of `IPauses.Look` before you change which exception it throws. The commands that change a Specialist keep their lock and their own exception.
>
> 2. A TURN WHOSE PROCESS HAS DIED
>
> Wanted: such a turn no longer keeps a held repository, plan, Desk, owner or Specialist Pausing. It shows Paused, on the page and in `salon status` alike.
>
> Today a turn counts as open while its conversation has `OpenTurn`, whether or not a process still gives it. Under a pause no new turn comes to close it, so Pausing stays. It is used in:
> - `src/Salon.Host/OpenTurns.cs`, `Of` and `Marked`, which the page and `salon status` share;
> - `DeskFeed.Shown` (798), for the Desk's own state;
> - `src/Salon.Engine/SpecialistPictures.cs:90`, `Turning`, for a Specialist;
> - `src/Salon.UI/Plane/PlaneOwner.razor:7`, which draws a paused owner as Pausing from `Running`; `Plane.razor` gives it `Answering`, set at `DeskFeed.cs:477`.
>
> `TaskLock.Driver(folder)` tells whether a process holds a conversation's folder; `src/Salon.Engine/PauseMoves.cs` uses it for turns. It only reads. `TaskLock.DriverGone` takes the lock for a moment, so do not use it for this. Put the rule in one place.
>
> Mind:
> - `DeskFeed.World` is kept until one of its parts is replaced, and a process that dies writes no file. See to it that the page shows Paused at a later reading without anything else happening.
> - A turn that a process still gives goes on showing Pausing.
> - What an agent that no pause holds shows for a dead turn is not this step's, nor is how such a turn is taken up again after Resume. `OpenTurn` itself keeps its meaning for those.
>
> NOT IN THIS STEP
>
> A line in a conversation's log that cannot be understood, how pause, resume and abort work, and the toolbar. If you find a fault there, report it as a finding. Another task of the plan may be changing `PauseMoves.cs`, `ProcessEnder.cs`, `ProcessIdentity.cs`, `BrowserProcess.cs` and the abort part of `docs/salon/manual/commands.md` at the same time: leave those alone. Change nothing outside `src/**`, `tests/**`, `docs/salon/concepts/**`, `docs/salon/manual/**`, `docs/salon/styles/layout.md` and `docs/salon/styles/visual.md`.
>
> DOCUMENTS
>
> `docs/salon/manual/commands.md` (what `salon status` says) and `docs/salon/manual/page.md`: a damaged `specialists.json`, and that only a turn a process still gives counts as running.
>
> DONE WHEN
>
> The solution builds, the existing tests pass, and new tests show:
> - with a task that names a Specialist and a damaged `specialists.json`: the feed goes on giving new tasks, plans and states of that repository and of a second one, and gives the reason; once the file is mended the reason goes;
> - `salon status` in the same state prints the tasks and plans, the pauses that `pauses.json` holds, and the reason, with the exit code it has for an unreadable `pauses.json`;
> - `IPauses.Look` throws `SalonSetupException` for it, and a task under that Specialist is still held and not started;
> - a reading by the feed and by `salon status`, with a task that names a Specialist, leaves the data folder as it was: no lock file made, no file written;
> - a held repository, plan, Desk, owner and Specialist with an open turn: Pausing while its process lives, Paused once it is gone, the same on the page and, for those it shows, in `salon status`;
> - the page's change from Pausing to Paused when only the process has gone.
> Existing tests are beside these: `PausesTests.cs`, `StatusPauseTests.cs` and `SpecialistActivationsTests.cs` in `tests/Salon.Engine.Tests`, `PauseFeedTests.cs` in `tests/Salon.Host.Tests`, `PauseViewTests.cs` in `tests/Salon.Core.Tests`. Say in your account whether each fault could be reproduced, which tests ran, and what you could not test.
>
> The step's line, as the user approved it: **Damaged files, dead turns under pauses.** Where `specialists.json` cannot be read, the page and `salon status` go on showing every repository, task and plan, and tell the reason as they do for a pauses file that cannot be read. The look at a pause then fails in the one way that `IPauses` promises. Reading the pauses for the page or for `salon status` creates no lock and writes nothing, also where a task names a Specialist. A turn whose process has died no longer keeps a held repository, plan, Desk, owner or Specialist Pausing: it shows Paused, on the page and in `salon status` alike. Tests cover each, among them a second repository that is still read while `specialists.json` is damaged. Changes `src/Salon.Engine`, `src/Salon.Host`, what `src/Salon.Cli/StatusCommand.cs` shares with them, and tests; updates `docs/salon/manual/commands.md` and `docs/salon/manual/page.md`.
>
> This is step SAL-PL-52p of the plan in docs/salon/plans/SAL-PL-52-pause-resume-and-abort.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: Both faults are fixed and `SAL-PL-52p` is ticked. The solution builds and the tests I ran pass.  **Reproduced first:** both faults failed in new tests before the fix. - **Damaged `specialists.json`:** the wrong exception was thrown, the feed stopped reading, `salon status` left out the pauses, and reading created a file in the data folder. - **Dead turn:** a held repository, Desk, owner or Specialist stayed Pausing.  **What changed** - **Damaged file:** reading a Specialist's pause now takes no lock and writes nothing. The page and `salon status` go on showing tasks, plans and the pauses in `pauses.json`, and give the reason, also where no task names a Specialist. - **Dead turn:** one rule, `ConversationHost.Abandoned`, decides whether any process still gives a turn. A held agent whose turn is dead now shows Paused, including the owner's mark on the plane. - **Interface:** `IPauses` has a new method, `PausedSpecialists`. - **Documents:** I updated `commands.md`, `page.md`, one line of `server.md` and the pause concept (`SAL-CN-15`).  **Tests run:** only the first-tier classes for the areas touched, by name. These included the pause, status, Desk, owner, Specialist and tier-check tests. I did not run the whole suite.  **Not verified** - A dead process was simulated by releasing the turn's lock; I did not kill a real one. - I did not look at the page in a browser. - No test runs a driver to show a task under a damaged Specialist is not started. The tests show only that it is held, with the reason.  **Left undone (in the report as follow-ups)** - While `specialists.json` is damaged, the page shows the Specialists it last read, or none if the server started that way. A stale one could stay Pausing until the file is mended. - The Specialist panel still says "Taking a turn" for a dead turn, and the chat and command bar still treat it as answering. | 315307 | 65f0d820 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | failed: - to fix: No test that the held task is not started   DONE WHEN asks for a test that, with a damaged specialists.json, a task under that Specialist is still held and not started. PausesTests.Damaged_activations_are_a_setup_error_and_still_hold_a_delegated_task shows only that PauseChecks.On answers with a hold and its reason; nothing is asked to start. The author's report says this is left out and gives no reason. From reading PlanRunner (PausedTask -> PauseChecks.OnTask) and Driver.PausedBy, the task is not started, so this is a missing test, not a fault seen in the code. Add one beside PauseHoldTests.A_pauses_file_that_cannot_be_read_stops_new_work, which does the same for pauses.json and asserts _commands.Made is empty: damage specialists.json, use the existing Task(id, plan, specialist, events) helper for a delegated task, and assert that no command was made and that the hold gives the file's reason. - follow-up: Page and status can differ while the file is damaged   While specialists.json is damaged, DeskFeed.RefreshSpecialists keeps the Specialist pictures last read. A Specialist turn that dies meanwhile therefore keeps that Specialist, and a held repository, Pausing on the page until the file is mended, while salon status reads the folders and says Paused. A server started with the file already damaged has no pictures, so the page may say Paused where status says Pausing. It needs both faults at once, and page.md tells of the last-read pictures. Found by reading, not reproduced. - follow-up: A dead turn still shows as answering elsewhere   The Specialist panel's 'Taking a turn', the chat and the command bar still read Picture.Turning and Answering, which do not ask whether the turn's process lives. The step asked only about Pausing; the author reported this too. - follow-up: Damaged pauses.json hides Specialists' pauses at first   In the other direction from this step's fault: where pauses.json is the damaged file, Recorded throws first in FolderTaskFeed.ReadPauses, so a first reading does not show Specialists' pauses that could be read. - unverified: A process really killed in mid-turn   The tests make a dead turn by releasing the lock, which also deletes the owner file. None leaves an owner file that names a dead process, and I ran no process-tier test. - unverified: The page in a browser and the Plane.razor wiring   I took no pictures. Abandoned is tested in the feed and in PlaneOwner, but no test goes through Plane.razor, which passes it between them; I checked that only by reading. | 359974 |  |
| implement | 2 | claude-sonnet-5-5 | passed: Both faults are fixed and `SAL-PL-52p` is ticked. This attempt adds the one test the review asked for. The solution builds and the tests I ran pass.  **Reproduced first:** both faults failed in new tests before the fix. - **Damaged `specialists.json`:** the wrong exception was thrown, the feed stopped reading, `salon status` left out the pauses, and reading created a file in the data folder. - **Dead turn:** a held repository, Desk, owner or Specialist stayed Pausing.  **What changed** - **Damaged file:** reading a Specialist's pause now takes no lock and writes nothing. The page and `salon status` go on showing tasks, plans and the pauses in `pauses.json`, and give the reason, also where no task names a Specialist. - **Dead turn:** one rule, `ConversationHost.Abandoned`, decides whether any process still gives a turn. A held agent whose turn is dead now shows Paused, including the owner's mark on the plane. - **Interface:** `IPauses` has a new method, `PausedSpecialists`. - **Documents:** I updated `commands.md`, `page.md`, one line of `server.md` and the pause concept (`SAL-CN-15`). - **Added for the review:** with a damaged `specialists.json`, the server does not resume a stalled task that a Specialist delegated, and the hold names the file. Once the file is removed, the server resumes it. The test is in `PauseHoldTests`.  **Tests run:** first-tier tests only, by class name, not the whole suite. - **This attempt:** the pause, status, feed, view, Specialist-activation and tier-check classes. - **Previous attempt:** also the Desk, owner and Specialist tests for the areas touched.  **Not verified** - A dead turn was simulated by releasing its lock; I did not kill a real process. - I did not look at the page in a browser, and no test goes through `Plane.razor`.  **Left undone (in the report as follow-ups)** - While `specialists.json` is damaged, the page shows the Specialists it last read, or none if the server started that way. So the page and `salon status` can disagree about a turn that dies in the meantime. - The Specialist panel still says "Taking a turn" for a dead turn, and the chat and command bar still treat it as answering. - Where `pauses.json` is the damaged file, a first reading does not show the Specialists' pauses, though they could be read. | 46871 | 3a6cb412 |
| check | 2 | driver | passed: checks passed | 0 |  |
| review | 2 | claude-opus-5-5 | passed: - follow-up: Page and status can differ while the file is damaged   While specialists.json is damaged, DeskFeed.RefreshSpecialists keeps the Specialist pictures last read. A Specialist turn that dies meanwhile keeps that Specialist, and a held repository, Pausing on the page until the file is mended, while salon status says Paused. A server started with the file already damaged has no pictures, so the page may say Paused where status says Pausing. It needs both faults at once, and page.md says the Specialists shown are those last read. Found by reading, not reproduced. - follow-up: A dead turn still shows as answering elsewhere   The Specialist panel's 'Taking a turn', the chat and the command bar still go by Picture.Turning and Conversation.Answering, which do not ask whether the turn's process lives. The step asked only about Pausing. The author reports this too. - follow-up: Damaged pauses.json hides Specialists' pauses at first   In FolderTaskFeed.ReadPauses, Recorded throws before PausedSpecialists is asked. Where pauses.json is the damaged file, a first reading, as in salon status, does not show the Specialists' pauses that could be read. The step asked only for the other direction. - unverified: A process really killed in mid-turn   The tests make a dead turn by releasing the lock. None leaves an owner file that names a dead process; by reading, TaskLock.Driver answers null for that too, through ProcessIdentity.IsAlive. I ran no process-tier test. - unverified: Plane.razor passing Abandoned to the owner's mark   Abandoned is tested in the feed's Conversation and in PlaneOwner, but no test goes through Plane.razor, which passes it between them. I checked that line only by reading and took no pictures. | 133940 |  |

## Texts that judged

- review attempt 2: role `32AC211DC710CBE4`, templates `D4F095A6AA41A8ED`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 9,118 tests passed
- check attempt 2: `build` exited 0: passed
- check attempt 2: `test` exited 0: 9,119 tests passed

## Tool calls

- implement attempt 1: `read_file` 55, `search_files` 44, `build` 6, `test` 7, `plan_step` 1, 3 refused
- review attempt 1: `read_file` 17, `search_files` 17, `test` 2
- implement attempt 2: `search_files` 6, `read_file` 4, `test` 3, `build` 1
- review attempt 2: `read_file` 14, `test` 1, `search_files` 5

## Session compressions

- implement attempt 1: 1
- review attempt 1: 1

## Loops

- review back to implement, iteration 1

## Friction

- refused: implement attempt 1: `search_files` refused 2 times: "Give up to 16 terms, before and after from 0 to 20, a positive limit and up to 200 characters for include."
- refused: implement attempt 1: `read_file` refused once: "Choose part (optionally whole), line with lines, or after or offset with count."
- review finding: review attempt 2: passed with findings: "- follow-up: Page and status can differ while the file is damaged   While specialists.json is damaged, DeskFeed.RefreshSpecialists keeps the Specialist pictures last read. A Specialist turn that dies meanwhile keeps that Specialist, and a held repository, Pausing on the page until the file is mended, while salon status says Paused. A server started with the file already damaged has no pictures, so the page may say Paused where status says Pausing. It needs both faults at once, and page.md says the Specialists shown are those last read. Found by reading, not reproduced. - follow-up: A dead turn still shows as answering elsewhere   The Specialist panel's 'Taking a turn', the chat and the command bar still go by Picture.Turning and Conversation.Answering, which do not ask whether the turn's process lives. The step asked only about Pausing. The author reports this too. - follow-up: Damaged pauses.json hides Specialists' pauses at first   In FolderTaskFeed.ReadPauses, Recorded throws before PausedSpecialists is asked. Where pauses.json is the damaged file, a first reading, as in salon status, does not show the Specialists' pauses that could be read. The step asked only for the other direction. - unverified: A process really killed in mid-turn   The tests make a dead turn by releasing the lock. None leaves an owner file that names a dead process; by reading, TaskLock.Driver answers null for that too, through ProcessIdentity.IsAlive. I ran no process-tier test. - unverified: Plane.razor passing Abandoned to the owner's mark   Abandoned is tested in the feed's Conversation and in PlaneOwner, but no test goes through Plane.razor, which passes it between them. I checked that line only by reading and took no pictures."

## Files reported changed

- `docs/salon/concepts/SAL-CN-15-pause.md`
- `docs/salon/manual/commands.md`
- `docs/salon/manual/page.md`
- `docs/salon/manual/server.md`
- `src/Salon.Core/SpecialistPicture.cs`
- `src/Salon.Core/WorldView.cs`
- `src/Salon.Engine/ConversationHost.cs`
- `src/Salon.Engine/Pauses.cs`
- `src/Salon.Engine/SpecialistActivations.cs`
- `src/Salon.Engine/SpecialistPictures.cs`
- `src/Salon.Host/DeskFeed.cs`
- `src/Salon.Host/FolderTaskFeed.cs`
- `src/Salon.Host/OpenTurns.cs`
- `src/Salon.UI/IWorldFeed.cs`
- `src/Salon.UI/Plane/Plane.razor`
- `src/Salon.UI/Plane/PlaneOwner.razor`
- `tests/Salon.Engine.Tests/InMemoryPauses.cs`
- `tests/Salon.Engine.Tests/PausesTests.cs`
- `tests/Salon.Engine.Tests/StatusPauseTests.cs`
- `tests/Salon.Host.Tests/PauseFeedTests.cs`
- `tests/Salon.Host.Tests/PauseHoldTests.cs`
- `tests/Salon.UI.Tests/PersistentMarkTests.cs`
