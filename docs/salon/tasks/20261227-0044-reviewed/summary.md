---
task: 20261227-0044-reviewed
address: SAL-TK-959
workflow: reviewed
steps: SAL-PL-89e
stopped: reviewed
started: 2026-12-26T13:44:34Z
ended: 2026-12-26T15:00:46Z
branch: sal/tk-959
base: 1f49a2c1f8afb9f2f0ea76dc70f7722709b7b62b
tokens: 970677
by-model: claude-opus-5-6=256973, claude-sonnet-5-6=456731
budget: 0
---

# Task 20261227-0044-reviewed

## Task

> The rule above the gain, from the request this plan was written for: nothing may become stale. A change made by another process, by git or by hand is seen as soon as it is today, and a crash leaves nothing wrong. Where a saving and this rule conflict, drop the saving and say so in your account.
>
> ## Where to start
> - `src/Salon.Host/ReadingRepository.cs`: the `DispatchProxy` to move. Today `Head` and the reads of a commit call git inside `_lock`, and a null or empty answer is kept whether the commit is there or not.
> - `src/Salon.Host/FolderTaskFeed.cs`, the nested `RepositoryPlans`: `Refresh` calls `ReadingRepository.Forget`, and two places open with `ReadingRepository.Over(PlanLandings.Open(path, sourceControl))`. It is the only user today. The file was changed by the step before this one, which opened a look around each refresh (`TaskListing`). Leave that as it is.
> - `src/Salon.Engine/Factories.cs` and `EngineServices.cs`: how factories are written and registered.
> - `src/Salon.SourceControl.Abstractions/ISourceControl.cs`: `IRepository`. Its comments are the contract, so the new question gets one that says what it answers for a commit that is absent, and that it does not throw for that.
> - `src/Salon.SourceControl.Git/GitSourceControl.cs`: `IsAncestor`, `PathsChanged`, `TryResolve`, `WasGiven`. `src/Salon.SourceControl.Simulated/SimulatedRepository.cs`: the same members over `store.Commits`.
> - `src/Salon.Engine/LandedWork.cs`, `In`: why there are so many ancestry questions.
>
> ## Tests to copy
> - `tests/Salon.Host.Tests/FeedCountsTests.cs` with `CountingSource.Over` and `SimulatedFeeds.Feed` from `CountingSource.cs`. `A_branch_moved_between_two_refreshes_…` shows how to move a branch from outside.
> - `CountingRepository` counts a call by name, and by arguments only for `ReadFileAt`. Counting the same ancestry asked twice needs the arguments of `IsAncestor` too.
> - `tests/Salon.Core.Tests/SourceControl/SourceControlContractTests.cs`: put the new test beside `A_commit_that_is_not_there_is_still_not_found_after_other_full_ids_were_given_out`, and use its full id that names nothing.
> - `ReadingRepositoryTests.cs` is a new file. For the test of one reader waiting on another, block a stand-in's call with a signal and let the second reader finish meanwhile. No sleep and no clock decides it.
>
> ## Traps found in the code
> - **When existence is asked.** If a question gives "missing", the commit then arrives, and only then is existence asked, a wrong answer is kept for good. The commits must be known to be there before the question whose empty answer is kept. A commit once known to be there need not be asked about again. Do not add a git process to every question: an answer that is not null, false or empty needs no existence check.
> - **A failure of git is not an answer.** `GitRepository.IsAncestor` gives false for any exit code but 0, and only 1 means "no". `ReadFileAt` and `FileExistsAt` likewise turn a failed run into null or false. Today such an answer lasts one question; kept, it would last for the life of the process. Do not let a failed run be kept. How is yours to choose; the contract that these members do not throw for a missing commit stays.
> - **Forgetting while a call is under way.** With git called outside the lock, a `BranchTips` or `Head` that began before a reader's `Forget` can end after it. Its answer must not be kept as fresh. Test this.
> - **Two threads asking the same thing.** Both may ask git. The order by which the oldest answers are dropped must not then hold a key twice, or an answer still counted as kept is dropped early.
> - **Only full commit ids are kept**, for both arguments of `IsAncestor` and `PathsChanged`. A branch name or `HEAD` goes through.
> - **What "one repository" is.** Answers are shared by repository, not by the folder opened: working copies share commits with the main checkout, and `MainRootFolder` names it. Compare paths as the platform does (`TaskListing.PathComparer` shows the way). Two repositories must never share an answer.
> - **A reader's `Open` takes an author too.** `Carries` and every commit depend on the author, so a repository opened for one author is not handed out for another.
> - **Folder checks of `Open`.** It throws for a folder that is gone or in no repository. Do not keep a failure to open.
> - **Calls that change something** go straight through and are never kept. Which callers use a reader at all is for later steps: here only `FolderTaskFeed` does.
>
> ## Settled
> - Sharing works only if the instance is shared. `HostApp.cs` and `StatusCommand.cs` make the `FolderTaskFeed`, so the registered factory has to reach it from there. The plan's territory covers both, though the step's `Files:` does not list them; keep the change there to handing it over. A feed that quietly makes a factory of its own would share nothing.
> - `tests/Salon.Host.Tests/RoundCost.cs` also constructs the feed. It is the harness for the figures before and after, so if a constructor changes, change only that call and nothing it measures.
> - Leave `PlanRunner`, `PlanScheduler`, `ProposalWaits` and `SpecialistPictures` as they are. Later steps move them to the factory: a plan round will forget tips and head after each act within the round, and the reading of Specialists at the start of each reading. So a reader's forgetting is cheap, can be called at any time, and leaves the shared commit answers and other readers alone.
> - Nothing is written to disk.
> - A quiet refresh of the feed must ask git for no more than now. `FeedCountsTests` holds that and keeps passing.
>
> ## The manual
> `docs/salon/manual/server.md`, "How the feed reads": change the items "The branch list" and "A document at a commit" to say what is kept, for whom, up to how many, and when it is dropped, with the rule for a commit that is not there yet. Leave the items on task folders and `task.json` alone.
>
> ## Say in your account
> The name of the factory and how a caller gets a reader, a source control from it, and forgets: the later steps are briefed from that. Say too which guards you saw fail when taken out.
>
> The step's line, as the user approved it: **Keep commit answers in the engine.** `ReadingRepository` moves from `src/Salon.Host` to `src/Salon.Engine`, and a factory registered in `EngineServices.cs` shares its commit answers between all readers of one repository. The factory also gives a reader a source control whose `Open` returns that reader's one repository for each folder until the reader forgets it. SAL-PL-89f and SAL-PL-89h use the factory. `ReadingRepository` keeps `IsAncestor` and `PathsChanged` for full commit ids besides what `ReadingRepository` keeps now, with a bound for those answers far above the 512 kept for documents, since `LandedWork` asks one for each squash. `ReadingRepository` calls git outside its own lock. An answer of null, false or empty is kept only when every commit asked about exists, so `IRepository` gains a question for that, answered by the git and the simulated repository. A test in `SourceControlContractTests`, which both repositories run, holds the two to the same answer for a commit that is there and for a commit that is absent. Branch tips and head stay each reader's own and are forgotten by that reader. `FolderTaskFeed` uses the moved class. `server.md` says what is kept and when it is dropped. Tests copy `FeedCountsTests` and catch: the same ancestry asked of git twice; a commit that arrives after a question about it and is still answered as missing; a branch moved by git and not seen at the next look; and one reader left waiting on another's call to git.
>
> This is step SAL-PL-89e of the plan in docs/salon/plans/SAL-PL-89-incremental-reads-in-server-and-status.md.
>
> Your work may need a choice of the plan that you were not given here. Do not guess it: stop, and say which choice is missing.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-6 (high) | passed: Step `SAL-PL-89e` is built, ticked in the plan and reported; this is the final summary.  **For the later steps** - **Factory:** `ReadingRepositoryFactory` (in `Factories.cs`), registered in `EngineServices.cs`. There is one per program. - **Reader:** `factory.Reader()` returns a `RepositoryReader`, which is an `ISourceControl`. Its `Open(folder, author)` gives the same repository for that folder and author until it forgets. - **Forgetting:** `reader.Forget()` drops branch tips and head, including in repositories you still hold. It asks git nothing and leaves shared commit answers and other readers alone.  **What changed** - `ReadingRepository` is now in the engine and calls git outside its lock. - Commit answers are shared per repository: up to 512 file reads, and up to 100,000 ancestry and changed-path answers. - A null, false or empty answer is kept only if the commits were already known to exist. `IRepository.HasCommit` answers that. - A failed git run now throws instead of answering "no". This affects every caller, including `Merge` and `FastForward`, which are documented not to throw for a move that can't be made. - The feed uses one reader for each repository's plans, and `server.md` describes what is kept and when it is dropped.  **Testing** The build passes, and the selected tests passed in every tier, including the source control contract tests on real git. I did not run the full suite.  - **Guards seen to fail when removed:** the existence check, and the check that discards a late `Head` or `BranchTips` answer. The second test first passed without its guard, so I fixed the test. - **Guards not tried that way:** calling git outside the lock, the single entry in the drop order (which has no test), and the handling of failed git runs.  **One limit on "nothing may become stale"** A commit once known to exist isn't checked again. A later shallow-clone deepening, `git replace`, grafts or a gc prune could leave an old answer in place until restart.  **Files outside the step's list** - `HostApp.cs` and `StatusCommand.cs` only pass the factory to the feed. - Several test files changed because the feed's constructor gained a parameter. - `GitSourceControlTests.cs` has the new test for failed git runs. | 361623 | e029b2af |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-6 (high) | failed: - to fix: FileExistsAt says no to a folder with a trailing slash   src/Salon.SourceControl.Git/GitSourceControl.cs, FileExistsAt and Entry. The old `cat-file -e <id>:docs/plan/` finds the folder. The new code runs `ls-tree <id> -- docs/plan/`, which lists what is in the folder (ListFilesAt in the same file relies on that), so no entry ends with "\tdocs/plan/" and Entry gives null: the answer is now false for a folder that is there.      A user can meet this. A Specialist's `sources` may name a folder, Specialists.InRepository accepts `docs/plan/`, and SpecialistSources.Touches trims the slash on purpose. SpecialistSources.LastChanges asks FileExistsAt(head, source) with the source as written, so the Specialist would be told "`docs/plan/`: not in this commit." of a folder that exists. SimulatedRepository.FileExistsAt trims slashes, so the two repositories now disagree and no first-tier test can show it. Through a reader the wrong false would also be kept.      Make the git repository answer true again for a folder written with a trailing slash. Add that row to FileExistsAt_is_true_for_a_file_or_folder_of_that_commit_and_false_for_a_missing_path_or_commit in SourceControlContractTests, which both repositories run. ReadFileAt must still give null for such a path. Found by reading; I could not run git on it. - to fix: Stray indent and an unwrapped passage   src/Salon.Engine/EngineServices.cs: `.AddSingleton<TaskArchiveFactory>()` was pushed four spaces in by the line added above it, so it reads as nested under ReadingRepositoryFactory. Put it back in line with the rest of the chain.      docs/salon/manual/server.md, "The branch list": the new sentences stand on one line of over 250 characters, where the list around it is wrapped at about 100. Wrap them. - follow-up: Two concurrent Opens of one reader give two repositories   src/Salon.Engine/ReadingRepository.cs, RepositoryReader.Open. Two threads that open the same folder and author at once both miss, both open, and the second overwrites the first in _opened. Each then holds a repository with its own head and tips, so the promise of one repository until Forget does not hold and BranchTips is asked twice. No answer is wrong. The feed opens from one refresh at a time, so it matters only if SAL-PL-89f or SAL-PL-89h shares a reader between threads. Returning the one already kept, where there is one and nothing was forgotten, would settle it. - follow-up: Merge and FastForward can throw after they have moved   src/Salon.SourceControl.Git/GitSourceControl.cs. Both call IsAncestor(id, "HEAD") after git exits with 0. If that run of git fails, they now throw with the merge already made; before, they returned words saying it was not in what is checked out, which was wrong too. Driver's merge catches SourceControlException and records MergeHeld. The comments of Merge and FastForward in ISourceControl.cs do not mention this case. Say there what a failed confirmation does, or have these two return a reason. | 304784 |  |
| implement | 2 | claude-sonnet-5-6 (high) | passed: Step `SAL-PL-89e` is built and ticked, and the review's findings are fixed. The build passes and the selected tests pass, including the source control tests on real git. I did not run the full suite.  **For the later steps** - **Factory:** `ReadingRepositoryFactory` (in `Factories.cs`), registered once per program in `EngineServices.cs`. - **Reader:** `factory.Reader()` returns a `RepositoryReader`, which is an `ISourceControl`. Its `Open(folder, author)` gives the same repository for that folder and author until the reader forgets, even if two threads open it at once. - **Forgetting:** `reader.Forget()` drops branch tips and head, including in repositories you still hold. It asks git nothing, and leaves shared commit answers and other readers alone.  **What the work does** - `ReadingRepository` is now in the engine and calls git outside its lock. - Commit answers are shared per repository: up to 512 file reads, and up to 100,000 ancestry and changed-path answers. - A null, false or empty answer is kept only if the commits were already known to exist. The new `IRepository.HasCommit` answers that for both repositories. - A failed git run now throws instead of answering "no", for every caller. - `Merge` and `FastForward` can therefore throw after the move is made, if git then fails to confirm it. Their comments in `ISourceControl.cs` now say so. - The feed uses one reader for each repository's plans, and `server.md` says what is kept and when it is dropped.  **Fixed after review** - `FileExistsAt` finds a folder written with a trailing slash again. It also accepts a leading `./`, which by my reading had broken the same way. The simulated repository now gives the same answers, and the contract test covers these cases. - Two threads opening the same folder on one reader now get one repository. - The stray indent and the unwrapped passage in `server.md` are fixed.  **Guards seen to fail when taken out** - The check that a commit exists before keeping a "no". - The check that discards a late `Head` or `BranchTips` answer. - The check that gives two concurrent opens one repository.  I did not try taking out three others: calling git outside the lock, listing each kept question only once in the drop order (no test covers it), and throwing on a failed git run.  **One limit on "nothing may become stale"** A commit once known to exist is not asked about again. A later deepening of a shallow clone, `git replace`, grafts or a gc prune could leave an old answer in place until salon restarts.  **Files outside the step's list** - `HostApp.cs` and `StatusCommand.cs` only pass the factory to the feed. - Several test files changed because the feed's constructor gained a parameter. - `GitSourceControlTests.cs` in `tests/Salon.Engine.Tests` has the test for failed git runs. | 95108 | 5a98357e |
| check | 2 | driver | passed: checks passed | 0 |  |
| review | 2 | claude-opus-5-6 (high) | passed: - follow-up: A kept "no" outlives a deepened shallow clone   src/Salon.Engine/ReadingRepository.cs, OfCommits and CommitAnswers. IsAncestor can be false for two commits that are both there, because a shallow clone lacks the history between them. After `git fetch --unshallow` the true answer is yes, but the kept "no" stands until the program restarts or 100,000 newer answers push it out. `git replace` and grafts do the same. So does a commit that was known, then pruned, asked about while gone, and fetched back. Before this change IsAncestor was asked each time, so this departs from the rule that nothing may become stale. The approved step says to keep a "no" where every commit exists, so the code does what was asked, and the author names the limit. server.md does not mention it. Before SAL-PL-89f and SAL-PL-89h let the plan round decide on these answers, the person should either accept the limit and have server.md state it, or have "no" answers of IsAncestor not kept in a shallow repository. - follow-up: No test holds the drop order of kept answers   src/Salon.Engine/ReadingRepository.cs, KeptAnswers.Keep. By reading, the code is right: TryAdd puts a question in the order once, even when two threads asked it together. No test covers this or the bound, as the author says. If the guard were lost, answers would be dropped early and git asked more often, but no answer would be wrong. A first-tier test could hold two readers in the same question, let both finish, fill the documents to their bound and check that the answer is still kept. | 209162 |  |

## Texts that judged

- review attempt 2: role `32AC211DC710CBE4`, templates `BE48C48AD796AF3A`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 11,465 tests passed
- check attempt 2: `build` exited 0: passed
- check attempt 2: `test` exited 0: 11,466 tests passed

## Tool calls

- implement attempt 1: `read_file` 26, `search_files` 34, `list_files` 1, `delete` 1, `build` 3, `test` 6, `plan_step` 1, 2 refused
- review attempt 1: `read_file` 13, `search_files` 11, `list_files` 1, `test` 1
- implement attempt 2: `search_files` 13, `read_file` 5, `build` 1, `test` 4, `plan_step` 1
- review attempt 2: `read_file` 12, `search_files` 4, `test` 1

## Session compressions

- implement attempt 1: 1

## Loops

- review back to implement, iteration 1

## Friction

- refused: implement attempt 1: `read_file` refused once: "Give a path listed by list_files."
- refused: implement attempt 1: `edit_file` refused once: "Give text that occurs exactly once in this file."
- waited: 24 min in all to start or for the machine's resources
- review finding: review attempt 2: passed with findings: "- follow-up: A kept "no" outlives a deepened shallow clone   src/Salon.Engine/ReadingRepository.cs, OfCommits and CommitAnswers. IsAncestor can be false for two commits that are both there, because a shallow clone lacks the history between them. After `git fetch --unshallow` the true answer is yes, but the kept "no" stands until the program restarts or 100,000 newer answers push it out. `git replace` and grafts do the same. So does a commit that was known, then pruned, asked about while gone, and fetched back. Before this change IsAncestor was asked each time, so this departs from the rule that nothing may become stale. The approved step says to keep a "no" where every commit exists, so the code does what was asked, and the author names the limit. server.md does not mention it. Before SAL-PL-89f and SAL-PL-89h let the plan round decide on these answers, the person should either accept the limit and have server.md state it, or have "no" answers of IsAncestor not kept in a shallow repository. - follow-up: No test holds the drop order of kept answers   src/Salon.Engine/ReadingRepository.cs, KeptAnswers.Keep. By reading, the code is right: TryAdd puts a question in the order once, even when two threads asked it together. No test covers this or the bound, as the author says. If the guard were lost, answers would be dropped early and git asked more often, but no answer would be wrong. A first-tier test could hold two readers in the same question, let both finish, fill the documents to their bound and check that the answer is still kept."

## Files reported changed

- `docs/salon/manual/server.md`
- `src/Salon.Cli/StatusCommand.cs`
- `src/Salon.Engine/EngineServices.cs`
- `src/Salon.Engine/Factories.cs`
- `src/Salon.Engine/ReadingRepository.cs`
- `src/Salon.Host/FolderTaskFeed.cs`
- `src/Salon.Host/HostApp.cs`
- `src/Salon.SourceControl.Abstractions/ISourceControl.cs`
- `src/Salon.SourceControl.Git/GitSourceControl.cs`
- `src/Salon.SourceControl.Simulated/SimulatedRepository.cs`
- `tests/Salon.Core.Tests/SourceControl/GitSourceControlTests.cs`
- `tests/Salon.Core.Tests/SourceControl/SourceControlContractTests.cs`
- `tests/Salon.Engine.Tests/StatusPauseTests.cs`
- `tests/Salon.Host.Tests/CountingSource.cs`
- `tests/Salon.Host.Tests/FeedTests.cs`
- `tests/Salon.Host.Tests/FolderTaskFeedGitTests.cs`
- `tests/Salon.Host.Tests/MachineTests.cs`
- `tests/Salon.Host.Tests/PageTimingTests.cs`
- `tests/Salon.Host.Tests/ReadingRepositoryTests.cs`
- `tests/Salon.Host.Tests/RoundCost.cs`
- `tests/Salon.Host.Tests/SimulatedHost.cs`
