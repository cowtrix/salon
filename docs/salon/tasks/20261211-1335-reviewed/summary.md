---
task: 20261211-1335-reviewed
address: SAL-TK-305
workflow: reviewed
steps: SAL-PL-21k
stopped: reviewed
started: 2026-12-11T02:35:22Z
ended: 2026-12-11T02:51:58Z
branch: sal/tk-305
base: 4c24c39fd83b36eb42551341e9685be681b50eec
tokens: 340594
by-model: claude-opus-5-5=65921, claude-sonnet-5-5=208752
budget: 0
---

# Task 20261211-1335-reviewed

## Task

> Plan SAL-PL-21 (docs/salon/plans/SAL-PL-21-tests-that-earn-their-place.md) cuts salon's tests to those that earn their place and moves those that need git only as a fixture onto the simulated repository (the person: "We can assume that git works as intended"). This step moves the engine tests. Read the plan's parts "The author's choices" (on the simulation, the contract suite, the end-to-end tests and "says why"), "What stays, though it looks like a pin" and "How a deletion is checked".
>
> Do: every test of tests/Salon.Engine.Tests that uses TestRepo and is not held back runs on SimulatedTestRepo (tests/Salon.Engine.Tests/SimulatedTestRepo*.cs) in the first tier, with the same assertions. What holds a test back: it needs lines (the simulation merges by whole file), bytes, links, hooks, git's diff, a started `salon`, a real command or a real clock, unless changing its files keeps what it tests. Also staying: the end-to-end set (the 12 tests of EndToEndOnGitTests.cs; do not move them back), adapter tests (GitSourceControlTests, SimulatedVersusGitTests) and tests of salon being tricked through git (HardeningGitTests, MergeSafetyGitTests, ReviewFixGitTests, though a detach-only case among them may move). Each test or class that still uses TestRepo has a comment directly above its `process` mark saying why it needs git. Add NO merge by lines to the simulation. Where the simulation answers differently from git on something the contract promises, add the case to the contract suite and mend src/Salon.SourceControl.Simulated.
>
> What SAL-PL-21j found (docs/salon/tasks/20261211-1041-reviewed/summary.md, its last attempt). It comes from searching the source, NOT from reading or running each test, so check each before moving it:
> - Look movable whole: DeskAddressTests, AssembledStartTests, CannotDoTests, DeskEscalationTests, DeskGateTests, DeskTurnRulesTests, DeskArchivedTests, DeskProposalTests, DeskReportingTests, DispatchedByEngineTests, DeskAssembledProposalTests, LimitDrivingTests, ProviderLimitDrivingTests, NamingTests, StepMarkTests, and DeleteToolTests (the person asked that it move in this step).
> - In part: CatalogueTests, CatalogueMarkTests, DeskRoomReadingTests, DeskRoomWritesTests, CommandReportWordingTests, CommandRunnerSeamTests, ReportToolTests, CheckQueueTests, ToolQueueTests, ToolsTests, StopTaskTests, StepFilesTests, DriverSourceControlSeamTests. Also read any other class that uses TestRepo, SummaryAndCliTests among them.
> - Helpers: SimulatedTestRepo.Archives.cs has `Archive()`, which TestTierTests does not take for a starter; scenario helpers are in SimulatedTestRepo.Scenarios.cs; DeleteBranch and Tree(rev) exist. Tag deletion, clone and linked worktrees are missing. DeskRoom takes `sourceControl:`; Catalogue is `new Catalogue(root, prefix, repo.Source)`. Do not weaken TestTierTests.
> - No systematic comparison of the simulation with git was made.
>
> This step is large and the previous one lost an attempt to the step's time limit while waiting for the machine's queue. Work class by class, keep the tree building, run `build` and `test` early and not only at the end, and if you cannot finish, split the step in good time, ticking only what is built and verified, and name the classes that remain.
>
> Leave other test projects (host tests are SAL-PL-21m's), tests/Salon.Eval.Tests and src/Salon.Eval alone. Duplicates and theory rows are later steps.
>
> Done when `build` and `test` pass, the changed `process` classes have been run through the `test` tool's selection (the ordinary check runs only the first tier; the contract suite's classes are SimulatedSourceControlTests and GitSourceControlTests), and your last message gives the report "How a deletion is checked" asks for: tests removed (if any) and merged, counts before and after by tier, the first tier's total and time before and after, which classes or tests stay on git and why, and any simulation mends.
>
> The step's line, as the user approved it: **Move engine tests off git.** Every test of `tests/Salon.Engine.Tests` that SAL-PL-21j's classes of reason do not hold back, and that is not in the named end-to-end set, an adapter test or a test of salon being tricked through git, runs on `SimulatedTestRepo` in the first tier with the same assertions; the largest files, such as `DeskRoomTests`, `CatalogueTests`, `ToolQueueTests`, `CannotDoTests` and `SummaryAndCliTests`, are among those read. Each test or class that still uses `TestRepo` has a comment above its `process` mark saying why. The step reports as "How a deletion is checked" says, with the first tier's time before and after.
>
> This is step SAL-PL-21k of the plan in docs/salon/plans/SAL-PL-21-tests-that-earn-their-place.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: I moved the Desk, dispatch and driving classes of the engine tests onto the simulated repository, but not the rest, so I split step `k`. `k.1` is built and ticked; `k.2` is left. `build` passes, and every class I moved passed in the selected test runs.  **Moved to the first tier (`k.1`)** - `NamingTests`, `AssembledStartTests`, `CannotDoTests`, `DeleteToolTests`, `LimitDrivingTests` and `ProviderLimitDrivingTests`: 73 test cases, running in 3 s. - The Desk classes: `DeskRoomReadingTests`, `DeskProposalTests`, `DeskReportingTests`, `DeskAssembledProposalTests`, `DeskRoomWritesTests`, `DeskTurnRulesTests`, `DeskArchivedTests`, `DeskEscalationTests`, `DeskGateTests`, `DeskAddressTests` and `DispatchedByEngineTests`.  **Changes to what the tests check** - Where a moved test used `git --version` as its check command, it now uses `echo ok`, because the simulated checks don't run git. - One assertion in `DeleteToolTests` now looks for `ok` in the build output instead of `git version`.  **Report for "How a deletion is checked"** - **Tests removed or merged:** none. - **Simulation mends:** none were needed for the classes moved. - **Counts by tier and first-tier time, before and after:** not measured. I never ran the whole first tier, and I have no complete before or after totals. My last selected run passed 224 engine cases in 30 s, but that includes some tests that were already in the first tier. `k.2` still has to report these figures. - **Staying on git:** `TaskAddressCliTests` starts `salon`, and now has a comment saying so.  **Left for `k.2`** - **Still to read and move:** `CatalogueTests`, `CatalogueMarkTests`, `CommandReportWordingTests`, `CommandRunnerSeamTests`, `ReportToolTests`, `CheckQueueTests`, `ToolQueueTests`, `ToolsTests`, `StopTaskTests`, `StepFilesTests`, `DriverSourceControlSeamTests` and `SummaryAndCliTests`. - **Also using `TestRepo`:** `DocsWorkflowTests`, `HumanMovesSummaryTests`, `PromptAndScratchTests`, `TaskArchiveTests`, `RepositoryListTests`, `StalledTaskTests` and `RetryAfterCliTests`. - **Comments:** apart from `TaskAddressCliTests`, the classes still on git don't yet say why. - **A correction to the earlier note:** `StepMarkTests` was listed as movable, but it runs a real shell command and doesn't use `TestRepo`, so it stays as it is. | 208752 | 60d447d9 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | passed: - Scope and split: the author built only part of SAL-PL-21k and split it properly. k.1 is ticked and covers NamingTests, AssembledStartTests, CannotDoTests, DeleteToolTests, LimitDrivingTests, ProviderLimitDrivingTests and the Desk and dispatch classes. That means DeskAddressTests, DeskEscalationTests, DeskGateTests, DeskTurnRulesTests, DeskArchivedTests, DeskRoomReadingTests, DeskProposalTests, DeskReportingTests, DispatchedByEngineTests, DeskAssembledProposalTests and DeskRoomWritesTests. k.2 is unticked and holds everything else, including the per-class comments and the report from "How a deletion is checked". Together the two parts say what k said. I checked the code against k.1: none of these classes carries a `process` mark or uses `TestRepo` any more, and no Desk class elsewhere still constructs `TestRepo`. - Assertions: they are unchanged, apart from replacing git-only fixtures with what the simulation answers. In NamingTests the lint check `git --version` became `echo ok`. In DeleteToolTests the build output it picks out changed from "git version" to "ok", which is what `SimulatedChecks` answers for `echo ok`. Each test still asserts that the later build ran and exited with 0. Matching on "ok" is loose, but `.Single` would fail if a second output matched it. - Simulation wiring: the Driver, DeskRoom, SpendingLimit and TaskArchive (through `Archive()`) are all given `repo.Source`. `DriverWithChecks` swaps the real check commands for `SimulatedChecks`, so none of the moved tests reaches a process. The build passes, and the first tier passes with 7,563 tests, which now include the moved classes. - Minor style (tests/Salon.Engine.Tests): five parameter lists lack a space after the comma, `SimulatedTestRepo repo,string ...`. They are in AssembledStartTests.cs `NothingLeft`, CannotDoTests.cs `Finished` and `Started`, LimitDrivingTests.cs `StoppedAtLimit` and NamingTests.cs `ViewOf`. This should be fixed when k.2 touches these files. - Minor: AddressEngineTests.cs still has `using static Salon.Engine.Tests.TestRepo`. DeskAddressTests, now in the first tier, gets `Script` and `Passing` from TestRepo rather than SimulatedTestRepo. The two helpers are identical and TestTierTests passes, so it works. The file needs the `using` for TaskAddressCliTests, which still runs on git. - Comment: TaskAddressCliTests, which stays on git, gained a comment above its `process` mark: it starts `salon` as a process. That is right. - Not verified: I could not see the author's last message, so I cannot confirm it gives the counts by tier or the first tier's time before and after. Since k.2 is left unticked, that report is still owed with k.2. | 131842 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `2BDECB6EA5400FF8`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 7,563 tests passed

## Tool calls

- implement attempt 1: `test` 2, `build` 1, `plan_step` 1, 1 refused

## Session compressions

- implement attempt 1: 1

## Friction

- refused: implement attempt 1: `plan_step` refused once: "Part k.1's title is 46 characters long, and the most is 40. A title is a few words in bold, ending in a full stop, written first in the step's text: `**Retry after a merge.**`."
- review finding: review attempt 1: passed with findings: "- Scope and split: the author built only part of SAL-PL-21k and split it properly. k.1 is ticked and covers NamingTests, AssembledStartTests, CannotDoTests, DeleteToolTests, LimitDrivingTests, ProviderLimitDrivingTests and the Desk and dispatch classes. That means DeskAddressTests, DeskEscalationTests, DeskGateTests, DeskTurnRulesTests, DeskArchivedTests, DeskRoomReadingTests, DeskProposalTests, DeskReportingTests, DispatchedByEngineTests, DeskAssembledProposalTests and DeskRoomWritesTests. k.2 is unticked and holds everything else, including the per-class comments and the report from "How a deletion is checked". Together the two parts say what k said. I checked the code against k.1: none of these classes carries a `process` mark or uses `TestRepo` any more, and no Desk class elsewhere still constructs `TestRepo`. - Assertions: they are unchanged, apart from replacing git-only fixtures with what the simulation answers. In NamingTests the lint check `git --version` became `echo ok`. In DeleteToolTests the build output it picks out changed from "git version" to "ok", which is what `SimulatedChecks` answers for `echo ok`. Each test still asserts that the later build ran and exited with 0. Matching on "ok" is loose, but `.Single` would fail if a second output matched it. - Simulation wiring: the Driver, DeskRoom, SpendingLimit and TaskArchive (through `Archive()`) are all given `repo.Source`. `DriverWithChecks` swaps the real check commands for `SimulatedChecks`, so none of the moved tests reaches a process. The build passes, and the first tier passes with 7,563 tests, which now include the moved classes. - Minor style (tests/Salon.Engine.Tests): five parameter lists lack a space after the comma, `SimulatedTestRepo repo,string ...`. They are in AssembledStartTests.cs `NothingLeft`, CannotDoTests.cs `Finished` and `Started`, LimitDrivingTests.cs `StoppedAtLimit` and NamingTests.cs `ViewOf`. This should be fixed when k.2 touches these files. - Minor: AddressEngineTests.cs still has `using static Salon.Engine.Tests.TestRepo`. DeskAddressTests, now in the first tier, gets `Script` and `Passing` from TestRepo rather than SimulatedTestRepo. The two helpers are identical and TestTierTests passes, so it works. The file needs the `using` for TaskAddressCliTests, which still runs on git. - Comment: TaskAddressCliTests, which stays on git, gained a comment above its `process` mark: it starts `salon` as a process. That is right. - Not verified: I could not see the author's last message, so I cannot confirm it gives the counts by tier or the first tier's time before and after. Since k.2 is left unticked, that report is still owed with k.2."

## Files reported changed

- `tests/Salon.Engine.Tests/AddressEngineTests.cs`
- `tests/Salon.Engine.Tests/AssembledStartTests.cs`
- `tests/Salon.Engine.Tests/CannotDoTests.cs`
- `tests/Salon.Engine.Tests/DeleteToolTests.cs`
- `tests/Salon.Engine.Tests/DeskEscalationTests.cs`
- `tests/Salon.Engine.Tests/DeskGateTests.cs`
- `tests/Salon.Engine.Tests/DeskRoomTests.cs`
- `tests/Salon.Engine.Tests/DeskRoomWritesTests.cs`
- `tests/Salon.Engine.Tests/DeskTurnRulesTests.cs`
- `tests/Salon.Engine.Tests/LimitDrivingTests.cs`
- `tests/Salon.Engine.Tests/NamingTests.cs`
- `tests/Salon.Engine.Tests/ProviderLimitDrivingTests.cs`
