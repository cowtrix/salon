---
plan: SAL-PL-7
outcome: finished
approved: 2026-12-02T12:52:58Z
ended: 2026-12-03T00:44:02Z
branch: sal/pl-7
into: main
base: 7c3a39c06f295d49ae4391e79a1bf678747e82f1
tokens: 1228714
budget: 3000000
---

# Plan SAL-PL-7

Finished: its last gate, e, landed in main.

## Steps

- **a** The planner asks what is worth asking. `plan.md`, `questions.md` and `review-plan.md` say what "The words of the planner" gives, word for word, and nothing of theirs that it replaces. Tests in `PlanWorkflowTests` find each.
  SAL-TK-111: merged.
- **b** A question shows the task as waiting on the person as soon as it is put. A task whose running step has a question open that blocks is shown on the page and in the Desk's status as waiting on the person, and stops being so when it is answered or the step ends. Tests in `Salon.Core.Tests` and `Salon.UI.Tests`.
  SAL-TK-112: merged.
- **c** A planning task may rewrite a plan not yet approved. `salon task plan --rewrites SAL-PL-4 <description>`, and `rewrites` of `propose_task`, give the task that plan's address and mint none; the planner is told the plan is there to be rewritten in place. Refused, with the reason: a workflow other than `plan`, an address that is no plan of the repository, an approved plan, and a plan that another unfinished task writes, rewrites or builds a step of. The plan's check, run on what the task writes, refuses a rewrite that changes, removes or re-letters a ticked step. Tests cover each.
  SAL-TK-113: merged.
- **d** An answer is dated where it was given. An answer, a withdrawal and the person's other words carry the date of the machine that recorded them, and the planner's prompt gives that date. Tests with an offset that moves the day.
  SAL-TK-114: merged.
- **e** What the plan built lands.
  Landed 2026-12-03T00:44:02Z.
- **f** A real Desk is asked for something not yet planned, proposes a `plan` task, the planner asks, the person answers on the page, and the plan that reaches the gate passes `salon plan check` and is approved from the page.
  Not done.

## Mends

- SAL-TK-115: ended unmerged. It was declined.

## Landings

- 2026-12-03T00:24:42Z gate e: approved by cowtrix.
- 2026-12-03T00:44:02Z gate e: landed.

## Escalations

- Task `SAL-TK-115` (Mend plan 7's slow process check): escalated. It stopped at step `implement`, which gave as its reason: "Cannot be done as asked: No cause of the 60-minute `process` check found in this step's time, so no files changed. This does not show the check will now pass, or that the plan's code is clear. Ran (process tier, Salon.Engine.Tests), both passed: LimitDrivingTests, 14 tests, 33 s (call 55 s); Check…" It changed no files. It used 64129 tokens. Its agent said the work cannot be done as asked. You may write its brief again: give `retry_task` the new brief as `note`, at most 8000 characters, and the task runs again with it.
  It went as far as the user.
  The plan's owner passed it up, saying: "Plan 7's landing check `process` was stopped at 60 min on sal/pl-7 (a4215f2eb2b5), no failed test shown. I sent a mend, then one narrowed retry. Attempt 1 hit the 30-min step limit; attempt 2 found no cause, changed nothing (LimitDrivingTests passed, 14 tests, 33 s). Cause unknown. Needs someone to run the whole process tier outside a step's limits, timing each class, or to rerun the check on a quiet machine or change its limit."
  The Desk passed it up, saying: "Don't retry: a step can't run the whole tier. PL-6 hit the same limit, so suspect a shared cause (slow tier, load, or code on main). On a quiet machine: git worktree add --detach ..\salon-pl7 sal/pl-7, then there: dotnet test -m:1 --filter 'Tier=process' --blame-hang --blame-hang-timeout 5m --logger 'console;verbosity=normal'. If it just runs long, set checkTimeoutMinutes to 120 in docs/salon/salon.json and commit on main."
- The landing's check `process` failed on the plan's branch at a4215f2eb2b5. No gate is shown until the branch has moved and the checks pass. If a change to the plan's files would mend it, call `mend` with what the mend's task is to be told. You may do that only so often.
  It went as far as the user.
  The plan's owner ended its turn with nothing done about it and nothing said of it, so it went up by itself.
  The Desk passed it up, saying: "Same failure as SAL-TK-115: `process` was stopped at 60 min at a4215f2eb2b5. No new mend: the first found no cause. SAL-PL-6 hit it too, so suspect a shared cause (slow tier, load, or main). Run the whole tier on a quiet machine with --blame-hang, or set 'checkTimeoutMinutes': 120 in docs/salon/salon.json and commit on main, which should rerun both plans' checks."

## Budget

1,228,714 of 3,000,000 tokens used: 717,254 by its tasks, 511,460 by its owner's turns.
- Approved with 3,000,000 by cowtrix.

## Friction

- The check 'process' failed for the landing at gate e.
- Task SAL-TK-115 ended unmerged.
