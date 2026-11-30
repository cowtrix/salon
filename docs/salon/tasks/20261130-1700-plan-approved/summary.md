# Plan execution: a plan is approved

2026-11-30. By hand, in the session that built what the plan waited on. The human:
"Let's continue".

## What was done

Steps P1, and most of P2 and P2a, of `plans/plan_execution_plan.md`.

- **P1, gates and the check.** Built earlier with the plan reader; its first verification
  failed. Mended: a plan that another waits on, where none of its gates lands what is
  waited on, is the plan refused; the gate that carries a step is one that waits on it,
  not the next one written; `salon plan check` reads the repository from any folder in
  it. Verified and ticked.
- **P2, a plan is approved.** `salon plan approve <address> --budget <tokens> --territory
  <globs>` records the steps as committed, with what each comes after and its marks, the
  budget and the territory, and cuts `sal/pl-<n>` where the repository stands.
- **P2a, a plan's log.** `docs/salon/plan-runs/<address>/events.jsonl`, ignored by git,
  written under a lock of a file beside it, and closed to agents as `tasks/` is. A plan's
  state is folded from it.

`CLAUDE.md` says what was built.

## Not done

- P2 and P2a are not ticked. "A plan not approved starts nothing" waits on B4, and
  `salon task --steps` takes the steps of any plan. The plan's `summary.md` waits on a
  plan that can finish or be declined.
- Nothing on the page approves a plan or shows one.
- `design.md` says none of this yet.

## Checks

- `dotnet build`: no warnings, no errors.
- First tier: 5,169 passed, none failed. (First written as 5,269, a slip found at the next count.)
- Process tier, run before the last small mend to the log's reader: 1,048 passed and one
  failed, `Salon.Tools.Mcp.Tests.ServerTests.A_client_with_the_token_lists_the_tools_and_calls_each`,
  which expects a list of tools without `fetch` and is from an earlier merged task.
- Verifiers were read-only and on another model (Opus; the author was Fable). P1: not
  verified, then verified. P2 without its last sentence: verified, with mends asked for.
  P2a without the summary: not verified, for the log's repair, then verified by a second
  after it was rewritten.

## Friction

- P1 was believed built and was not. The step says "no gate stands at or after the step
  depended on", and the code had taken "after" as "written below". Only the verifier's
  worked example of two plans showed that a middle gate lands nothing it does not wait
  on. A step's wording about order should say which order.
- The log's repair of a line cut short rewrote the whole file, which a crash could have
  emptied. The task log already does this rightly, by cutting the tail off; the new log
  should have been written from it.
- Two steps could be built only in part, because the rest of each needs steps far below
  them (B4, L2, L5). They stay unticked with what is missing written beside them. A step
  that names two things built at different times is better as two steps.
- Test source written through a shell heredoc lost its escapes a third time. Edits to
  tests now go only through files or the edit tool.
