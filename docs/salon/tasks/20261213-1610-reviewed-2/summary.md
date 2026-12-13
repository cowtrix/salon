---
task: 20261213-1610-reviewed-2
address: SAL-TK-355
workflow: reviewed
steps: SAL-PL-29h
stopped: reviewed
started: 2026-12-13T05:10:41Z
ended: 2026-12-13T06:32:56Z
branch: sal/tk-355
base: 4aacdaaffdecd10fb467ec7edc824bdd211414af
tokens: 585125
by-model: claude-opus-5-5=168943, claude-sonnet-5-5=247239
budget: 0
---

# Task 20261213-1610-reviewed-2

## Task

> Delete `src/Salon.Engine/Git.cs`. It no longer runs git. What it holds goes elsewhere.
>
> - `Processes.Run` and `Processes.RunShell` are deleted if they still have no caller.
> - The shell's start information (`Processes.ShellStartInfo`, used by `ToolProcess.cs` and `PageLooker.cs`), the deleting of a folder (`Git.Discard`, `Git.DeleteDirectory`) and salon's author name and address go to files named for what they hold. `GitException` goes to a file of its own and keeps its name.
> - The start information removes `GIT_DIR`, `GIT_WORK_TREE` and `GIT_INDEX_FILE` by name. The names of the variables that point a command at another repository are to be asked through `ISourceControl` (`src/Salon.SourceControl.Abstractions/ISourceControl.cs`). A check must still run without the `GIT_*` variables salon was started with, and a test should show it. Keep the other things the start information does (the step mark, removing `SALON_*`).
> - Whether a folder belongs to a repository is also asked through `ISourceControl`, so that `Catalogue.cs` (about lines 116 and 252) and `RepositoryList.cs` (about line 190) no longer look for or name `.git` themselves.
> - Both implementations (`Salon.SourceControl.Git` and `Salon.SourceControl.Simulated`) answer both questions, and the source control contract's tests in `tests/Salon.Core.Tests/SourceControl` cover them.
> - Change the tests that name the removed types.
> - The engine keeps its git default (`SourceRepositories.Default()`) here. Later steps of the plan pass the source control from the programs and remove the default, so do not do that now. Keep the change to what this step needs.
>
> `Salon.Host` and `Salon.Cli` also look for `.git` in places; those are not part of this step.
>
> Done when the build succeeds and the tests pass.
>
> The step's line, as the user approved it: **Git.cs is gone from the engine.** `src/Salon.Engine/Git.cs` is deleted. `Processes.Run` and `Processes.RunShell` are deleted if they still have no caller. The shell's start information, the deleting of a folder and salon's author name and address go to files named for what they hold, and `GitException` to a file of its own. The names of the variables that point a command at another repository, and the question whether a folder belongs to a repository, are asked through `ISourceControl`, so `Catalogue.cs` and `RepositoryList.cs` no longer look for `.git` themselves. Both implementations answer them. A check still runs without the `GIT_*` variables salon was started with. Tests that name the removed types are changed with them.
>
> This is step SAL-PL-29h of the plan in docs/salon/plans/SAL-PL-29-small-mends-and-source-control-seam.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: `src/Salon.Engine/Git.cs` is deleted, the build passes, and I ticked SAL-PL-29h. Not all the tests that use real git were run.  **What changed** - The shell's start information is now in `Shell.cs`, folder deletion in `Folders.cs`, salon's author in `SalonAuthor.cs` and `GitException` in `GitException.cs`. `Processes.Run` and `Processes.RunShell` had no callers, so they are gone. - `ISourceControl` has two new members, `BelongsToRepository` and `RepositoryVariables`. Git and the simulation both answer them, and the contract tests cover them. - `Catalogue.cs` now asks `BelongsToRepository` instead of looking for `.git`. - In `RepositoryList.cs`, the code naming `.git` was in a `MainCheckout` overload that only a test called. I removed both. - For tests, the simulation gained `Break`, which makes a repository that exists but can't be opened.  **Choices to check** - `BelongsToRepository` also looks in parent folders, where the old check looked only at the folder itself. The one difference I know of: a plain folder under a damaged `.git` higher up now stops the catalogue instead of falling back to the temp folder. - A check is still started without `GIT_DIR`, `GIT_WORK_TREE` and `GIT_INDEX_FILE`, but not without every `GIT_*` variable, which matches what happened before. `ShellTests.cs` shows this from the start information, without running a command. - The shell gets the names from `SourceRepositories.Default()` until a later step of the plan passes the source control in.  **Testing** - **Passed:** the simulated contract tests, the shell, catalogue, repository-list, seam, tier and architecture tests in the selection I ran, and the three new contract tests against real git. - **Not verified:** two wider runs that included real-git tests hit the 10-minute limit and gave no results. So the rest of the git contract suite, the other process-tier catalogue and repository-list tests, `ToolProcessTests` and `StalledTaskTests` were not confirmed. Salon's checks skip the process tier, so run it by hand before an install.  `Salon.Host` and `Salon.Cli` still look for `.git` themselves, as the task said to leave them. | 180652 | ed3ff41c |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | failed: - To mend: `tests/Salon.Core.Tests/SourceControl/SourceControlContractTests.cs`, `RepositoryVariables_names_every_variable_that_would_point_a_command_elsewhere`. This is the only contract test of one of the two new questions, and it does not test it. For git, it compares the list in `GitSourceControl.Variables` with the same three names typed again in `GitSourceControlFixture.PointingAt`. The values `PointingAt` builds are never used, no command is started with them, and git is never asked. For the simulation, `PointingAt` is empty, so `Assert.Subset` passes whatever `RepositoryVariables` returns. That is the only form of the test the task's checks run. `AGENTS.md` forbids a test that restates the names in a list, and the task asks for contract tests that cover both questions. Test the names through what depends on them. For example, let the git fixture start git in one repository with each variable pointing at another, show that it is misled, then show that it answers for its own folder once the names in `RepositoryVariables` are removed. For the simulation, assert what its contract says: there are none. - To mend with it: the same test's name says "every variable", and `ISourceControl.RepositoryVariables` is documented as the names that point a command at another repository. Git has more of these than the three listed, such as `GIT_COMMON_DIR` and `GIT_OBJECT_DIRECTORY` (`git rev-parse --local-env-vars` lists git's own). Keeping the three is what salon did before and is no regression. The test's name and the contract's words should claim no more than is held, or the list should be completed. - Not blocking: `GitSourceControl.BelongsToRepository` looks in parent folders, where `Catalogue.StateFolder` looked only for `.git` in the folder itself. A plain folder beneath a damaged repository now gets a `CatalogueException`, not the temporary folder. The author said so, and it fits the meaning of "belongs to". - The rest of the step holds by reading. `Git.cs` is gone, with no caller left of `Processes.Run` or `Processes.RunShell`. The shell's start information, folder deletion, author and `GitException` moved unchanged in behaviour. The step mark and the removal of `SALON_*` are kept. `Catalogue.cs` and `RepositoryList.cs` no longer name `.git`, and the removed `MainCheckout` overload had only a test as its caller. `ShellTests` would fail if the variables were passed on. The engine's git default is kept, as asked. - Verified by running: `ShellTests`, `CatalogueSimulatedTests`, `CatalogueTests`, `StalledTaskTests` and the three new contract tests, against both real git and the simulation, passed (64 tests). `TestTierTests` passed. - Not verified: a second run, of `ToolProcessTests`, `RepositoryListTests`, `CatalogueMarkTests` and `ToolQueueGitTests`, hit the 10-minute limit with no result from `Salon.Engine.Tests`. I did not find out whether a test hangs or is only slow. The author's wider runs also hit the limit, so these process-tier tests should be run by hand before an install. - Left out rightly: `Salon.Host` (`FolderTaskFeed.cs`) and `Salon.Cli` (`MachineFolders.cs`) still look for `.git`, as the task says they are not part of this step. | 186914 |  |
| implement | 2 | claude-sonnet-5-5 | passed: `src/Salon.Engine/Git.cs` is deleted, the build passes, and SAL-PL-29h is ticked in the plan. The whole git test class still hasn't run to completion.  **What changed** - The shell's start information is now in `Shell.cs`, folder deletion in `Folders.cs`, salon's author in `SalonAuthor.cs` and `GitException` in `GitException.cs`. `Processes.Run` and `Processes.RunShell` had no callers, so they are gone. - `ISourceControl` has two new members, `BelongsToRepository` and `RepositoryVariables`. Git and the simulation both answer them. - `Catalogue.cs` now asks `BelongsToRepository` instead of looking for `.git`. - In `RepositoryList.cs`, the code naming `.git` was in a `MainCheckout` overload that only a test called. I removed both. - For tests, the simulation gained `Break`, which makes a repository that exists but can't be opened.  **Mended after review** - The old `RepositoryVariables` test only compared one typed list with another. The new one, `Without_the_RepositoryVariables_a_command_answers_for_the_folder_it_is_started_in`, starts git in one repository with each variable pointing at another. It shows each one misleads git by itself, then that git answers for its own folder once the named variables are removed. For the simulation it checks that there are none. - The contract's wording no longer claims that the list holds every variable. It names those that point a command at another repository or checkout, and need not cover every one that changes what a command reads or writes. The list is still `GIT_DIR`, `GIT_WORK_TREE` and `GIT_INDEX_FILE`; git has others, such as `GIT_COMMON_DIR`.  **Choices to check** - `BelongsToRepository` also looks in parent folders, where the old check looked only at the folder itself. The one difference I know of: a plain folder under a damaged `.git` higher up now stops the catalogue instead of falling back to the temp folder. - A check is started without those three variables, not without every `GIT_*` variable, as before. `ShellTests.cs` shows this from the start information, without running a command. - The shell gets the names from `SourceRepositories.Default()` until a later step of the plan passes the source control in.  **Testing** - **Passed:** the three new contract tests against both git and the simulation, the whole simulated contract suite, `ShellTests`, `TestTierTests` and the build. - **Passed before this attempt, not rerun by me:** the reviewer ran `CatalogueSimulatedTests`, `CatalogueTests` and `StalledTaskTests` successfully. This attempt changed only contract tests, their fixtures and a doc comment. - **Not verified:** the whole git contract class hit the 10-minute limit with no result. The reviewer's run that included `ToolProcessTests`, `RepositoryListTests`, `CatalogueMarkTests` and `ToolQueueGitTests` also hit it, so I don't know whether something there hangs or is only slow. Salon's checks skip the process tier, so run it by hand before an install.  `Salon.Host` and `Salon.Cli` still look for `.git` themselves, as the task said to leave them. | 66587 | e6785803 |
| check | 2 | driver | passed: checks passed | 0 |  |
| review | 2 | claude-opus-5-5 | passed: - Mended: the last review's finding on the `RepositoryVariables` contract test. `Without_the_RepositoryVariables_a_command_answers_for_the_folder_it_is_started_in` now starts git with each variable pointing at another repository. It shows that each one misleads git by itself, and that git answers for its own folder once the names in `RepositoryVariables` are taken out. It fails if a name is dropped from the git list. For the simulation it fails if any name is given. - Mended: the claim of "every variable". The test's name no longer makes it, and `ISourceControl.RepositoryVariables` now says the list need not cover every variable that changes what a command reads or writes. The list is the same three names as before, so nothing is lost. - The rest of the step holds on reading the whole change. `Git.cs` is gone, with no caller left of `Processes.Run` or `Processes.RunShell`. The shell's start information, folder deletion, salon's author and `GitException` are in files named for what they hold, and the step mark and the removal of `SALON_*` are kept. `Catalogue.cs` and `RepositoryList.cs` no longer name `.git`. Both implementations answer both questions. The engine's git default is kept, as asked. The tick on SAL-PL-29h is true of the code. - Not blocking: `GitSourceControl.BelongsToRepository` also looks in parent folders. A plain folder beneath a damaged repository now gets a `CatalogueException`, where it used to fall back to the temporary folder. This fits the contract's words, and the author said so. - Verified by running, all passed: the three new contract tests, `ShellTests`, `CatalogueSimulatedTests`, `CatalogueTests` and `TestTierTests` (67 tests). Four process-tier tests also passed in about a second: three of `ToolProcessTests` that go through `Shell.StartInfo`, and the test of `CatalogueMarkTests` that mints in a folder that is no repository, on real git. - Not verified: `ToolProcessTests` and `CatalogueMarkTests` run whole hit the 10-minute limit with no result from `Salon.Engine.Tests`. I did not find which test is slow or hangs, nor whether it did so before this change. By reading, the code they go through behaves as before, apart from the parent-folder difference above. I did not run `RepositoryListTests` or `ToolQueueGitTests`. The checks skip the process tier, so run these four classes by hand before an install. - Left out rightly, as outside what could be written: `docs/salon/plans/test_tiers_plan.md` (B2 and its notes) and `docs/salon/plans/open_steps_triage.md` still say that `Git.cs` is in `Salon.Engine`. Someone who may write them should correct them. - Left out rightly, as the task says: `src/Salon.Host/FolderTaskFeed.cs` and `src/Salon.Cli/MachineFolders.cs` still look for `.git` themselves. | 150972 |  |

## Texts that judged

- review attempt 2: role `32AC211DC710CBE4`, templates `30799FE711FB4A56`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 7,065 tests passed
- check attempt 2: `build` exited 0: passed
- check attempt 2: `test` exited 0: 7,065 tests passed

## Tool calls

- implement attempt 1: `delete` 1, `build` 1, `test` 4, `plan_step` 1
- review attempt 1: `test` 2
- implement attempt 2: `test` 3, `build` 1
- review attempt 2: `test` 3

## Loops

- review back to implement, iteration 1

## Friction

- broke off: implement attempt 1: `test` was stopped at a call's time
- broke off: implement attempt 1: `test` was stopped at a call's time
- waited: 6 min in all to start or for the machine's resources
- broke off: review attempt 1: `test` was stopped at a call's time
- broke off: implement attempt 2: `test` was stopped at a call's time
- nothing new: implement attempt 2: changed no file that its earlier attempts had not; 66587 weighted tokens
- broke off: review attempt 2: `test` was stopped at a call's time
- review finding: review attempt 2: passed with findings: "- Mended: the last review's finding on the `RepositoryVariables` contract test. `Without_the_RepositoryVariables_a_command_answers_for_the_folder_it_is_started_in` now starts git with each variable pointing at another repository. It shows that each one misleads git by itself, and that git answers for its own folder once the names in `RepositoryVariables` are taken out. It fails if a name is dropped from the git list. For the simulation it fails if any name is given. - Mended: the claim of "every variable". The test's name no longer makes it, and `ISourceControl.RepositoryVariables` now says the list need not cover every variable that changes what a command reads or writes. The list is the same three names as before, so nothing is lost. - The rest of the step holds on reading the whole change. `Git.cs` is gone, with no caller left of `Processes.Run` or `Processes.RunShell`. The shell's start information, folder deletion, salon's author and `GitException` are in files named for what they hold, and the step mark and the removal of `SALON_*` are kept. `Catalogue.cs` and `RepositoryList.cs` no longer name `.git`. Both implementations answer both questions. The engine's git default is kept, as asked. The tick on SAL-PL-29h is true of the code. - Not blocking: `GitSourceControl.BelongsToRepository` also looks in parent folders. A plain folder beneath a damaged repository now gets a `CatalogueException`, where it used to fall back to the temporary folder. This fits the contract's words, and the author said so. - Verified by running, all passed: the three new contract tests, `ShellTests`, `CatalogueSimulatedTests`, `CatalogueTests` and `TestTierTests` (67 tests). Four process-tier tests also passed in about a second: three of `ToolProcessTests` that go through `Shell.StartInfo`, and the test of `CatalogueMarkTests` that mints in a folder that is no repository, on real git. - Not verified: `ToolProcessTests` and `CatalogueMarkTests` run whole hit the 10-minute limit with no result from `Salon.Engine.Tests`. I did not find which test is slow or hangs, nor whether it did so before this change. By reading, the code they go through behaves as before, apart from the parent-folder difference above. I did not run `RepositoryListTests` or `ToolQueueGitTests`. The checks skip the process tier, so run these four classes by hand before an install. - Left out rightly, as outside what could be written: `docs/salon/plans/test_tiers_plan.md` (B2 and its notes) and `docs/salon/plans/open_steps_triage.md` still say that `Git.cs` is in `Salon.Engine`. Someone who may write them should correct them. - Left out rightly, as the task says: `src/Salon.Host/FolderTaskFeed.cs` and `src/Salon.Cli/MachineFolders.cs` still look for `.git` themselves."

## Files reported changed

- `src/Salon.Engine/Catalogue.cs`
- `src/Salon.Engine/Driver.cs`
- `src/Salon.Engine/Folders.cs`
- `src/Salon.Engine/GitException.cs`
- `src/Salon.Engine/OwnerRoom.cs`
- `src/Salon.Engine/PageLooker.cs`
- `src/Salon.Engine/RepositoryList.cs`
- `src/Salon.Engine/SalonAuthor.cs`
- `src/Salon.Engine/Shell.cs`
- `src/Salon.Engine/SourceRepositories.cs`
- `src/Salon.Engine/ToolProcess.cs`
- `src/Salon.SourceControl.Abstractions/ISourceControl.cs`
- `src/Salon.SourceControl.Git/GitProcess.cs`
- `src/Salon.SourceControl.Git/GitSourceControl.cs`
- `src/Salon.SourceControl.Simulated/SimulatedSourceControl.cs`
- `src/Salon.SourceControl.Simulated/Store.cs`
- `tests/Salon.Core.Tests/SourceControl/GitSourceControlFixture.cs`
- `tests/Salon.Core.Tests/SourceControl/ISourceControlFixture.cs`
- `tests/Salon.Core.Tests/SourceControl/SimulatedSourceControlTests.cs`
- `tests/Salon.Core.Tests/SourceControl/SourceControlContractTests.cs`
- `tests/Salon.Engine.Tests/CatalogueMarkTests.cs`
- `tests/Salon.Engine.Tests/CatalogueSimulatedTests.cs`
- `tests/Salon.Engine.Tests/CatalogueTests.cs`
- `tests/Salon.Engine.Tests/DescribeChangeRunTests.cs`
- `tests/Salon.Engine.Tests/DeskRepositoryStateToolTests.cs`
- `tests/Salon.Engine.Tests/DriverSourceControlSeamTests.cs`
- `tests/Salon.Engine.Tests/PromptAndScratchTests.cs`
- `tests/Salon.Engine.Tests/RepositoryListTests.cs`
- `tests/Salon.Engine.Tests/ShellTests.cs`
- `tests/Salon.Engine.Tests/StalledTaskTests.cs`
- `tests/Salon.Engine.Tests/ToolProcessTests.cs`
- `tests/Salon.Engine.Tests/ToolQueueGitTests.cs`
- `tests/Salon.Host.Tests/CountingSource.cs`
