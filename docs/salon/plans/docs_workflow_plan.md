# A workflow that writes documentation

## Why

SAL-TK-2 asked for a concept ticket and no workflow could write it
(`plans/cannot_do_plan.md`). The human, 2026-11-27, asked where a concept ticket lives
(`docs/salon/concepts/<address>.md`, written by a `docs` workflow): "Yes, that location
makes sense. Let's also note that our failed TK-2 task stayed in an "escalated" state even
after it was refused, which should probably show in the workflow visuals."

## What the code shows

- The validator refuses a write scope that could reach a protected path (SAL003), and
  judges by the pattern's literal start. `docs/**` is refused, because `docs/salon/tasks/**`
  lies under it. A scope must name the folders it means.
- The validator requires a check between an author and its review (SAL005). A workflow
  with no check is not valid.
- SAL-TK-2's log ends `escalated`, `givenUp`, `taskFinished` with outcome `Escalated`.
  Nothing on the page reads `givenUp`: the task and its step are drawn as escalated, the
  colour and sign that mean "needs you".
- A Desk's standing text is sent when its session begins and never again
  (`ConversationState.Message`). A Desk in session does not learn of a new workflow.
- Nothing mints an address of kind `CN`. The catalogue mints for tasks only.

## What is built

**A. The `docs` workflow.** A fourth built-in: `write` (author, strong) writes
`docs/salon/concepts/**`, `docs/salon/plans/**`, `docs/salon/design.md` and
`docs/salon/README.md`; `check` runs `build`, because a check is required and the build is
the cheap one; `review` (verifier) holds the change against the task and the repository;
`approve` is the gate. `review` sends back to `write`, twice at most.

**B. A given-up task is shown as given up.** `TaskView` carries who gave it up and why.
The task is labelled "Given up" and drawn as failed; the step it stopped at is drawn as
failed, not as waiting on anyone. The task's page says who gave it up, and keeps the
reason it had stopped.

**C. A Desk in session is told when its standing text changes.** Each turn's start
records a mark of the standing text. A turn in a session that was last given the text
under another mark, or none, is given the text again under a `[Salon]` line saying it
replaces the earlier one.

## Decisions taken by the author, open to the human

- The scope leaves out `CLAUDE.md` and documentation outside `docs/salon/`. The first is
  the project's instructions to agents; the second cannot be named without knowing the
  repository. A repository's own workflow can name more.
- A given-up task has no state of its own on the plane: it is drawn as failed, like a
  rejected one. Its label, there and in the lists, says "given up".
- A Desk whose log has no mark (every Desk today) is given the text again once.

## Open

- A concept's address. Nothing mints `CN`, so a ticket written by a task takes its number
  from what the task is told, and the catalogue does not know of it.

## Steps

- [ ] A1 `docs` is a built-in workflow, valid under the validator and this repository's
      configuration, with the scope above; `Templates.Names` and the CLI's help name it.
- [ ] A2 A task on `docs` that writes under `docs/salon/concepts/` reaches its gate; one
      that writes under `src/` has its attempt discarded.
- [ ] B1 `TaskView` says a task was given up, by whom and why; a step that had escalated
      is failed once the task is given up.
- [ ] B2 The page labels a given-up task "Given up" and draws it and its step as failed,
      on the task's page, the plane and the lists; a task that waits after escalating is
      drawn as before.
- [ ] B3 How the Desk is told a given-up task stands, and its report of one, are unchanged.
      In a task's status the step it stopped at now reads as failed.
- [ ] C1 A turn's start records the mark of the standing text; the state holds the mark the
      session now held was last given, and none once the session is lost.
- [ ] C2 A turn in a session whose mark differs is given the standing text again, once,
      marked as salon's; a turn whose mark agrees is not; a first turn is as before.
- [ ] D1 `CLAUDE.md` and `design.md` name the workflow and what it writes.
- [ ] D2 (human) The concept ticket is dispatched again through the Desk on an installed
      build, and reaches its gate.
