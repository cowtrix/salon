---
task: 20261225-1225-reviewed
address: SAL-TK-864
workflow: reviewed
stopped: gate
started: 2026-12-25T01:25:02Z
ended: 2026-12-25T01:55:00Z
branch: sal/tk-864
base: d8fbcefe58a0876ab2649120ffbf6cc065610778
tokens: 535496
by-model: claude-opus-5-6=138746, claude-sonnet-5-6=258004
budget: 0
---

# Task 20261225-1225-reviewed

## Task

> An approved landing is not held up by advisory checks
>
> Read "Rules" in `docs/salon/concepts/SAL-CN-10-gate.md` first, on advisory checks and on what happens when the repository's branch has moved since a gate was shown. The code is `src/Salon.Engine/PlanBranches.cs` (`CheckLandingAsync`, `RunAsync`), `src/Salon.Engine/CheckReruns.cs` and `src/Salon.Core/CheckFaults.cs`.
>
> An advisory check cannot hold a landing, but it can delay one. Seen on 25 December 2026, with the check `process`, whose limit is 20 minutes:
>
> - SAL-PL-82 was approved at 08:45. `main` had moved, so it was taken in and the landing's checks ran again. Build and test were carried. `process` then took 50 minutes with its waits, timed out, and the plan landed at 09:44 as it would have done without it. Nobody was shown the result before the merge, and it could not have changed it.
> - In that run, and in the ones before the gates of SAL-PL-81 and SAL-PL-82, `process` was stopped at its 20 minutes, counted as a fault, and run whole a second time, to be stopped again. The run of an advisory check that reaches its limit says all it will say the first time.
>
> Wanted:
>
> 1. Where the landing at a gate is approved already, and its checks run again only because the repository's branch was taken in, the advisory checks are not run. The checks that can hold the landing are run or carried as now, and it lands when they pass.
> 2. An advisory check stopped at its own limit is not run again. Its other failures are run again as now, and so is a check that is not advisory and reached its limit.
>
> What must stay true:
>
> - Before approval, advisory checks run and are shown at the gate as now.
> - A landing whose approval is withdrawn, and whose gate is then shown again, has its advisory checks run for that showing, or the gate says plainly that they were not run on this commit. It never shows them as passed there. Consider an approval withdrawn between the taking in and the landing's checks, and one withdrawn after them.
> - An approval that comes while a landing's checks already run changes nothing that would merge a commit whose holding checks have not passed.
> - `salon plan recheck --all` still runs every check of the landing.
> - The page and `salon plan show` do not show an advisory check that was left out as waiting, running or passed.
> - A plan's log written by the version now installed is still read.
>
> Tests are of the first tier, on the simulated repository. They catch: an approved landing that runs an advisory check after a taking in; a landing not yet approved that leaves one out; a gate shown again after a withdrawn approval that says an advisory check passed where it did not run; an advisory check run twice after reaching its limit; and a check that is not advisory no longer run again after its limit.
>
> In your last message say, word for word, what `docs/salon/concepts/SAL-CN-10-gate.md` should now say, as this step cannot write there.
>
> Keep it small. Add no package and no setting.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-6 (high) | passed: Both changes are in. An approved landing that takes `main` in no longer runs the advisory checks, and an advisory check stopped at its limit isn't run a second time.  **What changed** - **Approved landings:** advisory checks are left out only where the approval already stands when the landing's checks start. The checks that hold the landing run or carry as before. An advisory check that can be carried is still carried, and shown as carried. - **Withdrawn approval:** the plan's log records which checks were left out. If the gate stays shown, the page and `salon plan show` say "Advisory, not run on this commit: …". They get no row in the Checks section. `recheck --all` runs them and clears the line. Older logs read as before. - **Limit:** only an advisory check stopped at its own limit loses its second run.  **Tests** The build passes. The last run of `PlanCarryTests` passed all 40. Wider runs of the plan, landing, check and page test classes passed apart from mistakes in my new tests, which I then fixed or removed. The slow, process, live and flaky tiers were not run.  **Not verified** - I didn't look at the new line on the page in a browser. - No test covers an approval arriving while a landing's checks run. An approval needs a shown gate, and none is shown then, so I found no real way to reach it. From reading the code, a merge still needs the holding checks to have passed on the approved commit.  **Docs I couldn't write** In `docs/salon/concepts/SAL-CN-10-gate.md`, replace the paragraph starting "Such a check may be advisory" with these two:  ``` Such a check may be advisory, as `{ "run": "...", "landing": true, "advisory": 20 }`: a whole number of minutes from 1, refused without `"landing": true`. It runs among the landing's checks, in the order `landing` names them, and its result is shown with theirs, in the Checks section and in `salon plan show`. Its failure or timeout does not hold the gate and is not carried to a later run: where this concept speaks of a landing's checks failing, it is not counted. A check that is not advisory ends the run when it fails, so an advisory check after it does not run. The minutes are the advisory check's own limit, on its run alone and not its wait for a turn. The gate is shown only after it ends, so it can delay a gate though it cannot fail one. Like any check it is run once more after some failures, as a fault or a few named tests that failed, but not after it was stopped at its limit: that run says all it will say. So the delay can still reach about twice its minutes, and its waits come on top.  Where the landing is approved already, and its checks run again only because the repository's branch was taken in, an advisory check is not run: it could not change what lands. One that can be carried is carried as usual. An approval given while the checks run leaves none out. Where the approval is then withdrawn and the gate stays shown, the gate and `salon plan show` name the advisory checks not run on that commit, until `salon plan recheck SAL-PL-1 --all` runs them. ```  In the next paragraph, change the sentence starting "Where the repository's branch has moved" to:  ``` Where the repository's branch has moved since the gate was shown, the approval stands while the server takes that in and runs the checks again, leaving out the advisory ones, and the plan lands without a second asking if they pass; a failure or a conflict withdraws the gate and the approval, and so does a commit made by hand on the plan's branch. ```  `docs/salon/manual/commands.md` (the `salon plan show` paragraph) and `docs/salon/manual/page.md` (the landing section) should also say that a waiting landing names the advisory checks not run on its commit. | 258004 | cac68b55 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-6 (high) | passed: - unverified: "Not run on this commit" line not seen on the page   The new line in the landing section of src/Salon.UI/Components/PlanCommands.razor ("Advisory, not run on this commit: …") was read in the code only. No scene of src/Salon.Mock/Scenes.cs has a landing with a left-out advisory check, so `look` cannot show it. It uses the same muted paragraph as the "Carried checks:" line above it. The data behind it (PlanLandingView.LeftOut) and the matching line of `salon plan show` are tested. - follow-up: Put the new rules in SAL-CN-10 and the manual   docs/salon/concepts/SAL-CN-10-gate.md still says an advisory check is run once more after any fault, and that an approved landing runs the checks again without exception. The replacement text in the implement step's last message matches the code: the advisory paragraph, the new paragraph on approved landings, and the sentence starting "Where the repository's branch has moved". docs/salon/manual/commands.md (`salon plan show`) and docs/salon/manual/page.md (the landing section) should also say that a waiting landing names the advisory checks not run on its commit. | 277492 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `BA6D06D093C4535A`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 10,598 tests passed

## Tool calls

- implement attempt 1: `read_file` 35, `search_files` 30, `build` 3, `test` 4, `report` 1, 2 refused
- review attempt 1: `read_file` 17, `search_files` 14, `list_files` 1, `test` 1, `build` 1, `look` 1

## Session compressions

- implement attempt 1: 1

## Friction

- refused: implement attempt 1: `search_files` refused 2 times: "Give up to 16 terms, before and after from 0 to 20, a positive limit and up to 200 characters for include."
- waited: 16 min in all to start or for the machine's resources
- review finding: review attempt 1: passed with findings: "- unverified: "Not run on this commit" line not seen on the page   The new line in the landing section of src/Salon.UI/Components/PlanCommands.razor ("Advisory, not run on this commit: …") was read in the code only. No scene of src/Salon.Mock/Scenes.cs has a landing with a left-out advisory check, so `look` cannot show it. It uses the same muted paragraph as the "Carried checks:" line above it. The data behind it (PlanLandingView.LeftOut) and the matching line of `salon plan show` are tested. - follow-up: Put the new rules in SAL-CN-10 and the manual   docs/salon/concepts/SAL-CN-10-gate.md still says an advisory check is run once more after any fault, and that an approved landing runs the checks again without exception. The replacement text in the implement step's last message matches the code: the advisory paragraph, the new paragraph on approved landings, and the sentence starting "Where the repository's branch has moved". docs/salon/manual/commands.md (`salon plan show`) and docs/salon/manual/page.md (the landing section) should also say that a waiting landing names the advisory checks not run on its commit."

Said by agents, in their own words:

- implement attempt 1:
  > The first build waited more than 5 minutes in line for the machine (5 of 6), and the call returned without running, so it had to be asked again. In a 30-minute step that was a sixth of the time. Holding the step's clock while a build waits in line would have spared it.

## Files reported changed

- `src/Salon.Cli/PlanCheck.cs`
- `src/Salon.Core/PlanRun.cs`
- `src/Salon.Core/PlanSummary.cs`
- `src/Salon.Core/PlanView.cs`
- `src/Salon.Engine/CheckReruns.cs`
- `src/Salon.Engine/PlanBranches.cs`
- `src/Salon.UI/Components/PlanCommands.razor`
- `tests/Salon.Engine.Tests/CheckRerunTests.cs`
- `tests/Salon.Engine.Tests/PlanCarryTests.cs`
