---
task: 20270101-1854-reviewed
address: SAL-TK-1283
workflow: reviewed
steps: SAL-PL-111m
stopped: reviewed
started: 2027-01-01T07:54:38Z
ended: 2027-01-01T08:07:39Z
branch: sal/tk-1283
base: 4a592201ed16a60864fe08ae06300b9112e061c9
tokens: 320288
by-model: claude-opus-5-6=99404, claude-sonnet-5-6=121480
budget: 0
---

# Task 20270101-1854-reviewed

## Task

> This step changes what agents are told, and two documents. The files below were read on the plan's branch. They are where to start, not a limit.
>
> ## The rule, the same in every text
>
> Work whose plan would be one building step, a gate and at most one follow-up is a task, not a plan. The task leaves the follow-up, where one is needed. The exception is where the person asked for a plan. Say it in each text for that text's reader, and keep the meaning the same. A follow-up is defined in `docs/salon/concepts/SAL-CN-7-plan.md`, "Human steps and landing": use that meaning.
>
> A task of no plan leaves a follow-up through its author, who calls `leave_follow_up` where the brief asks for one (`src/Salon.Core/LeaveFollowUp.cs`; `docs/salon/manual/workflows.md` describes it beside `describe_change`). So whoever writes the task's brief must ask for the follow-up in it: what to try or measure, how to tell good from bad and, for a measurement, after how many days.
>
> ## Where it goes in `src/Salon.Core/Texts/`
>
> - `plan-first.md`: one paragraph that says when a `{{plan}}` task comes first. Add the rule as the limit on that, and keep "Where the person asks for a plan, propose a `{{plan}}` task". `Desk.PlanFirst` (`src/Salon.Core/Desk.cs`) fills this text into `desk.md`, and only where the repository has the `plan` workflow.
> - `desk.md`, two places:
>   - The paragraph "A task is one piece of work that an agent can finish and check" ends with `{{planFirst}}`, so the Desk reads both texts together. Do not say the whole rule twice there. This paragraph is also read where there is no `plan` workflow.
>   - The paragraph "A [Salon] line may say that a task stopped because a step changed nothing, or cannot be done as asked" says that such a task was wrongly shaped, and "Do not propose the same thing again". A planner that returns a task's brief must not run into that: tell the Desk to read the reason with `{{taskStatus}}` and to put the brief to the person as an ordinary task.
> - `specialist.md`, "Shared plans": it now says that `{{proposeTool}}` proposes a task of any workflow, and that work of several tasks starts with a plan. Add the rule there, so that small work is proposed as a task of a building workflow. A Specialist's proposal that names no workflow is a `plan` task, so it must name one.
> - `owner-tool-propose-change.md`: the owner's text for `propose_change`. It says "Work past that number is a new plan". Say there that new work of this small shape is a task and not a new plan. An owner has no tool that proposes a task, so do not tell it to propose one. Work that belongs to the running plan is still a change to that plan.
> - `plan.md`: put it early, before the planner is told how to write the document. The planner finds the shape out after it has read the code. It then writes no plan, calls `cannot_do`, and gives in `reason` the brief of the task. The brief must stand alone: what is wanted, where, how to tell it is done, and any follow-up. Say that the Desk or the person then puts the brief up as a task. The reason has at most `CannotDo.LongestReason` characters (2000, `src/Salon.Core/CannotDo.cs`).
> - `review-plan.md`: one point in the list. A plan of that shape is a finding where the person did not ask for a plan. The reviewer checks "against nothing else" than that list, so the exception belongs in the same point. The finding says that the work is a task.
>
> ## What to watch
>
> - `PromptBuilder` (`src/Salon.Core/PromptBuilder.cs`, "If the work cannot be done") tells every author to call `cannot_do` for conflicting requirements or missing information, and to say in `reason` what prevents the work. `plan.md` must say that small work is a further reason for a planner, and what its `reason` holds. Leave the shared words of `PromptBuilder` as they are.
> - `plan.md` is filled in `src/Salon.Core/StepLibrary.cs` with `briefRule` alone. A placeholder without a value, and a value without a placeholder, are both refused. To give the limit, add a placeholder there from `CannotDo.LongestReason`, as `AgentReports.LongestReason` is given elsewhere, and do not write the number by hand.
> - `tests/Salon.Core.Tests/TextsTests.cs` reads the first match of several examples in `plan.md`: the `Territory:` line, the example step and `{after b; small}`. Add no earlier text that matches those patterns.
> - `tests/Salon.Core.Tests/TextRulesTests.cs` gives the rules for the texts: at most 25 words in a sentence, no semicolon, "the person" and never "the user", no "take in" or "go up", no condition that begins with "Had", "Were" or "Should", and no step named by its letter alone. It must pass as it is. It is the only test this step asks for. Write no test that restates the new words.
>
> ## Documents
>
> - `docs/salon/manual/workflows.md`: the passage that begins "Where the repository has the `plan` workflow, the Desk proposes it first", just before "A planner's questions". Add the rule, its exception, and what a planner does that finds such work. Further down, the passage on `cannot_do` ("Where requirements conflict or an author cannot meet them") says what a reason holds. Keep the two in agreement.
> - `docs/salon/concepts/SAL-CN-7-plan.md`: add the rule where a reader looks for what is a plan and what is not, such as by "Definition". Say that the plan's review holds to it and that `salon plan check` does not: this step adds no check.
>
> In your account, quote the rule as the Desk, a Specialist, a planner and a plan's reviewer are each told it. The person judges the step from your account and from the added lines that hold `cannot_do`, so name `cannot_do` in the lines that say what a planner does.
>
> The step's line, as the user approved it: **Agents propose small work as a task.** The texts `plan-first.md`, `desk.md`, `specialist.md` and `owner-tool-propose-change.md` in `src/Salon.Core/Texts/` say that one building step, a gate and at most a follow-up is a task, which leaves a follow-up where one is needed, unless the person asked for a plan. `plan.md` says that a planner who finds its work is such a task writes no plan and calls `cannot_do`, with the task's brief in the reason, within the 2000 characters of `CannotDo.LongestReason`, and that the Desk or the person puts the brief up as a task. `review-plan.md` has a finding for a plan of that shape where the person did not ask for a plan. The step adds the same rule to `docs/salon/manual/workflows.md`, in the passage that says when the Desk proposes the `plan` workflow first, and to `docs/salon/concepts/SAL-CN-7-plan.md`. `tests/Salon.Core.Tests/TextRulesTests.cs` passes, and no test restates the words.
>
> This is step SAL-PL-111m of the plan in docs/salon/plans/SAL-PL-111-follow-ups-and-landed-plans.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-6 (high) | passed: SAL-PL-111m is built and ticked: agents are now told that small work is a task, not a plan. `build` passed, and so did the selected first-tier tests, including `TextRulesTests`, unchanged. I added no tests.  **The rule as each agent is told it**  - **Desk** (`plan-first.md`, only where there is a `plan` workflow): "But work whose plan would be one building step, a gate and at most one follow-up is a task, not a plan. Propose such work as a task. The task leaves the follow-up, where one is needed. The exception is where the person asked for a plan." - **Desk** (`desk.md`, with or without that workflow): "Where the work needs one, ask for the follow-up in the task's description. Say what to try or measure, and how to tell good from bad. For a measurement, also say after how many days." - **Desk, when a planner stops:** "A planner also stops its task with `cannot_do` where the work is too small for a plan. Read the reason with `{{taskStatus}}`. The reason then holds the brief of a task. Put that brief to the person as an ordinary task, which is not the same thing again." - **Specialist:** "Work whose plan would be one building step, a gate and at most one follow-up is a task, not a plan. The exception is where the person asked for a plan… Propose small work as a task of a workflow that builds the work." It is also told to name that workflow, leave the follow-up and ask for it in `description`. - **Planner:** "Work whose plan would be one building step, a gate and at most one follow-up is a task, not a plan… The exception is where the person asked for a plan, as the task or the person's words show… Where the work is such a task, write no plan and call `cannot_do`." The brief goes in `reason`, within `CannotDo.LongestReason` characters, and "The Desk or the person then puts the brief up as a task." - **Plan reviewer:** "A plan of one building step, a gate and at most one follow-up is a finding where the person did not ask for a plan. Say in the finding that the work is a task, not a plan. The task and the person's words show whether the person asked." - **Plan owner:** "New work whose plan would be one building step, a gate and at most one follow-up is a task, not a new plan… Work that belongs to this plan is still a change to this plan."  `docs/salon/manual/workflows.md` and `SAL-CN-7` now say the same, and the concept says `salon plan check` does not check it.  **Beyond what was asked**  - The planner and reviewer can only learn that the person asked for a plan from the task. So the Desk and Specialists are now told to say so in a `plan` task's description. - In `specialist.md`, "A finding worth sharing goes through a plan" now also allows a task where the work is that small. Without this it contradicted the rule. - I changed `src/Salon.Core/StepLibrary.cs`, which the step's `Files:` item does not list, to fill the character limit into `plan.md` from `CannotDo.LongestReason`.  **One limit to know about:** if you start a `plan` task yourself for small work and don't say you want a plan, the planner may return it as a task. Saying you want a plan in the description avoids that.  **Not verified:** no agent has been run on the new wording. I did not run the plan review evals, because they cost money. Their briefs begin "Plan this:", so they should count as the person asking for a plan. | 121480 | b120c510 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-6 (high) | passed: - follow-up: Two plan review evals now hold a plan of the small shape   `src/Salon.Eval/Cases/review/keys.case.json` and `report.case.json` each have a plan of one building step and a gate. Their planted faults are others: `plan misstates the code` and `plan decides for the person`. Under the new point in `review-plan.md`, a reviewer may fail either plan for its shape and name the plan's document, which for `keys` is listed in `faulty`. The eval could then count the planted fault as found when it was missed. The briefs begin "Plan this:", which a reviewer may or may not read as the person asking for a plan. Saying in both briefs that the person asked for a plan, or giving each plan a second building step, would remove the doubt. `expiry`, the sound case, has two building steps and is not affected. - follow-up: The cannot_do tool still describes only blocked work   In `src/Salon.Tools.Mcp/McpToolServer.cs` the `reason` argument of `cannot_do` is described as "What stands in the way, and what would have to change for the work to be done." `plan.md` now tells a planner to put a task's brief there. `plan.md` says plainly that small work is a further reason, so the planner is not left without guidance, and the step did not ask for the tool's description to change. A few words there would make the two agree. - unverified: No planner or plan reviewer has run on the new words   No tool of this step runs an agent. To see the rule work, start a `plan` task for a change of one building step, without saying that a plan is wanted. Expect the task to escalate with a reason that says the work is a task and holds a brief that stands alone. Then expect the Desk to propose that brief as an ordinary task. Start the same task again with the words that the person asked for a plan, and expect a plan that the review does not fail for its shape. | 198808 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `ACF917A978FD6256`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 14,081 tests passed

## Tool calls

- implement attempt 1: `read_file` 20, `search_files` 15, `build` 1, `list_files` 1, `test` 1, `plan_step` 1
- review attempt 1: `read_file` 13, `search_files` 17, `test` 1, `list_files` 1

## Friction

- review finding: review attempt 1: passed with findings: "- follow-up: Two plan review evals now hold a plan of the small shape   `src/Salon.Eval/Cases/review/keys.case.json` and `report.case.json` each have a plan of one building step and a gate. Their planted faults are others: `plan misstates the code` and `plan decides for the person`. Under the new point in `review-plan.md`, a reviewer may fail either plan for its shape and name the plan's document, which for `keys` is listed in `faulty`. The eval could then count the planted fault as found when it was missed. The briefs begin "Plan this:", which a reviewer may or may not read as the person asking for a plan. Saying in both briefs that the person asked for a plan, or giving each plan a second building step, would remove the doubt. `expiry`, the sound case, has two building steps and is not affected. - follow-up: The cannot_do tool still describes only blocked work   In `src/Salon.Tools.Mcp/McpToolServer.cs` the `reason` argument of `cannot_do` is described as "What stands in the way, and what would have to change for the work to be done." `plan.md` now tells a planner to put a task's brief there. `plan.md` says plainly that small work is a further reason, so the planner is not left without guidance, and the step did not ask for the tool's description to change. A few words there would make the two agree. - unverified: No planner or plan reviewer has run on the new words   No tool of this step runs an agent. To see the rule work, start a `plan` task for a change of one building step, without saying that a plan is wanted. Expect the task to escalate with a reason that says the work is a task and holds a brief that stands alone. Then expect the Desk to propose that brief as an ordinary task. Start the same task again with the words that the person asked for a plan, and expect a plan that the review does not fail for its shape."

## Files reported changed

- `docs/salon/concepts/SAL-CN-7-plan.md`
- `docs/salon/manual/workflows.md`
- `src/Salon.Core/StepLibrary.cs`
- `src/Salon.Core/Texts/desk.md`
- `src/Salon.Core/Texts/owner-tool-propose-change.md`
- `src/Salon.Core/Texts/plan-first.md`
- `src/Salon.Core/Texts/plan.md`
- `src/Salon.Core/Texts/review-plan.md`
- `src/Salon.Core/Texts/specialist.md`
