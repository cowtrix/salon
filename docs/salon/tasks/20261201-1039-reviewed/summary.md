---
task: 20261201-1039-reviewed
address: SAL-TK-98
workflow: reviewed
steps: SAL-PL-2g
stopped: reviewed
started: 2026-11-30T23:39:56Z
ended: 2026-12-01T00:00:29Z
branch: sal/tk-98
base: ac31bd0a14e62a403d34eec4ccc45fbd48de043c
tokens: 380801
budget: 0
---

# Task 20261201-1039-reviewed

## Task

> Why: the human noted of the chat window: "We should note two pieces of missing data in our chat window - no context size, and no duration during thinking." Do what the step's line says, no more. Earlier steps of this plan (among them the owner's conversation, talked to from the page) are merged into the branch you start from; read the code as it stands there. The pointers below were read from a checkout that lacks the latest of them, so check names and line numbers.
>
> Where things are:
> - The page: `src/Salon.UI/IWorldFeed.cs` (record `Conversation`: `Items`, `Answering`, `Problem`, `Unanswered`), `src/Salon.UI/Layout/CommandBar.razor` (the bar's panel, shows "Answering"), `src/Salon.UI/World/ConversationView.razor` (draws the conversation). The natural place for the two figures is the `Conversation` record, so that every feed fills the same thing.
> - Real feeds: `src/Salon.Host/DeskFeed.cs` builds the Desk's `Conversation` from `ConversationState`; find where the owner's is built. The mock is `src/Salon.Mock/MockWorld.cs`, `Conversation(id)`.
> - Turn events: `src/Salon.Core/Conversation.cs` has `TurnStarted`, `TurnUsage`, `TurnFinished`, `ConversationState.OpenTurn` and `SessionTokens`; `src/Salon.Engine/ConversationHost.cs` appends them. A turn's start time is the event's `At`.
> - Counting time on the page: use `IPageClock` (`src/Salon.UI/IPageClock.cs`; `src/Salon.UI/Components/StepDetail.razor` shows the pattern; the host has `SystemPageClock`, scenes have `SceneClock` in `src/Salon.Cli/Program.cs`), so that tests can set the time. The figure must move while a turn runs without any new event arriving.
>
> Which tokens are the context: `AgentUsage.InputTokens` (cached tokens are part of it) is, in `src/Salon.Providers.ClaudeCode/ClaudeStream.cs`, taken from the session's closing result, which totals the turn's model calls. `SessionTokens` is the input of the turn's last model call, subagents left out, and is zero where the provider cannot say. The context's size at the last turn is the latter; a total over calls would overstate it. Note that `ConversationState.SessionTokens` is set to 0 on a fresh session, a compression, a handover or a lost session, while the line speaks of the last turn: check what you show in those cases, and show no made-up zero.
>
> A task's agent: in the checkout read, `src/Salon.UI/TaskWorldFeed.cs` returns no conversation for anything, and only the mock gave a task agent one. A task's usage is `UsageReported` (`src/Salon.Core/Events.cs`, appended in `src/Salon.Engine/Driver.cs`, folded in `src/Salon.Core/TaskView.cs`), which carries no `SessionTokens`, and a step's start is `StepStarted`. The line asks for both figures for a task's agent as for a Desk and an owner; find what the branch now gives, and say at your end plainly what the real host shows for a task's agent and what only the mock shows.
>
> Where the conversation has no turn yet, show neither figure. Tests render each: context size and running duration, for a Desk, an owner and a task's agent, the duration advancing as the clock does, and nothing where there is no turn.
>
> Bounds of the plan: `Salon.Core` does no I/O, and `Salon.Core` and `Salon.Engine` name nothing of Claude Code. Nothing outside `Salon.UI/Plane/` knows where anything is drawn. A page does nothing itself: it asks through an interface in `Salon.UI`. Labels on the page are short and usual; what needs explaining is behind a disclosure, not in a paragraph. A test that starts git, salon or a server is marked `[Trait("Tier", "process")]`. Write only under `src/` and `tests/`.
>
> The step's line, as the user approved it: The conversation in the bar's panel shows how large the agent's context was at its last turn, from the tokens that turn read, and how long a turn under way has run, counting while it runs; both for a Desk, an owner and a task's agent, and neither where the conversation has no turn yet; a test renders each.
>
> This is step SAL-PL-2g of the plan in docs/salon/plans/SAL-PL-2-a-plan-on-the-page-may-be-acted-on.md.

## Steps

| Step | Attempt | Model | Result | Tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: The bar's panel now shows **Context N tokens** and **Running 2m 5s** beside the conversation. The running time updates every second without any new event, and neither figure appears where there is no turn. On the real host this works for a Desk and a plan's owner, but not for a task's agent.  **What shows for a task's agent** - **Real host: neither figure.** `TaskWorldFeed` returns no conversation, and task agents can't be talked to. A task's recorded usage also carries no last-call size. Showing these would need a real task-agent conversation, which I didn't add. - **Mock only:** the running time counts from the running attempt's start. The context figure is stand-in data, taken from the attempt's total input tokens or a number the mock invents, so it isn't a real context size.  **How the figures behave** - **Context:** this is the input of the last model call in the last turn, not a total across calls. While a new turn runs and hasn't reported yet, the previous figure stays. - **Missing context:** if the last turn finished without reporting a size, no context is shown rather than a zero. That covers a failed or cut-off turn, or a provider that can't say. - **Session changes:** after a compression, handover or lost session, the last turn's figure stays. - **Where it appears:** only in the bar's panel, not in the other places a conversation is shown.  **Code** - The two values come from `ConversationState` in `Conversation.cs`, reach the page through the `Conversation` record, and are drawn by the new `TurnFigures.razor`. - `IPageClock` gained an `Every` method for the ticking. The timer itself is in the host's clock and the mock server's clock, because a test forbids timers in the pages.  **Tests** - The build succeeds with no warnings. - The default test run (process, slow and live tiers excluded) passed with no failures. - The `DeskFeedTests`, `PlanOwnerHostTests`, `HostTests` and `ServeTests` selections also passed, including the new Desk and owner feed tests. - I didn't run the rest of the process tier, or the slow or live tiers, and I didn't look at the page in a browser. | 254276 | 4e1b454e |
| check | 1 | driver | failed: check failed: test | 0 |  |
| implement | 2 | claude-sonnet-5-5 | passed: The first attempt's work is in place and I changed nothing in this one. The test check that sent it back didn't fail again here.  **The failed check** - One test of 2956 in `Salon.UI.Tests` failed: `PlaneDrawingTests.The_swarm_draws_links_between_its_agents`. It threw a dependency-injection exception while bUnit was creating its renderer. - Two full first-tier runs here passed with no failures, including all 2956 UI tests. A targeted run of the plane tests passed too. - It looks intermittent: the test draws the plane, not the bar's panel where the new figures are. I **couldn't find the cause**, because the check's output cut off the exception message. It could fail the check again. - The new Desk and owner host tests start processes, so the first tier skips them. I ran both by name and they passed. I didn't run the rest of the process tier.  **What the panel shows** - **Context:** the tokens the session held at the last model call of its last turn. While a turn is under way and hasn't reported yet, it shows the previous turn's figure. It stays after a compression, handover or lost session. - **Running:** the time since the turn under way started, updating every second from the page's clock. - **Nothing:** neither figure appears before a first turn. Context is also left out if the last turn didn't report it, rather than showing zero.  **Task agents** - **Real host:** it shows **neither figure** for a task's agent. Task agents have no conversation there (`TaskWorldFeed` returns none, and `DeskFeed` builds one only for a Desk or a plan's owner). A task's usage events also don't record the session's size. So that part of the step's line holds only in the mock. - **Mock:** a task's agent shows both. Its context figure is made up from the input tokens of the step's attempts, and the running time comes from the attempt under way. - **Making it real:** this needs a conversation for task agents in the real host, and the session size added to the task's usage event.  **One limitation:** if a Desk's or owner's turn is cut off without finishing, the running time keeps counting until another turn starts. This follows the same open-turn state as the existing "Answering" label. | 77625 |  |
| check | 2 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | passed: - Core (`src/Salon.Core/Conversation.cs`): `OpenSince` is taken from `TurnStarted.At` and cleared at `TurnFinished`. `ContextTokens` comes from `TurnUsage.SessionTokens`, which is the input of the turn's last model call, not the provider's total. It is kept separately from `SessionTokens`, so it still stands after a compression, handover or lost session. A turn that finishes without reporting usage leaves it at 0, and `DeskFeed` turns that 0 into null, so the page never shows a made-up zero. The fold tests cover each of these cases. - Desk and owner (`src/Salon.Host/DeskFeed.cs`): one `Conversation(id)` method builds the conversation for both a Desk and a plan's owner, so both get `ContextTokens` and `TurnSince`. `DeskFeedTests` and `PlanOwnerHostTests` check both figures, and check that neither is set before any turn. The feed already notices any new event in the log through `LastSeq`, so the page refreshes when a turn starts or reports usage. - Page (`src/Salon.UI/World/TurnFigures.razor`): it redraws on `IPageClock.Every` ticks, so the running time moves with no new event from the feed. It shows nothing when it has no context and no turn under way, a negative time shows as zero, and it stops ticking when the turn ends or the component is removed. The labels are short ('Context N tokens', 'Running 5s') with explanations in tooltips. The host clock and the scene clock implement the new `Every` member. - Task's agent: in the real host, `TaskWorldFeed.Conversation` still returns null and `DeskFeed` returns null for an agent node, so the real host shows neither figure for a task's agent. Only the mock (`MockWorld.WithTurn`) shows them, using the last attempt's `InputTokens` for the context and the running attempt's `StartedAt` for the time. That `InputTokens` is a total over the turn's model calls, so it overstates the context, but this is made-up data. The brief allowed for this as long as it is stated, and it was not a gap this change could fill truthfully, since `UsageReported` carries no `SessionTokens`. - Tests: `TurnFiguresTests` draws the bar's panel for a Desk, an owner node and a task-agent node. It checks the context, the running time and the time advancing with the test clock, and that nothing is shown when there is no turn. I ran the new and touched tests and they passed: Core 16, UI 10, Host 2. The full build and test check results also exited 0. | 48900 |  |

## Checks

- check attempt 1: `build` exited 0
- check attempt 1: `test` exited 1
- check attempt 2: `build` exited 0
- check attempt 2: `test` exited 0

## Tool calls

- implement attempt 1: `build` 2, `test` 4, 1 refused
- implement attempt 2: `test` 4
- review attempt 1: `test` 1

## Session compressions

- implement attempt 1: 1

## Loops

- check back to implement, iteration 1

## Files reported changed

- `src/Salon.Cli/Program.cs`
- `src/Salon.Core/Conversation.cs`
- `src/Salon.Host/DeskFeed.cs`
- `src/Salon.Host/SystemPageClock.cs`
- `src/Salon.Mock/MockWorld.cs`
- `src/Salon.UI/IPageClock.cs`
- `src/Salon.UI/IWorldFeed.cs`
- `src/Salon.UI/Layout/CommandBar.razor`
- `src/Salon.UI/World/TurnFigures.razor`
- `src/Salon.UI/wwwroot/salon.css`
- `tests/Salon.Core.Tests/ConversationTests.cs`
- `tests/Salon.Host.Tests/DeskTests.cs`
- `tests/Salon.Host.Tests/PlanOwnerHostTests.cs`
- `tests/Salon.UI.Tests/QueuedStepDetailTests.cs`
- `tests/Salon.UI.Tests/TurnFiguresTests.cs`
