---
task: 20261205-0340-reviewed
address: SAL-TK-210
workflow: reviewed
steps: SAL-PL-18j
stopped: reviewed
started: 2026-12-04T16:40:38Z
ended: 2026-12-04T17:11:00Z
branch: sal/tk-210
base: 0ed18d3413bc9e4e1c10cfa783385c4ff48c7136
tokens: 414112
by-model: claude-opus-5-5=51941, claude-sonnet-5-5=310230
budget: 0
---

# Task 20261205-0340-reviewed

## Task

> Build your step as its line says. The line is the requirement; this is where to look. Read in the plan's branch, nothing run; line numbers are approximate.
>
> THE CHOICE. Read "Decided", the scope violation point, in `docs/salon/plans/SAL-PL-18-loose-faults.md` (outside your territory, read only; ~79-82), and fault 6 (~36-39). The person chose: salon puts back the files outside the step's scope, tells the author and the reviewer, and keeps the rest. A protected path still fails the whole attempt.
>
> WHERE. `src/Salon.Engine/Driver.cs`: after the provider ends, `outside = OutsideScope(...)` (~2262-2276) records `ScopeViolation` and fails the attempt. `OutsideScope` (~792-803) mixes the two causes, outside the write scope and protected (`Policy.IsProtected`); they now differ. Committing follows (~2278-2308) with `Repo.CommitAll` of the working copy, including the commit of a step stopped at its time, so what is put back must be put back before either. `ISourceControl.cs` in `src/Salon.SourceControl.Abstractions` (~230-250) has `ChangedPaths` and `CommitAll`; I saw no operation that restores chosen paths.
>
> CASES TO GET RIGHT.
> - Putting back covers a changed, a new, a deleted and a renamed file, and leaves the working copy so that nothing put back can reach the commit.
> - A protected path fails the whole attempt as now, whether or not other files are also out of scope.
> - Where everything written was put back, look at "The step changed nothing" (~2298) and say in the result why there is nothing.
> - The plan's document changed in a way `TaskPlanChanges` refuses is in `outside` too (`PlanDocumentIn`, `PlanDocumentChange`), and a step with no write scope (a verify step) can have written. The decision is about files outside a step's scope; say what you did for each of these two and why.
> - Files left behind by tool calls (~2241-2260) are a separate rule; leave it as it is unless the choice plainly covers it, and say so.
> - `TakeInConflict` also uses `OutsideScope` (~1376) to say what an author may not write; that is a different question.
>
> TELLING. The log names each file put back, told apart from a violation that failed the attempt; logs already written read as before. Look at `ScopeViolation` (`Salon.Core/Events.cs` ~385) and its readers: `TaskView.cs` (~419), `Desk.cs` (~820), `Friction.cs` (~459), `SummaryWriter.cs` (~80), `Salon.UI/Components/StepDetail.razor` (~103). The author and the reviewer are told through what salon gives them (`PromptBuilder.cs`): the reviewer of the work that was kept, and the author when it runs again. The checks run on what is kept.
>
> DONE. `docs/salon/design.md` says what happens (see ~869, ~922, ~1107, ~1152, and follow how the file records a change). Driver tests cover a file outside the territory (put back, rest kept, named in the log, author and reviewer told, checks run on what is kept) and a protected path (whole attempt fails). Existing tests that expect any out-of-scope write to fail the attempt are updated to the new rule, not weakened. Tests pass.
>
> The step's line, as the user approved it: **Handle writes out of scope.** `Driver` does with a write outside a step's scope what the person chose for the scope violation point under "Decided". Where files are put back, the log names each file, the author and the reviewer are told, and the checks run on what is kept. `design.md` says what happens. Driver tests cover a file outside the territory and a protected path.
>
> This is step SAL-PL-18j of the plan in docs/salon/plans/SAL-PL-18-loose-faults.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: Salon now does option 2 of the scope violation point: when an author writes outside its scope, those files are put back before anything is committed and the rest of the work is kept. Step j is ticked.  ## What changed - **Source control:** there's a new `PutBack` operation, in both the Git and simulated adapters. A contract test covers a changed, new, deleted and renamed file. - **Driver:** files are put back before either commit, including the commit of a step stopped at its time. Salon then looks at the working copy again, in case a restored `.gitignore` uncovers hidden files. If everything written was put back, the result says why there is nothing. - **Log and readers:** a new `filesPutBack` event is kept apart from `scopeViolation`, so older logs read as before. It shows in the task view, the Desk, friction, the summary and a "Put back" block on the step page. - **Prompts:** the reviewer and a rerun author are told which files were put back. Authors with a write scope are now told that files outside it are put back, not that the whole attempt is discarded. - **Docs and tests:** `design.md` records the decision. I added Driver tests for an out-of-scope file and a protected path, including one mixed with an ordinary slip. Tests that expected any out-of-scope write to fail now expect the new rule.  ## Where the whole attempt still fails - **Protected path:** any one fails the attempt, whatever else was written. - **Plan's document changed in a way its task may not:** putting the whole file back would also silently drop the task's ticks. - **Step with no write scope, such as a verifier:** there is no work of its own to keep, and its verdict would be on files it had changed. - **A file that can't be put back:** the attempt fails and the result says why.  Files left behind by tool calls still fail the attempt, as that is a separate rule. The refusal of `build` and `test` while out-of-scope files are changed, and the check in `TakeInConflict`, are also unchanged.  ## Verification - The build passes. - I ran selected test classes. The first run had 147 engine and 28 UI tests passing, and 4 core prompt tests failing on the old sentence. - After fixing those, I reran the prompt and step-rule tests, the `PutBack` contract tests and the new told-author-and-reviewer test, and all passed. I made one small wording change to the prompt between the two runs and did not rerun the other engine tests after it. - I did not run the whole source control contract suite or the whole test suite. - I did not look at the "Put back" block in a browser. - No test forces a `PutBack` failure, or covers the stopped-at-time commit with files put back. | 246280 | 6fca535f |
| check | 1 | driver | failed: check failed: test: 1 test failed: `Salon.Engine.Tests.StoppedAtItsTimeTests.What_a_stopped_aut…` | 0 |  |
| implement | 2 | claude-sonnet-5-5 | passed: Writes outside a step's scope are now handled as the person chose, and the test that failed `check` is fixed. The build passes. The test classes I selected by name passed on their last run, including some in the process tier; I did not run the whole suite.  ## What the change does - **Put back:** when an author with a write scope writes outside it, salon restores those files before anything is committed, including the commit of a step stopped at its time. The rest of the work is kept. - **Telling:** each file is logged under a new `filesPutBack` event, separate from `scopeViolation`. The author (when it runs again) and the reviewer are told which files, and the checks run on what was kept. - **Nothing left:** where everything written was put back, the step's result says so. - **Records:** `design.md` describes the rule, and step `j` is already ticked in the plan.  ## Cases that still fail the whole attempt - **Protected path:** it fails the attempt whether or not other files were also out of scope. - **Refused change to the plan's document:** putting the document back would also drop the task's ticks. - **Step that may write nothing, such as a verify step:** its verdict would be on files it had changed. - **Files left behind by tool calls:** this separate rule is unchanged, as the choice does not clearly cover it. - **A file that cannot be put back.**  `TakeInConflict` asks a different question, what an author may not write, and the way it calls `OutsideScope` was not meant to change.  ## Fixed in this attempt - **The failing test:** `What_a_stopped_author_wrote_outside_its_scope_is_not_kept` still expected the old rule. It now checks that the file is put back and logged, is not on the branch, and that the task escalates. I added a second test where a stopped author keeps its in-scope file, loses the other, and runs again. - **A data-loss bug in the first attempt:** if an agent left a directory junction in its worktree, putting back the files listed under it deleted the real files it pointed to. The process-tier test `A_directory_link_left_in_a_worktree_does_not_take_its_target_with_it` caught this; `check` does not run that tier. Both source control implementations now refuse to put back a path reached through a link, so the attempt fails and nothing outside is touched. I extended that test and noted the rule in `design.md`.  ## Not verified - Apart from the classes I selected, the process and slow tiers were not run. - The link guard is tested with a real Windows junction through git only. The simulated implementation's guard and Unix symlinks have no test of their own. - I did not look at the page (`StepDetail.razor`) in this attempt.  I added no package or project references. | 63950 | 48a026b1 |
| check | 2 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | passed: - The driver does what the person chose (plan's "Decided" list, scope violation, option 2). In `Driver.cs` (~2256-2311), a file outside an author's scope is put back with the new `IRepository.PutBack` before either commit, including the commit of a step stopped at its time. The rest of the work is kept, `FilesPutBack` names each file, and a write to a protected path still fails the whole attempt through `ScopeViolation`, whether or not other files are also out of scope. Covered by `A_write_to_a_protected_path_fails_the_whole_attempt_and_keeps_nothing`, which tests a protected path alone and one beside an ordinary out-of-scope file. - The two edge cases the task named are settled and recorded in design.md. A refused change to the plan's document, and any write by a step that may write nothing (a verifier), still fail the whole attempt (`MayBePutBack`, Driver.cs ~810). Putting the document back would drop the task's ticks, and a verifier's verdict would rest on files it had changed. The rule for files left behind by tool calls is unchanged, and design.md says so. `TakeInConflict` was left alone. - Putting back handles changed, new, deleted and renamed files in both adapters. The contract test `PutBack_undoes_a_changed_a_new_a_deleted_and_a_renamed_file_and_leaves_the_rest` commits after putting back and finds none of those files in the commit. The Git version of that test is in the process tier, so the checks skip it; I ran it by name and it passed. A path reached through a folder that is a link fails the attempt rather than being put back (`RequireNoLink`), and `PromptAndScratchTests` covers it. - Where everything written was put back, the result says why there is nothing to check: "Everything it wrote was outside where it may write, and salon put it back: …". It is added to "The step changed nothing" where that applies, and put at the start of the result otherwise. Covered by the updated tests in `PlanTaskTests` and `StoppedAtItsTimeTests`. - Both agents are told. When the author runs again, `PromptBuilder` gives it a fenced "Files salon put back" section for its own step. The reviewer gets the same section, limited to the steps it verifies. The checks run on what was kept, since the commit holds only the kept files. `The_author_and_the_reviewer_are_told_what_was_put_back_and_the_checks_run_on_what_is_kept` covers all of this. - Everything that reads the log was updated: TaskView, Desk, Friction, SummaryWriter and StepDetail.razor. `FilesPutBack` is a new kind of log entry, so logs already written read as before. - Existing tests that expected any out-of-scope write to fail the attempt were changed to the new rule, not weakened. They now check that the file was put back, is not on the branch, and that the kept work is. The ToolsTests case checks that README.md is unchanged on the branch. - Plan step j is ticked, and it is built in full. - Checks passed: build, and 7,155 tests in the first tier. I also ran 47 tests by name and all passed, including the Git contract test and DocsWorkflowTests, which start processes. I did not look at the page's new "Put back" block, as no mock scene holds a `FilesPutBack` entry. | 103882 |  |

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 1: 1 test failed: `Salon.Engine.Tests.StoppedAtItsTimeTests.What_a_stopped_aut…`. It was run twice: Salon.Engine.Tests.StoppedAtItsTimeTests.What_a_stopped_author_wrote_outside_its_scope_is_not_kept alone did not pass when run again.
- check attempt 2: `build` exited 0: passed
- check attempt 2: `test` exited 0: 7,155 tests passed

## Tool calls

- implement attempt 1: `build` 3, `test` 2, `plan_step` 1
- implement attempt 2: `build` 2, `test` 3, 1 refused
- review attempt 1: `test` 1

## Session compressions

- implement attempt 1: 1

## Loops

- check back to implement, iteration 1

## Files reported changed

- `docs/salon/design.md`
- `src/Salon.Core/Desk.cs`
- `src/Salon.Core/Events.cs`
- `src/Salon.Core/Friction.cs`
- `src/Salon.Core/PromptBuilder.cs`
- `src/Salon.Core/TaskState.cs`
- `src/Salon.Core/TaskView.cs`
- `src/Salon.Engine/Driver.cs`
- `src/Salon.Engine/SummaryWriter.cs`
- `src/Salon.SourceControl.Abstractions/ISourceControl.cs`
- `src/Salon.SourceControl.Abstractions/Types.cs`
- `src/Salon.SourceControl.Git/GitSourceControl.cs`
- `src/Salon.SourceControl.Simulated/SimulatedRepository.cs`
- `src/Salon.UI/Components/StepDetail.razor`
- `tests/Salon.Core.Tests/PromptTests.cs`
- `tests/Salon.Core.Tests/SourceControl/SourceControlContractTests.cs`
- `tests/Salon.Core.Tests/StateTests.cs`
- `tests/Salon.Core.Tests/StepRulesTests.cs`
- `tests/Salon.Engine.Tests/DocsWorkflowTests.cs`
- `tests/Salon.Engine.Tests/DriverTests.cs`
- `tests/Salon.Engine.Tests/PlanTaskTests.cs`
- `tests/Salon.Engine.Tests/PlanTerritoryWriteTests.cs`
- `tests/Salon.Engine.Tests/PromptAndScratchTests.cs`
- `tests/Salon.Engine.Tests/StoppedAtItsTimeTests.cs`
- `tests/Salon.Engine.Tests/ToolsTests.cs`
