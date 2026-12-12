# Parts split side by side share a number

Two tasks of one plan that split their parts at the same time can give their new parts
the same number. The person asked on 2026-12-12 to "note this bug, and fix it up".

On 2026-12-11, SAL-TK-325 split SAL-PL-21r.10 and SAL-TK-326 split SAL-PL-21r.11. Both
started from the same commit of `sal/pl-21`, and each called the rest it left
`[[r.12]]`. SAL-TK-325 merged first. SAL-TK-326 passed its review and then escalated:
"Part r.12 was written on both sides." It was merged by hand. The Engine rest became
SAL-PL-21r.13, in commit 9677f102 on `sal/tk-326`.

Territory: src/**, tests/**, docs/salon/concepts/**

## What is there already

Read in the code on 2026-12-12. Nothing was built or run.

- A task splits a step or part by writing the new parts into its own copy of the
  plan's document. It picks a number free in that copy only, so it cannot see a part
  that another task is adding at the same time.
- `TaskPlanChanges` (`src/Salon.Core/TaskPlanChanges.cs`), added by SAL-PL-26f, writes
  the task's ticks and splits onto the branch's document. Where a new part's number is
  already taken there by a different part, it refuses: "Part {letter} was written on
  both sides." That takes the task to the person, although nothing but the number
  conflicts.

## Steps

- [x] [[a]] {by SAL-TK-328; small} **A new part that is taken is renumbered.** Where a part that the
  task added is not in the branch's document as written, and its number is taken there
  by a different part, `TaskPlanChanges` in `src/Salon.Core/TaskPlanChanges.cs` writes
  the task's part under the next number free in the branch's document. An `after` of the
  task's document that names the old number names the new one. A part that is ticked on
  both sides, or that is changed on both sides, still escalates. A test on
  `SimulatedTestRepo` in the first tier gives two tasks that each split a part of one step,
  from one commit, into new parts of one number, and both merge without escalating.
- [x] [[b]] {after a; by SAL-TK-333; small} **The concept says so.** `docs/salon/concepts/SAL-CN-8-plan-step.md`
  says that a part's number may change when it is merged, where another task has taken
  that number.
- [x] [[c]] {after a, b; gate} **Land the renumbering.** The plan's branch builds and passes
  its tests. The person reads the test of SAL-PL-27a.
