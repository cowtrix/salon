---
task: 20261226-1208-reviewed-3
address: SAL-TK-916
workflow: reviewed
steps: SAL-PL-86j
stopped: reviewed
started: 2026-12-26T01:08:13Z
ended: 2026-12-26T01:55:14Z
branch: sal/tk-916
base: 4dba710c59a7fd9bbf6d75819564e312ce9416a5
tokens: 212923
by-model: claude-opus-5-6=58764, claude-sonnet-5-6=95395
budget: 0
---

# Task 20261226-1208-reviewed-3

## Task

> Where to start, with what was read there:
>
> - `src/Salon.SourceControl.Git/GitSourceControl.cs`, `CommitAll`: it runs `git add --all` in the working copy, answers null where `git diff --cached --quiet` finds nothing, and then commits. A rename that git does not see therefore gives no commit at all where it is the only change.
>
> First show the fault. It comes from a friction report of 2026-12-17 and has not been reproduced since. Write the test first and run it against the code as it is. If git already records the new name, say so in your account, keep the test, and change nothing in `CommitAll`. Do not invent a fix.
>
> Where the fault is real, cover these:
>
> - a file renamed only by case, alone and together with a change of its content
> - a folder renamed only by case
> - a rename by case beside other changes, which must still be committed as now
>
> Where the file system tells case apart, two files whose names differ only by case are two files. A fix must not drop either of them there.
>
> `ChangedPaths` in the same file is what salon reports as changed. Look at whether it names such a rename. If it does not, say so in your account as a finding, and do not widen the step.
>
> Tests: the new file is `tests/Salon.Engine.Tests/CaseRenameTests.cs`. Copy the set-up of `tests/Salon.Engine.Tests/GitSourceControlTests.cs`: its `TestRepo`, its `Scratch` folder, its `[Trait("Tier", "process")]`, and the test there that calls `AddWorkingCopy` and then `CommitAll` with `TestMessages.Said`. Read the names back from the commit itself and compare them by exact case. The file on disk does not show what git recorded.
>
> Done when a commit made by salon on Windows after such a rename holds the new name and not the old one, or when the test shows that it already does.
>
> The step's line, as the user approved it: **A rename only of case is committed.** A file that an author renames only by the case of its name has the new case in salon's commit on Windows (`GitSourceControl`, at its `add --all`), where git keeps the old path today. A test is to catch a commit that holds the old name after the rename.
>
> This is step SAL-PL-86j of the plan in docs/salon/plans/SAL-PL-86-recorded-friction-fixes.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-6 (high) | passed: salon's commit of a step now holds a file or folder renamed only by case under its new name. I ticked `SAL-PL-86j`.  **The fault was real.** I ran the new test against the old code on Windows and 5 of its 7 cases failed. A case-only rename alone gave no commit. With a content change or other changes, the commit kept the old name. The other 2 cases check that names already held in two cases are both kept, and they passed.  **The fix** is in `src/Salon.SourceControl.Git/GitSourceControl.cs`. After `git add --all`, `CommitAll` compares each staged path with the name on disk. Where only the case differs, it enters the staged mode and content again under the disk name. It does not re-add the file from disk, because that would lose the executable bit on Windows and drop a tracked file that an ignore rule covers.  Where a file or folder is already tracked in two cases, both are left alone. On a file system that tells case apart, both exist on disk, so neither counts as renamed.  **Tests:** `CaseRenameTests`, `GitSourceControlTests` and `RealUseTests` pass on the final code. An earlier run of `SimulatedVersusGitTests`, `TestTierTests` and `EndToEndOnGitTests` also passed; after it I only rewrote a small helper and removed a temporary probe.  **A file the plan does not list:** I added `CaseRenameTests` to the list of classes that use real git in `tests/Salon.Core.Tests/RealUseTests.cs`, which fails otherwise.  **Finding: `ChangedPaths` does not name such a rename.** It returns nothing for a rename alone, and only the old path when the content changed too. I confirmed this with a temporary assertion and left it unchanged, as asked. It matters more now: - The step's list of changed files leaves the rename out. - The write-scope check and put-back do not see it. - A `build`, `test` or `look` command that renamed a file by case outside the step's scope would now have that rename committed. Before, it was silently dropped.  **Not verified:** nothing ran on a file system that tells case apart. I also did not check how the main checkout on Windows looks after taking such a commit, for example whether a folder keeps its old case on disk. | 95395 | 0048cb00 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-6 (high) | passed: - follow-up: ChangedPaths misses a rename that CommitAll now commits   `ChangedPaths` (GitSourceControl.cs:697) reads `git status`, which does not see a case-only rename on Windows. The author reports that it gives nothing for a rename alone, and only the old path when the content changed too. The task said to report this and not widen the step, so it is no fault of the change. Before the change such a rename was dropped; now it reaches the commit. Three things in the code follow from that:   - `Driver.cs:3570` takes its scope and protected-path check, and what it puts back, from `ChangedPaths`. A case-only rename made by a build, test or look command, outside the step's scope or on a protected path, is therefore committed without being refused or put back.   - `StepFinished.Files` is built from the same list, so it can be empty for a step that has a commit.   - `SAL-PL-86k` is to compare an author's claimed renames with those recorded paths. As they stand, it would tell the reviewer that a true case-only rename did not happen. This should be mended before or within `SAL-PL-86k`.   The contract in `ISourceControl.cs` says of `ChangedPaths` that a rename is its two paths, so the git adapter does not keep it here. - unverified: Case renames of letters outside ASCII   From what I know of git, `core.ignorecase` folds only ASCII letters, while NTFS and the new code's `OrdinalIgnoreCase` fold others too. If so, after `é.txt` is renamed to `É.txt`, `add --all` keeps the old entry and also adds the new one. `StageCaseRenames` would then take the pair for two files the index holds (`twice`), and the commit would keep both names. That would be the same as before this change, not a regression. No test covers it, and I could not write a probe. If it proves true, comparing with the names in HEAD would tell a new pair from one the repository already held. - unverified: New file inside a folder renamed by case   `CaseRenameTests` renames a folder alone, and puts other changes beside a renamed file, but never adds a new file to a renamed folder. The fix there relies on git entering `Src/new.txt` under the folder name the index has, `src/`, so that all entries are then renamed together. Were git to enter it as `Src/`, `twice` would leave both spellings of the folder in the commit. I believe git does the former where `core.ignorecase` is true, but I did not see it run. - unverified: File systems that tell case apart, and the main checkout   The tests ran only on Windows. By reading, `OnDisk` prefers an exact match, so on a file system that tells case apart two files whose names differ only by case each match themselves and neither is dropped. I did not see that run. I also did not check what names the main checkout on Windows shows on disk after it takes a commit that renames a folder by case, for instance where ignored files keep the old folder in place. | 117528 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `BFAD72F19A2892B0`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 11,202 tests passed

## Tool calls

- implement attempt 1: `read_file` 7, `search_files` 9, `test` 3, `plan_step` 1
- review attempt 1: `read_file` 6, `search_files` 6, `test` 1

## Friction

- waited: 17 min in all to start or for the machine's resources
- review finding: review attempt 1: passed with findings: "- follow-up: ChangedPaths misses a rename that CommitAll now commits   `ChangedPaths` (GitSourceControl.cs:697) reads `git status`, which does not see a case-only rename on Windows. The author reports that it gives nothing for a rename alone, and only the old path when the content changed too. The task said to report this and not widen the step, so it is no fault of the change. Before the change such a rename was dropped; now it reaches the commit. Three things in the code follow from that:   - `Driver.cs:3570` takes its scope and protected-path check, and what it puts back, from `ChangedPaths`. A case-only rename made by a build, test or look command, outside the step's scope or on a protected path, is therefore committed without being refused or put back.   - `StepFinished.Files` is built from the same list, so it can be empty for a step that has a commit.   - `SAL-PL-86k` is to compare an author's claimed renames with those recorded paths. As they stand, it would tell the reviewer that a true case-only rename did not happen. This should be mended before or within `SAL-PL-86k`.   The contract in `ISourceControl.cs` says of `ChangedPaths` that a rename is its two paths, so the git adapter does not keep it here. - unverified: Case renames of letters outside ASCII   From what I know of git, `core.ignorecase` folds only ASCII letters, while NTFS and the new code's `OrdinalIgnoreCase` fold others too. If so, after `é.txt` is renamed to `É.txt`, `add --all` keeps the old entry and also adds the new one. `StageCaseRenames` would then take the pair for two files the index holds (`twice`), and the commit would keep both names. That would be the same as before this change, not a regression. No test covers it, and I could not write a probe. If it proves true, comparing with the names in HEAD would tell a new pair from one the repository already held. - unverified: New file inside a folder renamed by case   `CaseRenameTests` renames a folder alone, and puts other changes beside a renamed file, but never adds a new file to a renamed folder. The fix there relies on git entering `Src/new.txt` under the folder name the index has, `src/`, so that all entries are then renamed together. Were git to enter it as `Src/`, `twice` would leave both spellings of the folder in the commit. I believe git does the former where `core.ignorecase` is true, but I did not see it run. - unverified: File systems that tell case apart, and the main checkout   The tests ran only on Windows. By reading, `OnDisk` prefers an exact match, so on a file system that tells case apart two files whose names differ only by case each match themselves and neither is dropped. I did not see that run. I also did not check what names the main checkout on Windows shows on disk after it takes a commit that renames a folder by case, for instance where ignored files keep the old folder in place."

## Files reported changed

- `src/Salon.SourceControl.Git/GitSourceControl.cs`
- `tests/Salon.Core.Tests/RealUseTests.cs`
- `tests/Salon.Engine.Tests/CaseRenameTests.cs`
