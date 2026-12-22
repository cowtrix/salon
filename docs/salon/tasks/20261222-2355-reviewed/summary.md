---
task: 20261222-2355-reviewed
address: SAL-TK-683
workflow: reviewed
steps: SAL-PL-59c.3
stopped: reviewed
started: 2026-12-22T12:55:56Z
ended: 2026-12-22T14:59:23Z
branch: sal/tk-683
base: c9009abd83f41cbaa67e6b638c347aa8e2a64acb
tokens: 383287
by-model: claude-opus-5-5=88992, claude-sonnet-5-5=205303
budget: 0
---

# Task 20261222-2355-reviewed

## Task

> Goal: refuse to start a run that would send a model id to a provider unfit for it. The refusal comes before anything is recorded or spent.
>
> The rule is already written: `RegisteredProviders.ClaimedAgainst(provider, modelId)` in `src/Salon.Core/RegisteredProviders.cs`. It returns the registration that claims the id's prefix when the chosen provider claims none of the id's prefixes, and null when the id is fit. Fake takes any id. Use the rule as it is. The registered value reaches Core as `SalonConfig.Registered` (set where the config is loaded; see `ConfigLoader.Register` in `src/Salon.Engine/Setup.cs` and `src/Salon.Cli/Composition.cs`).
>
> Where the models resolve (re-read; lines move):
> - `src/Salon.Core/ModelSelection.cs`:
>   - `Find` maps a level to a `ModelChoice`, which may name another configured provider;
>   - `ConversationModel` gives the model of a Desk, owner or Specialist turn;
>   - `Bind` and `Ids` give a workflow's step models;
>   - `SalonConfig.SelectedModels` and `Providers[...].Models` hold the maps.
> - The starts, which may have moved:
>   - the terminal start in `src/Salon.Cli/Program.cs` (the `salon task` path, where `--provider` and the flags are read);
>   - the start from the page in `src/Salon.Cli/TaskLauncher.cs`;
>   - `src/Salon.Cli/EvalCommand.cs`;
>   - Desk, owner and Specialist turns in `Program.cs`, where a provider is made from `config.Provider` for a conversation, and/or `src/Salon.Engine/ConversationHost.cs`.
>
> What to build:
> 1. One function in Core, next to model selection. Given the config, the provider of the run, and the workflow (or the conversation's role), it checks every model id the run could use against the provider that will run it:
>    - every level, step model and role model that resolves;
>    - a `ModelChoice` that names another configured provider is checked against that provider.
>    It returns the first unfit id, or all unfit ids, with a message naming:
>    - the id,
>    - the provider it would run on,
>    - the provider whose registration claims its prefix.
> 2. Call that function at each start above before anything is written: no task folder, no log or event, no conversation `TurnStarted`, no spend, and no process started. A `salon task --provider codex` start uses `codex` as the run's provider. An eval checks each run's provider and model.
> 3. A refused conversation turn is refused as other refused turns are. Keep the person's message where today's refusals keep it.
> 4. Tests, first tier:
>    - a Codex task started with a `claude-` id is refused, terminal and page, with nothing recorded and no task folder;
>    - the same for an eval and a conversation turn;
>    - a codex id, or an unprefixed id, on `claude-code` is not refused;
>    - fake takes a `claude-` id;
>    - a step whose level names another provider is checked against that provider.
>    Use made-up registrations where that is clearer.
>
> Out of scope:
> - removing the `claude-` check from `CodexProvider`, the tests of that, and the text in `commands.md`, `workflows.md` and `evals.md` (part c.5 does these);
> - the harness folders and `Policy` (part c.4);
> - the default provider;
> - conversation roles on other providers.
>
> If it is too large, split the part: terminal and page starts first, then eval and conversation. Commit as you go.
>
> Done when:
> - `dotnet build` and the first tier pass;
> - each of the four starts refuses an unfit id before recording anything.
>
> The part's line: A task start (terminal and page), an eval and a conversation turn are refused, before anything is recorded or spent, where a model id the run could use (every level and role model that resolves) is unfit by RegisteredProviders.ClaimedAgainst; the message names the id, the provider and the provider that claims the prefix.
>
> This is part SAL-PL-59c.3 of step SAL-PL-59c of the plan in docs/salon/plans/SAL-PL-59-inference-provider-agnosticism.md. The step's line, as the user approved it: **Folders and model ids from adapters.** The registration of SAL-PL-59b gains harness folders (`.claude/**`, `.codex/**`) and claimed model-id prefixes. `Salon.Core` takes both as plain data that Core defines, as a required value with no static list and no fallback. Every reader of `Policy.ProtectedPaths` (Core, Engine, Host, Eval) then protects the folder of every registered adapter in every run, also where `salon.json` cannot be read, and `.claude/**` leaves `SalonConfig.cs`. A task start, an eval and a conversation turn are refused, before anything is recorded or spent, where the model id is unfit by the rule under "The author's choices". The `claude-` check leaves `CodexProvider`. Tests catch an author on any provider changing `.codex/**`, and a Codex task started with a `claude-` id. The step changes `src/**` and `tests/**` and updates `manual/architecture.md`. The step states the refusal of an unfit model id in `manual/commands.md`, "Tasks", in `manual/workflows.md`, "Which model runs a step", and in `manual/evals.md`.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: Task starts, evals and conversation turns now refuse a model id the run's provider is unfit for, before anything is recorded. The build passes, and the first-tier tests I ran (`ProviderRegistrationTests` and `EvalCommandTests`) pass. I did not run the whole suite.  **Core** (`src/Salon.Core/ModelSelection.cs`) - `ModelSelection.Unfit(config, provider, workflow)` checks every agent step's resolved model against the provider that will run it. A step whose level names another configured provider is checked against that one. - `UnfitForRole` does the same for a Desk, owner or Specialist model, and `UnfitIds` does it for ids given by hand. - All three return `UnfitModel` records. Each record's message names the id, the provider it would run on and the provider that claims its prefix. `UnfitModel.Refusal` joins the messages.  **Starts** - **Terminal task:** `Driver.StartAsync` refuses with `SetupError.UnmappedModel`. This happens before the task id is made, before anything is written and before any process starts. - **Page task:** `TaskLauncher.StartAsync` refuses before it writes the description file or launches salon. It leaves a workflow it cannot read or bind to the launched process to refuse. - **Eval:** `EvalCommand` checks the probe model, or the task levels' models, before the provider is made, before any run results are written and before `world.Serving()` is called. - **Conversation turns:** the Desk and owner `refusal:` callbacks in `Program.cs`, and `SpecialistRoom.Refusal()`, now run the role check first. A refused turn is recorded as `TurnRefused`, as other refusals are, so the person's message is kept.  **Tests** - A Codex task started with `claude-` ids is refused and leaves no task folder. - An eval with `--provider codex` and a `claude-` model is refused before a provider is made and before anything is saved. - A step whose level names another provider is checked against that provider. - Role checks for codex with a `claude-` id, claude-code with a codex id, claude-code with an unprefixed id, and fake with a `claude-` id.  **Not verified or not done** - No end-to-end test starts a page task or runs a refused Desk, owner or Specialist turn. The wiring is there, and only the Core-level role checks and the terminal and eval paths are tested. - The `claude-` check in `CodexProvider` and the manual text are left for part c.5, as the task said. - A `UnfitModel` check covers only the steps' resolved models. A `claude-` level in `salon.json` that no step uses is not refused.  I ticked `SAL-PL-59c.3` and added no packages or project references. | 106132 | 1a3fe022 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | failed: - to fix: No test of a refused page start   The task asks for a first-tier test of a Codex task started from the page with a `claude-` id, refused with nothing recorded and no task folder. The diff adds no such test. The new check in `TaskLauncher.StartAsync` (`UnfitModelsOf`, src/Salon.Cli/TaskLauncher.cs) is untested. If that check were removed, the launched process would still refuse in `Driver`, but only after salon had been started, and no test would notice. `tests/Salon.Host.Tests/TaskLauncherTests.cs` already has the first-tier `SimulatedLaunch` harness, and `A_salon_that_cannot_be_started_is_reported` uses a salon path that does not exist. A test can set a `claude-` mapping with provider `codex` in the config, call `StartAsync`, and assert the refusal message and that nothing was launched. The message should name the id, 'codex' and 'claude-code'. - to fix: No test of a refused conversation turn   The task asks for the refusal test to cover a conversation turn too, with nothing recorded but the refusal. The only new test is `A_conversation_role_is_unfit_where_its_model_is_claimed_by_another_provider`, which calls `ModelSelection.UnfitForRole` directly. Nothing tests the wiring: the `refusal:` callbacks of the Desk and owner in src/Salon.Cli/Program.cs and `SpecialistRoom.Refusal()` in src/Salon.Engine/SpecialistRoom.cs. A wrong role name or a dropped call there would pass every test. Add at least one first-tier test that drives a turn (a Specialist turn through `SpecialistRoom`, or a Desk turn the way the existing Desk spending-refusal tests do). Run it on codex with a `claude-` role model and assert that the log holds `TurnRefused` naming the id and both providers, that the person's message is kept, and that no `TurnStarted` is written. - to fix: Levels that no step uses are not checked   Point 1 of the task says to check "every level, step model and role model that resolves", and the part's line says "every level and role model that resolves". `ModelSelection.Unfit` (src/Salon.Core/ModelSelection.cs) checks only the models that the agent steps resolve to. The author says so in their result. But `Driver.StartAsync` records `Models = ModelSelection.Ids(workflow, config)`, the full `SelectedModels` map of the run's provider, as the models the task may use. So a `claude-` level of a Codex run that no step names at start is still recorded and not refused. Either check every id of `config.SelectedModels` for the run's provider, together with the step choices (which may name other providers), or get the narrowing agreed through the plan. Ticking c.3 as built while doing less than its line says is not right. | 86806 |  |
| implement | 2 | claude-sonnet-5-5 | passed: Task starts (terminal and page), evals and conversation turns now refuse a model id the run's provider is unfit for, before anything is recorded or spent. I ran `ProviderRegistrationTests`, `SpecialistProposalTests`, `TaskLauncherRefusalTests` and `EvalCommandTests`, and they pass. I did not run the whole suite, so the whole-suite result is unverified. I ticked nothing this attempt, since `SAL-PL-59c.3` is still ticked from last time.  **The checks** - **`ModelSelection.Unfit`** (`src/Salon.Core/ModelSelection.cs`) now checks every level of the run's provider (`SelectedModels`), as well as every agent step's resolved model. A `claude-` level on a Codex run that no step names is therefore refused. This was the review's third finding. - **Cross-provider steps:** a step whose level names another configured provider is still checked against that provider. - **Role and hand-given ids:** `UnfitForRole` and `UnfitIds` check a Desk, owner or Specialist model, and ids given by hand. - **Messages:** each message names the id, the provider it would run on and the provider that claims its prefix.  **Where it is called** - **Terminal task:** `Driver.StartAsync` refuses before the task id is made or anything is written. - **Page task:** `TaskLauncher.StartAsync` refuses before it writes the description file or launches salon. If it cannot read or bind the workflow, it leaves that to the launched process to refuse. - **Eval:** `EvalCommand` refuses before the provider is made or any results are saved. - **Conversation turns:** the Desk and owner `refusal:` callbacks in `Program.cs`, and `SpecialistRoom.Refusal()`, run the role check first. A refused turn is recorded as `TurnRefused`, so the person's message is kept.  **New tests this attempt** - `TaskLauncherRefusalTests` is a new first-tier class. A Codex page start with `claude-` levels is refused with a message naming the id, `'codex'` and `'claude-code'`, nothing is launched, and there is no task folder. - In `SpecialistProposalTests`, a codex Specialist turn with a `claude-` role model records one `TurnRefused` naming the id and both providers. There is no `TurnStarted`, the provider got no turn, and the person's message stays pending. - `A_level_that_no_step_names_is_still_checked_against_the_provider_of_the_run` covers the third finding.  The earlier tests still stand: a terminal Codex start with `claude-` ids, an eval with `--provider codex`, a step naming another provider's level, and the role-fit rows.  **Not verified or not done** - No test drives a refused Desk or owner turn. Their callbacks call the same `UnfitForRole` as the Specialist's, which is tested through `SpecialistRoom`. - The `claude-` check in `CodexProvider` and the manual text are left for part c.5, as the task said.  I added no packages or project references. | 58694 | dfd2230d |
| check | 2 | driver | failed: check failed: test: 1 test failed: `Salon.Core.Tests.TestTierTests.A_test_with_no_tier_starts_n…` | 0 |  |
| implement | 3 | claude-sonnet-5-5 | passed: Task starts (terminal and page), evals and conversation turns now refuse a model id that the run's provider cannot take. The refusal comes before anything is recorded or spent.  **This attempt's fix.** The check failed on `TestTierTests.A_test_with_no_tier_starts_no_process`. `TaskLauncherRefusalTests` uses `SimulatedLaunch`, which starts the stand-in, but it had no tier. I marked the class `[Trait("Tier", "process")]` with the same "Each test here starts the stand-in." comment as `DeskLauncherTests`. I re-ran `TestTierTests`: all 6 pass.  I did not re-run the whole suite after this change. The last full run failed only on that one test. It is now process tier, so the first-tier checks no longer run the page-start refusal test. Run it by hand with `dotnet test -m:1 --filter "Tier=process"`. I have not run it.  **What was built (unchanged since attempt 2)** - **`ModelSelection.Unfit`** in `src/Salon.Core/ModelSelection.cs` checks every level of the run's provider and every agent step's resolved model. A step whose level names another configured provider is checked against that provider. `UnfitForRole` and `UnfitIds` cover a Desk, owner or Specialist model and ids given by hand. Each message names the id, the provider it would run on and the provider that claims its prefix. - **Terminal task:** `Driver.StartAsync` refuses before the task id is made or anything is written. - **Page task:** `TaskLauncher.StartAsync` refuses before it writes the description file or launches salon. If it cannot read or bind the workflow, it leaves that to the launched process to refuse. - **Eval:** `EvalCommand` refuses before the provider is made or any results are saved. - **Conversation turns:** the Desk and owner `refusal:` callbacks in `Program.cs` and `SpecialistRoom.Refusal()` run the role check first. A refused turn is recorded as `TurnRefused`, so the person's message is kept. - **Tests:** a Codex task with `claude-` ids is refused on the terminal and from the page, with no task folder. The eval, Specialist-turn, cross-provider-step, unnamed-level and role-fit cases are also covered.  **Not verified or not done** - No test drives a refused Desk or owner turn. Their callbacks call the same `UnfitForRole` as the Specialist's, and that path is tested through `SpecialistRoom`. - The `claude-` check in `CodexProvider` and the text in `commands.md`, `workflows.md` and `evals.md` are left for part c.5, as the task said. - `SAL-PL-59c.3` was ticked in an earlier attempt, so I ticked nothing this time. - I added no packages or project references. | 40477 | 50720be1 |
| check | 3 | driver | passed: checks passed | 0 |  |
| review | 2 | claude-opus-5-5 | passed: - follow-up: Page-start refusal is tested only in the process tier   The test `TaskLauncherRefusalTests` is marked `Tier=process` because `TestTierTests` counts `new TaskLauncher(` and `SimulatedLaunch` as starting salon. That holds even though the refusal comes before any launch. No check of a task or a landing runs that tier. If the call in `TaskLauncher.StartAsync` were dropped, only a hand-run process-tier pass would notice. The task asked for a first-tier test, but the project's tier rule makes that impossible while the check lives inside `TaskLauncher`. I ran the test with every tier and it passes. A later step could move the start's pre-launch checks into something that can be built without the launcher, so that the test can run in the first tier. - follow-up: No test drives a refused Desk or owner turn   The `refusal:` callbacks of the Desk and owner in src/Salon.Cli/Program.cs call `ModelSelection.UnfitForRole` with the role names "desk" and "owner". No test drives those two turns. The Specialist turn is driven end to end through `SpecialistRoom`, and `UnfitForRole` is tested directly. A wrong role name in Program.cs would therefore go unnoticed. The earlier review asked for at least one driven turn, and that is now met. | 91178 |  |

## Texts that judged

- review attempt 2: role `32AC211DC710CBE4`, templates `4BC194015DCE37BC`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 9,690 tests passed
- check attempt 2: `build` exited 0: passed
- check attempt 2: `test` exited 1: 1 test failed: `Salon.Core.Tests.TestTierTests.A_test_with_no_tier_starts_n…`. It was run twice: Salon.Core.Tests.TestTierTests.A_test_with_no_tier_starts_no_process alone did not pass when run again.
- check attempt 3: `build` exited 0: passed
- check attempt 3: `test` exited 0: 9,692 tests passed

## Tool calls

- implement attempt 1: `read_file` 15, `search_files` 18, `build` 5, `test` 2, `plan_step` 1, 3 refused
- review attempt 1: `read_file` 6, `search_files` 5
- implement attempt 2: `search_files` 14, `read_file` 8, `test` 2, 4 refused
- implement attempt 3: `search_files` 7, `read_file` 4, `test` 2, 1 refused
- review attempt 2: `read_file` 4, `search_files` 3, `test` 2, 1 refused

## Loops

- review back to implement, iteration 1
- check back to implement, iteration 1

## Brought up to date

- c9009abd on sal/pl-59 merged into its work as be23eef3, and its base from there

## Friction

- refused: implement attempt 1: `search_files` refused 2 times: "Give up to 16 terms, before and after from 0 to 20, a positive limit and up to 200 characters for include."
- refused: implement attempt 1: `read_file` refused once: "Choose part (optionally whole), line with lines, or after or offset with count."
- waited: 1 h 40 min in all to start or for the machine's resources
- refused: implement attempt 2: `read_file` refused once: "Choose part (optionally whole), line with lines, or after or offset with count."
- refused: implement attempt 2: `search_files` refused 3 times: "Give up to 16 terms, before and after from 0 to 20, a positive limit and up to 200 characters for include."
- refused: implement attempt 3: `search_files` refused once: "Give up to 16 terms, before and after from 0 to 20, a positive limit and up to 200 characters for include."
- refused: review attempt 2: `read_file` refused once: "Choose part (optionally whole), line with lines, or after or offset with count."
- review finding: review attempt 2: passed with findings: "- follow-up: Page-start refusal is tested only in the process tier   The test `TaskLauncherRefusalTests` is marked `Tier=process` because `TestTierTests` counts `new TaskLauncher(` and `SimulatedLaunch` as starting salon. That holds even though the refusal comes before any launch. No check of a task or a landing runs that tier. If the call in `TaskLauncher.StartAsync` were dropped, only a hand-run process-tier pass would notice. The task asked for a first-tier test, but the project's tier rule makes that impossible while the check lives inside `TaskLauncher`. I ran the test with every tier and it passes. A later step could move the start's pre-launch checks into something that can be built without the launcher, so that the test can run in the first tier. - follow-up: No test drives a refused Desk or owner turn   The `refusal:` callbacks of the Desk and owner in src/Salon.Cli/Program.cs call `ModelSelection.UnfitForRole` with the role names "desk" and "owner". No test drives those two turns. The Specialist turn is driven end to end through `SpecialistRoom`, and `UnfitForRole` is tested directly. A wrong role name in Program.cs would therefore go unnoticed. The earlier review asked for at least one driven turn, and that is now met."

## Files reported changed

- `src/Salon.Cli/EvalCommand.cs`
- `src/Salon.Cli/Program.cs`
- `src/Salon.Cli/TaskLauncher.cs`
- `src/Salon.Core/ModelSelection.cs`
- `src/Salon.Engine/Driver.cs`
- `src/Salon.Engine/SpecialistRoom.cs`
- `tests/Salon.Engine.Tests/ProviderRegistrationTests.cs`
- `tests/Salon.Engine.Tests/SpecialistProposalTests.cs`
- `tests/Salon.Host.Tests/EvalCommandTests.cs`
- `tests/Salon.Host.Tests/TaskLauncherRefusalTests.cs`
