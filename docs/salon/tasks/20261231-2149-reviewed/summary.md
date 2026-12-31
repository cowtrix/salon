---
task: 20261231-2149-reviewed
address: SAL-TK-1241
workflow: reviewed
steps: SAL-PL-102j
stopped: reviewed
started: 2026-12-31T10:49:39Z
ended: 2026-12-31T12:19:07Z
branch: sal/tk-1241
base: ff2c045499a9a2d584fbbba1ebdfd8f5be631712
tokens: 1179638
by-model: claude-opus-5-6=312082, claude-sonnet-5-6=555474
budget: 0
---

# Task 20261231-2149-reviewed

## Task

> The parts this step joins are already on the branch: `ApprovalSummary`, `PictureGrid`, and the diff file that a landing writes. The work is to choose the right tasks, read them whole, and draw the result without a second copy of what `ApprovalSummaryView` and `ChangeView` do.
>
> ## Which tasks
>
> Work this out in the engine and hand it over through the feed, not in the component.
>
> - `src/Salon.Engine/GateQuoting.cs`: `TasksOf` gives the tasks of one step: merged, neither dropped nor discarded, and those its ticks name. Reuse it. `Unlisted` shows the loop over a gate's steps and the exceptions to catch.
> - `PlanDocument.WaitsOn` in `src/Salon.Core/Plans.cs` is not enough by itself, in two ways. For the plan's last gate it gives every step salon is to see done, those of earlier gates included. For any other gate it gives only the steps written after `after`, not the steps those wait on, though their work lands too.
> - Settled: the landing's tasks are those `TasksOf` gives for the steps the gate waits on, directly or through other steps, without what an earlier gate landed. `PlanTask.Landed` in `src/Salon.Core/PlanRun.cs` marks a task that was merged when the last landing was merged. A task that only a tick names is not in the log's tasks, so that mark does not cover it: one whose tick the document already had at `PlanState.Holds`, the commit the landing's diff starts from, has landed.
> - A task that mends the branch belongs to no step and is not shown.
>
> Test both ways: the last gate of a plan with an earlier landed gate shows none of that gate's tasks, and a gate written after one step also shows the task of the step before it.
>
> ## Reading them
>
> - `src/Salon.Core/ApprovalSummary.cs`: `ApprovalSummary.Of` needs the whole task. A listed one that has ended is stripped of its texts and pictures, so take each through `ITaskFeed.WholeAsync`. Null is the task that "cannot be read": name its step and say so, and draw the others.
> - `src/Salon.UI/ITaskFeed.cs`: `ChangeSizeAsync` and `PlanAsync` show how a method is added with a default body that gives null, so that other feeds need no change. Do the same for what is new.
> - `src/Salon.Host/FolderTaskFeed.cs`: `ChangeSizeAsync` and `PlanAsync` show how a read is run off the caller and kept quiet when it fails.
>
> ## The size and the diff
>
> - `src/Salon.Engine/PlanLandings.cs`: `DiffOf` names the file and `WriteDiff` writes it. `WriteDiff` can fail, so the file may be missing. The landing then says that its size cannot be read, and everything else in it stands.
> - The file is named after the gate and not the commit. Answer only for the landing that the log now has at that gate.
> - Count with `ChangeSize.Of` (`src/Salon.Core/ChangedFile.cs`) on the whole text, then cut. `TaskArchive.Change` has the cut and its wording, and `TaskArchive.Size` counts from the whole; use the same wording.
> - `src/Salon.UI/Components/ChangeView.razor` reads a task's change and draws it in one component. Take the drawing out (the file tree, `pre.diff`, the "Wrap lines" box and its stored choice) so that a task and a landing use the same one. A task's change must look and behave as it does now. Its heading has a fixed id, which must not appear twice on a page.
>
> ## The section
>
> - `src/Salon.UI/Components/PlanCommands.razor`: the section is `plan-landing`. It is drawn for the plan and for the gate's step, and with `Moves` null; what is new shows in all three. Everything it shows today stays.
> - `src/Salon.UI/Components/ApprovalSummaryView.razor` is the pattern. `Shown` maps a chosen picture to what `PictureGrid` draws, with its caption, its step and whether the work changed since; the findings list has its kinds and `LongText`; `_wanted` keeps a late answer from being drawn for another task. Share the mapping and the findings instead of copying them. Guard the landing's reads in the same way, by repository, plan, gate and commit.
> - A part with nothing in it draws no heading.
> - "Unsettled" is what `ApprovalSummary.Unsettled` gives. Do not make a second rule for it.
>
> ## The record version
>
> `src/Salon.Core/TaskRecord.cs` says beside `CurrentVersion` when it is raised. `tests/Salon.Engine.Tests/TaskRecordTests.cs` compares against the constant.
>
> ## Documents and the mock
>
> - `docs/salon/concepts/SAL-CN-10-gate.md`: the heading must be exactly "What a landing shows", because the next gate quotes it by that name. Say there which tasks count as the landing's.
> - `docs/salon/manual/page.md`: the bullet "A gate shows what to read." describes the landing's section.
> - `src/Salon.Mock/Scenes.cs`: the scene that calls `world.Keeps` with `MadeUpPicture.Screen` has chosen pictures, one of them removed, and findings from an author and a reviewer. The scene `gate-asks` has a gate with quotations, choices and owner's findings. The new scene needs both kinds, from tasks of at least two steps. `src/Salon.Mock/MockWorld.cs`: `ChangeSizeAsync` and `Diff` show how the mock answers for a task.
>
> ## Tests to follow
>
> - `tests/Salon.UI.Tests/PlanColumnTests.cs`: `A_gate_shows_each_quotation_under_what_it_is_quoted_from` draws a landing on the plan and on its step.
> - `tests/Salon.UI.Tests/ColumnOrderTests.cs`: `ColumnOrder.Holds` checks that nothing that waits on the person is in a fold or after a figure. Hold the new scene to it, and assert the order inside the section as well.
> - `tests/Salon.Engine.Tests/ReadingTests.cs`: `A_long_change_is_cut_and_says_how_much_went` is the test to copy for the long diff. Show that lines past the cut are counted.
> - `tests/Salon.Host.Tests/FolderTaskFeedGitTests.cs` shows how a `FolderTaskFeed` is built in a test. It is on real git for a reason that its own comment gives; use the simulated repository where the new test has no such reason.
>
> In your last message, which the next gate quotes to the person, say what a landing now shows and in what order, which tasks count as the landing's, what is shown when a task or the diff cannot be read, and what you saw in the scene at each width and in light and dark.
>
> The step's line, as the user approved it: **A plan's gate shows what it lacks.** A landing in `PlanCommands.razor` gains three things beside what SAL-CN-10 gives. First, the pictures that the landing's tasks chose, grouped by step address, drawn with `PictureGrid`. Second, what the reviews and last reports of those tasks left unsettled, in a preview naming the step. Third, the size of the landing and its diff. A new method of `ITaskFeed`, answered by `FolderTaskFeed` and `MockWorld`, reads the file at `PlanLandings.DiffOf`, counts the size from the whole file, and gives the text cut at `TaskArchive.ChangeLimit`, saying how much was cut; the text is drawn as `ChangeView` draws a diff. The two rules of `docs/salon/styles/layout.md`, "The right-hand column", that bear on the landing are kept: the column goes from "what waits on the person" to "figures and findings" to "what is folded away", and "What waits on the person is never folded behind the figures". All three additions stand inside the landing section, which is what waits on the person, above the check results and every figure. The order in the section is: the gate's text, the quotations, the chosen pictures, the owner's findings, what the reviews left unsettled, the carried checks and the checks left out, and last the size, which opens the diff and is the one new thing folded. "The right-hand column" gains a line that says what a landing holds in that order. The landing's tasks are those `GateQuoting` takes as the gate's. Reuse `ApprovalSummary` for each task rather than gathering again. A task that cannot be read is said to be so. `TaskRecord.CurrentVersion` in `src/Salon.Core/TaskRecord.cs` is raised by one, because this plan added `RewrittenDocument`, `Shown` and `BaseCommit` to `TaskView` and its attempts while the repository's branch had already used version 4, so a `record.json` written without them is made again from the log. `docs/salon/concepts/SAL-CN-10-gate.md` gains a section "What a landing shows". `page.md` says the same. A mock scene holds a gate with pictures; look at the scene in light and dark, at desktop and phone width. Tests cover a gate with pictures and catch: a task of an earlier gate shown again, a missing diff file that breaks the landing, and a diff longer than `ChangeLimit` counted from the cut text.
>
> This is step SAL-PL-102j of the plan in docs/salon/plans/SAL-PL-102-approval-summaries-and-kept-looks.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-6 (high) | passed: A gate's landing now also shows the pictures its tasks chose, what their reviews and last reports left unsettled, and its size, which opens the diff. The build passes, and so does the test selection I ran, which skips the process, slow, live and flaky tests. Step j of the plan is ticked.  **What a landing shows, on the plan and on the gate's step, in this order:** 1. The gate's text. 2. The quotations. 3. **Pictures**, grouped by step address. 4. The owner's findings. 5. **Unsettled**, with a count. Each item names the step address and the task's step. 6. The carried, skipped and left-out checks. 7. **Diff**, with files and lines added and removed. It is the only new part that is folded.  A part with nothing in it has no heading.  **Which tasks count:** the merged tasks of every step the gate waits on, directly or through other steps, including tasks that only a tick names. Tasks an earlier gate already landed are left out. A task that mends the branch belongs to no step, so it is not shown.  **When something cannot be read:** - **One task:** the landing says "DEM-PL-1a: task DEM-TK-99 cannot be read" (step and task) and shows the others. - **The plan or its log:** it says "The tasks cannot be read". - **The diff file:** it says "Size cannot be read" and everything else stays. It says the same when an approved landing has moved to a newer commit after taking in the repository's branch, because the diff file is of the earlier one.  **The scene `landing-shows`:** - **Desktop and phone, light and dark:** the order was as above, with pictures under DEM-PL-1a and DEM-PL-1i, one shown as "This picture is no longer kept." Then came the owner's finding, three unsettled items and a diff of 2 files, +4 −1. - **Diff:** it opened to "Wrap lines", the file tree and the coloured lines. - **Phone:** nothing ran off the side. - **Checks:** the scene has no carried or left-out checks, so I did not see where they sit.  **Other changes to know about:** - The diff drawing, the findings list and the size wording are now shared with a task's view. - A landing's old diff file is now deleted before the new one is written, so a failed write cannot leave the earlier one in its place. - I changed one assertion in `PlanColumnTests`: its test feed reads neither tasks nor diff, so the landing now shows the two "cannot be read" lines. - Task records are at version 5.  **Not verified or left for later:** - The two new reads in `FolderTaskFeed` have no test and were not tried against a real repository's page. The engine code they call is tested. - The diff file is named after the gate, not the commit. A page that reads it at the wrong moment could say "Size cannot be read", or briefly get an earlier landing's diff and keep it. Naming the file by commit would fix both, and I suggest that as a follow-up. | 467088 | 9107ab51 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-6 (high) | failed: - to fix: FolderTaskFeed's two landing reads have no test   src/Salon.Host/FolderTaskFeed.cs:295-303: no test calls `LandingTasksAsync` or `LandingDiffAsync` on the real feed. A search of tests/ for both names finds nothing, and your result says they were neither tested nor tried. LandingShowsTests stops at the engine and LandingWorkTests uses a made-up feed. Both methods have a null default on `ITaskFeed` and the feed's own are wrapped in `Quietly`, so a wrong repository lookup, plan id or source control would show only as "cannot be read" on every real landing, with all tests passing.      The task's tests to follow name FolderTaskFeedGitTests for building the feed, on the simulated repository where there is no reason for real git. tests/Salon.Engine.Tests/RecordedReplyTests.cs:79-89 already builds a `FolderTaskFeed` on the simulated repository and asks it for a plan. Add a test that brings a plan to a shown gate that way and asks the feed for both: the tasks with their step addresses, and the diff with its size. Also ask for a commit that is not the landing's and expect null for the diff. - follow-up: A landing's diff file is named by gate, not by commit   PlanLandings.WriteDiff deletes the gate's old file and writes the new one only after `GateShown` is in the log (PlanBranches.cs about 485-494, PlanRechecks.cs about 351-355, OwnerNews.cs ShowGates). If the server ends between the two, or the delete fails, the file of the gate's earlier landing stays. `ReadDiff` compares only the landing with the log's, so it would give the earlier diff and size for the new commit, where SAL-CN-10 says the size cannot be read. LandingWork then keeps that answer, since it is not null. Found by reading, not brought about. Naming the file by gate and commit, or deleting it before the append, would close it. No test covers the delete either. - follow-up: No test holds the checks' place in a landing's order   The order test in LandingWorkTests uses the scene `landing-shows`, which has no carried or left-out check, so nothing asserts that they stand between the unsettled findings and the size. They do now: the page of the scene `landing-skipped` shows them right above "Diff 1 file". A carried check in the scene, or a second order assertion on `landing-skipped`, would hold it. | 373298 |  |
| implement | 2 | claude-sonnet-5-6 (high) | passed: A gate's landing now also shows the pictures its tasks chose, what their reviews and last reports left unsettled, and its size, which opens the diff. The build passes, and so does the test selection I ran, which leaves out the process, slow, live and flaky tests. Step j of the plan is ticked, and every file I changed is one the plan lists for it.  **What the review asked for:** a new test now asks a `FolderTaskFeed` on the simulated repository for a shown landing's tasks and diff. It checks the step address and the size, and that another commit gets no diff. The simulated repository's diff is not in git's format, so the test writes a git-format diff over the file.  **What a landing shows, on the plan and on the gate's step, in this order:** 1. The gate's text. 2. The quotations. 3. **Pictures**, grouped by step address. 4. The owner's findings. 5. **Unsettled**, with a count. Each item names the step address and the task's step. 6. The carried, skipped and left-out checks. 7. **Diff**, with files and lines added and removed. It is the only new part that is folded.  A part with nothing in it has no heading.  **Which tasks count:** the merged tasks of every step the gate waits on, directly or through other steps, including tasks that only a tick names. Tasks an earlier gate already landed are left out. A task that mends the branch belongs to no step, so it is not shown.  **When something cannot be read:** - **One task:** the landing names the step and task, for example "DEM-PL-1a: task DEM-TK-99 cannot be read", and shows the others. - **The plan or its log:** it says "The tasks cannot be read". - **The diff:** it says "Size cannot be read" and everything else stays. It also says this when the diff file was written for an earlier commit.  **The scene `landing-shows`, at desktop and phone width, light and dark:** - **Order:** as above, with one picture shown as "This picture is no longer kept", then the owner's finding, three unsettled items and the checks. - **Diff line:** "2 files · +4 −1" was below the checks on desktop in both themes, and on phone in light. It was below the bottom of my phone picture in dark. - **Open diff:** on phone in light it showed "Wrap lines" and the file tree. Before I added the checks to the scene, I had opened it in all four combinations. - **Layout:** nothing ran off the side on a phone.  **Changes beyond the step's line:** - **Stale diffs:** `WriteDiff` now records the commit in `landing-<gate>.commit`, and a landing reads the diff only if it matches. Without this, an interrupted write could show an earlier landing's diff as the current one. - **Shared drawing:** a task's view and a landing now use the same code for the diff, the findings list and the size wording. - **Test and scene:** one assertion in `PlanColumnTests` now expects the two "cannot be read" lines, because its test feed reads neither. The mock scene gained carried, skipped and left-out checks, so a test covers where they sit. - **Records:** task records are at version 5.  **Not verified or left for later:** - No landing made with real git has been read on a page. The looks were at the mock. - A landing already waiting when this build is installed will say "Size cannot be read" until its gate is shown again. - A page that asks before the diff is written says the same until the landing section is redrawn. | 88386 | b20c8440 |
| check | 2 | driver | passed: checks passed | 0 |  |
| review | 2 | claude-opus-5-6 (high) | passed: - unverified: No landing written by real git has been read on a page   LandingShowsTests asks a FolderTaskFeed on the simulated repository, whose diff is not in git's form, so the test lays a git-form diff over the file. The looks were at the mock. After this build is installed, open a plan at its next gate that is shown by the new build. Expect Pictures and Unsettled from that gate's merged tasks only, and `Diff` with the same files and lines as `git diff --shortstat <the commit the plan's branch last took from its base> <the landing's commit>`. A gate already shown by the older build is expected to say "Size cannot be read", because it has no `landing-<gate>.commit` file. - follow-up: An approved landing loses its size after a taking in   Found by reading, not brought about. When salon takes the repository's branch into the plan's branch while an approval stands, `PlanState` clears `Landing` and keeps the landing in `Approving` at the new commit (src/Salon.Core/PlanRun.cs, `BranchTookIn`). `PlanState.DisplayedAt` still shows it. `GateQuoting.LandingTasks` accepts `Approving`, so its tasks are shown. `PlanLandings.ReadDiff` and `WriteDiff` accept only `Landing`, so the section says "Size cannot be read" until the landing merges. SAL-CN-10 allows this, and the person has already approved, so nothing wrong is shown. Writing the diff again for the approved landing at its new commit would keep the size there. | 250866 |  |

## Texts that judged

- review attempt 2: role `32AC211DC710CBE4`, templates `2335C7A7A982841B`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 13,491 tests passed
- check attempt 2: `build` exited 0: passed
- check attempt 2: `test` exited 0: 13,492 tests passed

## Tool calls

- implement attempt 1: `read_file` 57, `search_files` 72, `list_files` 1, `build` 3, `look` 4, `test` 6, `plan_step` 1, 2 refused
- review attempt 1: `read_file` 21, `build` 1, `search_files` 16, `test` 1, `look` 4, 2 refused
- implement attempt 2: `read_file` 8, `search_files` 14, `test` 4, `build` 1, `look` 8, 1 refused
- review attempt 2: `read_file` 17, `build` 1, `test` 2, `search_files` 14, `look` 4, 1 refused

## Session compressions

- implement attempt 1: 2
- review attempt 1: 1

## Loops

- review back to implement, iteration 1

## Friction

- refused: implement attempt 1: `read_file` refused once: "Give a path listed by list_files."
- refused: implement attempt 1: `search_files` refused once: "Give limit as a whole number of 1 or more."
- waited: 39 min in all to start or for the machine's resources
- compressed: implement attempt 1: session compressed 2 times; tokens before each: 164763, 168545
- refused: review attempt 1: `read_file` refused 2 times: "This file has 5 part(s). Give part from 1."
- refused: implement attempt 2: `edit_file` refused once: "Give text that occurs exactly once in this file."
- refused: review attempt 2: `read_file` refused once: "No match for after in this file."
- review finding: review attempt 2: passed with findings: "- unverified: No landing written by real git has been read on a page   LandingShowsTests asks a FolderTaskFeed on the simulated repository, whose diff is not in git's form, so the test lays a git-form diff over the file. The looks were at the mock. After this build is installed, open a plan at its next gate that is shown by the new build. Expect Pictures and Unsettled from that gate's merged tasks only, and `Diff` with the same files and lines as `git diff --shortstat <the commit the plan's branch last took from its base> <the landing's commit>`. A gate already shown by the older build is expected to say "Size cannot be read", because it has no `landing-<gate>.commit` file. - follow-up: An approved landing loses its size after a taking in   Found by reading, not brought about. When salon takes the repository's branch into the plan's branch while an approval stands, `PlanState` clears `Landing` and keeps the landing in `Approving` at the new commit (src/Salon.Core/PlanRun.cs, `BranchTookIn`). `PlanState.DisplayedAt` still shows it. `GateQuoting.LandingTasks` accepts `Approving`, so its tasks are shown. `PlanLandings.ReadDiff` and `WriteDiff` accept only `Landing`, so the section says "Size cannot be read" until the landing merges. SAL-CN-10 allows this, and the person has already approved, so nothing wrong is shown. Writing the diff again for the approved landing at its new commit would keep the size there."

## Files reported changed

- `docs/salon/concepts/SAL-CN-10-gate.md`
- `docs/salon/manual/page.md`
- `docs/salon/styles/layout.md`
- `src/Salon.Core/PlanView.cs`
- `src/Salon.Core/TaskRecord.cs`
- `src/Salon.Engine/GateQuoting.cs`
- `src/Salon.Engine/PlanLandings.cs`
- `src/Salon.Engine/TaskArchive.cs`
- `src/Salon.Host/FolderTaskFeed.cs`
- `src/Salon.Mock/MockWorld.cs`
- `src/Salon.Mock/Scenes.cs`
- `src/Salon.UI/Components/ApprovalSummaryView.razor`
- `src/Salon.UI/Components/ChangeView.razor`
- `src/Salon.UI/Components/DiffView.razor`
- `src/Salon.UI/Components/FindingList.razor`
- `src/Salon.UI/Components/LandingWork.razor`
- `src/Salon.UI/Components/PlanCommands.razor`
- `src/Salon.UI/Components/SizeSaid.razor`
- `src/Salon.UI/ITaskFeed.cs`
- `src/Salon.UI/Looks.cs`
- `src/Salon.UI/wwwroot/salon.css`
- `tests/Salon.Engine.Tests/LandingShowsTests.cs`
- `tests/Salon.UI.Tests/ColumnOrderTests.cs`
- `tests/Salon.UI.Tests/LandingWorkTests.cs`
- `tests/Salon.UI.Tests/PlanColumnTests.cs`
