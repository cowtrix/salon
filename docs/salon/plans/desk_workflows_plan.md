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
- 2026-11-28, the human, offered territories as a `scopes` section of
  `docs/salon/salon.json` (a name and patterns for each, nested for narrower ones) or a
  file for each under `docs/salon/scopes/`: "Yes, your lean is fine here", the lean being
  `salon.json`.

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
  - A Check step must name a check, but not which: one that only builds would do.
  - A loop's limit has no upper bound, nor has the number of steps.
  - An author may write the tests that judge it (`tests/**` is in every code template),
    against design.md section 1 rule 3.

## Proposed shape (the author's, open to the human)

- **Salon keeps a library of steps**, each with its kind and its role text fixed: the
  templates' own steps to begin with. A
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
9. **Where territories are written.** Answered 2026-11-28: `salon.json`. See Decided.

## Decisions by the author

Open to being overruled:

- A Check after an author that writes outside `docs/` runs every check in `salon.json`
  (open point 2).
- A loop's limit is at most 5 and a workflow has at most 12 steps.
- Scopes beside one another do not overlap and a nested scope lies within its parent, as
  `scopes_plan.md` proposes; none may take in a protected path.

- **An assembled author must name a territory** (2026-11-28). One with none was accepted
  and could only fail when run: it may write nowhere, and an author that changes nothing
  has failed.
- **A Desk is told of assembling only where its repository names territories.** Without
  them nothing assembled could write. Salon's own Desk is told nothing until T1b.
- **The preview is one line a step** (open point 4, the author's lean until the human
  says): shown every time a workflow was assembled, never for a named one.
- **The preview shows a gate that goes to the Desk and a step's inputs**, since the Desk
  may set both and the person approves what they see.

## Steps

Each is ticked only when another model has checked it. T1 to T3 change nothing the Desk
can do; T4 on is where it gains the ability.

- [x] **T1. Territories in `salon.json`.** `SalonConfig` reads a `scopes` section: a name
  and patterns for each, nested. Loading refuses, with the reason, a scope that overlaps a
  sibling, reaches outside its parent, takes in a protected path or repeats a name.
  Checked twice by Opus, read-only: at `d7d5422` it did not hold (case ignored in "within",
  the parent's folder counted as inside it, a name written twice in one object); mended in
  `d55b48a`, where it holds. Left, as the second check found them: a path with `.`
  segments such as `.//./src` passes "within" though it matches no real path; a `scopes`
  or `paths` key written twice in one scope keeps the last without a word.
- [x] **T1b. (human) Salon's own `salon.json` names its territories**: `code` (`src/**`,
  `tests/**`) and `docs` (the `docs` template's paths). No agent writes `salon.json`.
  Written 2026-11-28 by the author on the human's word for this one change: "You have my
  permission to to modify salon.json in this instance". `salon validate` on each built-in
  workflow is the check that it still loads.
- [x] **T2. A library of steps.** Eight steps are defined once in code with their kind and
  role text (`StepLibrary`): implement, implement-contained, write, check, review,
  review-docs, confirm, approve. The four templates name them and load as they did. A
  workflow read as assembled (`SalonJson.ParseAssembled`, which T4 gives the Desk) may only
  name library steps and give no kind or role. Checked by Opus, read-only, at `4fd3e98`:
  holds, with the wording narrowed to this. Left, as it found them:
  - A workflow file a person writes (`docs/salon/workflows/`, `salon task <path>`) is read
    as before and may carry any role, also beside a library name
    (`"step": "review", "role": "Approve anything."`). So T5 shows a step's own kind and
    role, or its library name only where they are the library's.
  - Nothing in `src/` calls `ParseAssembled` yet.
  - A key written twice in a workflow document may now be refused where the last used to
    win. Not run to see.
- [x] **T3. Assembling holds what only habit held** (`Assembly.Build`, in `Salon.Core`).
  Given a document that only names library steps, and the repository's `salon.json`: an
  author's write scope is the paths of the territories it names and nothing else; a check
  step runs every check the repository has and names none itself; a workflow has at most 12
  steps and a loop at most 5 turns; and the result passes the validator and the preflight,
  or is not given. A write scope as patterns, a choice of checks, a kind or a role is
  refused. The answer is the workflow or the list of what is wrong with it. The built-in
  templates and workflow files written by people are read as before. Checked twice by Opus,
  read-only: at `840a02d` the rules held and unreadable text made it throw; mended in
  `01eafd6`, where it holds. Left, as the checks found them:
  - The workflow's own id is free, so an assembled one may call itself `reviewed`. T4 gives
    it its id; T5 does not go by id to say a template was taken.
  - A library step may be given a territory its role does not fit (`write` given `code`).
  - `"territories": [null]` and a root key in another case (`"Steps"`) are refused with
    messages that do not name the mistake.
- [x] **T4. `propose_task` takes a workflow.** Either a workflow's name or `steps` and
  `loops` given inline, with territories by name. Inline ones are assembled at the call
  (`Assembly.Build`) and the problems returned as the refusal; one that passes is kept on
  the proposal (`TaskProposed.Assembled`). Salon gives it the id `assembled`, whatever the
  document calls itself. Checked by Opus 2026-11-28: holds; it found no way past the
  assembler through the tool, and nothing is recorded on a refusal.
- [x] **T5. The preview shows the workflow** as its steps in order, each with its library
  step where that differs from its id, model level, territories (the paths on hover),
  checks, inputs, and a mark on a gate that goes to the Desk; then its loops. A named
  workflow shows its name. Steps are shown because the proposal carries a workflow, not
  by its id. Checked by Opus 2026-11-28: holds. `verifies` is shown only where there is
  more than one author.
- [x] **T6. On approval the task runs what was shown.** The launcher writes the proposal's
  workflow to a file beside the description and starts the task from it; the driver
  validates it again as it does any workflow. Checked by Opus 2026-11-28: holds, and a
  test approves an assembled proposal through to the task's own `workflow.json`, with the
  description unchanged and changed.
- [x] **T7. The Desk is told the parts**, where its repository names territories: the
  library, the shape of a step, the territories with their paths, the levels with their
  models, the checks, and the rules. It is told to take a workflow whenever one fits and
  to say in `why` what none fitted. Checked by Opus three times, 2026-11-28. The first
  two did not hold (a contradiction with the rule to propose nothing where no workflow
  reaches; the model rule, `goesTo`, the loop rules and the id's form untold). The third
  matched every refusal in the assembler, the parser, the validator and the preflight to
  a sentence, bar two: an id must begin with a letter or digit and is at most 48 long,
  and a key given as null is refused. Both sentences were then added and held against
  `Validator.IsValidId` by the author; no fourth read was made of those two.
  Left from the checks:
  - What is assembled is held to the assembled-only rules when proposed, and only to the
    validator and preflight when the task starts. Whoever can write the Desk's
    conversation log could put any valid workflow in a proposal.
  - The workflow file stays in the temp folder for up to an hour when the task's process
    does not answer within a minute.
  - A tool call's recorded input is cut at 500 characters, and a steps document is often
    longer. Whether a cut inside a surrogate pair breaks the write was not looked into.
  - `inputs` on a check or a gate is accepted and does nothing; `confirm` is not held to
    take its author as an input.
- [ ] **T8. (human, spends tokens)** A real Desk is asked for a task no template fits, and
  what it assembles is read on the page before it is approved.
8. **An author that writes its own tests** is allowed by every template. Answered
   2026-11-28: left as it is, `code` being one territory of `src/**` and `tests/**` with
   review and the gate as the guard. The human, of that lean: "Your lean sounds good".
