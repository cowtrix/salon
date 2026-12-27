---
task: 20261227-1341-reviewed
address: SAL-TK-1009
workflow: reviewed
steps: SAL-PL-92b
stopped: reviewed
started: 2026-12-27T02:41:56Z
ended: 2026-12-27T03:22:55Z
branch: sal/tk-1009
base: 45903e949ac46b8db2aff290c38105de84a1ffb2
tokens: 472546
by-model: claude-opus-5-6=99937, claude-sonnet-5-6=272672
budget: 0
---

# Task 20261227-1341-reviewed

## Task

> **What is there.** `IRepository.FillSubmodules(folder, commit)` (`src/Salon.SourceControl.Abstractions/ISourceControl.cs`) answers a list of `Submodule(Path, Filled)` (`Types.cs`). Paths run from the top of the folder with forward slashes, and nested submodules have entries of their own (`Modules/X`, `Modules/X/Inner`). With no `.gitmodules` it answers an empty list and starts no git. Where it throws, some files may already be written. `SimulatedRepository` always answers an empty list.
>
> **Settled.** Git's status lists nothing, and `CommitAll` commits nothing, for files filled, changed or added inside a submodule's folder. `Submodules_are_filled_at_the_recorded_commits_and_git_sees_nothing_of_them` in `tests/Salon.Core.Tests/SourceControl` fixes that. So nothing after the attempt can notice a write there; the refusal in the tools is what does.
>
> **Where to fill.** Four worktrees, each right after `AddWorkingCopy` and as the first thing inside the `try` that follows, whose `finally` already removes the worktree:
> - `Driver.RunStepAsync`: check steps and provider steps alike, with `head`. The fill has to come before `RunOnProviderAsync`, because `StepFiles.For` reads the folder's text there and an agent without file tools of its own sees only that. A throw then leaves `RunStepAsync` the way a throw of `AddWorkingCopy` does; add no new handling.
> - `Driver`, the worktree named `plan-…` for a plan's checks.
> - `Driver.RunOnBaseAsync`, the worktree named `base-…`. Its outer catch takes `SourceControlException` and answers null, as for a worktree that cannot be made.
> - `PlanBranches.RunChecksAsync`.
>
> Leave the other `AddWorkingCopy` calls (`tick-…` and `record-…` in `Driver`, `OtherPlansTicks`, `PlanDocumentMoves`, `PlanLandings`) unfilled: they only write documents.
>
> **The tools.** `RunOnProviderAsync` needs the answered list, for `StepTools` and for the prompt. In `src/Salon.Engine/StepTools.cs`:
> - `CallAsync`, the `edit_file` branch: check before `_files.Edit`, so that the reason given is the submodule and not "outside where the step may write".
> - `Delete`: with its other checks of each path, before anything is deleted.
> - `Taken` (for `copy` and `move`): refuse a target in a submodule, and for `move` a source in one. The check must come before `_repository.WouldIgnore`.
> - "In a submodule" means the submodule's own path or anything below it, ignoring case, as the local function `Within` in `Taken` compares.
> - A trap: moving a folder that *contains* a submodule takes the submodule's files too, and `RemoveEmptied` would delete the empty folder of an unfilled one, which git sees as a removed pointer. Refuse that move as well. The same goes for a copy whose target folder is in a submodule; copying *out* of a submodule is reading and stays allowed.
>
> An agent with file tools of its own (Claude Code's `Edit` and `Write`) does not pass through `StepTools`. For it the prompt is the only guard in this step. Do not build another; say in your account that this is so.
>
> **The prompt.** `Driver.Prompted` calls `PromptBuilder.Build`. Add the list as an optional parameter, so that other callers (`src/Salon.Eval/PreparedProbe.cs`) are unchanged. Put the text in the private `Prompt`, near "## Where you may write", and not in `Opening`, which a continued session leaves out; pass it through `BuildContinued` too. A reviewer's prompt names the submodules as well, so do not put it inside the author-only block. Use the template through `Texts.Template` or `Texts.Fill`, as the other files in `src/Salon.Core/Texts/` are used.
>
> **Tests.** `CaseRenameTests` runs no driver: copy from it the `Tier` trait, the comment that says why real git is needed, and the clean-up. For running the driver on real git, copy `EndToEndOnGitTests` (`Direct_task_ends_at_the_gate_with_the_work_on_the_task_branch`, `Checks_run_against_the_task_branch`) with `TestRepo`, `TestRepo.WriteConfig` for a check that reads a submodule's file, and `FakeProvider`. To add a submodule from a local folder git needs `-c protocol.file.allow=always` on `submodule add` and `submodule update`; `tests/Salon.Core.Tests/SourceControl/GitSourceControlFixture.cs` shows how (`AddSubmodule`, `CommitPointer`, `Deinitialise`), but it is internal to that project, so copy the way and not the class. For the missing commit, assert that the provider got no request, that no check ran, that the worktree is gone and that the message is the one `FillSubmodules` gives. Add `Salon.Engine.Tests/SubmoduleTests` to `OnGit` in `RealUseTests`, in the part "What only git does", in alphabetical order.
>
> No check of the task runs the `process` tier. Run `SubmoduleTests` with the `test` tool and `everyTier` true, and `RealUseTests` too, and say in your account what you ran and how it ended: the person reads that account at the gate.
>
> **Manual.** `docs/salon/manual/workflows.md`, "Files and tools"; `docs/salon/manual/server.md`, "Rights", the two bullets on `delete` and on `copy` and `move`.
>
> The step's line, as the user approved it: **Steps and checks get filled worktrees.** `Driver.cs` calls the member of `SAL-PL-92a` for the worktree of a step's attempt, of a plan's checks and of a check run at the base, and `PlanBranches.RunChecksAsync` for its check worktree. A fill that throws starts no agent and no check, removes the worktree, and shows the message where a failure to make the worktree shows. `StepTools` refuses `edit_file`, `delete`, `copy` and `move` where a target, or a source that would be removed, is inside a submodule, filled or not, with a reason that says a task cannot change a submodule. The refusal comes before `WouldIgnore` is asked, since git fails for a path inside a submodule. Reading there is allowed. A step's prompt (`PromptBuilder.cs`) names each submodule as read-only, and each one not filled as empty, in words that the step defines in a new template `src/Salon.Core/Texts/submodules.md`; a repository without submodules gets the prompt it gets today. `workflows.md` gains a part on submodules under "Files and tools". `server.md`, "Rights", says that `delete`, `copy` and `move` refuse a path inside a submodule. The tests in a new `SubmoduleTests` run the driver on real git, copying `CaseRenameTests`, because the simulated repository holds no submodule. The tests catch: a check that cannot build against a submodule's file; an agent's write into a submodule accepted and then lost; a missing commit that lets a step run on an empty folder.
>
> This is step SAL-PL-92b of the plan in docs/salon/plans/SAL-PL-92-git-submodules.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-6 (high) | passed: `SAL-PL-92b` is built and ticked. The last build passed, and these tests passed with `everyTier` true: `SubmoduleTests`, `RealUseTests`, `TextRulesTests`, `PromptBuilderTests`, `CopyToolTests` and `DeleteToolTests`.  **What changed** - **Filled worktrees:** step attempts, plan checks, branch checks and the base check run now have their submodules filled. A missing commit stops the work before any agent or check starts. - **Refused writes:** `edit_file`, `delete`, `copy` and `move` refuse writes into a submodule. `move` also refuses a folder that holds one, and copying out of a submodule is still allowed. - **Prompt:** a step is told which submodules are read-only and which are empty. - **Manual:** `workflows.md` and `server.md` describe the new behaviour.  **For your review** - **A file outside the plan's list:** I changed `src/Salon.Engine/Factories.cs`, so that `StepTools` receives the list of submodules. - **Claude Code's `Edit` and `Write`:** these don't go through `StepTools`, so for such an agent the prompt is the only guard. Git won't see anything it writes inside a submodule. - **A small extra check in `delete`:** in repositories with submodules, it now also rejects other spellings of a file name, such as a Windows short name. Without this, a submodule's file could slip past the refusal.  **Not verified** - No test covers the fill for plan checks, branch checks or the base check run with a submodule. - I didn't run the rest of the test suite, and nothing ran on Linux. | 272672 | a99165bb |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-6 (high) | passed: - follow-up: Three of the four fills are held by no test   SubmoduleTests covers only the fill in Driver.RunStepAsync. The fills in the `plan-…` worktree of Driver, in Driver.RunOnBaseAsync and in PlanBranches.RunChecksAsync can each be deleted with every test still passing. I read all three: each is the first thing inside the `try` whose `finally` removes the worktree, and uses the commit the worktree was made at, so I found no fault. The task's own list of tests does not ask for these. They matter most in two places: without the fill in PlanBranches.RunChecksAsync, a plan's gate fails in a repository with submodules; without the one in RunOnBaseAsync, a check could fail at the base for want of the submodule's files, and a task's own failure could be taken for one shared with the base. A test that runs a branch check reading Modules/X/ok.txt on real git would hold the first. - unverified: The fill was not seen on a real library or on Linux   The tests use a one-file submodule on Windows. Neither the time and disk a large submodule takes for each worktree nor a run on Linux was seen. SAL-PL-92e is the plan's step for the first: in project-nova's main checkout run `git submodule update --init --recursive`, then a small task whose check builds against `Modules/`. The check should pass, and `git status` and `git submodule status` in the main checkout should read as they did before. | 199874 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `6AC869F870C4D1CC`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 11,801 tests passed

## Tool calls

- implement attempt 1: `read_file` 32, `search_files` 54, `list_files` 2, `build` 3, `test` 5, `report` 3, `plan_step` 1, 2 refused
- review attempt 1: `read_file` 11, `search_files` 12, `test` 1

## Session compressions

- implement attempt 1: 1

## Friction

- refused: implement attempt 1: `read_file` refused once: "Give a path listed by list_files."
- waited: 19 min in all to start or for the machine's resources
- refused: implement attempt 1: `edit_file` refused once: "Give text that occurs exactly once in this file."
- review finding: review attempt 1: passed with findings: "- follow-up: Three of the four fills are held by no test   SubmoduleTests covers only the fill in Driver.RunStepAsync. The fills in the `plan-…` worktree of Driver, in Driver.RunOnBaseAsync and in PlanBranches.RunChecksAsync can each be deleted with every test still passing. I read all three: each is the first thing inside the `try` whose `finally` removes the worktree, and uses the commit the worktree was made at, so I found no fault. The task's own list of tests does not ask for these. They matter most in two places: without the fill in PlanBranches.RunChecksAsync, a plan's gate fails in a repository with submodules; without the one in RunOnBaseAsync, a check could fail at the base for want of the submodule's files, and a task's own failure could be taken for one shared with the base. A test that runs a branch check reading Modules/X/ok.txt on real git would hold the first. - unverified: The fill was not seen on a real library or on Linux   The tests use a one-file submodule on Windows. Neither the time and disk a large submodule takes for each worktree nor a run on Linux was seen. SAL-PL-92e is the plan's step for the first: in project-nova's main checkout run `git submodule update --init --recursive`, then a small task whose check builds against `Modules/`. The check should pass, and `git status` and `git submodule status` in the main checkout should read as they did before."

## Files reported changed

- `docs/salon/manual/server.md`
- `docs/salon/manual/workflows.md`
- `src/Salon.Core/PromptBuilder.cs`
- `src/Salon.Core/Texts/submodules.md`
- `src/Salon.Engine/Driver.cs`
- `src/Salon.Engine/Factories.cs`
- `src/Salon.Engine/PlanBranches.cs`
- `src/Salon.Engine/StepTools.cs`
- `tests/Salon.Core.Tests/RealUseTests.cs`
- `tests/Salon.Engine.Tests/SubmoduleTests.cs`
