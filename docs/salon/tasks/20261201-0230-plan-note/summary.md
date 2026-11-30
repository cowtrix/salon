# Plan execution: the planner's note

2026-11-30. By hand, after declining a plan. The human: "Let's proceed with the O work by
hand".

## What was done

Step O1 of `plans/plan_execution_plan.md`.

- A tool, `plan_note`, leaves the note for the agent that will own a plan. It is given the
  plan's address and the text. The right `plan-note` offers it to an author step that may
  write under `docs/salon/plans/`.
- The note is one text on the machine, `<data>/plans/<repository key>/<address>/note.md`.
  It is at most 4,000 characters, a longer one refused, and each call replaces it whole.
- It is refused for what is no plan, for a plan with no document in the step's worktree,
  once the plan is approved, and in a repository not on the machine's list.
- The step's instructions say what the note is for and to leave it at every attempt.
- The test of the tools the MCP server lists had gone stale when `fetch` was added, and
  failed in every run of the process tier since. It is mended.

`CLAUDE.md` says what was built. The plan's step says what was chosen by the author and what
is known and left.

## Not done

- Nothing reads the note: the owner is O2.
- There is no planner of its own yet, so the `write` step of `docs` is offered the tool.
- Nothing was installed.

## Checks

- `dotnet build`: no warnings, no errors.
- First tier: 5,309 passed, none failed.
- Process tier: 1,058 passed and one failed,
  `DocsWorkflowTests.Neither_step_of_a_docs_task_is_offered_build_or_test_and_a_call_to_one_is_refused`,
  which listed the tools of the `write` step and now lacked `plan_note`. Mended, and the
  twelve tests of that class then passed. The tier was not run whole again.
- One verifier, read-only and on another model (Opus; the author was Fable), passed the
  step at its first reading, with remarks now under the step's "Known and left".

## Friction

- The process tier's one standing failure was a stale list, a minute's mend, and had been
  carried as "known" through four steps because it was not this work's.
- A test that lists every tool of a step is in the process tier, so the first tier did not
  show that this change broke it.
- The plan says "the planner", and there is none: the step had to choose who that is today.
