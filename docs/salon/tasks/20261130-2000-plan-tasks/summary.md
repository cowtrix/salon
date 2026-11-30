# Plan execution: a task of a plan

2026-11-30. By hand, in the session that approved plans. The human: "Let's continue".

## What was done

Steps B1, B2 and B3 of `plans/plan_execution_plan.md`, and the last sentence of P2.

- **P2, "a plan not approved starts nothing".** `salon task --steps` is the one way to
  start work for a step, and it refuses a plan whose log does not say it is approved.
- **B1.** A task of a plan starts from the plan's branch. Its log names the plan, the
  steps and the plan's territory. The plan's log records the task under the plan's lock,
  so a step is given to one task at a time, and a declined task gives its steps back.
- **B2.** The validator has a mode for a task of a plan: no gate of the user's (SAL011),
  and at least one Verify step (SAL012). The gate at the end of the workflow given is
  taken off when the task starts. Outside a plan nothing is changed.
- **B3.** When the task's review passes, its branch is merged into the plan's branch and
  its steps ticked in the plan's document there, as one move of the branch with nothing
  checked out. The workflow's checks are then run on that branch and what they said is
  recorded in the plan's log; a failure is an escalation about the branch.

Also: a task of a plan may write only within the plan's territory and never the plan's
own document; it is brought up to date with the plan's branch, not the repository's; its
outcome says its review accepted it.

`CLAUDE.md` says what was built. The plan's steps say what was chosen by the author and
what is known and left.

## Not done

- Nothing starts a step by itself (B4), takes the repository's branch into a plan's (B5),
  or lands a plan (L).
- The escalation about a branch is recorded and given to no one (E).
- Nothing on the page shows a plan. `design.md` says none of this yet.
- Nothing was installed.

## Checks

- `dotnet build`: no warnings, no errors.
- First tier: 5,203 passed, none failed, on the final code.
- Process tier, on the final code: 1,048 passed and one failed,
  `Salon.Tools.Mcp.Tests.ServerTests.A_client_with_the_token_lists_the_tools_and_calls_each`,
  which expects a list of tools without `fetch` and is from an earlier merged task.
- Verifiers were read-only and on another model (Opus; the author was Fable). The first
  passed P2's last sentence, B1 and B2, and refused B3. The second refused B3 again. The
  third passed it.
- The earlier summary gave the first tier as 5,269. Counted again at that commit it was
  5,169, and that summary is corrected.

## Friction

- B3 took three verifiers. The first build recorded the branch's escalation as "the last
  check to finish decides", which is wrong whenever two merges are checked at once; the
  first mend handled a pass after a failure and not a failure after a failure. The rule
  that held is the simplest: the newest commit checked decides. A rule about order should
  be tried against every order before it is put to a verifier.
- The verifier found that a task could tick its own plan's steps by writing the plan's
  document, which no step of the plan had thought of. The docs workflow writes
  `plans/**`, and a plan's ticks are what B4 will trust.
- The step says the server merges. The task's own process does, because that is how an
  approved task is merged today and the plan's lock makes it safe. The step is ticked
  with that written beside it; the human may want it otherwise.
- The simulated repository commits every file in the checkout, the plan's ignored log
  among them, so a test that committed and then changed branch lost the log. Tests commit
  by path where a plan is approved.
- Shell heredocs lost escapes again, in edit scripts this time. Scripts are written with
  the file tool only.
- A count in the last summary was wrong by a hundred and was only found because this
  count did not add up from it.
