# A plan's budget, worked out from its steps

A plan's budget is guessed today, by the planner or the person, and the guesses miss.
SAL-PL-2 was approved at 1,000,000 tokens, raised twice, and used 2,248,574; SAL-PL-1 was
given 4,000,000 and used 1,219,807. This plan has the planner say how large each step is,
and salon work the budget out from that.

The human, 2026-12-02: "Regarding budget, I think this is a wider conversation and
something that we should conceivably calculate from the plan itself." Then: "I think we
could ask the planner to estimate step difficulty, and then the plan budget is the sum of
each step."

Territory: src/**, tests/**
Budget: 2,100,000

## What is there already

- A plan's budget is its `Budget:` line, or `--budget` at the approval, which is used in
  its place; one or the other is needed (`salon plan approve`, the page's Approve).
- A step's marks are `after`, `human`, `spends`, `gate`, `plan` and `dropped`
  (`Plans.Marks`). There is no mark of size.
- Each task's summary gives its workflow and the tokens it used. Of 79 `reviewed` tasks of
  this repository, a quarter used 228,000 or less, half 544,000, three quarters 1,540,000.
- A plan's summary gives what its tasks and its owner's turns used. The owner's turns
  were about a seventh of SAL-PL-1's and a sixth of SAL-PL-2's.
- Machine claims are measured the same way: the largest of the last five runs of a kind,
  and a quarter more (`ClaimEstimate`).

## Decided

- 2026-12-02, the human: the budget is worked out from the plan, as the sum of each
  step's.
- 2026-12-02, the human, of how a step's size is written: three sizes, `small`, `large`,
  and none written for the size between.
- Until this plan lands, the planner writes the budget it reckons under "The author's
  choices", with how it reckoned it, and does not ask (SAL-PL-7).
- 2026-12-03, the human, of how a size becomes tokens: until there are sized tasks,
  `small` is the quarter of the tokens the repository's past `reviewed` tasks used, a
  step with no size the half, and `large` the three quarters.
- 2026-12-03, the human: once a size has 10 tasks of plans that carried it, its figure
  is the three quarters of the last 10, and a quarter more. A size with fewer keeps the
  figure above.
- 2026-12-03, the human: the owner's share is a sixth of what the steps sum to.
- 2026-12-03, the human: a `Budget:` line in the document, and `--budget` at the
  approval, are used in place of the sum. The sum is said beside either.

## The author's choices

- The budget, reckoned as this plan would: a, d and e small, b and c medium, 1,772,000,
  and a sixth more for the owner.

## Steps

- [x] [[a]] {by SAL-TK-121} A step has a size. `small` and `large` are marks of a step that a task does;
  `Plans.Read` reads them, and the check refuses one on a gate, a `human`, `plan` or
  dropped step, or a part, and both on one step. Tests.
- [x] [[b]] {after a; by SAL-TK-122} Salon works out a plan's budget. Given the plan and the
  repository's past tasks, a figure for each size, as decided above, summed over the
  steps a task does, and the owner's share added; with how each figure was reached.
  Tests over made-up tasks.
- [x] [[c]] {after b; by SAL-TK-125} The approval uses it. `salon plan approve` and the page's Approve
  take the worked-out budget where neither `--budget` nor the document gives one, and
  say it and how it was reached, beside the one used where one is given; `salon plan
  check` says it for a plan not approved.
  Tests.
- [x] [[d]] {after a; by SAL-TK-123} The planner sizes its steps. `plan.md` tells it to mark a step
  `small` or `large` against the others, and to write no budget; `review-plan.md` makes
  a finding of a step whose size its text does not bear out. Tests in `PlanWorkflowTests`.
- [x] [[e]] {after b; by SAL-TK-126} A plan's summary gives each step's size beside what its task used.
  Tests.
- [ ] [[f]] {after c, d, e; gate} What the plan built lands.
