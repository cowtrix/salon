---
task: 20261214-1530-reviewed
address: SAL-TK-383
workflow: reviewed
steps: SAL-PL-33r
stopped: reviewed
started: 2026-12-14T04:30:38Z
ended: 2026-12-14T06:14:19Z
branch: sal/tk-383
base: 5b5f2f33572c1505f01ea7a2556770dfc025ec69
tokens: 347771
by-model: claude-opus-5-5=86820, claude-sonnet-5-5=174131
budget: 0
---

# Task 20261214-1530-reviewed

## Task

> This is the first step of plan SAL-PL-33 (docs/salon/plans/SAL-PL-33-one-place-makes-each-thing.md). Its aim is to make the tests start fewer programs: git stalls often on this machine. Your step's approved line is added to this brief and is the full specification. Below is where to work and what to watch.
>
> WHERE
> - tests/Salon.Engine.Tests/TestRepo.cs: the constructor starts six git calls (init, three config, add, commit), and `TryGit` starts "git" by name. tests/Salon.Host.Tests compiles this file through a `<Compile Include>` link, so any new source file that TestRepo needs must be linked in Salon.Host.Tests.csproj too.
> - tests/Salon.Core.Tests/SourceControl/GitSourceControlFixture.cs: `MakeRepository` and the private `Git` helper. The static constructor isolates git from the machine's configuration through process environment variables; the template must be made under that isolation too. `core.hooksPath` is set today to an empty folder of the fixture's own: each copy still needs its own such folder, not one in the template.
> - tests/Salon.Host.Tests/InstallSourceTests.cs (`GitRepository`) and tests/Salon.Engine.Tests/RepositoryListTests.cs (`Named`).
> - src/Salon.SourceControl.Git/GitProcess.cs: `Run` starts "git" by name. Keep what it does now with the environment: it removes `GitSourceControl.Variables` and every SALON_* variable, then applies the caller's values, which still win.
> - src/Salon.SourceControl.Git/Salon.SourceControl.Git.csproj: InternalsVisibleTo names only Salon.Engine.Tests; add Salon.Host.Tests and Salon.Core.Tests. The test helpers must start the same program with the same environment as GitProcess, so share that code and do not copy it.
>
> WATCH
> - First find out whether `git` on this machine's path really is a launcher that starts a second process; nobody has verified it. If it is not, leave GitProcess as it is, say so in your account, and do the template work.
> - If your tools cannot list processes or read the git installation, a temporary test can find out from inside: for instance, compare the environment that a `!` alias or a hook sees when git is started by name with what it sees when the real program is started directly. Remove temporary tests before you end.
> - Git marks object files read-only. A copy keeps the mark, and Dispose must clear it before deleting (TestRepo.Dispose and the fixture's `Clear` do so now).
> - tests/Salon.Core.Tests/TestTierTests.cs finds what starts a process by reading source text, through helpers. Tests that use TestRepo keep their `process` mark: they still start git through the engine.
>
> DONE
> - The solution builds and the tests pass.
> - A TestRepo of the default configuration starts no git to be set up; one with its own configuration starts two (`add`, `commit`) and has exactly one commit, which holds the configuration.
> - No copy's .git/config names a folder of a template or of another copy.
> - If GitProcess changed: a test on real git fails when a commit by salon cannot run a hook that needs a program only the launcher puts on PATH.
> - Your account gives the git process counts, before and after, for one default set-up and for one engine test that runs a `direct` task to its gate, counted with GIT_TRACE2 plus the launcher's processes.
>
> The step's line, as the user approved it: **Tests start fewer git processes.** In `tests/Salon.Engine.Tests/TestRepo.cs`, a test process makes the repository of the default configuration once, as a template, and each `TestRepo` of that configuration is a copy of the template's folder, so that setting one up starts no `git`. A `TestRepo` that is given its own configuration copies a second template, initialised and configured with no commit, writes its files and starts `add` and `commit`, so that the repository still has one commit, which holds the configuration. A test that needs a further commit makes the commit as now. `GitSourceControlFixture.MakeRepository` (`tests/Salon.Core.Tests/SourceControl`) copies a template of `init` and the four `config` calls, and starts `add` and `commit` for the files and the author that the test gives. `InstallSourceTests` and `RepositoryListTests` copy the template of an initialised repository where their repository is a plain one. A template is complete before the first copy, is in a folder with a random name, and is written to by no test. No copy's configuration names a folder of the template or of another copy, `core.hooksPath` included. A copy keeps the read-only mark that git puts on object files, and removing a copy or a template clears the mark first. The template is removed when the test process ends, as far as it can be. `GitProcess` (`src/Salon.SourceControl.Git/GitProcess.cs`) finds the real git program once and starts that program. On Windows, the `git.exe` on the path can be Git for Windows' launcher (`Git\cmd\git.exe`), which starts `Git\mingw64\bin\git.exe` as a second process. Where the real program is not found, `GitProcess` starts `git` from the path as now. The step reads what the installed launcher sets for the program that it starts, such as `PATH`, `HOME` and `MSYSTEM`, and `GitProcess` sets the same, so that a person's own commits, hooks, signing and credential helpers work as before. A test on real git fails where a hook that needs a program the launcher puts on `PATH` fails when salon commits. `TestRepo` and `GitSourceControlFixture` start the same program, which `Salon.SourceControl.Git` makes visible to `Salon.Engine.Tests`, `Salon.Host.Tests` and `Salon.Core.Tests`. If the step finds that the launcher starts no second process on the machine, the step says so and leaves `GitProcess` as it is. Setting up a `TestRepo` of the default configuration makes 6 `git` calls now, each two processes through the launcher, and none afterwards. A `TestRepo` with its own configuration makes 2 calls afterwards. The step's account gives the number of git processes that such a set-up and a typical engine test, one that runs a `direct` task to its gate, start before and after, counted with git's own trace (`GIT_TRACE2`) and with the launcher's processes added.
>
> This is step SAL-PL-33r of the plan in docs/salon/plans/SAL-PL-33-one-place-makes-each-thing.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: `SAL-PL-33r` is built and ticked: tests now copy template repositories, and salon starts the real git instead of the launcher. The build passes, and all `Salon.Engine.Tests` passed (2155). The contract, host and tier-scan tests I selected also passed; I did not run the whole suite.  **The launcher does start a second process here.** `Git\cmd\git.exe` and `Git\bin\git.exe` (2.45.2) each start `Git\mingw64\bin\git.exe` as a child process.  **What changed** - **Real git:** the new `src/Salon.SourceControl.Git/GitProgram.cs` finds it once. `GitProcess` and the test helpers both start it from there. - **What the launcher sets:** `MSYSTEM=MINGW64` always; `PATH` gets `mingw64\bin`, `usr\bin` and `HOME\bin` in front; `HOME` and `PLINK_PROTOCOL=ssh` only if unset. Your values passed to `GitProcess` are applied last and still win. - **Templates:** the new `tests/Salon.Engine.Tests/GitTemplate.cs` is linked into the Host and Core test projects. A default `TestRepo` starts no git, and one with its own configuration starts `add` and `commit`. - **Hooks folder:** the fixture now sets `core.hooksPath` to the relative `.git/no-hooks`, so each copy has its own and needs no git call. - **Tests added:** a real-git test where a commit hook needs a program the launcher puts on `PATH`; I checked that it fails without the new environment. There is also a small first-tier test of how the launcher is detected.  **Git process counts**  The calls were counted with `GIT_TRACE2_EVENT`. The launcher's processes are added by calculation, assuming `Git\cmd` comes first on `PATH`.  \| \| Before \| After \| \|---\|---\|---\| \| Default set-up \| 13 (6 calls × 2, plus 1 `git maintenance`) \| 0 \| \| Own-configuration set-up \| 13 \| 3 (2 calls, plus 1 `git maintenance`) \| \| `direct` task to its gate, set-up included \| 156 (13 + 143) \| 76 (0 + 76) \|  The task itself makes 68 calls, and git starts 7 more processes of its own. One of the 68 is the `git --version` check, which runs through the shell and so still goes through the launcher.  **Not verified** - **Launcher counts in practice:** the test processes here already have `mingw64\bin` first on `PATH`, so no launcher ran while counting. - **Your own setup:** I did not try your signing or credential helpers. The environment matches what I observed the launcher set. - **Other installs:** only the 64-bit install on this machine was checked. The ARM64 and 32-bit folder names are handled but untried. - **Template cleanup:** no template folders were left after my runs, but a killed test process would leave its own.  **Also worth knowing** - **Where the launcher mattered:** real git adds the same folders itself when `MSYSTEM` is unset. The new environment only makes a difference to hooks when `MSYSTEM` is already set. - **Other git callers:** `Installer`, `EvalCommand` and `TaskEvals` still start `git` by name. They were outside this step. - **Project references:** none added; `Salon.SourceControl.Git` now also makes its internals visible to the Host and Core tests. | 174131 | 7d38acdf |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | passed: - No fault that needs the change sent back. The diff builds all of SAL-PL-33r, so the tick is right. I ran the tests of the changed files and a wider set that uses TestRepo: 162 and 120 passed, none failed. They include the process-tier tests on real git: GitSourceControlTests, the source control contract, RepositoryListTests, InstallSourceTests, DriverTests, EndToEndOnGitTests, SimulatedVersusGitTests and TaskLockTests. I did not run the whole process tier. - Checked by reading: a TestRepo of the default configuration only copies files. One with its own configuration starts `add` and `commit`. Templates are complete before the first copy (Lazy), and are in folders with random names. File.Copy keeps the read-only mark, and GitTemplate.Remove clears it. No `config` value names a folder of a template or a copy; `core.hooksPath` is the relative `.git/no-hooks`. GitProgram.StartInfo still removes GIT_DIR, GIT_WORK_TREE, GIT_INDEX_FILE and SALON_*, and the caller's values are still applied last. - Note, not blocking: tests/Salon.Engine.Tests/GitSourceControlTests.cs, `A_hook_run_by_salons_commit_finds_what_the_launcher_puts_on_the_path`, returns early and counts as passed where no `cmd\git.exe` is beside the real git. On such a Windows machine it proves nothing and does not say so. It also commits through GitProcess with its own arguments, not through GitSourceControl's commit. That is enough, because the environment is set in GitProcess. - Not verified: I could not read the Git installation or list processes. That the launcher starts a second process, and the exact values it sets (PATH order, HOME, MSYSTEM, PLINK_PROTOCOL), rest on the author's account. So do the process counts, whose launcher part the author calculated and did not observe. Signing and credential helpers were not tried by the author or by me. - Left outside the step, as the author says: src/Salon.Cli/Installer.cs, src/Salon.Cli/EvalCommand.cs and the eval tasks still start `git` by name, so they still go through the launcher. The driver's `git --version` check does too. | 173640 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `237001AAD9568A9E`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 7,203 tests passed

## Tool calls

- implement attempt 1: `test` 12, `report` 7, `delete` 2, `build` 2, `plan_step` 1, 1 refused
- review attempt 1: `test` 2

## Friction

- broke off: implement attempt 1: `test` could not be carried out: "git ls-files --others --ignored --exclude-standard -z failed (1073807364):"
- refused: implement attempt 1: `report` refused once: "'Salon.Engine.Tests.ProbeTemporaryTests.Config' is not a failed test of call 2 (test). Failed tests it lists include: Salon.Engine.Tests.ProbeTemporaryTests.Launcher."
- review finding: review attempt 1: passed with findings: "- No fault that needs the change sent back. The diff builds all of SAL-PL-33r, so the tick is right. I ran the tests of the changed files and a wider set that uses TestRepo: 162 and 120 passed, none failed. They include the process-tier tests on real git: GitSourceControlTests, the source control contract, RepositoryListTests, InstallSourceTests, DriverTests, EndToEndOnGitTests, SimulatedVersusGitTests and TaskLockTests. I did not run the whole process tier. - Checked by reading: a TestRepo of the default configuration only copies files. One with its own configuration starts `add` and `commit`. Templates are complete before the first copy (Lazy), and are in folders with random names. File.Copy keeps the read-only mark, and GitTemplate.Remove clears it. No `config` value names a folder of a template or a copy; `core.hooksPath` is the relative `.git/no-hooks`. GitProgram.StartInfo still removes GIT_DIR, GIT_WORK_TREE, GIT_INDEX_FILE and SALON_*, and the caller's values are still applied last. - Note, not blocking: tests/Salon.Engine.Tests/GitSourceControlTests.cs, `A_hook_run_by_salons_commit_finds_what_the_launcher_puts_on_the_path`, returns early and counts as passed where no `cmd\git.exe` is beside the real git. On such a Windows machine it proves nothing and does not say so. It also commits through GitProcess with its own arguments, not through GitSourceControl's commit. That is enough, because the environment is set in GitProcess. - Not verified: I could not read the Git installation or list processes. That the launcher starts a second process, and the exact values it sets (PATH order, HOME, MSYSTEM, PLINK_PROTOCOL), rest on the author's account. So do the process counts, whose launcher part the author calculated and did not observe. Signing and credential helpers were not tried by the author or by me. - Left outside the step, as the author says: src/Salon.Cli/Installer.cs, src/Salon.Cli/EvalCommand.cs and the eval tasks still start `git` by name, so they still go through the launcher. The driver's `git --version` check does too."

## Files reported changed

- `src/Salon.SourceControl.Git/GitProcess.cs`
- `src/Salon.SourceControl.Git/GitProgram.cs`
- `src/Salon.SourceControl.Git/Salon.SourceControl.Git.csproj`
- `tests/Salon.Core.Tests/Salon.Core.Tests.csproj`
- `tests/Salon.Core.Tests/SourceControl/GitSourceControlFixture.cs`
- `tests/Salon.Engine.Tests/GitProgramTests.cs`
- `tests/Salon.Engine.Tests/GitSourceControlTests.cs`
- `tests/Salon.Engine.Tests/GitTemplate.cs`
- `tests/Salon.Engine.Tests/ProbeTemporaryTests.cs`
- `tests/Salon.Engine.Tests/RepositoryListTests.cs`
- `tests/Salon.Engine.Tests/TempCountTests.cs`
- `tests/Salon.Engine.Tests/TempLauncherProbeTests.cs`
- `tests/Salon.Engine.Tests/TestRepo.cs`
- `tests/Salon.Host.Tests/InstallSourceTests.cs`
- `tests/Salon.Host.Tests/Salon.Host.Tests.csproj`
