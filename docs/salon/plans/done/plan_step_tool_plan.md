# A task keeps its plan in step with its code

A task that builds a step of a plan changes the plan in the same work: it ticks what it
built, and where it built only part of a step, it splits the step into parts and ticks
those it built. It does this through a tool, not by writing the plan's file.

## Why

The human, 2026-12-02, after SAL-TK-104 built F2c of the ideation plan for tasks but not
for proposals, and the Desk had told it "Do not edit the plan document: the tick is made
apart from this task": "The code and the plan must change in lockstep." Then: "we perhaps
want a "plan" tool which allows for scoped editing of a set of relevant plans points, not
just full blown io editing [...] but it doesn't have general plan editing rights." And:
"We don't want to allow the agent to chuck on a bunch of sibling top level tasks. Rather,
it can recognise the split nature of the parent task and express a section of that parent
task as a sub task." On a note such as "Built 2026-12-02 as SAL-TK-104": "this is state
information about the plan, not planning itself."

## What the code shows

- `Plans.Read` (`src/Salon.Core/Plans.cs`) reads a plan with an address,
  `SAL-PL-n-<name>.md`, whose steps are `- [ ] **a** (marks) text`. The marks are `after`,
  `human`, `spends`, `gate`, `plan` and `dropped`. A step's letter is `StepLetters`; its
  address is `StepAddress`, `SAL-PL-1a`, read by `Addresses.ParseStep`.
- Most plans in `docs/salon/plans/` have no address and write their steps as they like
  (`**F2c.**`, `**1**`). `Plans.Read` cannot read them.
- A task of an approved plan is given its steps by `--steps` (`TaskState.PlanSteps`). When
  its review passes, the driver merges it into the plan's branch and ticks those steps with
  `Plans.Tick` (`Driver.cs`, near `TaskMerged`). A task that built part of a step has it
  ticked whole (until step 7).
- A task of a plan could not write its plan's document: `Driver.OutsideScope` refused it
  (until step 5). The built-in workflows' authors write `src/**` and `tests/**`. A task of no plan that
  builds a step, as SAL-TK-104 did, cannot write the plan either.
- The scheduler starts a step once, when it is approved, unticked, not begun, and what it
  comes after is met (`PlanSchedule`).

## Shape (the author's, open to the human)

- **A part is a section of one step**, written under it, one level only:

  ```
  - [ ] [[c]] text of the step, as approved
    - [x] [[c.1]] {by SAL-TK-104} the part that was built
    - [ ] [[c.2]] {after SAL-PL-3b} the part left
  ```

  Together the parts say what the step said, and none adds to it. The step's own line
  stays as approved. A step with parts is done when every part is ticked; salon reads it
  so and ticks the step's box with the last part. A part is not split again: a task given
  a part that is itself two things splits that part's step anew, its ticked parts kept.
  A part's address is `SAL-PL-1c.2`, and it is given to a task as a step is.
- **`by` is state, written by salon.** A box ticked by a task carries `(by <the task's
  address>)`. What the task did, when, and the choices it left open are in that task's
  summary, which the address names; the plan holds no account of them. No agent writes
  `by`.
- **The tool is `plan_step`**, offered to an author whose task names steps of a plan.
  `tick` ticks one of the task's steps or parts. `split` writes a step or part of the
  task as parts, each with its text, whether it is built, and what it comes after; those
  built are ticked. It acts on nothing else: no other step, no new step of the plan, no
  rewording of a step's line, no territory or budget. Salon writes the change into the
  plan's document in the step's worktree, so it is in the task's change: the reviewer
  holds it to the code, and the user sees it at the gate.
- **The document's change is held by what it is, not by who wrote it.** In place of the
  rule that a task never writes its plan's document, a task's change to a plan document
  is kept only where, read before and after, it is ticks of the task's own steps and
  parts, with `by` naming the task, and parts of them. Anything else is outside the
  task's scope as now.
- **A split needs no approval.** It says nothing new; the reviewer judges whether the
  parts make up the step. A plan's owner is told of each split of its plan, and a split
  shows in the landing.
- **A part may wait.** The splitting task gives the part it left what it comes after,
  where it knows. In an approved plan the scheduler starts a part as it starts a step;
  `after` holds work back and adds none.
- **The merge still ticks.** At its merge into the plan's branch, salon ticks a step of
  the task that the task neither ticked nor split, as now, with `by`. A step the task
  split is left as its parts say.
- **A Desk proposal may name steps** of a plan with an address that is not approved: the
  task is then offered the tool for them, and ticks them itself, since nothing merges it
  into a plan's branch.

## Settled with the human, 2026-12-02

- **A plan is given an address when a task is first to build a step of it**, not all at
  once: `salon plan address <file>` gives it one and renames its file, and refuses a
  document salon cannot read. Its steps are written in salon's form by hand first. Its
  ticked steps keep their prose; nothing is rewritten as `by`.
- **A step's label may carry its group**, as the ideation plan's do: `**f2c**`, whose
  address is `SAL-PL-5f2c` and whose part is `SAL-PL-5f2c.1`. A label is a small letter
  and then small letters and digits. The letters salon gives a new step (`StepLetters.Next`)
  are as now.
- **A step's structure is not written in Markdown that dresses text.** The human,
  2026-12-02, of `- [ ] **land** (gate) What the plan has built lands.`: "I imagine
  something more like "- [ ] [[gate]] [[land]] desc", or just not using bold markdown to
  delimit structured data in the text". Taken from the options put: the label in
  `[[ ]]`, as a thing other steps and tasks refer to, and the marks in `{ }`; the plans
  written in the bold form are rewritten once, and the bold form is not read after.

## Open

1. **Ticks on the plan's branch only.** For a task of an approved plan, its `tick` and
   `split` are in its worktree and merge into the plan's branch with its work. If the
   task is sent back after its merge, its ticks stand until a mend changes them. Whether
   a sent-back task's ticks should be undone is not decided here.

## Steps

- [x] **1** Labels with groups: a step's label is a small letter and then small letters
      and digits, at most eight, read by `Plans.Read`, `Addresses.ParseStep` and
      `Addresses.ParseAfter` (`SAL-PL-5f2c`: the number's digits, then the label); `salon
      plan check` refuses any other. Tests in `Salon.Core.Tests`. Built 2026-12-02. A
      label is not a mark, and a mark written after a comma in `after` is refused, since
      `gate` and `human` now fit a label.
- [x] **2** Parts in `Plans`: `Plans.Read` reads parts and `by`; `PlanStep` carries its
      parts and `By`; a step with parts reads as ticked when every part is; `salon plan
      check` refuses a part under no step, a part of a part, a part's number twice, and
      `by` naming no task. `StepAddress` and `Addresses.ParseStep` take a part,
      `SAL-PL-1c.2`, and so do `--steps` and `after`. Tests in `Salon.Core.Tests`.
      Built 2026-12-02. A part is in the plan's `Steps` with `Of`, its step's letter, so
      what finds or waits on a step finds a part the same way. `Plans.Tick` ticks a step
      with its last part and never otherwise. A gate, a plan step or a dropped step is
      not split, a part is not a gate, a plan or dropped, and `Render` writes a part
      indented, with `by` beside a tick.
- [x] **3** `salon plan address <file>` gives a plan in `docs/salon/plans/` the next plan
      address from the catalogue and renames its file `<address>-<name>.md`; it refuses
      one that has an address, and one `Plans.Read` finds a problem in, saying it. The
      ideation plan is written in salon's form by hand and addressed with it, the first.
      Converting a plan written in another form is the adoption plan's
      (`adoption_plan.md`, open point 10); the command takes one already in salon's.
      Built 2026-12-02: `PlanAddressing.Give`. It refuses what `salon plan check` would
      refuse, using no number for it, and names the file in small words joined by
      hyphens. The ideation plan is SAL-PL-5.
- [x] **4** A step's line holds its structure apart from its text, in no Markdown
      that dresses text: `- [ ] [[f2d]] {after f2c; gate} text`, a part
      `  - [x] [[f2c.1]] {by SAL-TK-104} text`. `Plans.Read` reads it and refuses the bold
      form, saying the new one; `Plans.Render` writes it. SAL-PL-1, SAL-PL-2 and SAL-PL-5
      are rewritten in it on the repository's branch, both approved plans having landed
      their last gate. `plan.md`, `CLAUDE.md` and `design.md` say it. Tests in
      `Salon.Core.Tests` and `Salon.Engine.Tests`; `salon plan check` refuses nothing.
      Built 2026-12-02. A line in the bold form is refused as no step, its label named
      as in bold. A step's text cannot begin with `{`, as it could not with `(` before.
- [x] **5** The document's change held by what it is: a function in `Salon.Core` reads a
      plan document before and after and says whether the difference is only ticks and
      splits of given steps by a given task; `Driver.OutsideScope` keeps a plan
      document's change that passes it and refuses one that does not, in place of the
      rule that a task never writes its plan's document. Tests for each kind of change
      refused.
      Built 2026-12-02: `TaskPlanChanges.Refusals` and `PlanDocumentChange`. The document
      is read where the task began and in the step's worktree. Only an author keeps a
      change, and the document then needs no place in its write scope or territory. A
      split step's own box is not compared, since its parts give its tick; the reviewer
      judges a part's text and what it comes after.
- [x] **6** The tool: `plan_step` with `tick` and `split`, in `Salon.Tools.Mcp`, offered
      to an author whose task names steps of a plan, writing into the step's worktree
      through `Plans`, refusing what step 5 would refuse and saying why. Tests of each
      refusal and of a split read back by `Plans.Read`.
      Built 2026-12-02: `PlanStepTool` and the right `plan-step`. A tick writes `by` on
      the step's first line and leaves the rest as written. A split's parts are written
      beneath the step, or in place of the part split, whose letter the first keeps. Its
      parts come after what that part came after, and are marked human or spends as their
      step is. The tool checks what it would write against the document as it stands, and
      salon then against the document where the task began. The author's prompt says the
      tool in a few lines; step 10 writes the standing texts.
- [x] **7** The scheduler and the merge with parts: a part is ready as a step is, once
      what its step comes after is met as well as its own, and is started once; a step
      with parts is never started whole once split (`PlanSchedule.Ready` offers it today,
      and `ForTask` refuses it); the merge ticks
      only the task's steps it neither ticked nor split, with `by`; the owner is told of
      a split. Tests in `Salon.Engine.Tests`.
      Built 2026-12-02: `Plans.TickBy`, which the tool and the merge share. A part is
      approved with its step, waits while a task of its step is under way, and is not
      started for a step that is the person's. Its task is told the step's line after its
      own. The plan's log records the parts a task split, read from the task's own work,
      and the owner is told them with the merge.
- [x] **8** A Desk proposal may name steps of a plan with an address that is not
      approved, and its task is offered the tool for them; `propose_task` says so.
      Built 2026-12-02: `propose_task`'s `builds`, `TaskProposed.Builds`, and
      `salon task --builds`, which approving the proposal passes on. `PlanTasks.ForBuilding`
      reads the steps against the plan's document as committed, and refuses an approved
      plan and a step, a part of it or its step that another unfinished task builds; the
      Desk refuses one an open proposal names. The task is of no plan, its steps in
      `TaskStarted.Steps`, and is told it ticks them itself. Not held: a plan approved
      while such a task runs, whose tick then reaches the plan through the repository's
      branch.
- [x] **9** The page: `PlanView` carries a step's parts, and the right-hand column shows
      them under a selected step. The plane is not asked to draw them, only not to fail.
      Built 2026-12-02: `PlanStepView.Parts` and `By`. A part is no step of the view and no
      node of the world: its tasks, an escalation about it and an `after` naming it are its
      step's. A split step runs while it or a part runs, and is ready where a part is. The
      column lists the parts, each in its state, its tick's task in a tip. An address naming
      a part selects nothing. A part's own `after` draws no line.
- [x] **10** The texts: the author's standing text says that where its task builds steps
      of a plan, it keeps the plan in step with the code through `plan_step`; the
      reviewer's that it holds the plan's change to the code; the Desk's that a task
      names the steps it builds and is not told to leave the plan alone; the owner's what
      a split is. This joins step 8 of `standing_texts_plan.md`.
      Built 2026-12-02, in the code where each text stands, for that step to carry. An
      author given `plan_step` changes the plan's document only through it. The reviewer
      is told of the plan for a task that builds steps of one, approved or not, and not
      for a mend.
- [x] **11** `CLAUDE.md` and `design.md` say what a part is, the tool, and `by`.
      Built 2026-12-02.
