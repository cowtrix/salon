---
task: 20261223-0523-reviewed
address: SAL-TK-708
workflow: reviewed
steps: SAL-PL-59q
stopped: reviewed
started: 2026-12-22T18:23:36Z
ended: 2026-12-22T18:36:20Z
branch: sal/tk-708
base: 56eb3f3c7588cab3aadb651d84d28242038f4cd3
tokens: 130248
by-model: claude-opus-5-5=42430, claude-sonnet-5-5=45388
budget: 0
---

# Task 20261223-0523-reviewed

## Task

> Goal: close four small gaps that the reviews of SAL-PL-59f and SAL-PL-59g found.
>
> Where things stand on `sal/pl-59` (re-read; lines move):
> - `tests/Salon.Engine.Tests/ConversationArchitectureTests.cs`:
>   - `ProductNames` (about line 49) is a hand-kept list of product names (e.g. "Claude", "Codex"). Its comment says no assembly can give them.
>   - The scan lets the fake provider's names stand in any project outside `Salon.Core` and `Salon.Engine`, through a check of the form `name.Provider != Fake || inCoreOrEngine`. That includes the ClaudeCode and Codex adapter projects.
> - `docs/salon/manual/providers.md`:
>   - "The steps to add an adapter" lists five steps and does not mention `ProductNames`;
>   - the page doesn't say whether any shared test holds the duties of a conversation. `tests/Shared/AdapterContractTests.cs` covers only step duties: nothing shared checks that an adapter keeps the session under `TurnRequest.SessionId`, reports `AgentSessionLost`, or verifies isolation before offering `Resume`.
> - `docs/salon/concepts/SAL-CN-4-limit.md`, under Rules: "Changing the default provider leaves earlier spending counted at the rates now given." Since SAL-PL-59d there is no default provider.
>
> What to do:
> 1. `providers.md`, "The steps to add an adapter": add a step, written in the page's style, to add the adapter's product name to `ProductNames` in `ConversationArchitectureTests`, so that the scan looks for it.
> 2. `providers.md`: say plainly, where the duties of a conversation are listed, that no shared test holds them yet. Name what is unchecked: keeping the session under salon's session id, reporting a lost session, and verifying isolation before offering `Resume`. Don't write such a test.
> 3. `SAL-CN-4-limit.md`: replace "the default provider" with "the repository's provider", and change nothing else.
> 4. `ConversationArchitectureTests`: forbid the fake provider's names in every other adapter's project (any `src/Salon.Providers.*` other than the fake's own), as in `Salon.Core` and `Salon.Engine`. They stay allowed elsewhere in `src`, such as `Salon.Mock` and `Salon.Cli`'s registrations. Update the test's comment to match. If the change exposes a fake-provider name in the ClaudeCode or Codex adapter, move it out.
>    Check the change: plant `FakeProvider` in a file of `src/Salon.Providers.Codex`, see the scan fail, then revert.
>
> Out of scope: any new conversation contract test, and other doc edits.
>
> Done when:
> - `dotnet build` and the first tier pass;
> - the four changes read as above;
> - the planted-name trial failed as expected and is reported.
>
> The step's line, as the user approved it: **Close gaps in the scan and providers.md.** In `docs/salon/manual/providers.md`, "The steps to add an adapter" gains the step of adding the adapter's product name to `ProductNames` in `tests/Salon.Engine.Tests/ConversationArchitectureTests.cs`, and the page says plainly that no shared test holds the duties of a conversation yet. In `docs/salon/concepts/SAL-CN-4-limit.md`, "the default provider" becomes "the repository's provider". In `ConversationArchitectureTests`, the fake provider's names are forbidden in the other adapters' projects as they are in `Salon.Core` and `Salon.Engine`, so that no adapter names another provider.
>
> This is step SAL-PL-59q of the plan in docs/salon/plans/SAL-PL-59-inference-provider-agnosticism.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: I made all four changes, but I couldn't run the changed scan, so the planted-name trial hasn't been done. The `test` tool failed with "An error occurred invoking 'test'" on four calls, whether I gave the class name, the method name or the qualified name. `build` passed.  - **`ConversationArchitectureTests`:** the fake provider's names are now forbidden in every `src/Salon.Providers.*` project except the fake's own, as in `Salon.Core` and `Salon.Engine`. They stay allowed elsewhere, such as `Salon.Mock` and `Salon.Cli`. I updated the comment on `Fake` to match. - **No fake names to move:** a search of `src/` for `FakeProvider`, `Salon.Providers.Fake` and the quoted `fake` found them only in the fake's own project, `Salon.Cli` and `Salon.Mock`. So I expect the scan to pass, but I haven't seen it run. - **`providers.md`:**   - Step 6 of "The steps to add an adapter" adds the product name to `ProductNames`.   - The conversation duties now say plainly that no shared test holds them yet. They name the three unchecked ones: keeping the session under salon's session id, reporting `AgentSessionLost`, and verifying isolation before offering `Resume`.   - The fake-provider sentence now also excludes other adapters' projects. - **`SAL-CN-4-limit.md`:** "the default provider" is now "the repository's provider". - **Plan step:** I split `SAL-PL-59q` into q.1 (ticked) and q.2, the planted-name trial, which is left undone.  Still to do: plant `FakeProvider` in a file of `src/Salon.Providers.Codex`, confirm `No_source_of_salon_names_a_provider_outside_its_adapter_the_file_of_registrations_and_the_references_of_the_command_line` fails, then revert. The `check` step's first-tier run will also exercise the changed scan. | 26093 | e4f5065c |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | failed: - to fix: Planted-name trial not done; q.2 left open   The task's "Done when" asks for the planted-name trial to fail as expected and be reported. The author did not run it, because the `test` tool failed for them. Instead they split SAL-PL-59q into q.1 (ticked) and q.2 (open, the trial). That leaves q unticked, so the gate SAL-PL-59j (after q) still waits on it, for a check this task was meant to do.      The tool works now. In this review, `test` with select `ConversationArchitectureTests` ran and passed 2 tests in 34 s. On retry: put a line naming `FakeProvider` in a file of `src/Salon.Providers.Codex`, run `No_source_of_salon_names_a_provider_outside_its_adapter_the_file_of_registrations_and_the_references_of_the_command_line`, confirm it fails and quote the line it reports, then revert the plant. After that, fold q.2 back so that q is ticked whole with `by SAL-TK-708`, and report the trial in the last message.      From reading the code I expect it to fail as asked. The project `Salon.Providers.Codex` starts with `Salon.Providers.`, the fake's names carry Adapter `Salon.Providers.Fake`, which is not that project, and `FakeProvider` is matched as a type name. But the task asked for the trial to be seen, not inferred. - to fix: Long line in providers.md breaks the page's wrap   In `docs/salon/manual/providers.md`, the edited line "the page's made-up worlds and the tests, but not by Core, the engine or another adapter's project. It also refuses" runs to about 115 characters. The lines around it wrap at about 100. Rewrap the paragraph. | 41424 |  |
| implement | 2 | claude-sonnet-5-5 | passed: All four changes are made, and the planted-name trial failed as it should. I ran only `ConversationArchitectureTests` (2 tests, passing). I did not run `build` or the full first tier this attempt, so `check` will be the first run of those.  **Planted-name trial:** - I put `// PLANT: FakeProvider` in `src/Salon.Providers.Codex/CodexRegistration.cs`. - `No_source_of_salon_names_a_provider_outside_its_adapter_the_file_of_registrations_and_the_references_of_the_command_line` then failed with: `Salon.Providers.Codex/CodexRegistration.cs:5 names 'fake' ((?<![A-Za-z0-9_])FakeProvider(?![A-Za-z0-9_]))`. - I removed the plant and ran the class again: both tests pass.  **The four changes:** - **`ConversationArchitectureTests`:** the fake provider's names are now forbidden in every `src/Salon.Providers.*` project except the fake's own, as in `Salon.Core` and `Salon.Engine`. They stay allowed elsewhere, such as `Salon.Mock` and `Salon.Cli`. I updated the comment on `Fake` to match. A search of `src/` found no fake names in the ClaudeCode or Codex adapters, so nothing needed moving. - **`providers.md`:**   - Step 6 of "The steps to add an adapter" adds the product name to `ProductNames`.   - The conversation duties say plainly that no shared test holds them yet. They name the three unchecked duties: keeping the session under salon's session id, reporting `AgentSessionLost`, and verifying isolation before offering `Resume`.   - The fake-provider sentence now also excludes other adapters' projects. I rewrapped that paragraph to about 100 characters, which fixes the review's long-line finding. - **`SAL-CN-4-limit.md`:** "the default provider" is now "the repository's provider". Nothing else changed.  **Plan step:** I ticked `SAL-PL-59q.2`, and with it `SAL-PL-59q` is ticked whole by `SAL-TK-708`.  I wrote no new conversation contract test, as asked. | 19295 | e031697d |
| check | 2 | driver | passed: checks passed | 0 |  |
| review | 2 | claude-opus-5-5 | passed: - unverified: Planted-name trial taken from the author's report   This step may not write files, so I could not plant `FakeProvider` in `src/Salon.Providers.Codex` myself. The author reports that the scan failed with `Salon.Providers.Codex/CodexRegistration.cs:5 names 'fake' ((?<![A-Za-z0-9_])FakeProvider(?![A-Za-z0-9_]))`, then passed again once the plant was removed. The code agrees. The project `Salon.Providers.Codex` starts with `Salon.Providers.`, so the fake's names are forbidden there. The fake's names carry their own assembly as Adapter, so they stay allowed only in the fake's project. The tree is clean of the plant: the diff touches no Codex file, and `check` passed. | 43436 |  |

## Texts that judged

- review attempt 2: role `32AC211DC710CBE4`, templates `684F351A3AC4913C`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 9,737 tests passed
- check attempt 2: `build` exited 0: passed
- check attempt 2: `test` exited 0: 9,737 tests passed

## Tool calls

- implement attempt 1: `read_file` 2, `search_files` 2, `list_files` 1, `build` 1, `plan_step` 1
- review attempt 1: `read_file` 2, `test` 1
- implement attempt 2: `search_files` 1, `list_files` 1, `read_file` 1, `test` 2, `plan_step` 1, 1 refused
- review attempt 2: `read_file` 2

## Loops

- review back to implement, iteration 1

## Friction

- refused: implement attempt 2: `plan_step` refused once: "Step q is split into parts. Tick the parts the task built; the step is ticked with its last."
- review finding: review attempt 2: passed with findings: "- unverified: Planted-name trial taken from the author's report   This step may not write files, so I could not plant `FakeProvider` in `src/Salon.Providers.Codex` myself. The author reports that the scan failed with `Salon.Providers.Codex/CodexRegistration.cs:5 names 'fake' ((?<![A-Za-z0-9_])FakeProvider(?![A-Za-z0-9_]))`, then passed again once the plant was removed. The code agrees. The project `Salon.Providers.Codex` starts with `Salon.Providers.`, so the fake's names are forbidden there. The fake's names carry their own assembly as Adapter, so they stay allowed only in the fake's project. The tree is clean of the plant: the diff touches no Codex file, and `check` passed."

## Files reported changed

- `docs/salon/concepts/SAL-CN-4-limit.md`
- `docs/salon/manual/providers.md`
- `src/Salon.Providers.Codex/CodexRegistration.cs`
- `tests/Salon.Engine.Tests/ConversationArchitectureTests.cs`
