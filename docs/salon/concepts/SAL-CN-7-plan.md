# SAL-CN-7 Plan

Kind `CN`: a project term with an agreed meaning.

## Definition

A **plan** with an address is a document of steps that salon carries out by itself once the
user approves it: on a branch of its own (SAL-CN-9), within the territory and budget it names.
A plan written without an address, `<feature>_plan.md`, is followed by hand.

## The plan's document

A plan with an address is `docs/salon/plans/SAL-PL-1-<name>.md`, and a step of it is
`SAL-PL-1a`. A step is one line, `- [ ] [[a]] {after b, SAL-PL-2c; human} text`, its label in
`[[ ]]` and its marks in `{ }`, which are `after`, `human`, `spends`, `gate`, `plan`, `dropped`,
`small` and `large`. `small` and `large` give the size of a step that a task does; a step with
neither is the size between. The plan's check refuses a size on a gate, a `human`, `plan` or
`dropped` step or a part, and both sizes on one step. A step may be split into parts, written beneath it one level only:
`  - [x] [[c.1]] {by SAL-TK-7} text`, a part being `SAL-PL-1c.1`. Together the parts say what
the step said; the step's own line stays as approved, and it is ticked with its last part. `by` names the task that ticked a box, and only
salon writes it. The document names what the plan asks for in lines of their own, outside any
step: `Territory: src/**, tests/**`, the paths its tasks may write, and `Budget: 2,000,000`, in
tokens. A plan that names no territory is not approved, and `salon plan check` says so;
`--budget` at the approval is used in place of the document's, and one or the other is needed.
Approving the plan as committed is the grant, and the approval prints the territory. An
approved change of territory is written into that line. An approved plan has a branch,
`sal/pl-1`, and a log in `docs/salon/plan-runs/SAL-PL-1/`, which git ignores.

## Finished

A plan whose every step and part is ticked or `dropped` is finished. `salon plan finish
<address>...` moves its document to `docs/salon/plans/done/`, with its name kept, in one
commit on the repository's branch, and salon still reads it there. The command moves none
of the plans named where one has no document in `docs/salon/plans/`, has a step left or
changes not committed, or is approved and has a task under way, a change or a landing
waiting, or work on its branch not yet landed.

A plan in `done/` never waits for approval, whether or not it was ever run. The page and
`salon plan check` do not show it as one to approve, `salon plan approve` refuses it, and no
task builds or rewrites it.

## Declined and ended

`salon plan decline SAL-PL-1` ends an approved plan. Its branch is kept and tagged where it
stood, `salon/declined/sal/pl-1`, and what it had landed stays landed. Nothing of the plan
starts, is taken in or lands after that, a task of it whose review passes later is not
merged, and the plan cannot be approved again. The command then ends each task of the plan
that is running or waits, as `salon abandon` does; one it could not end is named, and
declining again ends it. Every other approved plan with a step after something the
declined plan had not landed has those steps recorded in its log as never to be met, which
`salon plan show` says; the steps wait, and the rest of that plan goes on.
`plans/done/plan_execution_plan.md` has what is
decided and, in its steps, what is built.

A plan that ends has a summary, `docs/salon/plan-runs/SAL-PL-1/summary.md`, written from
the plan's log: each step and the tasks that did it, the landings and changes and what was
decided, what went above the owner, the budget used, and under Friction what got in the
way. A plan's last landing carries it in a commit of its own, so it reaches the
repository's branch with the landing. A declined plan's is written by `salon plan decline`
when it leaves no task of the plan under way, in a commit on the plan's branch, above the
tag; where that branch is checked out it is written into the plan's folder and not
committed. A plan declined after it finished keeps the summary it has.
