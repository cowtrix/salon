---
task: 20261227-1259-assembled
address: SAL-TK-1001
workflow: assembled
stopped: gate
started: 2026-12-27T01:59:37Z
ended: 2026-12-27T02:08:17Z
branch: sal/tk-1001
base: ee80f7caf5aeb8bcc6b5d2e5dc656e2202bddc30
tokens: 272063
by-model: claude-opus-5-6=80875, claude-sonnet-5-6=110313
budget: 0
---

# Task 20261227-1259-assembled

## Task

> A change to an approved plan may add steps and choices past `z` (`aa`, `ab` and on), up to a small cap. A new plan keeps its limit of 23.
>
> **Why**
>
> A plan has at most 23 steps and choices, one for each letter that salon gives (`a` to `z` without `i`, `l` and `o`). The limit stops a new plan from taking on the work of several. It works badly for a plan that runs: dropped steps count and their letters are never given again, so a full plan has no room even for one step in which the person tries the work.
>
> **Settled by the user**
>
> - A plan that is not approved keeps the limit of 23, and the refusal it has now. This holds for a new plan and for a rewrite of one.
> - A change to an approved plan may take the plan past 23, to `aa`, `ab` and on, up to a cap.
> - A dropped step still counts, and its letter stays unused, because tasks and other plans cite it.
>
> **Settled for this task**
>
> - The cap is 8 past `z`: 31 steps and choices in all, the last lettered `ah`. Write it as one named number beside `MostSteps`.
> - A choice that an owner adds at a gate falls under the same rule as a step that a change adds.
> - A new two-letter step or choice is taken only where the plan, as it would then stand, uses every single letter, and they are taken in order: `aa` before `ab`.
> - Past the cap, the refusal says how many there are, what the most is for an approved plan, and that further work is a new plan.
> - A plan that is past a limit already is kept, as now: only what is added is refused.
>
> **Start from**
>
> - `src/Salon.Core/PlanSize.cs`: `MostSteps`, `Oversize` and `OutOfOrder`. `Oversize` holds the whole rule. `OutOfOrder` is only for plans that are not approved, and keeps 23.
> - The callers of `Oversize`: `Plans.Report` in `src/Salon.Core/Plans.cs` (a planning task's plans), `PlanChanges.Read` in `src/Salon.Engine/PlanChanges.cs` (an owner's change) and `GateShowing.Refusals` in `src/Salon.Engine/GateShowing.cs` (an owner's choice at a gate). The last two pass documents read `with { Approved = true }`, so `Oversize` may be able to tell the cases apart without a change to its callers.
> - `Plans.FreeLetter` in `src/Salon.Core/GateAdditions.cs` gives `aa` on a full plan already. Its summary says that `Oversize` refuses that, which will be untrue.
> - `StepLetters` in `src/Salon.Core/Addresses.cs` reads and gives two-letter letters already.
>
> **Easy to get wrong**
>
> - `Oversize` checks the form of a new letter only where every letter that stood is a single one (`stood.All(Single)`). Once a plan has `aa`, that check would lapse, and a later change could add any label, such as `f2c` or `ak`. It must go on holding for a plan whose letters are all ones that salon gives.
> - Older plans with labels such as `f2c` are excused from the letter check now, and stay so.
> - Only steps and choices count, not parts.
>
> **Texts and documents**
>
> - `src/Salon.Core/Texts/owner-tool-propose-change.md`: the sentences that begin "A plan has at most 23 steps and choices together, and a change adds none past that number".
> - `src/Salon.Core/Texts/owner-tool-show-at-gate.md`: "A plan has at most 23 steps and choices together, so a full plan takes no new choice."
> - `docs/salon/concepts/SAL-CN-11-plan-change.md`, "Rules": say the rule in a sentence or two, with its reason. No concept states the limit today.
> - `docs/salon/concepts/SAL-CN-10-gate.md`, "What the owner adds": "An added choice takes the next free letter" gains that the limit of SAL-CN-11 holds for it.
> - `src/Salon.Core/Texts/plan.md` and `review-plan.md` state the limit for plans that are not approved, which does not change. Leave them.
>
> **Tests**
>
> - `tests/Salon.Core.Tests/PlanWorkflowTests.cs`: `Long(n)` makes a plan of n steps. `A_new_plan_or_a_change_that_adds_steps_past_the_limit_is_refused` holds today's rule for both cases, so split it. `A_plan_already_past_the_limit_is_read_ticked_and_rewritten` must go on holding.
> - `tests/Salon.Engine.Tests/PlanChangeTests.cs`: `Propose` and `PlanChanges.Approve` on a simulated repository are the pattern for a change.
> - `tests/Salon.Engine.Tests/GateShowTests.cs`: `Held(plan)` and `Add` are the pattern for a choice at a gate.
>
> They catch:
>
> - a new plan, or a rewrite of a plan that is not approved, that is let past 23;
> - a change to a full approved plan, one of its steps dropped, whose `aa` is refused; once it is approved, the document on the plan's branch holds `aa`, and the scheduler starts it as `TST-PL-1aa`;
> - a choice added at a gate of a full plan that is refused, or that gets a letter other than `aa`;
> - a change that would pass the cap and is let through;
> - `aa` taken while a single letter is free, and `ab` taken before `aa`;
> - a label such as `f2c` let through on a plan that has `aa` already;
> - a dropped step's letter given again.
>
> It is done when these tests and the repository's checks pass, and the account quotes the new refusal and the changed sentences of the two texts.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-6 (high) | passed: A change to an approved plan, or a choice added at one of its gates, can now take the plan to 31 steps and choices (`aa` to `ah`). A plan that is not approved still stops at 23, with the same refusal. The build passed, and so did the plan, gate and text-rule tests I ran by name, including the new ones. I did not run the whole first tier; `check` does that.  **What changed** - `src/Salon.Core/PlanSize.cs`: the cap is `MostStepsPast = 8`, beside `MostSteps`. `Oversize` tells the two cases apart by whether the plan is approved, so its callers did not change. - A two-letter letter is taken only where every letter before it is in the plan. So `aa` needs all 23 single letters, and `ab` needs `aa` too. - The letter check now still applies once a plan has `aa`. Plans with labels such as `f2c` are still excused. - I updated `SAL-CN-10`, `SAL-CN-11`, the two owner texts and the summary of `FreeLetter`. - New tests cover the cases you listed, except a dropped step's letter being given again. The existing rule and test for changing a dropped step already refuse that.  **New refusal past the cap** > The plan has 32 steps and choices, and the most for an approved plan is 31. Further work is a new plan.  **Refusal for a wrong letter on an approved plan** (this wording is also new) > 'ab' is not a letter a new step or choice takes: it takes one letter from a to z, but not i, l or o, or where all those are used aa, ab and on in order.  **Changed sentences in `owner-tool-propose-change.md`** > An approved plan has at most 31 steps and choices together, and a change adds none past that number. Work past that number is a new plan. A new step takes a letter from `a` to `z`, but not `i`, `l` or `o`. Where the plan uses all those letters, a new step takes `aa`, then `ab`, and on in order.  **Changed sentence in `owner-tool-show-at-gate.md`** > An approved plan has at most 31 steps and choices together, so a plan with 31 takes no new choice.  **One effect to know about:** an older plan with a letters-only label such as `fa` was excused from the letter check before. It is now checked, because `fa` is a letter salon could give. A new single letter is still accepted there, but a new two-letter label is refused unless it follows the order rule. | 110313 | 3e168431 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-6 (high) | passed: - follow-up: One line of SAL-CN-10 is not wrapped   docs/salon/concepts/SAL-CN-10-gate.md:103. The line that now reads "names, and the limit on a plan's steps and choices (SAL-CN-11) holds for it. It is kept in the plan's log until the landing's commit writes it into the plan's" is about 150 characters long. The paragraph around it wraps at about 95. The words are right; only the line break is missing. | 161750 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `024CB82E181AB89B`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 11,799 tests passed

## Tool calls

- implement attempt 1: `read_file` 17, `search_files` 6, `build` 1, `test` 2
- review attempt 1: `read_file` 11, `search_files` 9, `test` 1

## Friction

- review finding: review attempt 1: passed with findings: "- follow-up: One line of SAL-CN-10 is not wrapped   docs/salon/concepts/SAL-CN-10-gate.md:103. The line that now reads "names, and the limit on a plan's steps and choices (SAL-CN-11) holds for it. It is kept in the plan's log until the landing's commit writes it into the plan's" is about 150 characters long. The paragraph around it wraps at about 95. The words are right; only the line break is missing."

## Files reported changed

- `docs/salon/concepts/SAL-CN-10-gate.md`
- `docs/salon/concepts/SAL-CN-11-plan-change.md`
- `src/Salon.Core/GateAdditions.cs`
- `src/Salon.Core/PlanSize.cs`
- `src/Salon.Core/Texts/owner-tool-propose-change.md`
- `src/Salon.Core/Texts/owner-tool-show-at-gate.md`
- `tests/Salon.Core.Tests/PlanWorkflowTests.cs`
- `tests/Salon.Engine.Tests/GateShowTests.cs`
- `tests/Salon.Engine.Tests/PlanChangeTests.cs`
