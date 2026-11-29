# A workflow that writes documentation

## Why

SAL-TK-2 asked for a concept ticket and no workflow could write it
(`plans/done/cannot_do_plan.md`). The human, 2026-11-27, asked where a concept ticket lives
(`docs/salon/concepts/<address>.md`, written by a `docs` workflow): "Yes, that location
makes sense. Let's also note that our failed TK-2 task stayed in an "escalated" state even
after it was refused, which should probably show in the workflow visuals."

## What the code shows

- The validator refuses a write scope that could reach a protected path (SAL003), and
  judges by the pattern's literal start. `docs/**` is refused, because `docs/salon/tasks/**`
  lies under it. A scope must name the folders it means.
- The validator requires a check between an author and its review (SAL005), unless the
  author's write scope is only documentation (`Validator.IsDocumentationScope`: the scope is
  not empty and every pattern begins with the literal, case-sensitive text `docs/`, with no
  `..` segment and no backslash). When this plan was first written there was no such
  exception: a workflow with no check was not valid, and `docs` had a `check` step for that
  reason alone. See "Change of 2026-11-28".
- SAL-TK-2's log ends `escalated`, `givenUp`, `taskFinished` with outcome `Escalated`.
  Nothing on the page reads `givenUp`: the task and its step are drawn as escalated, the
  colour and sign that mean "needs you".
- A Desk's standing text is sent when its session begins and never again
  (`ConversationState.Message`). A Desk in session does not learn of a new workflow.
- Nothing mints an address of kind `CN`. The catalogue mints for tasks only.

## What is built

**A. The `docs` workflow.** A fourth built-in: `write` (author, strong) writes
`docs/salon/concepts/**`, `docs/salon/plans/**`, `docs/salon/design.md` and
`docs/salon/README.md`; `review` (verifier) holds the change against the task and the
repository; `approve` is the gate. `review` sends back to `write`, twice at most. The
workflow has no `check` step (`src/Salon.Engine/Templates/docs.json`); it is valid because
its author's scope is only documentation. (As first built it had `check`, which ran `build`.)

**Change of 2026-11-28.** SAL005 no longer asks for a check between an author and its review
when the author's write scope is only documentation, and `docs` lost its `check` step. The
reason, from the user: the build cannot be assumed cheap, and the documentation folders are
`docs/`. An author with any pattern outside `docs/`, or with an empty scope, still needs the
check; the rule is judged for each author a Verify step verifies, on its own. Shown by
`SAL005_is_waived_for_an_author_that_writes_only_documentation`,
`SAL005_still_applies_to_an_author_of_code_or_a_mixed_scope` and
`SAL005_is_judged_for_each_verified_author_on_its_own` in
`tests/Salon.Core.Tests/ValidatorTests.cs`, and by
`The_docs_workflow_has_no_check_and_is_valid` in `tests/Salon.Engine.Tests/DocsWorkflowTests.cs`.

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

## Status

Built and checked 2026-11-27, at `b631343`. Two checks on another model. The first found
the standing text sent again as "changed" after a failed turn, and "given up" missing from
the lists; both mended and read again. D2 is the human's.

Changed 2026-11-28: the `check` step is gone from `docs` and SAL005 is waived for a
documentation-only author (see "What is built", A). The workflow is now `write`, `review`,
`approve`. A1 and A2 still hold as written, and the tests that show them are in
`DocsWorkflowTests.cs`.

## Known limits

- A changed standing text counts as given when its turn starts. If that turn fails before
  the provider keeps the message, the session is not told again.
- A Desk whose log has no mark is told the text "has changed" once, changed or not.
- If the process dies between recording a give-up and finishing the task, the task is
  drawn as given up and still listed as under way until it is resumed.
- With no git user name, a task stopped while it ran says "Stopped while it ran, by .".
- The plane's key has no entry for given up: such a task carries the failed sign.
- The mock's scenes still offer three workflows.
- `design.md` elsewhere proposes one `docs/salon/concepts.md` owned by the catalogue. It
  now sits beside `concepts/<address>.md` and the two are not reconciled.

## Steps

- [x] A1 `docs` is a built-in workflow, valid under the validator and this repository's
      configuration, with the scope above; `Templates.Names` and the CLI's help name it.
- [x] A2 A task on `docs` that writes under `docs/salon/concepts/` reaches its gate; one
      that writes under `src/` has its attempt discarded.
- [x] B1 `TaskView` says a task was given up, by whom and why; a step that had escalated
      is failed once the task is given up.
- [x] B2 The page labels a given-up task "Given up" and draws it and its step as failed,
      on the task's page, the plane and the lists; a task that waits after escalating is
      drawn as before.
- [x] B3 How the Desk is told a given-up task stands, and its report of one, are unchanged.
      In a task's status the step it stopped at now reads as failed.
- [x] C1 A turn's start records the mark of the standing text; the state holds the mark the
      session now held was last given, and none once the session is lost.
- [x] C2 A turn in a session whose mark differs is given the standing text again, once,
      marked as salon's; a turn whose mark agrees is not; a first turn is as before.
- [x] D1 `CLAUDE.md` and `design.md` name the workflow and what it writes.
- [ ] D2 (human) The concept ticket is dispatched again through the Desk on an installed
      build, and reaches its gate.
