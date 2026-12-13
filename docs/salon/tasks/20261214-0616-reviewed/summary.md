---
task: 20261214-0616-reviewed
address: SAL-TK-376
workflow: reviewed
steps: SAL-PL-30f
stopped: reviewed
started: 2026-12-13T19:16:28Z
ended: 2026-12-13T19:53:14Z
branch: sal/tk-376
base: 5f4e43dc36314b1b7d0f962a34e44e8af706f497
tokens: 785293
by-model: claude-opus-5-5=211242, claude-sonnet-5-5=362809
budget: 0
---

# Task 20261214-0616-reviewed

## Task

> Let a gate offer to tick the steps of other plans: do what the step's line says. Read the plan first, `docs/salon/plans/SAL-PL-30-gates-show-and-ask.md` ("Decided", "The author's choices", especially "Which steps may be ticked" and "A plan done by hand"). The point: the person ticks nothing by hand. SAL-PL-30a to 30d and 30m are merged.
>
> Where the code stands:
> - `src/Salon.Core/PlanChoices.cs` already reads `Does:` lines (`PlanStep.Does`, `DoesLine`, by address or by ids in a file), checks them, and has `Plans.StepById`, which finds `- [ ] R9.` and `- [ ] **A1**` outside fenced blocks.
> - `GateChoice` (`src/Salon.Core/PlanRun.cs`) keeps the raw `Does:` lines and has no options for them. `ChoiceAnswered` takes one `Option`; logs already written must still read. `Said()` is what the plan's document, `salon plan show`, a step's task and the owner are given, so it must say several picks and none.
> - `GateChoice.Fits` drops an answer when the choice's options change. A gate shown again keeps its answers, also where a named step's line has changed or been ticked meanwhile.
> - `PlanLandings.Answer` and `Land` are in `src/Salon.Engine/PlanLandings.cs`; `Land` also lands choices answered away from a gate, which may be choices of ticks too. `src/Salon.Engine/GateQuoting.cs` records what a gate shows. `src/Salon.Cli/PlanCheck.cs` (`WriteChoice`) prints a choice. `Land` may be run by the server as well as by approve.
>
> SAL-PL-30e (the page offering choices) may run beside you, and the page's boxes for several picks are SAL-PL-30g: build no page control here, and keep edits to shared files (`PlanRun.cs`, `PlanView.cs`, `PlanCheck.cs`, `PlanLandings.cs`) narrow.
>
> Done when the line's behaviour holds, including SAL-CN-10, SAL-CN-8 (`docs/salon/concepts`) and `docs/salon/manual/commands.md`; tests on the simulated repository check the documents on the repository's branch after approving with some, all and none picked; and the build and tests pass.
>
> The step's line, as the user approved it: **The gate offers other plans' ticks.** A choice with `Does:` lines takes several answers, or none, with an option for every step named, however many there are. Each option quotes the named step's line, and says where the named step is the last open step of a plan without an address. `salon plan answer` takes several letters, or `none`, and `none` is an answer. On approve, `PlanLandings.cs` commits the picked ticks to the other plans' documents on the plan's branch, in a commit of their own, merged with the landing. A step written `- [ ] R9.` or `- [ ] **A1**` is found by that id; a new function in `Salon.Core` ticks the step, and nothing else in the file changes. A step ticked meanwhile, no longer found, or of a plan approved meanwhile, is not ticked, is said in the output and does not stop the landing. SAL-CN-10, SAL-CN-8 and `docs/salon/manual/commands.md` say so. Tests on the simulated repository check the documents on the repository's branch after approving with some, all and none picked.
>
> This is step SAL-PL-30f of the plan in docs/salon/plans/SAL-PL-30-gates-show-and-ask.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: `SAL-PL-30f` is built and ticked: a gate now offers to tick other plans' steps, and the approved ticks land with the gate. The build passed and the full test run passed with no failures.  **What it does** - A choice with `Does:` lines lists every named step as a lettered option (`a` to `z`, then `aa`). Each quotes the step's line, and notes when it is the only step left open in a plan without an address. - `salon plan answer` takes several letters (`a c` or `a,c`) or `none`, with optional words after them. - On approve, the picked steps are ticked in their documents, in a separate commit merged with the landing. A step that was ticked meanwhile, can't be found, or belongs to an approved plan is skipped. `salon plan decide` and `salon plan show` say why. - I updated SAL-CN-10, SAL-CN-8 and `commands.md`. The new tests are in `tests/Salon.Engine.Tests/PlanTickLandingTests.cs`.  **Choices I made that the step's line didn't settle** - **Words alone are refused** on a choice of ticks. Otherwise "the mopping is done" would count as an answer and tick nothing. - **A step of the plan's own** named in `Does:` is skipped at landing, because that plan is approved by then and ticks its own steps. - **"Last open step"** means the only unticked checkbox in the file. If you pick two steps that together finish a file, neither is marked.  **Limits** - The page doesn't offer these options yet; boxes for picking several are `SAL-PL-30g`. - If the server is cut off after merging but before recording the landing, the reasons for skipped ticks are lost. The ticks themselves are unaffected. - I didn't run the command line or server against a real repository; this was checked only on the simulated one. | 321332 | 8a0a4bed |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | failed: - Must fix. `docs/salon/concepts/SAL-CN-7-plan.md:73` still says "As built so far, a choice of ticks takes words only." This change makes that false: `PlanLandings.PickedOf` takes letters or `none` and refuses words alone. The concept now contradicts both the code and the new text of SAL-CN-10. The author could write `docs/salon/concepts/**`, and AGENTS.md says a concept is changed with the code. The matching sentence in SAL-CN-10 was removed and this one was missed. Remove it, or say in its place that SAL-CN-10 tells how a choice of ticks is answered. - Must fix. In `src/Salon.Engine/PlanLandings.cs`, `PickedOf` drops a valid pick without refusing when a later argument mixes it with a letter that is no option. With options a, b and c, `salon plan answer X a b,z` takes `a`, stops at `b,z` because not all its parts are letters, and keeps `b,z` as words. The stray-letter check refuses only an argument of exactly one character. The answer is recorded as "picked a, in words \"b,z\"", so `b` is not ticked at the landing. `a z` is refused, so `a b,z` should be too. The same gap lets an unknown two-letter option through where there are more than 26 options (`a zz`). Refuse a comma-separated argument in which some parts are options and others are not, and add a row for it to the test of refused answers. - Small, fix with the above. The command's own usage text, `src/Salon.Cli/Program.cs:65`, still gives only `salon plan answer <choice address> <letter or words>`. `docs/salon/manual/commands.md` and `salon plan show` now also give `<letters or none>`. Someone reading the usage text is not told that several letters or `none` can be given. - Not a reason to fail. Where the server is cut off after the merge and before the landing is recorded, `Land` records `LandingMerged` without `NotTicked`, so the reasons for skipped ticks are never shown. The author says so in their result. The ticks themselves are right. - Not a reason to fail. `OtherPlansTicks.DocumentOf` takes a plan's file name from the main checkout, not from the commit. Where the checkout is on a branch without that document, a step named by address is quoted as "not found" and is not ticked, though the landing's commit has it. - What I checked. I read the whole diff and the code around it, and ran `PlanTickLandingTests`: 6 passed. The rest of the step's line holds by reading and by those tests: an option for each step named, the quoted line and the last-open-step note, `none` as an answer, ticks in a commit of their own merged with the landing, answers kept when a named step changes, and skipped ticks said without stopping the landing. I did not run the command line or a server against a real git repository, and no test covers a choice of ticks asked away from a gate. | 274586 |  |
| implement | 2 | claude-sonnet-5-5 | passed: `SAL-PL-30f` is fixed after the review, the build and targeted tests pass, and it is already ticked in the plan, so I'm writing my final report now.  `SAL-PL-30f` is built and ticked: a gate now offers to tick other plans' steps, and the approved ticks land with the gate. The build passed after the review's fixes. I then ran the choice, plan-show and text-rule tests by name, 92 in all, with no failures. I didn't run the full first tier this attempt.  **What it does** - A choice with `Does:` lines lists every named step as a lettered option (`a` to `z`, then `aa`). Each quotes the step's line, and notes when it is the only step left open in a plan without an address. - `salon plan answer` takes several letters (`a c` or `a,c`) or `none`, with optional words after them. - On approve, the picked steps are ticked in their documents, in a separate commit merged with the landing. A step that was ticked meanwhile, can't be found, or belongs to an approved plan is skipped. `salon plan decide` and `salon plan show` say why. - I updated SAL-CN-10, SAL-CN-8 and `commands.md`. The new tests are in `tests/Salon.Engine.Tests/PlanTickLandingTests.cs`.  **Fixed after the review** - A list mixing real and unknown letters, such as `a b,z`, is now refused. Before, `b` was silently kept as words and not ticked. - SAL-CN-7 no longer says a choice of ticks takes words only. - The command's usage text now shows `<letters or none>`.  **Choices I made that the step's line didn't settle** - **Words alone are refused** on a choice of ticks. Otherwise "the mopping is done" would count as an answer and tick nothing. - **A step of the plan's own** named in `Does:` is skipped at landing, because that plan is approved by then and ticks its own steps. - **"Last open step"** means the only unticked checkbox in the file. If you pick two steps that together finish a file, neither is marked.  **Limits** - The page doesn't offer these options yet; boxes for picking several are `SAL-PL-30g`. - If the server is cut off after merging but before recording the landing, the reasons for skipped ticks are lost. The ticks themselves are unaffected. - A plan's file name is looked up in the main checkout. If the checked-out branch lacks that plan's document, a step named by address shows as "not found" and isn't ticked. - I didn't run the command line or server against a real repository; this was checked only on the simulated one. No test covers a choice of ticks asked away from a gate. | 41477 | 47a7c8e2 |
| check | 2 | driver | passed: checks passed | 0 |  |
| review | 2 | claude-opus-5-5 | passed: - The three findings of the last review that asked for a change are mended. `docs/salon/concepts/SAL-CN-7-plan.md:73` now says a choice of ticks takes letters or `none`. `PickedOf` in `src/Salon.Engine/PlanLandings.cs` refuses an argument that mixes options with letters that are none, and `PlanTickLandingTests` has a row for `a b,z`. The usage text in `src/Salon.Cli/Program.cs` gives `<letters or none>`. - Not a reason to fail. In `PickedOf`, words given unquoted after the letters can be read as letters. `salon plan answer X b a few left` picks `a` as well as `b`, because `a` is an option. `a I did it` is refused as having no option `I`. The command takes the rest of the line as words, and SAL-CN-10 says only "any words after them". The answer is recorded and can be changed until the gate is approved, so the person can put it right. SAL-CN-10 could say that such words are best quoted. - Not a reason to fail, and still so from the last review. Where the server is cut off after the merge and before the landing is recorded, `Land` can record `LandingMerged` without `NotTicked`, so the reasons for skipped ticks are not shown. The ticks themselves are right. The author says so. - Not a reason to fail, and still so from the last review. `OtherPlansTicks.DocumentOf` takes a plan's file name from the main checkout. Where the branch checked out has no such document, a step named by address is quoted as "not found" and is not ticked, though the commit has it. The author says so. - What I checked. I read the whole change and the landing, choice and source control code around it. The step's line holds, and the tick of SAL-PL-30f in the plan is right: an option for each step named, the quoted line and the last-open-step note, several letters or `none`, ticks in a commit of their own merged with the landing, and skipped ticks said without stopping the landing. The build passed, and so did the 149 tests I ran by name: the tick landings, choices, landings, questions and text rules. - What I could not verify. I did not run the command line or a server against a real git repository. No test covers a choice of ticks asked away from a gate; I checked that path by reading only. The page does not offer these options yet, which is left to SAL-PL-30g as the task says. | 147898 |  |

## Texts that judged

- review attempt 2: role `32AC211DC710CBE4`, templates `30799FE711FB4A56`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 7,167 tests passed
- check attempt 2: `build` exited 0: passed
- check attempt 2: `test` exited 0: 28 tests passed. It failed, then passed unchanged: run again were Salon.UI.Tests.PlaneScenePageTests.In_each_scene_of_a_mock_world_the_proxies_are_drawn_and_every_line_runs_between_marks_or_proxies_and_none_ends_at_the_bounds_edge alone.

## Tool calls

- implement attempt 1: `build` 2, `test` 4, `report` 1, `plan_step` 1
- review attempt 1: `test` 1
- implement attempt 2: `build` 1, `test` 1
- review attempt 2: `build` 1, `test` 1

## Session compressions

- implement attempt 1: 1

## Loops

- review back to implement, iteration 1

## Friction

- waited: 8 min in all to start or for the machine's resources
- review finding: review attempt 2: passed with findings: "- The three findings of the last review that asked for a change are mended. `docs/salon/concepts/SAL-CN-7-plan.md:73` now says a choice of ticks takes letters or `none`. `PickedOf` in `src/Salon.Engine/PlanLandings.cs` refuses an argument that mixes options with letters that are none, and `PlanTickLandingTests` has a row for `a b,z`. The usage text in `src/Salon.Cli/Program.cs` gives `<letters or none>`. - Not a reason to fail. In `PickedOf`, words given unquoted after the letters can be read as letters. `salon plan answer X b a few left` picks `a` as well as `b`, because `a` is an option. `a I did it` is refused as having no option `I`. The command takes the rest of the line as words, and SAL-CN-10 says only "any words after them". The answer is recorded and can be changed until the gate is approved, so the person can put it right. SAL-CN-10 could say that such words are best quoted. - Not a reason to fail, and still so from the last review. Where the server is cut off after the merge and before the landing is recorded, `Land` can record `LandingMerged` without `NotTicked`, so the reasons for skipped ticks are not shown. The ticks themselves are right. The author says so. - Not a reason to fail, and still so from the last review. `OtherPlansTicks.DocumentOf` takes a plan's file name from the main checkout. Where the branch checked out has no such document, a step named by address is quoted as "not found" and is not ticked, though the commit has it. The author says so. - What I checked. I read the whole change and the landing, choice and source control code around it. The step's line holds, and the tick of SAL-PL-30f in the plan is right: an option for each step named, the quoted line and the last-open-step note, several letters or `none`, ticks in a commit of their own merged with the landing, and skipped ticks said without stopping the landing. The build passed, and so did the 149 tests I ran by name: the tick landings, choices, landings, questions and text rules. - What I could not verify. I did not run the command line or a server against a real git repository. No test covers a choice of ticks asked away from a gate; I checked that path by reading only. The page does not offer these options yet, which is left to SAL-PL-30g as the task says."

## Files reported changed

- `docs/salon/concepts/SAL-CN-10-gate.md`
- `docs/salon/concepts/SAL-CN-7-plan.md`
- `docs/salon/concepts/SAL-CN-8-plan-step.md`
- `docs/salon/manual/commands.md`
- `src/Salon.Cli/PlanCheck.cs`
- `src/Salon.Cli/Program.cs`
- `src/Salon.Core/PlanQuestions.cs`
- `src/Salon.Core/PlanRun.cs`
- `src/Salon.Core/PlanTicks.cs`
- `src/Salon.Engine/GateQuoting.cs`
- `src/Salon.Engine/OtherPlansTicks.cs`
- `src/Salon.Engine/PlanLandings.cs`
- `src/Salon.Host/PlanMoves.cs`
- `tests/Salon.Engine.Tests/PlanTickLandingTests.cs`
