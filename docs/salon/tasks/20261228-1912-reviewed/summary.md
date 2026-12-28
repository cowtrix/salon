---
task: 20261228-1912-reviewed
address: SAL-TK-1086
workflow: reviewed
steps: SAL-PL-98e
stopped: reviewed
started: 2026-12-28T08:12:39Z
ended: 2026-12-28T09:15:50Z
branch: sal/tk-1086
base: 5b4f19fe04dcce112c94e797472dc9b95a719489
tokens: 1622174
by-model: claude-opus-5-6=324597, claude-sonnet-5-6=972980
budget: 0
---

# Task 20261228-1912-reviewed

## Task

> Read the whole step first: SAL-PL-98e in `docs/salon/plans/SAL-PL-98-forks-hold-work-and-stale-ones-close.md` has three paragraphs (behaviour; the page; documents and tests), and all three are the work. In the same document read question 121 and "Held work waits for the agent to act on the answer" under "Decided", and "The author's choices". The code notes below come from reading the plan's branch; nothing was run.
>
> SETTLED
> - cowtrix on question 121: "A held proposal can be approved, and then waits and starts by itself once the fork is answered or closed, as a proposal with after does today. It says which fork it waits on." The later agreement refines "answered": the hold lasts until a turn given the answer has ended well. `ForkHolds` already judges this; add no second rule.
> - Only a fork that holds the whole plan holds a mend. A plan's first approval and the approval of a plan change are not refused.
> - Not in this step: running tasks, gates and landings (SAL-PL-98f); Dismiss, Release, and counting an answered fork as waiting on the person (SAL-PL-98g).
>
> START WITH `src/Salon.Engine/ForkHolds.cs`
> - `On(address)` takes a plan, step or proposal. For a plan address it returns only forks that hold the whole plan, which is right for mends. For a proposal it includes what the proposal builds.
> - Nothing in `src` calls it, and I found no factory for it. `ProposalWaitsFactory` in `src/Salon.Engine/Factories.cs` is the pattern, including `Of(sourceControl)` for callers outside the registrations, such as `MachineCommands`.
> - Each call reads the Desk's and every Specialist's conversation again, and for an answered fork also pauses, activations and spending (`Stall`). The server's round is every 5 s, so do not pay that per step: read once per look, and only where something could start. Deciding whether to start needs no `Stall`; only the page and the commands do.
> - `ForkStall` has enum values and no user-facing words. Put the words in one place, since SAL-PL-98f and SAL-PL-98g show them too.
>
> PLAN STEPS AND MENDS
> - `PlanScheduler.Next`: filter in the `Where` that asks `Paused`, before `Take(room.Value)`. Do not route the hold through `Paused` itself: that also stops the plan's checks, which a fork must not do. In `StepToStart`, `Step` is the plan's address when `Mend` is true.
> - If the conversations cannot be read, held work must not start because of it.
> - `PlanRunner.DoAsync` asks `AskHeld` twice, the second time in case a hold came in between. Both must cover the fork's hold, for `Owner.Mend` asks only; the owner's other asks go on.
>
> PROPOSALS: where the present code would go wrong
> - `ProposalWaits.Due()` requires a non-empty `After`, so a proposal approved to wait on a fork alone would never start.
> - `Due()` and `Held()` read the Desk's log only. `StartWaitingProposalAsync` and `HoldWaitingProposalAsync` in `MachineCommands` also work on the Desk only. Specialists' proposals need the whole path.
> - `ProposalWaits.Held()`, `ProposalHeld` and `ProposalState.Held` mean "what it waited on ended unmerged". That is not a fork's hold, and both can be true of one proposal. Keep them apart.
> - A fork put after the approval must hold a proposal that already waits on `after`. Judge the hold again inside the gate just before a start, in `StartHeldAsync` too, as a fork may come between the look and the start.
> - On approval, a Desk's proposal goes through `AnswerAsync` (`case Widgets.Approve`, beside `notDone`). Its `waits on` sentences list `after` only; name the fork as well.
> - A Specialist's goes through `ProposalAnswers.DecideAsync`, which starts at once. `AnswerSpecialistAsync` refuses every option but approve and decline, so "Drop wait" needs a way through. When the waiting proposal starts later it must keep what an immediate start does: the text the person edited, `SpecialistAgent.WithLine`, the `AsShown` rights check, the board post and the line that tells the Specialist.
> - `StartHeldAsync` says "what it waited on has merged", which is untrue where a fork was what held it.
> - With an empty `After`, `ProposalText.State` and the badge in `ProposalView.razor` would read "Waiting on" and nothing. The words for a waiting proposal in `Conversation.cs` ("still waits on other work") need a look too.
> - `salon decide` is `DecideProposalAsync` in `src/Salon.Cli/Program.cs`. `salon status` lists proposals in `src/Salon.Cli/StatusCommand.cs`.
>
> THE PAGE
> - `PlanStepView.HeldBy` and `PlanStepState.Held` already mean the gate a step waits under, and `WorldView` draws a link from them. Give the fork's hold a field of its own.
> - `PlanActivity.Told` in `src/Salon.Core/PlanDoing.cs` marks ready steps "Next" and lists them as starting. A held step is still ready by `PlanSchedule.Ready`, so without a change the page would say it starts next. `PlanHeldBy`, filled in `src/Salon.Engine/PlanActivityReading.cs`, is where outside reasons enter.
> - Add mock scenes, so the states can be seen: a held step; an open held proposal; an approved one waiting on a fork; and one whose fork is answered but not acted on, with a reason no turn is coming. Look at them in a browser, and press a fork's address to see that it opens the fork in the bar.
>
> TESTS TO COPY
> - `tests/Salon.Engine.Tests/ForkHoldsTests.cs`: its nested `Turns` commands and `Runner` run the server's round with a fork, an answer and a turn that ends well, fails or is cut off. Use it for "nothing starts between the answer and the end of the turn".
> - `tests/Salon.Engine.Tests/PlanSchedulerTests.cs`, the test that sets `scheduler.Paused`: for held steps and the room they must not take.
> - `tests/Salon.Engine.Tests/OwnerMendTests.cs`, `The_server_starts_the_mend_an_owner_asked_for_once`: for the owner's mend.
> - `tests/Salon.Host.Tests/WaitingProposalFollowTests.cs`: follows a waiting proposal through the round to its start. Cover a Desk's and a Specialist's proposal, one with no `after`, and one with two forks.
>
> DONE when each failure listed at the end of the step's third paragraph has a test that would catch it, the pages and concepts it names are updated, and your account says which states you looked at in a browser and which you did not.
>
> The step's line, as the user approved it: **Holds on plan steps and proposals.** `PlanScheduler.Next` leaves out a step or a conflict mend that the reader of `SAL-PL-98d` finds held, before the room that `running` leaves is shared, as it leaves out a paused plan's steps. A held step starts by itself once no fork holds it, as `SAL-PL-98d` judges, so not before the agent's turn on an answer has ended well. A mend has no step letter, and only a fork that holds the whole plan holds a mend. A mend that the plan's owner asks for starts in `PlanRunner.DoAsync`, so `DoAsync` asks the reader too: a mend of a held plan leaves the owner's ask unsettled, as `AskHeld` does for a pause, and is started once no fork holds the plan. Approving a held proposal of a Desk or a Specialist (`MachineCommands`, `ProposalAnswers.DecideAsync`) records it as waiting and starts no task. `ProposalWaits` makes no proposal due while a fork holds it. It makes due a proposal that a fork held once no fork holds it and its `after`, if any, is done, and follows the Specialists' conversations for those. `salon decide <proposal> start-now` is refused and names the fork; drop and decline work.
>
> This is step SAL-PL-98e of the plan in docs/salon/plans/SAL-PL-98-forks-hold-work-and-stale-ones-close.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-6 (high) | passed: `SAL-PL-98e` is built and ticked: a fork now holds plan steps, conflict mends and approved proposals until no fork holds them, including the time between an answer and the end of the agent's turn on it.  **What changed** - **Steps and mends:** the server skips held steps before sharing out the free places. A held mend the plan's owner asked for stays asked and starts later. Only a fork on the whole plan holds a mend. - **Proposals:** approving a held one, from the Desk or a Specialist, records it as waiting. `start-now` is refused and names the fork, while drop and decline still work. - **What you see:** the page and `salon status` say "Held by" or "Waiting on" the fork. Once it's answered, they also say the agent has still to act, and why no turn is coming. Pressing a fork's address opens it in the bar. - **Documents:** I updated `server.md`, `page.md`, `commands.md`, `layout.md`, `SAL-CN-8`, `SAL-CN-9` and `SAL-CN-12`, and added a mock scene, `held-by-fork`.  **Tests** The build passed. In my run of the related test classes, the one failure was a new test of mine; I fixed it and it passes. I also ran five classes with the slower tiers included, and they passed. I didn't run the whole suite, which the check step does.  **Seen in a browser** - The Desk's bar with an open held proposal, one waiting on an open fork, and one waiting on an answered fork with no turn coming. - A held step and a held part in the right-hand column. - Pressing a fork's address from a step opened it in the bar. - The `actions` and `long-conversation` scenes still looked right.  **Not seen in a browser** - A narrow window, dark mode and the `/list` view. - A Specialist's held proposal. - The plan's "Held by a fork" line. - Pressing a fork's address on a proposal card.  **Not verified** - No test checks that a Specialist's later start keeps the salon line added to its description, the rights check, the board post or the message to the Specialist. - The new `salon status` wording has no test, and I didn't run the command. - A proposal with both `after` and a fork hold is untested.  **One limitation:** if a fork arrives just as a waiting proposal is about to start, the start is refused. The server may then wait up to 5 minutes after the fork closes before trying again. | 664777 | e0b14d72 |
| check | 1 | driver | failed: check failed: test: 1 test failed: `Salon.Engine.Tests.RegisteredThingsSourceTests.Only_the_reg…` | 0 |  |
| implement | 2 | claude-sonnet-5-6 (high) | passed: `SAL-PL-98e` is built and ticked: a fork now holds plan steps, conflict mends and approved proposals until no fork holds them, including the time between an answer and the end of the agent's turn on it. The build passes, and so does the whole first test tier (12,515 tests); I added two more tests after that run and ran them with their related classes.  **Why the check failed, and the fix** My first attempt read the system clock directly in five places, which a source-scan test forbids. Those places now use the registered clock.  **What changed** - **Steps and mends:** the server skips held steps before sharing out the free places. A held mend that the plan's owner asked for stays asked and starts later. Only a fork on the whole plan holds a mend. - **Proposals:** approving a held one, from the Desk or a Specialist, records it as waiting. `start-now` is refused and names the fork, while drop and decline still work. - **The delay I reported last time:** if a fork arrived just as a waiting proposal was about to start, the server could wait up to 5 minutes after the fork closed. It now retries as soon as the fork lifts. - **What you see:** the page and `salon status` say "Held by" or "Waiting on" the fork. Once the fork is answered, they also say the agent has still to act, and why no turn is coming if that is known. Pressing a fork's address opens it in the bar. - **Documents:** I updated `server.md`, `page.md`, `commands.md`, `layout.md`, `SAL-CN-8`, `SAL-CN-9` and `SAL-CN-12`, and added a mock scene, `held-by-fork`.  **Tests added in this attempt** - A fork put just before a start. - A proposal held by both `after` and a fork. - What `salon status` says of open and approved held proposals.  **Slower tiers** In this attempt I ran the waiting-proposal tests with the slower tiers included, and they passed. My first attempt ran five classes that way, before these fixes.  **Seen in a browser (first attempt; no page code has changed since)** - The Desk's bar with an open held proposal, one waiting on an open fork, and one waiting on an answered fork with no turn coming. - A held step and a held part in the right-hand column. - Pressing a fork's address from a step opened it in the bar. - The `actions` and `long-conversation` scenes still looked right.  **Not seen in a browser** - A narrow window, dark mode and the `/list` view. - A Specialist's held proposal. - The plan's "Held by a fork" line. - Pressing a fork's address on a proposal card.  **Not verified** No test checks a Specialist's proposal when it starts later: that it keeps the line salon adds to the description, checks rights again, posts to the board and tells the Specialist. The first-tier test setup cannot start a task. | 121690 | 2e580da1 |
| check | 2 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-6 (high) | failed: - to fix: No test covers a Specialist's waiting proposal starting   `A_Specialists_held_proposal_waits_when_approved_and_is_started_once_the_fork_is_withdrawn` (tests/Salon.Host.Tests/WaitingProposalFollowTests.cs) ends on `_commands.Started`, which `Following` fills before it calls the real command. The program there is `never-started`, so the start always fails and the test still passes. If `PutBy` looked in the wrong conversation, or `StartHeldAsync` refused every Specialist's proposal, the proposal would never start and no test would notice. The step names that failure: an approved held proposal that starts "at once or never".      The task also lists what a later start must keep: the person's edited text, `SpecialistAgent.WithLine`, the `AsShown` rights check, the board post and the line that tells the Specialist. None of these is tested on this path.      The account says the first-tier setup cannot start a task. The same file has two process tests that do it with `StandIn`, and `test` with `everyTier` runs them (I ran the class: 9 passed). Add one like `A_task_that_merges_starts_the_waiting_proposals_task_once_...` for a Specialist: approve with changed text under a fork, withdraw the fork, run a round, then assert one launch whose description holds the changed text and the Specialist's plan line, `WaitingProposalStarted` in the Specialist's log and not the Desk's, and a line from the person that names the task. Say in the test why it needs the process tier. - to fix: A held step can keep an outdated reason on the page   src/Salon.Host/FolderTaskFeed.cs, `ForksMoved` and the reuse condition in `RepositoryPlans`. A plan's kept view is reused while its log and tip stand and `TasksUnderWay > 0` with every step's `Next` null. A held step now has no `Next`, so this is the usual state of a plan with one task running and its other ready step held. `forksMoved` is the only thing that breaks the reuse for a fork, and it compares `ForkHolds.Standing()`, which holds only the fork's id and whether it is open.      So after the person answers, if the agent's turn then fails, is refused, reaches the limit, or the agent is paused, `Standing()` is unchanged. The step goes on saying "answered; the agent has still to act on the answer" without "and no turn is coming: ..." until the plan's own log moves, which can be hours. The reverse holds too: a reason that has passed stays shown. The step asks that each "Held by" says why no turn is coming. `DeskFeed.Forked` already handles this for proposals by looking again after `SpecialistLook`.      Look again after `UnmetLook` where any step or part has an answered fork in `Forks`, and add a feed test: a plan with a task under way and a held step, the fork answered, then a failed turn, and the reason appears. - to fix: A proposal held both ways shows a bare fork address   src/Salon.UI/World/Widgets/ProposalView.razor, `Stated`: the words are `open ? "Held by " : ""`. For `ProposalState.Held` the badge reads "Held: SAL-TK-5 was declined" and does not name the fork (`awaited` is used for `Waiting` only), so the state line is only "DEM-FK-1" with nothing to say what it is. "Start now" is also gone, so the person cannot tell why. The task says both can be true of one proposal and are to be kept apart, and `ProposalText.State` does so with "; also waiting on ...". Found by reading; the scene `held-by-fork` has no such proposal. Put "Waiting on" before the address in that state, and add the case to the scene. - to fix: Two doc comments now sit on the wrong members   src/Salon.Host/FolderTaskFeed.cs:224-229: `Holds` was put between `Refresh()` and its summary. `Holds` now has two `<summary>` lines, the first of which says it reads the list and every task folder, and `Refresh()` has none.      src/Salon.Mock/Scenes.cs:2645-2680: `HeldByFork` was put between `HeldByGate` and its summary. "A running plan at its first gate: c comes after the done a and d after nothing, and the gate holds both" now describes `HeldByFork`, which has no gate, and `HeldByGate` has none.      Move each new method off the other's comment. While there, src/Salon.Cli/MachineCommands.cs, `AnswerSpecialistAsync`: the lambda given to `DecideAsync` moved into an `else` and its body was not indented with it. - unverified: Specialist's held proposal and plan line not seen on a page   The scene `held-by-fork` holds only a Desk's proposals, and its plan's view is written by hand. So nobody has seen a Specialist's held proposal in its conversation, a fork's address that opens a Specialist's conversation, or a real plan's "Held by" line where every ready step is held. To see them: on a served repository, have a Specialist put a fork that holds its own proposal, approve the proposal, and press the address. Expect "Waiting on" with the fork's address, "Drop wait", no "Start now", and the bar opening at the fork. Dark pages, a narrow window and `/list` were not looked at either. | 360124 |  |
| implement | 3 | claude-sonnet-5-6 (high) | passed: `SAL-PL-98e` is built and ticked, and the four review findings are fixed. A fork now holds plan steps, conflict mends and approved proposals. The hold lasts until the fork is withdrawn, or is answered and the agent's turn on the answer has ended well.  **The review findings** - **Specialist's proposal starting later:** a new process test approves it with changed text under a fork, withdraws the fork and runs the server. It checks that one task starts with the changed text and the Specialist's plan line, and that the Specialist's conversation records it and names the task. A second test checks that rights the workflow gained while the proposal waited stop the start. - **Board post:** this is the one item from that list with no test. A post is made only for a plan split or rewrite, and a Specialist's proposal never carries one. - **Outdated reason on a held step:** the page now looks again every 5 seconds while a step is held by an answered fork. A new test fails without the fix. - **Proposal held both ways:** it now reads "Waiting on" before the fork's address. - **Tidying:** the two doc comments are back on their own members, and the indentation is fixed.  **What the work does** - **Steps and mends:** the server skips held steps before sharing out free places. A held mend that the plan's owner asked for starts later. Only a fork on the whole plan holds a mend. - **Proposals:** approving a held one, from the Desk or a Specialist, records it as waiting. `salon decide <proposal> start-now` is refused and names the fork; drop and decline work. A fork that arrives just before a start still stops it. - **What you see:** the page and `salon status` say "Held by" or "Waiting on" the fork. Once it is answered, they say the agent has still to act, and why no turn is coming if known. - **Documents and mock:** `server.md`, `page.md`, `commands.md`, `layout.md`, `SAL-CN-8`, `SAL-CN-9` and `SAL-CN-12` are updated. The mock scene `held-by-fork` now also has a Specialist's held proposal and one held both ways.  **Tests** - The build passes. - In this attempt I ran only related test classes, which pass. The whole first tier last passed in an earlier attempt (12,515 tests), and the `check` step runs it again. - The waiting-proposal tests pass with the slower tiers included (11 tests).  **Seen in a browser** - In this attempt: the Desk's waiting and doubly held proposals, and the Specialist's held proposal. Pressing its fork's address moved focus to that fork in the bar. - In an earlier attempt: a held step and part in the right-hand column, an open held proposal, and `actions` and `long-conversation`.  **Not verified** - I did not look at dark pages, a narrow window, `/list`, or the plan's own "Held by a fork" line. - I saw the Specialist's proposal only in the made-up scene, not on a served repository. | 186513 | 1c77f09c |
| check | 3 | driver | passed: checks passed | 0 |  |
| review | 2 | claude-opus-5-6 (high) | passed: - unverified: Fork holds not seen on a served repository   Every page state was seen only in the made-up scene `held-by-fork`, whose plan view and holds are written by hand. Nobody has seen a real plan's own line "Held by <fork>" (`PlanActivity.Of`, covered by `A_ready_step_that_a_fork_holds_is_not_said_to_start_next`), nor a real Specialist's held proposal. `SAL-PL-98j` tries a hold on the installed build. To check there: have a Specialist put a fork that holds its own proposal, approve the proposal, and press the fork's address. Expect the badge "Waiting on" with the address, "Drop wait", no "Start now", and the bar opening at the fork. Then have the Desk put a fork that holds every ready step of a quiet plan, and expect the plan to say "Held by" the fork and no step to be marked "Next". - follow-up: PlanRunner comments still say only the Desk's proposals   src/Salon.Host/PlanRunner.cs:20 ("Holds a waiting Desk proposal ... and tells the Desk") and :435 ("Starts the task of each waiting Desk proposal whose awaited work has merged") describe the path as it was. `ProposalWaits.Due` now gives Specialists' proposals too, and ones that waited on a fork alone. The summary of `StartHeldAsync` in src/Salon.Cli/MachineCommands.cs likewise speaks of the Desk's conversation only. `SAL-PL-98f` or `SAL-PL-98g` can put these right when it works in the same files. | 289070 |  |

## Texts that judged

- review attempt 2: role `32AC211DC710CBE4`, templates `FF0C2B128DD70566`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 1: 1 test failed: `Salon.Engine.Tests.RegisteredThingsSourceTests.Only_the_reg…`. It was run twice: Salon.Engine.Tests.RegisteredThingsSourceTests.Only_the_registrations_make_what_a_class_needs_and_no_class_takes_the_service_provider alone did not pass when run again.
- check attempt 2: `build` exited 0: passed
- check attempt 2: `test` exited 0: 12,517 tests passed
- check attempt 3: `build` exited 0: passed
- check attempt 3: `test` exited 0: 12,519 tests passed

## Tool calls

- implement attempt 1: `read_file` 80, `search_files` 94, `build` 6, `test` 6, `look` 4, `plan_step` 1
- implement attempt 2: `read_file` 21, `search_files` 21, `build` 2, `test` 3
- review attempt 1: `read_file` 26, `search_files` 12, `build` 1, `look` 2, `test` 2
- implement attempt 3: `read_file` 29, `search_files` 41, `test` 5, `build` 3, `look` 5, `list_files` 1
- review attempt 2: `read_file` 25, `build` 1, `search_files` 8, `test` 2, `look` 5

## Session compressions

- implement attempt 1: 3
- review attempt 1: 1

## Loops

- check back to implement, iteration 1
- review back to implement, iteration 1

## Friction

- compressed: implement attempt 1: session compressed 3 times; tokens before each: 168220, 171549, 169377
- waited: 6 min in all to start or for the machine's resources
- review finding: review attempt 2: passed with findings: "- unverified: Fork holds not seen on a served repository   Every page state was seen only in the made-up scene `held-by-fork`, whose plan view and holds are written by hand. Nobody has seen a real plan's own line "Held by <fork>" (`PlanActivity.Of`, covered by `A_ready_step_that_a_fork_holds_is_not_said_to_start_next`), nor a real Specialist's held proposal. `SAL-PL-98j` tries a hold on the installed build. To check there: have a Specialist put a fork that holds its own proposal, approve the proposal, and press the fork's address. Expect the badge "Waiting on" with the address, "Drop wait", no "Start now", and the bar opening at the fork. Then have the Desk put a fork that holds every ready step of a quiet plan, and expect the plan to say "Held by" the fork and no step to be marked "Next". - follow-up: PlanRunner comments still say only the Desk's proposals   src/Salon.Host/PlanRunner.cs:20 ("Holds a waiting Desk proposal ... and tells the Desk") and :435 ("Starts the task of each waiting Desk proposal whose awaited work has merged") describe the path as it was. `ProposalWaits.Due` now gives Specialists' proposals too, and ones that waited on a fork alone. The summary of `StartHeldAsync` in src/Salon.Cli/MachineCommands.cs likewise speaks of the Desk's conversation only. `SAL-PL-98f` or `SAL-PL-98g` can put these right when it works in the same files."

## Files reported changed

- `docs/salon/concepts/SAL-CN-12-plan-owner.md`
- `docs/salon/concepts/SAL-CN-8-plan-step.md`
- `docs/salon/concepts/SAL-CN-9-plan-branch.md`
- `docs/salon/manual/commands.md`
- `docs/salon/manual/page.md`
- `docs/salon/manual/server.md`
- `docs/salon/styles/layout.md`
- `src/Salon.Cli/MachineCommands.cs`
- `src/Salon.Cli/PlanCheck.cs`
- `src/Salon.Cli/ProposalText.cs`
- `src/Salon.Cli/StatusCommand.cs`
- `src/Salon.Core/Conversation.cs`
- `src/Salon.Core/PlanDoing.cs`
- `src/Salon.Core/PlanView.cs`
- `src/Salon.Engine/EngineServices.cs`
- `src/Salon.Engine/Factories.cs`
- `src/Salon.Engine/ForkAnswers.cs`
- `src/Salon.Engine/ForkHolds.cs`
- `src/Salon.Engine/PlanActivityReading.cs`
- `src/Salon.Engine/PlanScheduler.cs`
- `src/Salon.Engine/ProposalWaits.cs`
- `src/Salon.Host/DeskFeed.cs`
- `src/Salon.Host/FolderTaskFeed.cs`
- `src/Salon.Host/HostApp.cs`
- `src/Salon.Host/PlanRunner.cs`
- `src/Salon.Mock/MockWorld.cs`
- `src/Salon.Mock/Scenes.cs`
- `src/Salon.UI/Components/ForkWaits.razor`
- `src/Salon.UI/IWorldFeed.cs`
- `src/Salon.UI/Layout/CommandBar.razor`
- `src/Salon.UI/World/ConversationView.razor`
- `src/Salon.UI/World/Widgets/PendingItem.razor`
- `src/Salon.UI/World/Widgets/ProposalView.razor`
- `src/Salon.UI/World/WorldColumn.razor`
- `src/Salon.UI/WorldSession.cs`
- `tests/Salon.Core.Tests/PlanActivityTests.cs`
- `tests/Salon.Engine.Tests/ForkHoldsTests.cs`
- `tests/Salon.Engine.Tests/OwnerMendTests.cs`
- `tests/Salon.Engine.Tests/ProposalWaitTests.cs`
- `tests/Salon.Engine.Tests/StatusCommandTests.cs`
- `tests/Salon.Engine.Tests/TestEngine.Runner.cs`
- `tests/Salon.Host.Tests/FeedTests.cs`
- `tests/Salon.Host.Tests/WaitingProposalFollowTests.cs`
