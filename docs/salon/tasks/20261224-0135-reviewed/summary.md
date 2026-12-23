---
task: 20261224-0135-reviewed
address: SAL-TK-775
workflow: reviewed
steps: SAL-PL-71h
stopped: reviewed
started: 2026-12-23T14:35:05Z
ended: 2026-12-23T14:47:14Z
branch: sal/tk-775
base: c2d6a6a70dc12397be70465aacef5d1b7376f9e1
tokens: 95832
by-model: claude-opus-5-5=26971, claude-sonnet-5-5=41890
budget: 0
---

# Task 20261224-0135-reviewed

## Task

> Make the record of a stranded step carry why it is stranded, so the plan's owner is told the right sentence. Today every stranded step reads as "declined". SAL-PL-71e added a second cause: a drafted plan's document landed without the letter that a step waits on.
>
> Starting files and members:
> - `src/Salon.Core/PlanRun.cs`:
>   - `StepsStranded` (line 887) has `Steps` and `After`. Add a reason. An enum is best, so that step SAL-PL-71j can add a third value, "the task drafting it ended without landing it". An event written before has none, so the reason must be optional in JSON, and missing reads as declined. Fix the doc comment at lines 883–886, which names only a decline.
>   - `StrandedStep` (line 997) and the apply at line 1445 carry each stranded step into `PlanState.Stranded`. Carry the reason through so that `Owner.cs` can read it.
> - `src/Salon.Engine/PlanDeclines.cs`, `StrandedWaits.Record` (line 233), takes the reason from its caller and writes it on the event at line 267. It has three callers:
>   - `PlanDeclines.cs:146`, an unapproved plan declined.
>   - `PlanDeclines.cs:222`, `Strand`, an approved plan declined.
>   - `StrandedWaits.Landed` (line 286 on), a draft whose document landed without the letter.
>   The existing `why` string goes to the board post through `BoardPosts.Stranded` (`src/Salon.Engine/BoardPosts.cs:54`). Keep the post's words as they are, or derive them from the reason. Either is fine, as long as the post and the record agree.
> - `src/Salon.Core/Owner.cs`, line 339–341, writes "comes after X, which was declined before it landed that". Write one sentence per reason. For a landed draft, say that X's document landed without that step. Keep the event key (`stranded:{letter}:{after}`) unchanged.
> - `src/Salon.Cli/PlanCheck.cs:359`, which `salon plan show` uses, also lists stranded steps. If it words a decline, make it follow the reason too.
> - `src/Salon.Core/PlanSummary.cs:233` also says "was declined". That file is outside the plan's territory, so don't change it. Name it in your last message as left.
>
> Tests:
> - In the tests that cover `Owner` events, find them by searching `tests/` for `stranded:`:
>   - A `StepsStranded` with the declined reason gives the declined sentence.
>   - One with the landed-without-letter reason gives its own sentence.
>   - One with no reason, as an old log holds, gives the declined sentence.
> - In `tests/Salon.Engine.Tests/`, extend SAL-PL-71e's tests, near `PlanDeclineTests.cs` and wherever `StrandedWaits.Landed` is tested: the event recorded carries the right reason in each case.
> - The existing `PlanDeclineTests` pass unchanged. Their `StrandedStep` equality asserts may need the reason added.
>
> Settled:
> - Nothing new is stranded. Who is stranded and when is unchanged.
> - The reason is recorded, not inferred later.
>
> The work is done when `dotnet test` passes, including the new tests. Say in your last message what you left outside the territory, and whether any plan under way changes these files.
>
> The step's line, as the user approved it: **Stranded step names why it is held.** `StepsStranded` (`src/Salon.Core/PlanRun.cs`, line 887) gains a reason, which `StrandedWaits.Record` (`src/Salon.Engine/PlanDeclines.cs`) takes from its caller and writes: declined before it landed that, or its document landed without that step. An event written before has none and reads as declined. `src/Salon.Core/Owner.cs` (line 341), which today says of every stranded step that what it waits on "was declined before it landed that", writes the sentence for the reason recorded. Tests: a step stranded by a declined plan and one stranded by a draft that landed without the letter each give the owner its own sentence; an event with no reason gives the declined one.
>
> This is step SAL-PL-71h of the plan in docs/salon/plans/SAL-PL-71-plan-check-finds-missing-waits.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: A stranded step now records why it is stranded, and the plan's owner is told the sentence for that reason. I ran the Core and Engine tests for the classes I touched, and they pass. I did not run the whole suite.  - **Reason:** `StepsStranded` has an optional `Reason` of the new enum `StrandReason` (`Declined`, `LandedWithoutLetter`). The enum is in `src/Salon.Core/PlanRun.cs` and is ready for SAL-PL-71j to add a third value. An event written before has no reason and reads as declined. The doc comment is fixed. - **Carried through:** `StrandedStep` gains a `Reason` that defaults to `Declined`, so the existing `PlanDeclineTests` equality asserts pass unchanged. - **Recording:** `StrandedWaits.Record` takes the reason from its callers. The two decline paths pass `Declined`; `StrandedWaits.Landed` passes `LandedWithoutLetter`. The board post's words are unchanged. - **Owner:** `src/Salon.Core/Owner.cs` says "which was declined before it landed that" or "whose document landed without that step". The key `stranded:{letter}:{after}` is unchanged. - **`salon plan show`:** `src/Salon.Cli/PlanCheck.cs:359` now groups stranded steps by plan and reason, and words each group to match. - **Tests:** a theory in `OwnerNewsTests` covers the three cases: no reason, declined, and landed without the letter. `AssertTold` in `BoardPostsTests` now asserts the recorded reason for both a declined draft and a draft that landed without the letter.  I did not add a test for the `salon plan show` wording.  **Left outside the territory:** `src/Salon.Core/PlanSummary.cs:233` still says "was declined" for every stranded step. It should follow the reason too.  **Other plans:** I did not check whether another plan under way changes these files.  No packages or project references were added. | 41890 | 7c8b546c |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | passed: - follow-up: PlanSummary.cs:233 still says every stranded step declined   `src/Salon.Core/PlanSummary.cs:233` words every `StepsStranded` as "{After} was declined." It is outside the plan's territory, so the task left it as told. It should follow `x.Reason` the way `Owner.cs:341` now does. - follow-up: CitedLogs.cs:162 also words every stranding as a decline   `src/Salon.Core/CitedLogs.cs:162` writes "escalation: steps … can no longer be met: {s.After} was declined" for every `StepsStranded`. It is outside the territory and the author did not name it. A step that reads a cited plan log is told the wrong cause for a draft that landed without the letter. It should follow the reason too. - unverified: No test of the salon plan show wording   `src/Salon.Cli/PlanCheck.cs:359` now groups stranded steps by (After, Reason) and words each group. No test covers it. I read the code and it is right. | 53942 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `8A8419E08A0AEE09`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 10,088 tests passed

## Tool calls

- implement attempt 1: `search_files` 8, `read_file` 10, `test` 2, `build` 1, `plan_step` 1
- review attempt 1: `read_file` 1, `search_files` 3, `test` 1

## Friction

- review finding: review attempt 1: passed with findings: "- follow-up: PlanSummary.cs:233 still says every stranded step declined   `src/Salon.Core/PlanSummary.cs:233` words every `StepsStranded` as "{After} was declined." It is outside the plan's territory, so the task left it as told. It should follow `x.Reason` the way `Owner.cs:341` now does. - follow-up: CitedLogs.cs:162 also words every stranding as a decline   `src/Salon.Core/CitedLogs.cs:162` writes "escalation: steps … can no longer be met: {s.After} was declined" for every `StepsStranded`. It is outside the territory and the author did not name it. A step that reads a cited plan log is told the wrong cause for a draft that landed without the letter. It should follow the reason too. - unverified: No test of the salon plan show wording   `src/Salon.Cli/PlanCheck.cs:359` now groups stranded steps by (After, Reason) and words each group. No test covers it. I read the code and it is right."

## Files reported changed

- `src/Salon.Cli/PlanCheck.cs`
- `src/Salon.Core/Owner.cs`
- `src/Salon.Core/PlanRun.cs`
- `src/Salon.Engine/PlanDeclines.cs`
- `tests/Salon.Engine.Tests/BoardPostsTests.cs`
- `tests/Salon.Engine.Tests/OwnerNewsTests.cs`
