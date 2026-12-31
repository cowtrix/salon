---
task: 20261231-1238-plan
address: SAL-TK-1202
workflow: plan
stopped: gate
started: 2026-12-31T01:38:45Z
ended: 2026-12-31T01:53:45Z
branch: sal/tk-1202
base: 63802084b970d2db93273e58dbf112de4dcc7151
tokens: 957270
by-model: claude-opus-5-6=298741, claude-sonnet-5-6=359788
budget: 0
---

# Task 20261231-1238-plan

## Task

> Write a plan for feedback 25, which the person gave on 2026-12-31 on a message in a Specialist's conversation in the command bar:
>
> > Where a desk say something like "I'd approve PL-34d" or some other such recommendation, the shortcode should be a link that takes us there, and as well the other way: at that gate, task, or other entity requiring input, the Specialist or Desk can add a little tick of approval that indicates they've seen it and recommend approval.
>
> ## What is wanted
>
> 1. **An address in a message is a link.** In the messages of the Desk, a Specialist, a plan's owner and salon, the address of a task, plan, plan step or gate, or proposal opens that thing. For a gate that waits, the link leads to where the person decides it.
> 2. **A recommendation where the person decides.** The Desk or a Specialist can mark something that waits on the person as seen and recommended for approval. The page shows a small tick there, with who gave it and a short reason. The person still decides, with the same buttons as now.
>
> ## What was found by reading the code
>
> Links:
> - `src/Salon.UI/Components/MarkdownText.cs` draws messages. It makes links of web addresses only, so an address of salon's is plain text. Agents often write an address in backticks, which arrives as `CodeInline`, not `LiteralInline`.
> - `MarkdownText` is also used by `ConversationView.razor`, `BoardView.razor`, `LongText.razor`, `AgentReport.razor`, `GateQuoteList.razor`, `StepDetail.razor` and `TaskDetail.razor`. It is given no repository.
> - `SAL-PL-110a` has built `src/Salon.UI/Components/WorkLink.razor` on the branch of SAL-PL-110. It has not landed; gate `SAL-PL-110b` carries it. It opens a task, plan or step in the column, an archived task on its page, and an item in its agent's conversation, closes the bar's panel in a narrow window, and falls back to plain text. SAL-PL-110 left links in messages out as a wider change. Reuse `WorkLink`; do not make a second link component.
> - Each `WorkLink` listens to three feeds and searches all nodes of the world. A long conversation could hold hundreds, so consider the cost.
> - `Addresses.Parse` and `ParseAfter` in `src/Salon.Core/Addresses.cs` need the prefix. The person's own example, "PL-34d", has none.
>
> Recommendations:
> - No way was found for the Desk or a Specialist to do this. The nearest are `SuggestedAct` in `src/Salon.Core/AgentReports.cs`, which `pass_up` puts on a matter that was passed up, and the "Recommended" option of a fork.
> - The Desk's drafts are already tied to what they were written for. `DraftActs.GateSubject` and `LandingSubject` in `src/Salon.Core/Desk.cs` name the record that opened a task's gate, and a landing's gate and commit. `DraftSubjects.Judge` in `src/Salon.Engine/DraftSubjects.cs` says whether that still waits. `CheckDraft` in `src/Salon.Engine/DeskRoom.cs` takes the subject when the draft is made. Consider reusing these for a recommendation.
> - `src/Salon.Core/Texts/desk.md` tells the Desk that it cannot draft a decline or a revert.
>
> ## Bounds
>
> - A recommendation is never an approval. It starts, merges and sends nothing, presses no button and opens no gate.
> - It holds only for what the agent saw. When the work changes, such as a new commit, a gate opened again or a changed proposal, the tick no longer shows as current.
> - Salon knows who gave it and what it was given for from its own records, not from the agent's words. The reason is the agent's words and is shown as such.
> - An agent cannot recommend its own proposal or a task that it started. Decide what holds for a Specialist and a plan that carries its `Specialist:` line, and say so in the plan.
> - An agent can take its recommendation back.
> - The texts for the Desk and Specialists say to recommend only after reading the work, and to say in words where they would not approve. The tick is optional: no agent gets an extra turn in order to give one, and its absence means nothing.
> - A link's target is looked up in what salon knows. An address that salon does not know stays plain text, and so does anything in a code block. Existing web links stay as they are.
> - "PL-34d" without a prefix links within the conversation's own repository, unless reading shows that this misleads.
> - The tick has words for a screen reader and does not rely on colour. The links and the tick work at phone width and by keyboard.
>
> ## For the planner to settle from the code
>
> - Which waiting things can be recommended. At least a task at its approval gate, a plan's landing and a proposal. Check also a plan waiting for approval and a change to a running plan.
> - Whether the tick also shows in lists of what waits on the person, or only where the decision is made.
> - Which uses of `MarkdownText` besides conversations and board posts get links.
>
> ## Order and shape
>
> - The links can land first and alone: they need `SAL-PL-110b`, and the recommendation does not need them. Do not hold one part for the other.
> - `SAL-PL-102f` and `SAL-PL-102j` change what a task's approval and a plan's landing show, in `StepDetail.razor` and `PlanCommands.razor`. Weigh the order against them. `SAL-PL-113` adds receipts to board posts, which are a different record.
> - Keep the gates and the looks by the person few. The person has said that a plan of one building step, a gate and a look is more ceremony than small work needs.
> - Update `docs/salon/manual/page.md`, `docs/salon/styles/layout.md` and `visual.md`, and the concepts that say what a gate and a proposal are, where they change. A mock scene shows a message with links, and a gate, a task and a proposal with a current recommendation, and one whose work has changed since.
>
> ## Done when
>
> - The person can press "SAL-PL-34d" in a message and arrive at that gate.
> - A task at approval, a landing and a proposal can each show who recommends approval and why, before the person presses Approve.
> - Tests catch: a recommendation still shown as current after the work changed, one on something that does not wait, an agent recommending its own proposal, a recommendation that approves anything, and a link made for an address that salon does not know.
>
> Write this line in the plan's document, on a line of its own:
>
> Specialist: friction

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| plan | 1 | claude-sonnet-5-6 (high) | passed: I wrote the plan in `docs/salon/plans/SAL-PL-116-address-links-and-recommendations.md`; no code changed.  **Steps** - **Links (`a`, then gate `b`):** these wait only on `SAL-PL-110b`, which lands the link component they reuse. - **Recommendations (`c`, `d`, then gate `e`):** `c` adds the records, rules and tools, and `d` shows the tick where you press Approve. - **Your trial (`f`):** one look at both on the installed build, on desktop and phone.  **Choices to check** - **What can be recommended:** a task at its approval gate, a plan's landing, a proposal, a plan not yet approved and a change to a running plan. - **Where the tick shows:** only where you decide, not in the lists of what's waiting. - **Specialists and their own plans:** a Specialist can't recommend approving a plan that carries its `Specialist:` line, or a change it asked for. It can recommend that plan's landings and other changes, and the tick says it is the plan's Specialist. - **Wider reading:** so they can see what they recommend, Specialists can read anything waiting for approval in their repository, whoever started it. - **Short addresses:** `PL-34d` and `TK-7` become links, but `PR-12` stays plain text because it usually means a pull request.  **A limit of your rule:** an agent can't recommend a task it started, and that includes tasks from its own proposals. The Desk will therefore be unable to tick much of what waits for you. If you want the Desk's tick on those, that rule needs loosening.  **Also note:** the links gate `b` could also land recommendation tools from `c` if they are ready first. Nothing would show their ticks until `e`.  **Not checked** - I couldn't read the link component (`WorkLink`), which hasn't landed, so the plan relies on your description of it. - I didn't run the plan check; salon runs it next. - Whether a waiting task's branch can change without its gate reopening is still open, and step `c` has to find out. | 225225 | aeab375d |
| check | 1 | driver | failed: check failed: plans | 0 |  |
| plan | 2 | claude-sonnet-5-6 (high) | passed: I fixed the failed plan check and sent the report; all that's left is this summary.  I wrote the plan in `docs/salon/plans/SAL-PL-116-address-links-and-recommendations.md`; no code changed.  The first plan check failed because the links step shares folders with open steps of other plans. I added a note to that step saying why they can share them without waiting, so links can still land first. I also expanded the notes on the two recommendation steps to cover other plans.  **Steps** - **Links (`a`, then gate `b`):** these wait only on `SAL-PL-110b`, which lands the link component they reuse. - **Recommendations (`c`, `d`, then gate `e`):** `c` adds the records, rules and tools, and `d` shows the tick where you press Approve. - **Your trial (`f`):** one look at both on the installed build, on desktop and phone.  **Choices to check** - **What can be recommended:** a task at its approval gate, a plan's landing, a proposal, a plan not yet approved and a change to a running plan. - **Where the tick shows:** only where you decide, not in the lists of what's waiting. - **Specialists and their own plans:** a Specialist can't recommend approving a plan that carries its `Specialist:` line, or a change it asked for. It can recommend that plan's landings and other changes, and the tick says it is the plan's Specialist. - **Wider reading:** so they can see what they recommend, Specialists can read anything waiting for approval in their repository, whoever started it. - **Short addresses:** `PL-34d` and `TK-7` become links, but `PR-12` stays plain text because it usually means a pull request.  **A limit of your rule:** an agent can't recommend a task it started, and that includes tasks from its own proposals. The Desk will therefore be unable to tick much of what waits for you. If you want the Desk's tick on those, that rule needs loosening.  **Also note:** the links gate `b` could also land recommendation tools from `c` if they are ready first. Nothing would show their ticks until `e`.  **Not checked** - I couldn't read the link component (`WorkLink`), which hasn't landed, so the plan relies on your description of it. - I can't run the plan check myself, so salon's rerun will confirm the fix. - I didn't compare each of the other plans' steps with mine, so a merge may still hit conflicts. - Whether a waiting task's branch can change without its gate reopening is still open, and step `c` has to find out. | 24763 | b592dfa0 |
| check | 2 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-6 (high) | failed: - to fix: SAL-PL-116a leaves out rule 19 of visual.md   Rule 19 of `docs/salon/styles/visual.md` (line 154) says "A shortcode is drawn as the badge (`AddressBadge`)": a `code` in mono on `--soft`, with three states. Where the world holds no node, it is still drawn as the badge, a plain mark. `docs/salon/concepts/SAL-CN-1-address.md`, "On the page", repeats the rule and points to rule 19.      SAL-PL-116a draws an address in a message with `WorkLink`, leaves an unknown one as plain text, and opens archived tasks and `PR` items, which are not nodes. So the step departs from rule 19 in both the known and the unknown case. The step does not name the rule, does not say that it changes the rule, and its `Files:` item leaves out `docs/salon/styles/visual.md`. The plan's `Territory:` line already has that file, but only SAL-PL-116d changes it, and only for the tick. "What is there already" does not mention `AddressBadge` either.      Mend: SAL-PL-116a names rule 19, says how an address in a text is drawn (as the badge inside the link, or as a stated exception for running text, including the unknown address and a code span), changes rule 19 to say so, and adds `docs/salon/styles/visual.md` to `Files:`. The change to `SAL-CN-1` then also covers its "On the page" section, not only the written forms that link. - to fix: An open proposal has no folded line   SAL-PL-116d says that `ProposalView.razor` draws recommendations "on the card and the folded line of an open proposal". "Where the tick shows" under "The author's choices" says "on a proposal's card and folded line".      That place does not exist. In `src/Salon.UI/World/Widgets/PendingItem.razor` the line is `State == PendingState.Open ? null : Ended`, so an open item is always the whole card and only an answered or ended one is a line. `docs/salon/styles/layout.md` says the same: "Each open action is a whole card; each answered or ended one is a line that opens." By the plan's own rule under "Stale", nothing shows once the thing no longer waits, so the folded line of a proposal would never carry a tick. A builder would have to invent a folded state for open proposals, or draw on ended ones against the plan.      Mend: name only the card in both places, and say where on the card the recommendation stands, such as beside the row that holds Approve and Decline. - unverified: What WorkLink does could not be read   `src/Salon.UI/Components/WorkLink.razor` is not in this checkout; SAL-PL-110b lands it. The plan says so and takes the description from the request. What SAL-PL-116a says of its three feed subscriptions, its search of all nodes and how it opens a `PR` item can be checked only once SAL-PL-110b has landed. The wait on SAL-PL-110b is in the step's braces. - follow-up: Gate SAL-PL-116b may land SAL-PL-116c unseen   "Two building steps for recommendations" says that SAL-PL-116b may land SAL-PL-116c too. The gate's title, question and `Read:` line speak of links only. If SAL-PL-116c merges first, the person lands new tools and new Desk and Specialist texts without the gate showing it, and agents may then give recommendations that no page draws until SAL-PL-116e. The author states this openly and the request asks that neither part hold the other, so it does not fail the plan. One sentence in the text of SAL-PL-116b saying that the landing may also hold the recommendation tools, not yet drawn, would tell the person at the gate. - follow-up: Name SAL-PL-103 beside the recommendation   SAL-PL-103 is open and lets the Desk offer Approve for a waiting landing as an item in its conversation, drawn by `EscalationView` with the `Toolbar`. SAL-PL-116d draws recommendations under that same toolbar, "also for the single act a conversation item suggests", so one landing may carry both an offer and a recommendation by the Desk. Both plans also change `desk.md` and `DeskRoom.cs`. A line under "The author's choices" on how the two differ, and which one the Desk's text tells it to use, would spare the builders of SAL-PL-116c and SAL-PL-116d the question. | 325040 |  |
| plan | 3 | claude-sonnet-5-6 (high) | passed: I wrote the plan for feedback 25, `SAL-PL-116`, in `docs/salon/plans/SAL-PL-116-address-links-and-recommendations.md`, with the `Specialist: friction` line. I changed no code.  **Steps** - **Links:** `SAL-PL-116a` builds them and gate `SAL-PL-116b` lands them. They wait only on `SAL-PL-110b`, which lands the `WorkLink` component they reuse. - **Recommendations:** `SAL-PL-116c` adds the records, rules and tools, `SAL-PL-116d` shows the tick where you press Approve, and gate `SAL-PL-116e` lands both. - **Your trial:** `SAL-PL-116f` is one look at both on the installed build, on desktop and phone.  **Choices I made for you to check** - **What can be recommended:** a task at its approval gate, a plan's landing, a proposal, a plan not yet approved and a change to a running plan. - **Where the tick shows:** only where you decide, not in the lists of what's waiting. - **Specialists and their own plans:** a Specialist can't recommend approving a plan that carries its `Specialist:` line, or a change it asked for. It can recommend that plan's landings and other changes, and the tick says it is the plan's Specialist. - **Wider reading:** so they can see what they recommend, Specialists can read anything waiting for approval in their repository, whoever started it. - **Short addresses:** `PL-34d` and `TK-7` become links, but `PR-12` stays plain text because it usually means a pull request. - **How an address looks in a message:** a known address is drawn as the usual address badge inside a link. An unknown one stays as written. This needs exceptions to rule 19 of `visual.md`, which `SAL-PL-116a` adds. - **Feedback on messages:** an address a message only mentions is no longer recorded as what your feedback is about. Without this, the new badges would cause that. - **The Desk's Approve button (`SAL-PL-103`):** offering a button and recommending approval are kept as separate acts.  **A limit of your rule:** an agent can't recommend a task it started, including tasks from its own proposals. The Desk will therefore be unable to tick much of what waits for you. If you want its tick on those, that rule needs loosening.  **Also note:** gate `SAL-PL-116b` could also land the recommendation tools from `SAL-PL-116c` if they are ready first. Nothing would show their ticks until `SAL-PL-116d` lands, and the gate's line now says so.  **Not checked** - I couldn't read `WorkLink`, which hasn't landed, so the plan relies on your description of it. - I can't run the plan check, so the workflow's `check` step has to confirm this revision passes. - The new test for the feedback change needs a browser, so the step's agent can't run it. It runs with the `process` check when the plan lands. - I didn't compare each of the other open plans' steps with these, so a merge may still hit conflicts. - Whether a waiting task's branch can change without its gate reopening is still open, and `SAL-PL-116c` has to find out. | 109800 | 2022b6b7 |
| check | 3 | driver | passed: checks passed | 0 |  |
| review | 2 | claude-opus-5-6 (high) | passed: - unverified: What WorkLink does could not be read   `src/Salon.UI/Components/WorkLink.razor` is not in this checkout; `SAL-PL-110b` lands it, and `SAL-PL-116a` waits on that gate in its braces. The text of `SAL-PL-110a` supports how a link opens a task, plan, step and archived task, and that a link opens the node that is already selected. The three feed subscriptions, the search of all nodes, and whether `WorkLink` can be given what to show rest on the request alone. The builder of `SAL-PL-116a` can check them once the gate has landed. - unverified: The feedback script test runs only at the landing   The test `SAL-PL-116a` asks for in `tests/Salon.Engine.Tests/Scripts/` is in the `process` tier, which the `test` tool and the `test` check leave out. In `docs/salon/salon.json` the `process` check is marked `landing` and `advisory`, so its failure does not hold gate `SAL-PL-116b`. The plan says where the test runs, but not that it is advisory. At `SAL-PL-116b` the person should look at the result of the `process` check and expect the new test in `FeedbackScriptTests` to pass. - follow-up: Say in page.md what a marked area records   `docs/salon/manual/page.md`, in the passage on "Mark area", says "Each element is listed with its address where it shows one (such as `SAL-TK-7`)". `SAL-PL-116a` makes `shortcode` in `feedback.js` pass over an address that a Markdown text only mentions. Such an address is plain text today and is not recorded either, so the outcome for the person does not change and this does not fail the plan. One clause there, saying that an address mentioned in a message is not taken as the element's address, would keep the passage exact. The file is already in the step's `Files:`. - follow-up: Short form in feedback is recorded without prefix   `shortcode` in `src/Salon.UI/wwwroot/feedback.js` returns the text of the `code.address`. `SAL-PL-116a` lets a badge in a message hold what the author wrote, so feedback on a pressed `PL-34d` link would record `PL-34d`, not `SAL-PL-34d`. The plan says the pressed badge "still gives the address". The builder should give the script the full address for a short form, for example by an attribute on the badge, and the script test could have a row for it. | 272442 |  |

## Texts that judged

- review attempt 2: role `3E357EACC4702827`, templates `2335C7A7A982841B`

## Checks

- check attempt 1: `plans` exited 1
- check attempt 2: `plans` exited 0
- check attempt 3: `plans` exited 0

## Tool calls

- plan attempt 1: `read_file` 22, `search_files` 31, `list_files` 2, `plan_note` 1
- plan attempt 2: `search_files` 4, `read_file` 2
- review attempt 1: `read_file` 19, `search_files` 22, `list_files` 4
- plan attempt 3: `list_files` 4, `search_files` 17, `read_file` 9, `plan_note` 1
- review attempt 2: `read_file` 11, `search_files` 27, `list_files` 2

## Session compressions

- plan attempt 1: 1

## Loops

- check back to plan, iteration 1
- review back to plan, iteration 1

## Friction

- review finding: review attempt 2: passed with findings: "- unverified: What WorkLink does could not be read   `src/Salon.UI/Components/WorkLink.razor` is not in this checkout; `SAL-PL-110b` lands it, and `SAL-PL-116a` waits on that gate in its braces. The text of `SAL-PL-110a` supports how a link opens a task, plan, step and archived task, and that a link opens the node that is already selected. The three feed subscriptions, the search of all nodes, and whether `WorkLink` can be given what to show rest on the request alone. The builder of `SAL-PL-116a` can check them once the gate has landed. - unverified: The feedback script test runs only at the landing   The test `SAL-PL-116a` asks for in `tests/Salon.Engine.Tests/Scripts/` is in the `process` tier, which the `test` tool and the `test` check leave out. In `docs/salon/salon.json` the `process` check is marked `landing` and `advisory`, so its failure does not hold gate `SAL-PL-116b`. The plan says where the test runs, but not that it is advisory. At `SAL-PL-116b` the person should look at the result of the `process` check and expect the new test in `FeedbackScriptTests` to pass. - follow-up: Say in page.md what a marked area records   `docs/salon/manual/page.md`, in the passage on "Mark area", says "Each element is listed with its address where it shows one (such as `SAL-TK-7`)". `SAL-PL-116a` makes `shortcode` in `feedback.js` pass over an address that a Markdown text only mentions. Such an address is plain text today and is not recorded either, so the outcome for the person does not change and this does not fail the plan. One clause there, saying that an address mentioned in a message is not taken as the element's address, would keep the passage exact. The file is already in the step's `Files:`. - follow-up: Short form in feedback is recorded without prefix   `shortcode` in `src/Salon.UI/wwwroot/feedback.js` returns the text of the `code.address`. `SAL-PL-116a` lets a badge in a message hold what the author wrote, so feedback on a pressed `PL-34d` link would record `PL-34d`, not `SAL-PL-34d`. The plan says the pressed badge "still gives the address". The builder should give the script the full address for a short form, for example by an attribute on the badge, and the script test could have a row for it."

## Files reported changed

- `docs/salon/plans/SAL-PL-116-address-links-and-recommendations.md`
