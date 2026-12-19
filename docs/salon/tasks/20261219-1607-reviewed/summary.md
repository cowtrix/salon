---
task: 20261219-1607-reviewed
address: SAL-TK-618
workflow: reviewed
stopped: gate
started: 2026-12-19T05:07:31Z
ended: 2026-12-19T05:25:11Z
branch: sal/tk-618
base: 21811987aa2d7274aa5b092b9659a6778157b038
tokens: 290451
by-model: claude-opus-5-5=74353, claude-sonnet-5-5=141745
budget: 0
---

# Task 20261219-1607-reviewed

## Task

> The Desk cannot read a plan's proposed change, so it advises on changes it has not seen.
>
> What happened (2026-12-19, docs/salon/tasks/20261219-1605-desk-cannot-read-change/summary.md):
> SAL-PL-52's owner passed a budget escalation up to the Desk, naming change 6 as a reason to raise
> the budget. The Desk said: "I couldn't find its text in the plan, so I can't say whether it's
> worth it." A proposed change is not in the plan until approved; its text, why, difference and
> budget are only in the plan run's log (`changeProposed` in
> docs/salon/plan-runs/<address>/events.jsonl; see src/Salon.Core/PlanRun.cs,
> src/Salon.Engine/PlanChanges.cs). The Desk then guessed, and its guess ran against what the
> change does.
>
> What to make:
> - The Desk can read a plan's pending changes: for each, its number, text, why, difference,
>   the steps it touches and its budget, and which earlier change it takes the place of. Through
>   the Desk's existing tools for reading a plan if one fits, else a new one beside them.
> - An escalation passed up to the Desk that names a pending change carries that change with it,
>   or tells the Desk plainly where to read it (src/Salon.Engine/OwnerNews.cs is where escalations
>   reach the Desk). Prefer what costs the Desk fewest turns; the change text can be long.
> - A change that has been decided or replaced is not offered as pending.
>
> Tests are first tier, on the simulated repository: the Desk, asked about an escalation that names
> a pending change, is given or can read that change; a replaced change is not given as pending.
> If a concept or the manual says what the Desk can read, update it with the code; otherwise say
> in your last message what it should now say.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: The Desk can now read a plan's waiting change, and an escalation passed up to it carries that change. The build passes and the tests I selected pass.  **What changed** - **New Desk tool `plan_changes`.** Given a plan's address, it returns the waiting change:   - its number, why, difference and step lines   - the approved steps it changes and the budget it adds   - which earlier change it takes the place of    It says so when nothing waits, so decided and replaced changes aren't offered. A plan has at most one waiting change. - **Escalations carry the change.** The Desk gets the text with the escalation, so it spends no turn fetching it. A very long change is cut, with a pointer to `plan_changes`. - **Replaced changes are tracked.** The plan's state now remembers which change a new one replaced. It's worked out from the existing log, so the log format is unchanged. - **Standing text.** The Desk's instructions now describe the tool and tell it to read a change before judging it.  **One choice to check:** the change is attached to every plan escalation that reaches the Desk while a change waits, not only those whose wording names it. Owners write in free text, so matching "change 6" would miss cases. The cost is a longer message in the Desk's conversation, sometimes about a change the escalation doesn't mention.  **Tests** - A new test on the simulated repository checks that the Desk is given the change with a budget escalation, then reads its replacement, then gets nothing once that one is declined. - I added the tool to the two tests that list tool names. - I ran the selected plan, Desk, escalation, text-rule and eval tests, plus `ServerTests` with every tier. I didn't run the whole suite, and ran no live evals.  **Still to do:** `docs/` is outside what this step may change. In `docs/salon/concepts/SAL-CN-3-escalation.md`, after the sentence about `add_plan_budget`, it should now say:  > The Desk reads the change to a plan that waits on the person with `plan_changes`, and an escalation that reaches it carries that change. A change that was decided or replaced is not given. | 141745 | dd31f6d6 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | passed: - follow-up: SAL-CN-3 does not say the Desk reads changes   docs/salon/concepts/SAL-CN-3-escalation.md, last paragraph ("The Desk's one power over a plan is `add_plan_budget`"), says nothing of `plan_changes` or of the change an escalation now carries. The author reports that docs/ is outside what its step may write and gives this text to add: "The Desk reads the change to a plan that waits on the person with `plan_changes`, and an escalation that reaches it carries that change. A change that was decided or replaced is not given." It agrees with the code. - follow-up: evals.md's list of unscored tools lacks plan_changes   docs/salon/manual/evals.md:31-33 lists the tools that only tell the agent something and are not scored. The change adds `plan_changes` to that set in src/Salon.Eval/ProbeTools.cs (`Reading`), so the manual's list should name it too, beside `repository_state`. The author's last message does not mention this one. - unverified: No live Desk was seen using plan_changes   The simulated test shows that the Desk is given the waiting change with a budget escalation, and that the tool gives the replacement and then nothing once it is declined. Whether a real Desk weighs the attached change, or calls `plan_changes` when the user asks about a change outside an escalation, was not tried: that needs a live eval, which spends money. | 148706 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `D4F095A6AA41A8ED`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 8,885 tests passed

## Tool calls

- implement attempt 1: `search_files` 15, `read_file` 14, `build` 1, `test` 3
- review attempt 1: `read_file` 7, `search_files` 12, `list_files` 1, `test` 2, 1 refused

## Friction

- waited: 10 min in all to start or for the machine's resources
- refused: review attempt 1: `search_files` refused once: "Give up to 16 terms, before and after from 0 to 20, a positive limit and up to 200 characters for include."
- review finding: review attempt 1: passed with findings: "- follow-up: SAL-CN-3 does not say the Desk reads changes   docs/salon/concepts/SAL-CN-3-escalation.md, last paragraph ("The Desk's one power over a plan is `add_plan_budget`"), says nothing of `plan_changes` or of the change an escalation now carries. The author reports that docs/ is outside what its step may write and gives this text to add: "The Desk reads the change to a plan that waits on the person with `plan_changes`, and an escalation that reaches it carries that change. A change that was decided or replaced is not given." It agrees with the code. - follow-up: evals.md's list of unscored tools lacks plan_changes   docs/salon/manual/evals.md:31-33 lists the tools that only tell the agent something and are not scored. The change adds `plan_changes` to that set in src/Salon.Eval/ProbeTools.cs (`Reading`), so the manual's list should name it too, beside `repository_state`. The author's last message does not mention this one. - unverified: No live Desk was seen using plan_changes   The simulated test shows that the Desk is given the waiting change with a budget escalation, and that the tool gives the replacement and then nothing once it is declined. Whether a real Desk weighs the attached change, or calls `plan_changes` when the user asks about a change outside an escalation, was not tried: that needs a live eval, which spends money."

## Files reported changed

- `src/Salon.Core/Desk.cs`
- `src/Salon.Core/Escalations.cs`
- `src/Salon.Core/PlanRun.cs`
- `src/Salon.Core/Texts/desk.md`
- `src/Salon.Engine/DeskRoom.cs`
- `src/Salon.Engine/OwnerNews.cs`
- `src/Salon.Eval/ProbeTools.cs`
- `src/Salon.Tools.Mcp/McpToolServer.cs`
- `tests/Salon.Core.Tests/DeskTests.cs`
- `tests/Salon.Engine.Tests/PlanBudgetTests.cs`
- `tests/Salon.Tools.Mcp.Tests/ServerTests.cs`
