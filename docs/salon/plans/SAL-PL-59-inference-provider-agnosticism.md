# Inference providers: no provider has special standing

Each adapter brings everything salon needs to know about its provider, and no provider is taken where none is named. The person asked on 2026-12-21: "we should also take the opportunity to implement inference-provider agnosticism as a first principle. Claude, while being the first, should not be an elevated provider."

A DeepSeek adapter is a later plan. This plan leaves what a third adapter needs and assumes nothing about that harness.

Territory: src/**, tests/**, docs/salon/design.md, docs/salon/README.md, docs/salon/manual/**, docs/salon/concepts/SAL-CN-4-limit.md

## Where a repository without Claude stops today

Read from the code at `7e65a7de`. Nothing was run.

1. **No provider named.** `SalonConfig.Provider` is `claude-code` (`src/Salon.Core/SalonConfig.cs`). `src/Salon.Cli/TaskLauncher.cs` starts runs from the page with that value, so the person must write `"provider": "codex"` in `salon.json`. A terminal start names `--provider codex` itself.
2. **Claude model ids.** The person must map the levels to other ids, at the top of `models` or under `providers.codex.models`. `src/Salon.Providers.Codex/CodexProvider.cs` refuses an id that begins with `claude-`, only once a step runs.
3. **Task steps.** Task steps should then run. `docs/salon/plans/codex_adapter_plan.md` records a live author and reviewer through the adapter, in a simulated repository.
4. **Conversations: the stop.** `src/Salon.Engine/ConversationHost.cs` refuses a provider that cannot hold a conversation: "The provider 'codex' cannot hold a conversation." `src/Salon.Cli/Program.cs` makes the provider of a Desk, owner or Specialist turn from `config.Provider`, and `src/Salon.Core/SalonJson.cs` refuses a `roleModels` entry for those three roles on any other provider. So the repository has no Desk, plan owner or Specialist.

## What is there already

- `docs/salon/design.md` says "**No provider is built in.** Salon reaches a model only through an adapter".
- `src/Salon.Providers.Abstractions/IAgentProvider.cs` defines `IAgentProvider`, `IConversationProvider`, `ISessionCompressor` and `ProviderCapabilities`.
- `tests/Salon.Engine.Tests/ConversationArchitectureTests.cs` keeps provider names out of `Salon.Core` and `Salon.Engine`, from a hand-written list, and exempts `SalonConfig.cs`.
- `Policy.BuiltInProtectedPaths` in `SalonConfig.cs` holds `.claude/**` and no other harness's folder.
- Providers and options are listed by hand: `NewProvider` in `src/Salon.Cli/Composition.cs`; `KnownFlags`, the usage text and `FullOptions` in `Program.cs`; the flags and usage of `src/Salon.Cli/EvalCommand.cs`. `Program.cs` also excepts the name `fake` from needing a description.
- The top-level `models` map serves a provider with no map of its own (`SalonConfig.SelectedModels`).
- `ClaudeCodeProvider` implements `IConversationProvider`; `CodexProvider` does not. `CodexProvider` removes the tool token from output, and `ClaudeCodeProvider` has no such removal.
- `tests/StubClaude/Program.cs` stands in for both executables. `tests/Salon.Providers.Codex.Tests/` tests only the reading of the stream.
- A search of `src/Salon.Core/Texts`, `src/Salon.UI`, `src/Salon.Mock` and the concepts found no mention of Claude or Codex. In the manual, `commands.md` says to keep `claude-code` as the default. Other mentions in `commands.md`, `evals.md`, `installing.md`, `architecture.md` and `workflows.md` describe what one adapter does or how to use one adapter.

## Decided

- **The purpose.** 2026-12-21: "The first option sounds good, but we should also take the opportunity to implement inference-provider agnosticism as a first principle. Claude, while being the first, should not be an elevated provider." The first option was a new adapter project beside Codex.
- **Bounds.** Task, 2026-12-21: "No plugin loading" and "No change to how the two present adapters isolate an agent or limit its tools."
- **Choice 160 of SAL-TK-639: No provider named.** cowtrix, 2026-12-21, took option a, "Refuse, with advice": a start from the page, or a Desk, owner or Specialist turn, is refused and says to add "provider" to `salon.json`, listing the registered ones. A terminal start with `--provider` still works.
- **Choice 161 of SAL-TK-639: Codex conversations.** cowtrix, 2026-12-21, took option a, "Later plan": this plan removes what stands in the way in the shared code, states what an adapter must do to hold conversations, and keeps the honest refusal.
- **Choice 162 of SAL-TK-639: The unit of weight.** cowtrix, 2026-12-21, took option a, "Same size, neutral words": the design defines a weighted token as a fixed reference price that belongs to no provider. No configured number changes.
- **Choice 163 of SAL-TK-639: Protected folders.** cowtrix, 2026-12-21, took option a, "Harness folders only": each adapter names its own folder, and every registered adapter's folder is protected in every run. Instruction files stay editable.
- **Choice 164 of SAL-TK-639: Order with other plans.** cowtrix, 2026-12-21, took option a, "After both have landed": SAL-PL-57 and SAL-PL-58.

## The author's choices

- **A registration per adapter.** Each adapter declares in one value its name, its option names (and which are executable paths), its sign-in advice, its harness folders, the prefixes of its model ids, and how it is made. One file of `Salon.Cli` lists those values. `Salon.Cli` already references every adapter.
- **Option names stay.** `--claude-path`, `--codex-path` and `providerOptions` keep their names, because task logs and repositories hold them.
- **Unfit model ids.** An adapter claims the prefixes of the ids it can run. Salon refuses an id for a provider when another registration claims its prefix and the chosen one does not. `claude-code` claims `claude-`; `codex` claims none, so no new id is refused. A later adapter that serves `claude-` ids claims the prefix too. The fake provider takes any id.
- **Top-level `models` stays.** It is the map of whichever provider has none of its own, so it already favours no provider. Existing repositories read as before.
- **Old logs.** A task's `task.json` records its provider and options, so resumption needs no default.
- **Where the principle is written.** A "Providers" section of `design.md` states the principle, and a new `manual/providers.md` states what an adapter does. No new concept: the word "provider" keeps its ordinary meaning.
- **Shared adapter tests are worth having.** Both adapters run a process, read events and finish with an `AgentFinished`, and one stand-in serves both. The tests are a source file that each adapter's test project compiles, so `Salon.slnx` does not change.
- **Order with SAL-PL-57 and SAL-PL-58.** Every code step here shares files with those plans: `Salon.Core`, `Salon.Engine`, `Salon.Cli`, `Salon.Host` and the manual. SAL-PL-59a holds all of the steps back.

## The principle

The text SAL-PL-59g writes into `design.md`, in substance:

- Salon may assume of a provider only what the adapter declares: its registration and its `ProviderCapabilities`. Salon assumes no provider's name, model ids, folders, options or default.
- To be a provider, an adapter runs a step in the directory given, with no tools but those granted; reports text, tool calls, changed files and usage, each token once; ends with one `AgentFinished` that tells a verdict from no answer; reports a usage limit; obeys cancellation and the timeout; and writes no secret into its events.
- Conversations are an ability, not a condition. A provider that holds them implements `IConversationProvider`, declares `Resume`, and reports a lost session. Where a provider lacks an ability, salon refuses and says so.

## Open

- Whether an approved plan finishes where its owner can take no turn. SAL-PL-59e finds out; the text of `manual/providers.md` in SAL-PL-59g waits on the answer.

## Steps

- [ ] [[a]] {human} **Confirm both plans and name a provider.** Mark this step done once SAL-PL-57 and SAL-PL-58 have landed on main and `docs/salon/salon.json` has the member `"provider": "claude-code",` beside `"schemaVersion": 1,`, committed. Every other repository of yours that names no provider needs the same line once SAL-PL-59d is installed.
- [ ] [[b]] {after a; large} **Adapters register their own options.** `Salon.Providers.Abstractions` defines a provider registration: name, options with those that are executable paths marked, sign-in advice, whether a task needs a description, and how the provider is made. Each adapter under `src/Salon.Providers.*` declares one, the fake one included. One new file in `src/Salon.Cli` lists the registrations, and `NewProvider`, `KnownFlags`, both usage texts, `FullOptions` and the flags of `EvalCommand` are built from the list, so `--claude-path`, `--codex-path` and `--script` work as now. An unknown provider is refused with the registered names. An executable that cannot be started is reported with the adapter's sign-in advice. An option that two adapters declare, or that salon sets itself, is refused. A first-tier test gives `salon` a made-up registration and finds that its name and option are accepted, which catches a new provider that the command line turns away. The step updates `manual/commands.md`, `manual/evals.md` and `manual/installing.md`.
- [ ] [[c]] {after b; large} **Folders and model ids from adapters.** The registration of SAL-PL-59b gains harness folders (`.claude/**`, `.codex/**`) and claimed model-id prefixes. `Salon.Core` takes both as plain data that Core defines, as a required value with no static list and no fallback. Every reader of `Policy.ProtectedPaths` (Core, Engine, Host, Eval) then protects the folder of every registered adapter in every run, also where `salon.json` cannot be read, and `.claude/**` leaves `SalonConfig.cs`. A task start, an eval and a conversation turn are refused, before anything is recorded or spent, where the model id is unfit by the rule under "The author's choices". The `claude-` check leaves `CodexProvider`. Tests catch an author on any provider changing `.codex/**`, and a Codex task started with a `claude-` id. The step changes `src/**` and `tests/**` and updates `manual/architecture.md`.
- [ ] [[d]] {after c} **No default provider.** `SalonConfig.Provider` in `src/Salon.Core` has no value where `salon.json` names none, and such a file still loads. A start from the page, a plan's scheduled start, and a Desk, owner or Specialist turn are then refused, saying to add "provider" to `salon.json` and listing the registered names. A refused turn is recorded in the conversation as other refused turns are, and the person's message is kept. `salon task --provider`, `salon eval --provider` and the resumption of an earlier task work as before. `salon profile preview` and `salon explain` say that no provider is named. An eval's probe configuration that names none still runs on the eval's `--provider`. Tests catch a silent start on Claude and an old task that no longer resumes. The step updates `manual/commands.md`, `manual/workflows.md` and `manual/server.md`.
- [ ] [[e]] {after d} **Conversation roles on any provider.** `roleModels` may map `desk`, `owner` and `specialist` to a model of any configured provider, and the turn runs on that provider, in `src/Salon.Cli/Program.cs`, `src/Salon.Core/SalonJson.cs` and `src/Salon.Core/ModelSelection.cs`. A repository that names no `provider` is still refused. A conversation keeps the provider of its session, and a change of provider begins a new session as a lost session does. A provider that cannot hold a conversation is refused as now, and the refusal also names the registered providers that can. Codex gains no conversations. The step finds out from the code and a simulated test whether an approved plan finishes where its owner can take no turn, and says the answer in its account. The step updates `manual/commands.md` and `manual/workflows.md`.
- [ ] [[f]] {after e} **Scan all sources for provider names.** `tests/Salon.Engine.Tests/ConversationArchitectureTests.cs` takes the names to look for from the registrations and their adapter assemblies, the fake provider aside. The test scans every project of `src` (code, project files, Markdown texts, page scripts and styles), and fails where a name stands outside that provider's adapter, the file of registrations and the references of `Salon.Cli.csproj`. No adapter may name another. `SalonConfig.cs` loses its exemption. A second test registers a made-up provider with its own folder, prefix and option, and finds all three honoured with no other change, which catches a third adapter that needs an edit to Core, Engine, the page or the command line's lists. Such an adapter touches its own project, its tests, the file of registrations, one project reference and `Salon.slnx`.
- [ ] [[g]] {after f; small} **Write the principle and the unit.** `docs/salon/design.md` gets a section "Providers" holding the text of "The principle" above, in place of the paragraph "No provider is built in", and defines a weighted token as a fixed reference price that belongs to no provider, with no number changed. `SAL-CN-4-limit.md` says the same of the unit. A new `manual/providers.md` has a section "What an adapter does": the registration, the duties of a step, the duties of a conversation (keep the session under salon's session id, report a lost session, verify isolation before offering `Resume`), and the steps to add an adapter, the `Salon.slnx` line among them. The page says what SAL-PL-59e found about a plan whose owner can take no turn. `docs/salon/README.md` lists the new page.
- [ ] [[h]] {after c} **One test set for every adapter.** A source file under `tests/`, compiled into the test project of each real adapter, runs the adapter against the stand-in and checks: only the granted tools are offered; a pass, a fail and an unreadable verdict are told apart; usage is counted once; a usage limit is reported; cancellation and the timeout leave no process; and the tool token appears in no event or result. `ClaudeCodeProvider` gains the removal of the token that `CodexProvider` has. How either adapter isolates an agent does not change. The tests carry `Tier=process`, because an adapter's duty is what it makes of a process, and `tests/Salon.Core.Tests/RealUseTests.cs` is kept up to date. Tests of one adapter that the shared set repeats are removed.
- [ ] [[j]] {after g, h; gate} **No provider stands above another.** The person judges the principle, what an adapter must do, and what the tests hold.
  - Read: `docs/salon/design.md`, "Providers"
  - Read: `docs/salon/manual/providers.md`, "What an adapter does"
  - Read: account of SAL-PL-59e
  - Read: account of SAL-PL-59f
  - Read: account of SAL-PL-59h
- [ ] [[k]] {after j; human} **Update the invariant in AGENTS.md.** In the invariant that begins "`Salon.Core` and `Salon.Engine` reference nothing specific to any provider", put in place of the whole item: "- No project of `src` but a provider's own adapter names that provider, apart from the registrations in `Salon.Cli`, and `Salon.Core` and `Salon.Engine` reach a provider only through `Salon.Providers.Abstractions`. `ConversationArchitectureTests`."
- [ ] [[m]] {after j; human; spends} **Run one Codex task with no Claude.** With an installed build of the landed work, in a repository whose `salon.json` has `"provider": "codex"` and only Codex model ids, start a `direct` task from the terminal and see it reach its gate. The run spends tokens of your Codex account. Where the run stops short of the gate, tell the Desk where.

## Verification

Each step runs `dotnet build` and the first tier. SAL-PL-59b, SAL-PL-59d, SAL-PL-59e and SAL-PL-59h change what starts `salon` or a harness, so those steps also run the process tests of what they changed. SAL-PL-59f holds the principle from then on. No step that an agent builds needs a live provider. SAL-PL-59m is the only live trial.
