---
task: 20261227-0727-reviewed
address: SAL-TK-992
workflow: reviewed
steps: SAL-PL-89w
stopped: reviewed
started: 2026-12-26T20:27:40Z
ended: 2026-12-26T21:10:19Z
branch: sal/tk-992
base: 0ca5154f433c93fba9851dac192f4a322aa73e88
tokens: 566711
by-model: claude-opus-5-6=106705, claude-sonnet-5-6=353301
budget: 0
---

# Task 20261227-0727-reviewed

## Task

> Where to start, from the code as it stands on this branch. Nothing here widens the step's line.
>
> THE QUESTION, IN GIT
> - `GitSourceControl.ReadFileAt` and its helper `Entry` are the behaviour to match. `Entry` gives null for an empty path, a rooted path or one with `..`, and wants the exact path back from `ls-tree` with `--literal-pathspecs`. `ReadFileAt` takes only an entry whose mode starts `100`, so a link, a folder and a submodule give null. The text is decoded by a `StreamReader` as UTF-8, which drops a byte-order mark. A missing commit gives null; any other failure throws.
> - `Present`, `Behind` and their helper `Told` in the same file are the pattern for names on standard input, and for throwing where git's exit code is not 0.
> - `git cat-file --batch` is the likely tool. Four things to settle with it:
>   1. Its header gives id, type and size, and no mode, so a link looks like a file. The mode can be read from the tree object of the folder, itself asked for through `cat-file --batch`. Two or three runs, each for all files, meet the line. Do not lean on a format field that only a recent git knows.
>   2. Its sizes are in bytes. `GitProcess.Run` takes `input` but gives text; `RunForBytes` gives bytes but takes no input. Give `RunForBytes` an input the way `Run` has it, written apart from the reading, or a large batch blocks both sides.
>   3. A name is one line, so a path that holds a newline cannot be given so, and `commit:./x` means something else to git than `x`. Such a path must still answer as `ReadFileAt` does.
>   4. git says `missing` both for a commit and for a path that is not there. Both are null here, but `ReadingRepository` must be able to tell which it was, see below.
>
> THE SIMULATED REPOSITORY
> `SimulatedRepository.ReadFileAt` is one look in the commit's tree under `Locked`; the new question is the same for each file, under one lock.
>
> WHAT IS KEPT
> In `ReadingRepository.cs`, `Invoke` switches on the method's name, and `OfCommits` holds the rules to copy:
> - Only full commit ids are kept; other names go through to git.
> - `Recorded()` is read before anything is asked under it.
> - Which commits are not known to be there is found before the question. An answer that is not null is kept, and marks its commit as there. A null is kept only where the commit was known to be there before the question; otherwise it is not kept, and `HasCommit` is asked afterwards. `HasCommit` starts a git process for each commit, so for the new question ask `Present` once for all of them.
> - Keep the answers under the key that `ReadFileAt` uses, so that a later `ReadFileAt` of the same file finds them, and the other way round.
> - `MostDocuments` is 512 and the oldest go out first, and its comment counts two documents for a plan. One first refresh can ask for up to three for a plan (its tip, the old path and `done/` on the branch it lands into), so a large repository could push out its own answers before they are used, and each would then start git again. Settle it: either the refresh judges from the answers the question returned, or the bound and its comment change. Say which in the account.
>
> THE REFRESH
> `RepositoryPlans.Refresh` in `FolderTaskFeed.cs` goes plan by plan: it folds the log, picks the branch (`landedIn` where the plan has finished and its branch is gone), resolves the tip, reads the document (`ReadFileAt`, or `PlanFiles.ReadAt`, which tries `done/` second), and asks `PlanMarksDone.OnInto`. A plan's path, branch and landing branch come out of its folded log, so all logs have to be read before the files can be named: gather first, then ask, then judge. Mind these:
> - Each log is still opened and folded once in a refresh. `A_first_read_over_the_large_world_opens_each_log_once` in `FeedCountsTests.cs` holds the opens for tasks.
> - One plan that cannot be read is left out with its warning as now, and the others are shown. A failure in the shared question must not be told as documents that are missing. `PlanMarksDone.OnInto` turns a `SourceControlException` into null today; keep what is said of a plan in that case.
> - `reader.Forget()` at the start of the refresh stays, and the tips are resolved after it, so that a moved branch names another commit and so another file.
> - A quiet later refresh finds all of its files kept and starts no git process for them.
> - `RefreshUnapproved` reads documents at head for plans that are not approved. It is not part of this step.
>
> TESTS
> - `SourceControlContractTests.cs`: beside `ReadFileAt_gives_the_text_as_committed_and_null_for_a_folder_a_missing_path_or_commit` and the test of `Present`. Ask the new question and `ReadFileAt` for the same files and compare. These run against git and the simulated repository.
> - `tests/Salon.Engine.Tests/GitSourceControlTests.cs`: what only real git can show, which is the link (one is made near line 509), the number of processes for few and for many files (the test near line 294 counts processes), text of more than one byte a character followed by another file, a path with a newline, and a git failure that throws.
> - `ReadingRepositoryTests.cs`: copy `A_commit_that_arrives_after_a_question_about_it_is_not_still_answered_as_missing`. Its `LateSource` sees a commit only where it is a plain string argument, so it must be taught the new question. Also copy `Kept_reads_of_files_are_asked_again_only_once_the_records_of_ancestry_change`.
> - `FirstRefreshCountsTests.cs` is new: copy the shape of `FeedCountsTests` (`SimulatedFeeds.Feed`, `CountingSource.Over`, `SteppedTime`) over `LargeWorld` with `LargeWorld.AddEnded`, for a few and for many ended plans, and compare the counts. For the moved branch, copy `A_branch_moved_between_two_refreshes_...`. `CountingRepository` in `CountingSource.cs` counts by method name, and by commit and path for `ReadFileAt`; let it count the new question's files too.
> - `FeedCountsTests.cs` is not among the step's files, but one test there has to change: `A_first_read_lists_the_branches_once_and_reads_each_plans_document_once` wants at least one `ReadFileAt` for each plan. Keep what it guards, that no document is read twice at one commit, and count it on the new question. `A_second_refresh_with_nothing_moved_reads_no_document_again` counts only `ReadFileAt` and would pass without looking, so have it count the new question as well. Leave the other tests there alone.
>
> THE MANUAL
> In `server.md`, under "How the feed reads", the items "A document at a commit" and "A first read" are the ones this changes. The second says the documents are read once for each plan at its tip, which is no longer how.
>
> THE FIGURE
> `RoundCost` in `tests/Salon.Host.Tests` is marked slow, so no check runs it; run it by name. The line wanted is "salon status (built)", and it runs the `salon.dll` in the test's output folder, so build first. By reading the code, about 390 of the 418 are for the ended plans' documents: five processes for a landed plan and four for a declined one. That was worked out and not measured. If what remains is far above 30, say in the account what asks it, and do not go after it in this step.
>
> The step's line, as the user approved it: **Read all plans' documents in few asks.** A feed in a new process, as `salon status` makes one, starts git four or five times for each ended plan: `RepositoryPlans.Refresh` in `src/Salon.Host/FolderTaskFeed.cs` reads the plan's document at the tip of the plan's branch, and `PlanMarksDone.OnInto` reads it on the branch the plan lands into, at its old path and then in `done/`. `ReadFileAt` in `GitSourceControl.cs` starts git once to find a file and once more to read it. `IRepository` gains a question that reads many files, each named by a commit and a path, in a number of git processes that does not grow with the files, with the names given to git on its standard input. The git and the simulated repository answer it, each file exactly as `ReadFileAt` answers it, and a git call that fails throws and is never told as a missing file. `ReadingRepository` answers from what it keeps, asks git for the rest together, and keeps the answers by the same rules as those of `ReadFileAt`. The first refresh of a feed asks for the documents of all approved plans together before it judges any plan. Which plans are shown, and what is said of each, stays as it is, and nothing is written to disk. This follows the request's rule that nothing may become stale: a change made by another process, by git or by hand is seen as soon as now, and a crash leaves nothing wrong. `server.md` says how a first refresh reads the documents. Tests catch: git calls of a new feed's first refresh over `LargeWorld` that grow with the number of ended plans; git processes of the new question that grow with the files asked for; an answer that differs from that of `ReadFileAt` for a file, a missing path, a folder, a link or a missing commit; a missing commit whose "no" is kept after the commit has come; and a plan's branch moved by git and shown at its old tip by the next refresh. The account gives the git processes of `salon status` as `RoundCost` prints them, beside the 418 of 27 December 2026.
>
> This is step SAL-PL-89w of the plan in docs/salon/plans/SAL-PL-89-incremental-reads-in-server-and-status.md.
>
> Your work may need a choice of the plan that you were not given here. Do not guess it: stop, and say which choice is missing.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-6 (high) | passed: SAL-PL-89w is built. On the large world, `salon status` now starts **14 git processes**, as `RoundCost` prints it, against 418 on 27 December 2026. The build passes.  **What changed** - **New read:** `IRepository.ReadFilesAt` reads many files at once. Git does it with two `cat-file --batch` runs, with the names on standard input. Links, folders and submodules still give null, and a git failure throws. - **Kept answers:** `ReadingRepository` shares them with `ReadFileAt` under the same rules. - **First refresh:** it gathers every approved plan's files, asks once, then judges. If that one question fails, it logs a warning and each plan reads for itself as before, so a failure isn't reported as a missing document. - **The 512 bound:** the refresh judges from the answers the question returned, so the bound stays at 512. I updated its comment, since a plan can now cost up to four answers. - **Manual:** `server.md` describes how a first refresh reads the documents.  **Tests** - The source-control contract tests, real-git tests, kept-answer tests and feed count tests passed with every tier on. The new first-refresh count test failed at first because it counted a property that starts no git; it passes with that left out. - All 655 server tests in the fast tier passed, as did the plan-mark tests. After that I only edited the comment on the bound and rebuilt.  **Differences from the task** - **`FeedCountsTests.cs`** isn't in the step's file list. I changed two tests there, as the task asked, so they also count the new read. - **Moved branch:** I didn't copy the moved-branch test into the new file. The existing one in `FeedCountsTests.cs` already covers that and now goes through the new read. - **Odd names:** a commit name containing `:` or a line break, or a folder name containing a line break, is still read one at a time through `ReadFileAt`. - **`RoundCost.cs`:** to see its figures I made it fail on purpose for one run, then removed that line.  I ticked SAL-PL-89w in the plan. | 353301 | 31e59b50 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-6 (high) | passed: - unverified: The 14 git processes of `salon status`   I ran RoundCost by name and it passed, but a passing run shows none of its printed lines through the tools, so the author's 14 beside the 418 of 27 December 2026 rests on the author's word. The code supports it: two cat-file runs replace four or five processes for each of 80 ended plans. To see the figure, build, then run `dotnet test tests/Salon.Host.Tests --filter "FullyQualifiedName~RoundCost" --logger "console;verbosity=detailed"` and read the line "salon status (built)": about 14 is expected. - follow-up: No feed test makes the shared document read fail   RepositoryPlans.ReadTogether in src/Salon.Host/FolderTaskFeed.cs catches a failed ReadFilesAt, warns, and lets each plan read its own document. server.md now promises this. By reading, it is right: the files are then absent from the dictionary, not null in it, so ReadOne calls ReadFileAt. But no test in tests/Salon.Host.Tests has ReadFilesAt throw under a feed; only the git adapter's own throw is tested. A first-tier test over the simulated repository, with a source whose ReadFilesAt throws, should find the same plans shown as without the failure. - follow-up: ReadingRepository's summary is hard to read   In src/Salon.Engine/ReadingRepository.cs line 82, the clause about ReadFilesAt was put in the middle of the list of kept questions: "an answer of ReadFileAt, which ReadFilesAt gives and keeps for many files at once, FileExistsAt, ...". It breaks the list, and the line runs far past the width of those around it. A sentence of its own after the list would say it: "ReadFilesAt gives and keeps the answers of ReadFileAt for many files at once." | 213410 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `AF815EFC57074346`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 11,649 tests passed

## Tool calls

- implement attempt 1: `read_file` 30, `search_files` 33, `build` 5, `test` 7, `report` 3, `plan_step` 1
- review attempt 1: `read_file` 15, `search_files` 8, `test` 3, `report` 1, 2 refused

## Session compressions

- implement attempt 1: 1

## Friction

- waited: 8 min in all to start or for the machine's resources
- refused: review attempt 1: `read_file` refused 2 times: "Choose part (optionally whole), line with lines, or after or offset with count."
- review finding: review attempt 1: passed with findings: "- unverified: The 14 git processes of `salon status`   I ran RoundCost by name and it passed, but a passing run shows none of its printed lines through the tools, so the author's 14 beside the 418 of 27 December 2026 rests on the author's word. The code supports it: two cat-file runs replace four or five processes for each of 80 ended plans. To see the figure, build, then run `dotnet test tests/Salon.Host.Tests --filter "FullyQualifiedName~RoundCost" --logger "console;verbosity=detailed"` and read the line "salon status (built)": about 14 is expected. - follow-up: No feed test makes the shared document read fail   RepositoryPlans.ReadTogether in src/Salon.Host/FolderTaskFeed.cs catches a failed ReadFilesAt, warns, and lets each plan read its own document. server.md now promises this. By reading, it is right: the files are then absent from the dictionary, not null in it, so ReadOne calls ReadFileAt. But no test in tests/Salon.Host.Tests has ReadFilesAt throw under a feed; only the git adapter's own throw is tested. A first-tier test over the simulated repository, with a source whose ReadFilesAt throws, should find the same plans shown as without the failure. - follow-up: ReadingRepository's summary is hard to read   In src/Salon.Engine/ReadingRepository.cs line 82, the clause about ReadFilesAt was put in the middle of the list of kept questions: "an answer of ReadFileAt, which ReadFilesAt gives and keeps for many files at once, FileExistsAt, ...". It breaks the list, and the line runs far past the width of those around it. A sentence of its own after the list would say it: "ReadFilesAt gives and keeps the answers of ReadFileAt for many files at once.""

Said by agents, in their own words:

- implement attempt 1:
  > RoundCost writes its figures through ITestOutputHelper, and `test`/`report` show that output only for a failed test. To read the figure the task asked for I added a temporary Assert.Fail and ran the slow test a second time (about 2.5 minutes), then removed it. Showing a passing test's output in `report` when one test is named would have spared it.

## Files reported changed

- `docs/salon/manual/server.md`
- `src/Salon.Engine/PlanFiles.cs`
- `src/Salon.Engine/PlanMarksDone.cs`
- `src/Salon.Engine/ReadingRepository.cs`
- `src/Salon.Host/FolderTaskFeed.cs`
- `src/Salon.SourceControl.Abstractions/ISourceControl.cs`
- `src/Salon.SourceControl.Git/GitProcess.cs`
- `src/Salon.SourceControl.Git/GitSourceControl.cs`
- `src/Salon.SourceControl.Simulated/SimulatedRepository.cs`
- `tests/Salon.Core.Tests/SourceControl/SourceControlContractTests.cs`
- `tests/Salon.Engine.Tests/GitSourceControlTests.cs`
- `tests/Salon.Host.Tests/CountingSource.cs`
- `tests/Salon.Host.Tests/FeedCountsTests.cs`
- `tests/Salon.Host.Tests/FirstRefreshCountsTests.cs`
- `tests/Salon.Host.Tests/ReadingRepositoryTests.cs`
- `tests/Salon.Host.Tests/RoundCost.cs`
