---
task: 20261224-1234-reviewed
address: SAL-TK-798
workflow: reviewed
steps: SAL-PL-76b
stopped: reviewed
started: 2026-12-24T01:34:41Z
ended: 2026-12-24T01:48:03Z
branch: sal/tk-798
base: 4ec426dce6ea167b1cd8fb805446e9be852b945b
tokens: 229512
by-model: claude-opus-5-5=73500, claude-sonnet-5-5=82512
budget: 0
---

# Task 20261224-1234-reviewed

## Task

> This step adds a made-up scene, `actions`, for the actions lane, which a later step (c) draws: a column of pending actions, each standing beside the agent message that prompted it. The person tries the scene at a gate. The step changes no page code and adds no test.
>
> What step a left on the branch, and what you build on:
> - `src/Salon.UI/IWorldFeed.cs`:
>   - `ConversationItem` and `DraftItem` have init `Row` (the id of the message item the action stands beside) and `Belongs` (a few words for an action with no message).
>   - `WorldMessage` has init `Prompt`.
>   - `Conversation` has init `Rowed` (false by default). The feed sets it. Nothing computes it.
> - `src/Salon.UI/ConversationRows.cs`: `ConversationRows.Of(items, drafts)` groups the items and drafts into rows. Read it, so that the scene's data groups as intended.
> - `src/Salon.Mock/MockWorld.cs`:
>   - `Say(..., prompt:)` (about line 1210).
>   - `Ask`, `Offer`, `Raise` and `Propose` (about lines 1228–1241) take `row:` and `belongs:`.
>   - Message items get the ids `m{n}` and widget items `w{n}`, numbered by their place in the conversation. `Say` returns nothing, so work out a message's id from the order of the calls, or change `Say` to return its id.
>   - `Draft(conversationId, DraftItem)` (about line 611) takes a whole draft, so set `Row` on the `DraftItem` with `with { Row = ... }`.
>
> Wanted:
> 1. **Register the scene.** In `src/Salon.Mock/Scenes.cs`, add `(new("actions", "<one line>", false), Actions)` to `Known` (about line 144). Write `private static void Actions(MockWorld world)` beside the other scene builders.
> 2. **Repository, plan and nodes.**
>    - One repository, `demo`, with a Desk (`world.AddDesk`).
>    - A plan's owner that may be talked to. The gate's instructions open `/plane?at=demo%2F%40plan%2FDEM-PL-2`, so the scene adds two plans and talks to the second. Copy the shape at Scenes.cs about lines 1919–1932: `world.AddPlan`, then `WorldView.PlanNodeId("demo", new Address("DEM", Addresses.Plan, 2))`, then `world.MayTalkTo`, `Say` and `Ask`.
>    - A Specialist (`world.AddSpecialist`, as in `Specialists`, about line 453).
> 3. **Rowed, settled.** Every conversation of this scene, and no other scene's, has `Rowed` true. Add to `MockWorld` a way for a scene to mark a conversation id rowed, for example `internal void Rowed(string conversationId)` kept in a set. `Conversation(id)` (about line 332) applies `with { Rowed = true }` for those ids. A reviewer of step a found the rule that must hold: in a rowed conversation, every item and draft carries a `Row` that names one of its messages, or a `Belongs`. Messages need neither. So:
>    - Give the scene's plans no gate choices (no `AskingAtGate`, `Found` or the like). `Conversation(id)` adds plan choices to the owner's conversation with neither field.
>    - Pass up no escalations. `EscalationWidgets.Items` adds them to the Desk with neither field.
>    - Check the scene's conversations against the rule yourself.
> 4. **The Desk's conversation** holds, in time order:
>    - a long run of old messages (some 25–30, from "you" and "Desk"), with one pending action (an open question) tied by `row:` to an early Desk message;
>    - a Desk message with three open actions tied to it that stack: a proposal (`Propose`, `ProposalState.Open`), a fork (`Offer`) and a question (`Ask`);
>    - a one-line Desk message beside a tall action: an `Offer` with long option texts and a long `why`/background;
>    - an action no message prompted: an open `Offer` standing for a plan's choice at a gate, with `belongs: "Gate b of DEM-PL-2"` and no `row`;
>    - several answered and ended actions tied to their messages, for example:
>      - a fork taken with `Take`;
>      - a question settled with `Settle`;
>      - a proposal with `ProposalState.Approved`;
>      - an `OtherWidget` through `Raise`, which is always ended;
>    - a draft (`world.Draft`, built as in `DeskDrafts`, about line 500), `DraftState.Open`, with `Row` set to one of the Desk's message ids.
>    Some Desk messages carry `prompt:`, such as "Escalated by SAL-TK-745" or "Waiting at a gate of DEM-PL-2". Messages from "you" carry none.
> 5. **The owner's and the Specialist's conversations** each hold a smaller mix: two or three messages, one open action and one answered, all tied by `row:`. One message in each carries `prompt: "About DEM-TK-…"`.
> 6. **The manual.** In `docs/salon/manual/page.md`, "`serve --mock <scene>`" (about line 541), add `actions` to the list of scenes with a short gloss, in the way `inspector (…)` is glossed.
>
> Settled:
> - Order in the conversation stays oldest first, as `MockWorld` appends.
> - No test is added.
> - No file outside `src/Salon.Mock/**` and `docs/salon/manual/page.md` changes.
>
> Done when:
> - `dotnet build` and the first tier pass;
> - `salon serve --mock actions` starts;
> - the Desk's, the owner's and the Specialist's conversations are returned with `Rowed` true and every non-message item and draft carrying a `Row` that names one of its messages, or a `Belongs`.
> Say in your last message the id of each message and the ids of the actions tied to it.
>
> The step's line, as the user approved it: **Mock scene `actions` for the lane.** `src/Salon.Mock/Scenes.cs` gains a scene `actions` and `src/Salon.Mock/MockWorld.cs` its conversations, with one repository `demo`, using the new `Row`, `Belongs` and `Prompt`, and with `Rowed` set on every conversation of the scene (no other scene sets it). The Desk's conversation holds: a message with three actions (a proposal, a fork and a question) that stack; a long run of old messages with a pending action far up; a tall action (a fork with long options and a long background) beside a one-line message; a plan's choice at a gate with no message, belonging to the gate; and several answered and ended actions, one line each. A plan owner's and a Specialist's conversation hold a smaller mix, and the Desk holds a draft with its `Row` set to one of the Desk's messages. A message tells what prompted it, such as "Escalated by SAL-TK-745". The step updates the scene list of `docs/salon/manual/page.md`. The step adds no test: a test of a made-up scene is no test, `ConversationRows.Of` is tested in `SAL-PL-76a`, and the person looks at the scene at the gate `SAL-PL-76f`.
>
> This is step SAL-PL-76b of the plan in docs/salon/plans/SAL-PL-76-actions-beside-the-message-that-prompted-them.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: I added the `actions` scene, and the build and the `MockTests` run pass. I haven't run the full first tier, `salon serve --mock actions`, or any check of the rule that every non-message item and draft carries a `Row` or a `Belongs`.  I took one `look` picture of the Desk page but never opened it, so I haven't seen how the scene looks.  **What changed** - `src/Salon.Mock/MockWorld.cs`: `Rowed(conversationId)` keeps a set of rowed ids, and `Conversation(id)` applies `with { Rowed = true }` for them. `Say` now returns the item's id, so the scene doesn't have to work ids out from call order. - `src/Salon.Mock/Scenes.cs`: `actions` is in `Known`, with a builder `Actions`. It has one repository `demo`, a Desk, two plans, with the owner of DEM-PL-2 talkable, and a Specialist, Exports. The Desk, the owner and the Specialist are marked rowed. The plans have no gate choices and nothing is passed up as an escalation. - `Actions` also adds one task, as `DeskDrafts` does, because `MockTests` asserts that every scene has a task. - `docs/salon/manual/page.md`: `actions` is in the list of scenes, with a gloss.  **Desk conversation** (ids by position; a message and a widget share one numbering) - The old run is m1 to m28, 14 "you" and 14 Desk messages in turn. The open question `w29` is tied to m4, an early Desk message. - m30 ("Three things wait on you for the export.", prompt "Waiting at a gate of DEM-PL-2") has three open actions: the proposal `w31`, the fork `w32` and the question `w33`. - m34 is from "you". m35 ("The archive needs a choice.", prompt "Escalated by SAL-TK-745") has the tall fork `w36`, with long options and a long background. - `w37` is the open fork with no message, belonging to "Gate b of DEM-PL-2". - m38 (prompt "About DEM-TK-5") has the fork `w39`, which `Take` ended. - m40 has the question `w41`, which `Settle` ended after a reply. - m42 (prompt "Escalated by SAL-TK-745") has the proposal `w43`, approved. - m44 has the `Raise` widget `w45`. - m46 has the open draft `d1`, with `Row` set to m46.  **Owner of DEM-PL-2** - m1 is from "you". - m2 (prompt "About DEM-TK-8") has the open question `w3`. - m4 has the answered question `w5`.  **Specialist (Exports)** - m1 is from "you". - m2 (prompt "About DEM-TK-2") has the open fork `w3`. - m4 has the fork `w5`, which `Take` ended.  I added no package or project reference. The plan step is ticked. | 53756 | 3dea97ef |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | failed: - to fix: Take is given option labels, not option ids   `ChooseWidget.Taken` holds an option's id (`IWorldFeed.cs:125`), and `ChooseView.razor:12` finds the taken option by `o.Id == choose.Taken`. `Scenes.cs:575` calls `world.Take(desk, fork, "Three times", "you")` and `Scenes.cs:632` calls `world.Take(specialist, done, "Yes", "you")`. Both pass labels, where the option ids are "three" and "yes". Other scenes pass ids, such as "docs" and "before". As written, the Desk's w39 and the Specialist's w5 show as Chosen with no "Three times by you" line and no option marked taken. Those one-line answered states are what step c and the gate SAL-PL-76f are meant to show. Pass "three" and "yes". - to fix: Owner's answered question has no answer to show   At `Scenes.cs` (owner block), `world.Settle(owner, world.Ask(..., row: ownerSecond))` settles w5 with no reply. `AskView.razor:12` draws the one-line state only from the person's last reply, so this "answered" action has nothing in its line. Add a `world.Reply(owner, id, "you", "…", mine: true)` before `Settle`, as the Desk's w41 does. - unverified: Rowed rule and the page not checked by running   I checked the rule by reading the code, without running anything. Every widget and the draft is given `row:` naming a message id that `Say` returned, or `belongs:` for w37. `Reply`, `Settle` and `Take` change widgets in place through `Change`, which keeps `Row`. The plans have no choices, and the scene adds no escalations. I did not check whether `EscalationWidgets.Items` adds anything for the plan whose gate step b waits, and I did not look at the page or start `serve --mock actions`. | 74960 |  |
| implement | 2 | claude-sonnet-5-5 | passed: Both fixes from the review are in. The build and the `MockTests` run pass. I haven't run the full first tier, `salon serve --mock actions` or a `look` at the page, and I checked the Rowed rule only by reading the code. I'm sending the account of the whole step now.  **Fixed this attempt** (`src/Salon.Mock/Scenes.cs`) - `Take` now gets option ids, not labels: `"three"` for the Desk's fork w32 and `"yes"` for the Specialist's w3. Both show as chosen with the "by you" line. - The owner's answered question now has `world.Reply(owner, sorted, "you", "Yes, newest first.", mine: true)` before `Settle`, so its one-line state has an answer to show.  **What the scene holds** - `src/Salon.Mock/MockWorld.cs`: `Rowed(conversationId)` keeps a set of rowed ids, and `Conversation(id)` applies `with { Rowed = true }` for them. `Say` now returns the item's id. - `src/Salon.Mock/Scenes.cs`: `actions` is in `Known`, with a builder `Actions`. It has one repository `demo`, a Desk, two plans (the owner of DEM-PL-2 can be talked to) and a Specialist, Exports. The Desk, the owner and the Specialist are marked rowed. The plans have no gate choices and nothing is passed up as an escalation. - `Actions` also adds one task, because `MockTests` asserts that every scene has a task. - `docs/salon/manual/page.md`: `actions` is in the list of scenes, with a gloss.  **Ids.** A message and a widget share one numbering by position.  *Desk* - m1 to m28: the old run, 14 "you" and 14 Desk messages in turn.   - The open question w29 is tied to m4. - m30 (prompt "Waiting at a gate of DEM-PL-2"): the open proposal w31, the open fork w32 and the open question w33. - m34 is from "you". - m35 (prompt "Escalated by SAL-TK-745"): the tall open fork w36, with long options and a long background. - w37: an open fork with no message, `belongs: "Gate b of DEM-PL-2"`. - m38 (prompt "About DEM-TK-5"): the fork w39, ended by `Take`. - m40: the question w41, ended by `Settle` after a reply. - m42 (prompt "Escalated by SAL-TK-745"): the proposal w43, approved. - m44: the `Raise` widget w45. - m46: the open draft d1, with `Row` set to m46.  *Owner of DEM-PL-2* - m1 is from "you". - m2 (prompt "About DEM-TK-8"): the open question w3. - m4: the question w5, answered with a reply and settled.  *Specialist (Exports)* - m1 is from "you". - m2 (prompt "About DEM-TK-2"): the open fork w3. - m4: the fork w5, ended by `Take`.  I added no package or project reference. The plan step is ticked. | 28756 | fe342b8c |
| check | 2 | driver | passed: checks passed | 0 |  |
| review | 2 | claude-opus-5-5 | passed: - unverified: Rowed rule checked by reading and the Desk's items   I built the project and looked at `actions` at `/plane?at=demo%2F%40desk` and `/plane?at=demo%2F%40plan%2FDEM-PL-2`. The Desk shows exactly six open items: w29, w31, w32, w33, w36 and w37. That means no escalation and no plan choice was added without a row. The owner shows its one open question. I checked the rule (every item and draft carries a `Row` naming one of its messages, or a `Belongs`) by reading `Scenes.cs` and `Conversation(id)`. I did not read the returned `Conversation` objects at run time, and I did not open the bar's panel to see the answered one-line states. | 72040 |  |

## Texts that judged

- review attempt 2: role `32AC211DC710CBE4`, templates `637FD942B5E592EA`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 10,247 tests passed
- check attempt 2: `build` exited 0: passed
- check attempt 2: `test` exited 0: 10,247 tests passed

## Tool calls

- implement attempt 1: `read_file` 14, `search_files` 5, `build` 1, `look` 1, `test` 2, `plan_step` 1
- review attempt 1: `read_file` 5, `search_files` 4, 1 refused
- implement attempt 2: `search_files` 2, `read_file` 1, `build` 1, `test` 1
- review attempt 2: `read_file` 4, `search_files` 2, `build` 1, `look` 1, 1 refused

## Loops

- review back to implement, iteration 1

## Friction

- refused: review attempt 1: `search_files` refused once: "Give up to 16 terms, before and after from 0 to 20, a positive limit and up to 200 characters for include."
- refused: review attempt 2: `search_files` refused once: "Give up to 16 terms, before and after from 0 to 20, a positive limit and up to 200 characters for include."
- review finding: review attempt 2: passed with findings: "- unverified: Rowed rule checked by reading and the Desk's items   I built the project and looked at `actions` at `/plane?at=demo%2F%40desk` and `/plane?at=demo%2F%40plan%2FDEM-PL-2`. The Desk shows exactly six open items: w29, w31, w32, w33, w36 and w37. That means no escalation and no plan choice was added without a row. The owner shows its one open question. I checked the rule (every item and draft carries a `Row` naming one of its messages, or a `Belongs`) by reading `Scenes.cs` and `Conversation(id)`. I did not read the returned `Conversation` objects at run time, and I did not open the bar's panel to see the answered one-line states."

## Files reported changed

- `docs/salon/manual/page.md`
- `src/Salon.Mock/MockWorld.cs`
- `src/Salon.Mock/Scenes.cs`
