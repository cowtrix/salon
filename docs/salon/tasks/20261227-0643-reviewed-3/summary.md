---
task: 20261227-0643-reviewed-3
address: SAL-TK-991
workflow: reviewed
steps: SAL-PL-89n
stopped: reviewed
started: 2026-12-26T19:43:18Z
ended: 2026-12-26T20:41:03Z
branch: sal/tk-991
base: 2bdee064267b3eb0bbd4f13b7cea993399d61ac8
tokens: 1013958
by-model: claude-opus-5-6=262696, claude-sonnet-5-6=488566
budget: 0
---

# Task 20261227-0643-reviewed-3

## Task

> **Look first**
> Look in the git history of `src/Salon.Engine/PlanChanges.cs` and `tests/Salon.Engine.Tests/PlanActivityReadingTests.cs` for merged work of SAL-PR-79, SAL-PR-90 and SAL-PR-93. No trace of it was found in the files when this was written. If some has merged since, read it before changing code beside it, and check the list below against it.
>
> **Where it starts**
> - `src/Salon.Engine/PlanActivityReading.cs`, `Tell`: for a running plan whose change waits, it calls `PlanChanges.Unapprovable` at every telling. The feed tells a running plan again every few seconds with nothing moved. `Held` (line 72) makes a new `PlanBranches` at each call, so the merge it computes is never kept.
> - `src/Salon.Engine/PlanHolds.cs`, `Incoming`: `_incoming` belongs to one `PlanBranches`. On a miss, `MergeCommits` writes a commit.
> - `src/Salon.Engine/Factories.cs`, `PlanBranchesFactory`: one serves the whole program, so what is shared for a repository can live there, keyed by its main checkout's folder. `PlanLandings.cs:461` and `PlanTasks.cs:137` get theirs from it too.
>
> **What `PlanChanges.Unapprovable` reads** (`PlanChanges.cs:184`, through `Read` with `waiting: true`). Check it against the code; it is wider than the plan's own log and tips:
> - the plan's state as the caller gives it, and its document at its branch's tip;
> - the files that a `Does:` line names, on the checkout's disk (`PlanFiles.WithNamed`);
> - through `CurrentPlans.Read`: every plan document in the checkout, `done/` and `declined/` too, every plan's log, and the document of every other approved plan that has not ended, at its branch's tip;
> - `salon.json` on disk, for the protected paths;
> - through `DraftedPlans.Read`: the catalogue, its mark in git's shared folder, and `salon.json`.
>
> `PlanFiles.Stamp(checkout)` covers the plan documents and `salon.json`.
>
> **What is settled**
> - A stale answer is worse than a slow one. If the stamp cannot cover a part, read that part each time. If that leaves nothing worth keeping, keep nothing and say so in your report.
> - Take the stamp before reading what it covers.
> - `Tell` is given a state folded earlier. A stamp of the log taken inside `Tell` may be newer than that state, and would then keep an old answer under a new stamp. Tie what is kept to the state given.
> - `Unapprovable` gives an empty list when it fails to read, the same as for "may be approved". A failure must not be kept. If telling the two apart needs a change in `PlanChanges.cs`, make it small; the answer to its other caller, `PlanCheck.cs:462`, stays the same.
> - For merges, keep the paths, or that the two conflict. A merge or git call that fails is an error and is not kept. Keep the present rule that a pair is dropped once either commit is no longer a branch's tip, so what is kept stays bounded.
> - What a commit id stands for can change, as after `git replace`. `RecordedAnswers` in `src/Salon.Engine/ReadingRepository.cs` drops kept answers when `AncestryRecords` differs. Give the kept merges the same guard.
> - The feed, the scheduler and commands may ask at the same time, so what is shared must bear that.
> - Merges that make a commit salon goes on to use, such as a landing or a taking in, are not touched.
>
> **Tests**
> - Copy the fixture of `tests/Salon.Engine.Tests/PlanActivityReadingTests.cs`: `Told` with a `ChangeProposed` gives a waiting change, and `CheckOutThePlanBehind` gives the case that merges. It passes a state that is in no log, so write the plan's log where a test needs its stamp.
> - `CountingSource` in `tests/Salon.Host.Tests/CountingSource.cs` shows how calls to git are counted, but `Salon.Engine.Tests` cannot use that project. `CatalogueSimulatedTests.cs:168` holds `PlanBranches.Kept` to 1 and must still pass.
> - Beside the cases in the step's line, test a move in something that is not the plan's own: another approved plan's branch or log, and `salon.json`. Test too that a failed reading is not kept, and that a second `PlanBranches` from the factory writes no commit for the same pair.
>
> **Manual**
> In `server.md`, under "How the feed reads", add an item on what is kept of a waiting change and of a merge, and what drops each.
>
> The step's line, as the user approved it: **Keep held changes' answers.** `PlanActivityReading` reads the answer of `PlanChanges.Unapprovable` again only when something that it depends on has moved: the plan's log stamp, the branch tips, or the files that it reads. Find what `PlanChanges.Unapprovable` reads before keeping anything, and keep nothing for a part that no stamp or commit id covers. The merges that `PlanBranches.Incoming` in `PlanHolds.cs` computes are kept by the pair of commit ids for all readers of a repository, the paths and the conflict only and never the merge commit, so that `PlanActivityReading` and `PlanLandings` write no commit for a pair already merged. Tests catch: a second reading of a quiet waiting change that reads the whole change or writes a merge commit; and a branch moved by git, or a file edited by hand, after which the old answer is still given.
>
> This is step SAL-PL-89n of the plan in docs/salon/plans/SAL-PL-89-incremental-reads-in-server-and-status.md.
>
> Your work may need a choice of the plan that you were not given here. Do not guess it: stop, and say which choice is missing.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-6 (high) | passed: I built step `SAL-PL-89n` and ticked it. The build passes, and so do the test classes I selected, with the project's tier filter.  **What it does now** - **Waiting changes:** the feed keeps a change's refusals. It reads them again only when something they were read from has moved: the plan's state, a plan document, a plan's log or branch tip, `salon.json`, the catalogue, a file a `Does:` line names, or git's ancestry records. - **Failed readings:** these are never kept, including one where another plan couldn't be read. - **`Does:` lines:** a change whose plans name files is read twice before it is kept, because the file names are only known after the first reading. - **Merges:** each pair of commits is kept once for all readers of a repository, as the changed paths or "they conflict". No second merge commit is written for that pair. - **Tests and manual:** the new tests are in `HeldAnswerTests.cs`, and `server.md` has the new item under "How the feed reads".  **Files changed outside the plan's list** - **`PlanBranches.cs`:** it now takes the kept merges from its factory. - **`PlanChanges.cs`:** the reading now says whether it failed, couldn't read a plan, or looked for files. `salon plan view` gets the same answer as before. - **`ReadingRepository.cs`:** a reader now answers `BranchTips` from the list it already holds. Without this, the check for moved branches could see newer tips than the reading and keep a stale answer. - **`Catalogue.cs`:** I made the mark file's name visible to the new check.  **Not verified** - **Git history:** I had no tool to read it, so I couldn't look for merged work of SAL-PR-79, 90 and 93. The files show no trace of them. - **Wider runs:** I didn't run the full test suite (the check step does) or a server against a real git repository.  **Limits** - **Edits it can't see:** editing the target of a symbolic link that a `Does:` line names isn't noticed. Neither is a change to git's merge settings while both commits stand. A restart clears both. - **An unreadable plan:** while an approved, unfinished plan stays unreadable, waiting changes in that repository are read every time, as they were before. | 361904 | c2b161a9 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-6 (high) | failed: - to fix: Nothing is kept for a plan whose check run was killed   `PlanActivityReading.Unapprovable` gives the kept answer only where `ReferenceEquals(kept.State, state)`. The feed keeps the folded state in `Read.State`, but passes `RunningChecks.Standing(state)` to `Tell` (`src/Salon.Host/FolderTaskFeed.cs:704`). Where `state.Checking` is set and its runner is dead, `Standing` returns `state with { … }`, a new object at each call. The comparison then never holds, so a quiet waiting change is read whole at every telling (`UnmetLook`, 5 seconds), which is the fault this step is to end.      This lasts: `Checking` in the log is cleared only by a later check event or a landing event. A server or `salon` process killed during a recheck leaves it set while the change waits on the person. The feed itself says of this case: "What ran checks may be gone with nothing of the log moved."      Comparing by value will not mend it, because `PlanChecksRun.Cut` builds a new `Checks` list each time. Give `Tell` the same standing state while the folded state and the runner's life are unchanged (for example, held beside `State` in the feed's `Read`), or tie the answer to the folded state in another way that does not read the log's stamp inside `Tell`.      Test it from the first tier: a log with a `ChecksBegun` whose runner is gone and a change that waits, told twice as the feed tells it, reads the change once. Also test what the comparison is there for, which no test holds now: a state folded before the log moved is told after the move, and then the newer state is told with nothing else moved. The second telling must read again. - to fix: A failed read of the catalogue or its mark is kept   The task settles that a failure must not be kept, and `server.md` now says that a reading that failed is not kept. One failure still is. `Catalogue.NextNumberIn` (`src/Salon.Engine/Catalogue.cs:137`) and `ReadMark` (line 248) catch `IOException` and `UnauthorizedAccessException` and answer 1 or nothing. `DraftedPlans.Read` then returns too few drafted plans, and `PlanRuns.Refusals` refuses the change with "there is no plan …" for a wait on a drafted plan. `ReadWaiting` returns this as a good reading with `Unread` false.      The length and write time of a file that was only held open do not move, so `Mark` is the same at the next telling and the false "Can no longer be approved" stays until something else moves. Before this change the next telling put it right. The higher of the file and the mark is taken, so it shows where the one that failed was the only one that knew the number, as when the checkout's catalogue was put back and the mark could not be opened. `RefreshUnapproved` in `FolderTaskFeed.cs` already allows for a file that was held open with its stamp unmoved.      Let the reading say that the catalogue or its mark could not be opened, and do not keep the answer then. A file that is missing, or whose content is not valid, is covered by the stamp and may be kept. The answers to the other callers stay as they are. Test it with the mark or the catalogue held open with `FileShare.None` during the first reading and released before the second, with no stamp moved. - unverified: History of SAL-PR-79, SAL-PR-90 and SAL-PR-93 not read   The task asks for the git history of `src/Salon.Engine/PlanChanges.cs` and `tests/Salon.Engine.Tests/PlanActivityReadingTests.cs` to be looked at first. Neither the author nor this review had a tool that reads history. A search of the files finds only SAL-PR-79, in the plan's document and in a planning task's summary, where it is a proposal. To settle it, run `git log --oneline -- src/Salon.Engine/PlanChanges.cs tests/Salon.Engine.Tests/PlanActivityReadingTests.cs` on the plan's branch and on main. Expect no commit of a task made from those three proposals. | 325818 |  |
| implement | 2 | claude-sonnet-5-6 (high) | passed: Both review findings on step `SAL-PL-89n` are fixed, and the step stays ticked. The build passes, and so do the test classes I selected, with the project's tier filter.  **What it does now** - **Waiting changes:** the feed keeps a change's refusals. It reads them again only when something they were read from has moved: the plan's state, a plan document, a plan's log or branch tip, `salon.json`, the catalogue or its mark, a file a `Does:` line names, or git's ancestry records. - **Failed readings:** these are never kept. This includes a reading that couldn't read another plan, or couldn't open the catalogue or its mark. - **`Does:` lines:** a change whose plans name files is read twice before it is kept, because the file names are only known after the first reading. - **Merges:** each pair of commits is kept once for all readers of a repository, as the changed paths or "they conflict". No second merge commit is written for that pair. - **Manual:** `server.md` describes this under "How the feed reads".  **Fixed since the review** - **Killed check run:** a plan whose check run was killed now keeps its answer. `RunningChecks.Standing` gives back the same object each time for the same folded state. - **Catalogue held open:** a catalogue or mark that exists but can't be opened now stops the answer being kept. So does git failing to say where the mark is. A missing or invalid file is still kept. - **New tests:** `HeldAnswerTests.cs` covers the killed run, a state folded before the log moved, and the catalogue or mark held open.  **Files changed outside the plan's list** - **`PlanBranches.cs`:** takes the kept merges from its factory. - **`PlanChanges.cs`:** the reading says whether it failed, couldn't read something, or looked for files. Its other callers get the same answers as before. - **`ReadingRepository.cs`:** a reader answers `BranchTips` from the list it already holds, so the moved-branch check can't see newer tips than the reading. - **`Catalogue.cs` and `DraftedPlans.cs`:** they report a catalogue or mark that couldn't be opened, and the mark's file name is visible to the new check. - **`RunningChecks.cs`:** the killed-run fix above.  **Not verified** - **Git history:** no tool here reads it, so I couldn't look for merged work of SAL-PR-79, 90 and 93. To check, run `git log --oneline -- src/Salon.Engine/PlanChanges.cs tests/Salon.Engine.Tests/PlanActivityReadingTests.cs` on the plan's branch and on main. Expect no commit from those three proposals. - **Wider runs:** I didn't run the full test suite (the check step runs the first tier) or a server against a real git repository.  **Limits** - **Changes it can't see:** editing the target of a symbolic link that a `Does:` line names isn't noticed. Neither is a change to git's merge settings while both commits stand. A restart clears both. - **An unreadable plan:** while an approved, unfinished plan stays unreadable, waiting changes in that repository are read every time, as before. The same holds while the catalogue or mark can't be opened. | 126662 | ee99c6ea |
| check | 2 | driver | passed: checks passed | 0 |  |
| review | 2 | claude-opus-5-6 (high) | passed: - unverified: History of SAL-PR-79, 90 and 93 still not read   The task asks for the git history of `src/Salon.Engine/PlanChanges.cs` and `tests/Salon.Engine.Tests/PlanActivityReadingTests.cs` to be looked at first. No tool of the author or of this review reads history. A search of the files finds only SAL-PR-79, in the plan's document and in the summary of a planning task, where it is a proposal. To settle it, run `git log --oneline -- src/Salon.Engine/PlanChanges.cs tests/Salon.Engine.Tests/PlanActivityReadingTests.cs` on the plan's branch and on main. Expect no commit of a task made from those three proposals. | 199574 |  |

## Texts that judged

- review attempt 2: role `32AC211DC710CBE4`, templates `AF815EFC57074346`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 11,649 tests passed
- check attempt 2: `build` exited 0: passed
- check attempt 2: `test` exited 0: 11,653 tests passed

## Tool calls

- implement attempt 1: `read_file` 36, `search_files` 41, `build` 1, `test` 4, `plan_step` 1, `post` 1
- review attempt 1: `read_file` 8, `search_files` 22, `test` 3
- implement attempt 2: `read_file` 16, `search_files` 19, `test` 1, `build` 1, 1 refused
- review attempt 2: `read_file` 12, `search_files` 8, `test` 2

## Session compressions

- implement attempt 1: 1

## Loops

- review back to implement, iteration 1

## Budget

- stopped at the budget of plan SAL-PL-89: 12608592 of 12000000 weighted tokens

## What the human did

- had the task go on after it stopped at the repository's limit, a Specialist's cap or its plan's budget

## Friction

- waited: 22 min in all to start or for the machine's resources
- stopped: stopped at the budget of plan SAL-PL-89
- waited: the budget stop stood 4 min until it was acted on
- refused: implement attempt 2: `edit_file` refused once: "Give text that occurs exactly once in this file."
- review finding: review attempt 2: passed with findings: "- unverified: History of SAL-PR-79, 90 and 93 still not read   The task asks for the git history of `src/Salon.Engine/PlanChanges.cs` and `tests/Salon.Engine.Tests/PlanActivityReadingTests.cs` to be looked at first. No tool of the author or of this review reads history. A search of the files finds only SAL-PR-79, in the plan's document and in the summary of a planning task, where it is a proposal. To settle it, run `git log --oneline -- src/Salon.Engine/PlanChanges.cs tests/Salon.Engine.Tests/PlanActivityReadingTests.cs` on the plan's branch and on main. Expect no commit of a task made from those three proposals."

## Files reported changed

- `docs/salon/manual/server.md`
- `src/Salon.Engine/Catalogue.cs`
- `src/Salon.Engine/DraftedPlans.cs`
- `src/Salon.Engine/Factories.cs`
- `src/Salon.Engine/PlanActivityReading.cs`
- `src/Salon.Engine/PlanBranches.cs`
- `src/Salon.Engine/PlanChanges.cs`
- `src/Salon.Engine/PlanHolds.cs`
- `src/Salon.Engine/ReadingRepository.cs`
- `src/Salon.Engine/RunningChecks.cs`
- `tests/Salon.Engine.Tests/HeldAnswerTests.cs`
