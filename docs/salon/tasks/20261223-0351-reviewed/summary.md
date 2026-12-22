---
task: 20261223-0351-reviewed
address: SAL-TK-699
workflow: reviewed
steps: SAL-PL-59n
stopped: reviewed
started: 2026-12-22T16:51:05Z
ended: 2026-12-22T17:10:04Z
branch: sal/tk-699
base: 3a3b7bba5d4af1982af250edbd38751f3d292513
tokens: 168760
by-model: claude-opus-5-5=52083, claude-sonnet-5-5=64594
budget: 0
---

# Task 20261223-0351-reviewed

## Task

> Goal: fix three small faults that SAL-PL-59b left, and run the process tests it skipped.
>
> Where things stand on `sal/pl-59` (re-read; lines move):
> - `src/Salon.Cli/ProviderRegistrations.cs`, about line 93: `TaskUsage()` builds one `salon task` usage line per registration. The line of a provider that needs no description (the fake one) lost `[--budget <weighted tokens>]` and `[--task-id <id>]`. Before SAL-PL-59b it read: `salon task <workflow> --provider fake --script <script.json> [--budget <weighted tokens>] [--description … ] [--task-id <id>]`.
> - `src/Salon.Cli/Program.cs`, about line 899: the description check calls `_providerList.NeedsDescription(providerName)`. `NeedsDescription` (`ProviderRegistrations.cs`, about line 69) returns true for an unknown name. So `salon task wf --provider nope` with no description says the provider needs a description, instead of giving the unknown-provider refusal that lists the registered names.
> - `docs/salon/manual/installing.md`: a paragraph SAL-PL-59b added says the sign-in advice is "the one above for Claude Code". The text above it is about API keys. The advice that is actually given is `ClaudeCodeRegistration.SignInAdvice` in `src/Salon.Providers.ClaudeCode/ClaudeCodeRegistration.cs`, and the Codex one in `CodexRegistration.cs`.
>
> What to build:
> 1. Give every provider's line in `TaskUsage()` `[--budget <weighted tokens>]` and `[--task-id <id>]`, since both apply to every provider. Keep the text otherwise as it is. Check the `--help` output against the line quoted above.
> 2. In `Program.cs`, refuse an unregistered `--provider` or `--default-provider` name before the description check, with the existing unknown-provider message that lists the registered names. `NeedsDescription` may then return false or throw for an unknown name, since it is no longer reached.
> 3. In `installing.md`, replace the sentence with what salon actually says when the harness cannot be started. Give the advice text of each registered adapter, or say that salon prints the adapter's own advice and quote Claude Code's and Codex's as examples.
> 4. First-tier tests:
>    - the fake line of the usage text holds `--budget` and `--task-id`;
>    - `salon task <workflow> --provider nope` with no description gets the unknown-provider refusal listing the registered names, not the description refusal.
> 5. Run the process-tier tests that start `salon` or `tests/StubClaude`. These include the CLI task and eval starts, `TaskLauncherRefusalTests`, and the adapter tests of `tests/Salon.Providers.ClaudeCode.Tests` and `tests/Salon.Providers.Codex.Tests`. Fix any failure that this plan's work caused, and report the command and result. If a failure has nothing to do with providers, report it and leave it alone.
>
> Out of scope: anything else in `Program.cs`. SAL-PL-59e is changing the conversation turns there at the same time, so keep your edits to the description check.
>
> Done when:
> - `dotnet build` and the first tier pass;
> - the named process tests have been run, with their result in your report.
>
> The step's line, as the user approved it: **Fix 59b's usage line, order and advice.** In `src/Salon.Cli`, add `[--budget <weighted tokens>]` and `[--task-id <id>]` back to the fake provider's line of the `salon task` usage text that `ProviderRegistrations.TaskUsage` builds. In `Program.cs`, refuse a provider name that is not registered before checking whether the task needs a description, so that `salon task <workflow> --provider nope` gets the refusal that lists the registered names. In `docs/salon/manual/installing.md`, replace the sentence that points to "the one above for Claude Code" with the sign-in advice the adapter's registration gives. A first-tier test covers the usage line and the refusal order. Run the process-tier tests that start `salon` or `StubClaude`, which SAL-PL-59b did not run.
>
> This is step SAL-PL-59n of the plan in docs/salon/plans/SAL-PL-59-inference-provider-agnosticism.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: All three faults are fixed and the build passes. The tests I added and the process-tier classes I ran also pass. I ran no `--help` output, so I did not check the usage line against `--help`. I wrote it to match the old line you quoted.  - **Usage line:** every provider's `salon task` line in `TaskUsage()` now has `[--budget <weighted tokens>]` after its options and `[--task-id <id>]` at the end. The fake provider's line now has the same order as the one you quoted. The Claude Code and Codex lines gain both too. - **Refusal order:** `TaskAsync` in `Program.cs` now checks `ProviderRegistrations.IsRegistered(providerName)` right after reading the provider name. An unregistered `--provider` or `--default-provider` gets `Unknown provider 'nope'. The registered providers are: …`. `NeedsDescription` now throws for an unknown name, since it is no longer reached. I touched nothing else in `Program.cs`. - **`installing.md`:** the "the one above for Claude Code" sentence now quotes both adapters' sign-in advice, copied from `ClaudeCodeRegistration.SignInAdvice` and `CodexRegistration.SignInAdvice`. - **First-tier tests** (in `ProviderRegistrationTests`):   - `A_provider_that_is_not_registered_is_refused_before_the_description_is_asked_for`   - `Every_providers_usage_line_takes_a_budget_and_a_task_id`  I ran the process tier by class, not the whole tier. These passed: - `CommandTests`, `CliTests` and `ClaudeCodeCommandTests` - `ProviderRegistrationTests` and `EvalTasksCommandTests` - `TaskLauncherTests` and `TaskLauncherRefusalTests` - the `Salon.Providers.ClaudeCode.Tests` project (110 tests) and the `Salon.Providers.Codex.Tests` project (21 tests)  I did not run `dotnet test -m:1 --filter Tier=process` for the whole suite. I did not run the full first tier either; salon's check step does that.  I ticked step `SAL-PL-59n` in the plan. I added no packages or project references. | 43543 | ef0a8505 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | failed: - to fix: Usage-line test hard-codes three shipped providers   `tests/Salon.Engine.Tests/ProviderRegistrationTests.cs:203`, in `Every_providers_usage_line_takes_a_budget_and_a_task_id`, asserts `Assert.Equal(3, lines.Length)`. That number is just how many providers `ProviderRegistrations.Shipped` holds today, so the test would fail when a fourth adapter is registered even though nothing is wrong. AGENTS.md says a test fails only where the code is wrong and does not restate a list. Step SAL-PL-59f also aims for a new adapter to need no edits outside its own places. Compare against the registrations instead, e.g. `Assert.Equal(ProviderRegistrations.Shipped.Names.Count, lines.Length)`, or drop the count and keep the `Assert.All` checks. Everything else in the change is correct: the fake line now reads exactly as the quoted pre-59b line, the refusal comes before the description check, and the installing.md advice matches both `SignInAdvice` constants word for word. - follow-up: Two unknown-provider tests now overlap   `A_provider_that_is_not_registered_is_refused_with_the_names_that_are` (with `--description`) and the new `A_provider_that_is_not_registered_is_refused_before_the_description_is_asked_for` (without it) both assert the same refusal and the same listed names. The new test covers everything the old one does, so the old one could be removed to keep one test per behaviour. - unverified: Whole process tier not run; command not reported   The author ran the process tier class by class and listed the classes, but did not give the exact command the task asked for. They did not run the whole `Tier=process` suite. I re-ran `ProviderRegistrationTests` and `TaskLauncherRefusalTests` with every tier: 32 passed. I did not re-run the adapter projects, CommandTests or CliTests. | 56026 |  |
| implement | 2 | claude-sonnet-5-5 | passed: All three faults are fixed and `ProviderRegistrationTests` passes with every tier on (30 tests). I did not run the whole process tier or the `--help` output.  **What is in the change** - **Usage line:** every provider's `salon task` line from `TaskUsage()` now has `[--budget <weighted tokens>]` after its options and `[--task-id <id>]` at the end. The fake provider's line has the same order as the line you quoted. The Claude Code and Codex lines gain both too. I wrote it to match the quoted line, not by comparing `--help`. - **Refusal order:** `TaskAsync` in `Program.cs` checks `ProviderRegistrations.IsRegistered(providerName)` right after it reads the provider name. An unregistered `--provider` or `--default-provider` gets `Unknown provider 'nope'. The registered providers are: …`. `NeedsDescription` now throws for an unknown name, since nothing reaches it any more. I touched nothing else in `Program.cs`. - **`installing.md`:** the "the one above for Claude Code" sentence now quotes both adapters' sign-in advice. I copied it from `ClaudeCodeRegistration.SignInAdvice` and `CodexRegistration.SignInAdvice`. - **First-tier tests** (in `ProviderRegistrationTests`):   - `A_provider_that_is_not_registered_is_refused_before_the_description_is_asked_for`   - `Every_providers_usage_line_takes_a_budget_and_a_task_id`  **Fixes for the review** - **Hard-coded count:** I removed the `Assert.Equal(3, lines.Length)` from the usage-line test. It checks only the `Assert.All` lines, so a fourth adapter will not break it. - **Overlapping test:** I deleted `A_provider_that_is_not_registered_is_refused_with_the_names_that_are`. The new refusal test covers the same refusal and names.  **Process tier** I ran these classes in the first attempt, and they passed: - `CommandTests`, `CliTests` and `ClaudeCodeCommandTests` - `ProviderRegistrationTests` and `EvalTasksCommandTests` - `TaskLauncherTests` and `TaskLauncherRefusalTests` - the `Salon.Providers.ClaudeCode.Tests` project (110 tests) and the `Salon.Providers.Codex.Tests` project (21 tests)  I did not run `dotnet test -m:1 --filter "Tier=process"` for the whole suite, and I did not rerun these classes after this attempt's test edits. This attempt I reran only `ProviderRegistrationTests`. I did not run the full first tier either; salon's check step does that.  I ticked step `SAL-PL-59n` in the plan. I added no packages or project references. | 21051 | 3a54ac9a |
| check | 2 | driver | passed: checks passed | 0 |  |
| review | 2 | claude-opus-5-5 | passed: - unverified: Whole process tier still not run in one go   No one has run `dotnet test -m:1 --filter "Tier=process"` over the whole suite. I ran the named classes with every tier against this attempt's code instead, and all passed. ProviderRegistrationTests, TaskLauncherRefusalTests and both adapter projects: Codex 21, ClaudeCode 110, Host 7, Engine 30. CliTests, ClaudeCodeCommandTests, TaskLauncherTests and EvalTasks*: Engine 7, Host 32. Every class matching CommandTests: ClaudeCode 11, Core 59, Engine 133, Host 90. I did not look at the `--help` output in a running salon. The usage line is checked only through `TaskUsage()`, and the fake provider's line now reads exactly as the quoted pre-59b line. | 48140 |  |

## Texts that judged

- review attempt 2: role `32AC211DC710CBE4`, templates `684F351A3AC4913C`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 9,729 tests passed
- check attempt 2: `build` exited 0: passed
- check attempt 2: `test` exited 0: 9,728 tests passed

## Tool calls

- implement attempt 1: `read_file` 4, `search_files` 7, `test` 3, `build` 1, `plan_step` 1, 1 refused
- review attempt 1: `read_file` 2, `search_files` 3, `test` 1
- implement attempt 2: `search_files` 1, `read_file` 1, `test` 1, 2 refused
- review attempt 2: `read_file` 1, `search_files` 2, `test` 3

## Loops

- review back to implement, iteration 1

## Friction

- refused: implement attempt 1: `edit_file` refused once: "Give text that occurs exactly once in this file."
- refused: implement attempt 2: `search_files` refused 2 times: "Give up to 16 terms, before and after from 0 to 20, a positive limit and up to 200 characters for include."
- review finding: review attempt 2: passed with findings: "- unverified: Whole process tier still not run in one go   No one has run `dotnet test -m:1 --filter "Tier=process"` over the whole suite. I ran the named classes with every tier against this attempt's code instead, and all passed. ProviderRegistrationTests, TaskLauncherRefusalTests and both adapter projects: Codex 21, ClaudeCode 110, Host 7, Engine 30. CliTests, ClaudeCodeCommandTests, TaskLauncherTests and EvalTasks*: Engine 7, Host 32. Every class matching CommandTests: ClaudeCode 11, Core 59, Engine 133, Host 90. I did not look at the `--help` output in a running salon. The usage line is checked only through `TaskUsage()`, and the fake provider's line now reads exactly as the quoted pre-59b line."

## Files reported changed

- `docs/salon/manual/installing.md`
- `src/Salon.Cli/Program.cs`
- `src/Salon.Cli/ProviderRegistrations.cs`
- `tests/Salon.Engine.Tests/ProviderRegistrationTests.cs`
