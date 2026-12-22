---
plan: SAL-PL-59
outcome: landed
approved: 2026-12-22T07:40:16Z
ended: 2026-12-22T23:37:01Z
branch: sal/pl-59
into: main
base: e576bb853eb00c4a8a4056a40119dc7889372fb3
tokens: 5082572
budget: 8555915
---

# Plan SAL-PL-59

Landed: its last gate, j, landed in main. At that landing these waited on the person to be marked done: SAL-PL-59k, SAL-PL-59m.

## Steps

- **a** **Name the provider in salon.json.** Mark this step done once `docs/salon/salon.json` has the member `"provider": "claude-code",` beside `"schemaVersion": 1,`, committed. Every other repository of yours that names no provider needs the same line once SAL-PL-59d is installed.
  Done, and by no task of the plan.
- **b** **Adapters register their own options.** `Salon.Providers.Abstractions` defines a provider registration: name, options with those that are executable paths marked, sign-in advice, whether a task needs a description, and how the provider is made. Each adapter under `src/Salon.Providers.*` declares one, the fake one included. One new file in `src/Salon.Cli` lists the registrations, and `NewProvider`, `KnownFlags`, both usage texts, `FullOptions` and the flags of `EvalCommand` are built from the list, so `--claude-path`, `--codex-path` and `--script` work as now. An unknown provider is refused with the registered names. An executable that cannot be started is reported with the adapter's sign-in advice. An option that two adapters declare, or that salon sets itself, is refused. A first-tier test gives `salon` a made-up registration and finds that its name and option are accepted, which catches a new provider that the command line turns away. The step updates `manual/commands.md`, `manual/evals.md` and `manual/installing.md`.
  Size: large. SAL-TK-670 (249,900 weighted tokens): merged.
- **c** **Folders and model ids from adapters.** The registration of SAL-PL-59b gains harness folders (`.claude/**`, `.codex/**`) and claimed model-id prefixes. `Salon.Core` takes both as plain data that Core defines, as a required value with no static list and no fallback. Every reader of `Policy.ProtectedPaths` (Core, Engine, Host, Eval) then protects the folder of every registered adapter in every run, also where `salon.json` cannot be read, and `.claude/**` leaves `SalonConfig.cs`. A task start, an eval and a conversation turn are refused, before anything is recorded or spent, where the model id is unfit by the rule under "The author's choices". The `claude-` check leaves `CodexProvider`. Tests catch an author on any provider changing `.codex/**`, and a Codex task started with a `claude-` id. The step changes `src/**` and `tests/**` and updates `manual/architecture.md`. The step states the refusal of an unfit model id in `manual/commands.md`, "Tasks", in `manual/workflows.md`, "Which model runs a step", and in `manual/evals.md`.
  Size: large. SAL-TK-673 (543,841 weighted tokens): merged. SAL-TK-680 (538,619 weighted tokens): merged. SAL-TK-683 (383,287 weighted tokens): merged. SAL-TK-687 (109,427 weighted tokens): merged. SAL-TK-688 (263,383 weighted tokens): merged.
- **c.1** The registration gains harness folders and claimed model-id prefixes, and Core defines the plain-data type that carries them (with the unfit-id rule), which Cli builds from the registrations.
  Done, and by no task of the plan.
- **c.2** The registered providers ride on SalonConfig, set where the configuration is loaded from a value that Cli builds once; Policy.ProtectedPaths reads their harness folders from it, and the places with no configuration (the validate command, FolderTaskFeed, TodaysWriting) pass the registered value explicitly, with tests for .codex/** on any provider and for unreadable salon.json, and manual/architecture.md.
  Done, and by no task of the plan.
- **c.4** Registered providers are required on SalonConfig with no empty default, Validator's fallback to BuiltInProtectedPaths goes, and .claude/** leaves SalonConfig.cs so that no static provider folder remains in Policy.
  SAL-TK-680: merged.
- **c.6** First-tier tests that .claude/** and .codex/** are both protected through the tool account, the profile preview and the probe.
  SAL-TK-688: merged.
- **c.3** A task start (terminal and page), an eval and a conversation turn are refused, before anything is recorded or spent, where a model id the run could use (every level and role model that resolves) is unfit by RegisteredProviders.ClaimedAgainst; the message names the id, the provider and the provider that claims the prefix.
  SAL-TK-683: merged.
- **c.5** The claude- check leaves CodexProvider; tests catch a Codex task, an eval and a conversation turn started with a claude- id, refused before anything is recorded, and a codex id or unprefixed id on claude-code not refused; the text in commands.md, workflows.md and evals.md.
  SAL-TK-687: merged.
- **d** **No default provider.** `SalonConfig.Provider` in `src/Salon.Core` has no value where `salon.json` names none, and such a file still loads. A start from the page, a plan's scheduled start, and a Desk, owner or Specialist turn are then refused, saying to add "provider" to `salon.json` and listing the registered names. A refused turn is recorded in the conversation as other refused turns are, and the person's message is kept. `salon task --provider`, `salon eval --provider` and the resumption of an earlier task work as before. `salon profile preview` and `salon explain` say that no provider is named. An eval's probe configuration that names none still runs on the eval's `--provider`. Tests catch a silent start on Claude and an old task that no longer resumes. The step updates `manual/commands.md`, `manual/workflows.md` and `manual/server.md`.
  Size: unmarked. SAL-TK-692 (594,759 weighted tokens): merged.
- **e** **Conversation roles on any provider.** `roleModels` may map `desk`, `owner` and `specialist` to a model of any configured provider, and the turn runs on that provider, in `src/Salon.Cli/Program.cs`, `src/Salon.Core/SalonJson.cs` and `src/Salon.Core/ModelSelection.cs`. A repository that names no `provider` is still refused. Where the provider configured for a conversation's role differs from the provider of the conversation's session, the conversation moves to the configured provider and begins a new session there, as after a lost session. The comparison is made in `src/Salon.Core/Conversation.cs` or `src/Salon.Engine/ConversationHost.cs`. An empty `TurnStarted.Provider`, as older logs hold, is no change. Tests catch a session of one provider given to another, and a live session of an older log that is dropped. A provider that cannot hold a conversation is refused as now, and the refusal also names the registered providers that can. A test on a simulated repository holds that an approved plan on a provider without conversations starts its ready step with its line and shows its gate, as `SAL-CN-12` says. Codex gains no conversations. The step updates `manual/commands.md` and `manual/workflows.md`.
  Size: unmarked. SAL-TK-700 (670,778 weighted tokens): merged.
- **f** **Scan all sources for provider names.** `tests/Salon.Engine.Tests/ConversationArchitectureTests.cs` takes the names to look for from the registrations and their adapter assemblies. The test scans every project of `src` (code, project files, Markdown texts, page scripts and styles), and fails where a name stands outside that provider's adapter, the file of registrations and the references of `Salon.Cli.csproj`. No adapter may name another. The fake provider may be named elsewhere in `src`, as `Salon.Mock` does, but its adapter's names stay forbidden in `Salon.Core` and `Salon.Engine`, as now. `SalonConfig.cs` loses its exemption. A second test registers a made-up provider with its own folder, prefix and option, and finds all three honoured with no other change, which catches a third adapter that needs an edit to Core, Engine, the page or the command line's lists. Such an adapter touches its own project, its tests, the file of registrations, one project reference and `Salon.slnx`.
  Size: unmarked. SAL-TK-702 (131,485 weighted tokens): merged.
- **g** **Write the principle and the unit.** `docs/salon/design.md` gets a section "Providers" holding the text of "The principle" above, in place of the paragraph "No provider is built in", and defines a weighted token as a fixed reference price that belongs to no provider, with no number changed. `SAL-CN-4-limit.md` says the same of the unit. A new `manual/providers.md` has a section "What an adapter does": the registration, the duties of a step, the duties of a conversation (keep the session under salon's session id, report a lost session, verify isolation before offering `Resume`), and the steps to add an adapter, the `Salon.slnx` line among them. The page says that a repository whose provider holds no conversation has no Desk, plan owner or Specialist, and that an approved plan goes on without its owner, citing `SAL-CN-12`. The section "Providers" of `docs/salon/manual/architecture.md` is cut to a summary that links to the new page, so that the duties of an adapter are stated once. `docs/salon/README.md` lists the new page.
  Size: small. SAL-TK-704 (192,085 weighted tokens): merged.
- **h** **One test set for every adapter.** `tests/StubClaude/Program.cs` gains, for both `claude` and `codex`, modes that report a usage limit in the form the adapter reads, give an unreadable verdict and print the tool token, and gains for `codex` the modes it lacks: a turn that hangs, a passing and a failing verdict, an error and a count of usage. A source file under `tests/`, compiled into the test project of each real adapter, runs the adapter against the stand-in and checks: only the granted tools are offered; a pass, a fail and an unreadable verdict are told apart; usage is counted once; a usage limit is reported; cancellation and the timeout leave no process; and the tool token appears in no event or result. `ClaudeCodeProvider` gains the removal of the token that `CodexProvider` has. How either adapter isolates an agent does not change. The tests carry `Tier=process`, because an adapter's duty is what it makes of a process, and `tests/Salon.Core.Tests/RealUseTests.cs` is kept up to date. Tests of one adapter that the shared set repeats are removed.
  Size: large. SAL-TK-693 (186,536 weighted tokens): merged.
- **n** **Fix 59b's usage line, order and advice.** In `src/Salon.Cli`, add `[--budget <weighted tokens>]` and `[--task-id <id>]` back to the fake provider's line of the `salon task` usage text that `ProviderRegistrations.TaskUsage` builds. In `Program.cs`, refuse a provider name that is not registered before checking whether the task needs a description, so that `salon task <workflow> --provider nope` gets the refusal that lists the registered names. In `docs/salon/manual/installing.md`, replace the sentence that points to "the one above for Claude Code" with the sign-in advice the adapter's registration gives. A first-tier test covers the usage line and the refusal order. Run the process-tier tests that start `salon` or `StubClaude`, which SAL-PL-59b did not run.
  Size: small. SAL-TK-699 (168,760 weighted tokens): merged.
- **p** **Mend Desk process tests left by 59c.4.** Five process-tier tests of `tests/Salon.Host.Tests` fail since SAL-PL-59c.4 made the registered providers required. Two `DeskMachineCommandsTests.Approving_a_proposal_with_a_workflow_assembled_for_it_runs_that_workflow` rows throw "The configuration was made without the registered providers" from `Assembly.Build`, reached through `DeskRoom`. The step finds where each of the five failures gets a config without the registered providers. Where the cause is in `src` (a `DeskRoom` or Host config that is not loaded through `ConfigLoader`), it fixes `src` and adds a first-tier test. Where the cause is in a test's setup, it fixes the setup. It adds a check that `tests/Salon.Core.Tests/TestProviders.cs` and `tests/Salon.Eval.Tests/RegisteredProvidersSetup.cs` match `Salon.Cli.ProviderRegistrations.Shipped.ForCore`. It gives `tests/Salon.Host.Tests/OwnerWithoutConversationsTests.cs` the comment that says why its tests are of the process tier, or moves them to the first tier where nothing starts a process. It runs the process tier of `tests/Salon.Host.Tests` and reports the result.
  Size: small. SAL-TK-705 (372,792 weighted tokens): merged.
- **q** **Close gaps in the scan and providers.md.** In `docs/salon/manual/providers.md`, "The steps to add an adapter" gains the step of adding the adapter's product name to `ProductNames` in `tests/Salon.Engine.Tests/ConversationArchitectureTests.cs`, and the page says plainly that no shared test holds the duties of a conversation yet. In `docs/salon/concepts/SAL-CN-4-limit.md`, "the default provider" becomes "the repository's provider". In `ConversationArchitectureTests`, the fake provider's names are forbidden in the other adapters' projects as they are in `Salon.Core` and `Salon.Engine`, so that no adapter names another provider.
  Size: small. SAL-TK-708 (130,248 weighted tokens): merged.
- **q.1** Edit providers.md and SAL-CN-4-limit.md as the step says, and forbid the fake provider's names in the other adapters' projects in ConversationArchitectureTests.
  Done, and by no task of the plan.
- **q.2** Show by planting FakeProvider in an adapter project that the scan fails.
  Done, and by no task of the plan.
- **j** **No provider stands above another.** The person judges the principle, what an adapter must do, and what the tests hold.
  Landed 2026-12-22T23:37:01Z.
- **k** **Update AGENTS.md on providers.** Make three changes to `AGENTS.md` and commit them. In the opening paragraph, put "It reaches a model only through a provider adapter." in place of "It reaches Claude Code only through a provider adapter." Under "Where things are", put `src/Salon.Providers.* the provider abstraction and adapters: ClaudeCode, Codex, and Fake for tests` in place of the line that begins `src/Salon.Providers.*`. Under "Invariants", put in place of the whole item that begins "`Salon.Core` and `Salon.Engine` reference nothing specific to any provider": "- No project of `src` but a provider's own adapter names that provider, apart from the registrations and project references of `Salon.Cli`. The fake provider, which tests and the made-up page use, may be named outside its adapter, but never in `Salon.Core` or `Salon.Engine`. Those two reach a provider only through `Salon.Providers.Abstractions`. `ConversationArchitectureTests`."
  Not done.
- **m** **Run one Codex task with no Claude.** With an installed build of the landed work, in a repository whose `salon.json` has `"provider": "codex"` and only Codex model ids, start a `direct` task from the terminal and see it reach its gate. The run spends tokens of your Codex account. Where the run stops short of the gate, tell the Desk where.
  Not done.

## Mends

- SAL-TK-676: merged.

## Landings

- 2026-12-22T23:36:52Z gate j: approved by cowtrix.
- 2026-12-22T23:37:01Z gate j: landed.

## Carried after taking in

- 2026-12-22T12:53:02Z checks at a084977b2311. No check was run there. Carried: 'build' passed at 27af429d391c (5 paths changed since); 'test' passed at 27af429d391c (5 paths changed since).

## Changes

- 2026-12-22T10:28:03Z change 1 proposed: SAL-PL-59b's review found 3 small faults and noted that its process tests were not run. One small step after SAL-PL-59d fixes the faults and runs those tests, without clashing with the files SAL-PL-59c and SAL-PL-59d change.
  - Added: - [ ] [[n]] {after d; small} **Fix 59b's usage line, order and advice.** In `src/Salon.Cli`, add `[--budget <weighted tokens>]` and `[--task-id <id>]` back to the fake provider's line of the `salon task` usage text that `ProviderRegistrations.TaskUsage` builds. In `Program.cs`, refuse a provider name that is not registered before checking whether the task needs a description, so that `salon task <workflow> --provider nope` gets the refusal that lists the registered names. In `docs/salon/manual/installing.md`, replace the sentence that points to "the one above for Claude Code" with the sign-in advice the adapter's registration gives. A first-tier test covers the usage line and the refusal order. Run the process-tier tests that start `salon` or `StubClaude`, which SAL-PL-59b did not run.
  - Changed j, which was: - [ ] [[j]] {after g, h; gate} **No provider stands above another.** The person judges the principle, what an adapter must do, and what the tests hold. - Read: `docs/salon/design.md`, "Providers" - Read: `docs/salon/manual/providers.md`, "What an adapter does" - Read: account of SAL-PL-59e - Read: account of SAL-PL-59f - Read: account of SAL-PL-59h
  - and would be: - [ ] [[j]] {after g, h, n; gate} **No provider stands above another.** The person judges the principle, what an adapter must do, and what the tests hold. - Read: `docs/salon/design.md`, "Providers" - Read: `docs/salon/manual/providers.md`, "What an adapter does" - Read: account of SAL-PL-59e - Read: account of SAL-PL-59f - Read: account of SAL-PL-59h
- 2026-12-22T10:37:46Z change 1: approved by cowtrix.
- 2026-12-22T14:00:53Z change 2 proposed: c.5 removes Codex's own claude- check and tests the refusal that c.3 builds. If it starts before c.3 is merged, Codex has no check at all and c.5's tests fail. The only change is c.5 waiting on c.3.
  - Added: - [ ] [[c.1]] The registration gains harness folders and claimed model-id prefixes, and Core defines the plain-data type that carries them (with the unfit-id rule), which Cli builds from the registrations.
  - Added: - [ ] [[c.2]] {after c.1} The registered providers ride on SalonConfig, set where the configuration is loaded from a value that Cli builds once; Policy.ProtectedPaths reads their harness folders from it, and the places with no configuration (the validate command, FolderTaskFeed, TodaysWriting) pass the registered value explicitly, with tests for .codex/** on any provider and for unreadable salon.json, and manual/architecture.md.
  - Added: - [ ] [[c.4]] {after c.1} Registered providers are required on SalonConfig with no empty default, Validator's fallback to BuiltInProtectedPaths goes, and .claude/** leaves SalonConfig.cs so that no static provider folder remains in Policy.
  - Added: - [ ] [[c.3]] {after c.1} A task start (terminal and page), an eval and a conversation turn are refused, before anything is recorded or spent, where a model id the run could use (every level and role model that resolves) is unfit by RegisteredProviders.ClaimedAgainst; the message names the id, the provider and the provider that claims the prefix.
  - Added: - [ ] [[c.5]] {after c.3} The claude- check leaves CodexProvider; tests catch a Codex task, an eval and a conversation turn started with a claude- id, refused before anything is recorded, and a codex id or unprefixed id on claude-code not refused; the text in commands.md, workflows.md and evals.md.
- 2026-12-22T14:09:06Z change 2: approved by cowtrix.
- 2026-12-22T17:41:13Z change 3 proposed: SAL-PL-59e's review ran the Host process tier and found 5 failures from SAL-PL-59c.4's required providers, one of them in the Desk's approving of an assembled workflow. No step covers them, and no check runs that tier.
  - Added: - [ ] [[c.6]] {after c.1} First-tier tests that .claude/** and .codex/** are both protected through the tool account, the profile preview and the probe.
  - Added: - [ ] [[p]] {after e; small} **Mend Desk process tests left by 59c.4.** Five process-tier tests of `tests/Salon.Host.Tests` fail since SAL-PL-59c.4 made the registered providers required. Two `DeskMachineCommandsTests.Approving_a_proposal_with_a_workflow_assembled_for_it_runs_that_workflow` rows throw "The configuration was made without the registered providers" from `Assembly.Build`, reached through `DeskRoom`. The step finds where each of the five failures gets a config without the registered providers. Where the cause is in `src` (a `DeskRoom` or Host config that is not loaded through `ConfigLoader`), it fixes `src` and adds a first-tier test. Where the cause is in a test's setup, it fixes the setup. It adds a check that `tests/Salon.Core.Tests/TestProviders.cs` and `tests/Salon.Eval.Tests/RegisteredProvidersSetup.cs` match `Salon.Cli.ProviderRegistrations.Shipped.ForCore`. It gives `tests/Salon.Host.Tests/OwnerWithoutConversationsTests.cs` the comment that says why its tests are of the process tier, or moves them to the first tier where nothing starts a process. It runs the process tier of `tests/Salon.Host.Tests` and reports the result.
  - Changed j, which was: - [ ] [[j]] {after g, h, n; gate} **No provider stands above another.** The person judges the principle, what an adapter must do, and what the tests hold. - Read: `docs/salon/design.md`, "Providers" - Read: `docs/salon/manual/providers.md`, "What an adapter does" - Read: account of SAL-PL-59e - Read: account of SAL-PL-59f - Read: account of SAL-PL-59h
  - and would be: - [ ] [[j]] {after g, h, n, p; gate} **No provider stands above another.** The person judges the principle, what an adapter must do, and what the tests hold. - Read: `docs/salon/design.md`, "Providers" - Read: `docs/salon/manual/providers.md`, "What an adapter does" - Read: account of SAL-PL-59e - Read: account of SAL-PL-59f - Read: account of SAL-PL-59h
- 2026-12-22T17:53:01Z change 3: approved by cowtrix.
- 2026-12-22T17:56:57Z change 4 proposed: The reviews of SAL-PL-59f and SAL-PL-59g found small gaps: a new adapter's product name is never scanned for, SAL-CN-4 still names a default provider, providers.md doesn't say the conversation duties are untested, and an adapter may name the fake provider.
  - Added: - [ ] [[q]] {after g; small} **Close gaps in the scan and providers.md.** In `docs/salon/manual/providers.md`, "The steps to add an adapter" gains the step of adding the adapter's product name to `ProductNames` in `tests/Salon.Engine.Tests/ConversationArchitectureTests.cs`, and the page says plainly that no shared test holds the duties of a conversation yet. In `docs/salon/concepts/SAL-CN-4-limit.md`, "the default provider" becomes "the repository's provider". In `ConversationArchitectureTests`, the fake provider's names are forbidden in the other adapters' projects as they are in `Salon.Core` and `Salon.Engine`, so that no adapter names another provider.
  - Changed j, which was: - [ ] [[j]] {after g, h, n, p; gate} **No provider stands above another.** The person judges the principle, what an adapter must do, and what the tests hold. - Read: `docs/salon/design.md`, "Providers" - Read: `docs/salon/manual/providers.md`, "What an adapter does" - Read: account of SAL-PL-59e - Read: account of SAL-PL-59f - Read: account of SAL-PL-59h
  - and would be: - [ ] [[j]] {after g, h, n, p, q; gate} **No provider stands above another.** The person judges the principle, what an adapter must do, and what the tests hold. - Read: `docs/salon/design.md`, "Providers" - Read: `docs/salon/manual/providers.md`, "What an adapter does" - Read: account of SAL-PL-59e - Read: account of SAL-PL-59f - Read: account of SAL-PL-59h
- 2026-12-22T18:07:20Z change 4: approved by cowtrix.

## Escalations

Nothing went above the plan's owner.

## Budget

5,082,572 of 8,555,915 weighted tokens used: 4,582,116 by its tasks, 500,456 by its owner's turns.
- Approved with 8,555,915 weighted tokens by cowtrix.

## Friction

- main conflicted with the plan's branch in src/Salon.Cli/Program.cs.
- The checks on the plan's branch after it took in main were stopped: the branch moved from 5b9462dd946d to c9009abd83f4.

By task, as each task's log shows it:

- SAL-TK-670: refused 1, waited 1, review finding 1.
- SAL-TK-673: refused 7, went round 1, waited 2, stopped 1, review finding 1.
- SAL-TK-676: waited 1, review finding 1.
- SAL-TK-680: refused 7, broke off 3, waited 1, stopped 1, review finding 1.
- SAL-TK-683: refused 6, waited 1, review finding 1.
- SAL-TK-687: refused 3, waited 1, review finding 1.
- SAL-TK-688: refused 5, review finding 1.
- SAL-TK-692: refused 4, waited 1, review finding 1.
- SAL-TK-693: refused 2, review finding 1.
- SAL-TK-699: refused 2, review finding 1.
- SAL-TK-700: refused 9, repeated 1, went round 1, waited 1, review finding 1.
- SAL-TK-702: review finding 1.
- SAL-TK-704: review finding 1.
- SAL-TK-705: refused 6, review finding 1.
- SAL-TK-708: refused 1, review finding 1.
