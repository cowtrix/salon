---
task: 20261228-2056-reviewed
address: SAL-TK-1100
workflow: reviewed
steps: SAL-PL-100a
stopped: reviewed
started: 2026-12-28T09:56:59Z
ended: 2026-12-28T10:09:30Z
branch: sal/tk-1100
base: 23c4c6d34eda2adcf9113f3ed68c8d46a4fcb227
tokens: 145183
by-model: claude-opus-5-6=51577, claude-sonnet-5-6=42029
budget: 0
---

# Task 20261228-2056-reviewed

## Task

> Close the known gap in the text scan of registered construction: `CodexProvider` is not in its provider pattern, and nothing makes a new provider join it.
>
> Start here
> - `tests/Salon.Engine.Tests/RegisteredThingsSourceTests.cs`: `Patterns` holds the hand-kept `Made(Provider, "ClaudeCodeProvider|FakeProvider")`; `Made` takes the type names as a regex alternation; `Excepted` lists the files that may; `The_scan_finds_each_thing_it_fails_on` holds the example rows.
> - `tests/Salon.Engine.Tests/ConversationArchitectureTests.cs`: copy how `NamesOf` gets an adapter's assembly, `registration.Make.Method.DeclaringType!.Assembly`, and how its scan reads `ProviderRegistrations.Shipped.All` (`using Salon.Cli;`; the internals are already visible).
> - `src/Salon.Cli/ProviderRegistrations.cs`: `Shipped` is the fake, Claude Code and Codex registrations. Read only.
> - `src/Salon.Providers.Codex/CodexRegistration.cs`: its factory lambda makes the provider. This is the construction to except. Read only.
> - `docs/salon/manual/plugins/evidence.md`, "What enforces each boundary, and what it does not see": the table row "Registered things are made only at their registration" and the bullet "one provider is outside the construction scan".
>
> Points to watch
> - Static fields initialise in the order they are written, so what `Patterns` uses must be declared above it or be a method.
> - An empty list of names makes an alternation that matches the empty string, so a registration with no provider class must fail by an assertion that names the registration. Check each registration by itself: a check on the joined list would hide one that yields nothing.
> - Use the simple type names, escaped for the regex. `Made` already accepts a namespace before the name.
> - Give the `Excepted` entry the same kind and reason as the two other adapters' registrations. The test already fails for an exception that excepts nothing.
> - Write the new example row with the full namespace, as the step's line gives it and as the Claude Code row does.
>
> Settled
> - The scan stays a text scan, and its other patterns and exceptions stay as they are. A compiler-based check is a later step of the plan; add no package and nothing towards it here.
> - The scan still does not see a `new(...)` whose type is written neither after `new` nor at the declaration. Keep that said in the test's summary and in the bullet of `evidence.md`. In the table row, say that the provider gap is closed without implying that the scan has no gap left.
> - In `evidence.md`, change only that row and that bullet. The other findings, the opening and the sentence "No build or test was run to write it." belong to later steps.
> - `CodexContractTests.cs` makes a `CodexProvider` legitimately: the scan reads `src` only. Search `src` again before writing that no other construction is there.
>
> Done when
> - No provider's name is kept by hand in the pattern, and the new row and every existing row pass.
> - The scan over `src` passes with the Codex registration excepted. It would fail without that exception.
> - A shipped registration that yields no provider class fails the test, with its name in the message.
> - The row and the bullet in `evidence.md` agree with the code.
>
> The step's line, as the user approved it: **Scan takes providers from adapters.** In `tests/Salon.Engine.Tests/RegisteredThingsSourceTests.cs`, the provider pattern is built from every concrete `IAgentProvider` class in the adapter assembly of each of `ProviderRegistrations.Shipped.All`, found as `ConversationArchitectureTests` finds an assembly, so no provider's name is kept by hand in the pattern. `Salon.Providers.Codex/CodexRegistration.cs` joins `Excepted` for the provider kind. The test fails where a shipped registration yields no provider class, so that a new provider cannot drop out silently. A row of `The_scan_finds_each_thing_it_fails_on` shows that `new Salon.Providers.Codex.CodexProvider(path)` is found. The step updates `docs/salon/manual/plugins/evidence.md`: the table row and the bullet "one provider is outside the construction scan" say that the gap is closed, and the bullet says that no other construction of `CodexProvider` is in `src`, while `tests/Salon.Providers.Codex.Tests/CodexContractTests.cs` makes one.
>
> This is step SAL-PL-100a of the plan in docs/salon/plans/SAL-PL-100-construction-guard-trial-and-test-cost.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-6 (high) | passed: The provider gap in the construction scan is closed, and `SAL-PL-100a` is ticked. All 19 tests in `RegisteredThingsSourceTests` pass.  **What changed** - In `tests/Salon.Engine.Tests/RegisteredThingsSourceTests.cs`, the provider pattern is now built from every concrete `IAgentProvider` class in each shipped registration's adapter. No provider name is kept by hand. - Each registration is checked by itself, and one that yields no provider class fails the test. - `Salon.Providers.Codex/CodexRegistration.cs` is now excepted, and there is a new example row for `new Salon.Providers.Codex.CodexProvider(path)`. - In `docs/salon/manual/plugins/evidence.md`, only the table row and the bullet changed. Both say the provider gap is closed and that a `new(...)` with no type written is still not seen.  **Checks** - **No-provider failure:** I temporarily hid `CodexProvider` from the reflection. The test failed with "The adapter of the registration 'codex' has no provider class to scan for", wrapped in a `TypeInitializationException`. I then removed the temporary change and re-ran the tests. - **Codex exception:** the scan fails for any exception that excepts nothing. Since it passes, the scan does find the construction in `CodexRegistration.cs`, and would fail without the exception. - **Other constructions:** a search found only one other `CodexProvider` construction, in `CodexContractTests.cs`, which the scan does not read.  I added no packages or project references and changed only the two files the plan lists. The rest of the tests are left to the workflow's checks. | 42029 | a9b90633 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-6 (high) | passed: pass | 103154 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `FF0C2B128DD70566`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 12,490 tests passed

## Tool calls

- implement attempt 1: `read_file` 5, `search_files` 5, `test` 3, `plan_step` 1
- review attempt 1: `read_file` 8, `search_files` 4, `test` 1

## Friction

None the log has.

## Files reported changed

- `docs/salon/manual/plugins/evidence.md`
- `tests/Salon.Engine.Tests/RegisteredThingsSourceTests.cs`
