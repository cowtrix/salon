---
task: 20270102-1349-assembled
address: SAL-TK-1327
workflow: assembled
stopped: gate
started: 2027-01-02T02:49:53Z
ended: 2027-01-02T04:08:49Z
branch: sal/tk-1327
base: f01f7ca28c7cd35445ca2b2a0ed57f157b4d2c96
tokens: 494885
by-model: claude-opus-5-6=113112, claude-sonnet-5-6=268661
budget: 0
---

# Task 20270102-1349-assembled

## Task

> A task stopped at the provider's usage limit is tried again by the server even where the reset time could not be read, by the same rule that conversations already follow.
>
> ## What is wrong
>
> Salon reads the reset from a line of text that Claude Code words as it likes. Where the line cannot be read, a task and a conversation now differ:
>
> - A turn of the Desk, a plan's owner or a Specialist is held for 15 minutes and then given again (`ConversationState.HeldAtLimit` and `UnknownLimitPause`, `src/Salon.Core/Conversation.cs`).
> - A task stays stopped until the person runs `salon resume` (`LimitResets.Due`, `src/Salon.Engine/LimitResets.cs`, takes only a stop with `Until`).
>
> Twice a wording salon could not read has left tasks stopped until the person stepped in: SAL-TK-604 (2026-12-19, a zone name) and SAL-TK-1321 (2027-01-02, words after the time; five tasks). Each mended the reading only, so the next change of wording does the same. Codex never gives a time (`src/Salon.Providers.Codex/CodexStream.cs`), so a task on Codex is never resumed by the server.
>
> Two smaller faults are in the same rule:
>
> - `ClaudeStream.NextReset` (`src/Salon.Providers.ClaudeCode/ClaudeStream.cs`) adds a day where the time is not after now. A step that ends at 07:00:20 with "resets 7am" waits about 24 hours. The review of SAL-TK-604 reported this, and it still stands.
> - For a reset already past, a task waits 5 minutes (`LimitResets.PastReset`) and a conversation does not wait at all.
>
> ## What is wanted
>
> 1. One rule in `Salon.Core` says when a stop at the limit may be tried again, from when it was recorded and the reset named, if any:
>    - a reset after the stop: at the reset;
>    - a reset not after the stop: 5 minutes after the stop;
>    - no reset: 15 minutes after the stop.
>    `LimitResets` and `ConversationState.HeldAtLimit` both use it, and neither keeps a pause of its own. `SpecialistTurnLine.HeldUntil` and the owner's limit in `src/Salon.Engine/PlanActivityReading.cs` must not contradict it. As now, the person saying something ends a conversation's hold where no reset was named.
> 2. `NextReset` keeps a time of day that passed at most 10 minutes ago as today's, so that the 5 minutes apply. An older one is still tomorrow's. A date, such as `resets Oct 9, 5am`, still gives no time.
> 3. `LimitLine` also recognises the limit where a separator and other words follow it with no "resets", such as `You've hit your 5-hour limit · out of usage credits`. It gives a limit with no time. Text that only mentions a limit is still no limit, and a session that succeeded is none.
> 4. Repeated tries stay quiet. A task that meets the limit again on the same attempt sends the person no further phone notice. `src/Salon.Host/PhoneNotices.cs` now names the notice by `LimitRecord`, which is new at each stop, so a weekly limit would send one every 15 minutes.
> 5. Where no reset was named, the task's banner (`src/Salon.UI/Components/TaskDetail.razor`) and `salon status` (`src/Salon.Cli/StatusCommand.cs`) say when salon tries again, in a few words, and do not call it the reset. Look at the scene `provider-limit`, at phone and desk widths.
> 6. `docs/salon/manual/architecture.md`, "The provider's usage limit", states the one rule in place of the two it has now. Correct any other passage of the manual that says a task with no reset time waits for `salon resume`.
>
> A task that is paused, held by a fork, given up or finished is still not resumed. `salon resume` still works at any time. Record nothing new in the log unless it is needed. Do not add a setting.
>
> ## Tests
>
> Keep to few tests, on the first tier where possible:
>
> - The rule's three cases, in `tests/Salon.Core.Tests`.
> - `tests/Salon.Engine.Tests/LimitResetTests.cs`: a task stopped with no reset is due after 15 minutes and not before. `A_task_stopped_again_waits_for_the_new_time_and_with_none_for_the_person` states the old rule; change it and its name.
> - A conversation whose named reset was already past is held for 5 minutes.
> - `tests/Salon.Providers.ClaudeCode.Tests/ProviderLimitTests.cs`: a stop 20 seconds after the named time gives that time; the line in point 3 gives a limit with no time. `A_reset_time_already_past_today_is_tomorrows` stands at the exact minute and must move to a time well past.
> - `tests/Salon.Host.Tests/PhoneNoticeTests.cs`: a second stop of the same attempt sends no second notice.
>
> ## In your account
>
> Say what becomes of tasks that already stand stopped with no reset time when the new build starts: by this rule the server resumes each one that is not given up, finished, paused or held. Say so plainly, as the person may want to decline some first.
>
> Leave a follow-up for the person: after the next real usage limit, look at whether every stopped task went on by itself. Good: each did, within a few seconds of the reset or of the 15 minutes. Bad: one still waits, or the phone was told more than once of the same stop.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-6 (high) | passed: A task stopped at the usage limit with no reset time is now tried again by the server 15 minutes after the stop. The build passes and all six points are done.  **Before you start the new build:** the server will resume every task that already stands stopped at the limit with no reset time. If the stop is more than 15 minutes old, this happens at once. It skips only tasks that are given up, finished, paused or held by a fork. Archiving only hides a task, so **archived ones are resumed too**. Decline or pause any you don't want run.  **What changed** - **One rule:** `LimitRetry` in `Salon.Core` now decides when to try again, for tasks and conversations. A reset after the stop means at the reset. A reset that isn't after the stop means 5 minutes after it. No reset means 15 minutes after it. - **Reading the limit line:** a reset that passed at most 10 minutes ago counts as today's. A line such as `· out of usage credits` is now recognised as a limit with no time. - **Phone:** meeting the limit again on the same attempt sends no second notice. - **Banner and `salon status`:** where no reset was named, they say "tries again" with the time. The banner fits at desk and phone widths. - **Manual:** `architecture.md` states the one rule, and `server.md` covers the single notice.  **Choices I made that you might change** - Where the named reset had already passed at the stop, the banner and status also say "tries again" rather than show the old time. - A task held by a fork shows no "tries again" time, because the server won't try it. - Renaming the phone notice wasn't enough, because the task runs between tries and that ended the wait. I added a `Keeps` flag in `NoticeRecord.cs` to hold it open. - Any `You've hit your … limit · …` line now counts as a limit, whatever words follow.  **Checks** - I ran a selection of the related tests, including the slower tiers. One phone notice test failed because its made-up data was incomplete. I fixed it, and all 28 phone notice tests then passed. - I did not run the check step's full test command. - Nothing was tried against a real usage limit or a real phone. I left you a follow-up to check both after the next real limit.  **Left as it was:** the command line message after a limit stop (`src/Salon.Cli/Program.cs`, about line 1908) still mentions only `salon resume`. That still works, but it doesn't say the server will also try by itself. | 235629 | 7cc5192e |
| check | 1 | driver | failed: check failed: test: 1 test failed: `Salon.Host.Tests.SpecialistTurnTests.The_page_retries_a_tur…` | 0 |  |
| implement | 2 | claude-sonnet-5-6 (high) | passed: A task stopped at the usage limit with no reset time is now tried again by the server 15 minutes after the stop. All six points are done, and the test that failed the last check now passes.  **Before you start the new build:** the server will resume every task that already stands stopped at the limit with no reset time. If the stop is more than 15 minutes old, this happens at once. It skips only tasks that are given up, finished, paused or held by a fork. Archiving only hides a task, so **archived ones are resumed too**. Decline or pause any you don't want run.  **What changed** - **One rule:** `LimitRetry` in `Salon.Core` now decides when to try again, for tasks and conversations. A reset after the stop means at the reset. A reset that isn't after the stop means 5 minutes after it. No reset means 15 minutes after it. - **Reading the limit line:** a reset that passed at most 10 minutes ago counts as today's. A line such as `· out of usage credits` is now recognised as a limit with no time. - **Phone:** meeting the limit again on the same attempt sends no second notice. - **Banner and `salon status`:** where no reset was named, they say "tries again" with the time. The banner fits at desk and phone widths. - **Manual:** `architecture.md` states the one rule, and `server.md` covers the single notice.  **The failed check:** one old test made a stop whose reset had already passed, then expected an immediate retry. Under the new rule that stop is held for 5 minutes, including against **Retry** on the page and `salon specialist retry`. I changed the test so that the stop itself is two hours old, which is what the test means to cover.  **Choices I made that you might change** - Where the named reset had already passed at the stop, the banner and status also say "tries again" rather than show the old time. - A task held by a fork shows no "tries again" time, because the server won't try it. - Renaming the phone notice wasn't enough, because the task runs between tries and that ended the wait. I added a `Keeps` flag in `NoticeRecord.cs` to hold it open. - Any `You've hit your … limit · …` line now counts as a limit, whatever words follow.  **Checks** - In the last check run, the failed test was the only failure. - After mending it, I ran 620 related tests, including the slower tiers, and all passed. I did not run the check step's full test command again. - Nothing was tried against a real usage limit or a real phone. I left you a follow-up to check both after the next real limit.  **Left as it was:** the command line message after a limit stop (`src/Salon.Cli/Program.cs`, about line 1908) still mentions only `salon resume`. That still works, but it doesn't say the server will also try by itself. | 33032 | 38928ebf |
| check | 2 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-6 (high) | passed: - unverified: No real usage limit or phone was tried   The retry and the single notice were checked only with the fake provider and the simulated repository (LimitResetTests, PhoneNoticeTests, ProviderLimitTests: all pass). After the next real limit, look at whether each stopped task went on by itself within a few seconds of the reset or of the 15 minutes, and whether the phone was told once of each. One extra notice is possible just after the install, by my reading: a task that now stands stopped for the second time or more on one attempt is named in notices.json by its latest stop, and the new build names it by its first (TaskView.LimitRecord). - follow-up: Terminal still says only to run salon resume   src/Salon.Cli/Program.cs:1910 prints "stopped at the provider's usage limit. Once it may be used again: salon resume <id>". The command still works, but the line does not say that the server now tries again by itself in every case. The line for a task held by forks, a few lines above it, already has the form to follow: "salon's server resumes it …; without the server: …". The author named this and left it, and the task did not ask for it. - follow-up: Two comments still state the old rule   1) src/Salon.Providers.ClaudeCode/ClaudeStream.cs, in NextReset, on the zone: "a time there beats none, which would leave the task stopped". With no time the task is now tried again after 15 minutes. 2) src/Salon.Core/PlanDoing.cs:125, on OwnerLimit.Until: "null where it did not say". PlanActivityReading now also gives null where the named reset was not after the stop. Neither changes what salon does. | 226224 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `D590579F04DECAA1`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 1: 1 test failed: `Salon.Host.Tests.SpecialistTurnTests.The_page_retries_a_tur…`. It was run twice: Salon.Host.Tests.SpecialistTurnTests.The_page_retries_a_turn_the_providers_limit_ended_once_the_limit_has_passed alone did not pass when run again.
- check attempt 2: `build` exited 0: passed
- check attempt 2: `test` exited 0: 14,151 tests passed

## Tool calls

- implement attempt 1: `read_file` 40, `search_files` 32, `build` 3, `test` 3, `look` 5
- implement attempt 2: `read_file` 3, `search_files` 2, `test` 1, `look` 2
- review attempt 1: `read_file` 18, `build` 1, `search_files` 11, `look` 4, `test` 1

## Session compressions

- implement attempt 1: 1

## Loops

- check back to implement, iteration 1

## Friction

- waited: 32 min in all to start or for the machine's resources
- review finding: review attempt 1: passed with findings: "- unverified: No real usage limit or phone was tried   The retry and the single notice were checked only with the fake provider and the simulated repository (LimitResetTests, PhoneNoticeTests, ProviderLimitTests: all pass). After the next real limit, look at whether each stopped task went on by itself within a few seconds of the reset or of the 15 minutes, and whether the phone was told once of each. One extra notice is possible just after the install, by my reading: a task that now stands stopped for the second time or more on one attempt is named in notices.json by its latest stop, and the new build names it by its first (TaskView.LimitRecord). - follow-up: Terminal still says only to run salon resume   src/Salon.Cli/Program.cs:1910 prints "stopped at the provider's usage limit. Once it may be used again: salon resume <id>". The command still works, but the line does not say that the server now tries again by itself in every case. The line for a task held by forks, a few lines above it, already has the form to follow: "salon's server resumes it …; without the server: …". The author named this and left it, and the task did not ask for it. - follow-up: Two comments still state the old rule   1) src/Salon.Providers.ClaudeCode/ClaudeStream.cs, in NextReset, on the zone: "a time there beats none, which would leave the task stopped". With no time the task is now tried again after 15 minutes. 2) src/Salon.Core/PlanDoing.cs:125, on OwnerLimit.Until: "null where it did not say". PlanActivityReading now also gives null where the named reset was not after the stop. Neither changes what salon does."

## Files reported changed

- `docs/salon/manual/architecture.md`
- `docs/salon/manual/server.md`
- `src/Salon.Cli/StatusCommand.cs`
- `src/Salon.Core/Conversation.cs`
- `src/Salon.Core/Events.cs`
- `src/Salon.Core/LimitRetry.cs`
- `src/Salon.Core/SpecialistTurnLine.cs`
- `src/Salon.Core/TaskView.cs`
- `src/Salon.Core/WaitRule.cs`
- `src/Salon.Engine/LimitResets.cs`
- `src/Salon.Engine/NoticeRecord.cs`
- `src/Salon.Engine/PlanActivityReading.cs`
- `src/Salon.Host/PhoneNotices.cs`
- `src/Salon.Host/PlanRunner.cs`
- `src/Salon.Providers.ClaudeCode/ClaudeStream.cs`
- `src/Salon.UI/Components/TaskDetail.razor`
- `tests/Salon.Core.Tests/LimitRetryTests.cs`
- `tests/Salon.Engine.Tests/ConversationHostRunTests.cs`
- `tests/Salon.Engine.Tests/LimitResetTests.cs`
- `tests/Salon.Host.Tests/PhoneNoticeTests.cs`
- `tests/Salon.Host.Tests/SpecialistTurnTests.cs`
- `tests/Salon.Providers.ClaudeCode.Tests/ProviderLimitTests.cs`
