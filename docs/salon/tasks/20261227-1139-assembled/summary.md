---
task: 20261227-1139-assembled
address: SAL-TK-996
workflow: assembled
stopped: gate
started: 2026-12-27T00:39:40Z
ended: 2026-12-27T01:03:02Z
branch: sal/tk-996
base: cc458818fce7501800fb91b64f6b81eb25f408ac
tokens: 250433
by-model: claude-opus-5-6=77318, claude-sonnet-5-6=95797
budget: 0
---

# Task 20261227-1139-assembled

## Task

> Change the rule for plans so that a gate never asks the person to try the work. A proof that needs the person to use the work goes in a `human` step after the gate that lands it.
>
> **What happened (the user's words, 2026-12-27, about gate f of SAL-PL-91)**
>
> "This kind of gate seems set up wrong for ease of test. This seems like a test that should happen off main, not the pending branch, especially as passing it immediately merges onto main."
>
> A gate holds work that is on the plan's branch and not yet in the build the person runs. Approving the gate merges the work. So a gate that says "try it" asks for a trial the person cannot easily make.
>
> **The cause**
>
> `src/Salon.Core/Texts/plan.md`, in the list on proofs: "Put a proof that only a person can give at a gate or in a `human` step."
>
> **The rule wanted**
>
> 1. A gate asks only what the person can judge from what the gate shows: checks, reviews, quoted text and choices.
> 2. A proof that needs the person to use the work goes in a `human` step after the gate that lands the work. The person tries it on the installed build, and records a bad result with Fail step.
> 3. The steps that build on the work do not wait on that `human` step, unless they rely on its verdict. A later step, gate or choice that does rely on the verdict may wait on it.
>
> **Where**
>
> - `src/Salon.Core/Texts/plan.md`: replace the sentence above with the rule. Make the rest of the file agree: the lines on the marks `human` and `gate`, "What a gate shows and asks", and the line under choices that lets a choice ask "what the person can judge only by seeing the work", which must not be read as leave to ask for a trial at a gate.
> - `src/Salon.Core/Texts/review-plan.md`: a gate that asks the person to try, run or use the work is a finding. Today the file says "A proof that a gate or a `human` step asks of the person is not a finding"; only the half about the `human` step stays true. A step that waits on such a `human` step without relying on its verdict is a finding too.
> - `src/Salon.Core/Texts/owner.md`, `owner-tool-propose-change.md` and `owner-tool-show-at-gate.md`: an owner who writes or changes a gate, or shows a choice at one, follows the same rule. `owner-tool-show-at-gate.md` has the same words about "seeing the work".
> - `docs/salon/concepts/SAL-CN-10-gate.md` under "Rules", `SAL-CN-8-plan-step.md` where it describes `human` steps, and `SAL-CN-7-plan.md` under "Human steps and landing": state the rule once, in the gate concept, and make the others agree with it.
>
> These texts go to agents of every project. Where a text says "the installed build", word it so that it also holds for a project that installs nothing: the work as landed, in the place where the person uses it. Name no plan of salon in the texts.
>
> Search `src/Salon.Core/Texts/` for other sentences that send a person's trial to a gate. If a file not listed here has one, name it in your account.
>
> **Limits**
>
> - Change words only. Change no behaviour of gates, `human` steps or the plan check.
> - Change no plan. The owners of open plans propose their own changes.
> - Keep the words short, plain and in the style of the text around them.
> - Write no test that only repeats the wording. Mend existing tests that compare the changed text.
>
> **It is done when**
>
> - a planner, a plan's reviewer and a plan's owner, each given only its own text, would put a trial of the work in a `human` step after the gate;
> - no text or concept still allows the trial at a gate;
> - the account quotes the new sentences.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-6 (high) | passed: The change is made and I'm writing up the account now.  Plans' texts now say that a gate never asks the person to try the work, and that such a trial goes in a `human` step after the gate that lands it. `TextRulesTests` passed after my last edit. A wider selection (plan workflow, prompt, owner and gate tests) passed before one last reordering of two sentences in `plan.md`. Process-tier tests were left out.  **New sentences**  `plan.md`, proofs: > - A gate asks only what the person can judge from what the gate shows: checks, reviews, quoted text and choices. > - A gate never asks the person to try, run or use the work. The work at a gate has not landed. > - A proof that needs the person to use the work goes in a `human` step after the gate that lands the work. > - The person tries the landed work where the person uses it, such as the installed build. The person records a bad result with Fail step. > - A step, gate or choice that builds on the work does not wait on that `human` step, unless it relies on the verdict. > - A proof that the person can give from what a gate shows goes at that gate. Any other proof that only a person can give goes in a `human` step.  `plan.md`, elsewhere: - **`human` mark:** "A trial of the work by the person is such work." - **`gate` mark:** "`gate` where the person decides whether the work so far lands". The old line said the person "looks at the work". - **What a gate shows and asks:** "A gate asks only what the person can judge from what the gate shows. A gate never asks the person to try the work: such a trial is a `human` step after the gate." - **Choices:** "A choice at a gate asks only what the person can judge from what the gate shows. No choice asks the person to try work that has not landed."  `review-plan.md` (the old exemption now covers only a `human` step): > A proof that a `human` step asks of the person is not a finding. > - A gate that asks the person to try, run or use the work is a finding. A step or choice that asks for such a trial at a gate is a finding too. The trial belongs in a `human` step after the gate that lands the work. > - A step, gate or choice that waits on such a `human` step, and does not rely on its verdict, is a finding.  `owner.md`: > A gate asks only what the person can judge from what the gate shows: checks, reviews, quoted text and choices. A gate never asks the person to try, run or use the work, because that work has not landed. A trial goes in a `human` step after the gate that lands the work. The person tries the landed work where the person uses it, such as the installed build. The person records a bad result with Fail step. A step, gate or choice that builds on the work does not wait on that `human` step, unless it relies on the verdict. The rule holds for a gate that you write or change, and for a choice that you show at a gate.  `owner-tool-propose-change.md`: > - A gate never asks the person to try, run or use the work. A choice at a gate does not ask for such a trial either. > - Put such a trial in a `human` step after the gate that lands the work. Other steps wait on it only to use its verdict.  `owner-tool-show-at-gate.md`: > A choice asks only about what the work found or what the person can judge from what the gate shows. Never ask the person at a gate to try, run or use the work. Such a trial goes in a `human` step after the gate that lands the work.  **Concepts** - **`SAL-CN-10`:** states the rule once, under "Rules", and notes that the plan check does not test it. - **`SAL-CN-7` and `SAL-CN-8`:** each points to that rule. - **`SAL-CN-12`:** not in your list, but it repeated the "seeing the work" wording, so it now agrees.  **Outside the files you listed** - No other template in `src/Salon.Core/Texts/` sent a trial to a gate. - The `show_at_gate` tool description in `src/Salon.Tools.Mcp/McpToolServer.cs` had the same "seeing the work" words, so I changed it too.  No behaviour changed, no plan was changed, and I added no tests. No existing test needed mending.  **Not verified:** I did not run any agent on the new texts. That a planner, reviewer and owner would each put a trial after the gate rests on my reading of them. | 95797 | 6bceab80 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-6 (high) | passed: - unverified: No agent was run on the new texts   That a planner, a plan's reviewer and a plan's owner, each given only its own text, put a trial in a `human` step after the gate was checked by reading plan.md, review-plan.md, owner.md and the two owner tool texts. No tool of this task runs an agent on them. To check it, have a plan written for work that the person must try, once this has landed and is in the build that runs. Expect a gate with no request to try the work, a `human` step whose `after` names that gate, and no later step waiting on the `human` step unless it uses the verdict. - follow-up: review-plan.md: a trial placed before the gate   src/Salon.Core/Texts/review-plan.md, line 6, says that a proof that a `human` step asks of the person is not a finding. Line 7 makes a trial asked at a gate a finding, and says that the trial belongs in a `human` step after the gate. Neither line says outright that a `human` step placed before the gate, which asks the person to try work that has not landed, is a finding. A reviewer can infer it from the last sentence of line 7, and plan.md tells the planner where the step goes, so this does not hold the change. A few words would close it, such as: "A `human` step that asks for such a trial before that gate is a finding too." | 154636 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `024CB82E181AB89B`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 11,688 tests passed

## Tool calls

- implement attempt 1: `list_files` 2, `search_files` 10, `read_file` 12, `test` 4
- review attempt 1: `read_file` 7, `search_files` 13, `test` 1

## Friction

- waited: 14 min in all to start or for the machine's resources
- review finding: review attempt 1: passed with findings: "- unverified: No agent was run on the new texts   That a planner, a plan's reviewer and a plan's owner, each given only its own text, put a trial in a `human` step after the gate was checked by reading plan.md, review-plan.md, owner.md and the two owner tool texts. No tool of this task runs an agent on them. To check it, have a plan written for work that the person must try, once this has landed and is in the build that runs. Expect a gate with no request to try the work, a `human` step whose `after` names that gate, and no later step waiting on the `human` step unless it uses the verdict. - follow-up: review-plan.md: a trial placed before the gate   src/Salon.Core/Texts/review-plan.md, line 6, says that a proof that a `human` step asks of the person is not a finding. Line 7 makes a trial asked at a gate a finding, and says that the trial belongs in a `human` step after the gate. Neither line says outright that a `human` step placed before the gate, which asks the person to try work that has not landed, is a finding. A reviewer can infer it from the last sentence of line 7, and plan.md tells the planner where the step goes, so this does not hold the change. A few words would close it, such as: "A `human` step that asks for such a trial before that gate is a finding too.""

## Files reported changed

- `docs/salon/concepts/SAL-CN-10-gate.md`
- `docs/salon/concepts/SAL-CN-12-plan-owner.md`
- `docs/salon/concepts/SAL-CN-7-plan.md`
- `docs/salon/concepts/SAL-CN-8-plan-step.md`
- `src/Salon.Core/Texts/owner-tool-propose-change.md`
- `src/Salon.Core/Texts/owner-tool-show-at-gate.md`
- `src/Salon.Core/Texts/owner.md`
- `src/Salon.Core/Texts/plan.md`
- `src/Salon.Core/Texts/review-plan.md`
- `src/Salon.Tools.Mcp/McpToolServer.cs`
