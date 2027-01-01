---
task: 20270101-0044-reviewed
address: SAL-TK-1250
workflow: reviewed
steps: SAL-PL-101r
stopped: reviewed
started: 2026-12-31T13:44:24Z
ended: 2026-12-31T14:37:13Z
branch: sal/tk-1250
base: 6d878943b09b9209fd127924553818c7af987882
tokens: 1171944
by-model: claude-opus-5-6=338595, claude-sonnet-5-6=494754
budget: 0
---

# Task 20270101-0044-reviewed

## Task

> What follows comes from reading the plan's branch. Nothing was run. Where it proposes a shape, a better one that meets the step's line is fine.
>
> ## Where the fault is
>
> - `src/Salon.Engine/LibrarySourceControl.cs`, `Given`: answers null for `SharedSubmodules.Unresolved` and for any exception, so the reason is lost and git merges as if no library were shared. Its comment says that a merge asks after the branch has moved; `GitRepository.Merge` now asks before the move too.
> - `src/Salon.Engine/SharedSubmodules.cs`, `Resolve`: null (no setting), `Resolved`, or `Unresolved(Reason)`. The reason already names the setting and `docs/salon/salon.json`.
> - `src/Salon.Engine/Setup.cs`, `ConfigLoader.Load`: throws `SalonSetupException` for a missing or unparseable `salon.json`. The paths the setting names are then unknown.
> - `src/Salon.SourceControl.Git/GitSourceControl.cs`, `MovedBothWays`: the one check that `Conflicts`, `Merge`, `MergeCommits` and `MergeMarked` share. It answers `[]` where no library is given. It already works out which pointers both sides moved from the merge base, so it is the place to extend.
>
> ## A shape that fits
>
> - Let `SubmoduleLibraries` (`src/Salon.SourceControl.Abstractions/Types.cs`) also carry "set but unresolved": the reason, and the submodule paths the setting names, or that they are unknown. Keep `Libraries` empty then, so that readers of `.Libraries` behave as they do with none. The function given to `WithLibraries` still never throws.
> - Where the setting is unresolved, look at the named paths, or at every submodule where they are unknown. Refuse only where both sides moved a pointer to different commits. `Conflicts`, `MergeCommits` and `MergeMarked` then throw `SourceControlException` with the reason, which most callers already catch and show; `Merge` returns it as its reason. Do not report the path as a conflict: that tells the person to merge in the library by hand and hides the setting.
> - `salon.json` missing, unreadable or unparseable: the engine has to tell a repository that opted in from one that did not. Suggested: opted in where the file's text, or the copy committed at HEAD, names `sharedSubmodules`. A valid file without the setting is not opted in.
> - `FastForward`, `MoveTo`, `FollowPointers`, `LibraryFolders` and `SetLibraryBranches` run during or after a move that is made. They must not fail for a broken setting.
> - State the new behaviour in the contract comments of `ISourceControl.cs` for the members it changes. `SimulatedRepository` holds no submodules and should need little or nothing.
>
> ## Callers to check
>
> - `Driver.cs`: `MergeBack`, `MergeIntoPlan`, `TakeInConflict` and the bring-up-to-date path catch `SourceControlException` and show its message. Check that the setting's name survives the cut at 400 characters in `HoldNotMerged`. `RecordMerge` asks `Conflicts` about a merge already made by hand: it must not say that merge failed.
> - `Driver.OtherLibraries` already stops a task that recorded libraries and is now given others. That is approved behaviour and stays. It acts before the merge, so a test of the merge itself needs the repository called directly, a plan's `TakeIn`, or a task with no recorded libraries.
> - `PlanBranches.TakeIn` calls `Conflicts` and `MergeCommits` inside the log's append with no catch. A throw reaches the `catch` at the end of the plan's look in `PlanScheduler`, which is empty, so the plan would stand still with no reason shown. Have `TakeIn` answer the reason as `Held`, and record no `BranchConflicted`.
> - `PlanScheduler`, the local `TakeIn`: a `Held` answer is treated as settled and kept until a branch or log moves. Mending `salon.json` in the working folder moves neither, so a hold for the setting must not be kept as settled. Check too that the person can see why the plan waits.
> - `PlanSquashes.Finish` calls `MergeCommits` after the landing's commit is on the repository's branch, with no catch. A broken setting there must read as something still to finish, with its reason, never as a failed landing.
> - `PlanLandings`, `PlanHolds.Incoming`, `CheckReruns.Changed`, `PlanTasks.ForMend` and `PlanChanges.Finished` also reach these members. Check that none turns the refusal into a wrong statement.
>
> ## Tests
>
> - `tests/Salon.Core.Tests/SourceControl/GitSourceControlTests.cs`: copy `A_library_change_the_consumer_reverted_is_not_brought_back_by_work_begun_before_the_revert`, with its helpers `WithSubmodules`, `Pointing` and `PointerOf`, for two moved pointers with the setting unresolved. Cover each of the four members, and beside them one moved pointer, which merges.
> - The two `With_no_library_given_…_start_the_git_calls_they_did` tests there guard that a repository not opted in runs the same git calls. They stay green unchanged.
> - `tests/Salon.Engine.Tests/SubmoduleTests.cs`: `A_setting_changed_or_broken_after_opening_is_seen_and_fails_no_merge` breaks `salon.json` and merges one moved pointer. It stays green. Use its way of breaking the file, with `Diverged`, `Share` and `OptIn`, for the engine's tests of both broken forms: unparseable, and parseable but unresolvable.
> - `A_plans_pointer_conflict_is_recorded_with_its_commits_and_is_not_mended_by_hand` there shows how to drive a plan's `TakeIn`. Use it to show the reason is answered, no conflict is recorded, and the taking in goes through once the setting is mended.
> - Cover a setting that breaks after the merge is made: the merge is still reported as made.
>
> ## Manual
>
> `docs/salon/manual/workflows.md`, under "Git submodules": say when a merge is refused for the setting, what the person sees, and that mending the setting is what lets it go on.
>
> ## Report
>
> Say which tests you ran and which you did not, and name any caller above that you left as it is, with the reason.
>
> The step's line, as the user approved it: **Unresolved library setting stops a merge.** Where `sharedSubmodules` is set and cannot be read or resolved as a merge is made, and both sides of the merge moved a submodule's pointer to different commits, salon does not make the merge and says why, naming the setting. Today it is then given no library, and git may take the later pointer, which can bring back what was reverted between the two. A merge in which at most one side moved the pointer is made as today, and so is every merge of a repository that has not opted in. A merge that was made is never reported as failed because the setting broke after it. Tests on real git catch: two moved pointers merged while the setting is broken; a merge with one moved pointer refused for a broken setting.
>
> This is step SAL-PL-101r of the plan in docs/salon/plans/SAL-PL-101-submodule-consumer-branches.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-6 (high) | passed: A merge is now refused, with a reason naming `sharedSubmodules`, when the setting is broken and both sides moved a submodule's pointer to different commits. The build passes and I ticked step `SAL-PL-101r`.  **What changed** - **The refusal:** `Conflicts`, `MergeCommits` and `MergeMarked` throw a new `UnresolvedLibrariesException`, and `Merge` returns the reason. A merge where at most one side moved the pointer goes through, as does any merge in a repository that hasn't opted in. - **Unreadable `salon.json`:** the repository counts as opted in if the file's text, or the copy committed at HEAD, names the setting. - **Plans:** taking a branch in holds with the reason and records no conflict. The plan is looked at again until the setting is mended, and its page shows why it waits. - **Merges already made:** a setting that breaks afterwards doesn't make them read as failed. - **Manual:** `workflows.md` describes the refusal under "Git submodules".  **Files changed that the plan doesn't list** - `PlanHolds.cs`: a refusal now reads as "not yet held", and the answer isn't cached. - `PlanScheduler.cs`: a wait caused by the setting is no longer treated as settled. Mending `salon.json` moves no branch, so the plan would otherwise never retry. - `PlanSquashes.cs`: a squashed landing that can't be finished says why instead of throwing. - `PlanActivityReading.cs` and `PlanDoing.cs`: these show the reason on the plan's page.  **Tests** - **Passed:** 8 adapter tests, including the two existing `With_no_library_given` ones, and 4 engine tests on real git. - **Not finished:** the whole `SubmoduleTests` class ran past the 10-minute limit for a test call and gave no result. I didn't run the other existing suites. - **Untested:** the plan page's reason, the scheduler's retry, squash landing and the task driver's new handling.  **Callers left as they were** - `CheckReruns.Changed`, `PlanTasks.ForMend` and `PlanChanges.Finished` already handle the error without saying anything untrue. - `PlanLandings.Land` could, in a rare case, throw if a merge answer was cached before the setting broke. The plan would then wait without that message. I didn't reproduce it. | 306503 | 56c364bb |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-6 (high) | failed: - to fix: Plan's page is silent where salon.json cannot be read   src/Salon.Engine/PlanActivityReading.cs, Held: `ConfigLoader.Load(root)` (line 164) runs before `Refusal(repository, tip, from)` (line 185) in the same try. For a salon.json that is missing or does not parse, Load throws SalonSetupException, which the empty catch at line 192 drops, so `Unshared` is never set. The plan's page and `salon plan show` then say nothing of the setting: a reached gate falls through to another line, such as that its checks are due or its landing is approved and not merged. This is one of the two broken forms the task names. TakeIn does hold the plan for it, so the plan waits and the person cannot see why. It also contradicts the new manual paragraph, which says the waiting plan's page says why and names the setting where it cannot be read or resolved. Found by reading, not by running. Mend: work out the refusal so that it does not depend on the configuration having loaded (here the configuration is needed only for the running limit and TakeInInterval), and prove it with a test of the reading for both forms, unparseable and unresolved. - to fix: No test holds the page's reason or the retry   The parts that show the reason and try again have no test, though first-tier tests could give most of it; a test of the page's reading would have shown the fault above. Add: (1) `Unshared` rows beside the `CheckedOut` rows in tests/Salon.Core.Tests/PlanActivityTests.cs, in A_ready_step_says_what_holds_it and A_reached_gate_says_what_its_landing_waits_on; (2) a PlanScheduler test that a plan held by the broken setting takes the branch in at a later look once the setting is mended, with no branch or log moved, which is what `SettingUnresolved()` is for (the present test calls TakeIn directly and never goes through the scheduler); (3) a test that a merge already made is not recorded as failed or conflicted when the setting broke after it, through `ConflictsOfMade` in Driver.cs; (4) a test that PlanSquashes.Finish reads as something still to finish while the setting is broken. The code for 2, 3 and 4 reads right. - unverified: Whole real-git test classes not seen to finish   I ran only selected real-git tests: 8 in Salon.Core.Tests and 6 in Salon.Engine.Tests, all passed, among them the new adapter and engine tests. The whole of SubmoduleTests, GitSourceControlTests and MergeBackTests with every tier was not run here, and the author's run of SubmoduleTests passed the 10-minute limit with no result. To settle it, run `dotnet test -m:1 --filter "Tier=process"` and expect every test to pass. - follow-up: Setting mended during a look can leave the plan held   PlanScheduler asks `SettingUnresolved()` after `TakeIn` has answered. If the setting is mended between the two, the hold is kept as settled and is not tried again until a branch or the log moves. Rare. A flag on `TakenIn` saying that the setting was the reason would close it. | 381174 |  |
| implement | 2 | claude-sonnet-5-6 (high) | passed: I've fixed the review's two findings and the follow-up, sent the report, and I'm done. This account covers the whole step, including the first attempt.  **What the step does now** - **The refusal:** when `sharedSubmodules` is set but can't be read or resolved, and both sides moved a submodule's pointer to different commits, the merge isn't made and the reason names the setting. `Conflicts`, `MergeCommits` and `MergeMarked` throw `UnresolvedLibrariesException`, and `Merge` returns the reason. - **Merges still made:** a merge where at most one side moved the pointer goes through, as does any merge in a repository that hasn't opted in. - **Unreadable `salon.json`:** the repository counts as opted in if the file's text, or the copy committed at HEAD, names the setting. - **Plans:** taking a branch in holds with the reason, records no conflict, and is tried again once the setting is mended. A step that may start on the plan's branch as it stands still starts. - **Merges already made:** a setting that breaks afterwards doesn't make them read as failed. A squashed landing that can't be finished says why. - **Manual:** `docs/salon/manual/workflows.md` describes the refusal under "Git submodules".  **Fixed in this attempt** - **Silent plan page:** where `salon.json` was missing or unparseable, the page didn't say why the plan waited. It now does. - **Mended during a look:** `TakenIn` now says when the setting caused the hold, so the plan isn't left held. The squashed-landing path cut off before recording has the same very narrow timing window, which I left. - **Missing tests:** added tests for the page's reason, the scheduler's retry, a merge made by hand, and an unfinished squashed landing.  `SAL-PL-101r` is ticked.  **Files changed that the plan doesn't list** - `PlanHolds.cs`: a refusal reads as "not yet held", and the answer isn't cached. - `PlanScheduler.cs`: a wait caused by the setting isn't treated as settled, because mending it moves no branch. - `PlanSquashes.cs`: a landing that can't be finished says why instead of throwing. - `PlanActivityReading.cs` and `PlanDoing.cs`: show the reason on the plan's page. - `tests/Salon.Core.Tests/PlanActivityTests.cs`: rows for that reason.  **Tests** - **This attempt, passed:** the build; 205 first-tier tests in the plan, activity and architecture classes; and the new and nearby real-git tests in `SubmoduleTests`. - **First attempt, passed:** 8 adapter tests on real git, including the two existing `With_no_library_given` ones. I didn't rerun them. - **Not verified:** `GitSourceControlTests` run whole was stopped at the 10-minute limit with no result. I didn't run `SubmoduleTests` or `MergeBackTests` whole. Please run `dotnet test -m:1 --filter "Tier=process"` and expect every test to pass.  **Callers left as they were** - `CheckReruns.Changed`, `PlanTasks.ForMend` and `PlanChanges.Finished` already handle the error without saying anything untrue. - `PlanLandings.Land` could, in a rare case, throw if a merge answer was cached before the setting broke. The plan would then wait without that attempt recording why. I didn't reproduce it. | 188251 | d27cdbb3 |
| check | 2 | driver | passed: checks passed | 0 |  |
| review | 2 | claude-opus-5-6 (high) | passed: - unverified: SubmoduleTests and GitSourceControlTests not run whole   I ran by name, with every tier: the three new engine tests and the not-opted-in one in SubmoduleTests, two older ones there (A_setting_changed_or_broken_after_opening_is_seen_and_fails_no_merge, A_plans_pointer_conflict_is_recorded_with_its_commits_and_is_not_mended_by_hand), the new adapter tests, the revert test they copy, the two With_no_library_given tests, and all of MergeBackTests. All passed. The rest of SubmoduleTests and GitSourceControlTests was not run on this change by me, and the author's whole run of GitSourceControlTests was stopped at 10 minutes. To settle it, run `dotnet test -m:1 --filter "Tier=process"` and expect every test to pass. - follow-up: A landing refused for the setting may give no reason   PlanLandings.Land calls MergeCommits(tick, from) at line 606 and in Squashed at line 706 with no catch for UnresolvedLibrariesException. HoldsAllOf before them normally answers false while the setting is broken, so the landing waits and is not reached. It is reached only where KeptMerges holds an answer from before the setting broke and the merge changed nothing but the catalogue although both sides moved the pointer. PlanScheduler.TryLand then swallows the exception, so nothing is recorded, nothing is merged and nothing untrue is said. In that case the look is kept as settled, so mending the setting alone may not start it again until a branch or the log moves. Found by reading, and very rare. Answering the reason as Held, with the look not kept as settled, would close it. | 296016 |  |

## Texts that judged

- review attempt 2: role `32AC211DC710CBE4`, templates `2335C7A7A982841B`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 13,539 tests passed
- check attempt 2: `build` exited 0: passed
- check attempt 2: `test` exited 0: 13,539 tests passed

## Tool calls

- implement attempt 1: `read_file` 48, `search_files` 31, `build` 3, `test` 2, `plan_step` 1, 3 refused
- review attempt 1: `read_file` 28, `search_files` 20, `test` 1, 2 refused
- implement attempt 2: `search_files` 17, `read_file` 13, `build` 1, `test` 5
- review attempt 2: `read_file` 24, `build` 1, `test` 3, `search_files` 10, 1 refused

## Session compressions

- implement attempt 1: 1
- review attempt 1: 1

## Loops

- review back to implement, iteration 1

## Friction

- refused: implement attempt 1: `read_file` refused 2 times: "whole does not go with line and lines. Choose part (optionally whole), line with lines, or after or offset with count."
- refused: implement attempt 1: `search_files` refused once: "Give limit as a whole number of 1 or more."
- broke off: implement attempt 1: `test` was stopped at a call's time
- refused: review attempt 1: `read_file` refused 2 times: "whole does not go with line and lines. Choose part (optionally whole), line with lines, or after or offset with count."
- broke off: implement attempt 2: `test` was stopped at a call's time
- refused: review attempt 2: `read_file` refused once: "Give a path listed by list_files."
- review finding: review attempt 2: passed with findings: "- unverified: SubmoduleTests and GitSourceControlTests not run whole   I ran by name, with every tier: the three new engine tests and the not-opted-in one in SubmoduleTests, two older ones there (A_setting_changed_or_broken_after_opening_is_seen_and_fails_no_merge, A_plans_pointer_conflict_is_recorded_with_its_commits_and_is_not_mended_by_hand), the new adapter tests, the revert test they copy, the two With_no_library_given tests, and all of MergeBackTests. All passed. The rest of SubmoduleTests and GitSourceControlTests was not run on this change by me, and the author's whole run of GitSourceControlTests was stopped at 10 minutes. To settle it, run `dotnet test -m:1 --filter "Tier=process"` and expect every test to pass. - follow-up: A landing refused for the setting may give no reason   PlanLandings.Land calls MergeCommits(tick, from) at line 606 and in Squashed at line 706 with no catch for UnresolvedLibrariesException. HoldsAllOf before them normally answers false while the setting is broken, so the landing waits and is not reached. It is reached only where KeptMerges holds an answer from before the setting broke and the merge changed nothing but the catalogue although both sides moved the pointer. PlanScheduler.TryLand then swallows the exception, so nothing is recorded, nothing is merged and nothing untrue is said. In that case the look is kept as settled, so mending the setting alone may not start it again until a branch or the log moves. Found by reading, and very rare. Answering the reason as Held, with the look not kept as settled, would close it."

Said by agents, in their own words:

- implement attempt 2:
  > `test` with everyTier on one real-git class (GitSourceControlTests) was stopped at 10 minutes with no result, not even the tests that had finished. It cost 10 of the step's 30 minutes and proved nothing. Partial results on a stopped run, or a note of roughly how long a real-git class takes, would have spared it.

## Files reported changed

- `docs/salon/manual/workflows.md`
- `src/Salon.Core/PlanDoing.cs`
- `src/Salon.Engine/Driver.cs`
- `src/Salon.Engine/LibrarySourceControl.cs`
- `src/Salon.Engine/PlanActivityReading.cs`
- `src/Salon.Engine/PlanBranches.cs`
- `src/Salon.Engine/PlanHolds.cs`
- `src/Salon.Engine/PlanScheduler.cs`
- `src/Salon.Engine/PlanSquashes.cs`
- `src/Salon.SourceControl.Abstractions/ISourceControl.cs`
- `src/Salon.SourceControl.Abstractions/Types.cs`
- `src/Salon.SourceControl.Git/GitSourceControl.cs`
- `tests/Salon.Core.Tests/PlanActivityTests.cs`
- `tests/Salon.Core.Tests/SourceControl/GitSourceControlTests.cs`
- `tests/Salon.Engine.Tests/SubmoduleTests.cs`
