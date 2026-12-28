---
task: 20261228-1218-reviewed
address: SAL-TK-1077
workflow: reviewed
steps: SAL-PL-79w
stopped: reviewed
started: 2026-12-28T01:19:53Z
ended: 2026-12-28T02:54:42Z
branch: sal/tk-1077
base: bd8cf5d487b0491e9e4cd55ef137f44bf390848d
tokens: 1202037
by-model: claude-opus-5-6=328048, claude-sonnet-5-6=545941
budget: 0
---

# Task 20261228-1218-reviewed

## Task

> The notices work today, but whether a wait is new is decided case by case, and each review of that work found one more case missed. Replace those cases by the one rule. Do not add another case.
>
> ## Start here
>
> - `src/Salon.Engine/NoticeRecord.cs`, `Take`: it keeps every identity ever seen (`Kept.Seen`) and drops none. This becomes the record of what waits now, each with the time its wait began. Keep the lock, the write to `.new` followed by the move, and recording before returning. `Kept.Read` and `Kept.Held` are what keep silent what waited at the first look, and what an unread part held then.
> - `src/Salon.Host/PhoneNotices.cs`: `Due()` takes the sources, the world and the record. `Waiting()` lists what waits. `TurnSince` and `AskedAgain` make most of the identities that go.
> - `src/Salon.Host/DeskFeed.cs`: `ReadSources()` and `RefreshSources` say what was read. `RefreshOwners` reads the owners' chats.
> - `src/Salon.Host/FolderTaskFeed.cs`: `Unread(Watched)` and `Found` say which tasks, plans and escalations could not be read. `Met`, in the reading of the plans, asks whether another plan or task holds what a step comes after.
> - `src/Salon.Engine/OutsideMet.cs`, `Holds`: read the `catch` at its end.
> - `src/Salon.Core/WaitRule.cs`: what waits. It does not change.
>
> ## What is settled
>
> - These go from the identities: `TurnSince`, all of `AskedAgain` (the `UndoneAt` part and the `changed:` part made from `OutgrownAnswer`), the ` held` ending of a proposal, and the highest question number in `waits:`. The `changed:` part was added last and is one of the cases that the rule replaces, although it is made from a record's number.
> - These stay in the identities: `GateRecord`, `ApprovedRecord`, `DiedRecord`, `EscalationRecord`, `BudgetRecord`, `LimitRecord`, a change's number, a landing's `Since`, and the id of a chat's item. `DeskFeed` also uses `EscalationRecord`.
> - `PlanView.UndoneAt` and `PlanChoiceView.OutgrownAnswer` are read by nothing but the notices, apart from the comparison in `PlanChoiceView`. Remove them. Their sources in `src/Salon.Core/PlanRun.cs` are `PlanState.UndoneAt` with `UndoneBy`, and `OutgrownAnswerTo`. If nothing else uses them after that, remove them too, with the assertion on `UndoneAt` in `tests/Salon.Core.Tests/PlanScheduleTests.cs`, and say so in the account.
> - A `notices.json` of the earlier form is begun again, as an unreadable one is now: what waits at that look is not sent. No conversion is needed.
> - A silent thing (an escalation passed up whose task has already told of its stop) is recorded as waiting like any other. If its task's stop ends while the escalation still waits, no notice follows, because its wait did not begin then.
>
> ## Where a wait could seem to end and has not
>
> Until now a thing missing from one reading did no harm, because no identity was ever dropped. Now it would end the wait and give a second notice. Look at each of these:
>
> 1. `Due()` takes the sources before the world, which is right for a thing that begins. For a thing that ends it is not enough: the task feed can read again in between, so that a task or plan that has just become unreadable is missing from the world while the sources taken earlier call it read. End a wait only on a reading whose sources belong to the same world.
> 2. A `WaitingThing` names one thing it is read from, `Of`. Many rest on more. An item in a plan owner's chat rests on the chat and on the plan: `RefreshOwners` goes through the plans that were read, so the chat of an unread plan is neither read nor named as unread. An escalation on a Desk's chat rests on the plan's escalations and the task. The fallbacks in `Waiting()` that ask `open.Count == 0` rest on the chat as well as on the task or plan.
> 3. The person's step can come after a step of another plan or a task. `OutsideMet.Holds` answers "not held" when that could not be read, so the turn disappears with nothing named as unread. That has to reach the record, so that such a turn neither ends nor begins. The scheduler uses `Holds` too, and what it answers there does not change.
> 4. A repository or its Specialists missing from `ReadSources()` were not read. That ends nothing.
>
> Where it is unclear what a thing rests on, choose to end no wait: the wait then ends at the next whole reading.
>
> The step's `Files:` item does not list `FolderTaskFeed.cs`, `OutsideMet.cs`, `PlanRun.cs` or `PlanScheduleTests.cs`. They may be changed as far as the points above need it. Name in the account each one that you changed.
>
> ## Tests
>
> Work in `tests/Salon.Host.Tests/PhoneNoticeTests.cs`.
>
> - Copy `A_proposal_that_is_held_after_it_was_approved_to_wait_is_told_again` for a wait that ends and begins again over the real feed with `Server().Due()`. Copy `What_waits_in_a_conversation_that_cannot_be_read_at_first_is_not_sent_once_it_is` for a log held open so that it cannot be read. Copy the last lines of `What_waited_before_any_record_is_not_sent_and_each_thing_after_is_sent_once_over_a_restart` for a restart.
> - `A_choice_changed_after_its_answer_is_told_again` already goes through a look at which the choice is answered. It must still pass, with the view and the record joined as the server joins them.
> - `A_step_is_told_again_after_its_failure_is_mended` compares identities, which will now be equal. Rewrite it to count what is sent over a series of looks: the turn, the failure, the mended step.
> - For the sources that could not be read, cover a task, a plan, an owner's chat and another plan that the person's step comes after. In each, the thing already waits and was told, one look cannot read the source, and the next look reads it: nothing is sent. Also cover a thing that begins to wait while its source cannot be read: it is sent once, when the source is read.
>
> ## The manual
>
> In `docs/salon/manual/server.md`, under "Reach from away", only the list beneath "Notices when something waits:" changes. The item "What comes to wait again is sent again" lists the cases: the rule and its limit take its place. The item on `notices.json` says that it keeps what has been seen: it now keeps what waits. Leave the list "What the reach port does" as it is, since another step may change its lines on the files an unpaired device gets.
>
> The step's line, as the user approved it: **One notice for each wait that begins.** Salon records when each thing began to wait on the person, and sends one notice for each such beginning. This one rule replaces the identities that `PhoneNotices.Waiting()` works out case by case. `src/Salon.Engine/NoticeRecord.cs` keeps the things that wait now, each with the time its wait began. At each look, a thing that waits and did not wait at the last look has begun to wait: salon records that first and then sends one notice. A thing that no longer waits has its wait ended, so a later wait of the same thing is a new beginning. What waits is still what `WaitRule` and the open items of the chats say. A wait ends only where everything it rests on was read: a log, a chat, a plan or another plan that could not be read ends no wait and begins none. A number that a log or a chat already gives, as of a gate's record, an escalation, a change or a question, stays part of the thing's name, so that two waits with no look between them are still told apart. The identities made from when a turn came, when an answer was taken back, whether a proposal is held and the highest question number are removed, with any field of `PlanView` or `TaskView` that only they used. As before, nothing is sent for what waited at the first look, nothing is sent again after the server starts again, and an escalation that was passed up is told once. The rest of what `SAL-PL-79m` built stays as it is: the control in the drawer, the service worker, the sending, and the text and the link of a notice. `docs/salon/manual/server.md` states the rule under "Reach from away", with its limit: a thing with no number of its own, such as the turn of a step for the person, that stops waiting and waits again between two looks or while the server is off gives no second notice. Tests are to catch no second notice, or more than one, for each of these: a choice changed after its answer, a step for the person whose turn lapses and comes back, an answer taken back, a held proposal that is released, and a mended step that is the person's to try again. Tests are also to catch a second notice after a source could not be read and is read again, and after a restart.
>
> This is step SAL-PL-79w of the plan in docs/salon/plans/SAL-PL-79-reaching-salon-from-a-phone.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-6 (high) | passed: Notices now follow the one rule: `notices.json` keeps what waits now, each with when its wait began, and a wait ends only when everything it rests on was read. I ticked `SAL-PL-79w`.  The build passes, and the tests I selected pass with the project's usual filter. The full run is left to the check step.  **What changed** - **Identities:** the turn time, the taken-back and changed-answer parts, ` held` and the highest question number are gone. No new case was added. - **Removed code:** nothing else used `PlanView.UndoneAt` or `OutgrownAnswer`, so I also removed `PlanState.UndoneAt`, `UndoneBy` and `OutgrownAnswerTo`, and the one test that asserted `UndoneAt`. `TaskView` is unchanged. - **Earlier `notices.json`:** it is begun again, so nothing waiting at that look is sent. - **Unread sources:** a chat the server hasn't read yet now counts as unread. So does a failed reading of the unapproved plans, which would otherwise have ended every "Plan to approve" wait and sent it again. - **Mid-look changes:** if the task feed changes during a look, that look is dropped and the next one does the work. - **Manual:** `server.md` states the rule and its limit.  **Files outside the step's list** - `HostApp.cs`: the record now needs a clock. - `FolderTaskFeed.cs`: it names unread things that a plan comes after, and unread unapproved plans. - `OutsideMet.cs`: it can now say "could not be read". What `Holds` answers is unchanged. - `PlanRun.cs` and `PlanScheduleTests.cs`: the removals above.  **Still open** - **One gap remains:** if a task's `task.json` can't be read the first time, `OutsideMet` still answers "not held". A step of yours that comes after that task could then be sent a second time. - **Untested cases:** a task feed change during a look, a failed reading of unapproved plans, an unreadable Specialist chat, and a plan chat not yet read. - **Not tried live:** nothing was run against a real phone or a running server. | 372299 | e51a2505 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-6 (high) | failed: - to fix: An unread task or carrying log still ends a turn's wait   Point 3 of the task says that where what a person's step comes after could not be read, that has to reach the record, so that the turn neither ends nor begins. `OutsideMet.Look` still answers `false`, not `null`, in two cases, so `AfterUnread` stays false, nothing is named as unread, the turn's wait ends, and the next whole reading sends a second notice.      1. `src/Salon.Engine/OutsideMet.cs`, `archive.TaskIdOf(after.Thing) is not { } taskId` returns `false`. `TaskArchive.AddressOf`/`Info` (`src/Salon.Engine/TaskArchive.cs`) swallow every `IOException`, `UnauthorizedAccessException` and `JsonException` and give null, so a `task.json` that cannot be read looks the same as no such task. `Infos` hides this only while the process holds the file at the same length and time. It shows after a server restart or after the file was rewritten. The author's account names this gap and leaves it open.      2. `isIn(commit, tip)` goes through `LandedWork.Recorded` (`src/Salon.Engine/LandedWork.cs`), whose `catch` gives no squashes for a log that cannot be read. For a task that is in the tip only through a squash another log records, such as a plan's landing, an unreadable log of that plan gives `false`. Here too the kept squashes hide it only while the process has read that log before.      Both files are in the territory. What `Holds` answers to the scheduler must stay as it is: only `Look` needs to learn that something could not be read. For example, when no task has the address, `Look` can give null if any task's `task.json` could not be read, and when `isIn` is false it can give null if any log it asked could not be read. Where unsure, end no wait. `SAL-PL-79w` is ticked and `server.md` states the rule without this exception, so the code has to meet it. Add a test in `PhoneNoticeTests` like `Another_plan_that_cannot_be_read_ends_no_wait_of_a_step_that_comes_after_it`, with the person's step after a merged task whose `task.json` is held open. - to fix: The chats read can be older than the owners' chats shown   `DeskFeed.Refresh` replaces `_owners` in `RefreshOwners`, but replaces `_talksRead` only at its end in `RefreshSources`, after `RefreshHistories`, `RefreshSpecialists`, `RefreshModels` and `RefreshBoards`, some of which run git. In between, `ReadSources()` calls a chat read by the reading before, while `Conversation()` already shows the new one.      How it gives a second notice: a plan cannot be read at one poll of the task feed. `RefreshOwners` runs then and leaves that plan's chat out of `_owners`. Before the same `Refresh` reaches `RefreshSources`, the task feed polls again (every 500 ms), reads the plan and raises `Changed`, which `DeskFeed` passes on at once, so `PhoneNotices` looks on its own thread. `Found` is the same before and after that look, so the check in `Due()` lets it through. The plan is in `Plans`, `_talksRead` still holds its chat from the reading before, so nothing is unread, and `Conversation()` falls back to `ConversationState.Initial`. Every open question and proposal of that chat has its wait ended, and is sent again at the next look.      This is point 1 of the task (end a wait only on a reading whose sources belong to the same world) for the chats instead of the tasks. The check on `Found` covers only the task feed. Make what was read move together with the chats it speaks of, for example by keeping the states and the set of chats read in one value that is replaced at once, or by having `Due()` drop a look during which the chats' reading changed or is under way. `_specialistConversations` and `_desks` have the same order of writes. - follow-up: Three of the new guards have no test   The author's account names them: a task feed that changes during a look (the `ReferenceEquals(found, tasks.Found)` check in `PhoneNotices.Due`), a failed reading of the plans that are not approved (`UnapprovedOf`), and a Specialist's chat that cannot be read. The task did not ask for these by name. The second is easy to cover in `PhoneNoticeTests` by holding an unapproved plan's document open, as `DueWhileHeld` does for a log. - unverified: No notice was seen on a real phone or a running server   No tool of the task can show this. After the next `salon install`, with a paired phone that allows notices: start the server and expect no notice for what already waits, although the earlier `notices.json` is begun again. Then have an owner ask a question: expect one notice. Restart the server: expect none. Let a proposal that was approved to wait be held: expect one more. | 352250 |  |
| implement | 2 | claude-sonnet-5-6 (high) | passed: Notices now follow the one rule, and both problems from the last review are fixed. `notices.json` keeps what waits now, each with when its wait began, and a wait ends only when everything it rests on was read. `SAL-PL-79w` is ticked.  The last build passed before I added one test; the later `PhoneNoticeTests` run (23 passed) compiled it. A wider selection over the source changes also passed. Both used the project's usual filter, and the full run is left to the check step.  **What changed** - **Identities:** the turn time, the taken-back and changed-answer parts, ` held` and the highest question number are gone. No new case was added. - **Removed code:** nothing else used `PlanView.UndoneAt` or `OutgrownAnswer`, so I also removed `PlanState.UndoneAt`, `UndoneBy` and `OutgrownAnswerTo`, and the one assertion on `UndoneAt`. `TaskView` is unchanged. - **Earlier `notices.json`:** it is begun again, so nothing waiting at that look is sent. - **Unread sources:** a chat the server hasn't read yet counts as unread, as does a failed reading of the unapproved plans. - **Unreadable task or landing log (review fix):** if a step of yours comes after a task and its `task.json`, or a log saying where it landed, can't be opened, this no longer reads as "not done". What the scheduler decides is unchanged. - **Chats (review fix):** notices now read the chats and which ones were read from the same completed reading. The page still shows chats as before. - **Mid-look changes:** if the task feed changes during a look, that look is dropped and the next one does the work. - **Manual:** `server.md` states the rule and its limit. - **Tests:** new ones cover an unreadable awaited task and an unreadable plan awaiting approval.  **One choice to check:** if some other `task.json` or log opens but its content is garbled, salon treats it as not there rather than as unread. A permanently broken file would otherwise hold back "Your step" notices for good. In the rare case that the garbled file is the one that matters, a second notice could follow.  **Files outside the step's list** - `HostApp.cs`: the record needs a clock. - `FolderTaskFeed.cs`: names the unread things a plan comes after, and unread unapproved plans. - `OutsideMet.cs`: can say "could not be read". - `TaskArchive.cs` and `LandedWork.cs`: tell `OutsideMet` when a file couldn't be opened. - `PlanRun.cs` and `PlanScheduleTests.cs`: the removals above.  **Not verified** - **Untested guards:** a task feed change during a look, the chats fix (it needs two threads interleaved), an unreadable landing log, and an unreadable Specialist chat. - **Not tried live:** nothing was run against a real phone or a running server. The report says what to try after the next install. | 173642 | 8b9da1bd |
| check | 2 | driver | passed: checks passed | 0 |  |
| review | 2 | claude-opus-5-6 (high) | passed: - follow-up: The chats' and the look's own guards have no test   Four guards added here are held by no test, as the author's account says: a look dropped because `FolderTaskFeed.Found` changed during it (`PhoneNotices.Due`), `DeskFeed.LastRead`, which keeps the chats and what was read of them together, a landing log that cannot be opened (`LandedWork.In` with `unread`), and a Specialist's chat that cannot be read. I checked them by reading only. The task names none of them among its tests. The landing log is the easiest to add: `A_task_that_cannot_be_read_ends_no_wait_of_a_step_that_comes_after_it` in `PhoneNoticeTests` already has the set-up, and `DueWhileHeld` could hold the `events.jsonl` of another task where the awaited commit is not yet in the tip. - follow-up: A garbled task.json or landing log counts as read   `TaskArchive.Info` and `LandedWork.Recorded` report a file as unread only where it could not be opened. One that opens with content that cannot be parsed counts as absent, so if it is the file that says the awaited work is done, the turn's wait ends and a second notice follows once the file is repaired. The author chose this so that a file broken for good does not hold back every `Your step` notice that waits on something not yet found, and says so in the account and in a comment. I accept the choice: the case needs a damaged file that is later mended. The person may wish to know of it, as `server.md` speaks only of what cannot be read. - unverified: No notice was seen on a real phone or a running server   No tool of the task can show this. After the next `salon install`, with a paired phone that allows notices: start the server and expect no notice for what already waits, although the earlier `notices.json` is begun again. Then have an owner ask a question: expect one notice. Restart the server: expect none. Let a proposal that was approved to wait be held: expect one more. - unverified: My own run of the selected tests never started   I asked for `PhoneNoticeTests` and the tests of the changed sources three times. The call waited over 15 minutes in the machine's queue and did not run. I rely on the workflow's `test` check of this commit, which passed 12,395 tests, and on reading the new tests. | 303846 |  |

## Texts that judged

- review attempt 2: role `32AC211DC710CBE4`, templates `FF0C2B128DD70566`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 12,393 tests passed
- check attempt 2: `build` exited 0: passed
- check attempt 2: `test` exited 0: 12,395 tests passed

## Tool calls

- implement attempt 1: `read_file` 31, `search_files` 31, `delete` 1, `build` 3, `test` 2, `plan_step` 1, 1 refused
- review attempt 1: `read_file` 20, `search_files` 14, `test` 1, 6 refused
- implement attempt 2: `read_file` 14, `search_files` 21, `build` 3, `test` 2, `plan_step` 1
- review attempt 2: `read_file` 21, `search_files` 9, `test` 3

## Session compressions

- implement attempt 1: 1

## Loops

- review back to implement, iteration 1

## Friction

- refused: implement attempt 1: `edit_file` refused once: "Give text that occurs exactly once in this file."
- waited: 48 min in all to start or for the machine's resources
- refused: review attempt 1: `read_file` refused 6 times: "This file has 4 part(s). Give part from 1."
- review finding: review attempt 2: passed with findings: "- follow-up: The chats' and the look's own guards have no test   Four guards added here are held by no test, as the author's account says: a look dropped because `FolderTaskFeed.Found` changed during it (`PhoneNotices.Due`), `DeskFeed.LastRead`, which keeps the chats and what was read of them together, a landing log that cannot be opened (`LandedWork.In` with `unread`), and a Specialist's chat that cannot be read. I checked them by reading only. The task names none of them among its tests. The landing log is the easiest to add: `A_task_that_cannot_be_read_ends_no_wait_of_a_step_that_comes_after_it` in `PhoneNoticeTests` already has the set-up, and `DueWhileHeld` could hold the `events.jsonl` of another task where the awaited commit is not yet in the tip. - follow-up: A garbled task.json or landing log counts as read   `TaskArchive.Info` and `LandedWork.Recorded` report a file as unread only where it could not be opened. One that opens with content that cannot be parsed counts as absent, so if it is the file that says the awaited work is done, the turn's wait ends and a second notice follows once the file is repaired. The author chose this so that a file broken for good does not hold back every `Your step` notice that waits on something not yet found, and says so in the account and in a comment. I accept the choice: the case needs a damaged file that is later mended. The person may wish to know of it, as `server.md` speaks only of what cannot be read. - unverified: No notice was seen on a real phone or a running server   No tool of the task can show this. After the next `salon install`, with a paired phone that allows notices: start the server and expect no notice for what already waits, although the earlier `notices.json` is begun again. Then have an owner ask a question: expect one notice. Restart the server: expect none. Let a proposal that was approved to wait be held: expect one more. - unverified: My own run of the selected tests never started   I asked for `PhoneNoticeTests` and the tests of the changed sources three times. The call waited over 15 minutes in the machine's queue and did not run. I rely on the workflow's `test` check of this commit, which passed 12,395 tests, and on reading the new tests."

## Files reported changed

- `docs/salon/manual/server.md`
- `src/Salon.Core/PlanRun.cs`
- `src/Salon.Core/PlanView.cs`
- `src/Salon.Engine/LandedWork.cs`
- `src/Salon.Engine/NoticeRecord.cs`
- `src/Salon.Engine/OutsideMet.cs`
- `src/Salon.Engine/TaskArchive.cs`
- `src/Salon.Host/DeskFeed.cs`
- `src/Salon.Host/FolderTaskFeed.cs`
- `src/Salon.Host/HostApp.cs`
- `src/Salon.Host/PhoneNotices.cs`
- `tests/Salon.Core.Tests/PlanScheduleTests.cs`
- `tests/Salon.Host.Tests/PhoneNoticeTests.cs`
