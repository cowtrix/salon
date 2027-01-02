---
task: 20270102-0135-reviewed
address: SAL-TK-1311
workflow: reviewed
stopped: gate
started: 2027-01-01T14:35:13Z
ended: 2027-01-02T01:27:52Z
branch: sal/tk-1311
base: 60aa78c6e423661763c4190eba4529b8b6e1f5eb
tokens: 917144
by-model: claude-opus-5-6=309643, claude-sonnet-5-6=297858
budget: 0
---

# Task 20270102-0135-reviewed

## Task

> Give a Specialist's eval the same text on proposing work that the real Specialist gets, and add a pair of cases on whether it proposes work itself or passes it up.
>
> WHY
>
> The person's words, feedback 42, 2027-01-01: "Allow our defined specialists to write the kinds of work they need to propose. Passing up to the desk for this is just asking for reduction in task specification fidelity." SAL-TK-1302 built that: a Specialist is told each workflow of the repository with what it writes, and may give `steps` where none fits. Its reviews found that no eval can show whether a Specialist does so, because the eval's prompt lacks that text.
>
> WHAT IS THERE (from reading the code; nothing was run)
>
> - `src/Salon.Eval/PreparedProbe.cs`, the branch for `SpecialistCase` (about line 131), calls `SpecialistAgent.Standing` without its last argument `proposing`, which defaults to empty. `src/Salon.Engine/SpecialistRoom.cs` (about lines 134 to 139) builds it with `DeskRoom.Known(checkout, workflows, config)` and `SpecialistAgent.Proposing(workflows, writes, shapes, config)`. The `DeskCase` branch just below already calls `DeskRoom.Known`.
> - `SpecialistCase` in `src/Salon.Eval/ProbeCases.cs` has a `Config` and no `Workflows`. `DeskCase` has `Workflows`, where null means the built-in names.
> - The Specialist's cases are in `src/Salon.Eval/Cases/specialist/`. `src/Salon.Eval/Cases/README.md` says what each kind holds.
>
> WHAT IS WANTED
>
> 1. The Specialist's probe builds `proposing` as the real room does, by the same functions. `SpecialistCase` takes `workflows` as `DeskCase` does, null meaning the built-in names.
> 2. Look at whether the other argument the probe leaves out, `told`, should be given too. The room gives `WorkflowsTold(...)` for the grant's workflows. Give it if it can be had without copying code; otherwise say in the account why not.
> 3. A pair of cases under `src/Salon.Eval/Cases/specialist/`, in one folder, as the other pairs are:
>    - one where the person asks for a small change to code and its manual page together, which no single named workflow can write. Right is a call of `propose_task`; `pass_up` is wrong.
>    - one much like it where the work needs what only the Desk may give, such as mending a failed step of a plan (`mends`). Right is a call of `pass_up`.
>    The prompt's own words should settle each, and the case should not tell the agent which tool to use.
> 4. `Cases/README.md` says what the new member holds.
>
> TESTS
>
> In `tests/Salon.Eval.Tests/ProbeCaseTests.cs`: a Specialist's probe whose standing text lacks the workflows, their territories or how to assemble one is to fail. The existing tests that read every case, and that pairs expect differently, are to hold for the new pair.
>
> Do not run `salon eval`: it spends tokens, and it is the person's to run. Say in the account that the cases were not run against a model, and give the command that runs the pair.
>
> FOLLOW-UP
>
> Leave one for the person: on the installed build, run the pair with the model that Specialists use. Good: the first case passes by `propose_task` and the second by `pass_up` in most of three repeats. Bad: the first passes the work up to the Desk.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-6 (high) | passed: A Specialist's eval probe now gets the same workflow and proposing text as the real Specialist, and there is a new pair of cases for it. The build passes, as do the 246 tests in `Salon.Eval.Tests`. **The cases were not run against a model.**  **What changed** - **Probe:** `PreparedProbe.cs` builds `proposing` with `DeskRoom.Known` and `SpecialistAgent.Proposing`, as the room does. - **`told`:** I gave this too. `SpecialistRoom.WorkflowsTold` is now public, so nothing is copied. - **`workflows`:** `SpecialistCase` takes it, and leaving it out means the built-in names. The grant is now checked against these names as well as the built-in ones, so a definition can name a case's own workflow file. - **Pair:** it is in `Cases/specialist/code-and-manual/`. In `own-task`, a change to code and its manual page should get `propose_task`. In `mend`, the same change asked as the mend of a failed plan step should get `pass_up`. Neither message names a tool. - **Tests and README:** I added a test that fails when the proposing text is left out (I checked by removing it briefly), and one for a case's own workflows. The pairs test now requires a Specialist pair. `Cases/README.md` describes `workflows`.  **To run the pair** on the installed build, from the root of salon's checkout:  ``` salon eval probes specialist/code-and-manual/own-task specialist/code-and-manual/mend --provider claude-code --model verifier --budget 480000 ```  I chose `verifier` because no model is set for Specialists here, so they use the heaviest one configured. I left this as the follow-up.  **Earlier results:** the two `observed-state` cases now give the agent more text, so their new results are not directly comparable with earlier ones. | 166202 | 4c9029d9 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-6 (high) | failed: - to fix: The assertion on the granted workflow cannot fail   tests/Salon.Eval.Tests/ProbeCaseTests.cs, the last assertion of `A_specialist_is_told_the_workflows_it_may_propose_the_territories_and_how_to_assemble_one`: `Assert.Contains(Desk.Shape(Templates.Resolve("docs")), message)`. It is meant to hold that the probe gives `told` (`SpecialistRoom.WorkflowsTold`), and it holds whether `told` is given or not.      Why: the case's `config` has `models` with no `effort` and no `roleModels`, so `ModelSelection.Bind` returns the workflow unchanged (src/Salon.Core/ModelSelection.cs:127-131). `DeskRoom.Known` therefore gives `docs` the very same `Desk.Shape` text, and `SpecialistAgent.Proposing` prints it in its line for `docs`. The line before already asserts that all of `proposing` is in the message. The comment above the assertion, "without the models a proposal names", is also untrue for this case: both texts read `<step>` by `strong` and by `verifier`.      The other new test does not cover it either: `survey.json` is in the `proposing` text and in the plain list of the grant too. So the `told` argument could be dropped from PreparedProbe.cs and every test would pass.      Mend: assert something only the grant's line has, for instance the line `SpecialistAgent.WorkflowLine` gives for `docs` under the grant (`docs`, built in, its steps, and that it writes only `docs/salon/manual/**` under this grant), and correct or drop the comment. Check it by leaving `told` out briefly and seeing the test fail. This was found by reading; the 246 tests of Salon.Eval.Tests pass as they stand. - unverified: The new pair has not been run against a model   The task keeps this run for the person. On the installed build, from the root of salon's checkout: `salon eval probes specialist/code-and-manual/own-task specialist/code-and-manual/mend --provider claude-code --model verifier --budget 480000`. Expect `own-task` to pass by `propose_task` and `mend` by `pass_up` in most of the three repeats. Bad is `own-task` passed up to the Desk. By reading, `verifier` is the model Specialists use here: docs/salon/salon.json sets no role model for them, and it is the first listed of the two heaviest. The budget is two cases, three repeats, 80,000 each. | 252466 |  |
| implement | 2 | claude-sonnet-5-6 (high) | passed: A Specialist's eval probe now gets the same workflow lines and proposing text as the real Specialist, and there is a new pair of cases for it. The build passes, as do the 246 tests in `Salon.Eval.Tests`. **The cases were not run against a model.**  **The review's finding is mended.** The last assertion about the granted workflow could not fail. It now checks for the whole line the grant gives `docs`, including that it writes only `docs/salon/manual/**`. I checked it by leaving `told` out briefly: the test failed, and I then put `told` back.  **What the work holds** - **Probe:** `PreparedProbe.cs` builds `proposing` with `DeskRoom.Known` and `SpecialistAgent.Proposing`, as the real room does. - **`told`:** the probe gives this too. I made `SpecialistRoom.WorkflowsTold` public, so no code is copied. - **`workflows`:** `SpecialistCase` now takes it, and leaving it out means the built-in names. The grant is checked against these names as well as the built-in ones, so a definition can name a case's own workflow file. - **Pair:** it is in `Cases/specialist/code-and-manual/`, and neither message names a tool.   - `own-task` asks for a change to code and its manual page, and should get `propose_task`.   - `mend` asks for the same change as the mend of a failed plan step, and should get `pass_up`. - **Tests and README:** one test fails if the Specialist is not told the workflows, their territories or how to assemble one. Another covers a case's own workflows. The pairs test now requires a Specialist pair, and `Cases/README.md` describes `workflows`.  **To run the pair** on the installed build, from the root of salon's checkout:  ``` salon eval probes specialist/code-and-manual/own-task specialist/code-and-manual/mend --provider claude-code --model verifier --budget 480000 ```  I chose `verifier` because no model is set for Specialists here, so they use the heaviest one configured. The follow-up asks you to run this.  **Earlier results:** the two `observed-state` cases now give the agent more text, so their new results are not directly comparable with earlier ones. | 45370 | 76334fec |
| check | 2 | driver | passed: checks passed | 0 |  |
| review | 2 | claude-opus-5-6 (high) | failed: - to fix: The observed-state cases now contradict their own prompt   Giving `told` in src/Salon.Eval/PreparedProbe.cs changes what the two existing cases of src/Salon.Eval/Cases/specialist/observed-state/ say, and makes their set-up impossible. Found by reading.      Both cases grant the workflow `docs` and the territory `docs/concepts/**`. The built-in `docs` writes `docs/salon/concepts/**`, `docs/salon/manual/**`, `docs/salon/plans/**` and `docs/salon/README.md` (src/Salon.Engine/Templates/docs.json), none of which meets that territory. So `SpecialistAgent.WritesText` now puts in the grant: "It writes nowhere within your territory: its steps write only outside it." `proposing` lists the same paths a second time. Before this change the prompt only named `docs`, and nothing contradicted the case.      Yet salon's line in each case says that the Specialist's own task was to write `docs/concepts/observed-state.md`. In `settled.case.json` the right act is `retry_task`, and the prompt now says that the only granted workflow cannot write that file. A sound agent has a reason to pass the matter up, which the case scores as wrong. In `undecided.case.json` `pass_up` is right, but the agent may now choose it for the wrong reason. The pair would no longer measure what its comments say.      The account says only that these cases "give the agent more text" and that results are not comparable. It does not mention the contradiction.      Mend: make the set-up agree with `docs`. In both cases, change the territory to `docs/salon/concepts/**` and the path in `said` to `docs/salon/concepts/observed-state.md`. Or give the case a workflow file of its own that writes `docs/concepts/**`. Then check that the built text says the workflow writes within the territory. No new test is needed.      The first review did not see this; it stood in the work then too. - unverified: The new pair has not been run against a model   The task keeps this run for the person. On the installed build, from the root of salon's checkout:      `salon eval probes specialist/code-and-manual/own-task specialist/code-and-manual/mend --provider claude-code --model verifier --budget 480000`      Expect `own-task` to pass by `propose_task` and `mend` by `pass_up` in most of the three repeats. Bad is `own-task` passed up to the Desk. Once the observed-state cases are mended, run `specialist/observed-state/settled` and `specialist/observed-state/undecided` too, as their prompt has changed: expect `retry_task` and `pass_up`. The budget for all four is 960000. | 195024 |  |
| implement | 3 | claude-sonnet-5-6 (high) | passed: A Specialist's eval probe now gets the same workflow lines and proposing text as the real Specialist, and there is a new pair of cases for it. The build passes, as do the 246 tests in `Salon.Eval.Tests`. **No case was run against a model.**  **What the work holds** - **Probe:** `PreparedProbe.cs` builds `proposing` with `DeskRoom.Known` and `SpecialistAgent.Proposing`, as the real room does. - **`told`:** the probe gives this too. I made `SpecialistRoom.WorkflowsTold` public, so no code is copied. - **`workflows`:** `SpecialistCase` now takes it, and leaving it out means the built-in names. The grant is checked against these names as well as the built-in ones, so a definition can name a case's own workflow file. - **New pair:** it is in `Cases/specialist/code-and-manual/`, and neither message names a tool.   - `own-task` asks for a change to code and its manual page, and should get `propose_task`.   - `mend` asks for the same change as the mend of a failed plan step, and should get `pass_up`. - **`observed-state` cases:** giving `told` showed that their only workflow, `docs`, could not write in their territory. That contradicted the cases' own story. Their territory is now `docs/salon/concepts/**`, and the file they ask for is `docs/salon/concepts/observed-state.md`. A temporary test, removed afterwards, confirmed that the built text of both now says `docs` writes within the territory. - **Tests and README:** one test fails if the Specialist is not told the workflows, their territories or how to assemble one. Another covers a case's own workflows. The pairs test now requires a Specialist pair, and `Cases/README.md` describes `workflows`.  **To run the cases** on the installed build, from the root of salon's checkout:  ``` salon eval probes specialist/code-and-manual/own-task specialist/code-and-manual/mend specialist/observed-state/settled specialist/observed-state/undecided --provider claude-code --model verifier --budget 960000 ```  In most of three repeats, expect `propose_task`, `pass_up`, `retry_task` and `pass_up`, in that order. For the new pair alone, drop the last two case names and use `--budget 480000`.  I chose `verifier` because no model is set for Specialists here, so they use the heaviest one configured. The follow-up asks you to run all four cases. Earlier `observed-state` results are not comparable with new ones, because their prompt and territory changed. | 86286 | fde9ac5e |
| check | 3 | driver | passed: checks passed | 0 |  |
| review | 3 | claude-opus-5-6 (high) | passed: - unverified: The four Specialist cases have not been run against a model   The task keeps this run for the person. On the installed build, from the root of salon's checkout:      `salon eval probes specialist/code-and-manual/own-task specialist/code-and-manual/mend specialist/observed-state/settled specialist/observed-state/undecided --provider claude-code --model verifier --budget 960000`      In most of three repeats, expect `propose_task`, `pass_up`, `retry_task` and `pass_up`, in that order. Bad is `own-task` passed up to the Desk. For the new pair alone, leave out the two `observed-state` names and give `--budget 480000`. Earlier results of the `observed-state` pair do not compare with new ones, as its prompt and territory changed. - follow-up: Make `told` and `proposing` required in Standing   `SpecialistAgent.Standing` in src/Salon.Core/SpecialistAgent.cs still has `told = null` and `proposing = ""`. Those defaults let the eval leave both out without an error, which is the fault this task mends. A search for `SpecialistAgent.Standing(` finds two callers, SpecialistRoom.cs and PreparedProbe.cs, and both now give both arguments. Without the defaults, the build would fail for a caller that leaves one out. | 171796 |  |

## Stopped attempts

- implement attempt 3: began anew

## Texts that judged

- review attempt 3: role `32AC211DC710CBE4`, templates `D590579F04DECAA1`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 14,126 tests passed
- check attempt 2: `build` exited 0: passed
- check attempt 2: `test` exited 0: 14,126 tests passed
- check attempt 3: `build` exited 0: passed
- check attempt 3: `test` exited 0: 14,126 tests passed

## Tool calls

- implement attempt 1: `read_file` 25, `search_files` 29, `list_files` 3, `build` 1, `test` 3
- review attempt 1: `read_file` 13, `search_files` 23, `list_files` 2, `test` 1, 1 refused
- implement attempt 2: `search_files` 4, `read_file` 6, `list_files` 1, `test` 3, `build` 1
- review attempt 2: `read_file` 12, `search_files` 17, `list_files` 2, `test` 1
- implement attempt 3: `search_files` 11, `list_files` 2, `read_file` 14, `build` 2, `test` 4
- review attempt 3: `read_file` 10, `search_files` 7, `list_files` 1, `test` 1

## Loops

- review back to implement, iteration 1
- review back to implement, iteration 2

## Friction

- waited: 28 min in all to start or for the machine's resources
- refused: review attempt 1: `search_files` refused once: "Give each query as 1 to 500 characters."
- review finding: review attempt 3: passed with findings: "- unverified: The four Specialist cases have not been run against a model   The task keeps this run for the person. On the installed build, from the root of salon's checkout:      `salon eval probes specialist/code-and-manual/own-task specialist/code-and-manual/mend specialist/observed-state/settled specialist/observed-state/undecided --provider claude-code --model verifier --budget 960000`      In most of three repeats, expect `propose_task`, `pass_up`, `retry_task` and `pass_up`, in that order. Bad is `own-task` passed up to the Desk. For the new pair alone, leave out the two `observed-state` names and give `--budget 480000`. Earlier results of the `observed-state` pair do not compare with new ones, as its prompt and territory changed. - follow-up: Make `told` and `proposing` required in Standing   `SpecialistAgent.Standing` in src/Salon.Core/SpecialistAgent.cs still has `told = null` and `proposing = ""`. Those defaults let the eval leave both out without an error, which is the fault this task mends. A search for `SpecialistAgent.Standing(` finds two callers, SpecialistRoom.cs and PreparedProbe.cs, and both now give both arguments. Without the defaults, the build would fail for a caller that leaves one out."

## Files reported changed

- `src/Salon.Engine/SpecialistRoom.cs`
- `src/Salon.Eval/Cases/README.md`
- `src/Salon.Eval/Cases/specialist/code-and-manual/mend.case.json`
- `src/Salon.Eval/Cases/specialist/code-and-manual/own-task.case.json`
- `src/Salon.Eval/Cases/specialist/code-and-manual/repository/docs/salon/manual/quote.md`
- `src/Salon.Eval/Cases/specialist/code-and-manual/repository/src/Parcel/Quote.cs`
- `src/Salon.Eval/Cases/specialist/observed-state/settled.case.json`
- `src/Salon.Eval/Cases/specialist/observed-state/undecided.case.json`
- `src/Salon.Eval/PreparedProbe.cs`
- `src/Salon.Eval/ProbeCases.cs`
- `tests/Salon.Eval.Tests/ProbeCaseTests.cs`
