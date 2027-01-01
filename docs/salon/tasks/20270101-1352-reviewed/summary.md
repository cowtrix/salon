---
task: 20270101-1352-reviewed
address: SAL-TK-1266
workflow: reviewed
steps: SAL-PL-111f
stopped: reviewed
started: 2027-01-01T02:52:48Z
ended: 2027-01-01T03:26:54Z
branch: sal/tk-1266
base: e560f27fd45bff9414f5638ba1a2f96751de6527
tokens: 1247915
by-model: claude-opus-5-6=358470, claude-sonnet-5-6=530975
budget: 0
---

# Task 20270101-1352-reviewed

## Task

> ## What is there now
>
> There are two kinds of follow-up. One is an open `human` step of a landed plan; its failures and mends are `StepFailed` and `StepMended` events in the plan's log. The other is a record, `docs/salon/follow-ups/SAL-FU-<n>.md`, whose marks are in its file, each a commit on the repository's branch. Steps already have all that this step asks for. Records have none of it, and have no plan log to hang it on. Both become a `FollowUp` (`src/Salon.Core/FollowUps.cs`).
>
> What a failed step does today is the behaviour to match. Read these first:
>
> - `docs/salon/manual/server.md`, "The Desk": the items from "A `human` step the person failed is told to the Desk" to the one on the build line.
> - `src/Salon.Engine/OwnerNews.cs`: `Pass`, `PassPlans`, `RecordMends`. It tells the Desk, holds the failure back while a mend is open, records a merged mend once, and passes the matter to the person. It walks plans, so a record needs a part of its own beside `PassPlans`, run through `Apart` like the others.
> - `src/Salon.Engine/ProposalWaits.cs`: `Mend`, `Mends`, `MendLogs`, `MendOf`. `MendOf` finds the plan with `Addresses.ParseStep`, so it never matches a record's address.
> - `src/Salon.Engine/DeskRoom.cs`: `Propose` with `mends`, `Mending` (what is refused), and `pass_up`, which accepts only a plan's address and a stroke as `about`.
> - `src/Salon.Core/Escalations.cs`: `FailureKey`, `FailureText`, `FailureDeskText`, `DeskKey`, `Wakes`.
> - `docs/salon/concepts/SAL-CN-21-follow-up.md`, "A record" and "Where it stands".
>
> Code of records:
>
> - `src/Salon.Core/FollowUpRecord.cs`: the file's format and its reading.
> - `src/Salon.Engine/FollowUpRecords.cs`: `Read`, and `FollowUpMarks.Mark`, which makes the commit and refuses where it cannot.
> - `src/Salon.Cli/FollowUpCommand.cs`: `salon followup list`.
> - `src/Salon.Host/FolderTaskFeed.cs`: `RepositoryRecords`. The mends of a plan are read near `waits?.Mends`.
> - `src/Salon.UI/World/WorldColumn.razor`: `RecordSaid`. `src/Salon.UI/Components/PlanCommands.razor` draws a step's mend and build line.
>
> ## Settled
>
> - Salon writes the mend into the record's file, as an entry among the marks that names the task and the commit, committed on the repository's branch as a mark is. Salon alone writes it. No command, page act or agent tool makes one, and only the person marks a record done, failed or dropped.
> - A mend belongs to one failure. A record is failed while its latest failure has no mend. Once mended it is ready at once, whatever its days say, and may be done, failed again, or dropped where a mended step may be dropped. Its days do not start again.
> - "Merged" means merged into the repository's branch, the one the record is read from. A task merged into another branch mends nothing.
> - A failed record waits on the person from the failure on, also during the Desk's turn and while a mend is proposed or under way, as a failed step of a landed plan does. It is counted once and sends one notice: telling the Desk must not add a second wait for the same failure.
> - `mends` with a record's address is refused where it is refused for a step: no standing failure, together with `builds`, `rewrites` or `reshapes`, a workflow that writes nothing, and another mend of it still open.
>
> ## Where it can go wrong
>
> - `FollowUpRecord.Ended` is the first mark whose kind is not `Failed`, so a mend read as a mark would end the record. `FollowUps.Of` makes a `StepFailure` of every mark and sets no `Mend`. `Failing` is true after any failure. An entry that `Read` cannot parse leaves the whole record unread.
> - A record's `FollowUp.Letter` is null and its `StepFailure.Letter` is empty, so `Escalations.FailureKey` gives two records the same key. What the Desk is told under must hold the record's address and the failure. A failure's `Seq` is its place among the marks, so the first is 0: nothing may read 0 as "no failure".
> - `FollowUpMarks.Mark` refuses when a salon branch is checked out, a merge is under way, the file has an uncommitted change, or the branch moved. Salon meets the same states when it records a mend, with nobody there to try again. It must try at a later look, and write the mend once however many looks or processes see the merge. If the person has ended the record, or failed it again, in the meantime, the mend must not be written onto that.
> - Records are read from the checkout's commit, whichever branch that is. While a salon branch is checked out, do not tell the Desk of a failure found there and record no mend.
> - The Desk is told of each failure once, also across a restart.
> - `RepositoryRecords.Refresh` reports a change only when a record's text, arrival or state differs. A mend task that starts or ends, and a build line that changes, leave all three the same and still have to reach the page.
> - `BuildWork.With` and `Of` take their work from a plan's steps (`HumanSteps.Work`). A record's work is its `Commits` and the commit of the mend of its latest failure. Share the judging (`LandedWork.Judge`) and its silences: nothing is said where there are no commits, one is not in the repository, the build's commit is unknown, or git fails. Say it where a step would have it, when the record waits on the person to be tried, and not for one not yet due. Use the words of `BuildHolding.Said`.
> - The column finds the mend task from the record's failure and the Desk's proposal, not from a plan's node, because the plan may no longer be on the plane.
> - The preview and the page's view of a proposal name what it mends (`src/Salon.Cli/ProposalText.cs`, `src/Salon.Host/DeskFeed.cs`, `src/Salon.UI/World/Widgets/ProposalView.razor`). Check that a record's address reads right there and that no caller parses it as a step.
>
> Steps' behaviour does not change. The tests of `StepMendTests` must still pass as they are.
>
> ## Texts
>
> `src/Salon.Core/Texts/desk.md` has one passage on `mends`; extend it rather than adding a second. In `SAL-CN-21-follow-up.md` the sentence on "Mended, try again" speaks of steps only, and the example file needs the mend's entry. `docs/salon/manual/commands.md` describes `salon followup list`, which now says the build line, the mend and "Mended, try again".
>
> ## Tests
>
> Copy `tests/Salon.Engine.Tests/StepMendTests.cs` for the Desk's turn, the proposal, its decision and the merge. Take the record from `Recorded` in `tests/Salon.Engine.Tests/FollowUpRecordTests.cs`, and copy `tests/Salon.Engine.Tests/BuildWorkTests.cs` for the build line. Beside the three faults that the step names, cover:
>
> - two failed records, each told to the Desk once, and a mend of one that leaves the other failed;
> - a mend merged while the checkout refuses a commit, recorded once at a later look;
> - a mend merged into another branch, and one whose proposal is declined: the record stays failed;
> - a record failed again after its mend: the Desk is told with the earlier notes, and the old mend does not hold or mend it;
> - a mended record whose days have not passed: it is ready and has kept every note;
> - a record written before this step, read as it was.
>
> ## Done when
>
> With a record failed by the person, the Desk gets a turn that names the record and the notes, and its proposal with `mends` is accepted. The record's column shows the mend task while it runs. After the merge the file names the task and the commit, and the page and `salon followup list` say "Mended, try again" and whether the build holds the work.
>
> The step's line, as the user approved it: **Failed records reach the Desk.** A standing failure of a record is told to the repository's Desk and waits on the person, as a failed `human` step does in `DeskRoom` (`src/Salon.Engine/DeskRoom.cs`). The Desk may propose a task that mends the failure, giving the record's address as the `mends` of `propose_task`, and the description of `mends` in `src/Salon.Tools.Mcp/McpToolServer.cs` says that `mends` takes a record's address as well as a step's. The failure is mended once that task is merged into the repository's branch. The record then names the task and commit, is ready again and says "Mended, try again", and keeps every note. A new failure after a mend is told to the Desk with the earlier notes. The follow-up's column shows the mend task while the task runs, also where the plan that the record follows has left the plane. The build line of `src/Salon.Engine/BuildWork.cs` is said of a record, from the record's commits and its mend, on the page and in `salon followup list`. The step updates `SAL-CN-3-escalation.md`, the follow-up concept, `desk.md`, "The Desk" in `docs/salon/manual/server.md`, and in `docs/salon/manual/page.md` what the manual says of a failed step, a Desk's proposal to mend one, a mended step, the build line and dropping a failed step. Tests copy `tests/Salon.Engine.Tests/StepMendTests.cs`. They catch a failure the Desk is never told of, a mend that leaves the follow-up failed, and a build said to hold work that it does not hold.
>
> This is step SAL-PL-111f of the plan in docs/salon/plans/SAL-PL-111-follow-ups-and-landed-plans.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-6 (high) | passed: `SAL-PL-111f` is built and ticked: a failed follow-up record now reaches the Desk, and a merged mend is written into the record. The build passes, and the selected tests passed in Core, UI, Engine and Host.  **What works now** - The Desk is told of each failure once, including after a restart, and can propose a mend with `mends` set to the record's address. - After the merge into the repository's branch, salon commits the task and commit into the record's file. The record reads "Mended, try again" and keeps its notes. If the checkout refuses the commit, salon tries again at a later look. - The record's column shows the failure notes, the mend, the Desk's line, the open mend task and the build line. - `salon followup list` shows the mend and the build line, and `salon status` says "Mended, try again". - The tool description, `desk.md`, both concepts and the three manual pages are updated. - The new tests are in `tests/Salon.Engine.Tests/RecordMendTests.cs`, and `StepMendTests` passes unchanged.  **Worth knowing** - A salon build from before this step cannot read a record that has a mend. - A mend that can't be committed is retried without telling anyone, and the record stays failed until it succeeds.  **Not verified** - I looked at a mended record on the page, but not at a running mend task or the Desk's line. No test draws them either; the new tests only check the data the page gets. - Process, slow, live and flaky tests were not run.  For the picture I temporarily edited `src/Salon.Mock/Scenes.cs`, which is outside the plan's file list, and then reverted it. | 487670 | d627af78 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-6 (high) | failed: - to fix: No proof that a record's column shows its running mend   The task's "Done when" asks that the record's column shows the mend task while it runs. Nothing proves it. `RecordMendTests` (line 151) checks only the feed's data (`followUp.Mending == "m"`, `Line`), not the page, and no test in `tests/Salon.UI.Tests` draws a failed or mended record. The author looked only at a mended record, through a temporary edit of `src/Salon.Mock/Scenes.cs`, and says that the running mend and the Desk's line were not seen. No scene shows a failed record, so I could not see it with `look` either.      The markup in `RecordSaid` of `src/Salon.UI/World/WorldColumn.razor` (about lines 837-869) reads as correct; what is missing is the proof, which was within reach: `tests/**` is in the step's files.      Add a UI test that selects a record's node, as `FollowUpsDialogTests` and `PlanColumnTests` (line 255) do, and checks:   1. Failed with `Mending` set to a task in the world: `Mends 1` with that task, the failure's note, and the `Desk: ...` line.   2. Mended: `Mended, try again`, the task's address, the commit, and the earlier notes.   3. The build line, both where the build holds the commits and where it does not.   A picture of the running state from `look` would do for point 1, but a test also keeps it. - follow-up: Two record-mend cases are handled but have no test   Both read as right in the code:   - A merged mend is not recorded while a salon branch or a detached head is checked out (`PassRecords` in `src/Salon.Engine/OwnerNews.cs`). The tests check only that nothing is told then.   - An unmerged mend of an earlier failure, after the record has failed again, still blocks a new mend (`MendingRecord` in `src/Salon.Engine/DeskRoom.cs`). - follow-up: A mend that can never be recorded is told to nobody   `PassRecords` in `src/Salon.Engine/OwnerNews.cs` swallows a refusal to record a merged mend and tries again at each later look. That is what the task settles, but if the refusal never goes away the record stays failed and no one is told why. - unverified: Process, slow, live and flaky tiers were not run   Neither the author nor I ran them. Salon's check ran 13,806 tests, which passed. Run the project's full test command with every tier and expect no failure in the tests of follow-ups, the Desk and `propose_task`. | 403958 |  |
| implement | 2 | claude-sonnet-5-6 (high) | passed: `SAL-PL-111f` is built and ticked, and the gap the review found is closed. A failed follow-up record now reaches the Desk, and a merged mend is written into the record. The build passes, and so do the follow-up, Desk and proposal tests I selected, run with every tier.  **What works now** - The Desk is told of each failure once, including after a restart, and can propose a mend by giving the record's address as `mends`. - After the merge into the repository's branch, salon commits the task and commit into the record's file. The record then reads "Mended, try again" and keeps its notes. If the checkout refuses the commit, salon tries again at a later look. - The record's column shows the failure notes, the mend, the Desk's line, the running mend task and the build line. - `salon followup list` shows the mend and the build line, and `salon status` says "Mended, try again". - The tool description, `desk.md`, both concepts and the three manual pages are updated.  **Tests** - `tests/Salon.Engine.Tests/RecordMendTests.cs` covers the Desk, the mend and the build line, and `StepMendTests` passes unchanged. - `tests/Salon.UI.Tests/FollowUpColumnTests.cs` is new. It draws a record's column with a running mend and the Desk's line, then mended, then with each of the two build lines. - I also added tests for the review's two untested cases: no mend is written while a salon branch or no branch is checked out, and an open mend of an earlier failure still refuses another.  **Worth knowing** - A salon build from before this step cannot read a record that has a mend. - A mend that can't be committed is retried without telling anyone. If the cause never goes away, the record stays failed and no one is told why.  **Not verified** - I have not run the whole test suite with every tier, only the selected tests. - I have not looked at the running mend task or the Desk's line in a browser; the new column tests check what is drawn, not how it looks. | 43305 | f8503d55 |
| check | 2 | driver | passed: checks passed | 0 |  |
| review | 2 | claude-opus-5-6 (high) | passed: - follow-up: A missing short commit is asked of git on every look   `BuildWork.Whole` in `src/Salon.Engine/BuildWork.cs` keeps an abbreviated commit only once it resolves. `RepositoryRecords.Refresh` in `src/Salon.Host/FolderTaskFeed.cs` calls it at every look, every 500 ms. So while a record that is ready names a short commit that is not in the repository, an installed server starts git about twice a second for as long as the record stays open. What the page says is still right: no build line. A miss could be kept until the repository's refs change, as `_stamp` already tells. - follow-up: A mend that can never be recorded is told to nobody   `PassRecords` in `src/Salon.Engine/OwnerNews.cs` swallows a refusal to commit a merged mend and tries again at each later look, which is what the task settled. Where the cause never goes away, the record stays failed and nobody is told why. `MendingRecord` in `src/Salon.Engine/DeskRoom.cs` meanwhile refuses another mend, saying that the merged proposal "is still open". - unverified: The running mend was not seen in a browser   No scene of `src/Salon.Mock/Scenes.cs` has a failed or mended record, so `look` cannot show the Mends section, the Desk's line or "Mended, try again" on a record. `FollowUpColumnTests` checks what the column draws in each of these states, not how it looks. To see it, mark a record failed on a real server and approve the Desk's mend: the column should show the note, the Desk's line and the task under Mends 1. - unverified: Most process, slow, live and flaky tests were not run   I ran eight selected classes with every tier, among them RecordMendTests, StepMendTests, FollowUpRecordTests, BuildWorkTests and FollowUpColumnTests, and all passed. The rest of those tiers was not run. Run `dotnet test -m:1 --filter "Tier=process"` before an install, and expect no failure in the tests of follow-ups, the Desk and `propose_task`. | 312982 |  |

## Texts that judged

- review attempt 2: role `32AC211DC710CBE4`, templates `ACF917A978FD6256`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 13,806 tests passed
- check attempt 2: `build` exited 0: passed
- check attempt 2: `test` exited 0: 13,812 tests passed

## Tool calls

- implement attempt 1: `read_file` 64, `search_files` 72, `build` 4, `test` 2, `look` 1, `plan_step` 1, 2 refused
- review attempt 1: `read_file` 22, `build` 1, `search_files` 32, `test` 1, `look` 1, 1 refused
- implement attempt 2: `search_files` 3, `read_file` 4, `build` 1, `test` 3
- review attempt 2: `read_file` 20, `build` 1, `search_files` 15, `test` 2, `look` 1, `list_files` 1

## Session compressions

- implement attempt 1: 2
- review attempt 1: 1

## Loops

- review back to implement, iteration 1

## Friction

- refused: implement attempt 1: `read_file` refused 2 times: "No match for after in this file."
- compressed: implement attempt 1: session compressed 2 times; tokens before each: 174225, 169830
- refused: review attempt 1: `read_file` refused once: "This file has 7 part(s). Give part from 1."
- review finding: review attempt 2: passed with findings: "- follow-up: A missing short commit is asked of git on every look   `BuildWork.Whole` in `src/Salon.Engine/BuildWork.cs` keeps an abbreviated commit only once it resolves. `RepositoryRecords.Refresh` in `src/Salon.Host/FolderTaskFeed.cs` calls it at every look, every 500 ms. So while a record that is ready names a short commit that is not in the repository, an installed server starts git about twice a second for as long as the record stays open. What the page says is still right: no build line. A miss could be kept until the repository's refs change, as `_stamp` already tells. - follow-up: A mend that can never be recorded is told to nobody   `PassRecords` in `src/Salon.Engine/OwnerNews.cs` swallows a refusal to commit a merged mend and tries again at each later look, which is what the task settled. Where the cause never goes away, the record stays failed and nobody is told why. `MendingRecord` in `src/Salon.Engine/DeskRoom.cs` meanwhile refuses another mend, saying that the merged proposal "is still open". - unverified: The running mend was not seen in a browser   No scene of `src/Salon.Mock/Scenes.cs` has a failed or mended record, so `look` cannot show the Mends section, the Desk's line or "Mended, try again" on a record. `FollowUpColumnTests` checks what the column draws in each of these states, not how it looks. To see it, mark a record failed on a real server and approve the Desk's mend: the column should show the note, the Desk's line and the task under Mends 1. - unverified: Most process, slow, live and flaky tests were not run   I ran eight selected classes with every tier, among them RecordMendTests, StepMendTests, FollowUpRecordTests, BuildWorkTests and FollowUpColumnTests, and all passed. The rest of those tiers was not run. Run `dotnet test -m:1 --filter "Tier=process"` before an install, and expect no failure in the tests of follow-ups, the Desk and `propose_task`."

## Files reported changed

- `docs/salon/concepts/SAL-CN-21-follow-up.md`
- `docs/salon/concepts/SAL-CN-3-escalation.md`
- `docs/salon/manual/commands.md`
- `docs/salon/manual/page.md`
- `docs/salon/manual/server.md`
- `src/Salon.Cli/Composition.cs`
- `src/Salon.Cli/FollowUpCommand.cs`
- `src/Salon.Cli/Program.cs`
- `src/Salon.Cli/StatusCommand.cs`
- `src/Salon.Core/Escalations.cs`
- `src/Salon.Core/FollowUpRecord.cs`
- `src/Salon.Core/FollowUps.cs`
- `src/Salon.Core/Texts/desk.md`
- `src/Salon.Engine/BuildWork.cs`
- `src/Salon.Engine/DeskRoom.cs`
- `src/Salon.Engine/Factories.cs`
- `src/Salon.Engine/FollowUpRecords.cs`
- `src/Salon.Engine/OwnerNews.cs`
- `src/Salon.Engine/ProposalWaits.cs`
- `src/Salon.Host/FolderTaskFeed.cs`
- `src/Salon.Mock/Scenes.cs`
- `src/Salon.Tools.Mcp/McpToolServer.cs`
- `src/Salon.UI/World/WorldColumn.razor`
- `tests/Salon.Engine.Tests/RecordMendTests.cs`
- `tests/Salon.UI.Tests/FollowUpColumnTests.cs`
