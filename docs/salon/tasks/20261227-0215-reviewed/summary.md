---
task: 20261227-0215-reviewed
address: SAL-TK-969
workflow: reviewed
steps: SAL-PL-89u
stopped: reviewed
started: 2026-12-26T15:15:20Z
ended: 2026-12-26T16:00:43Z
branch: sal/tk-969
base: e5b740fe235df41cb41573ad2955794b3ec97718
tokens: 487664
by-model: claude-opus-5-6=109045, claude-sonnet-5-6=269574
budget: 0
---

# Task 20261227-0215-reviewed

## Task

> Read `docs/salon/manual/server.md`, "How the feed reads", first: SAL-PL-89e is merged. `ReadingRepositoryFactory.Reader()` (`src/Salon.Engine/Factories.cs`) gives a `RepositoryReader`: `Open` returns one repository per folder, and tips and head are kept until `Forget()`. `CommitAnswers` in `ReadingRepository.cs` holds what is shared by all readers. SAL-PL-89e added no question about many commits at once, so both new ones are yours. The rule that nothing may become stale comes from the request for this plan.
>
> **A shape that gives the answers of `LandedWork.In` with a constant number of questions**
> 1. H: everything behind head.
> 2. The squashes with a `Join` whose `Commit` is in H. B1: everything behind all their `Carried`, and their `Join`s.
> 3. The squashes whose `Commit` is in H or in B1. B2: everything behind all their `Carried`, and their `Join`s.
> A commit is in where it is in H or in B2. Only a squash with a `Join` carries another squash, and only one level deep: keep both limits, as `In` has them. With one existence question for the merged commits and the carried ones, and head, that is all.
>
> Where a question fails, only what is not yet settled is unknown: a task already found in H is in, whatever fails later. If head or H fails, every merged task is unknown. Today `Describe` is what tells a missing commit; the existence question replaces it. No question is asked where no task is merged (`A_task_that_is_not_merged_…asks_nothing_of_source_control`).
>
> **Git**
> - `GitProcess.Start` closes standard input at once, and nothing passes text to it yet. Start reading the output before or while the ids are written, else a thousand ids can block both sides.
> - Candidates: `rev-list --stdin --ignore-missing`, and `cat-file --batch-check`, where only the type `commit` counts, as in `HasCommit`. Ask git nothing for an empty list. Hold in the contract tests: no ids, all ids missing, some missing, and a commit with two parents.
> - The simulated side has `Store.Ancestry`.
>
> **The reader** (`ReadingRepository.cs`)
> - Forget at the start of each `list_tasks` and `task_status`, so that head is asked.
> - `OfCommits` finds out which commits are there with one `HasCommit` for each. For a history of many ids that would grow again: use the new existence question.
> - Ask existence of git at each call, never from `CommitAnswers.IsThere`, which does not notice a pruned commit.
> - Ancestry can change under fixed ids: a shallow clone that is deepened, `git replace`, a grafts file. A kept history, and the "behind" answers SAL-PL-89e keeps in `CommitAnswers.History`, must be dropped when those records change. The review of SAL-PL-89e found this for `IsAncestor`. The records are in git's common directory: `shallow`, `info/grafts`, `refs/replace` and `packed-refs`. Comparing their stamps needs no git process, so the counts of the other readers stay as they are. Add a test on real git in a class that `RealUseTests` already lists.
>
> **The room.** `DeskRoomFactory` is made by the registrations, so it can take `ReadingRepositoryFactory` with no change in `EngineServices.cs` or `TestEngine.cs`. Give the reader to `LastCommitChecker` only; the rest of `DeskRoom`, and the `ProposalWaits` it is given, keep asking git.
>
> **Tests**
> - Calls and answers: a class in `tests/Salon.Host.Tests`, where `CountingSource` and `LargeWorld` are, with the room from `TestEngine.DeskRoom`, called as in `DeskMergedInLastCommitTests.Call`. Compare two sizes. Count all calls, `Open` too, which `CountingSource` does not count today.
> - `LandedWorkTests` shows how real squashes, a join and a task squashed onto a plan's branch are made: `A_squashed_landing_carries_its_stretch_and_its_join_…` and `A_task_of_no_plan_is_carried_by_its_squash_…`. Judge each commit of your world by `In` and by the new form, and assert that both "in" and "not in" occur.
> - For failures, copy the idea of `Stand.Over` in `ReadingRepositoryTests.cs`, which can fail one named call. `FailingAfterOpen` fails only `Open`.
> - `LargeWorld.AddEnded` puts every ended task's merge at one commit, so it would prove little. Add the new tasks by a member of their own and leave `AddEnded` as it is: `RoundCost` measures with it, and its figures are compared before and after this plan.
>
> **`DeskListCost`**: copy `Measure` and `Trace` from `RoundCost` (git traces, one file for each process), and `MakeBranches` as the example of feeding one git process. Make the thousand commits with one such process too (`git fast-import`), not a thousand. Use `TestRepo`, and `TempFolder` for the data folder: `TestHome` counts as starting the real `salon`, and the class belongs only in the `OnGit` list of `RealUseTests`. If the figure is above two seconds, look beyond git before you name the cause: `DeskRoom.Tasks` reads each log, `LandedWork.Read` reads them again in a new process, and `Held` asks `IPauses.Look` for each task, which reads the pauses file each time. Name what it is; changing those is not part of this step.
>
> **`server.md`**: add an item straight after "A document at a commit", and correct that item where it speaks of kept "behind" answers. SAL-PL-89f adds an item after "The task folders" and SAL-PL-89h rewrites "The Specialists" at the same time; leave those two alone.
>
> The step's line, as the user approved it: **List the Desk's tasks quickly.** `LastCommitChecker` in `src/Salon.Engine/DeskRoom.cs`, which `list_tasks` and `task_status` use, comes to ask git a number of questions that does not grow with tasks, plans or squashes. Today `LastCommitChecker` starts git about five times for each merged task, and `LandedWork.In` asks more for each squash where the commit is not itself behind head. `IRepository` gains two questions, answered by the git and the simulated repository: every commit behind the given commits, through all parents, where a given commit that is absent is passed over; and which of the given commits exist, unless SAL-PL-89e already added that for many at once. Git is given the ids on its standard input, since a thousand ids do not fit a Windows command line. `LandedWork` gains a form that judges many commits against one tip from such sets, with the same answers as `LandedWork.In`: a commit behind the tip, a commit that a squash in the tip carried or joined, and a squash that a later plan's squash carried. `LandedWork.In` stays for its other callers. `DeskRoomFactory` gives the room the reader of SAL-PL-89e, and there is no second cache: the reader keeps a history by the full ids asked about, a few at most, and only where all of those commits exist. Head is asked of git at each call. A new process begins with nothing kept and still asks only these few questions. What is said of each task stays as it is: in the last commit, not in it, or not known. A missing commit is not known for that task alone, and a git call that fails makes the tasks it was to judge not known, never not in. This follows the request's rule that nothing may become stale: a change made by another process, by git or by hand is seen as soon as now, and a crash leaves nothing wrong. Each task's log is still read at each call. A test class `DeskListCost`, marked `[Trait("Tier","slow")]` so that no check runs it and listed in `RealUseTests.cs`, prints the time and the git processes of the first `list_tasks` in a new room, on real git with about 1,000 merged tasks, most of them landed in squashes. The aim is two seconds. The account gives the figure and, if it is above two seconds, what takes the time. `LargeWorld` gains merged tasks with commits of their own, some behind head and some carried by squashes. Tests over `LargeWorld` count calls to git and catch: a list whose calls grow with the number of merged tasks or of squashes, also in a new room with nothing kept; an answer that differs from that of `LandedWork.In` for a direct merge, a squash, a joined commit or a squash inside a later squash; a missing commit told as not in, or making other tasks not known; a commit that a reset took out of head and is still told as in; and a merge made by another process and not seen by the next call. The tests in `DeskMergedInLastCommitTests` pass unchanged. `SourceControlContractTests` holds both repositories to the same answers. `server.md` says what is kept.
>
> This is step SAL-PL-89u of the plan in docs/salon/plans/SAL-PL-89-incremental-reads-in-server-and-status.md.
>
> Your work may need a choice of the plan that you were not given here. Do not guess it: stop, and say which choice is missing.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-6 (high) | passed: `list_tasks` and `task_status` now ask git the same number of questions however many tasks, plans or squashes there are. The work is finished, the plan step is ticked, and I'm writing up the account.  **Tests:** the last run of the selected classes, slow and real-git tiers included, passed with 339 tests and no failures. The `DeskMergedInLastCommitTests` pass unchanged. The new real-git test for changed ancestry records passed in an earlier run. I didn't run the whole suite; the check step does that.  **Cost:** the two-second aim isn't met. `DeskListCost` on this machine, with 1,002 merged tasks:  \| First `list_tasks` in a new room \| Time \| \|---\|---\| \| Task files never read before \| 11.7 s \| \| Task files already read once \| 2.1 s \|  - **Git:** the first call used 7 git processes, taking 0.5 s in all. - **Logs:** reading the task logs once takes 0.8 s when the files have been read before, and each call reads them twice. Reading them for the first time is much slower; in an earlier run that alone took 6.7 s. - **Pauses file:** it is also read once for each task. I saw this in the code but didn't time it.  Changing the log or pauses reads wasn't part of this step.  **Beyond what the plan named:** - **A third `IRepository` member:** besides the two new questions (`Present` and `Behind`), I added `AncestryRecords`. It lets the reader drop kept history when git's ancestry records change, without the engine knowing git's file names. - **One unlisted file:** `Salon.SourceControl.Simulated/Store.cs` now walks the history of many commits in one pass, so the simulated `Behind` doesn't repeat the walk for each one. - **One more record watched:** `reftable/tables.list`, on top of the four the task listed.  `server.md` now has an item on what the Desk's list keeps, and the item above it says when kept ancestry answers are dropped.  **A gap I noticed and left:** kept file reads are still not dropped after `git replace`, so a running program could show a replaced commit's old files. This was already so before this step, and I've recorded it as a follow-up. | 269574 | 3531b727 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-6 (high) | passed: - unverified: The DeskListCost figures were not seen again   DeskListCost passed here with every tier on, but the test tool does not show what a passing test prints, so the account's figures (11.7 s for files never read, 2.1 s once read, 7 git processes, 0.5 s in git) rest on the author's word. To see them, run: dotnet test tests/Salon.Host.Tests --filter "FullyQualifiedName~DeskListCost" --logger "console;verbosity=detailed". Expect one line with about 1,002 merged tasks, about 7 git processes and well under a second in git. - follow-up: First list_tasks takes 11.7 s against an aim of 2 s   By the author's figures git is 0.5 s of it. A first reading of the logs alone took 6.7 s, in a different run, and a second reading takes 0.8 s. That leaves roughly 3 to 4 s of the 11.7 s unnamed. The pauses file, which DeskRoom.Held asks for once per task, was named from the code and not timed. The step put changing these reads out of its scope. A later step should time DeskRoom.Tasks, LandedWork.Read and Held apart on files never read, then share one reading of each log between DeskRoom.Tasks and LandedWork.Read. The account says each call reads the logs twice; LandedWork keeps what it read by the log's stamp (LandedWork.Recorded), so that holds only for the first call in a process, or for a log that moved. - follow-up: Kept file reads outlive git replace   CommitAnswers.Documents in src/Salon.Engine/ReadingRepository.cs is not dropped when AncestryRecords differs; only AncestryAnswers is. After `git replace` of a commit, ReadFileAt and the file lists of that commit still answer from before in a running program. This was so before this step, which asked only for histories and the "behind" answers, and the author names it too. server.md's item "A document at a commit" still says that what a commit holds never changes. - follow-up: New git test sits between the class's fields   In tests/Salon.Engine.Tests/GitSourceControlTests.cs, A_reader_asks_ancestry_again_once_gits_records_change_what_lies_behind_a_commit was put between the fields _folders and _source, with no blank line before _source. Move it below Dispose and the helpers, with the other tests. It also does not say why the simulated repository will not do, which AGENTS.md asks of a process test: the simulation has no such records, and its AncestryRecords is always empty. | 218090 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `AF815EFC57074346`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 11,479 tests passed

## Tool calls

- implement attempt 1: `search_files` 29, `read_file` 20, `build` 3, `test` 5, `report` 1, `plan_step` 1
- review attempt 1: `read_file` 15, `search_files` 6, `test` 1, `report` 1, 2 refused

## Session compressions

- implement attempt 1: 1

## Friction

- waited: 12 min in all to start or for the machine's resources
- refused: review attempt 1: `read_file` refused 2 times: "Choose part (optionally whole), line with lines, or after or offset with count."
- review finding: review attempt 1: passed with findings: "- unverified: The DeskListCost figures were not seen again   DeskListCost passed here with every tier on, but the test tool does not show what a passing test prints, so the account's figures (11.7 s for files never read, 2.1 s once read, 7 git processes, 0.5 s in git) rest on the author's word. To see them, run: dotnet test tests/Salon.Host.Tests --filter "FullyQualifiedName~DeskListCost" --logger "console;verbosity=detailed". Expect one line with about 1,002 merged tasks, about 7 git processes and well under a second in git. - follow-up: First list_tasks takes 11.7 s against an aim of 2 s   By the author's figures git is 0.5 s of it. A first reading of the logs alone took 6.7 s, in a different run, and a second reading takes 0.8 s. That leaves roughly 3 to 4 s of the 11.7 s unnamed. The pauses file, which DeskRoom.Held asks for once per task, was named from the code and not timed. The step put changing these reads out of its scope. A later step should time DeskRoom.Tasks, LandedWork.Read and Held apart on files never read, then share one reading of each log between DeskRoom.Tasks and LandedWork.Read. The account says each call reads the logs twice; LandedWork keeps what it read by the log's stamp (LandedWork.Recorded), so that holds only for the first call in a process, or for a log that moved. - follow-up: Kept file reads outlive git replace   CommitAnswers.Documents in src/Salon.Engine/ReadingRepository.cs is not dropped when AncestryRecords differs; only AncestryAnswers is. After `git replace` of a commit, ReadFileAt and the file lists of that commit still answer from before in a running program. This was so before this step, which asked only for histories and the "behind" answers, and the author names it too. server.md's item "A document at a commit" still says that what a commit holds never changes. - follow-up: New git test sits between the class's fields   In tests/Salon.Engine.Tests/GitSourceControlTests.cs, A_reader_asks_ancestry_again_once_gits_records_change_what_lies_behind_a_commit was put between the fields _folders and _source, with no blank line before _source. Move it below Dispose and the helpers, with the other tests. It also does not say why the simulated repository will not do, which AGENTS.md asks of a process test: the simulation has no such records, and its AncestryRecords is always empty."

## Files reported changed

- `docs/salon/manual/server.md`
- `src/Salon.Engine/DeskRoom.cs`
- `src/Salon.Engine/Factories.cs`
- `src/Salon.Engine/LandedWork.cs`
- `src/Salon.Engine/ReadingRepository.cs`
- `src/Salon.SourceControl.Abstractions/ISourceControl.cs`
- `src/Salon.SourceControl.Git/GitProcess.cs`
- `src/Salon.SourceControl.Git/GitSourceControl.cs`
- `src/Salon.SourceControl.Simulated/SimulatedRepository.cs`
- `src/Salon.SourceControl.Simulated/Store.cs`
- `tests/Salon.Core.Tests/RealUseTests.cs`
- `tests/Salon.Core.Tests/SourceControl/SourceControlContractTests.cs`
- `tests/Salon.Engine.Tests/GitSourceControlTests.cs`
- `tests/Salon.Host.Tests/CountingSource.cs`
- `tests/Salon.Host.Tests/DeskListCost.cs`
- `tests/Salon.Host.Tests/DeskListCountsTests.cs`
- `tests/Salon.Host.Tests/LargeWorld.cs`
- `tests/Salon.Host.Tests/ReadingRepositoryTests.cs`
