---
task: 20261226-1708-reviewed-2
address: SAL-TK-934
workflow: reviewed
steps: SAL-PL-88h
stopped: reviewed
started: 2026-12-26T06:08:41Z
ended: 2026-12-26T06:38:35Z
branch: sal/tk-934
base: f7cbcf61c0015031360248f6bc1489b5b7b1594a
tokens: 251856
by-model: claude-opus-5-6=68418, claude-sonnet-5-6=115020
budget: 0
---

# Task 20261226-1708-reviewed-2

## Task

> Why: the review of the branch tools found that `branch_read` loads a file of any size before it refuses it, that it refuses valid text holding U+FFFD, and that `branch_files` lists the whole commit for a narrow prefix. In a large repository the first and last are costly.
>
> ## Where to start
>
> - `src/Salon.Engine/BranchReading.cs`: `Read` calls `ReadFileAt` and then `StepFiles.Content`. `List` calls `ListFilesUnder(commit, "")` and then `StepFiles.Names`, which filters by the prefix. `Search` makes one copy of a tip under `_gate`.
> - `src/Salon.Engine/StepFiles.Read.cs`, `Content`: it is given decoded text, so it takes any U+FFFD for a byte that is not UTF-8. This is the wrong refusal.
> - `src/Salon.Engine/StepFiles.cs`: `FileLimit` is the 2 MiB limit. `Utf8` is the strict decoder that a step's read and a search use; it throws on a byte that is not UTF-8. `Listed` normalises the path that `Read` is given.
> - `src/Salon.SourceControl.Abstractions/ISourceControl.cs`: `ReadFileAt` and `ListFilesUnder` show how a member of `IRepository` says what a missing path, folder, link or commit gives.
> - `src/Salon.SourceControl.Git/GitSourceControl.cs`, `ReadFileAt`: it refuses a folder and a link with `ls-tree` before it reads the blob.
> - `src/Salon.SourceControl.Git/GitProcess.cs`, `Run`: it decodes git's output as UTF-8, so the bytes are lost there.
> - `src/Salon.SourceControl.Simulated/SimulatedRepository.cs`, `ReadFileAt`: a tree there holds text, not bytes.
>
> ## Settled
>
> - One new member serves both needs. The size alone does not tell a valid U+FFFD from a byte that was replaced: some cut-off sequences of three bytes decode to one U+FFFD, which is three bytes too. So the engine needs the bytes, or the source control's own word that they are valid UTF-8. A member that takes a limit, and gives the file's size with its content only where the size is within the limit, does both. Its shape and name are yours.
> - Leave `ReadFileAt` as it is: many callers use it.
> - A missing path, a folder and a link stay refused by `branch_read` as now, and so does a file that holds a NUL. A byte order mark at the start is still left out of what is given.
> - A file that is both over the limit and not text may now be refused for its size, as its content is no longer looked at.
> - The folder part of a prefix is what stands before its last `/`. A prefix with no `/` has none, so the whole commit is still listed for it. `ListFilesUnder` trims slashes at both ends of a folder's name, so check that an odd prefix, such as one that begins with `/`, still gives today's answer. `StepFiles.Names` still filters by the whole prefix.
>
> ## Tests
>
> - `tests/Salon.Engine.Tests/BranchReadingTests.cs`: `Put` commits a file to a plan's branch, and `A_file_over_the_limit_or_not_text_is_listed_and_not_read` is the nearest test.
> - To see which member was called and with what, copy the `DispatchProxy` in `RecordingSourceControl`, in `tests/Salon.Engine.Tests/DriverSourceControlSeamTests.cs`. It records names only, so the folder given to `ListFilesUnder` has to be recorded too. The same kind of proxy can count `Export`, and hold the first one open until the second search has been called, for the two searches at the same time.
> - `tests/Salon.Core.Tests/SourceControl/SourceControlContractTests.cs`: `ReadFileAt_gives_the_text_as_committed_and_null_for_a_folder_a_missing_path_or_commit` is the test to copy for the new member. Hold a size counted in bytes with text outside ASCII, a file exactly at the limit and one just over it.
> - What the simulation cannot hold is tested beside git, in `tests/Salon.Core.Tests/SourceControl/GitSourceControlTests.cs`, as `ReadFileAt_gives_null_for_a_link_in_the_file_tree` is. A file with bytes that are not UTF-8 belongs there. Hold the engine's refusal of such bytes in the engine's tests as well.
>
> SAL-PL-88b runs beside this step. It changes the rooms, their texts, SAL-CN-12 and `docs/salon/manual/server.md`. What `server.md` says of the three tools stays true after this step, so it needs no change here.
>
> The step's line, as the user approved it: **Large files and folders read cheaply.** `branch_read` learns a file's size from the commit before it loads the file, so a file over the 2 MiB limit is refused without being read into memory. `IRepository` gains the one member that this needs, in the git and the simulated source control. `branch_read` also gives a file that is valid UTF-8 and contains the character U+FFFD, as `branch_search` and a step's read do, and still refuses a file that is not UTF-8. `branch_files` asks the commit only for the folder part of the prefix, so `src/Salon.Core/De` lists `src/Salon.Core` and not the whole commit, with the same answer as today. The tools' other answers do not change. Tests catch: an oversized file that is loaded before it is refused; a valid file with U+FFFD that is refused; a narrow prefix that lists the whole commit; a prefix that ends inside a file or folder name and loses a match; and two searches of one tip at the same time that make two copies. The contract tests of the source control hold the new member for both implementations.
>
> This is step SAL-PL-88h of the plan in docs/salon/plans/SAL-PL-88-branch-reading-and-plan-changes.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-6 (high) | passed: I built all of `SAL-PL-88h` and ticked it in the plan. The build passes, as do the tests I ran, including the real-git ones (`GitSourceControlTests`, run with every tier).  **What changed** - **New member:** `IRepository.ReadFileWithin(commit, path, limit)` returns the file's size, and its bytes only if it fits the limit. Git takes the size from `ls-tree -l`, so it never reads the blob of a file over the limit. `ReadFileAt` is unchanged. - **`branch_read`:** a file over 2 MiB is refused without being loaded. Valid UTF-8 containing U+FFFD is now readable, and bytes that aren't UTF-8 are still refused. - **`branch_files`:** it asks the commit only for the folder part of the prefix. - **Two searches of one tip:** the existing lock already made a single copy. I added a test that holds it.  **Behaviour you might notice** - **Odd prefixes:** asking git for just the folder would have made a prefix like `../` fail, where today it lists nothing. Git's `ListFilesUnder` now returns nothing for such folders, and the contract tests cover this. - **UTF-16 files:** from reading the code, `branch_read` could previously decode a UTF-16 file with a byte order mark and show it. It should now refuse it as not UTF-8, as a step's read and `branch_search` do. I didn't test this case on its own.  **Files not in the plan's list** - `src/Salon.SourceControl.Git/GitProcess.cs`: it decoded all git output as text, so it needed a way to return raw bytes. - `tests/Salon.Core.Tests/SourceControl/GitSourceControlTests.cs`: it holds what only git can show, as the task asked. That covers non-UTF-8 bytes, links, and that no blob is read for a file over the limit.  I added no packages or project references, and `server.md` needs no change. I didn't run the whole `process` tier; the workflow's checks run the first tier after this step. | 115020 | 29f6ff57 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-6 (high) | passed: - follow-up: The oversized-file test does not look at the limit asked for   tests/Salon.Engine.Tests/BranchReadingTests.cs, A_file_over_the_limit_is_refused_without_being_loaded, asserts only that ReadFileAt is not called. It fails on the old code, and it fails if the limit alone is widened, since the answer would then be a page. It would still pass if StepFiles.Committed asked ReadFileWithin for int.MaxValue and compared Size afterwards, which loads the file. Asserting that the CommittedFile the proxy hands back has no Content would close that. - follow-up: A blob missing from a damaged repository throws   From reading, not run: src/Salon.SourceControl.Git/GitSourceControl.cs, ReadFileWithin, does long.Parse on the size column of `ls-tree -l`. As I know git, it prints BAD there for an object it cannot find and still exits 0. The FormatException is not among those BranchReading.Call catches, where ReadFileAt gives null for the same file. long.TryParse with null on failure would keep the member's promise that it is null where ReadFileAt is. Only a damaged repository meets this. | 136836 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `87EA5DAA4A0328F6`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 11,340 tests passed

## Tool calls

- implement attempt 1: `read_file` 12, `search_files` 13, `build` 1, `test` 2, `plan_step` 1
- review attempt 1: `read_file` 8, `search_files` 5, `test` 1, 1 refused

## Friction

- waited: 10 min in all to start or for the machine's resources
- refused: review attempt 1: `search_files` refused once: "Give up to 16 terms, before and after from 0 to 20, a positive limit and up to 200 characters for include."
- review finding: review attempt 1: passed with findings: "- follow-up: The oversized-file test does not look at the limit asked for   tests/Salon.Engine.Tests/BranchReadingTests.cs, A_file_over_the_limit_is_refused_without_being_loaded, asserts only that ReadFileAt is not called. It fails on the old code, and it fails if the limit alone is widened, since the answer would then be a page. It would still pass if StepFiles.Committed asked ReadFileWithin for int.MaxValue and compared Size afterwards, which loads the file. Asserting that the CommittedFile the proxy hands back has no Content would close that. - follow-up: A blob missing from a damaged repository throws   From reading, not run: src/Salon.SourceControl.Git/GitSourceControl.cs, ReadFileWithin, does long.Parse on the size column of `ls-tree -l`. As I know git, it prints BAD there for an object it cannot find and still exits 0. The FormatException is not among those BranchReading.Call catches, where ReadFileAt gives null for the same file. long.TryParse with null on failure would keep the member's promise that it is null where ReadFileAt is. Only a damaged repository meets this."

## Files reported changed

- `src/Salon.Engine/BranchReading.cs`
- `src/Salon.Engine/StepFiles.Read.cs`
- `src/Salon.SourceControl.Abstractions/ISourceControl.cs`
- `src/Salon.SourceControl.Git/GitProcess.cs`
- `src/Salon.SourceControl.Git/GitSourceControl.cs`
- `src/Salon.SourceControl.Simulated/SimulatedRepository.cs`
- `tests/Salon.Core.Tests/SourceControl/GitSourceControlTests.cs`
- `tests/Salon.Core.Tests/SourceControl/SourceControlContractTests.cs`
- `tests/Salon.Engine.Tests/BranchReadingTests.cs`
