---
task: 20261227-1417-reviewed
address: SAL-TK-1011
workflow: reviewed
steps: SAL-PL-91n
stopped: reviewed
started: 2026-12-27T03:17:55Z
ended: 2026-12-27T03:42:39Z
branch: sal/tk-1011
base: 5c5c6f68481b76ab0b4f3c2ee41f1c73c80dc9de
tokens: 634540
by-model: claude-opus-5-6=220382, claude-sonnet-5-6=193776
budget: 0
---

# Task 20261227-1417-reviewed

## Task

> The previous step built the reading side; this tool sits beside it. Start here:
>
> - `src/Salon.Core/Desk.cs`: `FeedbackTools`, the list that only the named repository's Desk is offered, apart from `Desk.Tools`; the text placeholders `["listFeedback"]` and `["readFeedback"]`. The new name goes into both places.
> - `src/Salon.Engine/DeskRoom.cs`: `ListFeedback`, `ReadFeedback` and `WithFeedback`, which asks `FeedbackRefusal()` at each call and turns a `FeedbackException` into a refusal; `Carry`, whose last case but one lists the tools that answer "That is not how this tool is called."
> - `src/Salon.Core/Feedback.cs`: `FeedbackState`, `FeedbackRules` (`Clean` and `Refusal` of a state) and `FeedbackTelling` (`TryNamed`, and the private `State`, which quotes the name and the reason for both reading tools).
> - `src/Salon.Engine/FeedbackStore.cs`: `SetState` and `Change`, which reads and writes a piece under the store's lock.
> - `src/Salon.Tools.Mcp/McpToolServer.cs`: `ReadFeedback`, for how a number is taken as a `JsonElement` through `Raw`.
> - `src/Salon.Core/Texts/desk.md`: the bullet that begins "Where you are offered `{{listFeedback}}`". The concept is `docs/salon/concepts/SAL-CN-19-feedback.md`, "Rules" and "The reading repository".
>
> ## Settled
>
> **Arguments.** `number`, `state` (`taken up` or `set aside`, the names `FeedbackTelling.Name` gives), `work` for taken up and `reason` for set aside. Each refusal says what to give. `done` and `open` are refused with the words that they are the person's to set, not as unknown names.
>
> **Which pieces an agent may move.** Only one that is open or taken up. Moving a piece that is done or set aside would undo a decision and so reopen it, which is the person's; refuse it and say so. Judge this on the piece as read under the store's lock, inside the change, so that a state the person sets at the same moment is not overwritten. The person's own path through `SetState` stays able to set any state.
>
> **The name.** `work` is one task or one plan of this repository.
> - A task: match with `TaskView.Is`, over the room's tasks, archived ones included. Keep `TaskView.Reference`, not what was typed.
> - A plan: `Addresses.Parse` gives an address of kind `Addresses.Plan`, and either `PlanFiles.PathsOf` finds its document in the repository or its `PlanLog` state is approved. Keep the address as `Address` writes it.
> - A plan's step, or an address with other words around it, is refused. The next step works out from this name alone whether the work has landed, so the kept form must be exact.
> - `DeskRoom.Tasks()` leaves out a task whose log cannot be read, and a plan's log may fail to read. Do not then say that the task or plan does not exist: refuse, saying that it was not found or could not be read.
>
> **Who set the state.** Keep it in `FeedbackState`, as an optional property that is not `required`, so that older pieces still read. No agent could set a state before this step, so a state without it was set by the person; the page's calls need no change. The room gives the value, never the agent's arguments. It says which agent it was in a form that a Specialist, named, can use later. `list_feedback` and `read_feedback` say who set a state that an agent set. Any later state the person sets carries no agent's mark.
>
> **The reason** follows `FeedbackRules.Clean` and `Refusal`, and needs a bound for an agent, checked before the store is touched. The tools already quote it.
>
> The tool acts, so it is not added to `ProbeTools.Reading` in `src/Salon.Eval/ProbeTools.cs`.
>
> `desk.md` says when to use each state: taken up once a task or plan exists that will do it, not when one is only proposed and has no address; set aside with a reason the person can judge. It also says that done and reopening are the person's.
>
> ## Tests
>
> Extend `tests/Salon.Engine.Tests/FeedbackToolsTests.cs`: `Name()`, `Give`, `Call` and `Told` are its fixture, and `AssertReadsNothing` lists the calls that a Desk which is not named is refused, so add the new call there and see that the piece is unchanged. For a task in the repository, copy `Start` from `tests/Salon.Engine.Tests/DeskFrictionReadingTests.cs`. Beside what the line names, cover: a done or set aside piece left as it was; a task given by its id and a plan by its address, each kept in its exact form; a piece stored without the new property still read; the person's later state carrying no agent's mark.
>
> In `tests/Salon.Tools.Mcp.Tests/ServerTests.cs`, change the list of every tool near the top, and add the parameters beside those of `read_feedback`. Say in your report whether you ran this class.
>
> Reading a taken-up piece as done when its work lands, a Specialist's use of these tools, and what the page shows of who set a state are not part of this step.
>
> The step's line, as the user approved it: **Desk marks feedback.** A tool `mark_feedback`, offered as `list_feedback` is, marks a piece taken up, naming a task or plan of the repository, or set aside with a reason. It refuses a name the repository does not have, a missing reason, done and reopen, which are the person's. The piece records who set the state. The step updates `desk.md` and the concept, and adds the tool to the tool list of `ServerTests`, which runs at no task's check. Tests catch: an agent setting done or reopening; a piece taken up by a name that is nothing.
>
> This is step SAL-PL-91n of the plan in docs/salon/plans/SAL-PL-91-feedback-from-the-page.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-6 (high) | passed: I've added `mark_feedback` and ticked `SAL-PL-91n`. The build passes, and the classes I selected all passed with every test tier included: `FeedbackToolsTests`, `FeedbackStoreTests`, `FeedbackPageTests`, `DeskTests`, `DeskRoomTests`, `ServerTests` (I did run it), `TextRulesTests` and `ArchitectureTests`.  **How it behaves** - **Who can use it:** only the named repository's Desk is offered it, alongside `list_feedback` and `read_feedback`. - **What it sets:** an open or taken-up piece can be marked taken up or set aside. `done`, `open` and any move of a done or set-aside piece are refused as the person's to do. That last check runs under the store's lock. - **The name for `work`:** it must be one task or one plan of this repository, and is kept as the task's address (its id if it has none) or the plan's address. A plan's step or extra words around the name are refused. - **The reason:** an agent may give at most 1000 characters. I chose that limit; the task left the number open. - **Who set the state:** it is stored as `FeedbackState.SetBy`, a `BoardAgent`, so a named Specialist can use it later. States the person sets carry none, and older pieces still read.  **Choices you might not expect** - The line that heads quoted text now says "the person, the page or an agent", because a reason can now be the Desk's own words. `desk.md` says the same. - A plan counts if its document is in the repository, including a finished or declined one, or if its log says it is approved. That is the rule as the task gave it. - `piece.json` also gets a harmless `"lasts"` field inside `setBy`, from a computed property on `BoardAgent`.  **Files outside the plan's list:** `docs/salon/manual/server.md` said the Desk is offered only the two reading tools, so I updated it. `tests/Salon.Core.Tests/DeskTests.cs` is on the list but needed no change.  I left out what the task excluded: reading a taken-up piece as done when its work lands, a Specialist's use of the tools, and showing on the page who set a state. | 144872 | d9664c6d |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-6 (high) | failed: - to fix: desk.md tells every Desk it has mark_feedback   `src/Salon.Core/Texts/desk.md:21`: the new bullet stands under "Your tools:" and begins "`{{markFeedback}}` sets the state of a piece that is open or taken up", with no condition. `Desk.Fixed` fills this one template for every repository's Desk, but `DeskTools.Names` offers `mark_feedback` only to the Desk of the named repository. So every other Desk is told, as a fact, that it has a tool it is not offered. The bullet above it opens with "Where you are offered `{{listFeedback}}` and `{{readFeedback}}`" for this reason, and that condition names only those two tools and ends with its own bullet. Give the new bullet the same condition (for example "Where you are offered `{{markFeedback}}`, it sets the state of a piece of feedback that is open or taken up."), or move its text into the bullet above and name all three tools there. Saying "piece of feedback" also helps, as "a piece" has nothing to refer to for a Desk without the other two tools. - to fix: No test takes a piece up by a plan known only by its log   The task gives two ways a plan counts: its document is in the repository, or its `PlanLog` state is approved. `DeskRoom.Kept` (`src/Salon.Engine/DeskRoom.cs:999`) has both, but `FeedbackToolsTests` only ever writes the document `SAL-PL-2-buttons.md`. If `\|\| new PlanLog(...).State().Approved` were removed, every test would still pass, and a running plan whose document is not in the checkout would be refused as nothing. The project's rule is one row for each branch. Add to `A_piece_taken_up_keeps_the_one_form_...` a plan with no document whose log holds a `PlanApproved` (`ApprovedPlanRulesTests.cs:28` shows how to append one). The task also settles that a plan's log that cannot be read is refused with words that do not say the plan does not exist; nothing tests that either. A row with a damaged log, asserting a refusal that contains "could not be read" and a piece left open, would hold it. - follow-up: A plan log line with no event type escapes the catch   `DeskRoom.Kept` (`src/Salon.Engine/DeskRoom.cs:1003`) catches IOException, UnauthorizedAccessException and JsonException. Comments in `GateSources.cs:130`, `RecordReader.cs:58` and `DeskQuestions.cs:26` say that Json gives NotSupportedException for a line that names no kind of event, and those places catch it. Here such a line in a plan's log would leave the tool as an exception and not as the refusal. I read this and did not run it. The other plan log reads in `DeskRoom.cs` (line 657) and `CurrentPlans.cs:134` catch the same three, so the change follows its neighbours; adding NotSupportedException here is one word, and the neighbours could be mended together. | 270286 |  |
| implement | 2 | claude-sonnet-5-6 (high) | passed: I added `mark_feedback` and ticked `SAL-PL-91n`, and both review faults are fixed. The build passes. These classes also passed with every test tier included: `FeedbackToolsTests`, `FeedbackStoreTests`, `FeedbackPageTests`, `DeskTests`, `DeskRoomTests`, `ServerTests` (I did run it), `TextRulesTests` and `ArchitectureTests`.  **How it behaves** - **Who can use it:** only the named repository's Desk is offered it, alongside `list_feedback` and `read_feedback`. `desk.md` now says so with the same "Where you are offered" condition as the reading tools. - **What it sets:** an open or taken-up piece can be marked taken up or set aside. `done`, `open` and any move of a done or set-aside piece are refused as the person's to do. The check on the piece's current state runs under the store's lock. - **The name for `work`:** it must be one task or one plan of this repository. It's kept as the task's address (its id if it has none) or the plan's address. A plan's step, or extra words around the name, are refused. - **A plan counts:** if its document is in the repository, including a finished or declined one, or if its log says it is approved. - **Unreadable plan log:** where the plan has no document, the refusal says the record could not be read rather than that the plan doesn't exist. - **The reason:** an agent may give at most 1000 characters. I chose that limit, as the task left the number open. - **Who set the state:** it is stored as `FeedbackState.SetBy`, a `BoardAgent`, so a named Specialist can use it later. States the person sets carry none, and older pieces still read.  **Since the review** - **Tests:** I added one for a plan known only by its log, and one for a damaged plan log that leaves the piece open. - **Log line with no event type:** this now gives the refusal instead of an exception. The review found that two other plan log reads have the same gap; I left them and listed them as a follow-up.  **Choices you might not expect** - The line that heads quoted text now says "the person, the page or an agent", because a reason can now be the Desk's own words. `desk.md` says the same. - `piece.json` also gets a harmless `"lasts"` field inside `setBy`, from a computed property on `BoardAgent`.  **Files outside the plan's list:** `docs/salon/manual/server.md` said the Desk is offered only the two reading tools, so I updated it. `tests/Salon.Core.Tests/DeskTests.cs` is on the list but needed no change.  As the task asked, I left out reading a taken-up piece as done when its work lands, a Specialist's use of the tools, and showing on the page who set a state. | 48904 | d6000887 |
| check | 2 | driver | passed: checks passed | 0 |  |
| review | 2 | claude-opus-5-6 (high) | passed: - follow-up: Two plan log reads still miss NotSupportedException   `DeskRoom.Kept` now catches it, and `A_plan_whose_log_cannot_be_read_is_not_said_to_be_missing_and_leaves_the_piece` holds that. `CurrentPlans.Approved` (`src/Salon.Engine/CurrentPlans.cs:134`) still catches only IOException, UnauthorizedAccessException and JsonException around `PlanLog.State()`, and the last review found the same at the plan log read near `src/Salon.Engine/DeskRoom.cs:657`. A log line that names no kind of event would leave those as an exception. Both were there before this step, so they are not held against it. I found this by reading and did not run it. | 170478 |  |

## Texts that judged

- review attempt 2: role `32AC211DC710CBE4`, templates `6AC869F870C4D1CC`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 11,798 tests passed
- check attempt 2: `build` exited 0: passed
- check attempt 2: `test` exited 0: 11,799 tests passed

## Tool calls

- implement attempt 1: `read_file` 14, `search_files` 16, `build` 1, `test` 1, `plan_step` 1
- review attempt 1: `read_file` 6, `search_files` 17, `test` 1
- implement attempt 2: `search_files` 6, `read_file` 6, `build` 1, `test` 1
- review attempt 2: `read_file` 5, `search_files` 7, `test` 1

## Loops

- review back to implement, iteration 1

## Friction

- review finding: review attempt 2: passed with findings: "- follow-up: Two plan log reads still miss NotSupportedException   `DeskRoom.Kept` now catches it, and `A_plan_whose_log_cannot_be_read_is_not_said_to_be_missing_and_leaves_the_piece` holds that. `CurrentPlans.Approved` (`src/Salon.Engine/CurrentPlans.cs:134`) still catches only IOException, UnauthorizedAccessException and JsonException around `PlanLog.State()`, and the last review found the same at the plan log read near `src/Salon.Engine/DeskRoom.cs:657`. A log line that names no kind of event would leave those as an exception. Both were there before this step, so they are not held against it. I found this by reading and did not run it."

## Files reported changed

- `docs/salon/concepts/SAL-CN-19-feedback.md`
- `docs/salon/manual/server.md`
- `src/Salon.Core/Desk.cs`
- `src/Salon.Core/Feedback.cs`
- `src/Salon.Core/Texts/desk.md`
- `src/Salon.Engine/DeskRoom.cs`
- `src/Salon.Engine/FeedbackStore.cs`
- `src/Salon.Tools.Mcp/McpToolServer.cs`
- `tests/Salon.Engine.Tests/FeedbackToolsTests.cs`
- `tests/Salon.Tools.Mcp.Tests/ServerTests.cs`
