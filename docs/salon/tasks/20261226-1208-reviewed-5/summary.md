---
task: 20261226-1208-reviewed-5
address: SAL-TK-918
workflow: reviewed
steps: SAL-PL-86m
stopped: reviewed
started: 2026-12-26T01:08:20Z
ended: 2026-12-26T01:37:02Z
branch: sal/tk-918
base: 4dba710c59a7fd9bbf6d75819564e312ce9416a5
tokens: 213117
by-model: claude-opus-5-6=71538, claude-sonnet-5-6=70041
budget: 0
---

# Task 20261226-1208-reviewed-5

## Task

> Where to start, with what was read there:
>
> - `src/Salon.Engine/StepFiles.cs`: one flag, `_partial`, stands for every reason that something was left out. `Collect` sets it at 50,000 files, where `_left` is 0, and where a folder cannot be read. `Add` sets it where a file is over the smaller of `FileLimit` and `_left`, and where a file cannot be read. `Add` opens a file only after the size test, so a large binary file sets the flag today.
> - `src/Salon.Engine/StepFiles.Search.cs`, `Matches`: it writes "Some files were too large or could not be read." for any prefix, before the matches. It serves both tools. Its `StartsWith(prefix, StringComparison.Ordinal)` is the test of what falls under the prefix.
>
> What to watch:
>
> - A file over `FileLimit` and a file that only no longer fits in `_left` are two cases. The first is named as a file over the size limit. The second belongs to the total limit, which is told by the first folder that it cut short.
> - A folder cut short falls under the prefix where either path begins with the other: the prefix `src/A/` is inside a cut `src/`.
> - A file is binary where it holds a zero byte. To tell this of a large file, read it in parts and do not hold it whole. A large file that is not binary is named.
> - A file or folder that could not be read still has to be told of under its prefix, as now.
> - An answer is kept to `Part` characters. The names of what was left out must not crowd out the matches: bound them, and say how many more there are.
> - "No matches." is written only where the answer is empty. An answer that holds only the notice should still say that nothing matched.
> - `include` narrows a search by file name. Decide whether a left-out file that `include` rules out is named, and test what you choose.
>
> Tests: the new file is `tests/Salon.Engine.Tests/StepFilesLeftOutTests.cs`. Copy the set-up of `tests/Salon.Engine.Tests/ReviewFilesTests.cs`, which calls `StepFiles.For` on a test repository's root and then reads. Search the tests for the old sentence, since some may compare it.
>
> Done when a warning appears only for a prefix that something was left out under, it names what was left out, and `docs/salon/manual/workflows.md` says so where it tells of `list_files` and `search_files`.
>
> The step's line, as the user approved it: **A search names what it left out.** `list_files` and `search_files` (`StepFiles`) say that something was left out only where the thing left out falls under the prefix asked. Each then names the files over the size limit and the first folder that the total limit cut short. A binary file over the size limit is skipped in silence, as other binary files are. The step updates what `workflows.md` says of the two tools. A test is to catch a warning for a file outside the prefix, and a file left out that is not named.
>
> This is step SAL-PL-86m of the plan in docs/salon/plans/SAL-PL-86-recorded-friction-fixes.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-6 (high) | passed: `list_files` and `search_files` now say something was left out only when it falls under the prefix asked, and they name it. The tests I selected passed, including the new `StepFilesLeftOutTests` and `ReviewFilesTests`. `SAL-PL-86m` is ticked.  **What an answer can now say:** - `Left out, over the 2 MiB size limit: …` names up to ten files, then "and N more". Large binary files are not named. - `Left out, the total limit cut short: src/.` names one folder, `./` for the root. Both the 64 MiB and the 50,000-file limits count as the total limit. - `Left out, could not be read: …` now names the files or folders. - An answer holding only these notices ends with "No matches."  **Choices for the reviewer:** - **Which cut folder is named:** it is the first one that lost something under the prefix asked, not the first overall. Otherwise a search of `tests/` could miss that nothing there was read, or be told about an unrelated folder. - **`include`:** a left-out file that `include` rules out is not named, and a test covers this. A folder cut short is still named, since its contents are unknown.  **A file outside the plan's list:** I also changed `src/Salon.Engine/StepFiles.Edit.cs`. Without that, a left-out file that the author then deleted or replaced would still be reported.  **Not tested:** - The 50,000-file limit has no test of its own. - Nothing tests that deleting or replacing a left-out file clears its notice. - I did not run the full first tier; the workflow's check does that. | 70041 | 6835c8db |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-6 (high) | passed: - follow-up: The usual way to reach the total limit has no test   `StepFilesLeftOutTests.The_folder_the_total_limit_cut_short_is_named_only_where_something_under_the_prefix_was_left_out` fills the 64 MiB exactly, so `_left` is 0 and every cut entry comes from `Collect`. In a real repository `_left` almost never ends at exactly 0. The cut then comes from `Add`, where `bytes.Length > _left` puts the file in `_cut`. That is the case the task told apart from a file over 2 MiB, and no test reaches it: naming such a file as over the size limit, or dropping it in silence, would pass every test. By reading, the branch is right: the file goes to `_cut`, its folder is named, and a smaller later file is still taken. A row that leaves a few bytes free, with a small file after the cut one, would hold it. The implement step's list of what is not tested does not mention this. - follow-up: Past the total limit, every remaining file is read whole   `Add` in `src/Salon.Engine/StepFiles.cs` used to leave a file over `_left` after looking at its length. It now reads and decodes the file first, so that a binary one is not told of as cut. While a few bytes of `_left` remain, this happens for every later file of up to 2 MiB. `Binary` also reads a large text file to its end. Neither takes the `CancellationToken` that `Collect` holds, so a cancelled step waits for the file in hand. In a repository of hundreds of MiB, such as Nova, each step's start does more reading than before. I did not measure it. Looking for the zero byte in parts for a file that does not fit, and passing the token, would bound it. - unverified: The new tests were not run again in this review   I asked for `StepFilesLeftOutTests` and `ReviewFilesTests` twice. After 10 minutes the call was still third in the machine's queue, so I stopped waiting. That they pass rests on the workflow's `test` check, which passed 11,206 tests. The 50,000-file limit, a folder that cannot be read, and the clearing of a notice in `StepFiles.Deleted` have no test, and I checked them by reading only. | 143076 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `BFAD72F19A2892B0`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 11,206 tests passed

## Tool calls

- implement attempt 1: `read_file` 6, `search_files` 6, `test` 1, `plan_step` 1
- review attempt 1: `read_file` 8, `search_files` 5, `test` 2

## Friction

- waited: 6 min in all to start or for the machine's resources
- review finding: review attempt 1: passed with findings: "- follow-up: The usual way to reach the total limit has no test   `StepFilesLeftOutTests.The_folder_the_total_limit_cut_short_is_named_only_where_something_under_the_prefix_was_left_out` fills the 64 MiB exactly, so `_left` is 0 and every cut entry comes from `Collect`. In a real repository `_left` almost never ends at exactly 0. The cut then comes from `Add`, where `bytes.Length > _left` puts the file in `_cut`. That is the case the task told apart from a file over 2 MiB, and no test reaches it: naming such a file as over the size limit, or dropping it in silence, would pass every test. By reading, the branch is right: the file goes to `_cut`, its folder is named, and a smaller later file is still taken. A row that leaves a few bytes free, with a small file after the cut one, would hold it. The implement step's list of what is not tested does not mention this. - follow-up: Past the total limit, every remaining file is read whole   `Add` in `src/Salon.Engine/StepFiles.cs` used to leave a file over `_left` after looking at its length. It now reads and decodes the file first, so that a binary one is not told of as cut. While a few bytes of `_left` remain, this happens for every later file of up to 2 MiB. `Binary` also reads a large text file to its end. Neither takes the `CancellationToken` that `Collect` holds, so a cancelled step waits for the file in hand. In a repository of hundreds of MiB, such as Nova, each step's start does more reading than before. I did not measure it. Looking for the zero byte in parts for a file that does not fit, and passing the token, would bound it. - unverified: The new tests were not run again in this review   I asked for `StepFilesLeftOutTests` and `ReviewFilesTests` twice. After 10 minutes the call was still third in the machine's queue, so I stopped waiting. That they pass rests on the workflow's `test` check, which passed 11,206 tests. The 50,000-file limit, a folder that cannot be read, and the clearing of a notice in `StepFiles.Deleted` have no test, and I checked them by reading only."

## Files reported changed

- `docs/salon/manual/workflows.md`
- `src/Salon.Engine/StepFiles.Edit.cs`
- `src/Salon.Engine/StepFiles.Search.cs`
- `src/Salon.Engine/StepFiles.cs`
- `tests/Salon.Engine.Tests/StepFilesLeftOutTests.cs`
