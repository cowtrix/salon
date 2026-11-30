# A change to an approved plan is put to the user

Step P3 of `plans/plan_execution_plan.md`, and with it the rest of L4 and O4. Built by
hand.

## What was asked

"Let's do P3" (the human, 2026-11-30). P3: "A change to an approved plan is put to the
user as its difference from what was approved, after the plan's check has passed on it: a
step added, dropped or reworded, what a step comes after, a gate, the territory, the
budget. On approval salon writes it into the plan's document on the plan's branch. While
it waits, the steps it touches do not start and the rest run. A change to a ticked step is
refused. Which steps share a task needs no approval."

## What was built

- `propose_change`, the owner's tool: step lines, a line for the user, and where they
  change, the territory and tokens to add. Salon runs the plan's check on what it would
  leave. The server records it in the plan's log as waiting.
- `salon plan show` gives the change's number, the owner's line and its difference from
  what was approved. `salon plan change <address> approve <number>` writes it into the
  plan's document in a commit on the plan's branch and records the steps, territory and
  budget as approved from then; `reject <number> [--reason <text>]` leaves the plan as it
  was. The owner is told which.
- While a change waits the steps it alters do not start, a gate it alters is not shown,
  and the rest go on.
- After a rejected landing the owner may propose changed steps or the same again, and
  approving that ends the rejection: the tasks of the rejected stretch no longer hold
  their steps, which start again.
- P3, L4 and O4 are ticked.

## Checks

- `dotnet build`: clean.
- First tier: 5,408 passed, none failed. The tool server's own tests: 21 passed.
- Process tier: not run, as for the six slices before this. It is to be run before
  installing.
- Verifier (a different model, read-only): L4's new part and O4 verified at the first
  reading; P3 refused, then verified.

## What the verifier found

- First reading, seven faults. A change approved after the plan's last gate had landed
  started work that could never land. An approval cut off between writing the document
  and recording it could not be made again. A done step could not be named to place a new
  one. The difference was taken against the branch's document and not against what was
  approved. A step's continuation lines were cut where the plan's reader does not cut
  them. A new step given first could be written after the last gate. Approving a change
  withdrew a landing though nothing had moved. Two sentences of `CLAUDE.md` were untrue.
  All mended.
- Second reading: verified. One doubt left: a change proposed at a gate ends an approval
  of that gate's landing, which could hide a merge of it cut off part-way; the server's
  look comes before it handles a proposal, so it is not thought reachable.

## Friction

- The first build reused a field of the owner's ask, the task it comes after, to carry
  the territory. The server took it for a task that had ended and refused every proposal
  with a territory. A test with a territory found it at once; the field has its own name
  now.
- L6's note hoped this step would make an escalation of a step dropped that another plan
  needs. It does not, and the plan says so.
- Seven slices are now committed without the process tier.
