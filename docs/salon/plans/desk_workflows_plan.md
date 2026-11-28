# The Desk constructs workflows

Not yet a plan of work. It records what has been decided, what the code does today and
what is open; steps are written once the open points are closed.

## Why

2026-11-28, the human, asked whether salon is set up for the Desk to build workflows
freely: "I think instead of being limited to defined workflows, the desk should be aware of
the workflow components and seek to construct them either from that set of templates, or
from scratch, depending only on the suitability to the task at hand."

## Decided

- 2026-11-28, the human, as quoted above: the Desk is told the components a workflow is
  made of, and for each task either takes a template or constructs a workflow, by what
  suits the task. This replaces "build A first, design the data model for B, treat C as an
  experiment" in design.md section 1.
- 2026-11-28, the human, asked whether the Desk may write the reviewer's role: "Yes, I think
  what each step is defined as should be these hard logic gates, i.e. build and test
  passing, human required for mergeback, etc. The Desk only assembles them, and for most
  tasks the templates should be sufficient." So what a step is belongs to salon, and the
  Desk assembles steps and does not define them. The author's reading, open to correction:
  - a role is salon's text for that kind of step, the reviewer's included; what is asked of
    the task stays in its description, which the Desk writes;
  - "from scratch" in the first decision means assembled from salon's steps with no
    template under it, not steps of the Desk's own making;
  - a template is the usual answer, and the Desk says why when it does not take one.
- 2026-11-28, the human, offered a step's write scope as one of the areas a repository
  names, not any pattern: "Yes, this scoping sounds reasonable - though refer to existing
  patterns around scope (i.e. the idea that the desk is itself a kind of scoped persistent
  agent)". So a write scope is chosen from territories a person has named, and those are
  the territories of `scopes_plan.md`, not a second list. The author's reading, open to
  correction:
  - a Desk gives a step only territory inside its own. The repository's Desk has the whole
    repository less the protected paths; a narrower scope's Desk has its own territory and
    what is named beneath it;
  - a territory may be named without a Desk of its own, so "code" and "docs" can be picked
    before any Specialist exists;
  - the built-in templates' scopes (`src/**` and `tests/**`; the `docs` paths) become the
    first named territories of salon's own repository.

## What the code shows

- **The Desk names a workflow and nothing else of it.** `propose_task` carries a name, a
  description, a workflow name, a budget, where to run and why. The names it is offered are
  the four built in and any file in `docs/salon/workflows/`, each with where it writes
  (`Desk.Standing`, `DeskRoom.Writes`).
- **A workflow is already data, and a task already carries its own.** `Workflow` is steps
  and loops; a step has an id, a kind (Author, Verify, Check, HumanGate), a role text, a
  model level, inputs, a write scope, what it verifies, the checks it runs and who its gate
  goes to. Each task folder holds the `workflow.json` it runs. The driver needs no change
  to run one that no file in the repository defines.
- **The validator holds nine rules** (`Validator.cs`): an author that writes is verified
  later; a verifier is on another model level, writes nothing, and has a Check between it
  and its author unless the author writes only under `docs/`; no write scope overlaps a
  protected path; a loop has a limit of at least 1; the last step is a gate and the user's.
- **What no rule holds today**, because only people have written workflows:
  - A role is free text. Whoever writes the workflow writes what the reviewer is told.
  - A Check step is required between author and verifier, not that it names any check, nor
    which.
  - Two model levels may be set to the same model in `salon.json`.
  - A loop's limit has no upper bound, nor has the number of steps.
  - An author may write the tests that judge it (`tests/**` is in every code template),
    against design.md section 1 rule 3.

## Proposed shape (the author's, open to the human)

- **Salon keeps a library of steps**, each with its kind and its role text fixed: the
  templates' own steps to begin with (implement, write, check, review, approve). A
  workflow names steps from it; a role is not a field the Desk can set.
- **The Desk is told the parts.** Its standing text gives the library and what the Desk
  may set on a step, the model levels and check names of this repository's `salon.json`, the
  protected paths, the validator's rules in plain words, and the templates in full as
  examples.
- **`propose_task` takes a workflow name or a workflow.** Given one inline, salon validates
  it at the call and answers with the violations, so the Desk mends it in the same turn and
  the person is never shown one that cannot run.
- **The preview shows the workflow as data**: its steps in order with kind, model level,
  write scope and checks, and its loops. One taken from a template unchanged shows the
  template's name only.
- **On approval salon writes it as the task's `workflow.json`.** Nothing is written under
  `docs/salon/workflows/`; keeping a constructed workflow under a name is the person's act.
- **The rules the Desk cannot drop are code**, added to the validator before the Desk is let
  loose: the gaps listed above, as each is decided below.

## Open

1. **May the Desk write the reviewer's role?** Answered 2026-11-28: no. See Decided.
2. **What must a Check step hold?** The human's words name "build and test passing" as a
   gate that is not the Desk's to loosen. The author's lean: a Check after an author that
   writes outside `docs/` runs every check in `salon.json`, and the Desk cannot choose
   fewer.
3. **What may the Desk set on a step?** The write scope is answered 2026-11-28: named
   territories, see Decided. Still the author's lean for the rest: which steps and in what
   order, the model level, and a loop's limit within a bound.
4. **Does the person approve the shape each time,** or only when it is not a template's?
   The decided rule is that large work is previewed; the shape is part of the preview
   either way. The question is how much of it is drawn when nothing is unusual.
5. **Is a constructed workflow that went well offered for keeping?** And who names it.
6. **Step kinds beyond the four.** Constructing from scratch is bounded by what a step can
   be. Plan steps, a gate that goes to the Desk mid-task, and spawned work (design.md
   section 10) are what a Desk would reach for first.
7. **What a routine may construct**, when routines exist
   (`desk_and_dogfooding_plan.md` section D). A scope's Desk constructs as the
   repository's does, within its territory.
9. **Where territories are written.** `scopes_plan.md` leaves open where a scope's
   definition lives. This plan needs the names and patterns before it needs the Desks, so
   that point is now first in line there.
8. **An author that writes its own tests** is allowed by every template. Left as it is, or
   closed now that workflows are no longer all written by people?
