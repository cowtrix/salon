---
task: 20261227-0321-reviewed
address: SAL-TK-975
workflow: reviewed
steps: SAL-PL-89v
stopped: reviewed
started: 2026-12-26T16:21:26Z
ended: 2026-12-26T16:50:14Z
branch: sal/tk-975
base: 705d8b76802a90c59ad70f20d62981b63d732777
tokens: 266509
by-model: claude-opus-5-6=77155, claude-sonnet-5-6=112199
budget: 0
---

# Task 20261227-0321-reviewed

## Task

> SAL-PL-89e, SAL-PL-89h and SAL-PL-89u are merged. `AncestryRecords` (`GitSourceControl.cs`) already covers loose and packed replace refs, grafts and shallow clones by file stamps, without a git process. It needs no change.
>
> **The reader** (`src/Salon.Engine/ReadingRepository.cs`)
> - `CommitAnswers.Under(records)` gives the `AncestryAnswers` kept under those records, and starts empty ones when the records differ. Keeping the documents there too, in place of `CommitAnswers.Documents`, is the smallest change: `Invoke` then passes `Ancestry().Documents` to `OfCommits`. The records are read before the question, and a late answer lands in the old set. Keep the bound `MostDocuments`. The name `AncestryAnswers` and the comments that say only ancestry is dropped no longer fit.
> - `AncestryRecords` called on the reader's repository goes straight through to git's folder today, though the comment on `RepositoryReader` says it is answered once until the reader forgets. Make the comment true: answer it from the same kept value that `Ancestry()` uses.
>
> **The definitions** (`src/Salon.Engine/SpecialistPictures.cs`)
> - `Loaded` keeps the set by head. Keep the records beside the head, and read them before `SpecialistLoader.Load`. This is why the point above matters: if the reader's repository gave newer records than those its document reads are kept under, old definitions could be stored under the new records and stay for good.
> - `Read` makes a new reader each time and `Committed` forgets under the lock, so nothing more has to be forgotten.
>
> **Tests**
> - Real git: `tests/Salon.Engine.Tests/GitSourceControlTests.cs`. Copy the form of `A_reader_asks_ancestry_again_once_gits_records_change_what_lies_behind_a_commit`: one reader, `Forget()`, then `Open`. Make a second commit whose files differ and run `git replace <kept commit> <other commit>`, once left loose and once followed by `git pack-refs --all`. Cover both directions of absence: a file that was there and is gone, and one that was missing and is there. `git replace --graft`, which the present test uses, changes only the parents, so it would prove nothing about files.
> - That present test stands between the fields `_folders` and `_source`. Move it below the helpers, unchanged but for a comment with the reason for real git: the simulated repository has no such records, and its `AncestryRecords` is always empty.
> - Reader, simulated: `Kept_ancestry_is_asked_again_once_its_records_change_or_a_commit_of_it_is_gone` in `tests/Salon.Host.Tests/ReadingRepositoryTests.cs` shows how to change the records with `Standing`. Do the same for `ReadFileAt` and a file list: asked once while the records stand, across `Forget()`, and again when they differ.
> - Specialists: `tests/Salon.Host.Tests/SpecialistCountsTests.cs`. Its `StandSource` can answer `AncestryRecords` with a new value and `ReadFileAt` with another text for one definition, while head stays. The next reading must show the new goal or cap. `A_reading_at_a_head_that_has_not_moved_asks_git_for_no_file_or_list` already guards the quiet reading and passes unchanged.
>
> **`server.md`**, "How the feed reads": change the items "A document at a commit" and "The Specialists" only. The second has one line of about 110 characters; wrap it as the lines around it. A task for SAL-PL-89f, which may be running now, adds an item after "The task folders"; leave that place alone.
>
> The step's line, as the user approved it: **Drop kept files after git replace.** `git replace` changes what a commit holds while its id stands. A running program then still answers from before, in two places. `CommitAnswers.Documents` in `src/Salon.Engine/ReadingRepository.cs` keeps the reads of a commit's files, and comes to be dropped when `AncestryRecords` differs, as the kept ancestry already is. `SpecialistPictures` in `src/Salon.Engine/SpecialistPictures.cs` keeps the loaded definitions by the head commit, and comes to load them again when head or `AncestryRecords` differs. The records are read before what is kept under them. No git process is added to a quiet round or refresh. This follows the request's rule that nothing may become stale: a change made by another process, by git or by hand is seen as soon as now, and a crash leaves nothing wrong. Tests catch: a file, a file's absence and a file list of a commit replaced on real git, loose and packed, still answered as before once the reader has forgotten; a Specialist's definition kept at an unmoved head after the records changed; and a quiet reading that asks git for a file again though no record changed. In `GitSourceControlTests` the test of changed ancestry records moves from between the fields to the other tests, and says why the simulated repository will not do. `server.md` no longer says that what a commit holds never changes, and says when the kept reads and the loaded definitions are dropped.
>
> This is step SAL-PL-89v of the plan in docs/salon/plans/SAL-PL-89-incremental-reads-in-server-and-status.md.
>
> Your work may need a choice of the plan that you were not given here. Do not guess it: stop, and say which choice is missing.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-6 (high) | passed: `git replace` now takes effect in a running program once a reader forgets, both for reads of a commit's files and for Specialist definitions. I built `SAL-PL-89v` whole and ticked it in the plan.  **What changed** - **Reader** (`ReadingRepository.cs`): file reads and file lists are now kept under git's ancestry records, along with the ancestry answers, and are all dropped when the records differ. `AncestryAnswers` is renamed `RecordedAnswers`, and `Ancestry()` is renamed `Recorded()`. - **`AncestryRecords` on the reader's repository:** it now answers from that same kept value, so the class comment about it is true. - **Definitions** (`SpecialistPictures.cs`): they are loaded again when head or the records differ, and the records are read before loading. - **`server.md`:** I changed only the two items the task named, "A document at a commit" and "The Specialists". - **Tests:**   - A real-git test, run with loose and packed replace refs, covering a file that disappears, a file that appears, and the file list.   - One simulated test each for the reader and for Specialists.   - The existing ancestry test moved below the helpers, with a comment saying why it needs real git.  No git process is added. A reader now checks the record files before its first file read after forgetting, as it already did for ancestry. If those files can't be read, a file read by commit id now fails with that error instead of answering.  **Testing** - The build passed. - The first-tier selection covering feed, plan, Desk, Specialist and architecture tests passed. - The new and moved real-git tests, which are in the process tier that no check runs, passed. - With the old behaviour temporarily put back, all four new test cases failed.  I did not run the whole process tier; salon's `check` step runs the whole first tier. I changed no files outside the plan's list. | 112199 | 27a92a9c |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-6 (high) | passed: - follow-up: The page's commit list stays old after git replace   A third place keeps an answer by head alone, outside the two this step names. `CommitHistoryReader.Read` (`src/Salon.Engine/CommitHistoryReader.cs:20`) returns null where head is the known one, and `DeskFeed.ReadHistory` (`src/Salon.Host/DeskFeed.cs:418`) then keeps the entries it had. After `git replace` of head or of a commit behind it, a running server goes on listing the old subjects and history until head moves. Found by reading, not run. Comparing `AncestryRecords` beside the head would mend it. - follow-up: AncestryRecords' contract speaks only of ancestry   `src/Salon.SourceControl.Abstractions/ISourceControl.cs:151-153` says the records are those that change what lies behind a commit, and that where they differ 'what was answered of ancestry' may no longer hold. The reader and `SpecialistPictures` now also rely on them for what a commit holds. The comment should say so, so that another adapter knows what its records must cover. The file is not in the step's list of files. - follow-up: New real-git test gives no reason of its own   `A_reader_reads_a_commits_files_again_once_git_replaces_the_commit` in `tests/Salon.Engine.Tests/GitSourceControlTests.cs` is a new process test, and AGENTS.md asks such a test to say why the simulated repository will not do. The reason stands only over the ancestry test just above it. It holds for both, and the class is the git adapter's own, so this does not hold up the change. Half a line over the new test would settle it. | 154310 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `AF815EFC57074346`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 11,553 tests passed

## Tool calls

- implement attempt 1: `read_file` 7, `search_files` 11, `build` 1, `test` 6, `plan_step` 1, 1 refused
- review attempt 1: `read_file` 8, `search_files` 8, `test` 2

## Friction

- refused: implement attempt 1: `read_file` refused once: "No match for after in this file."
- waited: 12 min in all to start or for the machine's resources
- review finding: review attempt 1: passed with findings: "- follow-up: The page's commit list stays old after git replace   A third place keeps an answer by head alone, outside the two this step names. `CommitHistoryReader.Read` (`src/Salon.Engine/CommitHistoryReader.cs:20`) returns null where head is the known one, and `DeskFeed.ReadHistory` (`src/Salon.Host/DeskFeed.cs:418`) then keeps the entries it had. After `git replace` of head or of a commit behind it, a running server goes on listing the old subjects and history until head moves. Found by reading, not run. Comparing `AncestryRecords` beside the head would mend it. - follow-up: AncestryRecords' contract speaks only of ancestry   `src/Salon.SourceControl.Abstractions/ISourceControl.cs:151-153` says the records are those that change what lies behind a commit, and that where they differ 'what was answered of ancestry' may no longer hold. The reader and `SpecialistPictures` now also rely on them for what a commit holds. The comment should say so, so that another adapter knows what its records must cover. The file is not in the step's list of files. - follow-up: New real-git test gives no reason of its own   `A_reader_reads_a_commits_files_again_once_git_replaces_the_commit` in `tests/Salon.Engine.Tests/GitSourceControlTests.cs` is a new process test, and AGENTS.md asks such a test to say why the simulated repository will not do. The reason stands only over the ancestry test just above it. It holds for both, and the class is the git adapter's own, so this does not hold up the change. Half a line over the new test would settle it."

## Files reported changed

- `docs/salon/manual/server.md`
- `src/Salon.Engine/ReadingRepository.cs`
- `src/Salon.Engine/SpecialistPictures.cs`
- `tests/Salon.Engine.Tests/GitSourceControlTests.cs`
- `tests/Salon.Host.Tests/ReadingRepositoryTests.cs`
- `tests/Salon.Host.Tests/SpecialistCountsTests.cs`
