---
plan: SAL-PL-116
outcome: landed
approved: 2026-12-31T09:03:20Z
ended: 2027-01-01T04:33:41Z
branch: sal/pl-116
into: main
base: 575ba2f86fc604918ebe305094399a86e49c714c
tokens: 5989933
budget: 7187730
---

# Plan SAL-PL-116

Landed: its last gate, e, landed in main. At that landing these waited on the person to be marked done: SAL-PL-116f.

## Steps

- **a** **Addresses in messages become links.** `src/Salon.Core/Addresses.cs` gains a function that finds addresses in a text, given the repository's prefix: `TK`, `PL` and `PR` addresses, plan steps and parts, and the short forms of `PL` and `TK` as "The author's choices" says. The function finds no address inside a longer word, a path, a branch name or a file name such as `SAL-PL-116-address-links.md`. `MarkdownText` takes the repository. `MarkdownText` links an address in plain text, and a code span that is exactly one address, and leaves code blocks and existing web links as they are, with no link inside a link. Each link is drawn by `WorkLink`: a plan step or gate opens its step node, where `PlanCommands` shows a waiting landing; a task opens its node, or its page when archived; a `PR` address opens the proposal, fork or draft in its agent's conversation. An address that salon does not know is left as written. A link holds the badge, a `code.address` whose text is what the author wrote, as "The author's choices" says under "How an address in a message looks". `WorkLink` is given what to show where `WorkLink` takes no such thing yet. Rule 19 of `docs/salon/styles/visual.md` today says that an unknown shortcode is drawn as a plain badge, and that pressing the selected node's own badge selects its text. This step keeps the badge and changes rule 19 to say the exceptions for an address in a message or other running text: an unknown one gets no badge, a short form keeps its written text, the selected node's own address opens as any link does, and an archived task or a `PR` address is a link with no node. `shortcode` in `src/Salon.UI/wwwroot/feedback.js` no longer takes a badge in a Markdown text as naming the elements around the badge, and still gives the address where the badge itself is what was pressed. A script test copies `tests/Salon.Engine.Tests/Scripts/FeedbackScriptTests.cs` and catches feedback on a message being recorded against an address that the message mentions. That test is in the `process` tier, which the `process` check runs at the plan's landing. Every caller named under "Which texts link" gives the repository, and a link pressed inside the dialog of `LongText` closes the dialog. A conversation can hold hundreds of links, so the step must not add three feed subscriptions and a search of all nodes for each link: where `WorkLink` does that, the links share one index, built once for each change of the world, and `WorkLink` stays the one component. Add the scene `address-links` to `src/Salon.Mock/Scenes.cs` with each kind of address, an unknown one and one in a code block, and put addresses in the messages of `long-conversation`. Tests copy `tests/Salon.UI.Tests/MarkdownTests.cs` and catch: a link for an address that salon does not know or that is of another repository, a link from a code block, a path or a web link, a short form that does not link, a press on a gate's address that does not open the gate, and an address that stays plain after its thing appears. `docs/salon/concepts/SAL-CN-1-address.md` says which written forms the page links, and its section "On the page" says how an address in a text is drawn and what a link opens that is no node. `docs/salon/manual/page.md` says what a link does and lists the scene, and `docs/salon/styles/layout.md` says where a link leads. Look at `address-links` at 390 by 844 and 1280 by 720, and at `long-conversation` as `AGENTS.md` says.
  Size: large. SAL-TK-1237 (1,326,644 weighted tokens): merged.
- **b** **Land links in messages.** Judge from the account whether an address in a message may open what it names. The landing may also hold the recommendation tools and role texts of `SAL-PL-116c`, and no page draws a recommendation until `SAL-PL-116d` lands.
  Landed 2027-01-01T01:29:44Z.
- **c** **Record and check recommendations.** New events in `src/Salon.Core`, kept in the giver's conversation log, record a recommendation (target, what it holds for, reason, checkout) and its withdrawal. Both are `Passable`, so that an older build reads the log. One rule in `Salon.Core` says what waits and may be recommended, what a recommendation holds for, and whether it is current, stale or over. The rule reuses `DraftActs.GateSubject` and `LandingSubject`. The Desk and Specialists get three tools in `src/Salon.Tools.Mcp/McpToolServer.cs`, `DeskRoom.cs`, `SpecialistRoom.cs`, `Desk.Tools` and `SpecialistAgent.Tools`: `read_waiting`, `recommend` and `withdraw_recommendation`. A target is a task's address, a gate's address for a landing, a plan's address for its approval or its waiting change, or a proposal's `PR` address. `read_waiting` answers with the mark of what waits and what is needed to judge it: for a task the gate, branch, commit, description, latest verdicts, findings and check results; for a landing the gate's text, commit, owner's findings and check results; for an unapproved plan its document's path; for a change what `Desk.ChangeText` gives; for a proposal its name, workflow, description, reason and budget. `recommend` takes the target, the mark and the reason. `recommend` is refused where the thing does not wait on the person, where the mark is not of what waits now, where the reason is empty or longer than 120 characters, and by the rules of "The author's choices" on an agent's own proposal, a task it started and a Specialist's own plan. A plan's owner and a step's agent are not offered the tools. No event of a recommendation approves, starts, merges, sends or gives a turn. `src/Salon.Core/Texts/desk.md` and `specialist.md` say when to recommend as the request says. `desk.md` also says that a recommendation puts no button in the conversation, so an offer of a press by `pass_up` (`SAL-PL-103a`), where the text has one, is a different act. `docs/salon/manual/server.md` names the tools, and `docs/salon/concepts/SAL-CN-10-gate.md` gains the section "Recommendations", which covers all five things. This step also answers the item under "Open". Tests copy `tests/Salon.Engine.Tests/DeskDraftToolTests.cs` and catch: a recommendation taken for something that does not wait, for a mark read before the work changed, or for the agent's own proposal or task; a Specialist recommending the approval of its own plan; one still current after a gate opened again, a landing got a new commit, a plan's document changed or a change was replaced; and a recommendation that changes what the task, plan or proposal does.
  Size: large. SAL-TK-1243 (1,125,060 weighted tokens): merged.
- **d** **Show the tick where decisions are made.** The page's feeds give the recommendations of a thing, current or stale by the rule of `SAL-PL-116c`, and `MockWorld` answers the same. `Toolbar.razor` draws them under its buttons wherever it offers Approve for a task, a plan's approval or a landing, also for the single act a conversation item suggests. `ProposalView.razor` draws them on the card of an open proposal, directly under the row that holds Approve and Decline, or under "Details" where the viewer cannot answer. `ChangeItemView.razor` draws them on an open change. A current one is a tick icon with visible words naming the giver, "the plan's Specialist" where it is that, and the reason shown as the agent's words. The tick has text for a screen reader and is told apart without colour. A stale one is a muted line with no tick. A recommendation is no button and changes no button: Approve is enabled and acts as before. The tick wraps at phone width. `docs/salon/styles/layout.md` says where a recommendation stands, under "The right-hand column" and "The toolbar", and in the rule "Every pending item has one shape". `docs/salon/styles/visual.md` says how the tick looks, `page.md` what it says and which scene shows it, and `SAL-CN-10` where the page shows it. Add the scene `recommendations`: a gate, a task and a proposal with a current recommendation, one with two givers, and one whose work has changed since. Tests copy `tests/Salon.UI.Tests/ToolbarTests.cs` and catch: a stale recommendation drawn with a tick, one drawn on something that no longer waits, one not shown beside Approve for a task, a landing or a proposal, and an Approve that behaves differently with one. The account quotes the words the page draws for a current and a stale recommendation. Look at `recommendations` at 390 by 844 and 1280 by 720, in light and dark.
  Size: large. SAL-TK-1257 (1,412,118 weighted tokens): merged.
- **e** **Land approval recommendations.** Judge from the two accounts and the concept whether the Desk and Specialists may recommend, on what, and whether the tick says who and why and lapses when the work changes.
  Landed 2027-01-01T04:33:41Z.
- **f** **Try links and recommendations.** On the installed build, at desk width and on the phone, press an address of a waiting gate in a message, such as `SAL-PL-34d` or `PL-34d`, and check that you arrive where the gate is decided. Ask the Desk or a Specialist to recommend something that waits, and check that the tick shows beside Approve with who and why. Record a bad result with Fail step.
  Not done.

## Mends

- SAL-TK-1246: merged.
- SAL-TK-1255: merged.
- SAL-TK-1269: merged.

## Landings

- 2026-12-31T13:19:58Z gate b: checks at 21505aac3230. Carried, not run there: 'build' passed at 21505aac3230 (0 paths changed since); 'test' passed at 21505aac3230 (0 paths changed since).
- 2027-01-01T01:12:28Z gate b: approved by cowtrix.
- 2027-01-01T01:28:02Z gate b: checks at dcae1de8dd95. No check was run there. Carried: 'build' passed at 3d226eab3651 in task 20270101-1219-reviewed's check step (4 paths changed since); 'test' passed at 3d226eab3651 in task 20270101-1219-reviewed's check step (4 paths changed since).
- 2027-01-01T01:29:44Z gate b: landed.
- 2027-01-01T04:17:41Z gate e: checks at 84b570e0e2dd. The advisory check 'process' timed out, which did not hold the gate. Carried, not run there: 'build' passed at 84b570e0e2dd (0 paths changed since); 'test' passed at 84b570e0e2dd (0 paths changed since).
- 2027-01-01T04:24:03Z gate e: approved by cowtrix.
- 2027-01-01T04:31:34Z gate e: checks at 4d255ae1cd7a. No check was run there. Carried: 'build' passed at 4d255ae1cd7a (0 paths changed since); 'test' passed at 4d255ae1cd7a (0 paths changed since).
- 2027-01-01T04:33:41Z gate e: landed.

## Carried after taking in

- 2027-01-01T01:27:58Z checks at dcae1de8dd95. No check was run there. Carried: 'build' passed at 3d226eab3651 in task 20270101-1219-reviewed's check step (4 paths changed since); 'test' passed at 3d226eab3651 in task 20270101-1219-reviewed's check step (4 paths changed since).
- 2027-01-01T03:57:26Z checks at 84b570e0e2dd. No check was run there. Carried: 'build' passed at 84b570e0e2dd (0 paths changed since); 'test' passed at 84b570e0e2dd (0 paths changed since).

## Carried after a task's merge

- 2026-12-31T11:52:20Z checks of task 20261231-2103-reviewed's merge at 9362759ce4d6. No check was run there. Carried: 'build' passed at 19cf84b24716 in task 20261231-2103-reviewed's check step (2 paths changed since); 'test' passed at 19cf84b24716 in task 20261231-2103-reviewed's check step (2 paths changed since).
- 2026-12-31T13:01:36Z checks of task 20261231-2350-reviewed's merge at 21505aac3230. No check was run there. Carried: 'build' passed at 631c0d60da86 in task 20261231-2350-reviewed's check step (2 paths changed since); 'test' passed at 631c0d60da86 in task 20261231-2350-reviewed's check step (2 paths changed since).
- 2027-01-01T01:27:53Z checks of task 20270101-1219-reviewed's merge at b5abdd4cbcd4. No check was run there. Carried: 'build' passed at 3d226eab3651 in task 20270101-1219-reviewed's check step (2 paths changed since); 'test' passed at 3d226eab3651 in task 20270101-1219-reviewed's check step (2 paths changed since).
- 2027-01-01T03:02:51Z checks of task 20270101-1232-reviewed's merge at edcc6fa0897b. No check was run there. Carried: 'build' passed at 2079879733c3 in task 20270101-1232-reviewed's check step (2 paths changed since); 'test' passed at 2079879733c3 in task 20270101-1232-reviewed's check step (2 paths changed since).

## Escalations

Nothing went above the plan's owner.

## Budget

5,989,933 of 7,187,730 weighted tokens used: 4,538,773 by its tasks, 1,451,160 by its owner's turns.
- Approved with 7,187,730 weighted tokens by cowtrix.

## Friction

- main conflicted with the plan's branch in docs/salon/manual/page.md, src/Salon.UI/Components/MarkdownText.cs.
- main conflicted with the plan's branch in docs/salon/concepts/SAL-CN-10-gate.md, docs/salon/manual/page.md, src/Salon.UI/Components/ApprovalSummaryView.razor, src/Salon.UI/World/WorldColumn.razor.
- main conflicted with the plan's branch in docs/salon/styles/layout.md.
- The advisory check 'process' timed out for the landing at gate e, which did not hold the gate.

By task, as each task's log shows it:

- SAL-TK-1237: refused 2, waited 1, review finding 1, compressed 1.
- SAL-TK-1243: refused 1, waited 1, review finding 1, compressed 1, said 1.
- SAL-TK-1246: review finding 1.
- SAL-TK-1255: review finding 1.
- SAL-TK-1257: refused 3, waited 1, review finding 1, compressed 1.
- SAL-TK-1269: none.

Said by agents, in their own words:

- SAL-TK-1243 implement attempt 2:
  > `test` passes without saying when a selected name matches no test. I selected `DeskTests`, a file name; its class is `DeskStandingTests`, so a failing tool-list test reached `check` and cost a second attempt. Listing the selected names that matched nothing would have spared it.
