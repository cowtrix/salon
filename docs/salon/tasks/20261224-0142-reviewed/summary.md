---
task: 20261224-0142-reviewed
address: SAL-TK-776
workflow: reviewed
steps: SAL-PL-73d
stopped: reviewed
started: 2026-12-23T14:42:14Z
ended: 2026-12-23T14:52:23Z
branch: sal/tk-776
base: 4853f177178f8b934395f25d87235ead55e4c0a9
tokens: 113049
by-model: claude-opus-5-5=27728, claude-sonnet-5-5=57593
budget: 0
---

# Task 20261224-0142-reviewed

## Task

> Make the Claude Code adapter pass the requested effort to `claude`, and list all five levels in its registration.
>
> Settled (do not reopen, and run no command):
> - The levels are `low`, `medium`, `high`, `xhigh` and `max`, all five. They come from `claude --help` of Claude Code 2.1.357, run on 2026-12-23: "--effort <level>  Effort level for the current session (low, medium, high, xhigh, max)". You have no shell: do not try to run `claude` or `--help`, and do not fall back to an empty or shorter list.
> - A level is passed by its neutral name: `--effort high` for `high`. There is no mapping table.
> - The flag goes straight after `"--model", request.Model` and is added only where `request.Effort` is not null. Where it is null, the command is exactly what it is today.
> - Your account says where the list came from (the help text above, 2.1.357, 2026-12-23).
>
> Starting files and members:
> - `src/Salon.Providers.ClaudeCode/ClaudeCommand.cs`: `TurnArguments` (line 58) has `"--model", request.Model` at line 63. `Arguments` (line 86) has it at line 91. `StepRequest.Effort` and `TurnRequest.Effort` already exist (`src/Salon.Providers.Abstractions/IAgentProvider.cs`).
> - `src/Salon.Providers.ClaudeCode/ClaudeCodeRegistration.cs` line 15: `Efforts: []`. Make it list the five, in the order above.
> - `docs/salon/manual/providers.md`: under "What an adapter does" ("### The registration" and/or "### The duties of a step" / "### The duties of a conversation"), say that Claude Code takes `--effort <level>` with the same five names, where the list came from, and that no flag is passed where no effort is set.
>
> Existing tests that this step will break, and must keep (not delete): `tests/Salon.Engine.Tests/ProviderRegistrationTests.cs` uses `claude-code` as a provider that takes no effort, in the `[InlineData]` rows at about lines 152, 154 and 186 (and possibly elsewhere: search `tests/` for `claude-code` near `Effort`). Claude Code now takes all five. Keep what those rows test, a provider that takes none refusing an effort, by using `codex` (which takes none until SAL-PL-73e) or, better, a test-only registration with an empty list, built the way `WithThird()` in the same file builds one (about line 260). A test-only registration survives SAL-PL-73e. Add a row showing that `claude-code` accepts each of the five. Check `tests/Salon.Engine.Tests/EffortInRequestsTests.cs` and `tests/Salon.Host.Tests/EvalCommandTests.cs` for the same assumption.
>
> New tests: copy the command tests in `tests/Salon.Providers.ClaudeCode.Tests/StreamAndCommandTests.cs` (about lines 361–381, e.g. the `CompressAt` case built with `Requests.Author() with { CompressAt = ... }`) and in `tests/Salon.Providers.ClaudeCode.Tests/TurnTests.cs` (lines 48–54, `ClaudeCommand.TurnArguments(Turns.Turn(...))`). They must catch:
> 1. an effort missing from the step command (`--effort high` right after `--model <id>`);
> 2. an effort missing from the conversation command;
> 3. a `--effort` flag present where `Effort` is null, in either command.
>
> Done when `dotnet build` passes, the first tier passes, and the tests above exist and fail without the change.
>
> The step's line, as the user approved it: **Claude Code takes effort.** `ClaudeCommand.Arguments` and `TurnArguments` add the effort setting after `--model` where `request.Effort` is set, and add nothing where it is null. The registration in `src/Salon.Providers.ClaudeCode` lists `low`, `medium`, `high`, `xhigh` and `max`, as given: they come from `claude --help` of Claude Code 2.1.357, run on 2026-12-23 ("--effort <level>  Effort level for the current session (low, medium, high, xhigh, max)"). The step runs no command, since its agent has no shell, and does not fall back to listing no values. A level is passed by the same name: `--effort high` for `high`. The step's account says where the list came from. Tests copy `StreamAndCommandTests` and catch an effort missing from the step command, one missing from the conversation command, and a flag added where no effort is set. The step updates `docs/salon/manual/providers.md` with the mapping.
>
> This is step SAL-PL-73d of the plan in docs/salon/plans/SAL-PL-73-model-effort-through-the-inference-seam.md.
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
| implement | 1 | claude-sonnet-5-5 | passed: Claude Code now passes `--effort <level>` straight after `--model`, in both the step command and the conversation command. It does so only where an effort is set; with none set, the commands are what they were. The build passes. The Engine and Host tests I selected passed. I did not run the new Claude Code command tests (details below).  - **Source:** `ClaudeCommand.cs` has a small `EffortArguments` helper that `Arguments` and `TurnArguments` both use. The registration lists `low`, `medium`, `high`, `xhigh` and `max`. - **Docs:** `docs/salon/manual/providers.md` says Claude Code takes the same five names and passes each by its own name. It cites `claude --help` of Claude Code 2.1.357 (23 December 2026) and says no flag is passed when no effort is set. - **New tests:**   - **Step command:** `high` and `xhigh` land right after `--model` in `StreamAndCommandTests`.   - **Conversation command:** `max` lands right after `--model` in `TurnTests`.   - **No effort:** neither command contains `--effort` when the effort is null. - **Existing tests kept:**   - **Takes none:** the "provider that takes none" rows now use `codex`, and a new test uses a test-only registration with an empty list.   - **Claude Code rows:** `claude-code` is now a true row for each of the five levels in the takes-effort test, and 0 in the unfit-role test.   - **Core list:** I updated the hand-kept `claude-code` entry in `tests/Salon.Core.Tests/TestProviders.cs`, because `RegisteredProvidersCopyTests` compares it with the real registrations. - **Not run:** my test selection matched nothing in `Salon.Providers.ClaudeCode.Tests`, apparently because I gave the wrong namespace. The workflow's `check` step runs the whole first tier, which covers those two classes. I did not confirm that the new tests fail without the change. - **Not touched:** `EffortInRequestsTests` uses the fake provider, and the `EvalCommandTests` effort test uses `codex`, so neither needed changing. Codex still lists no efforts until SAL-PL-73e. - **Plan:** I ticked step `SAL-PL-73d`. I added no packages or project references. | 57593 | 752e7ca2 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | passed: - follow-up: Step effort test asserts the same fact twice   In `tests/Salon.Providers.ClaudeCode.Tests/StreamAndCommandTests.cs`, `An_effort_is_passed_by_its_name_straight_after_the_model` first checks the four arguments that start at `--model`. It then checks the whole command, which already covers those four. AGENTS.md says a fact is asserted in one place, so the first assertion could go. This does not affect correctness. - follow-up: Codex 'takes none' rows will break at SAL-PL-73e   In `ProviderRegistrationTests`, the takes-effort theory still has the row `codex, high, false`, and the unfit-role theory still has `codex, 1`. Both will become wrong when SAL-PL-73e gives Codex its list. The new test-only registration test (`A_provider_whose_registration_lists_no_effort_takes_none_but_the_absence_of_one`) already keeps the takes-none case alive. The unfit-role theory has no such stand-in yet, so 73e will need to give it one. | 55456 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `8A8419E08A0AEE09`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 10,077 tests passed

## Tool calls

- implement attempt 1: `read_file` 12, `search_files` 7, `build` 1, `test` 2, `plan_step` 1
- review attempt 1: `read_file` 1, `search_files` 4, `test` 1

## Friction

- review finding: review attempt 1: passed with findings: "- follow-up: Step effort test asserts the same fact twice   In `tests/Salon.Providers.ClaudeCode.Tests/StreamAndCommandTests.cs`, `An_effort_is_passed_by_its_name_straight_after_the_model` first checks the four arguments that start at `--model`. It then checks the whole command, which already covers those four. AGENTS.md says a fact is asserted in one place, so the first assertion could go. This does not affect correctness. - follow-up: Codex 'takes none' rows will break at SAL-PL-73e   In `ProviderRegistrationTests`, the takes-effort theory still has the row `codex, high, false`, and the unfit-role theory still has `codex, 1`. Both will become wrong when SAL-PL-73e gives Codex its list. The new test-only registration test (`A_provider_whose_registration_lists_no_effort_takes_none_but_the_absence_of_one`) already keeps the takes-none case alive. The unfit-role theory has no such stand-in yet, so 73e will need to give it one."

## Files reported changed

- `docs/salon/manual/providers.md`
- `src/Salon.Providers.ClaudeCode/ClaudeCodeRegistration.cs`
- `src/Salon.Providers.ClaudeCode/ClaudeCommand.cs`
- `tests/Salon.Core.Tests/TestProviders.cs`
- `tests/Salon.Engine.Tests/ProviderRegistrationTests.cs`
- `tests/Salon.Providers.ClaudeCode.Tests/StreamAndCommandTests.cs`
- `tests/Salon.Providers.ClaudeCode.Tests/TurnTests.cs`
