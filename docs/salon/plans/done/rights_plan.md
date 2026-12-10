# Rights: what a step may do beyond its own worktree, granted and never taken

Status: Decided 2026-11-29. Built: R1 to R7 (the registry, `rights` in `salon.json`, step rights,
the grant event, the preview, `fetch`, the `any` setting). Not built: R8 (`search`), blocked on a
provider. R9, R10 and R12 are the human's. R11 is done.

What is said of code below was read in this repository, with the file and member. Nothing
here has been verified by anyone but its author.

## Why

The user, 2026-11-30, asked whether a task agent can be given read access to the web, to
research a third party's repository (https://github.com/OrchestratorInc/agent-orchestrator)
for lessons. They said that access "should be a specifically granted right", and then: "we
should perhaps consider a general rights system onto which the web tool is one right that can
be granted."

Today it cannot be granted. No web tool is on any list a step is started with, and nothing
in a workflow, in `salon.json` or in a proposal could add one.

## Decided

The user's statements above: web access is a specifically granted right, not a default, and
the web tool is one right on a general system, not a special case.

On 2026-11-29 the user accepted the Desk's recommendations, which were the author's leans, with
(j) and (m) amended:

- **(a)** The word is **right**. **(b)** Per step; a task's rights are the union of its steps'.
  **(c)** No defaults at first; every right is stated. **(d)** Counted only, not a clock.
  **(e)** The task page first; the plane later. **(h)** No remembered grants yet.
- **(f)** The Desk's own turns get no web right. The Desk may propose a docs task with the right
  granted, which the user approves at the gate.
- **(g)** A step refused a right it needs calls `cannot_do`.
- **(i)** A fetch logs URL, status, size, duration and the body up to a bound.
- **(j) amended.** `hosts` is a list of hosts, or `any`; `any` can be offered only if a setting
  of `salon.json` allows it, off by default. A proposal may narrow what `salon.json` offers, never
  widen it. Granting `any`, the preview says in plain words that the step can read the whole web.
- **(k)** A fetch claims nothing from the queue.
- **(l)** Starting a task without a proposal is the grant; the event is recorded.
- **(m) amended.** A fetch refuses a URL with a query string. Open-web questions go through a
  separate right and tool, `search` (Proposed shape 9), to the one provider the user names.
- **(n)** A verifier holds no right.
- **Safety, every fetch:** Proposed shape 10. **First users:** docs-writing steps reviewed by a
  different model; fetched and searched text is marked untrusted.
- **Build order:** `fetch` with a host list first (`any` in the type, not offered until the user
  turns it on); `search` later, once a provider is chosen. The research workaround, a snapshot
  committed under `research_notes/`, stays available meanwhile.

The shape below was the author's proposal; where it differs from the above, the above rules.

## What the code shows

- **Every step starts with an explicit tool list** (`ClaudeCommand.Arguments`,
  `ClaudeCommand.cs`): `AuthorTools` is "Read,Glob,Grep,Edit,Write", `VerifyTools` is
  "Read,Glob,Grep,Write" (Write only so a verifier can use its scratch directory), and a
  conversation turn (`TurnArguments`) gets `ConversationTools`, "Read,Glob,Grep". All three
  also pass `--restricted`, `--permission-mode acceptEdits`, `--permission-prompts none`,
  `--strict-mcp-config` and `--disable-slash-commands`. No web tool is on any list.
- **Salon's tools reach the agent by name.** When the step has a tool endpoint, `--mcp-config`
  and `--allowedTools` carry `mcp__salon__` plus each of `tools.Names` (`SalonToolPrefix`).
  So a salon tool needs no change to the provider's lists: being in `Names` is enough.
- **What a step is offered of salon's tools** is `StepTools.Names`, built in its constructor
  (`StepTools.cs`): `ToolCommands.Available(config)` (`build` and `test`, each if the
  repository has a command for it, and `report` if either) when `commands` is true; the
  naming tool when `naming`; and `CannotDo.Tool` when `step.Kind == StepKind.Author`. The
  caller is `Driver.RunOnProviderAsync` (`Driver.cs:873-884`): `naming` is true only for the
  first provider step of a task on its first attempt while the task has no name, and
  `commands` is `ToolCommands.OfferedTo(step, workflow)`, false for an author that writes
  only under `docs/` and for a verifier of nothing but such authors. `CallAsync` checks
  again at the call and refuses (`Refuse`, which appends a `ToolCallRefused`).
- **Not every call is an event.** `build` and `test` (the body of `CallAsync`) and `report`
  (`Report`) append `ToolCallStarted` and `ToolCallFinished`; a refusal (`Refuse`) appends
  `ToolCallRefused`. The naming tool (`Name`) appends only `TaskNamed`, and `cannot_do` appends
  nothing unless it refuses. Only build and test claim machine resources through the queue
  (`ToolCommands.Claims`, which returns none for any other tool).
- **Where a step writes** is `Step.WriteScope` (`Workflow.cs`). For an assembled step it is
  made from named territories: `Step.Territories`, the `scopes` section of `salon.json`
  (`SalonConfig.Scopes`, `PathsOf`), and `Assembly.Build`/`Assembly.Hold`. `Hold` refuses
  territories on a non-author, and `Build` keeps them only on authors.
- **The Desk assembles from salon's parts.** `StepLibrary.Steps` has eight steps; the document
  the Desk gives is read by `SalonJson.ParseAssembled`, whose permitted keys per step are
  `AssembledStepGives` (`SalonJson.cs:69`): id, step, model, territories, inputs, verifies,
  goesTo. The Desk's own tools are `Desk.Tools`: `list_tasks`, `task_status`, `task_changes`,
  `propose_task`, `hand_over`, `note`, `repository_state` (`Desk.Tools`, `Desk.cs:140`; the
  server has a method for each). `DeskRoom.DeskTools.Propose` calls `Assembly.Build` and
  records a `TaskProposed` carrying the assembled `Workflow`.
- **What the user sees of a proposal** is `ProposalView.razor`: an assembled workflow as
  steps, each with its territories (lines 40-46); a named workflow shows its name only
  (line 15, `proposal.Assembled is null`).
- **The rules a workflow is held to.** `Validator.Validate` has SAL001 to SAL009, including
  SAL009, "the last gate of every workflow is the user's" (`LastGateNotTheUsers`).
  `Validate(Workflow, IReadOnlyList<string>? protectedPaths = null)` (`Validator.cs:22`) takes
  no `SalonConfig`; checks against the configuration are in `Assembly.Hold` and
  `Preflight.Check(workflow, config)` (`SalonConfig.cs:147`, called at the end of
  `Assembly.Build`).
- **The configuration** is `SalonConfig`, read by `SalonJson.ParseConfig` and written by
  `SalonJson.Serialize(config)`, which serialises the record and patches in the forms it does
  not keep (model weights, check readers and claims). `scopes` is checked on load
  (`RefuseRepeatedScopes`, `CheckScopes`). Agents may not write `docs/salon/salon.json`.
- **Budget and limit are not step abilities.** `SalonConfig.Budget` is a task's number of
  tokens, carried on `TaskStarted.Budget` and `TaskProposed.Budget`; `SalonConfig.Limit` is
  the repository's spending limit.
- **Events and the page.** Events are registered by `[JsonDerivedType]` in `Events.cs`; state
  is folded in `TaskState` (for instance `TaskNamed`, `TaskState.cs:107`), the page's view in
  `TaskView`. `SummaryWriter` (`Salon.Engine`) was not read for this plan.
- **The tool server** (project `Salon.Tools.Mcp`, not `Salon.Engine`) serves every tool from one
  class, `StepToolCalls` (`McpToolServer.cs:106`), a `[McpServerTool]` method each, all registered
  for every caller (`WithTools<StepToolCalls>()`, line 51); nothing filters them, so every step's
  agent is offered every tool. The registered `IStepTools` decides only whether a call is
  carried out or refused (the private `Call`, `McpToolServer.cs:243-247`, through
  `IStepTools.CallAsync`). What keeps an agent from the tools it is not given is the
  provider's `--allowedTools` list, built from `StepTools.Names`, and that refusal
  (`StepTools.CallAsync` refuses `build`, `test` and `report` when not offered,
  `StepTools.cs:178-181`).
- **`design.md` already speaks of rights.** Section 5, "Tools salon gives agents", says a
  **shell right** is "a specific right of a step, off by default, granted in the workflow
  when the task calls for it ... A step holding it is marked as such in the task summary."
  Section 10, "Spawn rights", says the same of spawning: "off by default, granted per step in
  the workflow, with a stated reason, recorded in the task summary", and its rule 9: "a grant
  never widens. A child's rights are a subset of its parent's". Neither is built (no `shell`
  or `spawn` appears in the tool server). "Enforcement belongs to salon, not the provider"
  (section 5) says guarantees are built from write scope, read scope and checks, with
  provider-native controls a second layer.
- **The Desk cannot give a task a right.** It names a workflow or assembles library steps
  with territories and models, nothing else (`AssembledStepGives`).

## Corrections to the Desk's account

- `naming` is not given "by step kind": it depends on the step being the task's first provider
  step, on attempt 1, with the task unnamed (`Driver.cs:873-884`). Only `cannot_do` goes by kind
  (author).
- `build`, `test` and `report` are withheld from documentation-only steps by
  `ToolCommands.OfferedTo`, a rule the Desk's list did not name.
- A step is also started with `--disable-slash-commands`; a conversation differs from a step
  in `--add-dir` (its working directory, where a step gets its scratch directory) and in
  keeping its session.
- What `--restricted` does is the provider's, and was not read here; so "what a step can read"
  is stated below only as far as the command line shows.
- **Added:** `design.md` sections 5 and 10 already have the pattern, so this generalises two
  decided-but-unbuilt rights. Decided (b) follows it.
- **Dropped:** the token budget as a right. It is a task's, not a step's (see above).
- **Does not fit as sketched:** "tool lists only for what is granted" needs no change in the
  Claude Code adapter for `fetch`, because salon's tools already pass through `tools.Names`.

## Proposed shape (the author's; bound by the decisions above)

A **right** is a named ability with parameters, defined by salon, offered by a repository's
configuration, and granted to a step, never taken.

1. **A registry in code** (`Salon.Core`, no I/O): each right has a name, what it lets a step
   do, its parameters, and what it needs of the provider. The abilities above are
   re-expressed as rights with no change in what they do: `write` (the territories),
   `checks` (`build`, `test`, `report`), `name`, `give-up` (`cannot_do`). Reading and writing
   the step's own worktree stay the baseline and are not rights. Test against the code: these
   four are today computed in three places (`StepTools` constructor, `Driver.cs:873-884`,
   `Assembly.ScopeOf`); the registry would be the one place, and the first step must show the
   offered tool names are unchanged for every built-in workflow.
2. **A `rights` section of `salon.json`**, beside `scopes`, naming which rights the repository
   offers and their limits. For `web-read` (the `fetch` tool): the hosts, a list or `any`, with a
   setting, off by default, for whether `any` may be offered; the size and time of a fetch, and how
   many. For `search`: the one provider and the count of queries. Agents cannot write `salon.json`,
   so a step cannot widen it.
   `SalonJson.Serialize` serialises the record and patches in forms it does not keep, so the
   section must round-trip as given, as `scopes` does.
3. **A step carries the rights it is granted**, as `Territories` is carried: in a workflow
   definition and in an assembled step. `AssembledStepGives` gains a key. The Desk may name
   only rights the repository offers, and can neither create one nor widen a limit.
4. **The user grants.** A proposal's preview shows each right the task would hold, with its
   parameters, and approving the proposal is the grant. A right the user has not seen is not
   granted. **A gate may be given only to rights shown at the proposal:** a gate's decision
   (`approve`, `reject`, `revise`) never adds a right; only a new proposal does. Fit: nothing in
   the code carries a right yet, so this is a rule for R4 and R5 (the driver grants only what
   the approved workflow carries); whether `revise` can alter a workflow was not read. A named
   workflow shows its name only (`ProposalView.razor:15`), so the preview must show its rights
   too, or a named workflow may carry none. A proposal may narrow the hosts, never widen them (j).
   A task begun by `salon task` has no proposal: starting it is the grant (l).
5. **Web read is a salon tool, `fetch`,** not the provider's web tool. Salon makes the
   read-only request, within the hosts and limits, records every call as a tool call is
   recorded, and returns the text marked as untrusted content. It is in `StepTools.Names` only
   for a step holding the right, and `StepTools.CallAsync` must refuse `fetch` to a step that
   does not hold it, as it refuses `build`, `test` and `report` when not offered
   (`StepTools.cs:178-181`): a new method on `StepToolCalls` is registered for every caller,
   so the list and the refusal are the only two things that keep it from other steps. Fit: the HTTP client belongs in `Salon.Engine`, not
   `Salon.Core` (an invariant in `AGENTS.md`); `fetch` must append `ToolCallStarted` and
   `ToolCallFinished` itself, as `Report` does; `ToolCommands.Claims` returns none for a tool
   that is not `build` or `test`, so a fetch claims nothing of the machine.
6. **Every grant is an event on the task's log**, folded in `TaskState` and `TaskView`, shown
   on the task page and named in the summary, as `design.md` section 10 says of a grant.
7. **Rights compose with scopes.** A narrower scope's Desk may grant a task only rights it
   holds; the repository's Desk holds what `salon.json` offers. This follows `scopes_plan.md`
   ("an agent can only allocate a portion of its own budget") and `design.md` rule 9. Scopes
   are not built as Desks yet; until they are this is a rule with one holder.
8. **Prompt injection.** A fetched page is untrusted input to an agent. First, the right is
   offered only to steps that cannot write code (the `write` step, territory `docs`) and are
   reviewed by another model (`review-docs`), so a page that talks the agent round can change
   documentation, which the reviewer and the user's gate then read. Also limiting the damage:
   the host list, GET only, no cookies or credentials, no query string (m), the safety rules of
   item 10, and output wrapped and never treated as instructions. A URL path can still carry a
   little data to an allowed host; that is why the first users are reviewed docs steps.
9. **`search` is a second right and tool.** The agent gives a query; salon sends it to the one
   provider named in `salon.json` and returns titles and URLs, marked untrusted. The agent builds
   no request, so data leaves only to the user's chosen provider. The provider is Open. Same
   rules as `fetch`: offered by name only to a step holding it, refused otherwise, recorded as a
   tool call, claims nothing from the queue, count limited. Its results are not fetched for the
   agent; reading one is a `fetch`, held separately.
10. **Rules for every fetch, whatever the hosts:** refuse localhost, private, link-local and
    cloud-metadata addresses (the address connected to, not only the name); check again after
    each redirect, whose target must also be on the host list unless the host is `any`; cap size,
    time and count. These hold for `any` as much as for a list.

## Cost and fit

- **`Workflow.cs`, `Step`:** a `Rights` list, written only when set so older builds read the
  file as before (as `Territories` and `GoesTo` are). `Assembly.Build` keeps `Territories`
  only on authors; the same decision is needed for rights, since a verifier could hold one.
- **`SalonConfig.cs`, `SalonJson.cs`:** a `rights` section read, validated on load and written
  back; the Desk's step keys.
- **Validator:** "the repository offers this right" belongs in `Assembly.Hold` and
  `Preflight.Check` (or as a second optional argument to `Validate`). SAL010, a step that is
  not a provider step holds no right, needs no configuration. SAL009 already holds.
- **`Assembly.cs`:** rights named by the Desk, checked against what is offered.
- **`Desk.cs`:** `Standing`/`Assembling` tell the Desk which rights it may name, only where the
  repository offers any, as it does for territories.
- **`DeskRoom.cs`:** `Propose` records the assembled workflow on `TaskProposed`; rights ride
  on the steps, so no new field. **`ProposalView.razor`:** a mark per right, as territories.
- **`Events.cs`, `TaskState.cs`, `TaskView.cs`:** a granted event and its fold.
- **`StepTools.cs`, `McpToolServer.cs`:** `fetch` as a method on `StepToolCalls`, with limits
  and its own tool-call events. **`ClaudeCommand.cs`:** no change; web tools stay off.
- **The `any` setting:** a flag in `rights` (round-tripped) and the plain-words line in
  `ProposalView.razor`; its refusal is in `Assembly.Hold`/`Preflight`, above.
- **Address rules:** the only HTTP client in `src` is `Salon.Cli/Installer.cs:278`, with none of
  this. The fetching class in `Salon.Engine` needs its own handler: resolve, refuse by address,
  follow redirects itself so each hop is checked, cap size and time (a tool call already has
  `ToolTimeoutMinutes`, `SalonConfig.cs:76`). No file beyond that class and its tests.
- **`search`:** a method on `StepToolCalls` beside `report`, a case in `StepTools.cs`, a provider
  client in `Salon.Engine`, a `search` part of `rights`. Costs a provider's account and key
  (Open). `ClaudeCommand.cs` needs no change.
- **Tests:** first tier, with a fake HTTP handler (a real fetch is `live`).

## Alternatives considered

- **Switch on the provider's built-in web tool for a workflow.** Fast, but outside salon's
  control and record; `design.md` section 5 says enforcement belongs to salon.
- **A per-workflow flag with no registry.** Cheap, and the next right (`shell`, `spawn`, both
  already promised in `design.md`) needs the same work again.
- **An operating-system sandbox or container.** Strong, but a different project, and section 5
  notes native Windows has no Claude Code sandbox.
- **The user pastes the material in.** Works now and costs their attention each time; it is
  what to do until this is built.

## Open

Only what is undecided.

- **The search provider** for `search`: not chosen. For the user. Also with it: where its key
  is kept, since agents cannot write `salon.json` and a key should not be committed there.
- **How `any` is shown on the plane and page** beyond the preview line: not decided.
- **Whether a path can carry data out** to an allowed host (a long path). The query-string
  refusal does not stop it; the plan relies on the reviewed docs step. Whether to cap URL length
  is not decided.

## Steps

Each is ticked only after someone other than its author has verified it against the code. R1
to R3 change nothing a step can do. Files are listed so later tasks can be checked against
each other: R2 and R3 both edit `SalonJson.cs` and `SalonConfig.cs`, so they run one after
the other.

- [x] **R1. The registry.** `Salon.Core/Rights.cs`: the rights, with `write`, `checks`,
  `name` and `give-up` expressed in it; `StepTools` constructor and `Driver.cs:873-884` read
  it. Files: `Rights.cs` (new), `StepTools.cs`, `Driver.cs`, tests. Done when a test shows the
  tool names offered are the same as before for every built-in workflow and step kind.
  Verified by reading, not running. `Rights.All` holds the four; `StepTools.cs:95` sets
  `Names = Rights.ToolsOf(...)`; `Driver.cs:873` and `:881` call `Rights.NamingOffered` and
  `Rights.ChecksOffered`. `RightsTests` runs a copy of the old rules against the registry over
  every `Templates.Names` workflow (`direct`, `light`, `reviewed`, `docs`) and an assembled one,
  every step, attempts 1 and 2, named and not, and asserts equal lists. The copy is written in
  the test, not taken from the old code, so it shows sameness with the rules as the plan quotes them.
- [x] **R2. `rights` in `salon.json`.** `SalonConfig` reads, validates (unknown right, a limit
  below 1, a host that is not a host) and `Serialize` writes it back as given. Files:
  `SalonConfig.cs`, `SalonJson.cs`, tests.
- [x] **R3. A step carries rights.** `Step.Rights`; `AssembledStepGives`; `Assembly.Hold` and
  `Preflight` refuse a right the repository does not offer, and a step's parameters (its
  `hosts`) that are not a subset of what is offered; SAL010. Files: `Workflow.cs`,
  `SalonJson.cs`, `SalonConfig.cs` (where `Preflight` is), `Assembly.cs`, `Validator.cs`,
  tests. Done when a test shows an unoffered right, and a host off the offered list, named by the
  Desk are refused with the reason, and a narrower list is accepted.
- [x] **R4. The grant is an event.** `Events.cs`, `TaskState.cs`, `TaskView.cs`, and the
  driver appending it when a step with rights starts; `SummaryWriter` names it. Files as
  listed, `Driver.cs`, `SummaryWriter.cs`.
- [x] **R5. The preview shows rights and approval is the grant.** `ProposalView.razor`,
  `Desk.cs` (told what it may name), and for a named workflow the same preview. Files:
  `ProposalView.razor`, `Desk.cs`, `DeskRoom.cs` if the launcher must carry anything, tests.
- [x] **R6. `fetch`.** `StepToolCalls` gains `fetch`; `StepTools` offers and carries it out
  with the host list, size, time and count limits, wraps the text as untrusted, and records the
  call. `any` is in the type and refused. Files: `McpToolServer.cs`, `StepTools.cs`, a fetching
  class in `Salon.Engine`, tests with a fake handler. Done when a test shows that
  `StepTools.CallAsync` refuses `fetch` to a step without the right (and `StepTools.Names` omits
  it), a host off the list is refused, a URL with a query string is refused, localhost, private,
  link-local and cloud-metadata addresses are refused (by name and by what a name resolves to),
  a redirect off the list, or to such an address, is refused, and a body over the size cap, a
  call over the time cap and a fetch over the count are stopped.
- [x] **R7. The `any` setting.** A flag in `rights`, off by default; `Assembly.Hold` and
  `Preflight` refuse `any` while it is off; the preview says in plain words that the step can read
  the whole web. Files: `SalonConfig.cs`, `SalonJson.cs`, `Assembly.cs`, `ProposalView.razor`,
  tests. Done when a test shows `any` refused with the reason while off, accepted when on, never
  widened by a proposal, and that the address rules of R6 still hold for it.
- [ ] **R8. `search`.** Blocked until the user chooses a provider. The right and its `rights`
  part; `StepToolCalls.search`; offered and refused in `StepTools`; a provider client in
  `Salon.Engine`; results returned as untrusted titles and URLs; recorded as a tool call. Files:
  `McpToolServer.cs`, `StepTools.cs`, `SalonConfig.cs`, `SalonJson.cs`, a client class, tests with
  a fake handler. Done when a test shows a step without the right is refused, a query goes only to
  the named provider, and the count is limited.
- [ ] **R9. (human) Offer the right in salon's own `salon.json`** for `docs` steps, with
  `github.com` as the host. No agent writes `salon.json`.
- [ ] **R10. (human, spends tokens)** A `docs` research task is given `web-read` as its first
  user: research of https://github.com/OrchestratorInc/agent-orchestrator for lessons. The
  user reads the proposal's preview, then the log of fetches and what the task wrote.
- [x] **R11. Documents.** `design.md` section 5 says what a right is and where it is offered,
  granted and recorded; sections 5 and 10 point at one another. Files: `design.md`.
- [x] **R12. (human) `CLAUDE.md`** lists `rights`, `fetch` and `search`. No workflow writes it.
