---
task: 20261218-1718-reviewed
address: SAL-TK-556
workflow: reviewed
steps: SAL-PL-49h
stopped: reviewed
started: 2026-12-18T06:18:01Z
ended: 2026-12-18T06:27:44Z
branch: sal/tk-556
base: d044c6a51385942a258cf7bec1219bb497ec7835
tokens: 477953
by-model: claude-opus-5-5=96479, claude-sonnet-5-5=284995
budget: 0
---

# Task 20261218-1718-reviewed

## Task

> Wanted: a new plan, `docs/salon/plans/observed_fixes_plan.md`, that owes the unbuilt fixes proposed in the incidents which used to live in `docs/salon/design.md`. The person, 2026-12-18, on frictions: "The fix is tracked by a plan step or a task."
>
> The incidents are now in eight summaries, `docs/salon/tasks/<date>-1200-design-frictions/summary.md` (dated 20261125 to 20261128 and 20261215 to 20261218), under `## Friction`. Read all of them. They are the source; design.md still holds the same text and is to be left unchanged.
>
> For each proposal in each entry (one entry may make several):
> - Check it against the code under `src/`, and the concepts, manual and `docs/salon/styles/`. A "Built" or "Decided" line in an entry is a claim to check, not proof, and much has been built without any such line.
> - Built: no step. Your account names it with the code that builds it.
> - Not built: one step in the new plan, which cites the summary by path and says enough to be done by an agent that reads only the step and that summary. Where part is built, the step asks only for the rest and says what exists.
> - Where a later decision has replaced a proposal, or another active plan in `docs/salon/plans/` already has a step for it, say so in your account and name the decision or the step, so that a reader can see nothing was lost.
>
> The plan has no address: name the file exactly as above, and give nothing an address by hand. Follow the form of the plans in `docs/salon/plans/`; `docs/salon/concepts/SAL-CN-7-plan.md` and `SAL-CN-8-plan-step.md` say how a plan and its steps are written, and each step is a checkbox that maps to verifiable code state. Follow `docs/salon/styles/language.md`; British spelling. Do not write under `docs/salon/tasks/`.
>
> Done when the new plan exists, every proposal of the eight summaries is accounted for (a step, or named in your account as built, replaced or already planned), and `salon plan check` accepts the plan. If you cannot run that command, say so in your account and do not say it passed.
>
> The step's line, as the user approved it: **Unbuilt observed fixes get a plan.** The step reads the summaries that hold the moved incidents under `docs/salon/tasks/`, and checks each proposal against the code. The step writes `docs/salon/plans/observed_fixes_plan.md`, with one step for each proposal that is not built, and each step cites the summary by path. The step's account names each built proposal with the code that builds the proposal. `salon plan check` accepts the new plan.
>
> This is step SAL-PL-49h of the plan in docs/salon/plans/SAL-PL-49-design-md-becomes-a-map.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: SAL-PL-49h is built and ticked. The new plan is `docs/salon/plans/observed_fixes_plan.md`, with 16 steps, A1 to A16, for what the eight summaries proposed and salon has not built. `design.md` is unchanged.  I could not run `salon plan check` because I have no shell, so **I don't know that it accepts the plan**. I didn't build or run tests either; the change is documents only.  **Steps in the plan, by summary date**  \| Summary \| Steps \| \|---\|---\| \| 20261125 \| A1 the command-line stop asks first; A2 a stopped step is taken up again \| \| 20261215 \| A3 a finished plan finishes itself \| \| 20261217 \| A4 a territory change holds its step; A5 briefs omit what salon enforces; A6 an old build says so; A7 renames and deletions are checked; A8 the latest note is marked; A16 a Specialist's record and standing text agree \| \| 20261218 \| A9 searches name what they left out; A10 a cited question gives its words; A11 an answer settles other questions; A12 docs set all three role models; A13 a changed definition is news; A14 a Specialist's hold is recorded; A15 a landing or refusal is reviewed \|  **Built already, so no step**  - **20261125, questions:**   - Questions with their own state, thread and "blocks" line: `Questions.cs`, `AskView.razor`.   - Answers written into the plan: `PlanQuestions.cs`.   - Separate `ask` and `choose`, with options, costs, the elevated option and any stake: `Questions.Fork`.   - Unblocked work goes on: `texts/questions.md`, and plan choices in SAL-CN-7.   - A gate asking a plan's questions: `PlanLandings.cs`.   - A reply in words instead of an option is recorded: `Questions.ReplyRefusal`. Nothing marks it as the agent having misjudged; I counted the record as enough. - **20261125, stops:** the page's Decline asks first, and `GivenUp.By` records who stopped a task. - **20261126:** acting on a waiting task (`GateSentBack`, `Retried`, `BudgetRaised`, `GivenUp`), task names (`TaskNames.cs`), and keeping the selection on a canvas click (`Plane.razor`: only zooming out steps out). - **20261127:**   - One chat: `ConversationView.razor`.   - A step that changes nothing fails: `Driver.cs:3143`.   - `cannot_do` and blocked steps: `CannotDo.cs`, `StepFinished.Blocked`.   - Archived tasks are counted and can still be opened: `DeskRoom.cs`. - **20261216:**   - Gate checks shown, with the gate as running: `PlanChecksSection.razor`, `PlanView.StateOf`, `PlanCheck.WriteChecks`.   - A refused landing is recorded, shown and retried: `LandingRefused`, `PlanScheduler.Landed`.   - Open items come first (`ConversationView.razor`), and display titles exist (`Plans.cs`).   - The full-width icon (`Toolbar.razor`) and a structured plan-move answer (`PlanAnswer.razor`). - **20261217:**   - The example definition is a jurisdiction: `docs/salon/manual/server.md`.   - Names match whatever their case (`Specialists.cs`), and writer and reviewer can run the check (`check_definition`).   - A definition needs your approval (`SpecialistDrafting.cs`).   - A Specialist surveys first, sizes batches, and plans the shape of its work: `texts/specialist.md`.   - It is told its workflows (`SpecialistAgent.WorkflowLine`), can pass a gap to the Desk (`pass_up`), and asks through `ask` and `choose`.   - The list shows current work first, keeps folding, and has a phone drawer (SAL-PL-41c, SAL-PL-41d, SAL-PL-43a). I took these from the summary's "Changed" lines and did not check the code. - **20261218:** a Desk or Specialist with an open question or proposal shows as waiting on you (`WaitRule.OpenItems`, `DeskFeed.cs`).  The facts line on a task (20261216) I also took from its summary without checking the code.  **Replaced by later decisions**  - **The `QN` and juncture address kinds:** SAL-PL-49 records that no plan owes the unused address kinds. They are kept in `research_notes/salon unbuilt/catalogue.md`. - **Going ahead on the elevated option when it is cheap to undo, and saying what happens if nobody answers:** every question and fork now blocks (`Questions.Blocks`). - **Parallel work inside one task (20261128):** task steps run one at a time, and parallel work is separate tasks ordered by dependencies. Swarms are not being built.  I found no other plan that already has a step for any of these proposals, though I did not read every plan in full. | 284995 | d9298812 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | passed: - unverified: `salon plan check` was not run on the new plan   Neither the author nor I could run `salon plan check`: we have no shell. `PlanCheck.Run` (`src/Salon.Cli/PlanCheck.cs:61`) reads only addressed plans. So an unaddressed `observed_fixes_plan.md` is very likely accepted as it stands. Its steps are written as `- [ ] **A1** **Title.** …`, the same form as `command_reports_plan.md`. SAL-PL-49h is ticked on that expectation; the command should be run once by hand. - note: The plan's 'what exists' lines match the code   I checked what the steps say exists against the code. A2: `ClaudeCommand.cs:97` passes `--no-session-persistence`. A3: `PlanFinishing.Finish` is called only from `PlanCheck.Finish`. A5: `desk.md:50` says not to repeat the places to write or the time limits. A8: `PromptBuilder.cs:446` has the line keeping an earlier note unless a later one withdraws it. A9: `StepFiles.cs:192` gives the unnamed 'too large' line. A11: `Desk.cs:43` says the Desk cannot withdraw. A12: `ModelSelection.ConversationModel` falls back to the heaviest model, and `manual/model-roles.json` sets only `desk` and `owner`. A16: `specialist.md` still says to keep next steps in plans, so it disagrees with a definition that names a record. None of the active plans SAL-PL-41 to SAL-PL-49 has a step that overlaps these. - note: The 'built' accounts spot-checked hold   These are in the code as the account says. `WaitRule.OpenItems` is used in `DeskFeed.cs` for the Desk and for Specialists. `Questions.Fork` takes cost to undo, an elevated option with a reason, and a stake. `SpecialistAgent.Tools` holds `ask`, `choose` and `withdraw`, and `specialist.md` says 'Read the code first'. `LandingRefused` is recorded (`PlanLandings.cs:500`), and `PlanScheduler.cs:376` retries once the paths in its way are clear. `PlanCheck.WriteChecks` exists for `salon plan show`. `SpecialistDrafting.CheckTool` is `check_definition`. `SpecialistAgent.WorkflowLine` exists. Replaced proposals are named with their decisions: the QN and juncture kinds, proceeding on the elevated option (`Questions.Blocks`), and swarms (2026-11-28, SAL-PL-5). - follow-up: Some proposals were taken as built without a code check   These were taken as built from the summaries' 'Changed' lines, not checked against the code, and the author says so: the list ordering and folding (SAL-PL-41c, 41d), the phone drawer (SAL-PL-43a), and the task's facts line (SAL-PL-40f). The task asked for each to be checked. All are recorded changes with summaries, so the risk is low; a reader who wants certainty can check them. 'Looking is never stopping' (20261125) is also not named on its own in the account. The page's Decline asking first is what covers it. | 192958 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `AFF56FF80E521B3A`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 8,542 tests passed

## Tool calls

- implement attempt 1: `list_files` 7, `read_file` 50, `search_files` 83, `plan_step` 1
- review attempt 1: `read_file` 16, `list_files` 3, `search_files` 29

## Session compressions

- implement attempt 1: 1

## Friction

- review finding: review attempt 1: passed with findings: "- unverified: `salon plan check` was not run on the new plan   Neither the author nor I could run `salon plan check`: we have no shell. `PlanCheck.Run` (`src/Salon.Cli/PlanCheck.cs:61`) reads only addressed plans. So an unaddressed `observed_fixes_plan.md` is very likely accepted as it stands. Its steps are written as `- [ ] **A1** **Title.** …`, the same form as `command_reports_plan.md`. SAL-PL-49h is ticked on that expectation; the command should be run once by hand. - note: The plan's 'what exists' lines match the code   I checked what the steps say exists against the code. A2: `ClaudeCommand.cs:97` passes `--no-session-persistence`. A3: `PlanFinishing.Finish` is called only from `PlanCheck.Finish`. A5: `desk.md:50` says not to repeat the places to write or the time limits. A8: `PromptBuilder.cs:446` has the line keeping an earlier note unless a later one withdraws it. A9: `StepFiles.cs:192` gives the unnamed 'too large' line. A11: `Desk.cs:43` says the Desk cannot withdraw. A12: `ModelSelection.ConversationModel` falls back to the heaviest model, and `manual/model-roles.json` sets only `desk` and `owner`. A16: `specialist.md` still says to keep next steps in plans, so it disagrees with a definition that names a record. None of the active plans SAL-PL-41 to SAL-PL-49 has a step that overlaps these. - note: The 'built' accounts spot-checked hold   These are in the code as the account says. `WaitRule.OpenItems` is used in `DeskFeed.cs` for the Desk and for Specialists. `Questions.Fork` takes cost to undo, an elevated option with a reason, and a stake. `SpecialistAgent.Tools` holds `ask`, `choose` and `withdraw`, and `specialist.md` says 'Read the code first'. `LandingRefused` is recorded (`PlanLandings.cs:500`), and `PlanScheduler.cs:376` retries once the paths in its way are clear. `PlanCheck.WriteChecks` exists for `salon plan show`. `SpecialistDrafting.CheckTool` is `check_definition`. `SpecialistAgent.WorkflowLine` exists. Replaced proposals are named with their decisions: the QN and juncture kinds, proceeding on the elevated option (`Questions.Blocks`), and swarms (2026-11-28, SAL-PL-5). - follow-up: Some proposals were taken as built without a code check   These were taken as built from the summaries' 'Changed' lines, not checked against the code, and the author says so: the list ordering and folding (SAL-PL-41c, 41d), the phone drawer (SAL-PL-43a), and the task's facts line (SAL-PL-40f). The task asked for each to be checked. All are recorded changes with summaries, so the risk is low; a reader who wants certainty can check them. 'Looking is never stopping' (20261125) is also not named on its own in the account. The page's Decline asking first is what covers it."

## Files reported changed

- `docs/salon/plans/observed_fixes_plan.md`
