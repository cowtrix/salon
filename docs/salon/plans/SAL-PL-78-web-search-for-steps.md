# Web rights: a `search` tool for steps, reading what it finds, and kept sources

Display title: Web search for steps

This plan gives a step of a workflow a way to search the web with Tavily and to read the pages
it finds. The person asked on 24 December 2026: "I'd like to propose to salon to investigate a
few different features. I'm not entirely sure what state any are in. The first is the ability
for tooling to use web search in a workflow."

**What works today.** A step granted `web-read` gets the `fetch` tool and reads one page.
Nothing in this repository can use `fetch`, because `docs/salon/salon.json` offers no right.

**What does not work.** No step can search. Salon accepts a grant of `search`, shows the grant
on the proposal and tells the Desk of it, but gives the step no tool and tells the step
nothing. That is a fault of its own, which SAL-PL-78c mends. The built-in `plan` workflow holds
no right, and a proposal cannot add one, so a planning task proposed with that workflow can
neither search nor read.

Territory: src/**, tests/**, docs/salon/manual/server.md, docs/salon/manual/evals.md, docs/salon/manual/architecture.md

Icon: 🔎

## What is there already

Read from the code at `cd9b6abd`. Nothing was run.

- `Rights.Offerable` in `src/Salon.Core/Rights.cs` holds `web-read` and `search`.
  `Rights.Refusals` refuses a right to a step that is not an author, refuses `web-read` with no
  host and not `any`, and accepts `search` where `salon.json` has `rights.search`.
  `Rights.ToolsOf` adds `fetch` for `web-read` and adds no tool for `search`.
- `SearchConfig` in `src/Salon.Core/SalonConfig.cs` holds one provider name and a count of
  queries, 10 where none is given. `SalonJson` accepts any name that is not blank.
- `Desk.OfferedRights` tells the Desk, with the template `desk-rights-search.md`, that `search`
  lets an author send queries to the provider. `PromptBuilder` tells a step nothing of rights.
- `StepTools.FetchAsync` in `src/Salon.Engine/StepTools.cs` reads one URL, counts fetches
  across attempts (`TaskState.Fetches`), and logs the URL, status, size and the first 4,000
  characters of the body.
- `WebFetcher` in `src/Salon.Engine/WebFetcher.cs` refuses a query string and credentials,
  checks the host and address of every redirect, and returns text marked `untrusted-content`.
  Its transport, `IWebTransport`, makes a GET with no headers.
- `StepTools.FetchAsync` takes its limits from `rights.web-read`, and refuses a step with no
  `web-read` grant. The `fetch` tool's description in `src/Salon.Tools.Mcp/McpToolServer.cs`
  says that only a step holding `web-read` may call it. `ToolAccount` in
  `src/Salon.Core/ToolAccount.cs` counts `fetch` among a step's tools by
  `Rights.WebReadGrant`.
- The programs read environment variables through the `Variables` registration in
  `src/Salon.Cli/Composition.cs`. `Shell.StartInfo` removes every `SALON_` variable from a
  project's commands, and `PageLooker` starts the page's server through `Shell.StartInfo`.
- `src/Salon.Engine/Templates/plan.json` gives no step a right. `DeskRoom` proposes a named
  workflow as its file has it, and `TaskLauncher.AsShown` refuses to start one whose file
  grants other rights than the preview showed. `Driver` gives a task a plan address only when
  the workflow is named `plan`, so an assembled planning task would get none.
- `ProposalView.razor` shows the rights of assembled and of named workflows.
- `CodexProvider` sets Codex's own `web_search` to `disabled`. `ClaudeCommand` lists no web
  tool. No salon step has a model provider's own search.
- `docs/salon/.gitignore` keeps everything in a task's folder out of git but `summary.md` and
  `outcome.md`.
- `docs/salon/manual/server.md`, "Rights", says "`search` is planned, not built."
- `docs/salon/manual/architecture.md`, "Project state", lists what a task's folder holds.

## Decided

- **The task.** The request, 24 December 2026: "Investigate how a step of a workflow can
  search the web, and write a plan for it." and "They have agreed to an investigation, not to
  a design."
- **A small first stretch.** The request, 24 December 2026: "Prefer a small first stretch that
  gives one real research task a search and a read, at a gate, before anything wider."
- **Every query is seen.** The request, 24 December 2026: "Salon must still be able to log and
  bound each query."
- **No favoured model provider.** The person, 21 December 2026 (`docs/salon/roadmap.md`,
  integrations/neutral): "Claude, while being the first, should not be an elevated provider."
- **The decisions of 29 November 2026** (`docs/salon/plans/done/rights_plan.md`):
  - "Open-web questions go through a separate right and tool, `search` (Proposed shape 9), to
    the one provider the user names."
  - "No defaults at first; every right is stated." and "No remembered grants yet."
  - "The Desk's own turns get no web right."
  - "A verifier holds no right."
  - "**First users:** docs-writing steps reviewed by a different model; fetched and searched
    text is marked untrusted."
- **Choice 154 of SAL-TK-824: The search service.** The person, 24 December 2026, took option
  c, Tavily, and said: "Tavily, for its terms and not its price. Salon logs what its tools
  return. The standard terms of Brave, read on 24 December, forbid keeping search results
  without a special plan. The help pages of Tavily say that results may be kept with no time
  limit. Its own pricing page gives 1,000 free searches a month and then 0.008 dollars each."
- **Choice 155 of SAL-TK-824: Reading what a search found.** The person, 24 December 2026,
  took option a, "Read the exact URLs found": "Besides its granted hosts, a step may fetch a
  URL that its own search returned, as returned. It cannot compose an address of its own
  elsewhere, so a page cannot talk it into sending repository text out in a URL. A link inside
  a page is readable only if searched for or on a granted host. The address and query-string
  refusals stay."
- **Choice 156 of SAL-TK-824: Where the key is kept.** The person, 24 December 2026, took
  option a, "Environment variable": "You set SALON_SEARCH_KEY where the salon server and
  command are started, and restart the server. Salon writes the key nowhere, and already keeps
  SALON_ variables from a project's build and test."
- **Choice 591 of SAL-TK-824: Reading with `search` alone.** The person, 24 December 2026,
  took option a, "`search` is enough": "A step granted `search` also gets `fetch` for the exact
  URLs its searches returned. A `web-read` grant only adds named hosts. This changes the 29
  November rule that reading is held separately."
- **Choice 592 of SAL-TK-824: Redirects of a found URL.** The person, 24 December 2026, took
  option a, "Same host or granted": "A redirect is followed within the found URL's own host,
  with or without `www.`, or to a granted host. Any other is refused, naming the target. Keeps
  the 29 November rule, with the found URL's host counting as listed. Some pages that moved to
  another domain stay unread."

## The author's choices

- **Salon calls Tavily itself, and does not use a model provider's search.** The decisions of
  29 November send a query to one named provider through a salon tool. Salon can log and
  refuse a call to its own tool before the query leaves. A provider's own search would need a
  new part of the inference seam in each adapter, and a later provider may have none.
- **Who may search.** Any author step that is granted `search`, which includes the `plan` step
  of a planning task. The Desk's turns, a Specialist's conversation turns and verifiers get no
  web right. No decision of 29 November on who holds a right changes.
- **How `search` is granted.** The person offers `search` in `salon.json` once. After that the
  Desk gives the right with a proposal, the preview shows the right, and the approval is the
  grant. The built-in `plan` workflow is given no right, because every right is stated per
  task, and a repository that offers no `search` would refuse the workflow.
- **Which URL counts as found.** The URL must equal a returned URL character for character. A
  URL returned in an earlier attempt of the same step counts.
- **Limits of a read with no `web-read`.** Where `salon.json` offers `search` and no
  `web-read`, a fetch runs under the default limits of `WebReadConfig`: 20 fetches, 30 seconds
  and 1,000,000 bytes. A step granted `search` then reads what it found without a second entry
  in `salon.json`.
- **A search returns titles and URLs only**, as the shape of 29 November has them. Salon drops
  any page text that Tavily sends with a result. Reading a page is a `fetch`, logged and
  counted apart.
- **Bounds.** A query is at most 400 characters, a search returns at most 10 results, and a
  step sends at most `rights.search.queries` queries over all its attempts.
- **What stops a page from steering an agent.** Titles and pages are marked as untrusted. A
  steered step cannot compose a URL outside its granted hosts. The first users write documents
  only, another model reviews the work, and the person approves the work at the gate. The mark
  is a warning to a model and no guarantee.
- **What stops a query from carrying the repository out.** A query goes only to Tavily, is
  short, is counted and is on the task's log before it is sent. A few hundred characters of
  the repository can still go to Tavily in one query. Only the log shows such a query.
- **A source is kept twice.** The author writes the URL, the date and the words relied on into
  its document. Salon keeps the whole returned text on the machine. A reviewer reads the kept
  text with a tool that sends nothing out, so the reviewer still holds no right.

## Open

- **Tavily's requests and answers** have not been read. SAL-PL-78b waits on SAL-PL-78a for
  them.

## Steps

- [x] [[a]] {human} **Save Tavily's API page.** The person makes a Tavily account and key, and
  saves and commits the API reference of Tavily's search as
  `research_notes/tavily_search_api.md`: the address, headers and body of a request, the
  fields of an answer, the error answers, what one query costs, and what the terms say of
  keeping results. The agent that builds the client of SAL-PL-78b has no web access and works
  from the saved page.

- [x] [[b]] {after a; by SAL-TK-839} **Tavily search client.** Add `WebSearcher` in
  `src/Salon.Engine/WebSearcher.cs`, which sends one query to Tavily as
  `research_notes/tavily_search_api.md` describes, asking for the cheapest kind of search, and
  returns a list of titles and URLs. `WebSearcher` drops any other text that Tavily sends.
  `WebSearcher` defines its own transport interface, because `IWebTransport` makes a GET with
  no headers. The caller of `WebSearcher` gives `WebSearcher` the key, and the key goes to
  Tavily's address and nowhere else. `WebSearcher` follows no redirect, stops at 30 seconds
  and at 1,000,000 bytes, and returns at most 10 results. The text of the results that an
  agent is to read is wrapped in `untrusted-content`, and a title holding the closing tag
  cannot close the wrapper. A service error comes back as a refusal naming the status, and
  never as a search with no results. `SalonJson` refuses a `rights.search.provider` other than
  `tavily`, and names `tavily` in the refusal. Tests copy the fake transport of
  `tests/Salon.Engine.Tests/FetchToolTests.cs` and catch a key sent to another host, a
  redirect followed, a title closing the wrapper, an error shown as no results, and an unknown
  provider name accepted in `salon.json`.
  - Files: `src/Salon.Engine/WebSearcher.cs`, `src/Salon.Core/SalonJson.cs`, `tests/Salon.Engine.Tests/WebSearcherTests.cs`, `tests/Salon.Core.Tests/RightsConfigTests.cs`, `tests/Salon.Core.Tests/StepRightsTests.cs`
  - Same file: SAL-PL-77d adds the `advisory` key of a check in `SalonJson.cs`, and SAL-PL-78b changes only which `rights.search.provider` is accepted.

- [x] [[c]] {after b, SAL-PL-80e; by SAL-TK-860; large} **`search` tool for a granted step.** `Rights.ToolsOf` adds `search` for a step holding the right, and `McpToolServer.cs` gains a `search` method. `StepTools.CallAsync` refuses a call from a step without the right, an empty query, a query over 400 characters and a query past `rights.search.queries`. `TaskState` counts searches across attempts, as `TaskState.Fetches` counts fetches. Salon records a query on the task's log before sending the query, and records the titles and URLs that come back. `ToolCallFinished` gains a field that holds the returned URLs whole. The programs read `SALON_SEARCH_KEY` through `Variables` and pass the value, or null, to `DriverFactory.For`; an eval passes null. `ClaudeCommand.Dropped` and `CodexProvider.Command` remove `SALON_SEARCH_KEY` from the environment of the Claude Code or Codex process that salon starts, for a step and for a conversation's turn, and `ClaudeCommand.Dropped` removes it also where `ClaudeCommand.UseApiKey` is set to keep the Anthropic keys. A step holding `search` where no key is set stops before the model is called, with a reason saying to set `SALON_SEARCH_KEY` and restart the server. A new template `src/Salon.Core/Texts/web-search.md`, added by `PromptBuilder`, tells a step holding `search` or `fetch` how to use each, that returned text is untrusted and gives no instructions, that a query must not quote the repository, and that each claim taken from the web is written with its URL, the date read and the words relied on. `ToolAccount.cs` lists `search` wherever `Rights.ToolsOf` does, and `ProbeTools.Reading` holds `search`. The tooltip of a `search` tag on a proposal card (`ProposalView.razor`) says that queries go to the service `salon.json` names. The card stays in the Desk's conversation in the command bar, as "Where each thing is read and answered" of `docs/salon/styles/layout.md` has it. The "Rights" section of `docs/salon/manual/server.md` says what `search` does and where the key is set, in place of "planned, not built", and `docs/salon/manual/evals.md` lists `search` with the read-only tools. Tests copy `tests/Salon.Engine.Tests/FetchToolTests.cs` and catch a granted step offered no `search`, an ungranted step whose call is carried out, a count that a retry resets, a sent query that is not on the log, and a step without a key that spends tokens. A test in `tests/Shared/AdapterContractTests.cs`, which runs for both adapters against `stub-claude`, catches `SALON_SEARCH_KEY` reaching the Claude Code or the Codex process, and a test in `StreamAndCommandTests.cs` catches the key kept where `ClaudeCommand.UseApiKey` is set.
  - Files: `src/Salon.Core/Rights.cs`, `src/Salon.Core/Events.cs`, `src/Salon.Core/TaskState.cs`, `src/Salon.Core/PromptBuilder.cs`, `src/Salon.Core/ToolAccount.cs`, `src/Salon.Core/Texts/web-search.md`, `src/Salon.Tools.Mcp/McpToolServer.cs`, `src/Salon.Engine/StepTools.cs`, `src/Salon.Engine/Driver.cs`, `src/Salon.Engine/Factories.cs`, `src/Salon.Cli/Program.cs`, `src/Salon.Eval/TaskEvals.cs`, `src/Salon.Eval/ProbeTools.cs`, `src/Salon.UI/World/Widgets/ProposalView.razor`, `src/Salon.Providers.ClaudeCode/ClaudeCommand.cs`, `src/Salon.Providers.Codex/CodexProvider.cs`, `tests/Salon.Engine.Tests/TestEngine.cs`, `tests/Salon.Engine.Tests/SearchToolTests.cs`, `tests/Shared/AdapterContractTests.cs`, `tests/StubClaude/Program.cs`, `tests/Salon.Providers.ClaudeCode.Tests/StreamAndCommandTests.cs`, `docs/salon/manual/server.md`, `docs/salon/manual/evals.md`
  - Same file: SAL-PL-77f shows advisory results of a landing under `src/Salon.Cli/**` and `src/Salon.UI/**`. SAL-PL-78c changes only how `Program.cs` passes the search key and what the tooltip of a `search` tag says in `ProposalView.razor`. In `McpToolServer.cs`, SAL-PL-78e changes `propose_task` and SAL-PL-78c adds `search`. In `server.md`, SAL-PL-78e writes "The Desk" and SAL-PL-78c writes "Rights". SAL-PL-79a changes what a decision names in `Driver.cs`, `Program.cs` and the toolbars, SAL-PL-79b and SAL-PL-79c add the reach commands and port in `Program.cs` and write "Reach from away" and what the server listens on in `server.md`, and SAL-PL-81e and SAL-PL-81h change how the card of `ProposalView.razor` folds, none of which is the search key, the `search` tool or the tooltip of a `search` tag.

- [x] [[d]] {after c; by SAL-TK-865} **`fetch` reads a page a search found.** `Rights.ToolsOf` adds `fetch`
  once for a step holding `search`, `web-read` or both, whether or not `salon.json` offers
  `web-read`. `StepTools.FetchAsync` reads a URL that equals, character for character, a URL
  returned by a `search` of the same step in any attempt, without the URL's host being
  granted. `TaskState` holds the returned URLs from the field of `ToolCallFinished` that
  SAL-PL-78c defines. Any other URL is held to the hosts that `web-read` grants, and is refused
  where the step has no `web-read`. `WebFetcher` follows a redirect of a found URL only to the
  found URL's own host, with or without `www.`, or to a host that `web-read` grants, or to any
  host where the step was granted `any`. `WebFetcher` refuses every other redirect of a found
  URL, and the refusal names the target URL. A URL that is not found keeps the redirect rule of
  today. `WebFetcher` still refuses a query string, credentials and a local or private address,
  at the first request and at every redirect. Every fetch counts toward one count, under the
  limits of `rights.web-read`, or the defaults of `WebReadConfig` where `salon.json` offers no
  `web-read`. The description of `fetch` in `McpToolServer.cs` and the account of tools in
  `ToolAccount.cs` cover a step that holds only `search`. The template `web-search.md` tells
  the step to give a found URL as returned. The template `desk-rights-search.md` and the
  tooltip in `ProposalView.razor` say that a step granted `search` reads the pages found. The
  "Rights" section of `docs/salon/manual/server.md` says which URLs such a step reads, where a
  redirect may go, and which limits hold. Tests copy
  `tests/Salon.Engine.Tests/FetchToolTests.cs` and catch a step granted only `search` given no
  `fetch`, a found URL refused, a URL altered by one character read, a URL that only another
  step's search returned read, a found URL refused on a retry, a redirect of a found URL to
  another host that is not granted followed, and a redirect between a host and its `www.` form
  or to a granted host refused.
  - Files: `src/Salon.Core/Rights.cs`, `src/Salon.Core/TaskState.cs`, `src/Salon.Core/ToolAccount.cs`, `src/Salon.Core/Texts/web-search.md`, `src/Salon.Core/Texts/desk-rights-search.md`, `src/Salon.Tools.Mcp/McpToolServer.cs`, `src/Salon.Engine/StepTools.cs`, `src/Salon.Engine/WebFetcher.cs`, `src/Salon.Engine/Driver.cs`, `src/Salon.Engine/Factories.cs`, `src/Salon.UI/World/Widgets/ProposalView.razor`, `tests/Salon.Engine.Tests/SearchThenFetchTests.cs`, `docs/salon/manual/server.md`
  - Same file: SAL-PL-77f shows advisory results of a landing under `src/Salon.UI/**`, and SAL-PL-78d changes only what the tooltip of a `search` tag says in `ProposalView.razor`.

- [x] [[e]] {by SAL-TK-829} **Rights given with a named workflow.** The Desk's `propose_task` takes a `rights`
  object with a named workflow, from a step's id to rights written as an assembled step writes
  rights. `DeskRoom` adds the rights to a copy of the named workflow and checks the copy with
  `Rights.Refusals`, so a right that `salon.json` does not offer, a host off the offered list
  and a right for a step that is not an author are refused with the reason. A step id that the
  workflow lacks is refused, and so is `rights` given with assembled steps. `TaskProposed`
  records the added rights, and the proposal card shows the added rights as the card shows a
  named workflow's own rights today, in the Desk's conversation in the command bar, as "Where
  each thing is read and answered" of `docs/salon/styles/layout.md` has it.
  `TaskLauncher.AsShown` reads the workflow file again, adds the recorded rights and then
  compares, so a file changed since the preview still needs a new proposal. The copy keeps the
  workflow's name, so `Driver` still gives a task proposed as `plan` a plan address. The
  template `src/Salon.Core/Texts/desk-rights.md` tells the Desk how to give a right with a
  named workflow, and "The Desk" in `docs/salon/manual/server.md` tells a reader. Tests copy
  `tests/Salon.Host.Tests/ProposalApprovalRightsTests.cs` and catch an approved task that
  starts without a right the preview showed, a task that starts with a right the preview did
  not show, and an unoffered right accepted.
  - Files: `src/Salon.Core/Desk.cs`, `src/Salon.Core/Texts/desk-rights.md`, `src/Salon.Engine/DeskRoom.cs`, `src/Salon.Tools.Mcp/McpToolServer.cs`, `src/Salon.Cli/TaskLauncher.cs`, `src/Salon.Cli/MachineCommands.cs`, `tests/Salon.Host.Tests/ProposalApprovalRightsTests.cs`, `docs/salon/manual/server.md`
  - Same file: In `McpToolServer.cs`, SAL-PL-78e changes `propose_task`, SAL-PL-78c adds `search` and SAL-PL-78d changes the description of `fetch`. SAL-PL-78e writes "The Desk" in `server.md`, and SAL-PL-78c and SAL-PL-78d write "Rights". SAL-PL-77f shows advisory results of a landing under `src/Salon.Cli/**` and `tests/Salon.Host.Tests/**`, and SAL-PL-78e changes only how a proposed task is started and what the tests of a proposal's rights cover.

- [x] [[f]] {after d, e; gate} **Planning tasks can search and read.** Approve when a planning
  task can be proposed with `search`, a step so granted can search and read a page found, and a
  missing key stops the step before tokens are spent. The tests use a fake search service, so
  no real query has been made yet.
  - Read: account of SAL-PL-78c
  - Read: account of SAL-PL-78d
  - Read: account of SAL-PL-78e
  - Read: `docs/salon/manual/server.md`, "Rights"

- [x] [[g]] {after f; human; spends} **Run one research task with search.** With a build
  installed that holds this plan's work, the person adds
  `"rights": { "search": { "provider": "tavily", "queries": 10 } }` to
  `docs/salon/salon.json`, sets `SALON_SEARCH_KEY` and restarts the server. The person asks
  the Desk for a planning task that has to look up a price or a library, with `search` for the
  `plan` step. The person reads the preview, then the queries and URLs on the task's log, then
  the plan written, and checks one claim of the plan against the page the plan names. The run
  is also the first real use of `fetch`, which step R10 of
  `docs/salon/plans/done/rights_plan.md` asked for.

- [x] [[h]] {after g; by SAL-TK-873; small} **Keep the text of searches and fetches.** `StepTools` writes the
  whole text that each `search` and each `fetch` returned to a file of its own under
  `sources/` in the task's folder, with the query or the URL, the final URL after redirects and
  the time. The task's log keeps the 4,000-character bound and gains the final URL. The
  "Rights" section of `docs/salon/manual/server.md` says that the whole text of each search
  and fetch is kept, and where. The passage of "Project state" in
  `docs/salon/manual/architecture.md` that lists what a task's folder holds gains `sources/`,
  and says that the files of `sources/` are not committed. Tests catch a page longer than the
  bound of the log that is not kept whole, a later attempt writing over the file of an earlier
  attempt, and a redirected fetch recorded only under the URL asked for.
  - Files: `src/Salon.Engine/StepTools.cs`, `tests/Salon.Engine.Tests/KeptSourcesTests.cs`, `docs/salon/manual/server.md`, `docs/salon/manual/architecture.md`

- [x] [[j]] {after h; by SAL-TK-874} **Reviewer reads the kept sources.** Add a tool `read_sources` for a verifier whose `verifies` names a step holding `search` or `web-read`. `read_sources` lists the files that SAL-PL-78h writes for the verified steps and returns one file a page at a time, marked as untrusted. `read_sources` reads files on the machine and sends nothing out, so the verifier holds no right. `Rights.ToolsOf` takes one step, so each caller of `Rights.ToolsOf` says whether a verified step holds a web right. A new template `src/Salon.Core/Texts/web-sources-review.md` tells the verifier to check each claim from the web against the kept text and to report a claim that no kept source bears out. The "Rights" section of `docs/salon/manual/server.md` says that a reviewer of a step with a web right is given `read_sources` and still holds no right, and `docs/salon/manual/evals.md` lists `read_sources` with the tools that only read. Tests catch a verifier of ungranted steps offered `read_sources`, a verifier reading the sources of a step outside its `verifies`, and kept text returned without the untrusted mark.
  - Files: `src/Salon.Core/Rights.cs`, `src/Salon.Core/PromptBuilder.cs`, `src/Salon.Core/ToolAccount.cs`, `src/Salon.Core/Texts/web-sources-review.md`, `src/Salon.Tools.Mcp/McpToolServer.cs`, `src/Salon.Engine/StepTools.cs`, `src/Salon.Engine/Driver.cs`, `src/Salon.Engine/Factories.cs`, `src/Salon.Eval/PreparedProbe.cs`, `src/Salon.Eval/ProbeTools.cs`, `tests/Salon.Engine.Tests/ReadSourcesTests.cs`, `docs/salon/manual/server.md`, `docs/salon/manual/evals.md`

- [ ] [[k]] {after j; gate} **A reviewer checks a web claim.** Approve when the reviewer of a
  step that searched can read the kept text and can report a claim that the text does not
  bear out. The tests use a fake search service.
  - Read: account of SAL-PL-78h
  - Read: account of SAL-PL-78j
