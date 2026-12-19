---
task: 20261219-1528-reviewed
address: SAL-TK-616
workflow: reviewed
steps: SAL-PL-52g
stopped: reviewed
started: 2026-12-19T04:28:25Z
ended: 2026-12-19T05:25:17Z
branch: sal/tk-616
base: 4353f22ea6473bfc3071043da7361c2712fb3370
tokens: 1198154
by-model: claude-opus-5-5=313560, claude-sonnet-5-5=571034
budget: 0
---

# Task 20261219-1528-reviewed

## Task

> Put Pause, Resume and Abort on the page. The commands `salon pause|resume|abort <target>` already work; this step gives the page the same moves by the same code. Line numbers are of the plan's branch when this was written. Read first: `docs/salon/concepts/SAL-CN-15-pause.md`, the three commands in `docs/salon/manual/commands.md`, and "Decided" and "The author's choices" in `docs/salon/plans/SAL-PL-52-pause-resume-and-abort.md`.
>
> WHAT IS WANTED
>
> 1. The toolbar of a task, a plan, a repository and a Desk offers Pause, Resume and Abort. Each acts on the node whose toolbar it is, so a Desk's acts on the Desk alone and not on its repository.
> 2. A Specialist's moves offer Abort beside their Pause and Resume.
> 3. The toolbar of a plan that has an owner also offers "Pause owner", "Resume owner" and "Abort owner". "Resume owner" is in the row; the other two are behind the toolbar's menu, where Revert is.
> 4. A plan's step's own toolbar offers none of these acts.
> 5. Resume is the main act of a node with its own pause. On a node held by a parent, Resume is withheld, with a tip naming the parent. This holds also where the node has a pause of its own as well, because the command refuses that resume.
> 6. Abort asks again before it acts, as Decline does. "Abort owner" and a Specialist's Abort ask too.
> 7. Decline stays last and apart.
> 8. Each act does what the command does, with the same refusals and the same lines told to the person.
>
> WHERE IN THE CODE
>
> - `src/Salon.UI/Acts.cs`: the one list of acts. `ActKind` has no Pause or Abort. `For(ActState)` is for tasks and other things, `For(PlanActState)` for plans; `PlanActState.Step` is not null when the toolbar is a step's. `Act.Ends` puts an act last, apart, and asking again: Abort asks again but must not take Decline's place. `Act.InMenu` is Revert only today. Keep the rules of which act is offered here and not in the drawing.
> - `src/Salon.UI/Components/Toolbar.razor`: the drawing. Confirmations are the `role="alertdialog"` blocks near lines 67 (task) and 300 (plan); a withheld act is drawn near 123; the menu near 368; a task's `ActState` is made near 604; presses are sent near 655 (task) and 404 (plan). A withheld act and the menu must work in each kind of toolbar that now needs them.
> - Line 604 offers Resume wherever a task stands `Stopped`, so it offers it on a task that only its plan, Specialist or repository holds. That must be withheld as in 5. A task stopped at a limit or stalled, with no pause, keeps the Resume it has.
> - The toolbars are placed in `World/WorldColumn.razor` (near 199), `Components/TaskDetail.razor`, `Components/PlanCommands.razor` and `World/Widgets/EscalationView.razor`. The last shows one suggested act through `Only`; agents cannot suggest pause or abort, and `Acts.OfSuggestion` stays as it is.
> - What holds a node is already in the views: `PausedBy` and `OwnerPausedBy` in `src/Salon.Core/WorldView.cs`, and `PauseHolds` (`Own`, `Parents`, `Held`, `ResumeRefusal`) in `src/Salon.Core/Pauses.cs`. Use these and work out no second rule in the page.
> - `src/Salon.UI/World/SpecialistOperations.razor` (near 87) draws a Specialist's moves; `ISpecialistCommands` is in `src/Salon.UI/SpecialistControls.cs`.
> - `src/Salon.Host/SpecialistCommands.cs` 159-188 is the pattern for the host: `PauseMovesFactory.For(dataFolder, opened, repository)`, then `Pause`, `ResumeAsync` or `Abort` of `src/Salon.Engine/PauseMoves.cs`, with `Refusal`, `Failed` and `Lines` turned into a `CommandOutcome`. Do the same for the other nodes through one shared piece, not a copy for each. `HostApp.cs` (157, 186) registers the commands; `FreshCommands.cs` reads the feeds again after a task's act, and the page should show the new state after these acts too.
> - `src/Salon.Mock` (`MockWorld.cs`, `MockWorld.Specialists.cs`) implements the page's interfaces for the simulated repository and needs the new acts.
>
> MIND THESE
>
> - `PauseMoves.Abort(node, server)` takes the server's process so that the server is never ended. `src/Salon.Cli/Program.cs:457` passes `ServerLock.Running(_data)`. The page's abort runs inside the server, so it must be given the server's own process.
> - A person's Resume of a task lifts that task's own pause, as `salon resume <task-id>` does; the toolbar sends `Intervention.Resume` for it. A task that the resume of a plan, Specialist or repository starts must keep its own pause: start it as `SpecialistCommands.ResumeAsync` does, through `IPlanCommands.ResumeTaskAsync`.
> - Offer no pause act where the command refuses the node: a finished or archived task, and a plan not approved, finished or declined.
> - A node at a gate or escalated can be paused, and what waits there can still be answered while it is paused. Approve, Retry and the like therefore stay. Each toolbar has at most one main act.
> - A pause of the owner is not a pause of the plan: "Resume owner" and the plan's Resume are told apart by whose pause it is. Where the plan or the repository holds the owner, "Resume owner" is withheld with the parent named.
> - An act that could not do all it was asked is shown as failed, with its lines, such as a process it could not end.
>
> DOCUMENTS
>
> - `docs/salon/styles/layout.md`, section "The toolbar" (145-153), three rules: "A Desk and a repository have one that offers Message" now names Pause, Resume and Abort too; "A plan and its step have the same toolbar" now says that a step's offers no pause acts; "Revert is behind a menu" now names the owner's acts that are there too.
> - `docs/salon/manual/page.md`, near 292-310 and wherever it lists a Specialist's moves: the new acts, when Resume is withheld, and that Abort asks again.
>
> NOT IN THIS STEP
>
> How `PauseMoves.Abort` and `ProcessEnder` end processes, what `salon status` shows, and the commands themselves. If you find a fault there, report it as a finding. Change nothing outside `src/**`, `tests/**`, `docs/salon/concepts/**`, `docs/salon/manual/**`, `docs/salon/styles/layout.md` and `docs/salon/styles/visual.md`.
>
> DONE WHEN
>
> The solution builds, the existing tests pass, and new tests show:
> - the acts and their order for a task, plan, repository and Desk when free, with its own pause, held by a parent, and both; and for a finished node;
> - the tip of a withheld Resume names the parent;
> - a stalled or limit-stopped task without a pause still offers Resume;
> - a plan's step offers no pause act, and a plan without an owner offers no owner's act;
> - "Resume owner" is in the row, and the owner's other two are in the menu;
> - Abort does nothing until it is confirmed, and nothing when cancelled, on the toolbar and for a Specialist;
> - through the host, each act on each kind of node makes the same record as the command, a Desk's act leaves its repository alone, an owner's act leaves its plan alone, an abort never ends the server, and a refusal or a failure reaches the page with its reason;
> - resuming a plan leaves the own pause of one of its tasks in place.
> Say in your account which of these you ran and what you could not test, such as aborting a real agent's turn.
>
> The step's line, as the user approved it: **Pause and Abort on the toolbar.** The toolbar of a task, a plan, a repository and a Desk offers Pause, Resume and Abort, each acting on the node whose toolbar it is, so a Desk's toolbar acts on the Desk alone. A Specialist's moves offer Abort beside their Pause and Resume. The toolbar of a plan that has an owner also offers "Pause owner", "Resume owner" and "Abort owner", with "Resume owner" in the row and the other two behind the toolbar's menu. A plan's step's own toolbar offers none of these acts. Each act does what step SAL-PL-52d's and step SAL-PL-52e's commands do. Resume is the main act of a node with its own pause; on a node held by a parent, Resume is withheld with a tip naming the parent. Abort asks again before it acts, as Decline does. Decline stays last and apart. In the section "The toolbar" of `docs/salon/styles/layout.md` the step changes three rules: "A Desk and a repository have one that offers Message" now names Pause, Resume and Abort too; "A plan and its step have the same toolbar" now says that a step's offers no pause acts; and "Revert is behind a menu" now names the owner's acts too. Changes `src/Salon.UI/Acts.cs`, `Components/Toolbar.razor`, the Specialist's column, `src/Salon.Host` and tests; updates `docs/salon/manual/page.md`.
>
> This is step SAL-PL-52g of the plan in docs/salon/plans/SAL-PL-52-pause-resume-and-abort.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: SAL-PL-52g is built: the page now has Pause, Resume and Abort on tasks, plans, repositories and Desks, the three owner acts on a plan, and Abort on a Specialist. I ticked the step in the plan.  **What changed** - `Acts.cs` decides which act is offered, using the same hold rule as the commands. - The page's acts go through `PauseMoves` in a new shared `Salon.Host/PauseCommands.cs`. An abort from the page never ends the server. - Abort asks again. On a node held by a parent, Resume is withheld and names the parent. - The mock, `layout.md` and `page.md` are updated.  **Tests run** The solution builds. I ran these classes by name, and the 270 tests the filter selected passed. It leaves out the `process`, `slow`, `live` and `flaky` tiers, and I did not run the whole suite.  `PauseActsTests`, `PauseToolbarTests`, `PauseCommandsTests`, `ActsTests`, `ToolbarAskingTests`, `SpecialistOperationsTests`, `SpecialistTests`, `MergeUiTests`, `DeclinedUiTests`, `InterveningUiTests`, `WorldColumnTests`, `PlanColumnTests`, `SpecialistTurnTests`, `HostSourceTests`, `PauseAbortTests`  **Not verified** - I did not try aborting a real agent's turn or driver. - I did not look at the page in a browser. The plan toolbar's "More" menu with several buttons is the thing to check. - Tasks and Specialists have no new test through the host. - The host tests check the pause records, not a side-by-side run of the command. - A failed abort is tested on the page only, with a faked result.  **One limitation:** the lines a pause act reports disappear if you navigate away from that item. While the act runs, its button is disabled but shows no "sent" mark. | 358512 | 61b43d82 |
| check | 1 | driver | failed: check failed: test: 2 tests failed: `Salon.UI.Tests.RepositoryPageTests.A_repository_added_while…` and 1 more | 0 |  |
| implement | 2 | claude-sonnet-5-5 | passed: SAL-PL-52g is built, and the two tests that failed the check now pass. The page offers Pause, Resume and Abort on tasks, plans, repositories and Desks, the three owner acts on a plan with an owner, and Abort on a Specialist.  **What changed** - `src/Salon.UI/Acts.cs` decides which act is offered, by the same hold rule as the commands. - The page's acts go through `PauseMoves` in one shared `src/Salon.Host/PauseCommands.cs`. An abort from the page is given the server's own process, so it never ends the server. - Abort asks again. On a node held by a parent, Resume is withheld and names the parent. - The mock, `layout.md` and `page.md` are updated, and the step is ticked in the plan.  **Why the check failed:** every toolbar was listening to the task feed, which added a listener that two existing tests count. Now only a task's toolbar listens, and the others are redrawn by their parent. A new test shows a pause reaching an open repository toolbar.  **Tests run** - All of `Salon.UI.Tests` passed (3749), leaving out the `process`, `slow`, `live` and `flaky` tiers. The solution builds. - I did not rerun the other test projects. This attempt changed only `Toolbar.razor` and UI tests, and `Salon.Host.Tests` passed in the failed check.  **Looked at in the browser:** in the mock, pausing a plan makes Resume the main act and withholds "Resume owner". The "More" menu opens with Revert, "Pause owner" and "Abort owner". It works, but the open menu makes the row of acts ragged.  **Not verified** - I did not abort a real agent's turn or driver. - I did not look at the Abort confirmation or a Specialist's moves in the browser. - Tasks and Specialists have no new test through the host. - The host tests check the pause records, not a side-by-side run of the command. - A failed abort is tested on the page only, with a faked result.  **Limitations:** the lines a pause act reports disappear if you move to another item. While an act runs, its button is disabled but shows no "sent" mark. | 95166 | 068c6cf7 |
| check | 2 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | failed: - to fix: "Task … is paused." stays after the task is resumed   src/Salon.UI/Components/Toolbar.razor. `_told`, the banner a pause act leaves, is cleared only in PauseActAsync and when the toolbar's node changes. A task's Resume is not a pause act (IsPauseAct(Resume, task) is false), so PressAsync sends it through InterveneAsync and clears only `_message`. Seen with `look`, view quiet-task, on the task's page: press Pause, then Resume. The badge then says Running and the toolbar offers Pause and Abort, but the green banner still says "Task 20261125-0858-reviewed is paused." It stays until another node is shown. A failed abort's red banner would stay in the same way. Clear `_told` when any other act of the toolbar is sent, at least a task's Resume, and add a test that pauses and then resumes a task on the toolbar and finds no line saying it is paused. - to fix: No host test for a task's or a Specialist's pause acts   The task asks for tests that, through the host, each act on each kind of node makes the same record as the command. PauseCommandsTests.Kinds holds only Repository, Desk, Plan and Owner. Pause and Abort of a task, and the new SpecialistCommands.AbortAsync, have no host test; the author says so too. These are the branches that differ: a task goes through Resolve and its refusal of a finished task, and a Specialist's pause is kept in its activation and not in pauses.json. Add both, with a finished task refused in the command's words. The simulated repository is enough for them. - to fix: No test that a finished node is offered no pause act   The task's list asks for the acts of a finished node. PauseActsTests and PauseToolbarTests have none. The rule is in Toolbar.razor, in State (`Finished: false, GivenUp: false`, not archived) and PlanPaused (`Unapproved`, `Declined`, `Finished`), and no new test reaches either condition: the one plan rendered there runs. Render the toolbar with IPauseCommands registered for a finished task, an archived task, and a plan that is finished, declined or not approved, and assert that Pause, Resume and Abort are absent. - to fix: Three host tests do not reach what they are named for   tests/Salon.Host.Tests/PauseCommandsTests.cs. (1) An_abort_from_the_page_spares_the_server calls PauseMoves.AbortInServer itself. If PauseCommands.AbortAsync called Abort(node) with no server, the test would still pass. Make the abort through PauseCommands, with a PauseMovesFactory that holds the recording ender. (2) Resuming_a_plan_leaves_the_own_pause_of_one_of_its_tasks_in_place pauses a task "one" that does not exist, with `turns: null`. The resume finds no task, so the callback to IPlanCommands.ResumeTaskAsync never runs. Use a real paused task of the plan, beside one with no pause of its own, and assert which is asked to go on and that the own pause stays. (3) No host test covers a failure: the failed move in PauseToolbarTests is a made-up CommandOutcome. With an ender that leaves a process running, assert that PauseCommands.AbortAsync answers Done false with the line that names the process. - follow-up: The `paused` scene cannot show "Resume owner"   In the mock's `paused` scene DEM-PL-2 is badged "Owner paused", but its toolbar offers only Add budget, Pause, Abort and Decline. The toolbar takes a plan to have an owner only where Message is given, and the scene's plans are not made ones that may be talked to. The real DeskFeed makes every live approved plan one that may be, so I read this as a fault of the scene only. Making the scene's plans ones that may be talked to would let the owner's acts be looked at in the state they are for. - unverified: Aborting a real agent's turn or driver from the page   I ran no abort against a live agent, driver or server. I read that PauseCommands.AbortAsync goes through AbortInServer, which passes Environment.ProcessId as the process to spare. In the browser I saw the Desk's Abort question, but not a Specialist's Abort dialog. I ran the selected first-tier tests of the new and nearby classes, which passed, and no process-tier test. | 327610 |  |
| implement | 3 | claude-sonnet-5-5 | passed: SAL-PL-52g is built, and the four review findings from last time are fixed. The solution builds and the selected tests pass.  **What the step does** - The page offers Pause, Resume and Abort on tasks, plans, repositories and Desks. A plan with an owner also gets the three owner acts, and a Specialist gets Abort. - `src/Salon.UI/Acts.cs` decides which act is offered, using the same hold rule as the commands. - The page's acts go through `PauseMoves`, mostly via the shared `src/Salon.Host/PauseCommands.cs`. A task's Resume is the one it already had. - Abort asks again, and an abort from the page never ends the server. On a node held by a parent, Resume is withheld and names the parent. - The mock, `layout.md` and `page.md` are updated, and the step is ticked in the plan.  **Fixed after review** - "Task … is paused." no longer stays after a resume. Any other act on the toolbar now clears a pause act's message. - Through the host, there are now tests for a task's pause and abort, the refusal of a finished task, and a Specialist's pause, resume and abort. - New toolbar tests check that finished, given-up and archived tasks, and finished, declined or unapproved plans, get no pause act. - The three weak host tests now reach what they are named for:   - The server-sparing test aborts through `PauseCommands`.   - The plan-resume test uses two real paused tasks and checks that only the one without its own pause is asked to go on.   - A new test covers a process that cannot be ended.  I also added a `SimulatedPauseMovesFactory` test helper, and an `Archived` list to the UI tests' `FakeFeed`.  **Tests run** I ran the new and nearby first-tier classes by name, including `TestTierTests` and `RealUseTests`, and all passed. I did not run the whole suite or any process-tier test.  **Not verified** - I did not abort a real agent's turn, driver or server; the abort tests use a stand-in that ends nothing. - I did not look at a Specialist's Abort dialog in the browser. - The host tests check the pause records, not a side-by-side run of the command.  **Left undone** - In the mock's `paused` scene, DEM-PL-2 shows "Owner paused" but its toolbar has no "Resume owner". The scene's plans are not ones that can be messaged, so this is a fault in the scene only.  **Limitations** - A pause act's message also disappears if you move to another item. - While a pause act runs, its button is disabled but shows no "sent" mark. - With the "More" menu open, the row of acts looks ragged. | 117356 | 097bdf38 |
| check | 3 | driver | passed: checks passed | 0 |  |
| review | 2 | claude-opus-5-5 | passed: - unverified: Aborting a live agent, driver or server from the page   No abort was run against a real process, and no process-tier test was run. Read in code: PauseCommands.AbortAsync goes through PauseMoves.AbortInServer, which passes Environment.ProcessId as the process to spare. The host test now makes the abort through PauseCommands and sees that process among those spared, with a stand-in that ends nothing. - follow-up: The `paused` scene still cannot show "Resume owner"   Looked at again: in the mock's `paused` scene DEM-PL-2 is badged "Owner paused", but its toolbar offers only Add budget, Pause, Abort and Decline. The toolbar takes a plan to have an owner only where Message is given, and the scene's plans cannot be messaged. The act is covered by PauseActsTests only. Making the scene's plans ones that may be talked to would let the owner's acts be seen in the state they are for. - follow-up: The mock resumes a task that is still pausing   In the `quiet-task` scene, Pause then Resume on the running task succeeds at once in MockWorld.InterveneAsync. The toolbar then says "Resumed" and hides Pause, Abort and Decline until the task next changes, because SentMoves.Standing(TaskView) does not include the pause. On the real server this was read, not run: Driver.ResumeAsync takes the task's lock first, so a task still driven is refused with the reason, as the command refuses it, and a task already recorded as Paused changes its outcome on resume, which clears the mark. The mock could refuse the resume while the task is driven, so that the scene shows what a person would meet. | 299510 |  |

## Texts that judged

- review attempt 2: role `32AC211DC710CBE4`, templates `D4F095A6AA41A8ED`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 1: 2 tests failed: `Salon.UI.Tests.RepositoryPageTests.A_repository_added_while…` and 1 more. It was run twice: Salon.UI.Tests.RepositoryPageTests.A_repository_added_while_its_page_is_open_shows_and_a_disposed_page_stops_listening_the_page_alone_while_there_is_no_repository_and_with_its_frame_once_there_is, Salon.UI.Tests.TasksPageTests.A_change_in_the_feed_shows_without_a_reload_and_a_disposed_page_stops_listening alone did not pass when run again.
- check attempt 2: `build` exited 0: passed
- check attempt 2: `test` exited 0: 9,066 tests passed
- check attempt 3: `build` exited 0: passed
- check attempt 3: `test` exited 0: 9,077 tests passed

## Tool calls

- implement attempt 1: `read_file` 52, `search_files` 33, `build` 3, `test` 1, `plan_step` 1, 2 refused
- implement attempt 2: `search_files` 19, `read_file` 16, `test` 2, `build` 1, `look` 6, 3 refused
- review attempt 1: `read_file` 26, `build` 1, `search_files` 22, `test` 1, `look` 8, 3 refused
- implement attempt 3: `read_file` 11, `list_files` 1, `search_files` 12, `test` 2, `build` 1, 2 refused
- review attempt 2: `read_file` 26, `test` 1, `search_files` 15, `build` 1, `look` 7, 6 refused

## Session compressions

- implement attempt 1: 1

## Loops

- check back to implement, iteration 1
- review back to implement, iteration 1

## Budget

- stopped at the budget of plan SAL-PL-52: 10201346 of 10177247 weighted tokens

## Brought up to date

- 4353f22e on sal/pl-52 merged into its work as 3190f47e, and its base from there

## What the human did

- had the task go on after it stopped at the repository's limit, a Specialist's cap or its plan's budget

## Friction

- refused: implement attempt 1: `read_file` refused once: "Give a path listed by list_files."
- refused: implement attempt 1: `search_files` refused once: "Give up to 16 terms, before and after from 0 to 20, a positive limit and up to 200 characters for include."
- refused: implement attempt 2: `search_files` refused 2 times: "Give up to 16 terms, before and after from 0 to 20, a positive limit and up to 200 characters for include."
- refused: implement attempt 2: `read_file` refused once: "Choose part (optionally whole), line with lines, or after or offset with count."
- refused: review attempt 1: `read_file` refused 2 times: "This file has 5 part(s). Give part from 1."
- refused: review attempt 1: `search_files` refused once: "Give up to 16 terms, before and after from 0 to 20, a positive limit and up to 200 characters for include."
- stopped: stopped at the budget of plan SAL-PL-52
- waited: the budget stop stood 11 min until it was acted on
- refused: implement attempt 3: `search_files` refused 2 times: "Give up to 16 terms, before and after from 0 to 20, a positive limit and up to 200 characters for include."
- refused: review attempt 2: `read_file` refused 4 times: "Choose part (optionally whole), line with lines, or after or offset with count."
- waited: 11 min in all to start or for the machine's resources
- refused: review attempt 2: `search_files` refused 2 times: "Give up to 16 terms, before and after from 0 to 20, a positive limit and up to 200 characters for include."
- review finding: review attempt 2: passed with findings: "- unverified: Aborting a live agent, driver or server from the page   No abort was run against a real process, and no process-tier test was run. Read in code: PauseCommands.AbortAsync goes through PauseMoves.AbortInServer, which passes Environment.ProcessId as the process to spare. The host test now makes the abort through PauseCommands and sees that process among those spared, with a stand-in that ends nothing. - follow-up: The `paused` scene still cannot show "Resume owner"   Looked at again: in the mock's `paused` scene DEM-PL-2 is badged "Owner paused", but its toolbar offers only Add budget, Pause, Abort and Decline. The toolbar takes a plan to have an owner only where Message is given, and the scene's plans cannot be messaged. The act is covered by PauseActsTests only. Making the scene's plans ones that may be talked to would let the owner's acts be seen in the state they are for. - follow-up: The mock resumes a task that is still pausing   In the `quiet-task` scene, Pause then Resume on the running task succeeds at once in MockWorld.InterveneAsync. The toolbar then says "Resumed" and hides Pause, Abort and Decline until the task next changes, because SentMoves.Standing(TaskView) does not include the pause. On the real server this was read, not run: Driver.ResumeAsync takes the task's lock first, so a task still driven is refused with the reason, as the command refuses it, and a task already recorded as Paused changes its outcome on resume, which clears the mark. The mock could refuse the resume while the task is driven, so that the scene shows what a person would meet."

## Files reported changed

- `docs/salon/manual/page.md`
- `docs/salon/styles/layout.md`
- `src/Salon.Cli/Program.cs`
- `src/Salon.Engine/PauseMoves.cs`
- `src/Salon.Host/HostApp.cs`
- `src/Salon.Host/PauseCommands.cs`
- `src/Salon.Host/SpecialistCommands.cs`
- `src/Salon.Mock/MockWorld.Pauses.cs`
- `src/Salon.Mock/MockWorld.Specialists.cs`
- `src/Salon.Mock/MockWorld.cs`
- `src/Salon.UI/Acts.cs`
- `src/Salon.UI/Components/Toolbar.razor`
- `src/Salon.UI/IPauseCommands.cs`
- `src/Salon.UI/OptionalParts.cs`
- `src/Salon.UI/SpecialistControls.cs`
- `src/Salon.UI/World/SpecialistOperations.razor`
- `src/Salon.UI/World/WorldColumn.razor`
- `tests/Salon.Engine.Tests/TestEngine.cs`
- `tests/Salon.Host.Tests/PauseCommandsTests.cs`
- `tests/Salon.UI.Tests/PauseToolbarTests.cs`
- `tests/Salon.UI.Tests/RepositoryTests.cs`
- `tests/Salon.UI.Tests/Samples.cs`
- `tests/Salon.UI.Tests/SpecialistOperationsTests.cs`
- `tests/Salon.UI.Tests/SpecialistTests.cs`
