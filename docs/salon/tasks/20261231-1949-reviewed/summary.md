---
task: 20261231-1949-reviewed
address: SAL-TK-1227
workflow: reviewed
steps: SAL-PL-101j
stopped: reviewed
started: 2026-12-31T08:49:17Z
ended: 2026-12-31T10:41:04Z
branch: sal/tk-1227
base: f688c9ff22d9ef60cd8b2fbfacd66e2f3ec0a7c0
tokens: 1089927
by-model: claude-opus-5-6=291869, claude-sonnet-5-6=506189
budget: 0
---

# Task 20261231-1949-reviewed

## Task

> Read the step's line in `docs/salon/plans/SAL-PL-101-submodule-consumer-branches.md`, and there "The author's choices": the entries on protected paths inside a library, on the pointer that a library write moves, on a task keeping its libraries, and on a submodule inside a library. Those are settled. The files below are where to start, not a limit.
>
> What is already built
> - `SAL-PL-101g`: `Policy.ProtectedPathsWithLibrary` (`src/Salon.Core/SalonConfig.cs`) gives the patterns. It takes the text of the library's `SalonConfig.RelativePath` and cannot check where the text came from. Give it the text from the library commit that the task's starting pointer names, never the working copy's, or a task could unprotect a path by changing the library's `salon.json`. A null text protects the whole folder.
> - `SAL-PL-101h`: `ChangedPaths`, `PutBack`, `WouldIgnore`, `CommitAll`, `WriteDiff` and `ReadDiff` handle a library's files. Their contracts are in `ISourceControl.cs`.
>
> Facts that shape the work
> - Before a commit, `ChangedPaths` lists the library's files by their paths from the top, and the submodule's own path only where the staged pointer moved, as `move_submodule` does. After `CommitAll`, `PathsChanged(base, head)` shows only the submodule's path and no library file. So a judgement over commits must leave out the pointer move that salon made, still judge the library files behind it, and still judge a pointer moved by `move_submodule`. One task may do both, in different attempts. The hold in `MergeBack` needs the same distinction: a task that only moved a pointer with `move_submodule` merges as today.
> - `State.BaseCommit` moves when a task is brought up to date, so it is no safe source for the starting pointer. Record at the start what later attempts need. `SubmodulesAt` gives a pointer at a commit.
> - `CommitAll` already commits library files that an agent wrote with file tools of its own, in a plan's task too. The refusal for a plan's task must therefore be in the driver's judgement as well as in `StepTools`.
> - `LibrarySourceControl` (`src/Salon.Engine/LibrarySourceControl.cs`) answers no libraries on any failure and does not throw. A task that recorded libraries must notice that, before an attempt commits and before a merge, and escalate. A log from before this step records none, and such a task writes in no library.
>
> Where to start
> - `src/Salon.Engine/Driver.cs`
>   - `StartAsync`: calls `SharedSubmodules.Resolve`, whose `Resolved` holds the consumer's key and the libraries, and appends `TaskStarted`. The driver's `_sourceControl` can open a library's folder to read a file at a commit.
>   - The field `_protectedPaths` and all its uses: `Unauthorised`, `Outside`, `MayBePutBack`, `Prompted`, `RequestAddress`.
>   - `MergeBack`, for the hold: a `MergeHeld` with its reason, as its other holds are made.
>   - `CheckDefinition`, `Reaches`, and every other `PathsChanged` from the base or from an earlier head: look at each for the submodule's path standing in for library files.
>   - The step's run: the reviewer's `WriteDiff`, the reading of `ContextFiles`, the call of `_tools.For`, and the loop that judges `ChangedPaths`, puts back and calls `CommitAll`.
> - `src/Salon.Engine/DelegatedWork.cs`: `Refusal` judges `PathsChanged(from, head)`. `PlanLandings.cs` calls it too, for tasks of a plan.
> - `src/Salon.Engine/StepTools.cs`: `InSubmodule` is the one refusal of writes, asked in `CallAsync` for `edit_file`, in `Delete`, and in `Taken` for a copy or a move. `_submodules` also holds the submodules inside a library, and those stay refused. `Taken` also refuses moving a folder that holds a submodule, which stays. `LeftByCommands` judges by a `_protectedPaths` of its own, which needs the same patterns. `MovePointer` judges the pointer's path and stays as it is.
> - `src/Salon.Core/PromptBuilder.cs` and `src/Salon.Core/Texts/submodules.md`: the "Submodules" section says that all submodules are read-only and that a change is lost, which is no longer true of a writable library. `submodules-shared.md` beside it is the text for opted-in paths.
>
> Tests
> Copy `A_pointer_moves_to_a_commit_the_listed_library_alone_holds_and_is_built_and_merged` in `tests/Salon.Engine.Tests/SubmoduleTests.cs`, with its helpers `Share`, `Sharing` and `Hands`: real git, a listed library, and an agent that makes given calls. For a plan's task, copy `ShownPlan`. `An_agent_is_told_of_the_submodules_and_cannot_write_into_one` and `A_pointer_outside_the_write_scope_is_not_moved` must still pass unchanged: they hold today's behaviour for a repository that has not opted in and for a pointer moved by hand. Beyond the line's list, cover an agent that writes a library file by itself in a plan's task, a delegated task whose grant covers `Modules/X/**` and not the pointer, and a second attempt that writes in the library again.
>
> Not in this step: merging library changes in source control (`SAL-PL-101k`, which runs at the same time) and landing them (`SAL-PL-101m`).
>
> The step's line, as the user approved it: **A task writes inside a library.** For a task of no plan, `StepTools` allows a write inside an opted-in submodule that the write scope covers, and judges it with the patterns of `SAL-PL-101g`; the driver judges, puts back and commits the same paths. A submodule within the library stays refused. Where committing allowed library files moves the pointer, no judgement of the task's changed paths, `DelegatedWork.Refusal` included, counts the pointer's path against the write scope or a grant, and nothing puts the pointer back; a pointer moved in any other way is judged as today. A task of a plan is refused such a write with a reason that says a plan's tasks cannot change a library yet and names a task outside the plan. Agents with file tools of their own are held by the driver's judgement of changed paths. A task records at its start the libraries it was given, on `TaskStarted` (`src/Salon.Core/Events.cs`), folded in `TaskState.cs`. A task that recorded libraries escalates where a later attempt or its merge is given others. A task writes inside a library only where the task's start recorded the library. A prompt for a step whose scope reaches inside, author and reviewer, names the library as writable and carries the library's `contextFiles`, read at the starting pointer. A task whose library changes are written is not landed by this step: `MergeBack` holds it, with a reason, until `SAL-PL-101m`. `workflows.md`, `server.md` and `architecture.md`, under "What a step is given", say what is writable, refused and given. `SubmoduleTests` catches: a refused write in a task of no plan inside its scope; a library change under a scope of `Modules/X/**` refused as a pointer outside the scope; a write accepted in a plan's task, to a library protected path or into a nested submodule; a library change left out of the commit after the setting was removed; a reviewer whose diff, or the diff the person reads on the page, lacks the library's change.
>
> This is step SAL-PL-101j of the plan in docs/salon/plans/SAL-PL-101-submodule-consumer-branches.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-6 (high) | passed: SAL-PL-101j is built and ticked: a task of no plan can now write inside an opted-in library that its write scope covers.  **How it behaves** - **Protection:** the library's protected paths apply, read at the commit the task started from. Submodules nested inside a library stay read-only. - **Pointer:** the pointer salon moves when it commits library files isn't judged against the write scope or a delegated grant. A pointer moved any other way is judged as before. - **Prompts:** author and reviewer are told which libraries are writable and which paths are protected, and get the library's context files. - **Refusals and holds:** a plan's task is refused library writes, and an agent's own edits there are put back. A task whose libraries changed under it escalates. A task with library changes is held from merging until SAL-PL-101m. - **Manual:** `workflows.md`, `server.md` and `architecture.md` describe all this.  **Tests** - All 7,204 Core and Engine tests in the normal filtered set passed. - `SubmoduleTests` is in the process tier, which no check runs. It had 23 passing and one failing. The failure was in my new test's assertions; after fixing them, that test passed on its own.  **Not verified** - One attempt that writes a library's files and also calls `move_submodule` on that library. - An `edit_file` that reaches a nested submodule through a Windows short name. - No test covers a library task taking in a conflict, a second library, or the merge queue. - No test covers approving at a gate after the libraries changed. From the code, approval is refused and the gate stays open rather than escalating.  I added `src/Salon.Core/Texts/submodules-writable.md`, which is outside the step's Files list. The writable case needs different sentences from `submodules.md`, and the text templates can't include lines conditionally. | 456261 | c08b9697 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-6 (high) | failed: - to fix: A failing test of a changed library file is run again   `ChangedUpTo` (src/Salon.Engine/Driver.cs:4331) still gives `Repo.PathsChanged(start, commit)`. After a library commit, that names only `Modules/X` and none of the library's files. `RunChecks` passes the list to `CheckReruns.RunAsync`, which gives it to `CheckFaults.TestsToRunAgain` (src/Salon.Core/CheckFaults.cs:82). That method refuses a second run where a failed test's class is named after a changed file: it compares the class with the file stems.      Example: a task changes `Modules/X/src/Widget.cs` or `Modules/X/tests/WidgetTests.cs`, and the consumer's check then fails in `WidgetTests`. The only stem from the library is `X`, so the test is run again alone. If it passes the second time, the check is recorded as passed. For the consumer's own `src/Widget.cs`, the same failure stands. So a check is weaker for library files than for the repository's own.      The task asked for every `PathsChanged` from the base or an earlier head to be looked at for the submodule's path standing in for library files. This one was missed, and the author's account does not mention it.      Mend: add `State.LibraryFiles` to what `ChangedUpTo` returns, as `DelegatedWork.Refusal` does, and keep null as null. Add a test that a failed test named after a library file the task changed is not run again. `ChangedFromBase` can stay: there the pointer's path only makes a check run that might have been skipped. - to fix: The removed-setting test passes without the commit guard   `A_task_whose_library_is_no_longer_shared_escalates_rather_than_leave_its_change_out` (tests/Salon.Engine.Tests/SubmoduleTests.cs:738) asserts only the outcome `Escalated` and that the single reason contains 'The task started with the libraries Modules/X'.      From reading the code, both hold with the guard before the commit (`if (OtherLibraries() is { } lost)`, Driver.cs:4686) taken out. `CommitAll` would then commit `src/ok.txt` without the library's change, and the attempt would finish as succeeded. The next step of `direct` is `check`, and its `RunStep` meets `Unauthorised()` (Driver.cs:2271), which escalates once with the same sentence. So the test does not catch what its name says, nor what the step's line lists: a library change left out of the commit after the setting was removed.      Mend: also assert that nothing was committed. For example, the `StepFinished` of `implement` has no `Commit`, or the task's branch is still at the task's base commit. - unverified: One attempt that moves a pointer and writes files   No test runs one attempt that calls `move_submodule` on a library and then edits its files. By reading: `ChangedPaths` names both the pointer and the files, `TaskState.Wrote` puts the pointer in `MovedPointers`, and `DelegatedWork.Refusal` then judges it, as the task asks. To confirm it, run a `SubmoduleTests` case on real git with a scope of `Modules/X` and `Modules/X/**`. Expect the commit's pointer to hold both the moved commit's content and the edit. With a delegated grant of `Modules/X/**` alone, expect `move_submodule` to be refused. - follow-up: A wholly protected library is named as writable   Where the library's starting commit has no readable `docs/salon/salon.json`, for example because the pointer is older than that file, `ProtectedPathsWithLibrary` protects `Modules/X/**`. `Reached` in Driver.cs still returns the library. The prompt then lists `Modules/X` under 'Libraries that this task can change' and also says never to change `Modules/X/**`. Every write is refused, so nothing is lost, but the agent is told two opposite things. Leaving such a library out of `Reached`, or saying why it cannot be written, would settle it. - follow-up: The listed-library bullet follows a paragraph   `submodules-shared.md` is one bullet, written to continue the list that ends `submodules.md`. `submodules-writable.md` ends with the paragraph 'Never change these paths of the libraries: …', so in a prompt with a writable library the bullet 'Submodules whose commits come from the listed library' comes straight after that sentence, away from its list. Ending `submodules-writable.md` with its list would put it back in place. | 356780 |  |
| implement | 2 | claude-sonnet-5-6 (high) | passed: SAL-PL-101j is built and ticked: a task of no plan can now write inside an opted-in library that its write scope covers.  **How it behaves** - **Protection:** the library's protected paths apply, read at the commit the task started from. Submodules nested inside a library stay read-only. - **Pointer:** when salon commits library files and moves the pointer, that move isn't judged against the write scope or a delegated grant. A pointer moved any other way is judged as before. - **Prompts:** author and reviewer are told which libraries are writable and which paths are protected, and get the library's context files. A library with every path protected is shown as read-only. - **Failed tests:** a failed test named after a changed library file is no longer run again. - **Refusals and holds:** a plan's task is refused library writes, and an agent's own edits there are put back. A task whose libraries changed under it escalates. A task with library changes is held from merging until SAL-PL-101m. - **Manual:** `workflows.md`, `server.md` and `architecture.md` describe this.  **What the review asked for** - Both fixes are made. The removed-setting test now also checks that nothing was committed. - A new test shows that moving a library's pointer and editing its files in one attempt keeps both. - Both follow-ups are done: the fully protected library, and the order of the prompt text.  **Tests** - All 28 `SubmoduleTests` passed on real git. They are in the process tier, which no check runs. - The text, prompt and rerun tests I selected passed (36 tests). - The wider Core and Engine run (7,204 tests passed) was in the first attempt, before these last changes, and I did not repeat it.  **Not verified** - No test shows that a delegated task granted only `Modules/X/**` is refused `move_submodule`. - I did not check whether `edit_file` can reach a nested submodule through a Windows short name. - No test covers a library task taking in a conflict, a second library, or the merge queue. - No test covers approving at a gate after the libraries changed. From the code, approval is refused and the gate stays open rather than escalating.  I added `src/Salon.Core/Texts/submodules-writable.md`, which is outside the step's Files list. The writable case needs different sentences from `submodules.md`, and the text templates can't include lines conditionally. | 49928 | e62b5e5b |
| check | 2 | driver | passed: checks passed | 0 |  |
| review | 2 | claude-opus-5-6 (high) | passed: - unverified: Delegated grant without the pointer and move_submodule   No test gives a delegated task the grant `Modules/X/**` alone and calls `move_submodule` on `Modules/X`. By reading, the call is refused: the tool asks `Outside` in Driver.cs about the path `Modules/X`, which the grant does not name. If the pointer were moved all the same, `TaskState.Wrote` would put it in `MovedPointers`, and `DelegatedWork.Refusal` would count it. To confirm, add a case beside `A_delegated_grant_of_a_librarys_files_needs_none_of_its_pointer` that makes the call, and run `SubmoduleTests` with every tier. Expect one `ToolCallRefused`, and the pointer still at the base's commit. The other half of the earlier finding, a pointer moved and a file written in one attempt, now has a test, and it passes. - follow-up: A continuing author is told of the pointer, not the files   The list `differing` in `RunOnProviderAsync` (src/Salon.Engine/Driver.cs:4542) is `Repo.PathsChanged(heldTo, head)`. It tells an author that goes on in its session which files differ from what it left. Where another step has since committed library files, the list names `Modules/X` and none of those files. The author's session may then hold old text of `Modules/X/a.cs` without being told so. This needs a workflow with two authors that both write in the library, so `direct` and `reviewed` do not meet it. A mend would add the library files that commits since `heldTo` wrote, from the `Files` of the later `StepFinished` and `StepHeld` events. | 226958 |  |

## Texts that judged

- review attempt 2: role `32AC211DC710CBE4`, templates `2335C7A7A982841B`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 13,245 tests passed
- check attempt 2: `build` exited 0: passed
- check attempt 2: `test` exited 0: 13,245 tests passed

## Tool calls

- implement attempt 1: `read_file` 62, `search_files` 69, `list_files` 2, `build` 1, `test` 6, `report` 1, `plan_step` 1
- review attempt 1: `read_file` 24, `search_files` 25, `build` 1, `test` 1
- implement attempt 2: `search_files` 13, `read_file` 5, `test` 3
- review attempt 2: `read_file` 17, `search_files` 14, `test` 2

## Session compressions

- implement attempt 1: 2

## Loops

- review back to implement, iteration 1

## Friction

- compressed: implement attempt 1: session compressed 2 times; tokens before each: 170397, 167183
- waited: 46 min in all to start or for the machine's resources
- review finding: review attempt 2: passed with findings: "- unverified: Delegated grant without the pointer and move_submodule   No test gives a delegated task the grant `Modules/X/**` alone and calls `move_submodule` on `Modules/X`. By reading, the call is refused: the tool asks `Outside` in Driver.cs about the path `Modules/X`, which the grant does not name. If the pointer were moved all the same, `TaskState.Wrote` would put it in `MovedPointers`, and `DelegatedWork.Refusal` would count it. To confirm, add a case beside `A_delegated_grant_of_a_librarys_files_needs_none_of_its_pointer` that makes the call, and run `SubmoduleTests` with every tier. Expect one `ToolCallRefused`, and the pointer still at the base's commit. The other half of the earlier finding, a pointer moved and a file written in one attempt, now has a test, and it passes. - follow-up: A continuing author is told of the pointer, not the files   The list `differing` in `RunOnProviderAsync` (src/Salon.Engine/Driver.cs:4542) is `Repo.PathsChanged(heldTo, head)`. It tells an author that goes on in its session which files differ from what it left. Where another step has since committed library files, the list names `Modules/X` and none of those files. The author's session may then hold old text of `Modules/X/a.cs` without being told so. This needs a workflow with two authors that both write in the library, so `direct` and `reviewed` do not meet it. A mend would add the library files that commits since `heldTo` wrote, from the `Files` of the later `StepFinished` and `StepHeld` events."

## Files reported changed

- `docs/salon/manual/architecture.md`
- `docs/salon/manual/server.md`
- `docs/salon/manual/workflows.md`
- `src/Salon.Core/Events.cs`
- `src/Salon.Core/PromptBuilder.cs`
- `src/Salon.Core/TaskState.cs`
- `src/Salon.Core/Texts/submodules-writable.md`
- `src/Salon.Engine/DelegatedWork.cs`
- `src/Salon.Engine/Driver.cs`
- `src/Salon.Engine/Factories.cs`
- `src/Salon.Engine/LibrarySourceControl.cs`
- `src/Salon.Engine/StepTools.cs`
- `tests/Salon.Engine.Tests/SubmoduleTests.cs`
