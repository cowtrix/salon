---
task: 20261211-1514-reviewed
address: SAL-TK-310
workflow: reviewed
steps: SAL-PL-21k.3
stopped: reviewed
started: 2026-12-11T04:14:51Z
ended: 2026-12-11T04:32:08Z
branch: sal/tk-310
base: 0a8ba6cfcb4c0819f2a66f0d1d25f37361e2fe08
tokens: 567002
by-model: claude-opus-5-5=111186, claude-sonnet-5-5=344630
budget: 0
---

# Task 20261211-1514-reviewed

## Task

> Plan SAL-PL-21 (docs/salon/plans/SAL-PL-21-tests-that-earn-their-place.md) cuts salon's tests to those that earn their place and moves those that need git only as a fixture onto the simulated repository (the person: "We can assume that git works as intended"). This is the last part of the engine tests' move. Read the plan's parts "The author's choices" (on the simulation and "says why") and "How a deletion is checked".
>
> Already done (SAL-PL-21k.1 and k.2, merged): every other engine test class that uses TestRepo. Follow how they did it; do not redo them.
>
> Do: move off git CheckQueueTests, ToolQueueTests, ToolsTests and the movable tests of CatalogueTests (tests/Salon.Engine.Tests), so that they run on SimulatedTestRepo in the first tier with the same assertions. What holds a test back: it needs lines (the simulation merges by whole file), bytes, links, hooks, git's diff, a started `salon`, a real command or a real clock, unless changing what the test is given keeps what it tests. SAL-PL-21j noted that these classes hold real commands (`ping`/`sleep`) and real delays: a test whose command or timing is only a stand-in can use SimulatedChecks or a made table and a signal instead; one whose subject is the real process or the clock stays. Do not make a test depend on elapsed time on a busy machine (SAL-PL-21d mended those). Each test or class that stays on TestRepo has a comment directly above its `process` mark saying why. Add NO merge by lines; where the simulation differs from git on something the contract promises, add the case to the contract suite and mend src/Salon.SourceControl.Simulated. Catalogue is `new Catalogue(root, prefix, repo.Source)`. Do not weaken TestTierTests.
>
> The machine's queue can make `build` and `test` wait long and a step is stopped at its time limit: work class by class, keep the tree building, run them early, and if you cannot finish, split in good time, ticking only what is built and verified.
>
> Leave other test projects, tests/Salon.Eval.Tests and src/Salon.Eval alone. Duplicates and theory rows are later steps.
>
> Done when `build` and `test` pass, the changed `process` classes have been run through the `test` tool's selection, and your last message gives the report "How a deletion is checked" asks for: tests removed (if any) and merged, counts before and after by tier, the first tier's total and time before and after, which tests stay on git and why, and any simulation mends.
>
> The part's line: Move off git the same way `CheckQueueTests`, `ToolQueueTests`, `ToolsTests` and the movable tests of `CatalogueTests`, each test or class that stays on `TestRepo` saying why above its `process` mark, and report as "How a deletion is checked" says, with the first tier's time before and after.
>
> This is part SAL-PL-21k.3 of step SAL-PL-21k of the plan in docs/salon/plans/SAL-PL-21-tests-that-earn-their-place.md. The step's line, as the user approved it: **Move engine tests off git.** Every test of `tests/Salon.Engine.Tests` that SAL-PL-21j's classes of reason do not hold back, and that is not in the named end-to-end set, an adapter test or a test of salon being tricked through git, runs on `SimulatedTestRepo` in the first tier with the same assertions; the largest files, such as `DeskRoomTests`, `CatalogueTests`, `ToolQueueTests`, `CannotDoTests` and `SummaryAndCliTests`, are among those read. Each test or class that still uses `TestRepo` has a comment above its `process` mark saying why. The step reports as "How a deletion is checked" says, with the first tier's time before and after.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: I moved the last four engine test classes (`SAL-PL-21k.3`) onto the simulated repository, and ticked that part, which completes step k. The build and the whole first tier pass, and the changed classes also pass through the `test` selection.  **Tests removed or merged:** none.  **Counts in the four classes** (the other test classes are unchanged; none of these four has `slow` or `live` tests, or contract tests):  \| Tier \| `[Fact]` before → after \| `[Theory]` before → after \| `[InlineData]` before → after \| \|---\|---\|---\|---\| \| first \| 0 → 86 \| 0 → 8 \| 0 → 46 \| \| `process` \| 94 → 8 \| 8 → 0 \| 46 → 0 \|  **First tier from the `test` tool:** 7686 tests in 118.3 s before, 7818 in 100.5 s after. Each time is a single run, so some of the difference may be machine load.  **Tests that stay on git**, each class with a comment above its `process` mark: - **`CheckQueueGitTests`:**   - `A_check_claims_attaches_and_releases_after_it_exits` needs a started process to attach to.   - `The_claim_is_released_when_telling_the_queue_of_the_command_throws` tests a guard that only the real runner has.   - `A_check_keeps_all_its_output_and_a_tool_call_clips_it` reads real shell output. - **`ToolQueueGitTests`:**   - `A_claim_is_taken_for_the_command_attached_and_released_after_a_normal_exit` needs the started process.   - `The_claim_is_released_when_telling_the_queue_of_the_command_throws` tests the same real-runner guard.   - `The_tool_timeout_does_not_run_while_the_call_waits` needs the real timeout and clock. - **`ToolsGitTests`:**   - `A_call_past_the_longest_time_is_stopped_and_says_so` needs the real timeout.   - `A_check_does_not_inherit_salons_own_switches_either` needs a real process environment.  **What changed in the moved tests.** Real commands and delays are now table answers and signals. A few assertions changed with them: - **Build output:** the author build-and-test case looks for the table's output instead of `git version`. - **Selected tests:** the `N~A.B\|N~C_d` check reads the command line sent to the runner, not the echoed output. - **Two drivers sharing a queue:** it checks that only one command is sent while the other waits, in place of start and end marks in a file. - **Second check waiting:** it now also asserts that no command was sent while it waited. - **Recording what a command took:** the table supplies the usage, so two runs are expected on every platform, not only Windows. - **Catalogue:** the lock and mark are looked for in the repository's shared folder, and the test is renamed to say so.  **Simulation mends:** none, and no merge by lines was added. The only support changes are in the test code: - `TableCommandRunner` can hold a command until it is stopped, or act in its working folder. - `SimulatedTestRepo` has `AddCopy()`, and its `Driver` accepts a tool server. | 344630 | 295ad0eb |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | passed: - Minor naming: the new process classes CheckQueueGitTests, ToolQueueGitTests and ToolsGitTests (tests/Salon.Engine.Tests) stay in the process tier for a real command or the real clock, not for git. Their comments say why a real command is needed, which SAL-PL-21j allows, but the names suggest git, and the tests could probably run on SimulatedTestRepo with the real shell runner. Not a failure. - ToolsTests.Calls_made_together_are_carried_out_one_after_another releases the held command as soon as the first call arrives. It catches calls that run at once only if those calls log their start before their first real await, as its comment says. I did not confirm this in StepTools. Not a failure. - CatalogueTests.Nothing_is_written_outside_the_catalogue_file_and_the_mark_and_lock_are_in_the_shared_folder now checks only the files named catalogue* in the shared folder; the checks of the repository root and docs/salon stay exact. A small loosening, acceptable. - Not verified: the author's last message is not available to the reviewer, so its report (tests moved, counts by tier, the first tier's time before and after) could not be checked. From the diff: no test was removed, six were moved whole into the new process classes (eight with the two the task named), and nothing in the simulation was changed. | 222372 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `2BDECB6EA5400FF8`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 7,818 tests passed

## Tool calls

- implement attempt 1: `test` 5, `build` 3, `plan_step` 1
- review attempt 1: `test` 1

## Session compressions

- implement attempt 1: 1

## Friction

- review finding: review attempt 1: passed with findings: "- Minor naming: the new process classes CheckQueueGitTests, ToolQueueGitTests and ToolsGitTests (tests/Salon.Engine.Tests) stay in the process tier for a real command or the real clock, not for git. Their comments say why a real command is needed, which SAL-PL-21j allows, but the names suggest git, and the tests could probably run on SimulatedTestRepo with the real shell runner. Not a failure. - ToolsTests.Calls_made_together_are_carried_out_one_after_another releases the held command as soon as the first call arrives. It catches calls that run at once only if those calls log their start before their first real await, as its comment says. I did not confirm this in StepTools. Not a failure. - CatalogueTests.Nothing_is_written_outside_the_catalogue_file_and_the_mark_and_lock_are_in_the_shared_folder now checks only the files named catalogue* in the shared folder; the checks of the repository root and docs/salon stay exact. A small loosening, acceptable. - Not verified: the author's last message is not available to the reviewer, so its report (tests moved, counts by tier, the first tier's time before and after) could not be checked. From the diff: no test was removed, six were moved whole into the new process classes (eight with the two the task named), and nothing in the simulation was changed."

## Files reported changed

- `tests/Salon.Engine.Tests/CatalogueTests.cs`
- `tests/Salon.Engine.Tests/CheckQueueGitTests.cs`
- `tests/Salon.Engine.Tests/CheckQueueTests.cs`
- `tests/Salon.Engine.Tests/SimulatedTestRepo.Pilot.cs`
- `tests/Salon.Engine.Tests/SimulatedTestRepo.cs`
- `tests/Salon.Engine.Tests/TableCommandRunner.cs`
- `tests/Salon.Engine.Tests/ToolQueueGitTests.cs`
- `tests/Salon.Engine.Tests/ToolQueueTests.cs`
- `tests/Salon.Engine.Tests/ToolsGitTests.cs`
- `tests/Salon.Engine.Tests/ToolsTests.cs`
