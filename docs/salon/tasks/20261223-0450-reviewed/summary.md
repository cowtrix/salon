---
task: 20261223-0450-reviewed
address: SAL-TK-704
workflow: reviewed
steps: SAL-PL-59g
stopped: reviewed
started: 2026-12-22T17:50:48Z
ended: 2026-12-22T17:54:20Z
branch: sal/tk-704
base: f0d74214bf520069bc754a99c8f2e4b0c661d046
tokens: 192085
by-model: claude-opus-5-5=58043, claude-sonnet-5-5=75999
budget: 0
---

# Task 20261223-0450-reviewed

## Task

> Goal: write the principle once, in the design, and what an adapter must do once, in the manual, so that what the plan's code steps built is stated where people and agents read it. This is a documentation step. Change no file under `src` or `tests`.
>
> Read first, so that the text matches the code as it now stands on `sal/pl-59`:
> - `src/Salon.Providers.Abstractions/ProviderRegistration.cs` and `IAgentProvider.cs`;
> - `src/Salon.Cli/ProviderRegistrations.cs`;
> - `src/Salon.Core/RegisteredProviders.cs`;
> - `src/Salon.Engine/ConversationHost.cs` (sessions, `SessionLost`, the refusal of a provider without conversations);
> - the shared adapter tests that SAL-PL-59h added under `tests/` (linked into both `tests/Salon.Providers.*.Tests` projects);
> - `tests/Salon.Engine.Tests/ConversationArchitectureTests.cs` (SAL-PL-59f's scan and made-up provider test);
> - `docs/salon/concepts/SAL-CN-12*.md` (read only; it is outside the territory).
>
> Where things stand:
> - `docs/salon/design.md`, about line 50, has the paragraph that begins "**No provider is built in.**". `design.md` does not define a weighted token.
> - `docs/salon/concepts/SAL-CN-4-limit.md` speaks of weighted tokens without defining the unit.
> - `docs/salon/manual/architecture.md` has a section "## Providers" (about line 43) that describes the adapters.
> - `docs/salon/manual/providers.md` does not exist.
> - `docs/salon/README.md` lists the manual's pages.
> - Find where weights are configured and explained today (`salon.json`'s weights, `SalonConfig.WeightOf`, `docs/salon/manual/*`), so the definition matches it.
>
> What to write:
> 1. `docs/salon/design.md`: a section "Providers", in place of the "No provider is built in" paragraph, stating in substance:
>    - Salon may assume of a provider only what the adapter declares: its registration and its `ProviderCapabilities`. Salon assumes no provider's name, model ids, folders, options or default.
>    - To be a provider, an adapter:
>      - runs a step in the directory given, with no tools but those granted;
>      - reports text, tool calls, changed files and usage, each token once;
>      - ends with one `AgentFinished` that tells a verdict from no answer;
>      - reports a usage limit;
>      - obeys cancellation and the timeout;
>      - writes no secret into its events.
>    - Conversations are an ability, not a condition. A provider that holds them implements `IConversationProvider`, declares `Resume`, and reports a lost session. Where a provider lacks an ability, salon refuses and says so.
>    Also define a weighted token as a fixed reference price that belongs to no provider: each model's weight converts its tokens into this unit. Change no configured number and no default weight.
> 2. `docs/salon/concepts/SAL-CN-4-limit.md`: say the same of the unit in a sentence or two. The limit is counted in that provider-neutral unit.
> 3. A new `docs/salon/manual/providers.md`, with a section "What an adapter does" covering:
>    - **The registration:** name, options and which of them are executable paths, sign-in advice, whether a task needs a description, harness folders (protected in every run), claimed model-id prefixes and the rule for an unfit id, and the factory. Say that an option two adapters declare, or that salon itself uses, is refused.
>    - **The duties of a step:** the list in item 1, each tied to the shared adapter test that holds it.
>    - **The duties of a conversation:**
>      - keep the session under salon's session id;
>      - report a lost session;
>      - verify isolation before offering `Resume`;
>      - a role that moves provider begins a new session.
>    - **The steps to add an adapter:** its project under `src/Salon.Providers.*`, its registration, its test project linking the shared adapter tests and running against `tests/StubClaude`, one entry in `src/Salon.Cli/ProviderRegistrations.cs`, one `ProjectReference` in `src/Salon.Cli/Salon.Cli.csproj`, and the line in `Salon.slnx`. Also, what `ConversationArchitectureTests` will refuse.
>    - **No conversations:** a repository whose provider holds no conversation has no Desk, plan owner or Specialist. An approved plan goes on without its owner: the ready step starts with its line and the gate shows what the plan's lines name, citing `SAL-CN-12`.
>    - **No provider named:** a repository with no `provider` in `salon.json` is refused with advice (link to where `commands.md` says it).
> 4. `docs/salon/manual/architecture.md`: cut "## Providers" to a short summary (the adapter projects, the abstraction, the list in `Salon.Cli`) with a link to `providers.md`, so that the duties are stated only there.
> 5. `docs/salon/README.md`: list `manual/providers.md` with the other manual pages, in their style.
>
> Follow the docs' existing style: plain words, short sentences, and the same headings form. Every claim must match the code; where the code differs from the substance above, write what the code does and say so in your report.
>
> Out of scope: `AGENTS.md` (the person edits it at SAL-PL-59k) and `SAL-CN-12`.
>
> Done when:
> - the five files read as above;
> - the links resolve;
> - the docs checks in the first tier pass, if there are any (`dotnet build` and the first tier).
>
> The step's line, as the user approved it: **Write the principle and the unit.** `docs/salon/design.md` gets a section "Providers" holding the text of "The principle" above, in place of the paragraph "No provider is built in", and defines a weighted token as a fixed reference price that belongs to no provider, with no number changed. `SAL-CN-4-limit.md` says the same of the unit. A new `manual/providers.md` has a section "What an adapter does": the registration, the duties of a step, the duties of a conversation (keep the session under salon's session id, report a lost session, verify isolation before offering `Resume`), and the steps to add an adapter, the `Salon.slnx` line among them. The page says that a repository whose provider holds no conversation has no Desk, plan owner or Specialist, and that an approved plan goes on without its owner, citing `SAL-CN-12`. The section "Providers" of `docs/salon/manual/architecture.md` is cut to a summary that links to the new page, so that the duties of an adapter are stated once. `docs/salon/README.md` lists the new page.
>
> This is step SAL-PL-59g of the plan in docs/salon/plans/SAL-PL-59-inference-provider-agnosticism.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: I wrote the provider docs in the five files you named and ticked `SAL-PL-59g`. `dotnet build` passes. I found no docs check in the first tier and did not run the first-tier tests. I checked the links by reading them.  - **`docs/salon/design.md`:** a "Providers" section replaces the "No provider is built in" paragraph. It holds the principle, the adapter duties and conversations as an ability. It also defines a weighted token as a fixed reference price that belongs to no provider. No number or weight changed. - **`SAL-CN-4-limit.md`:** it now says the same of the unit, in a short paragraph before "Rules". - **`manual/providers.md`:** this is new, with "What an adapter does". It covers the registration, the duties of a step, the duties of a conversation, the steps to add an adapter, no conversations and no provider named.   - **Step duties:** each is tied to the shared test in `tests/Shared/AdapterContractTests.cs`.   - **No conversations:** it cites `SAL-CN-12`.   - **No provider named:** it links `commands.md`. - **`manual/architecture.md`:** "## Providers" is cut to a short summary that links to `providers.md`. I dropped the capability-flag list and the event list from it, so the duties are stated only in the new page. - **`README.md`:** it lists `manual/providers.md`.  **Where the code differs from the substance you gave:** - The shared tests cover only some of the step duties. None holds that a step runs in the directory given, or that text, tool calls and changed files are reported. `providers.md` says each adapter's own tests hold those. - No shared test holds the conversation duties (session id, lost session, isolation before `Resume`). The only conversation tests I saw are the Claude Code adapter's own, in `TurnTests.cs`. I flagged this as a follow-up. - I wrote "verify isolation before offering `Resume`" from the `TurnRequest.HomeDirectory` comment, since I found no code that checks it. - `ConversationArchitectureTests` does not refuse by project reference alone. It scans sources for a provider's name, folders, prefixes, types and product name, and checks that Core and the engine reference only the abstractions. `providers.md` says that. It also lets the fake provider be named outside Core and the engine. - The three adapters that ship are `fake`, `claude-code` and `codex`, so the text names no one provider.  I left `AGENTS.md` and `SAL-CN-12` alone, as asked. | 75999 | ed26120a |
| check | 1 | driver | passed: build, test skipped: nothing it reads changed | 0 |  |
| review | 1 | claude-opus-5-5 | passed: - follow-up: Adding an adapter omits its ProductNames entry   `docs/salon/manual/providers.md`, "The steps to add an adapter", says `ConversationArchitectureTests` looks for "its product's name". The test gets that name from a list kept by hand, `ProductNames` in `tests/Salon.Engine.Tests/ConversationArchitectureTests.cs:49`. The test's comment says no assembly can give it. So a new adapter's product name is scanned for only once someone adds it to that list, and the five steps never say to. A sixth step, "add the harness's product name to `ProductNames`", would make the claim true for a new adapter. - follow-up: SAL-CN-4 still speaks of a default provider   `docs/salon/concepts/SAL-CN-4-limit.md`, Rules, still says "Changing the default provider leaves earlier spending counted at the rates now given." Since SAL-PL-59d there is no default provider, only the `provider` that `salon.json` names. The sentence was there before this change, but the file is in this step's territory and sits right beside the new definition of the unit. It should say "the repository's provider". - follow-up: No shared test holds the conversation duties   The author flagged this, and it holds. `tests/Shared/AdapterContractTests.cs` covers only step duties. Nothing shared checks that an adapter keeps the session under `TurnRequest.SessionId`, reports `AgentSessionLost`, or runs in `HomeDirectory` before it offers `Resume`. `providers.md` says so openly for the step duties it does not cover, and says nothing either way for the conversation duties. A shared conversation contract test would hold them for a future adapter that offers `Resume`. | 116086 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `684F351A3AC4913C`

## Checks

- check attempt 1: `build` skipped: nothing it reads changed
- check attempt 1: `test` skipped: nothing it reads changed

## Tool calls

- implement attempt 1: `read_file` 16, `list_files` 1, `search_files` 8, `build` 1, `plan_step` 1
- review attempt 1: `read_file` 10, `search_files` 11, `list_files` 2

## Friction

- review finding: review attempt 1: passed with findings: "- follow-up: Adding an adapter omits its ProductNames entry   `docs/salon/manual/providers.md`, "The steps to add an adapter", says `ConversationArchitectureTests` looks for "its product's name". The test gets that name from a list kept by hand, `ProductNames` in `tests/Salon.Engine.Tests/ConversationArchitectureTests.cs:49`. The test's comment says no assembly can give it. So a new adapter's product name is scanned for only once someone adds it to that list, and the five steps never say to. A sixth step, "add the harness's product name to `ProductNames`", would make the claim true for a new adapter. - follow-up: SAL-CN-4 still speaks of a default provider   `docs/salon/concepts/SAL-CN-4-limit.md`, Rules, still says "Changing the default provider leaves earlier spending counted at the rates now given." Since SAL-PL-59d there is no default provider, only the `provider` that `salon.json` names. The sentence was there before this change, but the file is in this step's territory and sits right beside the new definition of the unit. It should say "the repository's provider". - follow-up: No shared test holds the conversation duties   The author flagged this, and it holds. `tests/Shared/AdapterContractTests.cs` covers only step duties. Nothing shared checks that an adapter keeps the session under `TurnRequest.SessionId`, reports `AgentSessionLost`, or runs in `HomeDirectory` before it offers `Resume`. `providers.md` says so openly for the step duties it does not cover, and says nothing either way for the conversation duties. A shared conversation contract test would hold them for a future adapter that offers `Resume`."

## Files reported changed

- `docs/salon/README.md`
- `docs/salon/concepts/SAL-CN-4-limit.md`
- `docs/salon/design.md`
- `docs/salon/manual/architecture.md`
- `docs/salon/manual/providers.md`
