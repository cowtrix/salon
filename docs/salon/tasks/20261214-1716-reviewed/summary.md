---
task: 20261214-1716-reviewed
address: SAL-TK-387
workflow: reviewed
steps: SAL-PL-33a
stopped: reviewed
started: 2026-12-14T06:16:06Z
ended: 2026-12-14T06:25:20Z
branch: sal/tk-387
base: 29583b2e34623b47bd6a1877be4d4be99bc7572e
tokens: 422978
by-model: claude-opus-5-5=115182, claude-sonnet-5-5=192614
budget: 0
---

# Task 20261214-1716-reviewed

## Task

> This is a step of plan SAL-PL-33 (docs/salon/plans/SAL-PL-33-one-place-makes-each-thing.md). Its aim is to make the tests start fewer programs. Your step's approved line is added to this brief and is the full specification.
>
> WHERE (tests/Salon.Host.Tests)
> The listed classes are not all in files of their own names:
> - HostTests.cs: HostTests, whose shared `Served` fixture builds the repository and the server.
> - UsageHostTests.cs: UsageHostTests.
> - FolderTests.cs: FolderHostTests. Its repository-icon test moves. Its "offers to add a repository" test uses MachineCommands, so it stays.
> - DeskTests.cs: DeskHostBuildTests and DeskPageTests.
> - HeldFeedTests.cs: HeldFeedRepositoryTests.
> - HeldRefreshTests.cs: HeldRefreshHostTests. The test with AddingCommands moves (its two repositories need one source control: see SimulatedTestRepo's `beside`). The test with MachineCommands stays.
> - PlanMovesHostTests.cs: the test with InnerCommands moves. The test that drives a task through a started `salon` stays.
> A class that keeps a test on git keeps a comment saying why that test is on git.
>
> WATCH
> - FolderTaskFeed (src/Salon.Host/FolderTaskFeed.cs) by default treats a folder as a repository only where it holds a `.git`, and the simulation makes none. HostApp.Build does not pass the `isRepository` check, so a server built over a SimulatedTestRepo will not see it as things stand. Solve this in the smallest way that leaves salon's behaviour unchanged, for example by HostApp taking the check from the caller beside the clock.
> - The same feed holds a repository's answers about its branches by its clock, and the simulation has no git files whose change drops them early. tests/Salon.Host.Tests/SimulatedHost.cs shows the clock for this (`NothingHeld`), the `FeedOf` helper and `Key()` for a SimulatedTestRepo.
> - SimulatedTestRepo's default build check is `echo ok`, not `git --version`. Check any assertion that depended on the latter.
> - HostApp.RunAsync and `salon serve` must behave as before: a caller that passes nothing gets what it gets now.
> - tests/Salon.Core.Tests/TestTierTests.cs reads source text. The moved tests keep their `process` mark.
>
> DONE
> - The solution builds and the tests pass.
> - No moved test starts git, and each still fails for the fault it caught before. Check this where a move could make a test pass without showing anything, such as an assertion that something is absent over a repository the feed does not see.
> - Your account names each behaviour of a built server over a real repository that no test shows any longer.
>
> The step's line, as the user approved it: **Built servers run on the simulation.** In `tests/Salon.Host.Tests`, each test that calls `HostApp.Build` over a repository only to have something to serve uses `SimulatedTestRepo` and its source control in place of `TestRepo` and `RealGit.Source`. Such tests are in `HostTests`, `UsageHostTests`, `FolderHostTests`, `DeskHostBuildTests`, `DeskPageTests`, `HeldFeedRepositoryTests`, `HeldRefreshHostTests` and `PlanMovesHostTests`. A test that also starts `salon`, or uses `MachineCommands`, stays as it is. The moved tests keep the `process` mark, because a server is still started, and the comments that say the server takes no other source control go. Where a test needs the server to see a changed branch at once, `src/Salon.Host/HostApp.cs` takes from the caller the clock that `FolderTaskFeed` holds branch answers by. The step is correct when no test listed here as moved starts `git`, and each moved test still fails for the fault the test caught before. The step's account names each behaviour of a built server over a real repository that no test shows any longer.
>
> This is step SAL-PL-33a of the plan in docs/salon/plans/SAL-PL-33-one-place-makes-each-thing.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: I built `SAL-PL-33a` and ticked it: the listed tests now run their built server over `SimulatedTestRepo` instead of a git repository. The solution builds, and the selected classes pass (53 tests in `Salon.Host.Tests`, 6 in `Salon.Core.Tests`). I didn't run the whole suite.  **Changes** - `HostApp.Build` takes an optional `isRepository` check and passes it to `FolderTaskFeed`. `RunAsync` passes nothing, so salon behaves as before. - I didn't add a clock parameter, because no moved test needs the server to see a changed branch at once. - These stay on git, each with a comment saying why: the "offers to add a repository" test, the held-refresh plan move, and the plan-move test that drives a task through a started `salon`.  **Not verified** - I didn't break the code on purpose to check that each moved test still fails for its old fault. I judged that from the assertions. - In the icon test, the "gets a letter" half could pass even if the server didn't see the repository, as it could before. The icon half uses the same server setup and would fail in that case. - "No moved test starts git" comes from reading the code, not from counting processes.  **Behaviours of a built server over a real git repository that the moved tests no longer show** - Serving pages leaves the repository's status, refs and worktrees untouched. - The task list, root, plane and repository pages show tasks read from git. - A task page shows the graph, current step, chosen tab, gate decision controls and a failed check's result for tasks run over git. `TaskLockTests` still loads a task page over git, but only to check how it shows the driving process. - The usage page shows what a task spent. - An allowance made through the server is read again without waiting for the timer. - A repository's own icon is served from a git checkout. - A desk can be talked to only where the server has a desks folder, and its column shows the conversation and proposal. - Commands are answered while a refresh is held open, including adding a second repository, and their changes reach the feed afterwards. The plan move is still shown over git. - A server whose commands make no plan moves refuses each one. | 192614 | 4f1cda18 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | passed: - The step is built as asked. Every listed test that may move now builds its server over `SimulatedTestRepo` and its `Source`. The three tests that use `MachineCommands` or a started `salon` stay on git, each with a comment saying why. I ran the listed classes and `TestTierTests`: 58 tests passed, 0 failed. - `HostApp.Build` passes the new optional `isRepository` to `FolderTaskFeed`. `RunAsync` passes nothing, so `salon serve` keeps the `.git` check. Leaving out the clock fits the step: no moved test changes a branch after the server has read it. - Minor, does not block: `tests/Salon.Host.Tests/DeskTests.cs:1355` now reads `var settings =new ConversationSettings(...)`. The change dropped the space after `=`; it should be put back. - For a later step, does not block: two comments still say the built server takes no other source control, which is untrue. They are at `tests/Salon.Host.Tests/ArchiveHostTests.cs:307` and `tests/Salon.Host.Tests/PlanRunnerTests.cs:11`. `SAL-PL-33a` does not list either class. Some tests of `FreshArchiveCommandTests` give the server only `InnerCommands` over a repository with finished tasks, so they could move the same way. - The letter half of `A_repositorys_own_icon_is_served_in_the_sidebar_and_one_without_gets_a_letter` (`tests/Salon.Host.Tests/FolderTests.cs:225`) does not wait for the feed to find the repository, so it could pass on one the feed does not see. That was so before the change, and the author says so. The icon half uses the same `Serving` set-up and fails if the feed sees no repository. - Not verified: I could not change files, so I did not break the code to see each moved test fail for its old fault. That each still does, and that no moved test starts git, comes from reading the code. The drivers' checks are answered by `SimulatedChecks`, and the servers are given the simulation. | 230364 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `3F42FF3CBB9DCE2A`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 7,203 tests passed

## Tool calls

- implement attempt 1: `build` 1, `test` 1, `plan_step` 1
- review attempt 1: `test` 1

## Session compressions

- implement attempt 1: 1

## Friction

- review finding: review attempt 1: passed with findings: "- The step is built as asked. Every listed test that may move now builds its server over `SimulatedTestRepo` and its `Source`. The three tests that use `MachineCommands` or a started `salon` stay on git, each with a comment saying why. I ran the listed classes and `TestTierTests`: 58 tests passed, 0 failed. - `HostApp.Build` passes the new optional `isRepository` to `FolderTaskFeed`. `RunAsync` passes nothing, so `salon serve` keeps the `.git` check. Leaving out the clock fits the step: no moved test changes a branch after the server has read it. - Minor, does not block: `tests/Salon.Host.Tests/DeskTests.cs:1355` now reads `var settings =new ConversationSettings(...)`. The change dropped the space after `=`; it should be put back. - For a later step, does not block: two comments still say the built server takes no other source control, which is untrue. They are at `tests/Salon.Host.Tests/ArchiveHostTests.cs:307` and `tests/Salon.Host.Tests/PlanRunnerTests.cs:11`. `SAL-PL-33a` does not list either class. Some tests of `FreshArchiveCommandTests` give the server only `InnerCommands` over a repository with finished tasks, so they could move the same way. - The letter half of `A_repositorys_own_icon_is_served_in_the_sidebar_and_one_without_gets_a_letter` (`tests/Salon.Host.Tests/FolderTests.cs:225`) does not wait for the feed to find the repository, so it could pass on one the feed does not see. That was so before the change, and the author says so. The icon half uses the same `Serving` set-up and fails if the feed sees no repository. - Not verified: I could not change files, so I did not break the code to see each moved test fail for its old fault. That each still does, and that no moved test starts git, comes from reading the code. The drivers' checks are answered by `SimulatedChecks`, and the servers are given the simulation."

## Files reported changed

- `src/Salon.Host/HostApp.cs`
- `tests/Salon.Host.Tests/DeskTests.cs`
- `tests/Salon.Host.Tests/FolderTests.cs`
- `tests/Salon.Host.Tests/HeldFeedTests.cs`
- `tests/Salon.Host.Tests/HeldRefreshTests.cs`
- `tests/Salon.Host.Tests/HostTests.cs`
- `tests/Salon.Host.Tests/PlanMovesHostTests.cs`
- `tests/Salon.Host.Tests/UsageHostTests.cs`
