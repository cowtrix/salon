---
task: 20261219-1030-reviewed
address: SAL-TK-604
workflow: reviewed
stopped: gate
started: 2026-12-18T23:30:59Z
ended: 2026-12-18T23:54:11Z
branch: sal/tk-604
base: 8252064a12aec03d5d31252ae2cf4238dc4e5808
tokens: 155431
by-model: claude-opus-5-5=46743, claude-sonnet-5-5=61945
budget: 0
---

# Task 20261219-1030-reviewed

## Task

> A task stopped at the provider's limit is resumed after the reset: the reset's time zone is read
>
> What happened (2026-12-19): SAL-TK-601, 602 and 603 stopped at the provider's limit at 05:29 to 05:33 with "You've hit your 5-hour limit · resets 7am (Australia/Sydney)". Nothing resumed them; at 10:30 they were still stopped and were resumed by hand. No `providerLimitReached` event in salon's task logs has ever recorded `until`, so `LimitResets.Due` (src/Salon.Engine/LimitResets.cs) has never found a task to resume.
>
> The likely cause: `ClaudeStream.NextReset` (src/Salon.Providers.ClaudeCode/ClaudeStream.cs) looks the named zone up with `TimeZoneInfo.TryFindSystemTimeZoneById("Australia/Sydney")` and gives null where that fails. Directory.Build.props sets `InvariantGlobalization` true, and on Windows without ICU an IANA id such as "Australia/Sydney" is not found. Confirm this before fixing it.
>
> What is wanted:
> - A reset the provider names with an IANA zone is read on Windows with the build as it is set up. Turning `InvariantGlobalization` off for this is not the fix unless you show it is needed and harmless; prefer converting the IANA id to a Windows one (`TimeZoneInfo.TryConvertIanaIdToWindowsId` needs ICU too, so check what works), or, where the zone still cannot be found, reading the time in the machine's local zone, which is the zone the provider names for this user. Say which you chose and why.
> - A reset whose time is read but whose zone cannot be used still gives a time, never null, so the task is resumed.
> - The plan owner's and the Desk's turns at the limit read the reset the same way, if they read it by other code; find it (`Conversation.cs` matches "resets" too).
> - The test runs under the same globalization setting as the installed build and fails on today's code: "resets 7am (Australia/Sydney)" gives a time.
>
> Concepts and manual: if SAL-CN-3 or the manual says how a task is resumed after the limit, give the words it should now say in your last message under "Concepts". Do not write docs/salon/concepts/** or docs/salon/manual/**.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: I fixed the cause: a reset such as "resets 7am (Australia/Sydney)" now gives a time, so the server can resume the stopped task.  **Cause (confirmed on this machine):** I wrote the test first, and on the old code it got null for "Australia/Sydney". The build sets `InvariantGlobalization`, so Windows finds no time zone by that IANA name.  **Fix:** `NextReset` in `src/Salon.Providers.ClaudeCode/ClaudeStream.cs` still uses the named zone where it can find it. Otherwise it reads the time in the machine's local zone, so a readable time is never dropped for its zone.  **Why the local zone, not converting the name:** a temporary probe test showed `TryConvertIanaIdToWindowsId` also fails in this build. The machine's zone was found, as "AUS Eastern Standard Time". I kept `InvariantGlobalization` on. The catch: if the provider ever named a zone other than the machine's, the resume time could be hours out. If it were early, the task would hit the limit again and stop; if late, it could wait up to a day.  **Desk and plan-owner turns:** they need no separate change. `ConversationHost` takes the same `ResetsAt` from the same parser, and the "resets" matches in `Conversation.cs` are only comments.  **Tests:** the new test covers "Australia/Sydney" and an unknown zone, and both failed before the fix. I moved the unknown-zone case out of the "carries no time" test, since it must now give a time. `ProviderLimitTests`, the `LimitResetTests` and `ProviderLimitDrivingTests` selection all passed (24 tests).  **Not verified:** I did not see a real limit stop resumed by the server. The installed salon also needs this build before it behaves differently.  **Concepts:** SAL-CN-3 does not say how a task is resumed after the limit. In `docs/salon/manual/architecture.md`, under "The provider's usage limit", what is there is still true. After "the server resumes the task then.", it could add:  > Where salon cannot find the zone the provider names, as on Windows with an IANA name, it reads the time in the machine's local zone. | 61945 | e0b42f5f |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | passed: - unverified: No real limit stop was seen resumed by the server   I read the path from ClaudeStream.NextReset through Driver's ProviderLimitReached.Until and LimitResets.Due to PlanRunner.ResumeAsync, and ran ProviderLimitTests, LimitResetTests and ProviderLimitDrivingTests (24 passed). No run joined the real message to a resume by an installed server. I also did not run the new test on the old code: that it failed there, and that TryConvertIanaIdToWindowsId fails in this build, are the author's word. The old code returned null whenever the zone was not found, which agrees with it. - follow-up: A stop just after the reset waits until the next day   In src/Salon.Providers.ClaudeCode/ClaudeStream.cs, NextReset adds a day where `at <= now`. A step that ends at 07:00:20 with "resets 7am" therefore gets 7am tomorrow. LimitResets.PastReset, the 5-minute wait for a reset already passed, never applies to a time read here. This rule is older than the change, but it matters now that named zones give a time: the task would wait about 24 hours. A reset that passed only a few minutes ago could be kept as it is, so that PastReset handles it. | 93486 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `9AAA0C8087A4A285`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 8,630 tests passed

## Tool calls

- implement attempt 1: `search_files` 7, `read_file` 6, `test` 3, `delete` 1
- review attempt 1: `read_file` 3, `search_files` 10, `read_log` 1, `test` 1

## Friction

- waited: 16 min in all to start or for the machine's resources
- review finding: review attempt 1: passed with findings: "- unverified: No real limit stop was seen resumed by the server   I read the path from ClaudeStream.NextReset through Driver's ProviderLimitReached.Until and LimitResets.Due to PlanRunner.ResumeAsync, and ran ProviderLimitTests, LimitResetTests and ProviderLimitDrivingTests (24 passed). No run joined the real message to a resume by an installed server. I also did not run the new test on the old code: that it failed there, and that TryConvertIanaIdToWindowsId fails in this build, are the author's word. The old code returned null whenever the zone was not found, which agrees with it. - follow-up: A stop just after the reset waits until the next day   In src/Salon.Providers.ClaudeCode/ClaudeStream.cs, NextReset adds a day where `at <= now`. A step that ends at 07:00:20 with "resets 7am" therefore gets 7am tomorrow. LimitResets.PastReset, the 5-minute wait for a reset already passed, never applies to a time read here. This rule is older than the change, but it matters now that named zones give a time: the task would wait about 24 hours. A reset that passed only a few minutes ago could be kept as it is, so that PastReset handles it."

## Files reported changed

- `src/Salon.Providers.ClaudeCode/ClaudeStream.cs`
- `tests/Salon.Providers.ClaudeCode.Tests/ProviderLimitTests.cs`
- `tests/Salon.Providers.ClaudeCode.Tests/ZoneProbeTests.cs`
