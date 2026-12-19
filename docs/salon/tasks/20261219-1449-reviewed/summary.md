---
task: 20261219-1449-reviewed
address: SAL-TK-615
workflow: reviewed
steps: SAL-PL-52k
stopped: reviewed
started: 2026-12-19T03:49:20Z
ended: 2026-12-19T04:22:01Z
branch: sal/tk-615
base: c491a933e537835b72767151fb927f78b2ade988
tokens: 779497
by-model: claude-opus-5-5=205565, claude-sonnet-5-5=368367
budget: 0
---

# Task 20261219-1449-reviewed

## Task

> This is plan SAL-PL-52: pause, resume and abort. Read the plan first: `docs/salon/plans/SAL-PL-52-pause-resume-and-abort.md`, especially "The author's choices", which says what holds what, and when a node shows "Paused" and when "Pausing". The concept is `docs/salon/concepts/SAL-CN-15-pause.md`. The page already shows the paused state. This step mends the places where it says something untrue of a held plan.
>
> Where the code is:
> - `src/Salon.Core/WorldView.cs`: `Pauses.Mark` and `Marked` (near lines 484 to 577) set Paused and Pausing on the nodes; `SpecialistNode` (near line 271) does so for a Specialist.
> - `src/Salon.Core/PlanView.cs`: `PlanStepState`, `StateOf` and `StateOfSplit` (near lines 465 to 502).
> - `src/Salon.UI/Components/PlanCommands.razor`: the plan's column; line 13 takes `plan.Doing` as it is.
> - `src/Salon.Host/DeskFeed.cs` (near line 797) and `FolderTaskFeed.cs`: the feeds.
> - `src/Salon.UI/Layout/MainLayout.razor` (line 28): the banner for a pauses file that cannot be read.
> - `src/Salon.UI/Plane/PlaneOwner.razor`: the owner's mark and its tip.
>
> What is wanted:
>
> 1. **No other wait in a held plan's column.** `Marked` clears the plan node's `Wait` under a pause, but the column still shows `plan.Doing`, so it can say that a paused plan waits for a free place. Under a pause, show no other wait as what the plan is doing. Checks that still run stay shown, since a pause lets them finish. Where the plan stopped on something the person has to see, such as a check that failed, that stays shown too. Add no sentence to the view.
>
> 2. **A plan's step.** A step whose every unfinished task is paused shows Paused and not Running. While one of them still runs to its safe point, the step shows Pausing. This holds for a step with parts too, and wherever a step's state is drawn: the plane, the list and the column. A step is not a node that can be paused, so it offers no act and is not said to have a pause of its own. A step whose task waits on the person still shows that.
>
> 3. **An open turn makes its parents Pausing.** `Mark` counts only running tasks, and for a plan its checks. A repository or plan held by a pause must also show Pausing while a turn of an agent under it still runs:
>    - under a repository: its Desk, its plans' owners and its Specialists;
>    - under a plan: its owner.
>
>    A Desk or owner paused on its own marks no parent: its plan and its repository are not shown as paused or pausing for that. Agents' turns are known in the feeds and not in `Mark`, so find the place where both are known, and keep the rule itself in `Salon.Core`.
>
> 4. **Tests of what was judged only by reading:** the banner for a pauses file that cannot be read, drawn, with its reason; and the tip of a paused owner's mark, with its text.
>
> 5. **Docs.** In `docs/salon/styles/visual.md`, the rule that lists a variable for each state (near line 11) names `--paused` too. Update `docs/salon/manual/page.md`.
>
> State is told by colour and icon, as `docs/salon/styles/layout.md` says. Let the `paused` scene of `src/Salon.Mock/Scenes.cs` show a held plan that has something in `Doing`, a step Paused and a step Pausing.
>
> Out of scope: the acts and the toolbar (`src/Salon.UI/Acts.cs`, `Components/Toolbar.razor`), which are step SAL-PL-52g; and `src/Salon.Cli`, `PauseMoves.cs`, `PlanBranches.cs`, `PlanScheduler.cs` and `src/Salon.Host/SpecialistCommands.cs`, which step SAL-PL-52j is changing at the same time.
>
> Done when the solution builds, all existing tests pass, the `paused` scene renders, and new tests show each of points 1 to 4, including:
> - checks still running under a paused plan still shown;
> - a step with one paused task and one still running shown as Pausing, and as Paused once both are paused;
> - a paused repository shown as Pausing while its Desk, an owner or a Specialist has a turn open, and Paused after;
> - an owner or a Desk paused on its own, with a turn open, marking neither its plan nor its repository.
>
> The step's line, as the user approved it: **Page tells a held plan's state truly.** The column of a plan held by a pause names no other wait, such as a free place, as what the plan is doing. A step of a plan whose every unfinished task is paused shows Paused and not Running, and shows Pausing while one of them still runs to its safe point. A repository or plan held by a pause shows Pausing while a turn of an agent under it still runs, as it does for a task; the turn of an owner or a Desk paused on its own marks no parent. Tests cover these, the banner for a pauses file that cannot be read, and the tip of a paused owner's mark. `docs/salon/styles/visual.md` names the `--paused` colour among the states. Changes `src/Salon.Core`'s views, `src/Salon.UI`, the feeds of `src/Salon.Host`, `src/Salon.Mock` and tests; updates `docs/salon/manual/page.md`.
>
> This is step SAL-PL-52k of the plan in docs/salon/plans/SAL-PL-52-pause-resume-and-abort.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: I've finished `SAL-PL-52k` and ticked it. The solution builds, the full test run with the check's filter passed, and I looked at the `paused` scene on the plane and in the list.  **Done** 1. **Held plan's column:** it no longer names another wait, such as a free place. Checks under way and what the plan stopped on stay. If the owner is also at the usage limit, the failure stays and the limit wait goes. 2. **Plan steps:** a step or part under way whose unfinished tasks are all paused shows Paused, or Pausing while one still runs. It isn't said to have a pause of its own, and waits on you still show. 3. **Open turns:** a held repository or plan shows Pausing while an agent under it has a turn open. A Desk or owner paused on its own marks no parent. The rule is in `Salon.Core` (`WorldView.PausingOverTurns`), and `DeskFeed` calls it. 4. **Tests:** added for points 1–3, the unreadable-pauses banner and the paused owner's tip. 5. **Docs and scene:** updated `visual.md`, the manual and the `paused` scene.  **Added beyond the task** - A held plan's steps and parts no longer show "Next", "No free place" and the like, because a held plan starts nothing.  **Not verified** - **Turns through `DeskFeed`:** I tested it with an open Desk turn only. Owner and Specialist turns are tested in the Core rule, not through the feed. - **Checks in a paused column:** the Core rule that keeps them is tested, but I didn't see them drawn. The `paused` scene has no checks under way.  **Left alone:** the mock's added Desk is never marked paused; no current scene needs it. I didn't touch the files that belong to `SAL-PL-52g` or `SAL-PL-52j`. | 286023 | c584cad9 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | failed: - to fix: Held plan's column still names its next steps   `PlanDoing.UnderPause()` (src/Salon.Core/PlanDoing.cs) returns `this` unchanged for a check under way and for a Stopped line, so its `Next` list stays. `PlanActivity.Of` fills that list through `Starting(...)` for checks after a merge or after main moved, and for "Budget used up" and "Plan's branch is checked out". `PlanDoingLine.razor` (lines 35-48) then draws a "Next" field with the letter and title of each step. So the column of a paused plan whose checks still run says that step b is next, though the pause starts nothing. This contradicts the change itself: docs/salon/manual/page.md now says of a paused plan "no step of it is shown as next", and WorldView.cs clears `Next` on the steps' nodes because "A held plan starts nothing, so no step of it is next". Clear `Next` in `UnderPause()` on what it keeps. `Gate` may stay for a landing's own checks, where it names the gate being checked; decide whether a gate that is merely next should go too. Extend `A_paused_plan_keeps_its_checks_and_what_it_stopped_on_and_says_no_other_wait` with a plan that has a ready step while its check runs: the check stays and `Next` is empty. - unverified: Running checks in a paused column were not seen drawn   The `paused` scene has no check under way, and no test renders `PlanCommands` with `Held` true and a check or a failure in `Doing`. The only test of what is kept calls `UnderPause()` directly, and its check is one that still awaits its turn (`AwaitsTurn = true`). I confirmed by reading that a begun check takes the same branch. - unverified: Owner and Specialist turns not tested through DeskFeed   `DeskFeed.World` gathers the open turns of Desks, owners and Specialists. Only the Desk's is tested through the feed, in PauseFeedTests. The owner's and the Specialist's are tested in `WorldView.PausingOverTurns` with ids given by hand. By reading, the Specialist's id is made by the same function as its node's. | 223032 |  |
| implement | 2 | claude-sonnet-5-5 | passed: `SAL-PL-52k` is done, including the fix the review asked for, and it stays ticked in the plan. The solution builds and the tests I selected pass. I did not run the whole suite.  **Done** 1. **Held plan's column:** it names no other wait, such as a free place, and no next step. Checks under way and what the plan stopped on stay. A landing's own check still names its gate, but a gate that is only next is dropped (`PlanDoing.UnderPause`). 2. **Plan steps:** a step or part under way whose unfinished tasks are all paused shows Paused, or Pausing while one still runs. It isn't said to have a pause of its own, and waits on you still show. A held plan's steps and parts also no longer show "Next", "No free place" and the like. 3. **Open turns:** a held repository or plan shows Pausing while an agent under it has a turn open. A Desk or owner paused on its own marks no parent. The rule is in `Salon.Core` (`WorldView.PausingOverTurns`), and `DeskFeed` calls it. 4. **Tests:** they cover points 1–3, the banner for a pauses file that cannot be read, and the paused owner's tip. 5. **Docs and scene:** `visual.md`, the page manual and the `paused` scene are updated.  **Since the review** - The column no longer lists next steps while a paused plan's checks run. - The `paused` scene's held plan now has a check under way, in place of the "free place" wait. I looked at it in the list and on the plane: the column shows the check and no "Next". - My earlier column test in `PausedSceneTests` passed without testing anything, because the column never drew the plan's status line. It now does, and checks that the running check is shown and the next step isn't. Hiding the free-place wait is tested in `Salon.Core`.  **Not verified** - **Turns through `DeskFeed`:** only an open Desk turn is tested through the feed. Owner and Specialist turns are tested in the Core rule.  **Left alone:** the mock's added Desk is never marked paused, as no current scene needs it. I didn't touch the files that belong to `SAL-PL-52g` or `SAL-PL-52j`. | 82344 | ac277a86 |
| check | 2 | driver | passed: checks passed | 0 |  |
| review | 2 | claude-opus-5-5 | passed: - follow-up: Held plan with a check awaiting its turn shows Paused   Where a plan's begun run of checks waits for another run of the same check, `PlanActivity.Of` gives `PlanDoingKind.Waiting`, so `WorldNode.Checking` is false (src/Salon.Core/WorldView.cs:402) and `Pauses.Mark` shows the held plan as Paused. By reading `PlanBranches.RunChecksAsync`, the run has already begun and I saw nothing in its loop that looks at a pause, so the check would still run. The column meanwhile says "Waiting its turn" with the check's name, because `PlanDoing.UnderPause` keeps any line with a `Check`. Pausing would be truer for the node. The `Checking` rule is older than this step, and the step's line does not name this case. - unverified: Owner and Specialist turns not tested through DeskFeed   `DeskFeed.World` gathers the open turns of Desks, owners and Specialists. Only a Desk's is tested through the feed (PauseFeedTests). The owner's and the Specialist's are tested in `WorldView.PausingOverTurns` with ids given by hand. By reading, the Specialist's id comes from the same function as its node's, and an owner is keyed by its plan's node id, as the rule expects. - unverified: A part's Paused badge was not seen drawn   The `paused` scene has no split step, and no test renders the parts list of WorldColumn.razor:620 with `Pause` set. `PauseViewTests` tests the value given to the part; I checked the badge's markup by reading only. | 188098 |  |

## Texts that judged

- review attempt 2: role `32AC211DC710CBE4`, templates `9AAA0C8087A4A285`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 8,967 tests passed
- check attempt 2: `build` exited 0: passed
- check attempt 2: `test` exited 0: 8,967 tests passed

## Tool calls

- implement attempt 1: `read_file` 34, `search_files` 39, `build` 2, `test` 4, `look` 1, `plan_step` 1, 3 refused
- review attempt 1: `read_file` 14, `build` 1, `search_files` 10, `look` 1, `test` 1
- implement attempt 2: `read_file` 12, `search_files` 16, `build` 1, `test` 3, `look` 1, `report` 2
- review attempt 2: `read_file` 14, `build` 1, `search_files` 9, `test` 1, `look` 1

## Session compressions

- implement attempt 1: 1

## Loops

- review back to implement, iteration 1

## Brought up to date

- c491a933 on sal/pl-52 merged into its work as b5096a5f, and its base from there

## Friction

- refused: implement attempt 1: `read_file` refused 3 times: "Choose part (optionally whole), line with lines, or after or offset with count."
- waited: 9 min in all to start or for the machine's resources
- review finding: review attempt 2: passed with findings: "- follow-up: Held plan with a check awaiting its turn shows Paused   Where a plan's begun run of checks waits for another run of the same check, `PlanActivity.Of` gives `PlanDoingKind.Waiting`, so `WorldNode.Checking` is false (src/Salon.Core/WorldView.cs:402) and `Pauses.Mark` shows the held plan as Paused. By reading `PlanBranches.RunChecksAsync`, the run has already begun and I saw nothing in its loop that looks at a pause, so the check would still run. The column meanwhile says "Waiting its turn" with the check's name, because `PlanDoing.UnderPause` keeps any line with a `Check`. Pausing would be truer for the node. The `Checking` rule is older than this step, and the step's line does not name this case. - unverified: Owner and Specialist turns not tested through DeskFeed   `DeskFeed.World` gathers the open turns of Desks, owners and Specialists. Only a Desk's is tested through the feed (PauseFeedTests). The owner's and the Specialist's are tested in `WorldView.PausingOverTurns` with ids given by hand. By reading, the Specialist's id comes from the same function as its node's, and an owner is keyed by its plan's node id, as the rule expects. - unverified: A part's Paused badge was not seen drawn   The `paused` scene has no split step, and no test renders the parts list of WorldColumn.razor:620 with `Pause` set. `PauseViewTests` tests the value given to the part; I checked the badge's markup by reading only."

## Files reported changed

- `docs/salon/manual/page.md`
- `docs/salon/styles/visual.md`
- `src/Salon.Core/PlanDoing.cs`
- `src/Salon.Core/PlanView.cs`
- `src/Salon.Core/WorldView.cs`
- `src/Salon.Host/DeskFeed.cs`
- `src/Salon.Mock/Scenes.cs`
- `src/Salon.UI/Components/PlanCommands.razor`
- `src/Salon.UI/World/WorldColumn.razor`
- `tests/Salon.Core.Tests/PauseViewTests.cs`
- `tests/Salon.Core.Tests/PlanActivityTests.cs`
- `tests/Salon.Host.Tests/PauseFeedTests.cs`
- `tests/Salon.UI.Tests/MainLayoutTests.cs`
- `tests/Salon.UI.Tests/PausedSceneTests.cs`
