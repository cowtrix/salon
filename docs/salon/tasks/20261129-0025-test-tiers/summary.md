---
task: 20261129-0025-test-tiers
date: 2026-11-29
stage: 0, the process by hand
description: Why the tests take twenty minutes, tests marked by tier, and a plan to put source control behind an adapter with a simulation for tests
plans: docs/salon/plans/test_tiers_plan.md
shape: one author (Fable); a verifier (Opus), read-only, once
stopped: sections A and E of the plan are built; A was verified with defects, which are mended; the mends and E have not been read. B to D are not begun
---

# Tests in tiers

## Why

The human: "Let's review the test framework for this project. It currently takes far too
long to execute". Then: "We shouldn't be testing git - we can simulate a mock environment
instead", and "that seam might be a good opportunity to create a more general
source-control adapter that has a git implementation."

## What was found

Measured at 8ebab54 on a quiet machine: the tests without the publishing ones take 19
minutes 44 seconds.

- Core and UI, 3,900 tests, take 8 seconds. The engine's 932 and the host's 343 take the rest.
- The time is process starts. A driver test starts about fifty `git` processes: 1.6 seconds
  alone, 30 seconds in the whole run, because a `git` start goes from 32 ms to 200 to 340 ms
  when 28 threads in each of two assemblies start them at once.
- Fewer threads would not mend it: the engine's tests in a row are 25 minutes.
- `salon.json` gives a task's `test` check as `dotnet test`, the slow tests included. A
  task of salon's own was running that check during the first measurement; the numbers
  here are from a second run made after it ended.

## What was built

Section A of the plan.

- One trait, `Tier`: `process`, `slow`, `live`. A test with none is in the first tier.
  `Speed=slow` and `Cost=ten seconds` are gone.
- 73 classes and 9 tests alone are marked `process`, found by the times of the clean run
  and then by the scan.
- `TestTierTests` in `Salon.Core.Tests` reads the tests' source and fails for an unmarked
  test that reaches something that starts a process or opens a socket: directly, through a
  helper type of its project, or through a member of its class.
- `CLAUDE.md` gives the three commands, and says to run the process tier before an install.
- `salon.json`'s `test` check is the first tier, written in the session with the human's
  leave. Run through `cmd` as the driver runs a check: exit 0 in 12 seconds.

The first tier: 4,219 tests in 12 seconds, all passing. The process tier: 1,093 tests in 8
minutes 25 seconds, all passing. The same tests took over 19 minutes in the first clean
run, and why is not known: a task of salon's own was still at work on the machine then,
though its tests had ended. The slow and live tiers were not run.

## What was written

`plans/test_tiers_plan.md`: the measurements, the tiers, a source-control contract in
salon's words with a git implementation and an in-memory one, one suite of tests both must
pass, a runner for checks and tools' commands behind a seam of its own, and the order the
tests move in. Three of its open points the human settled as leaned: what gates a task, who builds B to D,
and a whole-file merge in the simulation. Two stay open: where the simulation lives, and how
far the contract reaches past git.

## Verification

Opus, read-only, on section A. A1, A4 and A5 verified. A2 and A3 not:

- `ServerTests` of the MCP server opened a socket in every test and was unmarked. Marked.
- The scan missed a process started through a type in `src/`, such as the stub `claude`
  through `ClaudeCodeProvider`. The doors into salon that start one are now named in it.
- A `Tier` written above `[Fact]` was credited to the test before. A test's part now begins
  at its first attribute.
- The scan's own test checked only the helpers. It now checks what is found for a made-up
  file: direct, through a helper, through a member, in what a class shares, and marked both
  ways.

The mends have not been read by another model, so no step of A is ticked.

## Friction

- The first measurement was wrong and looked right. A task of salon's own was running the
  whole suite on the same machine, and nothing said so; it was found by listing processes
  for another reason. The clean run gave the same total, which is itself the finding: the
  suite is as slow alone as when fighting another.
- The repository moved under the work three times: a task merged and the human committed
  twice. One merge brought `ToolQueueTests`, unmarked, and the scan caught it within the
  hour it was written.
- The verifier earned its cost. It mutated a copy of the tests to see what the scan would
  miss, and found two holes the author's own run could not have shown, since everything was
  already marked.
- Marking by measured time needed a second pass by reading: a test can be fast and still
  open a socket.
