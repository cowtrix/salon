---
task: 20261227-1341-reviewed-2
address: SAL-TK-1010
workflow: reviewed
steps: SAL-PL-92c
stopped: reviewed
started: 2026-12-27T02:42:05Z
ended: 2026-12-27T03:13:33Z
branch: sal/tk-1010
base: 45903e949ac46b8db2aff290c38105de84a1ffb2
tokens: 231719
by-model: claude-opus-5-6=67790, claude-sonnet-5-6=96139
budget: 0
---

# Task 20261227-1341-reviewed-2

## Task

> **What is there.** `IRepository.FillSubmodules(folder, commit)` (`src/Salon.SourceControl.Abstractions/ISourceControl.cs`) writes each submodule's files into a folder that already holds the commit's own files. It answers a list of `Submodule(Path, Filled)` (`Types.cs`); `Filled` is false for one the main checkout never initialised. For a recorded commit that the submodule's repository lacks, it throws `SourceControlException` with a message naming the path, the commit and the `git -C <path> fetch` to run. With no `.gitmodules` in the folder it answers an empty list and starts no git. It needs no `.git` in the folder.
>
> **Where.** `Installer.Export` in `src/Salon.Cli/Installer.cs` unpacks the archive into `work/sources` and checks that `src/Salon.Cli` is there. Fill that folder at the end of `Export`, with `hash`, on the repository opened through `GitSourceControl` (`Salon.Cli` references its project already). `InstallAsync` calls `Export` before the first `Publish`, and its `finally` removes `work`, so a throw needs no clean-up of its own. Nor does it need a catch: `Program` ends a command with the message of whatever exception reaches it.
>
> Name each submodule that is not filled on `InstallAsync`'s `output`, in the manner of the "note: …" lines already written there. `Export` has no writer today, so give it one or have it answer the list.
>
> **Test.** `Export` is private; make it internal, as `Salon.Cli.csproj` already shows its internals to `Salon.Host.Tests`. Put the test in the class `InstallSourceTests` (`tests/Salon.Host.Tests/InstallSourceTests.cs`) and use its helpers `GitRepository(name, salon: true)`, `Git`, `Folder` and `ForceDelete`. That class has the `process` trait and is in both lists of `tests/Salon.Core.Tests/RealUseTests.cs`, so a test there needs no change to the lists; only a new class would. Besides the submodule's file being in the sources, cover the submodule that is not initialised being named, and the missing commit's message.
>
> To add a submodule from a local folder git needs `-c protocol.file.allow=always` on `submodule add` and `submodule update`. `tests/Salon.Core.Tests/SourceControl/GitSourceControlFixture.cs` shows how (`AddSubmodule`, `CommitPointer`, `Deinitialise`); it is internal to that project, so copy the way and not the class.
>
> No check of the task runs the `process` tier. Run `InstallSourceTests` with the `test` tool and `everyTier` true, and say in your account what you ran and how it ended: the person reads that account at the gate.
>
> **Manual.** `docs/salon/manual/installing.md`, in the list that holds "Uncommitted changes are never installed."
>
> The step's line, as the user approved it: **Install fills salon's submodules.** `Installer.Export` (`src/Salon.Cli/Installer.cs`) calls the member of `SAL-PL-92a` on the folder that holds the unpacked archive, before anything is published. A submodule not initialised in salon's main checkout is named in the install's output, and a missing commit ends the install with the message of `SAL-PL-92a`. `installing.md` says so. A test beside `InstallSourceTests` calls `Export` on a real repository with a submodule and catches a submodule's file missing from the sources.
>
> This is step SAL-PL-92c of the plan in docs/salon/plans/SAL-PL-92-git-submodules.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-6 (high) | passed: `salon install` now fills the commit's submodules into the unpacked sources before anything is published, so `SAL-PL-92c` is done and ticked in the plan.  **What changed** - `src/Salon.Cli/Installer.cs`: `Export` fills the folder at the commit being installed. A submodule not initialised in the main checkout gets a `note: …` line in the output. A missing recorded commit ends the install with the message from `SAL-PL-92a`. - `tests/Salon.Host.Tests/InstallSourceTests.cs`: two tests on real repositories. One checks that a submodule's file is in the sources and that an uninitialised submodule is named. The other checks that a missing commit stops the export and says which `git fetch` to run. - `docs/salon/manual/installing.md`: says the same in the list you pointed to.  **A file the plan does not list:** I changed one line of `src/Salon.Cli/Program.cs` to pass the registered source control to the installer. The installer can't create its own `GitSourceControl`, because `RegisteredThingsSourceTests` forbids it. `RealUseTests.cs` needed no change.  **What I ran**, all passing after a clean build: - With `everyTier` true: `InstallSourceTests`, `InstallSourceArgumentTests`, `RegisteredThingsSourceTests`, `RealUseTests`, `TestTierTests`, `ArchitectureTests` and `DriverSourceControlSourceTests`. - Also with `everyTier` true: `InstallSourceInstalledTests` (3 passed), which runs real installs.  I did not run the rest of the `process` and `slow` tests.  If the version being installed is already built and the launcher is in place, nothing is unpacked, so no submodule note appears. | 96139 | 1f235109 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-6 (high) | passed: - follow-up: Initialising a submodule later does not rebuild the version   `InstallAsync` (src/Salon.Cli/Installer.cs) skips `Export` and `Publish` where `versions/<version>` has its complete marker and the launcher is there. A commit that was built with the note "the submodule X is not initialised" is therefore kept as it is: after `git submodule update --init` in the main checkout, `salon install` of the same commit puts the build without X's files in use again, with no note. The step did not ask for this, and a build that needs the files would normally fail and leave no version. Either let installing.md say to delete the version's folder and install again, or do not treat such a version as built. | 135580 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `6AC869F870C4D1CC`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 11,801 tests passed

## Tool calls

- implement attempt 1: `read_file` 9, `search_files` 20, `build` 1, `test` 2, `plan_step` 1
- review attempt 1: `read_file` 5, `search_files` 5, `test` 1

## Friction

- waited: 15 min in all to start or for the machine's resources
- review finding: review attempt 1: passed with findings: "- follow-up: Initialising a submodule later does not rebuild the version   `InstallAsync` (src/Salon.Cli/Installer.cs) skips `Export` and `Publish` where `versions/<version>` has its complete marker and the launcher is there. A commit that was built with the note "the submodule X is not initialised" is therefore kept as it is: after `git submodule update --init` in the main checkout, `salon install` of the same commit puts the build without X's files in use again, with no note. The step did not ask for this, and a build that needs the files would normally fail and leave no version. Either let installing.md say to delete the version's folder and install again, or do not treat such a version as built."

## Files reported changed

- `docs/salon/manual/installing.md`
- `src/Salon.Cli/Installer.cs`
- `src/Salon.Cli/Program.cs`
- `tests/Salon.Host.Tests/InstallSourceTests.cs`
