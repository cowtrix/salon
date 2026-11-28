---
task: 20261129-0203-docs
address: SAL-TK-28
workflow: docs
stopped: escalated
started: 2026-11-28T15:03:06Z
ended: 2026-11-28T15:05:32Z
branch: sal/tk-28
base: 0ccc50c6c90c6cd470e4995bf65f1723a9ed3573
tokens: 91739
budget: 0
---

# Task 20261129-0203-docs

## Task

> Verify the built steps of docs/salon/plans/test_tiers_plan.md against the code and tick those that are done. Documentation only. You may write only under docs/salon/concepts/, docs/salon/plans/, docs/salon/design.md and docs/salon/README.md. Edit only docs/salon/plans/test_tiers_plan.md. You cannot edit CLAUDE.md or salon.json, and you cannot run tests, so you verify by reading.
>
> The rule (docs/salon/README.md, "Plans"): a step is ticked only after someone other than its author has verified it against the code. You are that someone. The plan says section A was built and measured, that a reader of another model found four defects which were mended and the mends were not read, that E1 and E2 were written and not read, and that nothing is ticked. Read the code and the tests for each step below and tick it only if the code does what the step says. Where a step is only partly done, or done differently, do not tick it: say under it exactly what differs. Name the file, and where it helps the test, that shows each tick.
>
> - A1. `Tier` replaces `Speed`: `slow` on the three publishing classes, `live` on `LiveTests`; `Cost=ten seconds` is gone. Search tests/ for `Trait("Speed"`, `Trait("Cost"` and `Trait("Tier"` and check the three publishing classes (the ones that publish a build: search tests/ for the classes the plan's earlier text called slow) and LiveTests.
> - A2. Every test class that starts a process or makes a `TestRepo` is marked `Tier=process`, and the 9 tests alone in classes otherwise untiered are marked on the test. Check by reading the classes: a class that uses `TestRepo`, `Process.Start`, `new ProcessStartInfo`, `new Driver`, `HostApp.Build`, `TestHome.Serve` or `HeldTask` and has no tier is a failure of this step. Report any you find by name.
> - A3. The scanning test, tests/Salon.Core.Tests/TestTierTests.cs: an unmarked class that reaches `Process`, `TestRepo`, `TestHome.Serve` or `HeldTask` fails it. Read it and check it does what A3 says (including helper types or members the class reaches), and that it would fail for an offender, by reading its logic.
> - A4. The first tier runs in under 30 seconds, measured. You cannot measure: do NOT tick A4. Say that the figures in the step (12 seconds, 4,219 tests, and 8 minutes 25 seconds for the process tier) are the plan's own, from the session, not re-measured by a reader, and say what must be run to confirm: `dotnet test --filter "Tier!=process&Tier!=slow&Tier!=live"` and the process tier by hand. Where the plan's Status or the step says "the same tests took over 19 minutes in the run this plan opens with; why is not known", leave that as it is.
> - A5. `CLAUDE.md` gives the three commands in place of `--filter "Speed!=slow"`. Read CLAUDE.md and check the three commands match the plan's "Tiers" section and that no `Speed!=slow` remains in CLAUDE.md, docs/salon/ (other than finished plans and task summaries, which are left as they were) or in any project file or script (search the repository outside bin and obj).
> - E1. `docs/salon/salon.json`'s `test` check is the first tier, with the tool's `selected` form as before. Read the file. Check that `selected` still selects within the whole suite rather than only the first tier (a selected test of any tier can be run by an agent), and say so in the step. The "exit 0 in 12 seconds" claim is a measurement: leave it as the plan's own and do not claim you verified it; tick E1 for what the file says.
> - E2. `CLAUDE.md` says to run the process tier before `salon install`. Read it and tick if it does, and says how.
>
> Also correct the plan's header paragraph ("Status: opened 2026-11-29 ...") to say what is now true: which steps a reader has verified against the code, and which are not (A4's measurement, B to D not begun). Do not change anything else: the Why measurements, Decided, the shape, B to D, and the Open points stay as they are. Use "the user", not "the person" or "the human", in text you add; leave existing quotations as they are.
>
> Done when the plan's ticks and header are true of the code, every tick is one you verified, and your summary lists each step ticked, each not ticked with the reason (including A4 and anything partly done), and each statement in the plan you found wrong.

## Steps

| Step | Attempt | Model | Result | Tokens | Commit |
|---|---|---|---|---|---|
| write | 1 | claude-sonnet-5-5 | failed: The work this step describes is not in this worktree, so there is nothing to verify or tick. docs/salon/plans/test_tiers_plan.md does not exist (no file matching *tier* anywhere, and no plans/done copy). tests/ has no Trait("Tier", ...) anywhere and no tests/Salon.Core.Tests/TestTierTests.cs. It still has the old markers: Trait("Speed","slow") on InstallSourceTests, InstallTests and PublishedBuildTests, and Trait("Cost","ten seconds") in ConversationHostChecksTests.cs:137. CLAUDE.md still gives `--filter "Speed!=slow"`, and has no instruction to run a process tier before `salon install`. Section A and E1/E2 of the plan have not reached this checkout. To proceed, the branch carrying the test-tiers plan and its code changes (A1-A5, E1, E2) needs to be merged into the base this task starts from, or the task needs to point at the right branch or commit. | 91739 (79925 cached) |  |

## Escalations

- write: Cannot be done as asked: The work this step describes is not in this worktree, so there is nothing to verify or tick. docs/salon/plans/test_tiers_plan.md does not exist (no file matching *tier* anywhere, and no plans/done copy). tests/ has no Trait("Tier", ...) anywhere and no tests/Salon.Core.Tests/TestTierTests.cs. It still has the old markers: Trait("Speed","slow") on InstallSourceTests, InstallTests and PublishedBuildTests, and Trait("Cost","ten seconds") in ConversationHostChecksTests.cs:137. CLAUDE.md still gives `--filter "Speed!=slow"`, and has no instruction to run a process tier before `salon install`. Section A and E1/E2 of the plan have not reached this checkout. To proceed, the branch carrying the test-tiers plan and its code changes (A1-A5, E1, E2) needs to be merged into the base this task starts from, or the task needs to point at the right branch or commit.

## What the human did

- declined the task
