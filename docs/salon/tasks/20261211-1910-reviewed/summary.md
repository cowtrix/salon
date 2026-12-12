---
task: 20261211-1910-reviewed
address: SAL-TK-315
workflow: reviewed
steps: SAL-PL-21v
stopped: reviewed
started: 2026-12-11T08:11:01Z
ended: 2026-12-11T08:19:30Z
branch: sal/tk-315
base: 10e2607705aee0be8ffe9c352b9b66244ae3375b
tokens: 210734
by-model: claude-opus-5-5=52032, claude-sonnet-5-5=106670
budget: 0
---

# Task 20261211-1910-reviewed

## Task

> Plan SAL-PL-21 (docs/salon/plans/SAL-PL-21-tests-that-earn-their-place.md) moved the tests that need git only as a fixture onto the simulated repository; those still on real git (`TestRepo`) are each to say why. Read the plan's part "The author's choices" (on "says why"). The moves (SAL-PL-21j, k, m) and the host page's shared fixture (u) are merged.
>
> Do:
> 1. In tests/Salon.Core.Tests, give TestTierTests a new test that fails where a class or test using `TestRepo`, outside tests/Salon.Core.Tests/SourceControl, has no comment directly above its `process` mark. Use the scan's existing way of finding files, classes and marks. Consider the ways TestRepo is reached: `new TestRepo(`, a fixture class that holds one (including a shared xunit fixture such as the one in tests/Salon.Host.Tests/HostTests.cs), and helpers or derived forms the scan already knows; SimulatedTestRepo must not count as TestRepo. The new test checks that it found files and uses of TestRepo, so that a scan that finds nothing fails.
> 2. Add a made-up source (as the scan's other self-checks do) showing the new test can fail: a use of TestRepo with a `process` mark and no comment is reported, and one with a comment is not.
> 3. Every class or test under tests/ that the new test finds without a comment is given one directly above its `process` mark that says why git is started there; read the test so the reason is true. Do not move tests off git here.
> Do not weaken or change what the existing TestTierTests hold. Leave src/, tests/Salon.Eval.Tests included only if the scan finds something there (then add the comment only).
>
> Done when `build` and `test` pass, every `process` class whose code (not only comments) you changed has been run through the `test` tool's selection, and your last message names the classes given a comment and reports counts before and after by tier as "How a deletion is checked" asks.
>
> The step's line, as the user approved it: **Hold the reason for starting git.** `TestTierTests` in `tests/Salon.Core.Tests` gains a test that fails where a class or test using `TestRepo`, outside `tests/Salon.Core.Tests/SourceControl`, has no comment above its `process` mark, with a made-up source showing that the new test can fail. A class or test under `tests/` that the new test finds without a comment is given one that says why git is started.
>
> This is step SAL-PL-21v of the plan in docs/salon/plans/SAL-PL-21-tests-that-earn-their-place.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: `TestTierTests` now fails where a `process`-marked class or test uses `TestRepo` without a comment directly above the mark. `build` passes, and all 6 `TestTierTests` tests pass. I've ticked step v.  **Classes given a comment: none.** Every use the scan finds already had one from the earlier moves, so `tests/Salon.Core.Tests/TestTierTests.cs` is the only code changed. I changed no `process` class, so I ran none. I listed what the scan finds and it covers classes that make a `TestRepo` themselves or reach one through a helper such as `LaunchRepo`.  **What was added** - `A_process_class_or_test_on_TestRepo_says_why_above_its_mark` runs over the real tests, skips `Salon.Core.Tests/SourceControl`, and fails if it finds no files or no uses. - `The_scan_finds_a_process_mark_on_TestRepo_with_no_comment_above_it` uses a made-up source. It reports uses with no comment, accepts uses with one, and ignores `SimulatedTestRepo`. - To share the existing way of cutting classes and following helpers, I moved that logic into two small functions. The four older tests assert what they did before.  **Limits of the scan** - It checks that a comment is there, not that it is true. A `///` summary counts. - It reads text, as the old scan does. A helper written after a class's last test is read as part of that test, so it can ask for a comment that isn't needed. - It catches `new TestRepo(` and `TestRepo x = new()`, but not a bare `new()` passed to something such as a list's `Add`.  **Counts, before → after**, from searching the source (contract tests counted in both tiers they run in):  \| Tier \| `[Fact]` \| `[Theory]` \| `[InlineData]` rows \| \|---\|---\|---\|---\| \| first \| 3851 → 3853 \| 552 → 552 \| 2134 → 2134 \| \| `process` \| 655 → 655 \| 73 → 73 \| 227 → 227 \| \| `slow` \| 21 → 21 \| 2 → 2 \| 4 → 4 \| \| `live` \| 2 → 2 \| 1 → 1 \| 2 → 2 \|  No test was removed, merged or moved. I didn't take the first tier's total from the `test` tool, because this step was told not to run the whole suite; salon's `check` step runs it. | 106670 | 6c7fc573 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | passed: - No defects found. `A_process_class_or_test_on_TestRepo_says_why_above_its_mark` (tests/Salon.Core.Tests/TestTierTests.cs:148) reuses the scan's existing pieces: `TestProjects`, `Split`, `TestAttribute` and `MemberDeclaration`, and the closure over helpers and members, now pulled out into `Parts` and `Helpers`. It finds TestRepo three ways: `new TestRepo(` (with or without a namespace), a target-typed `TestRepo x = new()` or property, and helper types or fixtures that make one. That covers `LaunchRepo` and `HostTests.Served`, which is nested and so caught in HostTests' own body. `SimulatedTestRepo` and calls to TestRepo's static members do not match. The test excludes Salon.Core.Tests/SourceControl/ and asserts that both the files and the uses it found are not empty. - The made-up source in `The_scan_finds_a_process_mark_on_TestRepo_with_no_comment_above_it` covers both outcomes. Reported: a bare class mark, a fixture reached through IClassFixture, a test reached through a private helper, and a mark below [Fact]. Not reported: commented marks at class and test level. SimulatedTestRepo is left out of both lists. The existing self-check of `Unmarked` still holds unchanged after the refactor, and all 6 TestTierTests pass (run here). - No test files were given comments. I checked every `process` mark under tests/ by hand. Each class or test that reaches TestRepo already has a comment directly above its mark. The uncommented process classes (ResourceQueueTests, StalledTaskTests, StepMarkTests, ToolProcessTests, InstallSourceTests, LauncherTests, the Scripts classes and others) do not use TestRepo. InstallTests uses TestRepo but is in the `slow` tier. So the step had nothing to add, and the tick on SAL-PL-21v is right. - Minor, not blocking: for several Engine classes (GitSourceControlTests, MergeSafetyTests, ReviewFixTests, SimulatedVersusGitTests) the line directly above the mark is the closing `/// </summary>` of a doc comment, and the scan counts that as the comment. The task only asks for a comment directly above the mark, so this meets it. The summaries themselves were not reworded and were not in scope. - I could not check this: the counts by tier before and after, which the author's last message was asked to report, are not in the diff. Since no test moved tier, the only change should be two more first-tier tests in Salon.Core.Tests. | 104064 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `2BDECB6EA5400FF8`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 7,924 tests passed

## Tool calls

- implement attempt 1: `test` 5, `report` 1, `build` 1, `plan_step` 1
- review attempt 1: `test` 1

## Friction

- review finding: review attempt 1: passed with findings: "- No defects found. `A_process_class_or_test_on_TestRepo_says_why_above_its_mark` (tests/Salon.Core.Tests/TestTierTests.cs:148) reuses the scan's existing pieces: `TestProjects`, `Split`, `TestAttribute` and `MemberDeclaration`, and the closure over helpers and members, now pulled out into `Parts` and `Helpers`. It finds TestRepo three ways: `new TestRepo(` (with or without a namespace), a target-typed `TestRepo x = new()` or property, and helper types or fixtures that make one. That covers `LaunchRepo` and `HostTests.Served`, which is nested and so caught in HostTests' own body. `SimulatedTestRepo` and calls to TestRepo's static members do not match. The test excludes Salon.Core.Tests/SourceControl/ and asserts that both the files and the uses it found are not empty. - The made-up source in `The_scan_finds_a_process_mark_on_TestRepo_with_no_comment_above_it` covers both outcomes. Reported: a bare class mark, a fixture reached through IClassFixture, a test reached through a private helper, and a mark below [Fact]. Not reported: commented marks at class and test level. SimulatedTestRepo is left out of both lists. The existing self-check of `Unmarked` still holds unchanged after the refactor, and all 6 TestTierTests pass (run here). - No test files were given comments. I checked every `process` mark under tests/ by hand. Each class or test that reaches TestRepo already has a comment directly above its mark. The uncommented process classes (ResourceQueueTests, StalledTaskTests, StepMarkTests, ToolProcessTests, InstallSourceTests, LauncherTests, the Scripts classes and others) do not use TestRepo. InstallTests uses TestRepo but is in the `slow` tier. So the step had nothing to add, and the tick on SAL-PL-21v is right. - Minor, not blocking: for several Engine classes (GitSourceControlTests, MergeSafetyTests, ReviewFixTests, SimulatedVersusGitTests) the line directly above the mark is the closing `/// </summary>` of a doc comment, and the scan counts that as the comment. The task only asks for a comment directly above the mark, so this meets it. The summaries themselves were not reworded and were not in scope. - I could not check this: the counts by tier before and after, which the author's last message was asked to report, are not in the diff. Since no test moved tier, the only change should be two more first-tier tests in Salon.Core.Tests."

## Files reported changed

- `tests/Salon.Core.Tests/TestTierTests.cs`
