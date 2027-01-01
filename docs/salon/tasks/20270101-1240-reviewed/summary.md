---
task: 20270101-1240-reviewed
address: SAL-TK-1260
workflow: reviewed
steps: SAL-PL-111e
stopped: reviewed
started: 2027-01-01T01:40:53Z
ended: 2027-01-01T02:50:08Z
branch: sal/tk-1260
base: e95dbc12332af2fd07e2345b2cb3bb6f1c564cd4
tokens: 1432217
by-model: claude-opus-5-6=331313, claude-sonnet-5-6=769591
budget: 0
---

# Task 20270101-1240-reviewed

## Task

> This brief gives where to start and why, what is settled, and the traps. The list of files is a start and not a limit. All of it was read on the plan's branch; line numbers may be off by a few.
>
> ## What is settled
>
> - One kind of record, `SAL-FU-<n>`, holds every follow-up made from now on, whether it follows a task or a plan. A record is one file, and its marks are in that file.
> - Open `human` steps of landed plans are not turned into records. They keep their addresses and `salon plan done|fail|drop`, and the page lists them beside the records.
> - Only the person marks.
> - Later steps do these, so leave them out: telling the Desk of a failed record, `mends` taking a record's address, "Mended, try again" on a record and its build line (SAL-PL-111f); the agents' tool that leaves a follow-up (SAL-PL-111g); `follow-up` lines in a plan, and a landing that writes records (SAL-PL-111h). So nothing in the product creates a record yet. Still, the address, the writing and the reading of a record must be there as code that SAL-PL-111g and SAL-PL-111h can call, and that your tests create records with.
>
> ## The record and its marks
>
> - `src/Salon.Core/Addresses.cs`: the constants of the kinds; the new one goes there. `src/Salon.Engine/Catalogue.cs`, `Mint`: takes any two-letter kind already. `inUse` is the highest number known in use, and `claim` makes a repeated ask give the same number.
> - `src/Salon.Engine/PlanMarksDone.cs`: the pattern for the marks: `Mark`, `Fail`, `Drop`, `ByCommand`, `ByPage`, and refusals as `SalonSetupException` with nothing recorded. One difference: a plan's `Fail` writes only to the plan's log and makes no commit. A record's `fail` is a commit like the other two.
> - `src/Salon.Engine/PlanDocumentMoves.cs`: `Refusal` (on no branch, or something under way), `Uncommitted` (the text on disk is not the committed one), and `Move`, which makes a commit in a working copy and brings the branch up to it, by `FastForward` where landings are squashed. `Catalogue.MayCommitIn` also refuses a checkout that is on a task's or a plan's branch. `IRepository.CommitMainFile` (`src/Salon.SourceControl.Abstractions/ISourceControl.cs`) commits one file alone, but as it stands on disk: a change of the person's in that file must not go into a mark's commit, and a commit that fails must not leave the mark on disk.
> - `IRepository.Log` follows first parents and gives each commit's `Time`. A record arrives with the merge of its work, so the days count from the commit that brought it to the repository's branch, not from the earlier commit on a task's or a plan's branch. A later mark's commit must not start the days again.
> - `src/Salon.Core/SalonConfig.cs`, `Policy.BuiltInProtectedPaths`. Tests that name these paths: `tests/Salon.Core.Tests/JsonAndGlobTests.cs`, `tests/Salon.Core.Tests/AgentsFileTests.cs`, and `tests/Salon.Engine.Tests/DriverTests.cs` (`WriteDecision.OutsideScope`), which is the one to copy for an agent's change to the folder.
>
> ## The list and the page
>
> - `src/Salon.Core/FollowUps.cs`: `FollowUp` requires `Follows` ("a landed plan") and `Letter` (a step of it). A record has no letter and may follow a task. Widen the type and check every use of the two members.
> - `src/Salon.Core/WorldView.cs`: `Of` adds `FollowUpNode` for each `FollowUps.Of(plan)`, beneath `FollowUpsNodeId`. The records join there. `WorldView.Of` is called in `src/Salon.UI/TaskWorldFeed.cs`, `src/Salon.Mock/MockWorld.cs` and `src/Salon.Cli/StatusCommand.cs`. `src/Salon.Core/WaitRule.cs` `Counted` counts the nodes.
> - `src/Salon.UI/World/WorldColumn.razor`, `FollowUpSaid`: looks up what is followed as a plan, and gives the acts through `PlanCommands` with the step's letter. `src/Salon.UI/Components/Toolbar.razor` and `src/Salon.UI/Acts.cs` decide which of Complete step, Fail step and Drop step are offered, from the steps of a plan. A record needs the same acts without a plan.
> - `src/Salon.Host/PlanMoves.cs`: `MakeAsync` refuses an address that is not a plan's. `src/Salon.UI/IPlanMoves.cs`: a default body answers "refused" for a member left out. So a new move must also be written out in `PairedPlanMoves` of `src/Salon.Host/PairedPage.cs`, or a paired device is refused, and added to the list in `tests/Salon.Host.Tests/PairedPageTests.cs`.
> - `src/Salon.Mock/Scenes.cs`, scene `plan-waits-on-you`: the scene of SAL-PL-111b.
>
> ## The clock, the feed and the notices
>
> - `src/Salon.Host/FolderTaskFeed.cs`: a reading every 500 ms, with a `TimeProvider` in `_time`. Listeners hear only when something changed. A record that comes due changes no file, so the reading itself must see that the state has moved and report a change.
> - A reading of a quiet repository must stay cheap: `RepositoryPlans` there reads a plan again only when its log or its branch moves. Do the same for the records. `tests/Salon.Host.Tests/RoundCost.cs` measures this.
> - `Unread` there names what could not be read, so that `src/Salon.Host/PhoneNotices.cs` does not take a wait as ended and send it again later. Records that cannot be read must be named in the same way.
> - `PhoneNotices.cs`, `Waiting`: for a follow-up it uses `Follows` as a plan, the letter for the notice's name, and the plan as what the wait rests on. A record needs its own for all three. A failed follow-up sends no notice of its own today; keep that for records.
>
> ## The commands
>
> - `src/Salon.Cli/PlanCheck.cs`, `Done`, `Fail` and `Drop`: the pattern. `src/Salon.Cli/Program.cs`: the help text and the switch. `src/Salon.Cli/InsideStep.cs`: inside a task's step everything is refused that is not listed, so the three marks are refused by themselves; the list command may be listed only if it changes no record, and `Named` lists the commands of two words.
> - `src/Salon.Cli/StatusCommand.cs` shows failed follow-ups beneath their plan. Look at what a record that follows a task does there: what `salon status` counts as waiting and what it shows must agree.
>
> ## Tests
>
> - Besides `PlanMovesTests.cs` (`Refused` and `Done` are its helpers), `tests/Salon.Engine.Tests/PlanStepDropTests.cs` has a `Refused` helper that compares the head and the log before and after. Copy it for "a refused mark commits nothing".
> - `tests/Salon.Host.Tests/PhoneNoticeTests.cs` for the notices. Give the due date by moving the clock that the test passes in, with no file written between the two looks.
> - `tests/Salon.UI.Tests/FollowUpsDialogTests.cs`: `The_count_the_sidebar_shows_is_what_the_Desk_lists_as_waiting_on_you` only counts rows. Since a record joins those rows, add a test that a follow-up's row under the Desk's "Waiting on you" shows its address, its title and its state where it has one to show, such as "Mended, try again". A review of earlier work found this missing.
>
> ## Documents
>
> - `docs/salon/concepts/SAL-CN-21-follow-up.md` says that a follow-up is read from the plan and not recorded apart from it, and that "Not yet due" means coming after something undone. Both are now true only of a plan's steps.
> - In `AGENTS.md`, the line on what agents never write is the one that lists salon's own paths.
>
> ## Done when
>
> The marks work from the command, the page and a paired device on a record that follows a task and on one that follows a plan, and each fault the step names is caught by a test that fails without the change.
>
> The step's line, as the user approved it: **Follow-up records and commands.** A follow-up record is `docs/salon/follow-ups/SAL-FU-<n>.md`: a title, the task or plan it follows, the commits of the work, what to try or measure, how to tell good from bad, the days until due, and its marks with their notes. Salon's allocator (`src/Salon.Engine/Catalogue.cs`) gives the addresses of the new kind `FU`. `Policy.BuiltInProtectedPaths` (`src/Salon.Core/SalonConfig.cs`) gains the folder. `salon followup list|done|fail|drop <address>` reads and marks a record. Each mark is one commit on the repository's branch and is refused where `salon plan done` would be refused for that reason: no repository's branch checked out, a mark already there, `fail` or `drop` without a note, and `drop` with no standing failure. No agent gets a tool for a mark. The page's Complete step, Fail step and Drop step make the same marks on a record, also from a paired device. A record is not yet due until its days have passed since the commit that brought its work to the repository's branch, by the clock that the caller passes in. A follow-up not yet due is not counted and sends no phone notice. A follow-up that comes due is counted and notified without any file having changed. The records join the list of SAL-PL-111a, and the scene of SAL-PL-111b gains one not yet due. The step updates the follow-up concept, `SAL-CN-1-address.md` ("The shortcode", which lists the kinds of address), `docs/salon/manual/commands.md`, `docs/salon/manual/server.md` ("Notices when something waits" and the marks a paired device may make under "What the reach port does"), `docs/salon/manual/page.md` (the acts on a record) and the line of `AGENTS.md` on what agents never write. Tests copy `tests/Salon.Engine.Tests/PlanMovesTests.cs`. They catch a follow-up counted before its due date or not counted after, a mark lost on a restart, a refused mark that commits, and an agent's change to the folder that lands.
>
> This is step SAL-PL-111e of the plan in docs/salon/plans/SAL-PL-111-follow-ups-and-landed-plans.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-6 (high) | passed: SAL-PL-111e is built and ticked. The last build passed, and the full filtered run passed except two Host tests that count git calls. I fixed those, and all Host tests and the follow-up tests then passed.  - **Records:** `docs/salon/follow-ups/SAL-FU-<n>.md` is now a protected folder, with address minting, writing and reading code that SAL-PL-111g and SAL-PL-111h can call. Nothing in the product creates a record yet. - **Marks:** `salon followup list\|done\|fail\|drop` and the page's Complete step, Fail step and Drop step make the same one-commit mark. The page path also takes paired devices. - **Due date:** a record is counted, and sends a phone notice, only once its days have passed since its work reached the repository's branch. It comes due with no file changing. - **Scene and documents:** `plan-waits-on-you` now has one record that is due and one that is not. The concepts, the three manual pages and `AGENTS.md` are updated.  The notice for a due record uses the record's title as its name, because a record has no plan name to use.  Not verified: - Records were tested only on the simulated repository, not on real git. - No real phone or paired device was tried.  The follow-ups dialog test no longer shows an empty group being left out, because the scene now fills all three groups. | 661838 | 6173eeda |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-6 (high) | failed: - to fix: A cached arrival can keep the branch commit's date   Where: `src/Salon.Engine/FollowUpRecords.cs:64` (`ArrivedAt`), with the cache `_arrived` at `src/Salon.Host/FolderTaskFeed.cs:1400` and `:1426`.      The feed reads `_repository.Head()`, whatever branch is checked out. If it reads while a task's or plan's branch that holds the record is checked out, `_arrived` keeps that branch's commit and time. Once the repository's branch is checked out again and that work is merged, `IsAncestor(was.Commit, commit)` is true through the merge's second parent, so the old time is returned. The days then count from the branch commit, not from the merge that brought the record to the repository's branch, which the brief rules out. The record comes due early on the page and in the phone notice until the server restarts, while `salon followup list` and `salon status` start with no cache and give the right day.      Change: keep a cached arrival only when its commit is on the first-parent history of the head, or do not keep arrivals read on another branch. Add a test that reads on the branch with a cache, merges some days later, reads again with the same cache, and expects the merge's date.      Found by reading; I did not reproduce it. - to fix: `salon` help does not list the followup commands   Where: `UsageTemplate` in `src/Salon.Cli/Program.cs`.      The list of command forms goes up to `salon plan drop <step> --note <text>` (line 81) and has no `salon followup` line, so help never shows the acts, their address or that fail and drop need a note. Only one prose sentence was added. The sentence at line 116, `Inside a task's step, where SALON_STEP is set, only ... run`, also leaves out `followup list`, though `InsideStep.cs` opens it and `commands.md` says so.      Change: add the forms for `followup list [<address>]`, `done <address> [--note <text>]`, `fail <address> --note <text>` and `drop <address> --note <text>`, and name `followup list` in the line 116 sentence. - to fix: No test runs the page's real follow-up mark   Where: `PlanMoves.MarkFollowUpAsync`, `src/Salon.Host/PlanMoves.cs:116`.      The only test calls go to a fake `IPlanMoves` in `tests/Salon.UI.Tests/FollowUpsDialogTests.cs:218`; `PairedPageTests.cs:27` only lists the name. `FollowUpRecordTests` marks by command only. So a wrong repository, a wrong `by` or a lost note in the real move would pass every test. The brief asks for host tests in the manner of `PlanMovesTests.cs`, and for the marks to work from the page for a record that follows a task and one that follows a plan. The neighbour `DropStepAsync` has such a test in `PlanResultTests.cs`.      Change: add a host test that calls the real move for done, fail and drop, on a record that follows a task and one that follows a plan, and checks the commit, who marked it and the note, plus one refusal. - unverified: Follow-up marks in real git and on a paired phone   The process-tier tests were not part of my run, and no tool here drives a real repository or a paired device. To settle it: commit a record by hand in a real repository, run `salon followup fail`, `drop` and, on another record, `done`, and expect one commit for each on the repository's branch. Then press the same acts on a paired phone and expect the same. A notice should also reach the phone once when a record comes due with no file written. - follow-up: No test that an unreadable record keeps its wait   `FolderTaskFeed` names a follow-up record it cannot read in `Unread`, so that `PhoneNotices` does not end the wait and tell of it again. This reads right, but I found no test of it. A test that makes a due record unreadable and then readable again, and expects no second notice, would hold it. | 371880 |  |
| implement | 2 | claude-sonnet-5-6 (high) | passed: SAL-PL-111e is built and stays ticked, and the three faults the review found are fixed. The last build passed, and so did the tests I selected by name. I left the full run to the workflow's `check`.  **What the task built** - **Records:** `docs/salon/follow-ups/SAL-FU-<n>.md` is a protected folder, with code to mint addresses and to write and read records that SAL-PL-111g and SAL-PL-111h can call. Nothing in the product creates a record yet. - **Marks:** `salon followup list\|done\|fail\|drop` reads and marks records. The page's Complete step, Fail step and Drop step make the same one-commit mark, also from a paired device. - **Due date:** a record is counted, and sends a phone notice, only once its days have passed since its work reached the repository's branch. It comes due with no file changing. - **Scene and documents:** `plan-waits-on-you` has one record that is due and one that is not. The concepts, the three manual pages and `AGENTS.md` are updated.  **Fixed after review** - **Early due date:** the server could keep the work branch's commit date after the merge. A cached date is now reused only on the branch where it was found, and a new test covers reading before and after the merge. - **Help:** `salon` help now lists the four `followup` commands, and names `followup list` among those that run inside a task's step. - **Page marks:** new tests call the real page move for done, fail and drop, on records that follow a task and a plan, including a refused drop. - **Unreadable record:** a new test shows that a due record which becomes unreadable for a while is not notified twice.  **Things to know** - A due record's phone notice uses the record's title as its name, because a record has no plan name to use. - The follow-ups dialog test no longer shows an empty group being left out, because the scene now fills all three groups. - The page, notices and `salon followup list` read whatever commit is checked out. With a task's or plan's branch checked out, a record on it shows and counts its days from that branch. I left this as a follow-up.  **Not verified** - Records were tested only on the simulated repository, not on real git, and the process tier was not run. - No real phone or paired device was tried. The report says how to check both. | 107753 | ba9e254a |
| check | 2 | driver | passed: checks passed | 0 |  |
| review | 2 | claude-opus-5-6 (high) | passed: - unverified: Record marks in real git and on a paired phone   The records were tested only on the simulated repository. I ran no process-tier test, and no tool here drives real git or a paired device.      To settle it:   1. In a real repository, commit a record by hand at `docs/salon/follow-ups/<PREFIX>-FU-1.md`, in the form `SAL-CN-21` shows, with `Due after days: 0`. Run `salon followup fail <address> --note ...`, then `drop <address> --note ...`. On a second record run `done`. Expect `git log --first-parent` to show one new commit for each mark, and a clean `git status`.   2. Press the same acts on a paired phone. Expect the same commits.   3. Leave a record that comes due while the server runs and no file is written. Expect one notice on the phone. - follow-up: A huge number of days stops the whole feed's reading   `FollowUpRecord.Read` takes any whole number for `Due after days`. `FollowUps.Of` (`src/Salon.Core/FollowUps.cs`) then calls `at.AddDays(record.Days)`, which throws once the date passes the year 9999, at about 2.9 million days. In `RepositoryRecords.Refresh` (`src/Salon.Host/FolderTaskFeed.cs`) that call stands after the `try`, so the error leaves `FolderTaskFeed`'s reading. `ExecuteAsync` logs it and tries again, and it fails each time. The page then stops being refreshed for every repository, not only the one with the record. `salon status` and `salon followup list` would fail on it too.      Nothing in the product writes a record yet and agents cannot change the folder, so only a hand-written file can do this today. SAL-PL-111g lets an agent give the days. Before or in that step, have `FollowUpRecord.Read` answer null for days above a sensible limit, so that the record is named as unreadable, and have the tool refuse such a number. Found by reading; not reproduced. - follow-up: No test that `salon status` lists a due or failed record   `StatusCommand.Overview` adds the records that wait to "Waiting on you", from `feed.FollowUps`. By reading, it agrees with what the page counts: both go by `WaitsOnPerson`. The change adds no test of it, so dropping those lines would pass every test. One test with a due record, one not yet due and one failed would hold it. - follow-up: Records are read from whatever branch is checked out   The page, the notices, `salon status` and `salon followup list` read the commit the checkout is at. While a task's or a plan's branch is checked out, a record on it is shown, and its days count from that branch's commit, so it can come due and send a notice before its work is merged. Once the repository's branch is checked out again the date is right, which the new test holds. `commands.md` says that records are read from the checkout's commit. The author names this too. It could be settled by not counting a record while such a branch is checked out, as `FollowUpMarks.Mark` already refuses a mark there. | 290746 |  |

## Texts that judged

- review attempt 2: role `32AC211DC710CBE4`, templates `ACF917A978FD6256`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 13,795 tests passed
- check attempt 2: `build` exited 0: passed
- check attempt 2: `test` exited 0: 13,799 tests passed

## Tool calls

- implement attempt 1: `read_file` 106, `search_files` 102, `list_files` 2, `build` 12, `look` 4, `test` 5, `report` 1, `plan_step` 1, 2 refused
- review attempt 1: `read_file` 23, `build` 1, `search_files` 19, `test` 1, `look` 2
- implement attempt 2: `read_file` 8, `search_files` 12, `build` 3, `test` 3, 1 refused
- review attempt 2: `read_file` 22, `build` 1, `test` 2, `look` 3, `search_files` 12, 1 refused

## Session compressions

- implement attempt 1: 3
- review attempt 1: 1

## Loops

- review back to implement, iteration 1

## Friction

- refused: implement attempt 1: `read_file` refused once: "Give a path listed by list_files."
- compressed: implement attempt 1: session compressed 3 times; tokens before each: 176134, 166437, 168347
- refused: implement attempt 1: `edit_file` refused once: "Give text that occurs exactly once in this file."
- waited: 23 min in all to start or for the machine's resources
- refused: implement attempt 2: `edit_file` refused once: "Give text that occurs exactly once in this file."
- refused: review attempt 2: `read_file` refused once: "This file has 8 part(s). Give part from 1."
- review finding: review attempt 2: passed with findings: "- unverified: Record marks in real git and on a paired phone   The records were tested only on the simulated repository. I ran no process-tier test, and no tool here drives real git or a paired device.      To settle it:   1. In a real repository, commit a record by hand at `docs/salon/follow-ups/<PREFIX>-FU-1.md`, in the form `SAL-CN-21` shows, with `Due after days: 0`. Run `salon followup fail <address> --note ...`, then `drop <address> --note ...`. On a second record run `done`. Expect `git log --first-parent` to show one new commit for each mark, and a clean `git status`.   2. Press the same acts on a paired phone. Expect the same commits.   3. Leave a record that comes due while the server runs and no file is written. Expect one notice on the phone. - follow-up: A huge number of days stops the whole feed's reading   `FollowUpRecord.Read` takes any whole number for `Due after days`. `FollowUps.Of` (`src/Salon.Core/FollowUps.cs`) then calls `at.AddDays(record.Days)`, which throws once the date passes the year 9999, at about 2.9 million days. In `RepositoryRecords.Refresh` (`src/Salon.Host/FolderTaskFeed.cs`) that call stands after the `try`, so the error leaves `FolderTaskFeed`'s reading. `ExecuteAsync` logs it and tries again, and it fails each time. The page then stops being refreshed for every repository, not only the one with the record. `salon status` and `salon followup list` would fail on it too.      Nothing in the product writes a record yet and agents cannot change the folder, so only a hand-written file can do this today. SAL-PL-111g lets an agent give the days. Before or in that step, have `FollowUpRecord.Read` answer null for days above a sensible limit, so that the record is named as unreadable, and have the tool refuse such a number. Found by reading; not reproduced. - follow-up: No test that `salon status` lists a due or failed record   `StatusCommand.Overview` adds the records that wait to "Waiting on you", from `feed.FollowUps`. By reading, it agrees with what the page counts: both go by `WaitsOnPerson`. The change adds no test of it, so dropping those lines would pass every test. One test with a due record, one not yet due and one failed would hold it. - follow-up: Records are read from whatever branch is checked out   The page, the notices, `salon status` and `salon followup list` read the commit the checkout is at. While a task's or a plan's branch is checked out, a record on it is shown, and its days count from that branch's commit, so it can come due and send a notice before its work is merged. Once the repository's branch is checked out again the date is right, which the new test holds. `commands.md` says that records are read from the checkout's commit. The author names this too. It could be settled by not counting a record while such a branch is checked out, as `FollowUpMarks.Mark` already refuses a mark there."

## Files reported changed

- `AGENTS.md`
- `docs/salon/concepts/SAL-CN-1-address.md`
- `docs/salon/concepts/SAL-CN-21-follow-up.md`
- `docs/salon/manual/commands.md`
- `docs/salon/manual/page.md`
- `docs/salon/manual/server.md`
- `src/Salon.Cli/Composition.cs`
- `src/Salon.Cli/FollowUpCommand.cs`
- `src/Salon.Cli/InsideStep.cs`
- `src/Salon.Cli/Program.cs`
- `src/Salon.Cli/StatusCommand.cs`
- `src/Salon.Core/Addresses.cs`
- `src/Salon.Core/FollowUpRecord.cs`
- `src/Salon.Core/FollowUps.cs`
- `src/Salon.Core/SalonConfig.cs`
- `src/Salon.Core/WorldView.cs`
- `src/Salon.Engine/Catalogue.cs`
- `src/Salon.Engine/EngineServices.cs`
- `src/Salon.Engine/FollowUpRecords.cs`
- `src/Salon.Host/FolderTaskFeed.cs`
- `src/Salon.Host/HostApp.cs`
- `src/Salon.Host/PairedPage.cs`
- `src/Salon.Host/PhoneNotices.cs`
- `src/Salon.Host/PlanMoves.cs`
- `src/Salon.Mock/MockWorld.cs`
- `src/Salon.Mock/Scenes.cs`
- `src/Salon.UI/Components/FollowUpCommands.razor`
- `src/Salon.UI/IPlanMoves.cs`
- `src/Salon.UI/ITaskFeed.cs`
- `src/Salon.UI/TaskWorldFeed.cs`
- `src/Salon.UI/World/WorldColumn.razor`
- `tests/Salon.Engine.Tests/DriverTests.cs`
- `tests/Salon.Engine.Tests/FollowUpRecordTests.cs`
- `tests/Salon.Engine.Tests/PlanMovesTests.cs`
- `tests/Salon.Host.Tests/DeskTests.cs`
- `tests/Salon.Host.Tests/PairedPageTests.cs`
- `tests/Salon.Host.Tests/PhoneNoticeTests.cs`
- `tests/Salon.Host.Tests/PlanChangeChatTests.cs`
- `tests/Salon.Host.Tests/PlanChoiceChatTests.cs`
- `tests/Salon.Host.Tests/PlanOwnerHostTests.cs`
- `tests/Salon.Host.Tests/PlanRecheckAllTests.cs`
- `tests/Salon.Host.Tests/PlanResultTests.cs`
- `tests/Salon.UI.Tests/FollowUpsDialogTests.cs`
