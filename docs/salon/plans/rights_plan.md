# Rights: what a step may do beyond its own worktree, granted and never taken

Status: Drafted. Nothing built.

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

Only the user's statements above:

- Web access is a specifically granted right, not a default.
- The web tool is to be one right on a general system, not a special case.

Everything else here is the author's proposal, open to the user.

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
  `propose_task` (`Desk.cs:90`). `DeskRoom.DeskTools.Propose` calls `Assembly.Build` and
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
- **The tool server** serves every tool from one class, `StepToolCalls`
  (`McpToolServer.cs:106`), a `[McpServerTool]` method each, all registered for every caller
  (`WithTools<StepToolCalls>()`, `McpToolServer.cs:51`); nothing filters them, so every step's
  agent is offered every tool. The registered `IStepTools` decides only whether a call is
  carried out or refused (`StepToolCalls.Call`, `McpToolServer.cs:213-217`, through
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
  decided-but-unbuilt rights. Open (b) is partly answered there.
- **Dropped:** the token budget as a right. It is a task's, not a step's (see above).
- **Does not fit as sketched:** "tool lists only for what is granted" needs no change in the
  Claude Code adapter for `fetch`, because salon's tools already pass through `tools.Names`.

## Proposed shape (the author's, open to the user)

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
   offers and their limits. For `web-read`: the hosts that may be read, the size and time of a
   fetch, and how many fetches. Agents cannot write `salon.json`, so a step cannot widen it.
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
   too, or a named workflow may carry none. A task begun by `salon task` has no proposal: Open (l).
5. **Web read is a salon tool, `fetch`,** not the provider's web tool. Salon makes the
   read-only request, within the hosts and limits, records every call as a tool call is
   recorded, and returns the text marked as untrusted content. It is in `StepTools.Names` only
   for a step holding the right, and `StepTools.CallAsync` must refuse `fetch` to a step that
   does not hold it, as it refuses `build`, `test` and `report` when not offered
   (`StepTools.cs:178-181`): a new method on `StepToolCalls` is registered for every caller,
   so the list and the refusal are the only two things that keep it from other steps. Fit: the HTTP client belongs in `Salon.Engine`, not
   `Salon.Core` (CLAUDE.md invariant); `fetch` must append `ToolCallStarted` and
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
   the host list, GET only, no cookies or credentials, a redirect to another host refused, a
   size limit, and output wrapped and never treated as instructions. What this does not stop:
   an agent that can fetch can put what it has read into a URL to an allowed host. Open (m).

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
- **Tests:** first tier, with a fake HTTP handler (a real fetch is `live`); that no built-in
  workflow's offered tools changed; that a step without the right cannot reach `fetch`.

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

Each with the author's lean.

- **(a) The word.** "Right", "capability" or "permission". Lean: right. `design.md` sections 5
  and 10 and the user's own words use it.
- **(b) Per step or per task.** Lean: per step, as `design.md` section 10 says; a task's
  rights are the union of its steps'.
- **(c) A default set for each step kind,** with a proposal stating only what is added.
  Lean: no defaults at first; every right is stated, so the preview is the whole account.
- **(d) Time-limited or counted rights.** Lean: counted only, as a limit of the right
  (fetches), not a clock; the step already has a timeout (`StepTimeoutMinutes`).
- **(e) How a granted right is shown** on the plane and the page. Lean: the task page first,
  as a line under each step; the plane later.
- **(f) The Desk's own turns** (no web today: `ConversationTools`). Lean: none for now; a
  web right there has no gate behind it.
- **(g) A step needs a right it was refused.** Lean: `cannot_do`, which already escalates.
- **(h) Remembering a grant** ("always allow github.com for docs steps"). Lean: not yet; if
  built, in `salon.json`, so it is reviewed in git.
- **(i) What is logged of a fetch.** Lean: URL, status, size, duration, and the body up to a
  bound.
- **(j) Host list in `salon.json` or in the proposal.** Lean: `salon.json` offers; a proposal
  may narrow and never widen.
- **(k) The resource queue.** Lean: a fetch claims nothing (`ToolCommands.Claims`).
- **(l) A task begun without a proposal** (`salon task`, a workflow file the user wrote).
  Lean: starting it is the grant, and the event is recorded all the same.
- **(m) Data leaving by URL.** Lean: refuse a query string; decide before the first user.
- **(n) Whether a verifier may hold a right.** Lean: no. It judges what the author did.

## Steps

Each is ticked only after someone other than its author has verified it against the code. R1
to R3 change nothing a step can do. Files are listed so later tasks can be checked against
each other: R2 and R3 both edit `SalonJson.cs` and `SalonConfig.cs`, so they run one after
the other.

- [ ] **R1. The registry.** `Salon.Core/Rights.cs`: the rights, with `write`, `checks`,
  `name` and `give-up` expressed in it; `StepTools` constructor and `Driver.cs:873-884` read
  it. Files: `Rights.cs` (new), `StepTools.cs`, `Driver.cs`, tests. Done when a test shows the
  tool names offered are the same as before for every built-in workflow and step kind.
- [ ] **R2. `rights` in `salon.json`.** `SalonConfig` reads, validates (unknown right, a limit
  below 1, a host that is not a host) and `Serialize` writes it back as given. Files:
  `SalonConfig.cs`, `SalonJson.cs`, tests.
- [ ] **R3. A step carries rights.** `Step.Rights`; `AssembledStepGives`; `Assembly.Hold` and
  `Preflight` refuse a right the repository does not offer; SAL010. Files: `Workflow.cs`,
  `SalonJson.cs`, `SalonConfig.cs` (where `Preflight` is), `Assembly.cs`, `Validator.cs`,
  tests. Done when a test shows an unoffered right named by the Desk is refused with the reason.
- [ ] **R4. The grant is an event.** `Events.cs`, `TaskState.cs`, `TaskView.cs`, and the
  driver appending it when a step with rights starts; `SummaryWriter` names it. Files as
  listed, `Driver.cs`, `SummaryWriter.cs`.
- [ ] **R5. The preview shows rights and approval is the grant.** `ProposalView.razor`,
  `Desk.cs` (told what it may name), and for a named workflow the same preview. Files:
  `ProposalView.razor`, `Desk.cs`, `DeskRoom.cs` if the launcher must carry anything, tests.
- [ ] **R6. `fetch`.** `StepToolCalls` gains `fetch`; `StepTools` offers and carries it out
  with the hosts, size, time and count limits, wraps the text as untrusted, and records the
  call. Files: `McpToolServer.cs`, `StepTools.cs`, a fetching class in `Salon.Engine`, tests
  with a fake handler. Done when a test shows that `StepTools.CallAsync` refuses `fetch` to a
  step without the right (and `StepTools.Names` omits it), a host off
  the list is refused, a redirect off it is refused, and a body over the limit is cut.
- [ ] **R7. (human) Offer the right in salon's own `salon.json`** for `docs` steps, with
  `github.com` as the host. No agent writes `salon.json`.
- [ ] **R8. (human, spends tokens)** A `docs` research task is given `web-read` as its first
  user: research of https://github.com/OrchestratorInc/agent-orchestrator for lessons. The
  user reads the proposal's preview, then the log of fetches and what the task wrote.
- [ ] **R9. Documents.** `design.md` section 5 says what a right is and where it is offered,
  granted and recorded; sections 5 and 10 point at one another. Files: `design.md`.
- [ ] **R10. (human) `CLAUDE.md`** lists `rights` and `fetch`. No workflow writes it.
