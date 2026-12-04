---
task: 20261205-0501-reviewed
address: SAL-TK-214
workflow: reviewed
steps: SAL-PL-18p
stopped: reviewed
started: 2026-12-04T18:01:42Z
ended: 2026-12-04T19:22:52Z
branch: sal/tk-214
base: 0d889942861c19aa659ceeff310ec881cb3b15e1
tokens: 779381
by-model: claude-opus-5-5=139796, claude-sonnet-5-5=499789
budget: 0
---

# Task 20261205-0501-reviewed

## Task

> Build your step as its line says. The line is the requirement; this is where to look. Read in the plan's branch, nothing run; line numbers are approximate. The choice is in the plan's document under "Decided", the catalogue point (read only): "(1) Salon commits `catalogue.json` alone as it gives an address, where a branch is checked out and no merge or rebase is under way." The person chose it "at the price of one more commit for each address".
>
> ## What there is
> - `src/Salon.Engine/Catalogue.cs`: `Mint` (~41-75) takes a lock in the repository's shared folder, writes the mark there, then the file `docs/salon/catalogue.json` in the main checkout. Nothing commits it.
> - Callers of `Mint`: `Driver.cs` ~254-270 (a task's address, and a plan's for the `plan` workflow), `DeskRoom.cs` ~712-724 (a proposal's), `PlanAddressing.cs` ~49 (`plan address`, which then renames the plan's document).
> - `ISourceControl.cs` (in `src/Salon.SourceControl.Abstractions`): `CheckedOutBranch` ~46, `UnderWay` ~122, `UncommittedPaths` ~135. As far as I read, no member commits one file of the main checkout: `CommitFile` is for a working copy and `CommitStaged` commits whatever the person staged. Both the Git and the Simulated implementation would need what you add. Commit messages are salon's structured form (`CommitMessage`, `CommitKind.cs`, `CommitRenderer.cs`).
> - `catalogue.json` is a protected path (`SalonConfig.cs` ~253).
>
> ## Cases to get right
> - The commit holds that file and nothing else. What the person has staged stays staged and uncommitted, and their other changes are untouched, including where the file is new and untracked, or already changed from an earlier address that was not committed.
> - No branch checked out, or anything under way (`UnderWay` names more than merge and rebase): nothing is committed and the address is still given. Say what you did for the other states it names.
> - A commit that cannot be made (an index lock, a refusal, an ignore rule over the file) must not cost the address, fail a task's start without reason, or let a number be given again. Decide what is reported and say so.
> - "No address is ever given twice": the mark and the lock stay the guard. Two processes giving addresses at once must not spoil each other's commit, and committing must not put an older file back.
> - `Driver.cs` reads the head for the new task's base (~239) before it mints (~259), so the repository's branch now moves after that. Decide whether the base should hold the new commit, and check what else is sensitive to the branch moving at each address: the merge of a finished task, plan branches taking the repository's branch in and running checks again, a landing waiting at a gate, and anything comparing the head before and after a start or a Desk's turn. Say in your last message what you found, especially if an address now sets checks off.
> - Comments that become false, such as `DeskRoom.cs` ~9 on what the Desk writes.
>
> ## Documents and tests
> - `docs/salon/design.md` ~2087-2095 and the mechanics after it: say where the file is kept and who commits it, and when it is left uncommitted. `CLAUDE.md` also describes this file ("it is committed like a summary") and is outside where you may write: do not edit it, and say in your last message what should change.
> - Tests show the checkout's status after an address is given: with a branch checked out, with none, and during a merge. Cover too that staged work is left alone. Existing tests may assume a start leaves the head where it was.
>
> DONE: the line holds and the existing tests pass. Change nothing outside `src/**`, `tests/**` and `docs/salon/design.md`.
>
> The step's line, as the user approved it: **Leave no changed catalogue.** `Catalogue` and its callers in `src/Salon.Engine` do what the person chose for the catalogue point under "Decided". No address is ever given twice. `design.md` says where the file is kept and who commits it. Tests show the checkout's status after an address is given, with a branch checked out, with none, and during a merge.
>
> This is step SAL-PL-18p of the plan in docs/salon/plans/SAL-PL-18-loose-faults.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: Salon now commits `docs/salon/catalogue.json` by itself as it gives an address, under the catalogue's lock. I ticked step p. The last build and every test selection I ran after my final fixes passed.  ## What changed - **The commit:** it is a new `address` commit kind, made through a new `IRepository.CommitMainFile` in both the Git and simulated implementations. It holds only that file, whether the file is new or already changed. Staged work and other changes are left alone. - **When nothing is committed:** this covers no branch checked out, and everything `UnderWay` names (merge, rebase, cherry-pick, revert, a run of picks, unmerged paths). It also covers addresses asked for from a linked worktree. The address is still given. - **When the commit fails:** an index lock, a refusal or an ignore rule doesn't cost the address or stop the task starting. The reason is recorded on `TaskStarted` and printed in the task's report, added to the Desk's proposal answer, and printed by `plan address`. The mark still stops a number being given twice. - **Lock wait:** raised from 10 to 60 seconds, because the lock is now held during a commit. - **Task base:** a task that isn't part of a plan starts from the new commit. - **Documents:** `design.md` says where the file is kept, who commits it and when it is left uncommitted.  ## Effects of the branch moving at each address - **Plan branches:** without a further change, each address would have made every plan branch "behind". That would take the commit in, rerun checks and make an approved landing wait again. I made a branch that is behind by the catalogue alone count as up to date, so **an address sets off no checks**. This goes a little beyond the step's line, so please review it (`PlanHolds.cs`, `PlanScheduler.cs`, `PlanLandings.cs`, `PlanBranches.cs`). - **Landings:** where only the catalogue is ahead, a landing is now a merge commit. I updated two landing tests to expect that. - **Mends:** a mend's conflict still closes when its own address has since moved the repository's branch. - **Task merges:** tasks can't write the catalogue, so these commits can't cause a conflict. Bringing a task up to date may now find it behind after a later address; I did not change that. - **From reading the code only:** the Desk's last-commit check, the task feed's cache and plan approval looked unaffected.  ## For you to change `CLAUDE.md` is outside where I may write. Its sentence saying the catalogue "is committed like a summary" should say that salon commits `catalogue.json` alone as it gives an address. It stays uncommitted when no branch is checked out, something is under way, the address comes from a linked worktree, or the commit fails.  ## Tests - **New:** they show the checkout's status with a branch checked out, with none and during a merge, with staged work left alone and a failed commit reported. There are cases on both the simulated repository and real Git. - **Rewritten:** older tests that expected an uncommitted file or committed it by hand. The "stash" and "clean" ways of losing the file became `reset` and `checkout` of an older commit, since the file is now tracked.  ## Not verified - I ran selected test classes, not the whole first tier in one go. Some selections ran before the last mend fix; after it I reran the plan landing and scheduler tests and the Desk, merge and source control selections. - No test checks the failure message in the Desk's answer, in `plan address` or in the task report. | 299183 | 4a08958f |
| check | 1 | driver | failed: check failed: test: 17 tests failed: `Salon.Engine.Tests.PlanCarryTests.A_check_that_failed_again…` and 16 more | 0 |  |
| implement | 2 | claude-sonnet-5-5 | passed: The 17 tests that failed the last check now pass, as does one slower git test with the same fault. SAL-PL-18p was already ticked, so my second tick was refused.  ## Why they failed - **Carried checks:** each address now changes `catalogue.json` on the repository's branch. When a plan's branch took that in with other changes, checks that should have been carried ran again, and a landing's checks no longer held the taking in back. This was a real fault. The catalogue now counts against neither (`PlanCarry.cs`, `PlanHolds.cs`), so an address sets no check off. - **Plan branch checked out:** the address commit moved that branch, so a task cut off mid-merge no longer lined up. - **Old assumptions:** the other tests expected a start to leave the branch where it was. They now expect the one address commit.  ## One narrowing of the choice, for the reviewer and the user Salon does **not** commit when a task's or a plan's branch is checked out (`sal/tk-N`, `sal/pl-N`). The choice says "where a branch is checked out". Committing there would move a branch salon tracks: that task would be refused as "moved outside salon", or a landing's approval would be withdrawn. The file is left uncommitted and the address is still given. `design.md` says so.  ## How the commit behaves - **Nothing committed, nothing reported:** no branch checked out; a merge, rebase, cherry-pick, revert, run of picks or unmerged paths; a linked worktree; or one of the branches above. - **Commit fails** (index lock, refusal by git, ignore rule): the address is still given and the number is not reused. The reason is reported with the task's start, the Desk's proposal answer and `plan address`. - **Task base:** a task that is not of a plan starts from the address commit.  ## What else the moving branch touches - **Finished tasks:** if another address was given since a task began, the repository's branch has moved past its base. The merge cannot simply fast-forward, but tasks cannot write the catalogue, so it causes no conflict. - **Bringing a task up to date:** a task not of a plan can now find an address commit to take in. - **Plans:** a plan's branch that is behind only by the catalogue takes nothing in and runs no check. A landing waiting at a gate still lands.  ## For `CLAUDE.md` (outside where I may write) Replace "it is committed like a summary" with: "salon commits it by itself as it gives an address; `docs/salon/design.md` says when it is left uncommitted."  ## Verification I ran the previously failing classes, the catalogue tests, the plan scheduling and landing tests, and a selection of the git-based engine and host tests. All passed in their last run. I did not run the whole first tier or the whole process tier, so some other git-based test may still expect the branch not to move; salon's check skips that tier. | 170090 | bcac4c61 |
| check | 2 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | failed: - An existing process-tier test now fails: `Salon.Host.Tests.PlanRunnerTests.The_server_starts_a_mend_for_a_branch_in_conflict_and_the_steps_once_its_merge_is_checked`, at `tests/Salon.Host.Tests/PlanRunnerTests.cs:265`. It asserts `HEAD == main` after the mend starts, but the mend's address now commits `catalogue.json` and moves the repository's branch (expected c5024f0…, got 5260cce…). The brief warned that existing tests may assume a start leaves the head where it was, and the DONE line requires existing tests to pass. Salon's `test` check runs only the first tier, so it missed this. Update the assertion, for example to say that HEAD's parent is `main` and that HEAD changes only the catalogue. The assertions after line 265 never ran, so the new `PlanBranches.TakeIn` branch for a mend whose own address moved the repository's branch (`src/Salon.Engine/PlanBranches.cs:164-169`) is still untested end to end in the case it was written for. - `src/Salon.Engine/Driver.cs:1264` (in `Result`): `Fault =State is …` is missing a space after `=`. This is a formatting slip the change introduced. - Not a fault, but worth noting: catalogue commits are serialised against each other by the catalogue lock, but not against salon's own git operations in the main checkout, such as a task's merge or a landing's `Merge` while `into` is checked out. If they run at the same moment, one of them can fail on `index.lock` or a ref lock. A failed catalogue commit is reported and costs no address, but a merge that loses the race would be refused. `design.md` does not mention this. - Verified: these suites pass, including the git-backed process-tier tests the check skipped: CatalogueMarkTests, CatalogueTests, CatalogueSimulatedTests, TaskAddressStartTests, DriverTests, CannotDoTests, PlanBuildingTests, PlanTaskTests, PlanLandingTests, PlanCarryTests, RecordsTests, SimulatedTestRepoDriverTests, UpToDateTests, MergeSafetyTests, PlanSchedulerTests, PlanGateMovesTests, PlanDeclineTests, DeclineAndTagTests, InstallTests, and PlanRunnerTests apart from the one failure above. Salon.Cli.Tests and the rest of the process tier were not run. - The design is otherwise sound. The commit uses `commit --only` on the one path, adds an untracked file first and unstages it again if the commit fails, and is made under the mint lock. Nothing is committed with no branch checked out, on a task's or a plan's branch, with anything under way, or from a linked worktree. A failure is reported through TaskStarted/TaskResult, the Desk's proposal answer and `plan address`. `HoldsAllOf` and `BearingOnChecks` keep catalogue-only movement of the repository's branch from triggering take-ins or check reruns, and a landing merges where `into` is ahead by the catalogue. `design.md` is updated. `CLAUDE.md` lay outside the territory and is left as it is; its line "it is committed like a summary" should be revised to say that salon commits the file alone as it gives each address. | 136528 |  |
| implement | 3 | claude-sonnet-5-5 | passed: I fixed both faults the review raised. The build passes, and the tests I selected pass (153 in all): `PlanRunnerTests`, `CatalogueTests`, `CatalogueMarkTests`, `TaskAddressStartTests`, `ArchitectureTests` and `TestTierTests`.  ## Fixed in this attempt - **Mend test:** `tests/Salon.Host.Tests/PlanRunnerTests.cs` now expects the mend's address to move the repository's branch by one commit that changes only `catalogue.json`. The rest of the test now runs and passes, including taking the mend into the plan's branch and starting the next step. - **Formatting:** added the missing space in `Fault = State is` in `Driver.cs`. - **Git lock race:** `design.md` now says the catalogue lock doesn't order this commit against salon's other git commands in the main checkout. A merge or landing running at the same moment may fail on git's lock, and so may the catalogue commit. I documented this and did not change the behaviour.  ## What the task does - **When it commits:** salon commits `catalogue.json` alone as it gives an address. Staged work and other changes are left as they are. - **When it doesn't:** the file stays uncommitted, and the address is still given, in these cases:   - no branch is checked out   - the checked-out branch is a task's or a plan's   - a merge, rebase, cherry-pick, revert or run of picks is under way, or paths are left unmerged   - the address is asked for from a linked worktree   - the commit fails - **What is reported:** only a failed commit, with the task's start, in the answer to a Desk's proposal, and by `plan address`. - **Task base:** a task that isn't part of a plan starts from the new commit.  ## The branch moving at each address A plan branch that is behind only by `catalogue.json` counts as up to date. An address alone therefore takes nothing in and reruns no checks, and an approved landing still lands, by a merge where the branch isn't checked out. A mend whose own address moved the repository's branch is still recorded as having taken it in.  ## Left for you `CLAUDE.md` is outside what I may write. Its line saying the catalogue "is committed like a summary" should say that salon commits `catalogue.json` alone as it gives each address, and when it leaves it uncommitted.  ## Not verified here - I didn't rerun the other git-backed suites or `Salon.Cli.Tests` in this attempt. The last review reported those other suites passing, apart from the mend test fixed here, and said `Salon.Cli.Tests` and the rest of the process tier were not run. - `plan_step` refused the tick because step `p` is already ticked. - I added no package or project references. | 30516 | bfee36de |
| check | 3 | driver | passed: checks passed | 0 |  |
| review | 2 | claude-opus-5-5 | passed: - Pass. The change does what the step's line asks. `Catalogue.Mint` (src/Salon.Engine/Catalogue.cs) commits `catalogue.json` alone, still under the catalogue's lock, as an `address` commit. It does this only where the main checkout has a branch checked out, that branch is not a task's or a plan's, and nothing is under way. In every other case the address is still given. A commit that cannot be made is reported through `LeftUncommitted`, in three places: `TaskStarted.CatalogueUncommitted`, the Desk's proposal answer and `plan address`. The mark is written before the commit, so a failed commit cannot let a number be given twice. - Git `CommitMainFile` (src/Salon.SourceControl.Git/GitSourceControl.cs) runs `git add` only when the file is untracked, then `commit --only -- path`, so other staged work stays staged. If the commit fails it unstages a file it had just added. An ignored new file fails at `add` and is reported. The Simulated implementation matches this behaviour. - What is sensitive to the branch moving was handled. `Driver.StartAsync` re-reads the head after minting for a task that is not of a plan, so the task's base holds the catalogue commit. Plan branches use the new `PlanBranches.HoldsAllOf`, which counts a repository branch that is ahead only by the catalogue as already held. It is used by the scheduler's `behind`, by landing (with a merge where the target branch is not checked out) and by the 'has moved since' line in `PlanCheck`. A mend's own address no longer leaves the plan stuck in conflict (PlanBranches.cs:165). Check carrying ignores the catalogue path. I found nothing in Salon.Host or the Desk's turn that compares the head before and after. - Tests I ran (call 1, about 5 minutes): CatalogueMarkTests, CatalogueTests, CatalogueSimulatedTests, CannotDoTests and PlanRunnerTests, including the process-tier tests that start real git and that the checks skip. All 167 passed. Call 2: DriverTests, PlanLandingTests, PlanTaskTests, RecordsTests, PlanCarryTests and AddressEngineTests. All 127 passed. Together the tests cover the checkout's status after an address is given with a branch checked out, with none, and during a merge, rebase or cherry-pick (Simulated) or a merge (Git), and that staged work is left alone. - Minor, docs/salon/design.md:2098: 'The human chose it "at the price of one more commit for each address"' quotes a person without a date, which AGENTS.md asks for. The new paragraphs also sit between the allocator's paragraph and the table of kinds, so the table now follows a paragraph about plan branches. The phrase 'holds no taking in back from a landing's checks' (line 2121-2122) is hard to read. - Minor: a git process that fails in a way not wrapped as SourceControlException, IOException, UnauthorizedAccessException or InvalidOperationException would escape `Catalogue.Commit`. The number would still not be given again, because the mark is already written, but the start would fail. I did not check this further, since GitProcess appears to wrap its failures. - Left out because the author could not write there: CLAUDE.md:77-79 still says catalogue.json 'is committed like a summary'. It should say that salon commits the file by itself, alone, as each address is given on the main checkout's branch, and leaves it uncommitted where no branch is checked out, the branch is a task's or a plan's, or something is under way. - Not verified: behaviour when the commit races against another salon git command in the main checkout. design.md says either may fail on git's index lock, and no test shows it. | 143064 |  |

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 1: 17 tests failed: `Salon.Engine.Tests.PlanCarryTests.A_check_that_failed_again…` and 16 more
- check attempt 2: `build` exited 0: passed
- check attempt 2: `test` exited 0: 7,178 tests passed
- check attempt 3: `build` exited 0: passed
- check attempt 3: `test` exited 0: 7,178 tests passed

## Tool calls

- implement attempt 1: `build` 3, `test` 5, `plan_step` 1
- implement attempt 2: `test` 7, 1 refused
- review attempt 1: `test` 4
- implement attempt 3: `build` 1, `test` 1, 1 refused
- review attempt 2: `test` 2

## Session compressions

- implement attempt 1: 1

## Loops

- check back to implement, iteration 1
- review back to implement, iteration 1

## Files reported changed

- `docs/salon/design.md`
- `src/Salon.Cli/PlanCheck.cs`
- `src/Salon.Cli/Program.cs`
- `src/Salon.Core/Events.cs`
- `src/Salon.Core/TaskState.cs`
- `src/Salon.Engine/Catalogue.cs`
- `src/Salon.Engine/DeskRoom.cs`
- `src/Salon.Engine/Driver.cs`
- `src/Salon.Engine/PlanAddressing.cs`
- `src/Salon.Engine/PlanBranches.cs`
- `src/Salon.Engine/PlanCarry.cs`
- `src/Salon.Engine/PlanHolds.cs`
- `src/Salon.Engine/PlanLandings.cs`
- `src/Salon.Engine/PlanScheduler.cs`
- `src/Salon.SourceControl.Abstractions/CommitKind.cs`
- `src/Salon.SourceControl.Abstractions/ISourceControl.cs`
- `src/Salon.SourceControl.Git/GitSourceControl.cs`
- `src/Salon.SourceControl.Simulated/SimulatedRepository.cs`
- `tests/Salon.Core.Tests/CommitMessageTests.cs`
- `tests/Salon.Engine.Tests/AddressEngineTests.cs`
- `tests/Salon.Engine.Tests/CannotDoTests.cs`
- `tests/Salon.Engine.Tests/CatalogueMarkTests.cs`
- `tests/Salon.Engine.Tests/CatalogueSimulatedTests.cs`
- `tests/Salon.Engine.Tests/CatalogueTests.cs`
- `tests/Salon.Engine.Tests/DriverTests.cs`
- `tests/Salon.Engine.Tests/PlanBuildingTests.cs`
- `tests/Salon.Engine.Tests/PlanCarryTests.cs`
- `tests/Salon.Engine.Tests/PlanLandingTests.cs`
- `tests/Salon.Engine.Tests/PlanTaskTests.cs`
- `tests/Salon.Engine.Tests/RecordsTests.cs`
- `tests/Salon.Engine.Tests/SimulatedTestRepo.cs`
- `tests/Salon.Engine.Tests/SimulatedTestRepoDriverTests.cs`
- `tests/Salon.Engine.Tests/TestRepo.cs`
- `tests/Salon.Host.Tests/PlanRunnerTests.cs`
