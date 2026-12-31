---
task: 20261231-1302-reviewed
address: SAL-TK-1207
workflow: reviewed
steps: SAL-PL-102p
stopped: reviewed
started: 2026-12-31T02:02:12Z
ended: 2026-12-31T02:27:30Z
branch: sal/tk-1207
base: 5e4dc5c72a9d85b8a9a6e17965ec326a3a752306
tokens: 145773
by-model: claude-opus-5-6=46001, claude-sonnet-5-6=53771
budget: 0
---

# Task 20261231-1302-reviewed

## Task

> Two leftovers of SAL-PL-102e, which gave `send_report` its `show` argument: a line of the manual that is now wrong, and a scratch path that can still reach a task's log.
>
> Where to start
> - `src/Salon.Engine/StepTools.cs`, `Reported`: it has three refusals. The one for an unfit picture already passes `[.. given.Take(3)]` to `Refuse`, because the fourth argument is `show` and its paths are in the scratch folder. The other two, for a step not given `send_report` and for what `AgentReports.Sent` refuses, pass `given` whole.
> - `Refuse` and `Shown` in the same file: they write `ToolCallRefused.Select`. They serve every tool, so leave them as they are; the change belongs in `Reported`.
> - `AgentReports.Sent` in `src/Salon.Core/AgentReports.cs`: read only. It shows which faults are refused before the pictures are looked at. Its reasons quote no path.
> - `docs/salon/manual/architecture.md`, "Project state", the sentence that begins "`looks/` holds at most 200 pictures". The wording to agree with is in `docs/salon/manual/workflows.md`, the sentence that begins "A task keeps at most 200 pictures".
> - `tests/Salon.Engine.Tests/LookToolTests.cs`: copy the set-up of the test that the step's line names, with `Make`, `Pictured`, `Look` and `Png`. The helper `Show` always sends `[]` as findings, so call `tools.CallAsync(AgentReports.Tool, ...)` directly with four arguments.
>
> Settled
> - What is logged is the first three arguments: findings, verdict and suggested act. The refusal's reason and the text the agent gets stay word for word.
> - A suggested act that is not taken does not refuse the report, so nothing changes there.
>
> The test
> - Use a picture that `look` gave and a valid caption, so that only the findings are at fault, for example a finding whose kind is not one of the known kinds.
> - Check that the call is refused, that no `ReportSent` is logged, and that the `Select` of the one `ToolCallRefused` is exactly the first three arguments given. Do not rely only on searching the log for the path: `Shown` cuts a long argument, and JSON doubles the backslashes of a Windows path, so such a search can pass while the path is there.
> - See it fail on today's code first.
>
> The step's line, as the user approved it: **Mend chosen pictures in manual and log.** In `docs/salon/manual/architecture.md` ("Project state"), the line saying that salon removes the oldest picture of `looks/` to make room says instead that salon removes the oldest that no report chose, as `workflows.md` already does. In `Reported` of `src/Salon.Engine/StepTools.cs`, every refusal of `send_report` is logged without the `show` entries, as the refusal of an unfit picture already is, so no scratch path reaches the log that way. What the agent is told does not change. A test beside `A_report_records_the_chosen_pictures_by_name_and_a_later_one_without_them_leaves_none` in `tests/Salon.Engine.Tests/LookToolTests.cs` sends a report with a chosen picture and a fault in its findings, and catches a scratch path in the logged call.
>
> This is step SAL-PL-102p of the plan in docs/salon/plans/SAL-PL-102-approval-summaries-and-kept-looks.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-6 (high) | passed: Both leftovers of SAL-PL-102e are fixed, and I ticked SAL-PL-102p.  - **Manual:** in `docs/salon/manual/architecture.md` ("Project state"), salon now "removes the oldest that no report chose to make room", which agrees with `workflows.md`. - **Log:** in `Reported` (`src/Salon.Engine/StepTools.cs`), all three refusals of `send_report` now log only findings, verdict and suggested act. The reason and the text the agent gets are unchanged. - **Test:** `A_report_refused_for_its_findings_is_logged_without_the_pictures_it_chose` in `tests/Salon.Engine.Tests/LookToolTests.cs` failed on the old code, with the scratch path as a fourth logged argument. It passes now.  The `LookToolTests` and `AgentReport` selections passed; the full build and first-tier tests are left to the workflow's `check`. The refusal for a step not given `send_report` has no test of its own, though it logs the same trimmed list as the other two. | 53771 | 2931d302 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-6 (high) | passed: - follow-up: Manual line can be misread as "chose to make room"   `docs/salon/manual/architecture.md:281` now says "salon removes the oldest that no report chose to make room". The fact is right and agrees with `workflows.md:270`, but "chose to make room" can be read as one phrase. "To make room, salon removes the oldest that no report chose" would settle it when the passage is next edited. | 92002 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `2335C7A7A982841B`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 13,181 tests passed

## Tool calls

- implement attempt 1: `search_files` 7, `read_file` 4, `test` 3, `plan_step` 1
- review attempt 1: `read_file` 6, `search_files` 3, `test` 1

## Friction

- waited: 14 min in all to start or for the machine's resources
- review finding: review attempt 1: passed with findings: "- follow-up: Manual line can be misread as "chose to make room"   `docs/salon/manual/architecture.md:281` now says "salon removes the oldest that no report chose to make room". The fact is right and agrees with `workflows.md:270`, but "chose to make room" can be read as one phrase. "To make room, salon removes the oldest that no report chose" would settle it when the passage is next edited."

## Files reported changed

- `docs/salon/manual/architecture.md`
- `src/Salon.Engine/StepTools.cs`
- `tests/Salon.Engine.Tests/LookToolTests.cs`
