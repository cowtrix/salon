---
task: 20261214-2042-reviewed
address: SAL-TK-397
workflow: reviewed
steps: SAL-PL-33f
stopped: reviewed
started: 2026-12-14T09:42:06Z
ended: 2026-12-14T09:57:37Z
branch: sal/tk-397
base: f33665e28dec521a4432fb683d784ffe00a0ca83
tokens: 604944
by-model: claude-opus-5-5=160455, claude-sonnet-5-5=284034
budget: 0
---

# Task 20261214-2042-reviewed

## Task

> This is a step of plan SAL-PL-33 (docs/salon/plans/SAL-PL-33-one-place-makes-each-thing.md). Your step's approved line is added to this brief and is the full specification. Read SAL-PL-33d, e and q in the plan: they say which real uses were to stay. All are merged.
>
> WHERE
> - tests/Salon.Core.Tests/TestTierTests.cs reads the test projects' source, linked files included, and follows helper types. It already finds `TestRepo` being made and some starters of `salon`.
> - Real git also comes in by other doors than `TestRepo`, e.g. `RealGit` (tests/Salon.Host.Tests/RealGit.cs), `GitSourceControl` and the git implementation of the eval fixtures. Real `salon` comes in by `salon.dll` and helpers over it, e.g. `HeldTask.Cli`. A started stand-in (tests/StubSalon) is not the real `salon`, and a command run inside a test (`InProcessSalon`) starts none.
> - D2 is in docs/salon/plans/test_tiers_plan.md.
>
> WATCH
> - List what the source uses now, then compare it with what the plan says stays. The `salon` list begins as the classes SAL-PL-33d names, among them the whole run from server to landed task, so find which class that step put it in.
> - The count "before SAL-PL-33a" is of the tree before that step's task (SAL-TK-387) was merged, counted by the same rule as the count after SAL-PL-33e. Take it from that tree, not from an estimate; if you cannot read it, say so in your account.
>
> DONE
> The solution builds and the tests pass. The new test fails both for an unlisted class that uses real git or the real `salon` and for a listed class that no longer does, and tests show that it finds each way of using them, through helpers too.
>
> The step's line, as the user approved it: **The counts are held.** A test in `tests/Salon.Core.Tests`, beside `TestTierTests`, reads the source of every test project. The test holds a list of the classes that may use real git and a list of the classes that may start the real `salon`, and follows helper types as `TestTierTests` does. A class that makes eval fixtures with the implementation on git counts as using real git. The list for the real `salon` begins as the classes that SAL-PL-33d names. The test fails where a class that is not listed uses one, and where a listed class no longer does. `AGENTS.md` says under "What to test" which tests may use real git or the real `salon`. `docs/salon/plans/test_tiers_plan.md` records under D2 what moved and how many classes each list holds, before SAL-PL-33a and after SAL-PL-33e.
>
> This is step SAL-PL-33f of the plan in docs/salon/plans/SAL-PL-33-one-place-makes-each-thing.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: The work is finished. A new test, `tests/Salon.Core.Tests/RealUseTests.cs`, holds the two lists: **26 classes use real git and 13 start the real `salon`**. It fails for a class that uses either without being listed, and for a listed class that no longer does.  **What changed** - **The lists:** the `salon` list matches what SAL-PL-33d says stays. The whole run from server to landed task is in `ServeCommandTests`. - **Docs:** `AGENTS.md` now says under "What to test" which tests may use real git or the real `salon`. `test_tiers_plan.md` records under D2 what moved and the two counts. I left D2 unticked. - **`TaskCaseTests`:** it created the git fixture implementation but never used it, so I removed it. That class is no longer counted as using real git. - **Test data folder:** the repository list moved from the plain `DataFolder` to `TestHome`. Otherwise every test with a data folder counted as using git. - **Plan:** step f is ticked.  **Not done:** the counts from before SAL-PL-33a are missing. I had no way to read the tree from before SAL-TK-387, and I didn't estimate them. The D2 entry says they aren't recorded.  **Checks:** the build passed, and so did `RealUseTests`, `TestTierTests`, `TaskCaseTests`, `MachineCommandsRefusalTests`, `ServeCommandTests`, `TwoDriverQueueTests` and the edited server test. I didn't run the whole suite.  **Limits of the scan** - It reads source text, so a new way of reaching git or `salon` has to be added to it. - Using only a static member of `TestRepo`, `HeldTask` or `TestHome` doesn't count, except `HeldTask.Cli`. - `ShellTests` is listed because it creates the git implementation, although it starts no `git` process. | 284034 | cf01bc96 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | passed: - Verdict: pass. I read the diff, the scan and the helpers it follows, and traced the uses of git and `salon` in `tests/**` against the two lists. The lists hold 26 and 13 classes, as `test_tiers_plan.md` says. I found no class that uses real git or starts the real `salon` and is missing. The `salon` list matches what SAL-PL-33d keeps: `DeskTests` is `DeskCliTests`, the page scripts are `MockPageTests` and `ChatPageTests`, and the author places the whole run in `ServeCommandTests`. I ran `RealUseTests`, `TestTierTests`, `TaskCaseTests` and `MachineCommandsRefusalTests`, and all passed. - Gap, not blocking: SAL-PL-33f is ticked as built whole, but its line also asks for the two counts before SAL-PL-33a. The D2 entry in `docs/salon/plans/test_tiers_plan.md` says they are not recorded. The task's brief allows for this ('if you cannot read it, say so in your account'), and the author said so in both the account and the document. My own file tools were also refused outside the worktree, so sending the task back would not produce the numbers. The plan's owner or the person should tell the gate SAL-PL-33g that they are missing. Someone with a shell can get them by running the scan on the tree before SAL-TK-387 was merged. - Minor, not blocking: `tests/Salon.Core.Tests/TestTierTests.cs` makes `Helpers` internal, but `RealUseTests` never calls it and follows helpers with its own loop in `Using`. `Helpers` can be private again. - Limit, not blocking: the scan in `tests/Salon.Core.Tests/RealUseTests.cs` finds only the ways of reaching git that the tests use now. It would miss a test that gets git from `Composition.Services()`, which registers `GitSourceControl` by type, or that runs `salon install` inside the test on a folder that exists, where `Installer` starts `git` itself. No test does either today: the one in-process `install` test names a missing folder, so it returns before starting git. The author's account states the general limit. - Not verified: I did not run the process tier or the whole suite, and I could not change files to watch the two list tests fail on the real tree. That they fail both ways rests on `A_class_not_listed_and_a_listed_class_that_no_longer_uses_it_are_both_told_of`, the made-up-source tests and reading `Held` and `Differences`. | 320910 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `3F42FF3CBB9DCE2A`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 7,396 tests passed

## Tool calls

- implement attempt 1: `build` 2, `test` 3, `report` 2, `plan_step` 1
- review attempt 1: `test` 1

## Session compressions

- implement attempt 1: 1

## Friction

- review finding: review attempt 1: passed with findings: "- Verdict: pass. I read the diff, the scan and the helpers it follows, and traced the uses of git and `salon` in `tests/**` against the two lists. The lists hold 26 and 13 classes, as `test_tiers_plan.md` says. I found no class that uses real git or starts the real `salon` and is missing. The `salon` list matches what SAL-PL-33d keeps: `DeskTests` is `DeskCliTests`, the page scripts are `MockPageTests` and `ChatPageTests`, and the author places the whole run in `ServeCommandTests`. I ran `RealUseTests`, `TestTierTests`, `TaskCaseTests` and `MachineCommandsRefusalTests`, and all passed. - Gap, not blocking: SAL-PL-33f is ticked as built whole, but its line also asks for the two counts before SAL-PL-33a. The D2 entry in `docs/salon/plans/test_tiers_plan.md` says they are not recorded. The task's brief allows for this ('if you cannot read it, say so in your account'), and the author said so in both the account and the document. My own file tools were also refused outside the worktree, so sending the task back would not produce the numbers. The plan's owner or the person should tell the gate SAL-PL-33g that they are missing. Someone with a shell can get them by running the scan on the tree before SAL-TK-387 was merged. - Minor, not blocking: `tests/Salon.Core.Tests/TestTierTests.cs` makes `Helpers` internal, but `RealUseTests` never calls it and follows helpers with its own loop in `Using`. `Helpers` can be private again. - Limit, not blocking: the scan in `tests/Salon.Core.Tests/RealUseTests.cs` finds only the ways of reaching git that the tests use now. It would miss a test that gets git from `Composition.Services()`, which registers `GitSourceControl` by type, or that runs `salon install` inside the test on a folder that exists, where `Installer` starts `git` itself. No test does either today: the one in-process `install` test names a missing folder, so it returns before starting git. The author's account states the general limit. - Not verified: I did not run the process tier or the whole suite, and I could not change files to watch the two list tests fail on the real tree. That they fail both ways rests on `A_class_not_listed_and_a_listed_class_that_no_longer_uses_it_are_both_told_of`, the made-up-source tests and reading `Held` and `Differences`."

## Files reported changed

- `AGENTS.md`
- `docs/salon/plans/test_tiers_plan.md`
- `tests/Salon.Core.Tests/RealUseTests.cs`
- `tests/Salon.Core.Tests/TestTierTests.cs`
- `tests/Salon.Eval.Tests/TaskCaseTests.cs`
- `tests/Salon.Host.Tests/MachineTests.cs`
- `tests/Salon.Host.Tests/ServeTests.cs`
- `tests/Salon.Host.Tests/TestHome.cs`
