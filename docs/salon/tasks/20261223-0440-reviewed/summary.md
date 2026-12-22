---
task: 20261223-0440-reviewed
address: SAL-TK-702
workflow: reviewed
steps: SAL-PL-59f
stopped: reviewed
started: 2026-12-22T17:40:57Z
ended: 2026-12-22T17:48:34Z
branch: sal/tk-702
base: fa6da1a50ad83984265dad0701ba26723788eca5
tokens: 131485
by-model: claude-opus-5-5=32694, claude-sonnet-5-5=66097
budget: 0
---

# Task 20261223-0440-reviewed

## Task

> Goal: from now on a test holds the principle. No project of `src` names a provider outside that provider's own adapter, and a new adapter needs no edit to Core, Engine, the page or the command line's lists.
>
> Where things stand on `sal/pl-59` (re-read; lines move):
> - `tests/Salon.Engine.Tests/ConversationArchitectureTests.cs`:
>   - a hand-written `ProviderNames` list (about line 8: "ClaudeCode", "Claude Code", "claude-code", "ClaudeCommand", "ClaudeStream", "Salon.Providers.Codex", "CodexProvider", "CodexStream", "Salon.Providers.Fake", "FakeProvider", "FakeScript");
>   - it scans only `Salon.Core` and `Salon.Engine`;
>   - it exempts `Salon.Core/SalonConfig.cs` (about line 39).
> - The registrations:
>   - `src/Salon.Providers.Abstractions/ProviderRegistration.cs`;
>   - one per adapter: `src/Salon.Providers.ClaudeCode/ClaudeCodeRegistration.cs`, `src/Salon.Providers.Codex/CodexRegistration.cs`, `src/Salon.Providers.Fake/FakeRegistration.cs`;
>   - the list in `src/Salon.Cli/ProviderRegistrations.cs` (`Shipped`, `ForCore`).
> - `src/Salon.Cli/Salon.Cli.csproj` references the three adapters. `src/Salon.Mock` names the fake provider (`Provider = "fake"`), which is allowed.
>
> What to build:
> 1. Rewrite the scan in `ConversationArchitectureTests.cs`.
>    - Build the names to look for, per provider, from the shipped registrations and their adapter assemblies:
>      - the registration's name;
>      - its option names;
>      - its harness folder names (e.g. `.codex`);
>      - the adapter assembly's name;
>      - the names of the adapter's public and internal types (e.g. `CodexProvider`, `ClaudeStream`).
>      Add any other names you judge needed to catch a mention, such as a product name ("Claude Code", "Codex"). Derive what you can; a short per-adapter list of extra words is fine, with a comment saying why.
>    - Scan every project folder under `src`: `*.cs`, `*.csproj`, `*.md`, and the page's `*.js` and `*.css` under `wwwroot`. Skip `bin/` and `obj/`, and skip test data that is plainly not salon's own code (e.g. `src/Salon.Eval/Cases/**`, the case repositories). Say what you skip and why.
>    - Fail with file, line and name where a provider's name stands outside:
>      - that provider's own adapter project;
>      - `src/Salon.Cli/ProviderRegistrations.cs`;
>      - the `ProjectReference` lines of `src/Salon.Cli/Salon.Cli.csproj`.
>    - No adapter may name another provider.
>    - The fake provider's names may stand elsewhere in `src` (as in `Salon.Mock`), except in `Salon.Core` and `Salon.Engine`, where they stay forbidden.
>    - `SalonConfig.cs` loses its exemption.
>    - The words "provider", "model" and the like are not provider names. Model id prefixes such as `claude-` count as names only where they are a claimed prefix. Decide how to avoid false hits, such as `claude-path` in a registration, and keep the rule strict.
> 2. Fix every mention the new scan finds in `src` by moving it into the adapter or the registrations. Don't add exemptions to make the scan pass, other than the three places above and the fake rule. If a mention cannot move without a change outside the territory, stop and report it.
> 3. Add a second test that registers a made-up provider with its own name, harness folder, claimed model prefix and option, using only a test-side registration given where the program takes its list (the seam `ProviderRegistrationTests` already uses). Assert that, with no other change:
>    - the command line accepts its name and option;
>    - its folder is protected in a run (`Policy.ProtectedPaths` from the config salon loads with that registration);
>    - an id with its prefix is refused for another provider and accepted for it.
>    Use the page or command lists only through salon's real code paths, never by editing them.
> 4. In the test's summary comment, list the files a third adapter touches: its own project, its tests, `ProviderRegistrations.cs`, one `ProjectReference` in `Salon.Cli.csproj`, and `Salon.slnx`.
>
> Out of scope:
> - the manual and `design.md` (SAL-PL-59g);
> - `AGENTS.md`, which the person edits;
> - giving Codex conversations;
> - fixing the process-tier Desk test failures that SAL-PL-59e's review saw. They are not this step's.
>
> Done when:
> - `dotnet build` and the first tier pass;
> - the scan fails if you add `"claude-code"` to a file in `Salon.Engine` or `"codex"` to the ClaudeCode adapter (try it, then revert);
> - the made-up provider test passes with no change to `src` lists.
>
> The step's line, as the user approved it: **Scan all sources for provider names.** `tests/Salon.Engine.Tests/ConversationArchitectureTests.cs` takes the names to look for from the registrations and their adapter assemblies. The test scans every project of `src` (code, project files, Markdown texts, page scripts and styles), and fails where a name stands outside that provider's adapter, the file of registrations and the references of `Salon.Cli.csproj`. No adapter may name another. The fake provider may be named elsewhere in `src`, as `Salon.Mock` does, but its adapter's names stay forbidden in `Salon.Core` and `Salon.Engine`, as now. `SalonConfig.cs` loses its exemption. A second test registers a made-up provider with its own folder, prefix and option, and finds all three honoured with no other change, which catches a third adapter that needs an edit to Core, Engine, the page or the command line's lists. Such an adapter touches its own project, its tests, the file of registrations, one project reference and `Salon.slnx`.
>
> This is step SAL-PL-59f of the plan in docs/salon/plans/SAL-PL-59-inference-provider-agnosticism.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: The new scan is in place. The build passes, and the two test classes I touched pass: 33 tests in `ConversationArchitectureTests` and `ProviderRegistrationTests`. I did not run the whole first tier; the workflow's check step does that.  **The scan** (`tests/Salon.Engine.Tests/ConversationArchitectureTests.cs`) - **Where it looks:** every project under `src`, in `*.cs`, `*.csproj`, `*.md`, `*.json`, `*.razor`, `*.js` and `*.css`. - **What it skips:** `bin/`, `obj/` and `Salon.Eval/Cases/**`. The cases are made-up repositories, not salon's own code. I added `.json` and `.razor` to your list. - **Where each name may stand:** only in that provider's adapter, in `src/Salon.Cli/ProviderRegistrations.cs`, and on the `ProjectReference` lines of `Salon.Cli.csproj`. A failure prints `file:line` and the provider. - **Fake provider:** its names are allowed outside Core and Engine. - **Exemption:** `SalonConfig.cs` no longer has one. - **Names derived per provider:**   - the registration name and option names, matched only when quoted or as `--flag`, so "script" and "fake" don't hit ordinary words;   - the adapter assembly name and the harness folders;   - claimed model prefixes, matched whichever the case;   - the adapter's top-level type names, minus any that Core, Engine or Abstractions also use. - **Hand-listed extras:** "Claude" and "Codex", matched whichever the case. No assembly says what its harness is called. A comment in the test says so. - **Removed:** the old project-file test, which the scan now covers.  **The fixes the scan needed** - It found one mention: a doc comment in `ProviderRegistration.cs` that named `--claude-path`. It now says `--tool-path`. - I added `ProviderRegistrations.All`, which exposes the registrations so the test can read them.  **The made-up provider test** (`ProviderRegistrationTests`) - It registers "third-harness" with `--third-path`, `.third/**` and the prefix `third-`, next to the three shipped registrations. - It checks that the command line accepts the name and option. - It checks that `.third/x` is protected in a config parsed with that registration. - It checks that `third-model` is refused for `codex` and `claude-code` and accepted for the third provider. - It uses no edit to any `src` list.  **Mutation check:** I added `"claude-code"` to `Driver.cs` in `Salon.Engine`, and `"codex"` to the ClaudeCode adapter. The scan failed on both, and I reverted both.  **Third adapter:** the summary comment on `ConversationArchitectureTests` lists the files it touches: its own project, its tests, `ProviderRegistrations.cs`, one `ProjectReference` and `Salon.slnx`.  **Not checked:** - The `Salon.slnx` part of that list is only stated, not tested. - I did not run the process tier.  I ticked `SAL-PL-59f` in the plan. | 66097 | d409e9b3 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | passed: - follow-up: An adapter may name the fake provider and pass   In `ConversationArchitectureTests`, the check `name.Provider != Fake \|\| inCoreOrEngine` lets the fake provider's names stand in any project outside Core and Engine, the ClaudeCode and Codex adapters included. The task allows the fake's names "elsewhere in src", so this follows its words. It still loosens "no adapter may name another provider". Treating the adapter projects like Core and Engine for the fake would close the gap. - unverified: Mutation runs not repeated here   This step could not edit files, so I did not repeat the author's runs that put `"claude-code"` into `Salon.Engine` and `"codex"` into the ClaudeCode adapter. I read the patterns instead. The quoted registration name and the case-blind product words "Claude" and "Codex" match both, outside their own adapter, so the scan fails on each. | 65388 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `684F351A3AC4913C`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 9,736 tests passed

## Tool calls

- implement attempt 1: `read_file` 8, `search_files` 5, `list_files` 1, `test` 2, `build` 1, `plan_step` 1
- review attempt 1: `read_file` 1, `search_files` 2, `test` 1

## Friction

- review finding: review attempt 1: passed with findings: "- follow-up: An adapter may name the fake provider and pass   In `ConversationArchitectureTests`, the check `name.Provider != Fake || inCoreOrEngine` lets the fake provider's names stand in any project outside Core and Engine, the ClaudeCode and Codex adapters included. The task allows the fake's names "elsewhere in src", so this follows its words. It still loosens "no adapter may name another provider". Treating the adapter projects like Core and Engine for the fake would close the gap. - unverified: Mutation runs not repeated here   This step could not edit files, so I did not repeat the author's runs that put `"claude-code"` into `Salon.Engine` and `"codex"` into the ClaudeCode adapter. I read the patterns instead. The quoted registration name and the case-blind product words "Claude" and "Codex" match both, outside their own adapter, so the scan fails on each."

## Files reported changed

- `src/Salon.Cli/ProviderRegistrations.cs`
- `src/Salon.Engine/Driver.cs`
- `src/Salon.Providers.Abstractions/ProviderRegistration.cs`
- `src/Salon.Providers.ClaudeCode/ClaudeCommand.cs`
- `tests/Salon.Engine.Tests/ConversationArchitectureTests.cs`
- `tests/Salon.Engine.Tests/ProviderRegistrationTests.cs`
