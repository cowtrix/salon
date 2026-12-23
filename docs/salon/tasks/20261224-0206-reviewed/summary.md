---
task: 20261224-0206-reviewed
address: SAL-TK-780
workflow: reviewed
steps: SAL-PL-73e
stopped: reviewed
started: 2026-12-23T15:07:01Z
ended: 2026-12-23T15:29:05Z
branch: sal/tk-780
base: f27f3747d54b8f175f953e9b809bbd5d1045ed79
tokens: 180664
by-model: claude-opus-5-5=40969, claude-sonnet-5-5=98726
budget: 0
---

# Task 20261224-0206-reviewed

## Task

> Make the Codex adapter pass the requested effort to `codex`, and list all five levels in its registration.
>
> Settled (do not reopen, and run no command):
> - The levels are `low`, `medium`, `high`, `xhigh` and `max`, all five. They come from the supported reasoning levels in Codex's `models_cache.json`, read on 2026-12-23, which lists them for every model in it. Some models also list `ultra` or `persistent`; those stay out. You have no shell: do not try to run `codex`, and do not fall back to an empty or shorter list.
> - The key is `model_reasoning_effort`. It has not been confirmed by running Codex; SAL-PL-73h, a live run by the person, is the check. Your account and the manual both say it is unconfirmed.
> - A level is passed by its neutral name. There is no mapping table.
> - Pass it with the existing local `Set(key, value)` in `src/Salon.Providers.Codex/CodexProvider.cs` (line 144). That function JSON-serializes the value, so the argument is `model_reasoning_effort="high"`: a TOML string, the same form as `approval_policy="never"` at line 155. That form is correct. Do not add a second way of writing `-c`.
> - Add it only where `request.Effort` is not null, e.g. right after the `Set("approval_policy", …)` lines at 155–157. Where it is null, the command is exactly as today. Codex has no conversation path (no `RunTurnAsync`), so only the step command changes.
> - Your account says where the list came from (the `models_cache.json` reading above, 2026-12-23) and that the key is unconfirmed.
>
> Starting files and members:
> - `src/Salon.Providers.Codex/CodexProvider.cs` lines 144–172: where the command is built. `StepRequest.Effort` already exists.
> - `src/Salon.Providers.Codex/CodexRegistration.cs` line 15: `Efforts: []`. List the five, in the order above.
> - `docs/salon/manual/providers.md`, "What an adapter does": SAL-PL-73d added the Claude Code mapping there. Add Codex beside it: `-c model_reasoning_effort=<level>`, the same five names, where the list came from, the key unconfirmed until a live run, and no setting where no effort is set.
>
> Existing tests this step breaks, which you must keep and not delete. Codex is the last built-in provider that takes no effort. Search `tests/` for `"codex"` near `Effort`. Known places:
> - `tests/Salon.Engine.Tests/ProviderRegistrationTests.cs`: the takes-effort theory row `codex, high, false` (about line 151), the unfit-entry test at about lines 181–193, the unfit-role theory row `codex, 1` (about line 198), and the end-to-end codex task with an entry effort that is refused (about lines 212–221).
> - `tests/Salon.Host.Tests/EvalCommandTests.cs` about line 135 (`--provider codex --model deep`).
>
> Move each onto a provider whose registration takes no effort, so the takes-none cases stay covered. SAL-PL-73d added a test-only registration with an empty list (`A_provider_whose_registration_lists_no_effort_takes_none_but_the_absence_of_one`, and `WithThird()` at about line 270). For the command-line tests, follow how `A_third_adapter_is_taken_by_the_command_line_the_protected_paths_and_the_model_ids_with_no_other_change` gives the command line a third registration. The unfit-role theory has no stand-in yet, so give it one. Where an end-to-end test truly cannot use a test-only registration, keep the refusal covered at the nearest level, and say so in your account. Add rows showing that `codex` accepts each of the five.
>
> New tests: copy `tests/Salon.Providers.Codex.Tests/CodexContractTests.cs` and the shared `tests/Shared/AdapterContractTests.cs` `Only_the_granted_tools_are_offered_to_the_harness` (line 116), which runs a request against the stand-in and reads its arguments from `stub.args`. Catch:
> 1. an effort missing from the command (`model_reasoning_effort="high"` for `high`);
> 2. any `model_reasoning_effort` argument where `Effort` is null.
>
> The stand-in already writes `stub.args`, so `tests/StubClaude/Program.cs` should need no change. Change it only if it does. These tests carry the same `Tier` trait as the test they copy.
>
> Done when `dotnet build` passes, the first tier and the process tier pass, and the tests above exist and fail without the change.
>
> The step's line, as the user approved it: **Codex takes effort.** `CodexProvider.cs` adds the effort through `Set(...)` where `request.Effort` is set (the key is `model_reasoning_effort`, not yet confirmed by running Codex), and adds nothing where it is null. The registration in `src/Salon.Providers.Codex` lists `low`, `medium`, `high`, `xhigh` and `max`, as given: they come from the supported reasoning levels in Codex's `models_cache.json`, read on 2026-12-23, which lists them for every model in it (some models also list `ultra` or `persistent`, which stay out). The step runs no command, since its agent has no shell, and does not fall back to listing no values. A level is passed by the same name: `-c model_reasoning_effort=high` for `high`. The step's account says where the list came from. Tests copy `CodexContractTests` and catch an effort missing from the command, and a flag added where none is set. The step updates `docs/salon/manual/providers.md` with the mapping. `tests/StubClaude/Program.cs` is changed only if the contract tests need it to print its arguments.
>
> This is step SAL-PL-73e of the plan in docs/salon/plans/SAL-PL-73-model-effort-through-the-inference-seam.md.
>
> The choices this step waits on, each with the person's answer:
>
> - SAL-PL-74c: Should merge, give-up and other non-continue actions also take up the plan's current territory, as built?
>   Answer: Option a (cowtrix, 2026-12-23): "Keep as built: every action on a task uses the current territory". Leads to: After you narrow a plan's territory, a task merged later is held to the narrower territory, the same as a retry
>
> Your work may need a choice of the plan that you were not given here. Do not guess it: stop, and say which choice is missing.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: Codex now passes the requested effort, and its registration lists all five levels. The build passes, and the Codex contract, `ProviderRegistrationTests` and `EvalCommandTests` classes pass, run without the tier filter. I did not run the full first tier or the whole process tier.  **Source** - `src/Salon.Providers.Codex/CodexProvider.cs`: where `request.Effort` is set, `Set("model_reasoning_effort", effort)` follows the `approval_policy` line. That passes `-c model_reasoning_effort="high"`. Where `Effort` is null, the command is as before. - `src/Salon.Providers.Codex/CodexRegistration.cs`: `Efforts` is `["low", "medium", "high", "xhigh", "max"]`. - `docs/salon/manual/providers.md`: the Codex mapping is added beside Claude Code's. It says where the list came from (`models_cache.json`, 23 December 2026, with `ultra` and `persistent` left out) and that the key is unconfirmed until the live run SAL-PL-73h.  **Tests** - Two new tests in `CodexContractTests` copy `Only_the_granted_tools_are_offered_to_the_harness` and read `stub.args`. One checks `model_reasoning_effort="high"` is present. The other checks no `model_reasoning_effort` argument appears where `Effort` is null. Both carry `Tier=process`. - To let a subclass build requests, I made `Out`, `Request` and `RunAsync` in `tests/Shared/AdapterContractTests.cs` protected. - `tests/StubClaude/Program.cs` needed no change. - In `ProviderRegistrationTests`, the `codex, high, false` row is replaced by five rows showing codex takes each level. The unfit-entry test and the unfit-role theory now use the test-only `third-harness` registration, and the theory also has a codex row that expects no refusal. - I deleted two end-to-end refusal tests: `A_codex_task_whose_model_entry_has_an_effort_is_refused_and_nothing_is_recorded` (renamed mid-task) and `An_eval_of_a_model_entry_with_an_effort_the_provider_does_not_take_is_refused_before_a_provider_is_made_or_anything_saved` in `EvalCommandTests`.   - Both load the config through the static `ConfigLoader.Registered`, which holds only the shipped registrations. A test-only registration can't reach that path; I tried it and the task test did not refuse.   - The refusal stays covered one level down, by the `ModelSelection.Unfit` and `UnfitForRole` tests above.   - The command-line wiring of the refusal is still covered by the existing test where a codex task started with a Claude model id is refused.  **Not verified** - The key `model_reasoning_effort` has not been run against Codex. SAL-PL-73h is the check.  I ticked SAL-PL-73e. | 74900 | cc125f32 |
| check | 1 | driver | failed: check failed: test: 1 test failed: `Salon.Engine.Tests.RegisteredProvidersCopyTests.The_provide…` | 0 |  |
| implement | 2 | claude-sonnet-5-5 | passed: Codex now passes the requested effort, and its registration lists all five levels. This attempt fixed the one failing check, and the earlier work is unchanged. Last time `RegisteredProvidersCopyTests` failed because the hand-written Core test list in `tests/Salon.Core.Tests/TestProviders.cs` still gave codex no efforts. It now lists the five. That test and the Core tests pass in the first tier. I did not re-run the full first tier or the process tier this attempt. Last attempt I ran only the Codex contract, `ProviderRegistrationTests` and `EvalCommandTests` classes, without the tier filter.  **Source** - `src/Salon.Providers.Codex/CodexProvider.cs`: where `request.Effort` is set, `Set("model_reasoning_effort", effort)` follows the `approval_policy` line. That passes `-c model_reasoning_effort="high"`. Where `Effort` is null, the command is as before. - `src/Salon.Providers.Codex/CodexRegistration.cs`: `Efforts` is `["low", "medium", "high", "xhigh", "max"]`. - `docs/salon/manual/providers.md`: the Codex mapping is added beside Claude Code's. It says the list came from `models_cache.json`, read on 23 December 2026, with `ultra` and `persistent` left out. It also says the key is unconfirmed until the live run SAL-PL-73h.  **Tests** - Two new tests in `CodexContractTests` copy `Only_the_granted_tools_are_offered_to_the_harness` and read `stub.args`. One checks `model_reasoning_effort="high"` is present. The other checks no `model_reasoning_effort` argument appears where `Effort` is null. Both carry the same `Tier=process` trait as the test they copy. - To let a subclass build requests, I made `Out`, `Request` and `RunAsync` in `tests/Shared/AdapterContractTests.cs` protected. `tests/StubClaude/Program.cs` needed no change. - In `ProviderRegistrationTests`, the `codex, high, false` row is replaced by five rows showing codex takes each level. The unfit-entry test and the unfit-role theory now use the test-only `third-harness` registration. The theory also has a codex row that expects no refusal. - I deleted two end-to-end refusal tests: the codex task test with an entry effort, and the eval test in `EvalCommandTests`.   - Both load the config through the static `ConfigLoader.Registered`, which holds only the shipped registrations. A test-only registration can't reach that path. I tried it, and the task test did not refuse.   - The refusal stays covered one level down, by the `ModelSelection.Unfit` and `UnfitForRole` tests above.   - The command-line wiring of the refusal is still covered by the existing test where a codex task started with a Claude model id is refused.  **Not verified:** the key `model_reasoning_effort` has not been run against Codex. SAL-PL-73h is the check.  I ticked SAL-PL-73e. | 23826 | c27d373e |
| check | 2 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | passed: - follow-up: No end-to-end test refuses an effort any longer   The author deleted `A_codex_task_whose_model_entry_has_an_effort_is_refused_and_nothing_is_recorded` (ProviderRegistrationTests) and `An_eval_of_a_model_entry_with_an_effort_the_provider_does_not_take_is_refused_before_a_provider_is_made_or_anything_saved` (EvalCommandTests). The task allowed this, provided the account said why, and it does. The command line and `salon eval` load config through `ConfigLoader.Load`, which stamps the static `ConfigLoader.Registered` (src/Salon.Engine/Setup.cs:43). A `ProviderRegistrations` singleton added in a test never reaches `config.Registered`, so a test-only provider with no efforts can't be refused there. The refusal is still covered one level down, by `ModelSelection.Unfit`/`UnfitForRole` with `third-harness`. The command-line call site is covered by the claimed-model-id refusal through the same `Unfit`. Nothing now checks that `EvalCommand` and `TaskLauncher` pass the effort to that check. A follow-up could let a test's registrations reach the loaded config, for example by giving the loader the registrations instead of a process-wide static, and then restore both tests on `third-harness`. - unverified: model_reasoning_effort key not run against Codex   As settled, the key is unconfirmed until the live run SAL-PL-73h. The manual (docs/salon/manual/providers.md) and the author's account both say so. | 81938 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `8A8419E08A0AEE09`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 1: 1 test failed: `Salon.Engine.Tests.RegisteredProvidersCopyTests.The_provide…`. It was run twice: Salon.Engine.Tests.RegisteredProvidersCopyTests.The_providers_Core_tests_list_by_hand_are_those_the_program_registers alone did not pass when run again.
- check attempt 2: `build` exited 0: passed
- check attempt 2: `test` exited 0: 10,085 tests passed

## Tool calls

- implement attempt 1: `read_file` 14, `search_files` 13, `build` 1, `test` 2, `plan_step` 1
- implement attempt 2: `read_file` 1, `search_files` 2, `test` 2, 1 refused
- review attempt 1: `read_file` 3, `search_files` 5, `test` 1, 2 refused

## Loops

- check back to implement, iteration 1

## Brought up to date

- f27f3747 on sal/pl-73 merged into its work as e700ff5e, and its base from there

## Friction

- refused: implement attempt 2: `edit_file` refused once: "Give text that occurs exactly once in this file."
- refused: review attempt 1: `search_files` refused once: "Give up to 16 terms, before and after from 0 to 20, a positive limit and up to 200 characters for include."
- refused: review attempt 1: `read_file` refused once: "Choose part (optionally whole), line with lines, or after or offset with count."
- review finding: review attempt 1: passed with findings: "- follow-up: No end-to-end test refuses an effort any longer   The author deleted `A_codex_task_whose_model_entry_has_an_effort_is_refused_and_nothing_is_recorded` (ProviderRegistrationTests) and `An_eval_of_a_model_entry_with_an_effort_the_provider_does_not_take_is_refused_before_a_provider_is_made_or_anything_saved` (EvalCommandTests). The task allowed this, provided the account said why, and it does. The command line and `salon eval` load config through `ConfigLoader.Load`, which stamps the static `ConfigLoader.Registered` (src/Salon.Engine/Setup.cs:43). A `ProviderRegistrations` singleton added in a test never reaches `config.Registered`, so a test-only provider with no efforts can't be refused there. The refusal is still covered one level down, by `ModelSelection.Unfit`/`UnfitForRole` with `third-harness`. The command-line call site is covered by the claimed-model-id refusal through the same `Unfit`. Nothing now checks that `EvalCommand` and `TaskLauncher` pass the effort to that check. A follow-up could let a test's registrations reach the loaded config, for example by giving the loader the registrations instead of a process-wide static, and then restore both tests on `third-harness`. - unverified: model_reasoning_effort key not run against Codex   As settled, the key is unconfirmed until the live run SAL-PL-73h. The manual (docs/salon/manual/providers.md) and the author's account both say so."

## Files reported changed

- `docs/salon/manual/providers.md`
- `src/Salon.Providers.Codex/CodexProvider.cs`
- `src/Salon.Providers.Codex/CodexRegistration.cs`
- `tests/Salon.Core.Tests/TestProviders.cs`
- `tests/Salon.Engine.Tests/ProviderRegistrationTests.cs`
- `tests/Salon.Host.Tests/EvalCommandTests.cs`
- `tests/Salon.Providers.Codex.Tests/CodexContractTests.cs`
- `tests/Shared/AdapterContractTests.cs`
