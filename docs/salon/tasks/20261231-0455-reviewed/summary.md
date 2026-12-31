---
task: 20261231-0455-reviewed
address: SAL-TK-1183
workflow: reviewed
steps: SAL-PL-101e
stopped: reviewed
started: 2026-12-30T17:55:55Z
ended: 2026-12-30T18:34:11Z
branch: sal/tk-1183
base: bdff5c45d4c86a05f618ce08e278ef6f70c9ccbe
tokens: 1086765
by-model: claude-opus-5-6=296222, claude-sonnet-5-6=494321
budget: 0
---

# Task 20261231-0455-reviewed

## Task

> The source control side is on the branch: this step gives it the libraries and calls it. In `docs/salon/plans/SAL-PL-101-submodule-consumer-branches.md`, under "The author's choices", read "One source control for every opening", "A mirror that cannot set a library branch stops nothing", "The page gains nothing to show a library branch that was not set", "`move_submodule` reads the listed library" and "A repository that has not opted in starts the same git calls".
>
> START HERE
> - `src/Salon.SourceControl.Abstractions/ISourceControl.cs`: `WithLibraries` and `SetLibraryBranches`, whose comments are the contract. `SubmoduleLibraries`, `SubmoduleLibrary` and `LibraryBranchNotSet` are in `Types.cs` beside it.
> - `src/Salon.Engine/SharedSubmodules.cs`: `Resolve`, the resolver.
> - `src/Salon.Engine/ReadingRepository.cs`: `RepositoryReader`, an existing `ISourceControl` over another. The pattern for the members that only pass through.
> - `src/Salon.Cli/Composition.cs`: `Register`, which registers `GitSourceControl` as `ISourceControl`.
> - `src/Salon.Engine/Driver.cs`: `StartAsync` (it already refuses an unresolved setting), `MergeBack`, `RecordMergedOfNoPlan` (every merge of a task of no plan is recorded there), and `TaskResult`.
> - `src/Salon.Engine/PlanLandings.cs`: `Landed`, `Land`, `Finished`. `src/Salon.Engine/PlanSquashes.cs`: `Finish`.
> - What prints: `Report(TaskResult)` in `src/Salon.Cli/Program.cs`, `Decide` in `src/Salon.Cli/PlanCheck.cs`, `ApproveLandingAsync` in `src/Salon.Host/PlanMoves.cs`.
> - `src/Salon.Engine/StepTools.cs`: `MovePointer` and `Told`.
>
> THE WRAPPER
> - `Open` returns the inner repository's `WithLibraries(...)`. It resolves nothing at opening. The function reads the setting and the machine's list anew each time it is asked, from the main checkout's folder (`MainRootFolder`), also where a linked working copy was opened.
> - The function must never throw. `Merge` and `FastForward` ask it after the branch has moved and catch only `SourceControlException`, so anything else would turn a merge that was made into a failure. `Resolve` answers `Unresolved` for a bad list, but does not guard a `salon.json` that cannot be read or parsed, nor a `gitmodules` function that throws. Every such failure, and `Unresolved`, answers null.
> - With no setting, neither the list nor `.gitmodules` is read and no git call is added.
> - Read `.gitmodules` from the main checkout's folder, beside the `salon.json` that names its paths. This needs no git call.
> - `RepositoryList` takes a source control of its own. Give it the inner one, so that the wrapper does not ask itself.
> - `RegisteredThingsSourceTests` fails on `new GitSourceControl` in `Composition.cs`. Register `GitSourceControl` by its type and take it from the services; do not add an exception. Take the folder from the registered `DataFolder`, which a caller may replace, when the wrapper is made.
> - The wrapper must lie beneath `RepositoryReader`, which it does as the registered `ISourceControl`.
>
> THE THREE CALLS
> - A task of no plan is merged: call after `Merged` is appended, for the branch it was merged into. `MergeBack` catches exceptions and appends `MergeHeld`, so nothing thrown by the call, or by recording its reason, may reach that catch once `Merged` is in the log.
> - A plan's landing: call once `LandingMerged` is recorded, for the plan's `Into`. The block at the end of `Land` that runs where `recorded is LandingMerged` is reached by a usual landing, by one found already merged and by a squashed one finished late, so it repairs a landing cut off before it was recorded. `PlanSquashes.Finish` is also reached from outside `Land`: look at its callers, and cover those that record a landing. Outside `Append`'s function, since the call runs git and appends an event of its own.
> - A task of no plan starts: call for the branch that is checked out, once the start is no longer refused, and append the reasons after `TaskStarted`. This also repairs a landing cut off after it was recorded and before the library branch was set, which `Land` does not see again.
> - A task of a plan makes none of these calls, at its start or at its merge into the plan's branch.
> - An event is written for each reason, and none where the answer is empty.
>
> WHO IS TOLD
> - `TaskResult` gains the reasons of the merge, which `Report` prints. Read them from the task's log after its `Merged` event, as `Paused` is read there from the store, since no state folds the event. A reason from the task's start is not printed as one of its merge.
> - `Landed` gains them as a list beside `NotTicked` and `NotFinished`. `Decide` prints them, and `PlanMoves` adds them to `warnings`. Where the server lands the plan by itself, the log alone holds them.
> - `SessionCompressed` in `src/Salon.Core/Events.cs` is a `Passable` event to copy. `PlanEvent` in `PlanRun.cs` has no such mark, and this step adds none. `tests/Salon.Core.Tests/EventLogFormatTests.cs` holds the format of the events.
>
> WHAT AN AGENT AND A READER ARE TOLD
> - `GitSourceControl` already words its refusals for a library, naming the library's folder. What is left is `Told` in `StepTools.cs`, which for a pointer already at the commit sends the reader to `git -C <path> fetch` in the main checkout: untrue for an opted-in submodule.
> - `Texts/submodules.md` and `PromptBuilder` say it only of submodules that are opted in. The prompt of a repository that has not opted in stays as it is, word for word.
> - Still true after this step: no step writes inside a submodule, and a library is changed by a task in its own repository. Do not write of changing both in one task; later steps bring that.
> - Manual: `workflows.md`, "Git submodules", says that files come from the main checkout's submodule, that salon fetches nothing, how a change to a library and its consumer goes in two tasks, and when `move_submodule` refuses. `server.md` repeats the refusals, and `installing.md` says where a build's submodule files come from. Say in each what differs for an opted-in submodule, and in `workflows.md` what a `consumer/<key>/<branch>` branch is, when it is set, and that a reason it was not set stops nothing.
>
> TESTS
> - Each failure the step's line names goes in `tests/Salon.Engine.Tests/SubmoduleTests.cs`, over the wrapper and real git. Copy `A_check_reads_a_file_of_a_submodule` for the check, `A_moved_pointer_is_read_built_and_landed_with_the_newer_library` for `move_submodule` and a merge, and `ApprovedPlan` there for a plan.
> - For listing repositories and writing the setting, copy `List`, `Setting` and `Share` in `SharedSubmoduleStartTests.cs`. The driver needs its `DataFolder` set, as `Start` there does, or a start with the setting is refused.
> - For the landing cut off, `A_landing_merged_and_cut_off_before_it_was_recorded_is_found_and_recorded` in `PlanLandingTests.cs`. Also test the other cut: recorded, library branch not set, then repaired by the next start of a task of no plan.
> - To make a check that catches the main checkout's submodule being read, let the listed library alone hold the pointer's commit.
> - Beside the named failures: a `salon.json` broken after the repository was opened leaves a merge recorded as merged; and a setting changed after opening is seen by the repository already open.
>
> SETTLED, NOT TO BE REOPENED
> - The names of the library's branches and refs, how a commit is fetched, and which commits `move_submodule` accepts.
> - Two submodule paths that name one listed library share a branch there, and the later path sets it. This is known; add no refusal for it.
>
> The step's line, as the user approved it: **Engine works from the listed library.** `Salon.Engine` gains an `ISourceControl` that wraps another and gives every repository it opens the function of `SAL-PL-101c`, which reads the setting of the main checkout's `salon.json` through the resolver of `SAL-PL-101b`. `src/Salon.Cli/Composition.cs` registers the wrapper in place of the bare git one, so the driver, the page's approve button, `salon plan decide`, the diffs and the installer all get the libraries. Opening never fails for a setting that does not resolve: no library is given, and the refusal of `SAL-PL-101b` says why at a task's start. The engine calls the member of `SAL-PL-101d` after a task of no plan is merged, after a plan's landing and before a task of no plan starts, for the branch that moved or that the task starts from, and calls nothing where the consumer is on no branch. A reason that the member answers stops nothing at any of the three calls: a merge or landing stays recorded as merged, never as held, and the task starts. The engine records the reason in the task's log, as a new event of `src/Salon.Core/Events.cs` that is marked `Passable` and that no state folds, or in the plan's log, as a new event of `src/Salon.Core/PlanRun.cs`. A command that a person ran to make the merge prints the reason. A plan's landing also answers the reason in `Landed`, so that `salon plan decide` prints the reason and the page's approve shows the reason among the warnings of the move's answer (`PlanMoves.cs`), as `docs/salon/styles/layout.md`, "The right-hand column", says: "A plan's move is answered in parts, below the toolbar", and "Warnings and what to do next are never folded." The page draws nothing for a task's reason. A step's prompt, `move_submodule`'s refusals and `Texts/submodules.md` say that an opted-in submodule's commit comes from the listed library. `docs/salon/manual/workflows.md`, `server.md` and `installing.md` say so. `SubmoduleTests` catches, on real git: a check built against the main checkout's submodule and not the library; `move_submodule` to a commit that the library's checked-out branch holds refused; a plan landed from the page or the command line that leaves the main checkout behind its pointer; a merge recorded as held because the library branch was checked out in the library; a plan's landing that could not set a library branch and answers no reason; and a landing cut off before the library branch was set that the next run does not repair.
>
> This is step SAL-PL-101e of the plan in docs/salon/plans/SAL-PL-101-submodule-consumer-branches.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-6 (high) | passed: Step `SAL-PL-101e` is built and ticked: the engine now works from the listed library for opted-in submodules. The last build passed, and the selected test classes in Core and Engine passed (193 tests). After that test run I only moved two field declarations in the test file, then rebuilt.  **What changed** - **Wrapper:** `LibrarySourceControl` gives every repository it opens the listed libraries, and is registered in place of the bare git one. It reads the setting fresh each time and never throws. - **Setting branches:** the engine sets the consumer branches after a task of no plan merges, after a plan lands, and before a task of no plan starts. - **When a branch can't be set:** the merge or landing stays recorded as merged, and the task still starts. The reason is logged, and also printed or shown among the page's warnings where the task asked for it. - **Wording and manual:** the step prompt and `move_submodule`'s message now point to the listed library for opted-in submodules. `workflows.md`, `server.md` and `installing.md` say so too. - **Tests:** new real-git tests in `SubmoduleTests` cover the failures the step names, including both points where a landing can be cut off.  **One file outside the step's list:** I added `src/Salon.Core/Texts/submodules-shared.md`. It keeps the opted-in line separate, so the prompt of a repository that hasn't opted in stays word for word.  **Not verified** - No test reads what is actually printed, or the page's warnings, when a branch isn't set. The tests check the lists those are built from. - I didn't run the Cli or Host test projects; the check step will. | 472174 | da5203e6 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-6 (high) | failed: - to fix: move_submodule's description is untrue when opted in   src/Salon.Tools.Mcp/McpToolServer.cs:405 still tells every agent that `move_submodule` refuses "a commit that the main checkout does not have or that is not pushed, and a submodule that is not initialised". With the wrapper in place that is untrue for a submodule in `sharedSubmodules`: the commit is read from the listed library's folder, it may be unpushed, and the main checkout need not have initialised the submodule. The new prompt line (Texts/submodules-shared.md) says the commits come from the listed library, so the agent now reads two texts that contradict each other, and one that believes the tool's description will not try a move that works, or will ask the person for a push that is not needed. Word the refusals so that both cases are true, for example by saying that these hold for a submodule whose commits come from the main checkout, and that for one whose commits come from the listed library the commit is looked for there. - to fix: Manual's fetch advice is wrong when opted in   docs/salon/manual/workflows.md, section on `move_submodule` (about lines 346 to 362): where the pointer already names the commit, the manual says the answer names `git -C <path> fetch` in the main checkout as what brings a newer commit. This change makes `StepTools.Told` name the listed library's folder instead for an opted-in submodule. The sentence "For a submodule that is opted in, these differ, as below" follows the list of refusals only, and the opted-in part below does not say what this answer says. Add there that the answer names the library, and that a fetch or a commit in the library's folder is what brings a newer commit. - unverified: The program's own registration and the printed reasons   The new tests build `LibrarySourceControl` themselves, and `InProcessSalon` replaces the registered `ISourceControl`. So no test fails if `Composition.cs` registers the bare git source control, and none reads the reason as `Program.Report`, `PlanCheck.Decide` or the page's warnings (`PlanMoves`) give it. I read all four and found them right. To see it: in a repository with an opted-in submodule, check out `consumer/<key>/main` in the library's folder, then approve a landing that moves the pointer with `salon plan decide <plan> approve`. Expect the plan to land, and after the landing's line a reason that names the branch and the library's folder. Do the same with a task of no plan and `salon decide`, and with a landing approved on the page, where the reason is a warning. | 375602 |  |
| implement | 2 | claude-sonnet-5-6 (high) | passed: Step `SAL-PL-101e` is built and ticked: the engine now works from the listed library for opted-in submodules, and both fixes the review asked for are made. The build passed, and so did the tool-server, submodule, step-tool, text-rule and registration tests (111 in all).  **What changed** - **Wrapper:** `LibrarySourceControl` gives every repository it opens the listed libraries, and is registered in place of the bare git one. It reads the setting fresh each time and never throws. - **Setting branches:** the engine sets the consumer branches after a task of no plan merges, after a plan lands, and before a task of no plan starts. - **When a branch can't be set:** the merge or landing stays recorded as merged, and the task still starts. The reason is logged. A command that made the merge prints it, and the page's approve of a landing shows it as a warning. - **Wording and manual:** the step prompt, `move_submodule`'s messages, `workflows.md`, `server.md` and `installing.md` say where an opted-in submodule's commits come from. - **Tests:** real-git tests in `SubmoduleTests` cover the failures the step names, including both points where a landing can be cut off.  **Fixed after review** - **Tool description:** `move_submodule` no longer tells agents that an opted-in commit must be pushed, or must be in the main checkout. - **Manual:** `workflows.md` now says that when the pointer is already at the commit, the answer names the library. A commit made in that folder, or fetched into it, is what brings a newer one.  **Two files outside the step's list** - `src/Salon.Core/Texts/submodules-shared.md` keeps the opted-in prompt line separate, so the prompt of a repository that hasn't opted in stays word for word. - `src/Salon.Tools.Mcp/McpToolServer.cs` holds the tool description the review found untrue. Agents in every repository read the new wording.  **Not verified** - No test fails if `Composition.cs` registers the bare git source control again. - No test reads what is actually printed, or the page's warnings, when a branch isn't set. The tests check the lists those are built from. | 22147 | 37e06307 |
| check | 2 | driver | passed: checks passed | 0 |  |
| review | 2 | claude-opus-5-6 (high) | passed: - unverified: The program's own registration and the printed reasons   The new tests build `LibrarySourceControl` themselves, so none fails if `src/Salon.Cli/Composition.cs` registers the bare git source control again. None reads the reason as `Program.Report`, `PlanCheck.Decide` or the page's warnings (`PlanMoves`) give it. I read all four and found them right. To see it, use a repository with an opted-in submodule, and check out `consumer/<key>/main` in the library's folder. Then approve a landing that moves the pointer with `salon plan decide <plan> approve`. Expect the plan to land and, after the landing's line, a reason that names the branch. Do the same with a task of no plan and `salon decide <task> approve`, and with a landing approved on the page, where the reason is among the warnings. | 216842 |  |

## Texts that judged

- review attempt 2: role `32AC211DC710CBE4`, templates `8425C62CCAB4854F`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 12,903 tests passed
- check attempt 2: `build` exited 0: passed
- check attempt 2: `test` exited 0: 12,903 tests passed

## Tool calls

- implement attempt 1: `read_file` 53, `search_files` 53, `build` 3, `test` 7, `report` 2, `plan_step` 1
- review attempt 1: `read_file` 27, `search_files` 21, `test` 2, 1 refused
- implement attempt 2: `read_file` 3, `search_files` 4, `build` 1, `test` 1
- review attempt 2: `read_file` 11, `search_files` 12, `build` 1, `test` 3

## Session compressions

- implement attempt 1: 2
- review attempt 1: 1

## Loops

- review back to implement, iteration 1

## Friction

- compressed: implement attempt 1: session compressed 2 times; tokens before each: 166252, 168502
- refused: review attempt 1: `send_report` refused once: "The title of finding 2 is 61 characters long, and the most is 60. Put the rest in its detail."
- review finding: review attempt 2: passed with findings: "- unverified: The program's own registration and the printed reasons   The new tests build `LibrarySourceControl` themselves, so none fails if `src/Salon.Cli/Composition.cs` registers the bare git source control again. None reads the reason as `Program.Report`, `PlanCheck.Decide` or the page's warnings (`PlanMoves`) give it. I read all four and found them right. To see it, use a repository with an opted-in submodule, and check out `consumer/<key>/main` in the library's folder. Then approve a landing that moves the pointer with `salon plan decide <plan> approve`. Expect the plan to land and, after the landing's line, a reason that names the branch. Do the same with a task of no plan and `salon decide <task> approve`, and with a landing approved on the page, where the reason is among the warnings."

## Files reported changed

- `docs/salon/manual/installing.md`
- `docs/salon/manual/server.md`
- `docs/salon/manual/workflows.md`
- `src/Salon.Cli/Composition.cs`
- `src/Salon.Cli/PlanCheck.cs`
- `src/Salon.Cli/Program.cs`
- `src/Salon.Core/Events.cs`
- `src/Salon.Core/PlanRun.cs`
- `src/Salon.Core/PromptBuilder.cs`
- `src/Salon.Core/Texts/submodules-shared.md`
- `src/Salon.Engine/Driver.cs`
- `src/Salon.Engine/LibraryBranches.cs`
- `src/Salon.Engine/LibrarySourceControl.cs`
- `src/Salon.Engine/PlanLandings.cs`
- `src/Salon.Engine/PlanSquashes.cs`
- `src/Salon.Engine/StepTools.cs`
- `src/Salon.Host/PlanMoves.cs`
- `src/Salon.Tools.Mcp/McpToolServer.cs`
- `tests/Salon.Engine.Tests/SubmoduleTests.cs`
