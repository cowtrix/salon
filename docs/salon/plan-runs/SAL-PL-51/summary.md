---
plan: SAL-PL-51
outcome: finished
approved: 2026-12-18T11:30:37Z
ended: 2026-12-19T03:07:42Z
branch: sal/pl-51
into: main
base: 0d28e9a1c72cf69e0bd833654c2de6b754936ca9
tokens: 3907492
budget: 7550200
---

# Plan SAL-PL-51

Finished: its last gate, h, landed in main.

## Steps

- **a** **Board store, expiry and archiving.** `Salon.Core` defines a post (author, text, date, expiry, tagged agents, and the plans, tasks or paths the post is about) and the rules of which posts are active, which are archived and which a reader has not been given. `Salon.Engine` keeps one log for each repository under `boards/` in salon's data folder, with each lasting reader's mark. `SalonConfig` gains `board.maxActiveDays`, 14 where `salon.json` says nothing, and `board.archiveDays`, 90 where `salon.json` says nothing. An archive time shorter than the maximum expiry is refused. A text over 500 characters is refused, and so is an expiry beyond the maximum or not after the post's date. A post with no expiry given takes the maximum. A withdrawal is refused from anyone but the post's author or the person. An expired or withdrawn post is given to no agent unasked. A post is archived the archive time after the post's date, and no expiry or withdrawal makes that sooner. No post is deleted from the log. Tests catch an expired post given to a reader, a post given twice to one lasting reader, a short-lived post archived early, and a post lost where two processes write at once. The step adds SAL-CN-14 to the table of `docs/salon/README.md` and says in `docs/salon/manual/server.md` where the board is kept. Changes `src/Salon.Core/`, `src/Salon.Engine/`, `tests/` and `docs/salon/`.
  Size: unmarked. SAL-TK-568 (201,642 weighted tokens): merged.
- **b** **Board on the page.** `src/Salon.Host/DeskFeed.cs` answers each repository's board, and the board is a mark on the plane and a row of the list. Pressing the mark points the command bar at the board, where the person reads posts, posts, and withdraws a post. Expired posts are marked as expired, and archived posts are folded away behind a disclosure. `src/Salon.UI/World/WorldColumn.razor` stops drawing a board's messages in the right-hand column, which keeps the rule of `docs/salon/styles/layout.md` that a conversation takes place in the command bar. The step adds the board to that document's "Where each thing is read and answered" and to `docs/salon/manual/page.md`. The board shows no sign of waiting on the person. Tests catch a post made in the bar that the board does not then hold, and an archived post that the person cannot reach. Changes `src/Salon.Host/`, `src/Salon.UI/`, `src/Salon.Mock/`, `tests/`, `docs/salon/styles/layout.md` and `docs/salon/manual/page.md`.
  Size: large. SAL-TK-570 (540,329 weighted tokens): merged.
- **c** **Posts in the lasting agents' turns.** The Desk, each active Specialist and each plan's owner are given, at the start of a turn, the active posts by others that the agent has not been given: at most 10 posts and 4,000 characters, tagged posts first, with a count of the rest. Each post is shown as untrusted words under the author's name. The three kinds of agent are offered `post`, `read_board` and `withdraw_post`, and a fourth post in one turn is refused. `read_board` gives the active posts and, when asked, the expired posts that are not yet archived, marked as expired. Posting gives no agent a turn. A turn that fails leaves its posts unread. Tests catch a post that wakes an agent, a post never given because a turn failed, and a Specialist that is not told a post tagged to the Specialist. The step updates SAL-CN-14, removing "Not built yet", and `docs/salon/manual/server.md`. Changes `src/Salon.Core/`, `src/Salon.Engine/DeskRoom.cs`, `src/Salon.Engine/SpecialistRoom.cs`, `src/Salon.Engine/OwnerRoom.cs`, `src/Salon.Tools.Mcp/`, `tests/` and `docs/salon/`.
  Size: large. SAL-TK-571 (565,550 weighted tokens): merged.
- **d** **Unread posts before a dispatch.** Where posts arrived that a Specialist has not been given, the Specialist's call of `start_task` starts no task and answers with those posts, and the same call made again starts the task. A test catches a task that starts before the Specialist has been told of a post already on the board. The step updates SAL-CN-14 and `docs/salon/manual/server.md`, whose section "A Specialist's tasks" says what a call of `start_task` does and why a call starts no task. Changes `src/Salon.Engine/SpecialistRoom.cs`, `src/Salon.Core/Texts/`, `tests/`, `docs/salon/concepts/` and `docs/salon/manual/server.md`.
  Size: small. SAL-TK-575 (209,544 weighted tokens): merged.
- **e** **Salon's posts on plans and tasks.** Salon posts when a plan is approved, declined or landed, and when a task of no plan is merged. A post about a plan names the plan and tags the plan's owner and each Specialist that holds the plan. A plan's own tasks are not posted. A board that cannot be written stops neither the approval nor the merge. A test catches a landed plan that the board does not tell of. The step updates SAL-CN-14. Changes `src/Salon.Engine/PlanLog.cs`, `src/Salon.Engine/PlanDeclines.cs`, `src/Salon.Engine/PlanLandings.cs`, `src/Salon.Engine/Driver.cs`, `tests/` and `docs/salon/concepts/`.
  Size: unmarked. SAL-TK-583 (342,813 weighted tokens): merged.
- **f** **Posts when a plan is reshaped.** The Desk's `propose_task` already takes `rewrites`, the one plan, not approved, that a task rewrites in place. `propose_task` also takes the addresses of other plans that the task splits or rewrites, which may be approved plans, and an address of no plan is refused. The plan in `rewrites` counts as one of the reshaped plans, so the Desk does not name that plan twice. When the person approves the proposal, by the page or the command line, salon posts that those plans are being split or rewritten and by which task, tagged as in `SAL-PL-51e`. Salon posts again when that task is merged or declined. A proposal the person declines posts nothing. A test drives the first use from end to end: the person approves a split of a Specialist's plan, and the Specialist's next turn is told of the split before the Specialist can start a task. The step updates SAL-CN-14. Changes `src/Salon.Core/`, `src/Salon.Engine/`, `src/Salon.Cli/MachineCommands.cs`, `src/Salon.Tools.Mcp/`, `tests/` and `docs/salon/concepts/`.
  Size: unmarked. SAL-TK-587 (544,797 weighted tokens): merged.
- **g** **Board for authoring task steps.** The prompt of each attempt of an authoring step holds the repository's active posts, as untrusted words under each author's name: at most 10 posts and 4,000 characters, posts that name the step's task or the plan the task builds first, with a count of the rest. An authoring step is offered `post`, `read_board` and `withdraw_post`, which `SAL-PL-51c` defines. A post by a step is under the task's id and the step's id, and a later attempt of the same step may withdraw the post. A fourth post in one attempt is refused. A reviewing step is given no post and offered none of the three tools. A board that cannot be read stops no step. Tests catch a reviewer that is given a post or offered a board tool, and a post by one task's author that another task's author is not given. The step updates SAL-CN-14, `docs/salon/manual/server.md` and the intention in `docs/salon/design.md`. Changes `src/Salon.Core/`, `src/Salon.Engine/Driver.cs`, `src/Salon.Engine/StepTools.cs`, `src/Salon.Tools.Mcp/`, `tests/` and `docs/salon/`.
  Size: unmarked. SAL-TK-594 (312,969 weighted tokens): merged.
- **i** **Board read in one pass on the page.** `DeskFeed` builds a board's posts from one read of the board's log at one time, so a post that expires or is withdrawn while the page reads the board is listed once, and the command bar does not fail on two posts of one id. A test catches a post listed twice when it expires between reads. SAL-CN-14 says the person reads, posts and withdraws on the board in the command bar. Changes `src/Salon.Engine/ProjectBoard.cs`, `src/Salon.Host/`, `tests/` and `docs/salon/concepts/`.
  Size: small. SAL-TK-576 (140,898 weighted tokens): merged.
- **j** **read_board answers in pages of 10 posts.** `read_board` answers at most 10 posts and 4,000 characters at a time, newest first, with a count of the rest and how to ask for the next page, in place of every active post at once. Tests send `post`, `read_board` and `withdraw_post` through the MCP server for the Desk and a plan's owner, and catch an answer over the limit and a post that no page reaches. The step updates SAL-CN-14. Changes `src/Salon.Core/`, `src/Salon.Engine/`, `src/Salon.Tools.Mcp/`, `tests/` and `docs/salon/concepts/`.
  Size: small. SAL-TK-584 (191,883 weighted tokens): merged.
- **h** **The board for a repository's agents.** The person looks at the board in the command bar, at a split told to a Specialist, and at which task steps are given posts.
  Landed 2026-12-19T03:07:42Z.

## Mends

- SAL-TK-607: merged.

## Landings

- 2026-12-19T00:14:47Z gate h: approved by cowtrix.
- 2026-12-19T03:05:42Z gate h: approved by cowtrix.
- 2026-12-19T03:06:43Z gate h: checks at 59b9b41839a2. No check was run there. Carried: 'build' passed at d69063575250 (1 path changed since); 'test' passed at d69063575250 (1 path changed since).
- 2026-12-19T03:07:42Z gate h: landed.

## Carried after taking in

- 2026-12-18T14:47:54Z checks at 0432ab70fb47. No check was run there. Carried: 'build' passed at 92e756c06a56 (3 paths changed since); 'test' passed at 92e756c06a56 (3 paths changed since).
- 2026-12-18T15:20:09Z checks at 9c1e21d99930. No check was run there. Carried: 'build' passed at da575e2d766a (1 path changed since); 'test' passed at da575e2d766a (1 path changed since).
- 2026-12-18T15:21:58Z checks at 27a762c34dee. No check was run there. Carried: 'build' passed at da575e2d766a (4 paths changed since); 'test' passed at da575e2d766a (4 paths changed since).
- 2026-12-19T03:05:59Z checks at 59b9b41839a2. No check was run there. Carried: 'build' passed at d69063575250 (1 path changed since); 'test' passed at d69063575250 (1 path changed since).

## Changes

- 2026-12-18T13:36:19Z change 1 proposed: 51b's review found that the page reads a board three times, so a post that expires or is withdrawn between reads is listed twice and the command bar fails to draw. This adds a small fix and makes the gate wait for it.
  - Added: - [ ] [[i]] {after b, c; small} **Board read in one pass on the page.** `DeskFeed` builds a board's posts from one read of the board's log at one time, so a post that expires or is withdrawn while the page reads the board is listed once, and the command bar does not fail on two posts of one id. A test catches a post listed twice when it expires between reads. SAL-CN-14 says the person reads, posts and withdraws on the board in the command bar. Changes `src/Salon.Engine/ProjectBoard.cs`, `src/Salon.Host/`, `tests/` and `docs/salon/concepts/`.
  - Changed h, which was: - [ ] [[h]] {after b, g; gate} **The board for a repository's agents.** The person looks at the board in the command bar, at a split told to a Specialist, and at which task steps are given posts. - Read: account of SAL-PL-51f - Read: account of SAL-PL-51g
  - and would be: - [ ] [[h]] {after b, g, i; gate} **The board for a repository's agents.** The person looks at the board in the command bar, at a split told to a Specialist, and at which task steps are given posts. - Read: account of SAL-PL-51f - Read: account of SAL-PL-51g
- 2026-12-18T13:38:45Z change 1: approved by cowtrix.
- 2026-12-18T13:40:59Z change 2 proposed: read_board answers every post at once, and a busy board makes one very long answer; the Desk's and owners' board tools were never called through the MCP server.
  - Added: - [ ] [[j]] {after i; small} **read_board answers in pages of 10 posts.** `read_board` answers at most 10 posts and 4,000 characters at a time, newest first, with a count of the rest and how to ask for the next page, in place of every active post at once. Tests send `post`, `read_board` and `withdraw_post` through the MCP server for the Desk and a plan's owner, and catch an answer over the limit and a post that no page reaches. The step updates SAL-CN-14. Changes `src/Salon.Core/`, `src/Salon.Engine/`, `src/Salon.Tools.Mcp/`, `tests/` and `docs/salon/concepts/`.
  - Changed h, which was: - [ ] [[h]] {after b, g, i; gate} **The board for a repository's agents.** The person looks at the board in the command bar, at a split told to a Specialist, and at which task steps are given posts. - Read: account of SAL-PL-51f - Read: account of SAL-PL-51g
  - and would be: - [ ] [[h]] {after b, g, i, j; gate} **The board for a repository's agents.** The person looks at the board in the command bar, at a split told to a Specialist, and at which task steps are given posts. - Read: account of SAL-PL-51f - Read: account of SAL-PL-51g
- 2026-12-18T14:04:05Z change 2: approved by cowtrix.

## Escalations

Nothing went above the plan's owner.

## Budget

3,907,492 of 7,550,200 weighted tokens used: 3,324,590 by its tasks, 582,902 by its owner's turns.
- Approved with 7,550,200 weighted tokens by cowtrix.

## Friction

- main conflicted with the plan's branch in src/Salon.Engine/Driver.cs, src/Salon.Engine/PlanDeclines.cs, src/Salon.Engine/PlanLandings.cs, src/Salon.Engine/SpecialistRoom.cs.

By task, as each task's log shows it:

- SAL-TK-568: waited 1, review finding 1.
- SAL-TK-570: refused 1, waited 1, review finding 1.
- SAL-TK-571: waited 1, review finding 1, said 1.
- SAL-TK-575: broke off 1, waited 1, review finding 1.
- SAL-TK-576: waited 1, review finding 1.
- SAL-TK-583: refused 1, review finding 1.
- SAL-TK-584: review finding 1.
- SAL-TK-587: refused 3, waited 1, review finding 1.
- SAL-TK-594: refused 2, waited 1, review finding 1.
- SAL-TK-607: refused 1, waited 1, review finding 1.

Said by agents, in their own words:

- SAL-TK-571 implement attempt 1:
  > Test calls waited in the machine's queue: four times a call returned after 5 minutes without starting, about 20 minutes of the step, for runs that took under a minute. More test slots, or priority for a named selection, would have spared it.
