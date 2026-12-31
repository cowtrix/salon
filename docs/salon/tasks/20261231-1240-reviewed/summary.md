---
task: 20261231-1240-reviewed
address: SAL-TK-1203
workflow: reviewed
steps: SAL-PL-115c
stopped: reviewed
started: 2026-12-31T01:40:05Z
ended: 2026-12-31T02:44:47Z
branch: sal/tk-1203
base: 78d6b4f277cc3e2c9a8e7efc06a36c5987932bf2
tokens: 510948
by-model: claude-opus-5-6=173483, claude-sonnet-5-6=163982
budget: 0
---

# Task 20261231-1240-reviewed

## Task

> The process now has one reader of conversation logs, `ConversationLogs`, behind `ConversationHost.Read`. `HeardConversations` is an older cache in front of it, made in four places, and is now a needless copy. Remove it without changing what anyone is told, or when.
>
> Start here
> - `src/Salon.Engine/ConversationLogs.cs`: the reader. `Follow` gives the same `Heard`, and so the same `ConversationState` object, where nothing was added. `BytesRead(folder)` is the pattern for a count for tests: by folder, since the reader is shared by the process and tests run side by side.
> - `src/Salon.Engine/HeardConversations.cs`: what goes. It calls `ConversationHost.Read` and throws as that does, so the callers' `catch` clauses stay as they are.
> - Its users:
>   - `src/Salon.Host/DeskFeed.cs`: three calls of `_heard.Read`.
>   - `src/Salon.Engine/PlanActivityReading.cs`: one call.
>   - `src/Salon.Engine/ForkHolds.cs`: the constructor parameter `heard`, used in the local function `Of`. `ForkHoldsFactory` in `src/Salon.Engine/Factories.cs` passes it, and so does `SimulatedForkHolds` in `tests/Salon.Engine.Tests/TestEngine.cs`.
>   - `src/Salon.Engine/OwnerNews.cs`: `Heard`, and `ConversationReads`, which adds `_heard.Folds` to its own count.
>
> The point to watch: `OwnerNews.TellRequests`
> - It loops over every approved plan, ended ones too, and calls `Heard` for each Specialist with an outcome there. With `HeardConversations` a repeated call cost only a look at the file's length and time. With the reader, each call opens the log and reads its first and last lines. Left as it is, a quiet round's reads would grow with the plans that have ended, which `server.md` says they do not.
> - Settled: one pass of `TellRequests` takes each Specialist's conversation once, and takes it again after it has told that Specialist something. Keep it in a local of the pass. Add no field and no new cache.
> - `PassSpecialistGaps` and the look at tasks outside plans also call `Heard`, in loops over Specialists and tasks, not over ended plans. They may call the reader directly.
>
> Tests
> - `tests/Salon.Host.Tests/OwnerNewsCountsTests.cs`:
>   - `A_quiet_round_costs_the_owners_news_the_same_with_few_and_many_ended_plans` must also fail if `TellRequests` looks once for each ended plan. A count of folds alone does not show that, because a look that finds nothing new folds nothing. So compare the number of looks too, for few and for many plans. Do not compare bytes: the lengths of the lines differ between the two worlds.
>   - `A_failed_step_costs_a_quiet_round_no_reading_and_no_append` has a row, "standing", in which the news looks at the Desk's unmoved conversation. `ConversationReads` must go on leaving out such a look, as it does today, so keep looks apart from it. What `_heard.Folds` gave it must still mean that a log was folded because something was added. Do not weaken an assertion to make it pass.
> - `tests/Salon.Engine.Tests/HeardConversationsTests.cs` goes with the class. Put what it holds into `tests/Salon.Engine.Tests/ConversationLogsTests.cs`: a second read of a quiet conversation folds nothing, and a line added is then seen. `A_look_after_another_writers_append_reads_the_new_line_and_only_the_first_and_last_lines_read` there is the shape to copy.
>
> The manual
> - `docs/salon/manual/server.md`, the item "A plan round's reads": change the sentence on what tells the owners. The text after it, that conversations read in a quiet round do not grow with the plans that have ended, must stay true. The words "in the same way" there refer to a log's length and write time, which is not how the reader tells.
> - `docs/salon/manual/server-memory.md`, "Which types count under each capability":
>   - The reader is `ConversationLogs`, a static class. Its private nested types `Followed` and `Kept` hold the state, in a `Heard`. Name them so that a person finds them in a heap dump, in the conversations row and in the two lines at the end of the section on where each build keeps the states.
>   - For an allocation whose nearest listed type is one of the three feeds: count it by what the method fills, following the feed table, and under "other" where that is not clear.
>   - `TaskListing` (`src/Salon.Engine/TaskListing.cs`) clears itself when its look closes. `TaskListing.WholeFolders`, which is already in the tasks row, outlives a look.
>   - Leave the commands and the empty tables of readings as they are.
>
> Done when nothing in `src` or `tests` names `HeardConversations`, and in the manual only the notes on the first build do.
>
> The step's line, as the user approved it: **Drop the copies of conversation states.** `HeardConversations` goes, and `DeskFeed`, `OwnerNews`, `PlanActivityReading` and `ForkHolds` take conversation states from `ConversationHost.Read`, so that the process holds one state for each conversation. `OwnerNewsCountsTests` still bounds what a quiet round of the plan runner reads. What `HeardConversationsTests` holds, that a quiet conversation is not folded again, is held by a test of the reader. The step updates the item "A plan round's reads" of `docs/salon/manual/server.md`, which says that what tells the repository's owners keeps each Specialist's conversation until the conversation's log moves: the passage says instead that what tells the owners takes each Specialist's conversation from the process's one reader, which reads only what was added to the log, whoever wrote it. The step also completes "Which types count under each capability" in `docs/salon/manual/server-memory.md`: the page names the type in `ConversationLogs.cs` that keeps the conversation states, says of `HeardConversations` in the row of `DeskFeed` that only the first build has it, says how an allocation counts where the nearest listed type on its stack is `DeskFeed`, `FolderTaskFeed` or `PlanRunner`, and says that `TaskListing`, which holds state only during a look, counts under tasks.
>
> This is step SAL-PL-115c of the plan in docs/salon/plans/SAL-PL-115-less-memory-conversations-and-workers.md.
>
> Your work may need a choice of the plan that you were not given here. Do not guess it: stop, and say which choice is missing.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-6 (high) | passed: I removed `HeardConversations`, and `DeskFeed`, `OwnerNews`, `PlanActivityReading` and `ForkHolds` now read through `ConversationHost.Read`. That completes `SAL-PL-115c`, which I ticked. The build passes, and so did the 262 first-tier tests in my selection.  **Quiet rounds** - `TellRequests` takes each Specialist's conversation once per pass, and takes it again after telling that Specialist something. - The quiet-round test now compares the number of looks for few and many ended plans. I put in a look for each ended plan to check it: the test failed, with 11 looks against 17, while folds and reads stayed equal. With the code restored, `OwnerNewsCountsTests` passes again. - `ConversationReads` still counts a look only where lines were folded.  **Outside the step's file list** I changed `src/Salon.Engine/ConversationLogs.cs` to add two counts by folder for the tests, `Looks` and `Folds`, alongside `BytesRead`. A count in the reader also catches a look that goes around `OwnerNews`.  **Manual** - `server.md` says that what tells the owners takes each Specialist's conversation from the one reader. - `server-memory.md` names the reader's types, says how to count an allocation under one of the three feeds, and lists `TaskListing` under tasks.  **One narrow timing change** Taking each conversation once per pass means `TellRequests` won't see a line another process adds to it later in the same pass, unless it has told that Specialist something since. If that line records the same outcome, it could be told twice. The old cache had a much shorter window for this. It follows from the once-per-pass rule the task settled, so I left it.  I did not run the process-tier tests, because nothing I changed starts git, salon or a server. The rest of the first tier is left to the workflow's checks. | 147005 | a0d9aa05 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-6 (high) | failed: - to fix: server-memory.md now places `Heard` in Salon.Core   In `docs/salon/manual/server-memory.md`, "Which types count under each capability", the change adds `Heard` to the column "Types of the data they keep" in the conversations row. The sentence under the table (line 82) was left as it was: "The data types are in `Salon.Core`, except `LandedPiece`, `SpecialistObservation` and `ObservedSpecialist`, which are in `Salon.Engine`." `Heard` is `internal sealed record Heard` in the namespace `Salon.Engine` (`src/Salon.Engine/ConversationLogs.cs:11`), so the page now says something false about the type this step was to make findable in a heap dump, where types are listed by namespace. Add `Heard` to the exceptions in that sentence. - follow-up: `Heard` sums every folder's folds twice for a test count   `OwnerNews.Heard` (`src/Salon.Engine/OwnerNews.cs:93-99`) calls `ConversationLogs.Folds(directory)` before and after each read, only to feed `ConversationReads`, which only tests use. Each call goes through the counts of every conversation the process has folded and compares paths, so each look in a running server costs a little more with every conversation on the machine. `HeardConversations` paid one increment, and only when it folded. The count also takes in a fold of the same log that another thread, such as the Desk's feed, makes between the two calls. Comparing the state given with the one last given would need a field, which the task ruled out for `TellRequests`; a lookup of the one folder's count in `ConversationLogs` would do without one. - follow-up: Desk looks still grow with ended plans whose failure stands   `PassPlans` (`src/Salon.Engine/OwnerNews.cs`, the call at line 952 and `Heard` passed to `_waits.Mends`) also looks at the Desk's conversation in a loop over approved plans, and an ended plan with an unmended failed step goes through it. The task's text names only `PassSpecialistGaps` and the tasks outside plans as the other callers. Each such look was a check of the file's length and time and now opens the log and reads its first and last lines. Such a plan already cost a read of its owner's conversation in each round, so this is no new kind of growth, and the quiet-round test has no such plan. One look at the Desk's conversation for each pass, taken again after a telling, would bound it as `TellRequests` now is. | 183810 |  |
| implement | 2 | claude-sonnet-5-6 (high) | passed: `HeardConversations` is gone. `DeskFeed`, `OwnerNews`, `PlanActivityReading` and `ForkHolds` now take conversation states from the process's one reader, which completes `SAL-PL-115c` (ticked). The build passes, and so did the 262 first-tier tests in my selection.  **What changed** - `TellRequests` takes each Specialist's conversation once per pass, and takes it again after telling that Specialist something. - The quiet-round test now compares the number of looks for few and many ended plans. Before the review I put in a look for each ended plan: the test failed, with 11 looks against 17. The test and the way looks are counted haven't changed since. - `HeardConversationsTests` is replaced by a test in `ConversationLogsTests`: a quiet conversation isn't folded again, and an added line is seen. - `server.md` says what tells the owners takes each Specialist's conversation from the one reader. - `server-memory.md` names the reader's types, says how to count an allocation under one of the three feeds, and lists `TaskListing` under tasks.  **From the review** - `server-memory.md` now says `Heard` is in `Salon.Engine`, not `Salon.Core`. - `OwnerNews` no longer adds up every conversation's fold count twice on each look. The reader now says whether that look folded anything, so a fold made by another thread isn't counted. - The Desk looks that grow with ended plans whose failed step still stands are left as they are, and listed as a follow-up in the report.  **Outside the step's file list** I changed `src/Salon.Engine/ConversationLogs.cs`. It now counts looks by folder for the tests, alongside `BytesRead`, and can say whether a look folded anything.  **One narrow timing change** `TellRequests` won't see a line another process adds to a Specialist's conversation later in the same pass, unless it has told that Specialist something since. If that line records the same outcome, it could be told twice. The old cache had a much shorter window for this. It follows from the once-per-pass rule the task settled, so I left it.  I did not run the process-tier tests, because nothing I changed starts git, salon or a server. The rest of the first tier is left to the workflow's checks. | 16977 | 632106f6 |
| check | 2 | driver | passed: checks passed | 0 |  |
| review | 2 | claude-opus-5-6 (high) | passed: - follow-up: Desk looks still grow with ended plans whose failure stands   Left open from the first review, and not a reason to hold the change. In `PassPlans` (`src/Salon.Engine/OwnerNews.cs:901` and `:951`) the Desk's conversation is looked at once through `_waits.Mends(plan, state.Into, Heard)`, and once more for each escalation that is with the Desk, for each ended plan with a failed step that is unmended. Each such look used to be a check of the file's length and time. It now opens the log and reads its first and last lines. The task names only `PassSpecialistGaps` and the tasks outside plans as the other callers, so the author was not told to bound this one. Such a plan already cost a read of its owner's conversation in each round (line 910), so growth with these plans is not new, but `server.md` says without exception that conversations read in a quiet round do not grow with the ended plans. The quiet-round test has no such plan. Taking the Desk's conversation once for each pass, and again after a telling, as `TellRequests` now does for Specialists, would bound the Desk's part. | 163156 |  |

## Texts that judged

- review attempt 2: role `32AC211DC710CBE4`, templates `2335C7A7A982841B`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 13,087 tests passed
- check attempt 2: `build` exited 0: passed
- check attempt 2: `test` exited 0: 13,087 tests passed

## Tool calls

- implement attempt 1: `read_file` 19, `search_files` 11, `delete` 1, `build` 1, `test` 7, `plan_step` 1
- review attempt 1: `read_file` 10, `search_files` 9, `test` 1
- implement attempt 2: `build` 1, `test` 1
- review attempt 2: `read_file` 7, `search_files` 7, `test` 2

## Loops

- review back to implement, iteration 1

## Friction

- waited: 29 min in all to start or for the machine's resources
- review finding: review attempt 2: passed with findings: "- follow-up: Desk looks still grow with ended plans whose failure stands   Left open from the first review, and not a reason to hold the change. In `PassPlans` (`src/Salon.Engine/OwnerNews.cs:901` and `:951`) the Desk's conversation is looked at once through `_waits.Mends(plan, state.Into, Heard)`, and once more for each escalation that is with the Desk, for each ended plan with a failed step that is unmended. Each such look used to be a check of the file's length and time. It now opens the log and reads its first and last lines. The task names only `PassSpecialistGaps` and the tasks outside plans as the other callers, so the author was not told to bound this one. Such a plan already cost a read of its owner's conversation in each round (line 910), so growth with these plans is not new, but `server.md` says without exception that conversations read in a quiet round do not grow with the ended plans. The quiet-round test has no such plan. Taking the Desk's conversation once for each pass, and again after a telling, as `TellRequests` now does for Specialists, would bound the Desk's part."

## Files reported changed

- `docs/salon/manual/server-memory.md`
- `docs/salon/manual/server.md`
- `src/Salon.Engine/ConversationLogs.cs`
- `src/Salon.Engine/Factories.cs`
- `src/Salon.Engine/ForkHolds.cs`
- `src/Salon.Engine/OwnerNews.cs`
- `src/Salon.Engine/PlanActivityReading.cs`
- `src/Salon.Host/DeskFeed.cs`
- `tests/Salon.Engine.Tests/ConversationLogsTests.cs`
- `tests/Salon.Engine.Tests/TestEngine.cs`
- `tests/Salon.Host.Tests/OwnerNewsCountsTests.cs`
