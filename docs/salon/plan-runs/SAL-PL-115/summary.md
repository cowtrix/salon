---
plan: SAL-PL-115
outcome: landed
approved: 2026-12-30T23:36:47Z
ended: 2027-01-01T11:37:07Z
branch: sal/pl-115
into: main
base: 2bfc7589ad28021de97bc2021fc46e3553e88411
tokens: 2511918
budget: 3619170
---

# Plan SAL-PL-115

Landed: its last gate, g, landed in main. At that landing these waited on the person to be marked done: SAL-PL-115j.

## Steps

- **a** **Workers keep only a verdict's text.** `ClaudeStream.Assistant` decodes each text block once. A `ClaudeStream` made with `verdict: false` keeps none of the agent's text. A `ClaudeStream` made with `verdict: true` keeps a bounded buffer, as "The author's choices" of this plan describes, and `Verdict` gives exactly the text that `string.Join("\n\n", blocks).Trim()` cut to its last `WrittenTail` characters gives today. A test reads, through an internal member of `ClaudeStream`, that a stream with no verdict holds no characters after text blocks. Tests after `A_fail_verdict_fails_the_step_and_what_the_reviewer_wrote_is_left_for_the_author` in `tests/Salon.Providers.ClaudeCode.Tests/StreamAndCommandTests.cs` compare a failed verdict's text with the rule above, for more than 8,000 characters over several blocks, for more than 8,000 characters of trailing whitespace, for whitespace at block boundaries, and for a subagent's text between the agent's own.
  Size: small. SAL-TK-1191 (155,665 weighted tokens): merged.
- **b** **Read conversations by what was added.** A new reader in `src/Salon.Engine/ConversationLogs.cs`, beside `EventStore.ReadFrom` and shared by the process, keeps for each conversation folder the folded `ConversationState`, the offset after the last complete line, the highest number of a skipped passable line and the ids of drafts said. The reader reads only what follows the offset, and starts again from the beginning in the cases "The author's choices" of this plan names. `ConversationHost.Read`, and in `ConversationHost` also `Append`, `SayDrafted`, `RecordIf`, `HoldsDraft` and the reads of a turn, take their state from the reader. `ConversationHost.Read` gives the state folded from complete lines up to any bad line, as today. The reader is safe to call from several threads. An append, under `log.lock`, counts a last line without its newline as `ReadAll` and `HighestSkippedSeq` do today. An append that meets a line the reader cannot read goes on as `ReadAll` decides today. The reader counts the bytes it reads from each log, as `EventStore.LogsOpened` counts openings. Tests in `tests/Salon.Engine.Tests/` count those bytes, never time: one append costs the same with a short log and with a very long one, and a look after one append by another writer reads only the new line and the fixed checks. Further tests hold each rule: another writer appends between two events of a host, two writers at once get unique numbers, a number stays above a skipped passable line, a last line is cut short or lacks its newline, and a log is shortened or is replaced by a longer one. The writer standing for another process writes with `EventStore.Append`, past the reader. The step updates the passage of `docs/salon/manual/server.md` that says each Specialist's conversation is read at every refresh.
  Size: large. SAL-TK-1194 (299,858 weighted tokens): merged.
- **c** **Drop the copies of conversation states.** `HeardConversations` goes, and `DeskFeed`, `OwnerNews`, `PlanActivityReading` and `ForkHolds` take conversation states from `ConversationHost.Read`, so that the process holds one state for each conversation. `OwnerNewsCountsTests` still bounds what a quiet round of the plan runner reads. What `HeardConversationsTests` holds, that a quiet conversation is not folded again, is held by a test of the reader. The step updates the item "A plan round's reads" of `docs/salon/manual/server.md`, which says that what tells the repository's owners keeps each Specialist's conversation until the conversation's log moves: the passage says instead that what tells the owners takes each Specialist's conversation from the process's one reader, which reads only what was added to the log, whoever wrote it. The step also completes "Which types count under each capability" in `docs/salon/manual/server-memory.md`: the page names the type in `ConversationLogs.cs` that keeps the conversation states, says of `HeardConversations` in the row of `DeskFeed` that only the first build has it, says how an allocation counts where the nearest listed type on its stack is `DeskFeed`, `FolderTaskFeed` or `PlanRunner`, and says that `TaskListing`, which holds state only during a look, counts under tasks.
  Size: small. SAL-TK-1203 (510,948 weighted tokens): merged.
- **d** **A place for the server's figures.** A new page `docs/salon/manual/server-memory.md`, listed in the table of `docs/salon/README.md` beside `manual/worker-memory-baseline.md`, holds under "How to take a reading" the commands and notes of "The commands for the measurement" of this plan. Under "Readings" the page holds empty tables for a reading before the install, one ten minutes after start and one after some hours of ordinary use. Each reading has places for the date, the build's commit and version, the time since start, the allocation rate, the generation 2 size, the large object heap size, the committed size, private memory, and the live heap by type and by what holds it. Each reading also has a table by capability: tasks, plans, conversations, Specialists, page and other, with live bytes, the largest types, what holds them and what allocates. The page says which types and namespaces count under each capability, as the code names them. The page ends with places for the largest holder, the largest allocator and what the person chose. The page says that dumps and traces stay out of the repository.
  Size: small. SAL-TK-1195 (464,246 weighted tokens): merged.
- **e** **Leaner reads and workers land.** The person merges the worker mend, the reading of conversations by what was added, and the page that the server's figures go into.
  Landed 2026-12-31T11:05:41Z.
- **f** **Measure the installed server.** The person follows "How to take a reading" in `docs/salon/manual/server-memory.md`. The first reading is of the server as it runs, before the new build is installed. The person then installs, with `salon install`, a build that holds what `SAL-PL-115e` landed, and restarts the server. The second reading is taken ten minutes after that start, and the third after some hours of ordinary use. The person writes all three into the page under "Readings", with the build of each and the figures by capability, names the largest holder and the largest allocator, and commits the page to the repository's branch. Dumps and traces are not committed.
  Done, and by no task of the plan.
- **g** **The server's figures are read.** The person reads the three readings and answers what to do next.
  Landed 2027-01-01T11:37:07Z.
- **j** **Act on the choice.** The person writes what `SAL-PL-115h` chose into `docs/salon/manual/server-memory.md`. Where `SAL-PL-115h` chose to take up a holder or an allocator, the person asks salon for that work, and names in the request the readings on the page.
  Not done.

## Mends

- SAL-TK-1239: merged.

## Landings

- 2026-12-31T06:17:05Z gate e: checks at 7b82408a7b98. Carried, not run there: 'build' passed at 7b82408a7b98 (0 paths changed since); 'test' passed at 7b82408a7b98 (0 paths changed since).
- 2026-12-31T09:01:09Z gate e: approved by cowtrix.
- 2026-12-31T11:01:28Z gate e: checks at 5985de0e8d85. No check was run there. Carried: 'build' passed at 5985de0e8d85 (0 paths changed since); 'test' passed at 5985de0e8d85 (0 paths changed since).
- 2026-12-31T11:05:41Z gate e: landed.
- 2027-01-01T11:11:22Z gate g: checks at 63b8210720fe. No check was run there. Skipped: 'build' (nothing it reads changed); 'test' (nothing it reads changed); 'process' (nothing it reads changed).
- 2027-01-01T11:20:09Z gate g: choice h answered by cowtrix: "Propose a solution to the OwnerNews.Ended allocation. The task states are being addressed elsewhere."
- 2027-01-01T11:35:10Z gate g: approved by cowtrix.
- 2027-01-01T11:36:36Z gate g: checks at f0c22e6e39b9. No check was run there. Skipped: 'build' (nothing it reads changed); 'test' (nothing it reads changed); 'process' (nothing it reads changed).
- 2027-01-01T11:37:07Z gate g: landed.

## Carried or skipped after taking in

- 2027-01-01T11:11:16Z checks at 63b8210720fe. No check was run there. Skipped: 'build' (nothing it reads changed); 'test' (nothing it reads changed).
- 2027-01-01T11:36:05Z checks at f0c22e6e39b9. No check was run there. Skipped: 'build' (nothing it reads changed); 'test' (nothing it reads changed).

## Carried after a task's merge

- 2026-12-31T00:13:22Z checks of task 20261231-1053-reviewed's merge at 0697f0072411. No check was run there. Carried: 'build' passed at 4bc4edf9c870 in task 20261231-1053-reviewed's check step (2 paths changed since); 'test' passed at 4bc4edf9c870 in task 20261231-1053-reviewed's check step (2 paths changed since).
- 2026-12-31T02:44:58Z checks of task 20261231-1240-reviewed's merge at 36c3ee043cc1. No check was run there. Carried: 'build' passed at 632106f61d3e in task 20261231-1240-reviewed's check step (2 paths changed since); 'test' passed at 632106f61d3e in task 20261231-1240-reviewed's check step (2 paths changed since).
- 2026-12-31T10:49:51Z checks of task 20261231-2125-reviewed's merge at 5985de0e8d85. No check was run there. Carried: 'build' passed at ce974fea37a3 in task 20261231-2125-reviewed's check step (2 paths changed since); 'test' passed at ce974fea37a3 in task 20261231-2125-reviewed's check step (2 paths changed since).

## Changes

- 2026-12-31T00:18:56Z change 1 proposed: The review of the server's figures page (SAL-PL-115d) found gaps in how memory is sorted by capability. SAL-PL-115c, not yet started, would fill them, so that your readings can be sorted without guessing. No new step, budget or territory.
  - Changed c, which was: - [ ] [[c]] {after b; small} **Drop the copies of conversation states.** `HeardConversations` goes, and `DeskFeed`, `OwnerNews`, `PlanActivityReading` and `ForkHolds` take conversation states from `ConversationHost.Read`, so that the process holds one state for each conversation. `OwnerNewsCountsTests` still bounds what a quiet round of the plan runner reads. What `HeardConversationsTests` holds, that a quiet conversation is not folded again, is held by a test of the reader. The step updates the item "A plan round's reads" of `docs/salon/manual/server.md`, which says that what tells the repository's owners keeps each Specialist's conversation until the conversation's log moves: the passage says instead that what tells the owners takes each Specialist's conversation from the process's one reader, which reads only what was added to the log, whoever wrote it. - Files: `src/Salon.Engine/HeardConversations.cs`, `src/Salon.Engine/OwnerNews.cs`, `src/Salon.Engine/PlanActivityReading.cs`, `src/Salon.Engine/ForkHolds.cs`, `src/Salon.Engine/Factories.cs`, `src/Salon.Host/DeskFeed.cs`, `tests/Salon.Engine.Tests/**`, `tests/Salon.Host.Tests/**`, `docs/salon/manual/server.md` - Same file: in the source files and tests, this step changes only where these classes take a conversation's state from. The open steps of other plans that name these files do other work there, such as merge queues (`SAL-PL-105a`), sample draws (`SAL-PL-108d`), the Desk's offer of a press (`SAL-PL-103b`) and links on proposals (`SAL-PL-110a`). The other steps cover these files only by a folder. In `docs/salon/manual/server.md` this step changes only the item "A plan round's reads". Whichever lands second keeps the other's lines.
  - and would be: - [ ] [[c]] {after b, d; small} **Drop the copies of conversation states.** `HeardConversations` goes, and `DeskFeed`, `OwnerNews`, `PlanActivityReading` and `ForkHolds` take conversation states from `ConversationHost.Read`, so that the process holds one state for each conversation. `OwnerNewsCountsTests` still bounds what a quiet round of the plan runner reads. What `HeardConversationsTests` holds, that a quiet conversation is not folded again, is held by a test of the reader. The step updates the item "A plan round's reads" of `docs/salon/manual/server.md`, which says that what tells the repository's owners keeps each Specialist's conversation until the conversation's log moves: the passage says instead that what tells the owners takes each Specialist's conversation from the process's one reader, which reads only what was added to the log, whoever wrote it. The step also completes "Which types count under each capability" in `docs/salon/manual/server-memory.md`: the page names the type in `ConversationLogs.cs` that keeps the conversation states, says of `HeardConversations` in the row of `DeskFeed` that only the first build has it, says how an allocation counts where the nearest listed type on its stack is `DeskFeed`, `FolderTaskFeed` or `PlanRunner`, and says that `TaskListing`, which holds state only during a look, counts under tasks. - Files: `src/Salon.Engine/HeardConversations.cs`, `src/Salon.Engine/OwnerNews.cs`, `src/Salon.Engine/PlanActivityReading.cs`, `src/Salon.Engine/ForkHolds.cs`, `src/Salon.Engine/Factories.cs`, `src/Salon.Host/DeskFeed.cs`, `tests/Salon.Engine.Tests/**`, `tests/Salon.Host.Tests/**`, `docs/salon/manual/server.md`, `docs/salon/manual/server-memory.md` - Same file: in the source files and tests, this step changes only where these classes take a conversation's state from. The open steps of other plans that name these files do other work there, such as merge queues (`SAL-PL-105a`), sample draws (`SAL-PL-108d`), the Desk's offer of a press (`SAL-PL-103b`) and links on proposals (`SAL-PL-110a`). The other steps cover these files only by a folder. In `docs/salon/manual/server.md` this step changes only the item "A plan round's reads". In `docs/salon/manual/server-memory.md` it changes only the section on which types count, and the open steps of other plans cover that page only by a folder. Whichever lands second keeps the other's lines.
- 2026-12-31T01:37:54Z change 1: approved by cowtrix.

## Escalations

Nothing went above the plan's owner.

## Budget

2,511,918 of 3,619,170 weighted tokens used: 1,656,588 by its tasks, 855,330 by its owner's turns.
- Approved with 3,619,170 weighted tokens by cowtrix.

## Friction

- main conflicted with the plan's branch in src/Salon.Engine/ConversationHost.cs.

By task, as each task's log shows it:

- SAL-TK-1191: waited 1, review finding 1.
- SAL-TK-1194: waited 1, review finding 1.
- SAL-TK-1195: refused 2, review finding 1.
- SAL-TK-1203: waited 1, review finding 1.
- SAL-TK-1239: refused 1, waited 1.
