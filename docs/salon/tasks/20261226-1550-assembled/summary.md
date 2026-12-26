---
task: 20261226-1550-assembled
address: SAL-TK-931
workflow: assembled
stopped: gate
started: 2026-12-26T04:50:22Z
ended: 2026-12-26T06:37:38Z
branch: sal/tk-931
base: 8c112e8d7ef6ec4332224fbbad8bb5e9df482376
tokens: 578345
by-model: claude-opus-5-6=121615, claude-sonnet-5-6=335115
budget: 0
---

# Task 20261226-1550-assembled

## Task

> Make squash the way work lands where `landAs` is left out of a repository's `docs/salon/salon.json`. Today a missing `landAs` means merge. `"landAs": "merge"` keeps today's merge exactly as it is. The squash itself is built (docs/salon/plans/done/SAL-PL-50-squash-landing.md, "The author's choices"); this changes only which way a repository gets by default, adds one missing test, and turns the documents round.
>
> What follows is from reading the code; nothing was run.
>
> **The setting**
>
> `SalonConfig.LandAs` (`src/Salon.Core/SalonConfig.cs`) is null where not given, and its comment says that is merge. Five places compare it with `SalonConfig.Squash`, so null falls to merge in each:
>
> - `src/Salon.Engine/Driver.cs`, `MergeBack`: a task of no plan
> - `src/Salon.Engine/PlanLandings.cs`, `Land`: a plan's gate
> - `src/Salon.Engine/PlanChanges.cs`, `Bring`: a plan's changed document
> - `src/Salon.Engine/PlanMarksDone.cs`: a person's step marked done
> - `src/Salon.Engine/PlanDocumentMoves.cs`, `Move`: a finished plan's document
>
> All five must agree. Let one member of `SalonConfig` say whether landings are squashed, as `RunningOrDefault` does for `Running`, and have the five ask it. `LandAs` itself stays null where not given, and is still left out when the settings are written. Any value but `merge` and `squash` is still refused (`SalonJson.cs`, `LandAsSettingTests` in `tests/Salon.Core.Tests/AddressTests.cs`).
>
> **A plan that landed an earlier gate by a merge**
>
> Such a plan must land its next gate by a squash, with no merge commit on the repository's branch and no conflict with its own earlier work. Two plans of this repository are in that position now, and no test covers it. From reading, `PlanLandings.Land` and `Squashed` already do this: a merged landing leaves both branches at one commit, and the squash's only parent is the tip of the repository's branch. So expect the test to pass at once. If it fails, mend the landing and say in your account what was wrong.
>
> Write it in `tests/Salon.Engine.Tests/PlanSquashLandingTests.cs`, beside `Each_gate_lands_as_one_commit_of_one_parent_...` and with its helpers `Shown`, `Start`, `Show` and `Approve`:
>
> - The first gate lands with `"landAs": "merge"`. The setting is then changed and committed, and the second gate lands. Cover the change to `squash` and the change to no `landAs`. The commit of the setting moves the repository's branch, so the plan's branch has to take it in before the gate is shown.
> - The second stretch changes a file that the first stretch changed (`src/ok.txt`).
> - Cover the first landing as a fast-forward and as a merge commit (`NeverFastForwardOnMerge`).
> - Also cover a task that began before the merged gate and is merged into the plan's branch after it, as `A_task_begun_before_a_gate_and_merged_after_it_landed_...` does, then carried by the squashed gate.
> - Assert that every commit on the repository's branch after the first landing has one parent, that the files are those of the plan's branch, that the plan's log has no `BranchConflicted`, and that the squash's body names the second stretch's tasks and none of the first's. Begin the walk at the first landing's commit: what is behind it may rightly hold merge commits.
>
> **The tests that rest on the old default**
>
> `SimulatedTestRepo.DefaultConfig` and `TestRepo.DefaultConfig` (both in `tests/Salon.Engine.Tests/`) give no `landAs`, so every test over them now squashes. Leave it out of both, so that the suite tests what a repository gets. Do not set `merge` there to make tests pass. For each test that fails:
>
> - Where the test is about merging, give that test `"landAs": "merge"` and keep its assertions. `Without_landAs_a_branch_that_has_not_moved_is_fast_forwarded_...` in `MergeBackTests.cs` and `With_no_landAs_a_landing_is_merged_...` in `PlanSquashLandingTests.cs` are two. Rename them for the setting they now give, and add for each a test that no `landAs` squashes.
> - Where the test is about something else and only happens to compare the repository's branch with the task's or plan's branch, assert what the test is about in a way that is true of a squash.
> - Where a failure shows a real fault under squash, mend the fault and name it in your account. Do not hide it behind `merge`.
>
> Places likely to fail, found by search and not complete: `MergeBackTests`, `MergeSafetyTests`, `PlanLandingTests`, `PlanCarryTests`, `PlanFinishingTests`, `PlanMarkDoneTests`, `PlanDeclineTests`, `RecordsTests`, `EndToEndOnGitTests`.
>
> The task's check leaves out the tests marked `Tier=process`. Some of them rest on the default, `EndToEndOnGitTests` and a class in `MergeSafetyTests.cs` among them, and nothing after you would find them broken before a plan's landing runs them. Run the process-tier classes that approve a task or land a gate yourself, and say in your account which you ran and what they said.
>
> **The documents**
>
> Each should read with squash as what salon does and merge as what the setting asks for. Turn the passages round; do not only swap the setting's name. No rule that holds for both ways may be lost: when a landing is refused or held, a merge made by hand, and that a task of a plan merges into the plan's branch with either setting.
>
> - `docs/salon/concepts/SAL-CN-2-task.md`, "Rules": the paragraphs that begin "An approved task's branch is merged" and "With `"landAs": "squash"`"
> - `docs/salon/concepts/SAL-CN-9-plan-branch.md`, "Definition": the paragraph that begins "Where landings are squashed"
> - `docs/salon/concepts/SAL-CN-10-gate.md`: the paragraph on `salon plan decide SAL-PL-1 approve`, which says the repository's branch is moved up to the plan's, and the one that begins "With `"landAs": "squash"`"
> - `docs/salon/manual/architecture.md`, "How a task lands". It speaks only of a task of no plan; the setting also decides how a gate lands.
> - `docs/salon/manual/commands.md`: the two paragraphs after the list of commands, on `salon merge` and on `salon plan decide <address> approve`
>
> Say in `architecture.md` that the setting is read when work lands, so a plan under way may land one gate by a merge and the next by a squash.
>
> **Settled**
>
> - No `salon.json` changes: this repository's already says `squash`.
> - The finished plan SAL-PL-50 is a record and stays as it is.
>
> Done when no `landAs` squashes in all five places, `merge` does what it did, the test of the mixed plan passes, the suite passes with `landAs` left out of both shared configurations, and the five documents say so.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-6 (high) | failed: claude was stopped after 30 minutes without finishing. | 230694 | 544a4fb4 |
| implement | 2 | claude-sonnet-5-6 (high) | passed: A repository with no `landAs` in its `salon.json` now lands work as a squash, and `"landAs": "merge"` keeps the merge. The build passes and so does the whole first tier (11,306 tests). Most of this was written by my stopped attempt; this one checked it and fixed one test.  **What changed** - **Setting:** `SalonConfig.SquashesLandings` decides it, and all five landing places ask it. `LandAs` stays null where not given. - **Mixed plan:** the test is in `PlanSquashLandingTests.cs` and passes. It covers a first gate landed by fast-forward or merge commit, then `squash` or no `landAs`, including a task begun before the first gate. - **Tests:** neither shared test configuration sets `landAs`, and the merge tests now ask for `"merge"`. In this attempt I fixed one process-tier test in `PlanRunnerTests.cs`, which expected the plan's branch to stand exactly at the landed commit. It now checks that the branch contains it. - **Documents:** the passages you listed in the three concepts and two manual pages now describe squash first and merge as the option.  **Process-tier classes I ran**  All passed, apart from the `PlanRunnerTests` failure above, which passed after the fix. - **Engine:** `EndToEndOnGitTests`, `MergeSafetyGitTests`, `ReviewFixGitTests`, `PlanSplitMergeTests`, `SimulatedVersusGitTests`, `HardeningGitTests`, `CatalogueMarkTests`, `ClaudeCodeCommandTests`, `CliTests`, `CaseRenameTests`, `GitSourceControlTests`, `DraftSendsTests`, `PlanRecheckTests`. - **Host, landing and launch:** `PlanRunnerTests`, `InterveneLauncherTests`, `TaskLauncherTests`, `TaskLockTests`, `LauncherTests`, `WaitingProposalFollowTests`, `PauseHoldTests`, `ReshapedPlanTests`, `PlanOwnerHostTests`, `PlanMovesHostTests`, `StopTaskHostTests`, `TwoDriverQueueTests`, `HandOffTests`, `HostTests`. - **Host, Desk and commands:** `DeskWholeRunTests`, `DeskMachineCommandsTests`, `DeskPageTests`, `DeskReportsAtTurnTests`, `DeskAnswerRaceTests`, `DeskCliTests`, `DeskForkAnswerTests`, `ProposalCommandTests`, `ProposalApprovalRightsTests`, `MachineCommandsTests`, `MachineFeedGitTests`, `FolderTaskFeedGitTests`, `HeldRefreshHostTests`, `OwnerWithoutConversationsTests`, `EvalTasksCommandTests`, `FreshArchiveCommandTests`.  **Not verified** - I couldn't see the first attempt's diff or log. So I can't say whether the mixed-plan test passed at once, or whether that attempt fixed any fault under squash. The reviewer should check that the `src/` changes are only the new member and its five callers. - I didn't run the rest of the process tier, including the page script tests, or the slow tier.  **Left alone:** `commands.md`, `server.md`, `SAL-CN-3` and `SAL-CN-7` still say an approval "still merges" while a task or plan is paused. These are outside the passages you named; "still lands" would be more accurate. | 104421 | 0a1f63c6 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-6 (high) | passed: - follow-up: A mend in LandedWork.cs is missing from the account   The author's account asks the reviewer to check that `src/` holds only the new member and its five callers. It holds one change more: `LandedWork.In` (src/Salon.Engine/LandedWork.cs:26-35) now also finds a commit whose squash lies in a plan's stretch that was itself squashed. The task asked for any fault mended under squash to be named, so here it is. The fault: a task of no plan approved while the plan's branch is checked out lands there as a squash. Once the plan's gate is squashed too, that task's work was no longer found in the repository's branch, because the lookup followed only one squash. A Specialist would then hear its own work as someone else's change. I read the mend and it is right: two levels are enough, since only a plan's landing has a join. `A_squashed_plan_landing_is_heard_for_anothers_work_in_it_and_not_for_its_own` in SpecialistEventsTests.cs reaches it through the new default, and it passes. Nothing in the code needs to change. - follow-up: Three landing places have no test that tells the ways apart   With `"landAs": "merge"`, no test now covers `PlanChanges.Bring`, `PlanMarksDone` or `PlanDocumentMoves.Move`: their tests run on the shared configuration, which now squashes. `Bring` also has no test in either direction that would fail if it merged, because none of its tests uses `NeverFastForwardOnMerge`; the other two have one for no `landAs`. By reading, all three are right: only the condition changed, to `SquashesLandings`, and the merge branch is untouched. A `merge` row on `A_mark_on_the_repositorys_branch_is_moved_up_to_and_never_merged` and on `Finishing_a_plan_moves_the_branch_up_and_never_merges`, and one test of a changed document brought in under `NeverFastForwardOnMerge`, would close this. - follow-up: Two manual pages still say an approval "still merges"   docs/salon/manual/commands.md:169 and docs/salon/manual/server.md:717 say an approval or approved landing "still merges" during a pause. "Still lands" is true of both settings. The author reports the same wording in SAL-CN-3 and SAL-CN-7. All are outside the passages the task named. - unverified: The rest of the process tier was not run on this change   I ran these with every tier, and all passed: EndToEndOnGitTests, MergeSafetyGitTests, ReviewFixGitTests, PlanRunnerTests, SpecialistEventsTests, StepMarkTests, PromptAndScratchTests, StalledTaskTests, TaskCaseTests, FeedTests, HeldFeedRepositoryTests, AskAboutQuotedAccountLaunchTests, AskDeskLaunchTests, DeskLauncherTests, PlanFinishingTests, PlanMarkDoneTests and PlanChangeTests. Neither the author nor I ran the page script tests (`tests/Salon.Engine.Tests/Scripts/`), the slow tier or every remaining process class. Before an install, run `dotnet test -m:1 --filter "Tier=process"` and expect no failure. One that compares the repository's branch with a task's or plan's branch would be a test still resting on the old default. | 243230 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `87EA5DAA4A0328F6`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 11,306 tests passed

## Tool calls

- implement attempt 1: `search_files` 26, `read_file` 24, `build` 2, `test` 9, `report` 2, 1 refused
- implement attempt 2: `search_files` 16, `read_file` 8, `build` 4, `test` 5, 1 refused
- review attempt 1: `read_file` 12, `search_files` 16, `test` 3

## Session compressions

- implement attempt 1: 1

## Friction

- refused: implement attempt 1: `search_files` refused once: "Give up to 16 terms, before and after from 0 to 20, a positive limit and up to 200 characters for include."
- waited: 51 min in all to start or for the machine's resources
- stopped: implement attempt 1: stopped at the step's time
- refused: implement attempt 2: `read_log` refused once: "The task's description does not cite SAL-TK-931, so its log is not given."
- review finding: review attempt 1: passed with findings: "- follow-up: A mend in LandedWork.cs is missing from the account   The author's account asks the reviewer to check that `src/` holds only the new member and its five callers. It holds one change more: `LandedWork.In` (src/Salon.Engine/LandedWork.cs:26-35) now also finds a commit whose squash lies in a plan's stretch that was itself squashed. The task asked for any fault mended under squash to be named, so here it is. The fault: a task of no plan approved while the plan's branch is checked out lands there as a squash. Once the plan's gate is squashed too, that task's work was no longer found in the repository's branch, because the lookup followed only one squash. A Specialist would then hear its own work as someone else's change. I read the mend and it is right: two levels are enough, since only a plan's landing has a join. `A_squashed_plan_landing_is_heard_for_anothers_work_in_it_and_not_for_its_own` in SpecialistEventsTests.cs reaches it through the new default, and it passes. Nothing in the code needs to change. - follow-up: Three landing places have no test that tells the ways apart   With `"landAs": "merge"`, no test now covers `PlanChanges.Bring`, `PlanMarksDone` or `PlanDocumentMoves.Move`: their tests run on the shared configuration, which now squashes. `Bring` also has no test in either direction that would fail if it merged, because none of its tests uses `NeverFastForwardOnMerge`; the other two have one for no `landAs`. By reading, all three are right: only the condition changed, to `SquashesLandings`, and the merge branch is untouched. A `merge` row on `A_mark_on_the_repositorys_branch_is_moved_up_to_and_never_merged` and on `Finishing_a_plan_moves_the_branch_up_and_never_merges`, and one test of a changed document brought in under `NeverFastForwardOnMerge`, would close this. - follow-up: Two manual pages still say an approval "still merges"   docs/salon/manual/commands.md:169 and docs/salon/manual/server.md:717 say an approval or approved landing "still merges" during a pause. "Still lands" is true of both settings. The author reports the same wording in SAL-CN-3 and SAL-CN-7. All are outside the passages the task named. - unverified: The rest of the process tier was not run on this change   I ran these with every tier, and all passed: EndToEndOnGitTests, MergeSafetyGitTests, ReviewFixGitTests, PlanRunnerTests, SpecialistEventsTests, StepMarkTests, PromptAndScratchTests, StalledTaskTests, TaskCaseTests, FeedTests, HeldFeedRepositoryTests, AskAboutQuotedAccountLaunchTests, AskDeskLaunchTests, DeskLauncherTests, PlanFinishingTests, PlanMarkDoneTests and PlanChangeTests. Neither the author nor I ran the page script tests (`tests/Salon.Engine.Tests/Scripts/`), the slow tier or every remaining process class. Before an install, run `dotnet test -m:1 --filter "Tier=process"` and expect no failure. One that compares the repository's branch with a task's or plan's branch would be a test still resting on the old default."

Said by agents, in their own words:

- implement attempt 1:
  > `test` answered "The run passed" with per-project counts when Salon.Engine.Tests failed to compile (xUnit2029) and ran nothing; only the exit code 1 and the log's tail showed it. It cost a run and a read of the log. The report should say a project did not build, and name the error.
- implement attempt 2:
  > A second attempt after a timeout cannot see what the first one changed: there is no diff, and read_log refuses the task's own log. I had to search to reconstruct the state, and cannot report whether the first attempt fixed any fault. A diff of the worktree against the task's start commit would have spared this.

## Files reported changed

- `docs/salon/concepts/SAL-CN-10-gate.md`
- `docs/salon/concepts/SAL-CN-2-task.md`
- `docs/salon/concepts/SAL-CN-9-plan-branch.md`
- `docs/salon/manual/architecture.md`
- `docs/salon/manual/commands.md`
- `src/Salon.Core/SalonConfig.cs`
- `src/Salon.Engine/Driver.cs`
- `src/Salon.Engine/LandedWork.cs`
- `src/Salon.Engine/PlanChanges.cs`
- `src/Salon.Engine/PlanDocumentMoves.cs`
- `src/Salon.Engine/PlanLandings.cs`
- `src/Salon.Engine/PlanMarksDone.cs`
- `tests/Salon.Engine.Tests/EndToEndOnGitTests.cs`
- `tests/Salon.Engine.Tests/LandedWorkTests.cs`
- `tests/Salon.Engine.Tests/MergeBackTests.cs`
- `tests/Salon.Engine.Tests/MergeSafetyTests.cs`
- `tests/Salon.Engine.Tests/PlanLandingTests.cs`
- `tests/Salon.Engine.Tests/PlanSquashLandingTests.cs`
- `tests/Salon.Engine.Tests/PlanSummaryTests.cs`
- `tests/Salon.Engine.Tests/RecordsTests.cs`
- `tests/Salon.Engine.Tests/ReviewFixTests.cs`
- `tests/Salon.Host.Tests/PlanRunnerTests.cs`
