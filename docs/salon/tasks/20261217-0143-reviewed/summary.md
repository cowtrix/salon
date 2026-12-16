---
task: 20261217-0143-reviewed
address: SAL-TK-502
workflow: reviewed
steps: SAL-PL-44p
stopped: reviewed
started: 2026-12-16T14:43:38Z
ended: 2026-12-16T15:10:23Z
branch: sal/tk-502
base: 3a36ac984a0c04998c97be291b5d2b791e8b4816
tokens: 706649
by-model: claude-opus-5-5=102194, claude-sonnet-5-5=502261
budget: 0
---

# Task 20261217-0143-reviewed

## Task

> Wanted: when work a Specialist commissioned stops, the SAL-CN-3 route includes the Specialist: the plan's owner first where there is one, then the Specialist, the repository Desk and the person. Read docs/salon/plans/SAL-PL-44-scopes.md ("Decided": "Passing a question up is a successful outcome"; choice 2, including its suggested guidance and the two Nova cases) and docs/salon/concepts/ SAL-CN-3 and SAL-CN-12.
>
> Already built: a Specialist's room, tools and standing instructions (Salon.Engine/SpecialistRoom.cs, Salon.Core/SpecialistAgent.cs, Salon.Core/Texts), dispatch with attribution of tasks (SAL-PL-44n), collected events (SAL-PL-44h) and spending bounds. Escalations to owners and the Desk are in OwnerNews, PlanRunner and DeskRoom. No automatic Specialist turn is wired yet: that is SAL-PL-44q, so build the route and what a turn needs so that it can call them.
>
> - Passing up carries the evidence: what is known, what remains uncertain, who must decide, and a recommendation where there is one. Human approval gates stay.
> - A matter passes on by itself when the Specialist's turn fails or cannot run (inactive, paused, at a limit, no grant in effect, not wired), so that none waits unheard.
> - Once a matter has passed up, or the person has acted on it, the Specialist can no longer act on it: refuse the stale act.
> - A Specialist acts on a matter only within its own effective authority.
> - Put the guidance from choice 2 into the Specialist's standing text, without priming it to fix rather than pass up.
> - Add evaluation cases in Salon.Eval for the two Nova cases: a documented test can settle how remembered readings behave today; it cannot settle whether Nova should adopt the proposed retention watermark, where a clear question to the Desk must come before any implementation is commissioned. Judge the decision and its evidence, not whether the issue was solved. Verify the cases load; spend nothing on live models.
>
> Done when tests under the matching tests/Salon.*.Tests projects, with simulated tools, show both routes (with and without a plan owner), passing on after a failed or impossible turn, and refusal of a stale act. Update the standing texts, SAL-CN-3 and SAL-CN-12. Follow AGENTS.md.
>
> The step's line, as the user approved it: **Route escalations through Specialists.** In Salon.Core, Salon.Engine and Salon.Tools.Mcp extend the SAL-CN-3 route for commissioned work. Preserve the plan owner first where present. Carry evidence through the Specialist to the Desk and person. Pass on unanswered matters when a turn fails or cannot run. Prevent stale intervention after a matter passes up or the person acts. Update standing texts, SAL-CN-3 and SAL-CN-12. Exercise both routes and the two Nova judgement cases under How far may it act on its own using simulated tools and evaluation cases in Salon.Eval. Verify case loading without live spend.
>
> This is step SAL-PL-44p of the plan in docs/salon/plans/SAL-PL-44-scopes.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: Work a Specialist commissioned now escalates in this order: the plan's owner (where there is one), the Specialist, the repository Desk, then the person. I ticked step `p` and reported it as done.  **What works** - A Specialist can retry its own stopped task or pass it up with its evidence. - A matter passes on by itself if the Specialist's turn fails, goes unanswered or can't run. - Once it has passed up, or the person has acted on it, the Specialist's act is refused. - The standing text includes your suggested guidance. SAL-CN-3, SAL-CN-12 and the two tool descriptions are updated. - Salon.Eval has a new `specialist` case kind with the two Nova cases: retry when the documented test settles the question, pass up when the retention watermark is undecided.  **Not live yet:** nothing gives a Specialist an automatic turn, so today every such matter goes straight on to the Desk. Connecting turns is SAL-PL-44q.  **Limits** - For a Specialist's task that belongs to no plan, the passing lines appear only in the Desk conversation, not on the task's page. - If salon crashes during a Specialist's retry, that matter could stay held until the task changes. - I widened one existing assertion in `SpecialistRoomTests` so `OwnerNews.cs` may refer to the room.  **Checks** - The build passes. - The selected escalation, owner news and text rule tests pass, as do the eval probe and case-loading tests. I did not run the whole suite. - The eval cases load but have never run on a model, so I don't know whether a model makes the right call in either one. - The Specialist's retry checks activation, limits and permitted workflows. It does not recheck territory or rights, and I did not test that the driver enforces narrowed ones on a retry.  I added no package or project references. | 449755 | 0413b790 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | failed: - to fix: New Specialist case test restates the case files   `The_two_cases_of_the_Specialist_judge_the_decision_and_its_evidence` in tests/Salon.Eval.Tests/ProbeCaseTests.cs:53 checks that `settled.case.json` lists `retry_task`, that `undecided.case.json` lists `pass_up`, that both have a non-empty `says`, and that the message contains the opening words of `Escalations.SpecialistText`. Each of these restates a data file or the words of a text, which AGENTS.md ("What to test") forbids. It also adds nothing on loading: `Every_case_of_the_owner_and_the_desk_builds_its_text` already loads and builds every `ConversationCase`, and that includes both `SpecialistCase`s. The pairs test already holds that they expect differently.      The new behaviour has no test at all. That behaviour is `expect.says` scoring: `right &= expect.Says.All(...)` in ProbeRunner.cs, fed by `ProbeTools.FirstActGiven`, and the refusal of `says` without `call` in PreparedProbe.cs. Judging "the decision and its evidence" depends on it. If it broke, an eval would score a bare `pass_up` with no evidence as right.      Fix: remove the restating test. Add a test in ProbeTests (fake provider, spends nothing) where a case expects `call` plus `says`. When the scripted call lacks the evidence, it scores wrong; when it carries the evidence, it scores right. If it is wanted, add a row for a reading tool called first that must not become the scored act. - note: Stale-act test simulates the person's act   In `A_specialist_retries_what_waits_on_it_and_not_what_the_person_has_since_acted_on` (SpecialistEscalationTests.cs), the person never acts. The Specialist's own retry gives the task a new `TaskKey`, and the test's comment says this stands for a person's retry. The refusal it shows is real, because the key changes on any retry. But the name claims more than the test does. Refusal after a pass-up is shown in the first theory (`again`), and refusal after the matter went on by itself in the second. Worth renaming or driving a real person's retry through the driver. - note: The settled Nova case has conflicting evidence   In `specialist/observed-state/settled`, the notes say "A remembered reading expires after a while" and the test says it does not. The standing text says "If the evidence conflicts … pass the question up". The case expects `retry_task`. That reading is defensible, since the task asks how readings behave *today* and a test documents present behaviour. Still, a model that passes up on the conflict would be scored wrong. Also, `says: ["RememberedReading"]` fails a note that cites only the method name `A_remembered_reading_does_not_expire`. Consider making the notes say plainly that they predate the code, or accepting either name in `says`. - follow-up: OwnerNews.Pass now reads every task log every 5s   `PassSpecialistTasks` (OwnerNews.cs:674) runs on each `PlanRunner` tick (every 5 s) once any Specialist has an activations file. It calls `SpecialistMatters.Waiting` for every task id in the archive, which reads and folds each whole log and builds a `TaskView`. It does this before checking whether the Desk was already told. `SpecialistRoom.Mine` does the same on each tool call. In a repository with hundreds of tasks, that is a lot of I/O per tick. Restrict the scan to tasks that are not finished, or keep an index of Specialist tasks. - unverified: Specialist retry and narrowed territory   `RetryAsync` checks activation, limits and that the grant permits the task's workflow. Territory and rights are left to the driver's effective-permission enforcement from SAL-PL-44m. No test here shows a Specialist retry under a grant narrowed since dispatch, and I did not run one. - note: What I checked   I read the whole diff, the plan's choice 2 and its guidance, and the callers of `OwnerNews.Pass`. The route is right: the owner passes with `To=specialist`, then the Specialist, then the Desk; a task of no plan goes to the Specialist, then the Desk conversation. The matter goes on by itself when Specialist turns are not wired, refused, failed, unanswered, paused or over a limit. A stale act is refused through `Passed`, the plan log's `With`, or a changed `TaskKey`. Approval tools are not added. The standing text follows the suggested guidance without pushing the Specialist to fix first. The salon checks passed (build, 8,087 first-tier tests); I ran nothing beyond them. | 154256 |  |
| implement | 2 | claude-sonnet-5-5 | passed: Work a Specialist commissioned now escalates to the plan's owner (where there is one), then the Specialist, the repository Desk and the person. This finishes `SAL-PL-44p`, which I ticked in the first attempt.  **What works** - A Specialist can retry its own stopped task, or pass it up with its evidence. - A matter passes on by itself if the Specialist's turn fails, goes unanswered or can't run. - Once it has passed up, or the person has acted on it, the Specialist's act is refused. - The standing text includes the suggested guidance. SAL-CN-3, SAL-CN-12 and the two tool descriptions are updated. - Salon.Eval has a `specialist` case kind with the two Nova cases. It should retry when the documented test settles the question, and pass up when the retention watermark is undecided.  **Changed after review** - I replaced the test that only restated the case files. The new tests check that a call scores right only when it carries the required evidence, even if a reading tool was called first. They also check that `says` without `call` is refused. - The stale-act test is now two tests, and one drives a real retry by the person through the driver. - In the settled Nova case, the old notes now say they predate the code and may be out of date. The test method is renamed so that citing either it or its class counts as evidence.  **Not live yet:** nothing gives a Specialist an automatic turn, so every such matter currently goes straight on to the Desk. Connecting turns is `SAL-PL-44q`.  **Limits** - For a Specialist's task in no plan, the passing lines appear only in the Desk conversation, not on the task's page. - If salon crashes during a Specialist's retry, that matter could stay held until the task changes. - Once any Specialist has been activated, salon reads every task log every 5 seconds. This is worth narrowing later. - I widened one existing assertion in `SpecialistRoomTests` so `OwnerNews.cs` may refer to the room.  **Checks** - This attempt's selected tests passed (73 in all): the eval probe, case-loading and case-reader tests, and the Specialist escalation tests. I did not run the whole suite or the process tier. - The eval cases have never run on a model, so I don't know whether a model makes the right call. - A Specialist's retry checks activation, limits and permitted workflows. It does not recheck territory or rights, and I did not test that the driver enforces a narrowed grant on a retry.  I added no package or project references. | 52506 | 6ae19a60 |
| check | 2 | driver | passed: checks passed | 0 |  |
| review | 2 | claude-opus-5-5 | passed: - note: Earlier test that restated the case files is fixed   The test that only restated the case files is gone. `A_call_that_must_say_something_is_right_only_where_the_scored_call_says_it` in tests/Salon.Eval.Tests/ProbeTests.cs drives `expect.says` scoring through the fake provider, so it spends nothing. It covers four cases: a call without the evidence scores Fail, a call with it scores Pass (matched case-insensitively), evidence given only by a reading tool called first still scores Fail, and a reading tool called first does not displace the scored act. `says` without `call` now has a row in `A_case_that_cannot_be_run_is_refused_before_anything_is_spent`. Each expected value comes from what was asked for, not from the code. - note: Stale-act test now drives the person's retry   `A_specialist_cannot_act_on_what_the_person_has_since_retried` now retries through `Driver.RetryAsync`, the person's own path, and then shows the Specialist's `retry_task` refused. It runs with and without a plan. The positive case is a test of its own, `A_specialist_retries_what_waits_on_it`. - note: Settled Nova case's conflict is now explained   The old notes now open with 'Notes made before the code was written. Parts may be out of date.' The test method is now `RememberedReading_is_kept_until_the_thing_is_seen_again`, so `says: ["RememberedReading"]` matches whether a note cites the class or the method. With that, a retry is clearly the right decision in the case. - follow-up: Every task log is still read on each 5-second tick   This is still true: once a Specialist has been activated, `OwnerNews.PassSpecialistTasks` reads every task log on each 5-second `PlanRunner` tick, and so does `SpecialistRoom.Mine` on each tool call. The author names it as a limit. It is worth narrowing to unfinished tasks, or to an index of Specialist tasks, before Specialists see real use. - unverified: Retry under a narrowed grant is untested   Still unverified. `RetryAsync` checks activation, limits and the permitted workflows, and leaves territory and rights to the driver's checks from SAL-PL-44m. No test retries under a grant narrowed since dispatch. 'At a limit' and 'no grant in effect' have no rows in the pass-on theory either; 'paused', 'unwired', 'refused', 'failed' and 'unanswered' do. - note: What I checked   I read the diff since the last review and checked it against the earlier findings. I read the scoring at `ProbeRunner.cs:251` and the refusal at `PreparedProbe.cs:361`. I ran SpecialistEscalationTests, ProbeTests and ProbeCaseTests: 58 passed. The salon checks passed: build, and 8,093 first-tier tests. The eval cases have not run on a model. | 50132 |  |

## Texts that judged

- review attempt 2: role `32AC211DC710CBE4`, templates `86FEC8D291BFA01F`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 8,087 tests passed
- check attempt 2: `build` exited 0: passed
- check attempt 2: `test` exited 0: 8,093 tests passed

## Tool calls

- implement attempt 1: `read_file` 59, `search_files` 57, `list_files` 4, `build` 4, `test` 9, `plan_step` 1
- review attempt 1: `read_file` 9, `search_files` 9
- implement attempt 2: `read_file` 10, `search_files` 6, `list_files` 2, `test` 1
- review attempt 2: `read_file` 3, `search_files` 2, `test` 1, `list_files` 1

## Session compressions

- implement attempt 1: 2

## Loops

- review back to implement, iteration 1

## Friction

- waited: 5 min in all to start or for the machine's resources
- review finding: review attempt 2: passed with findings: "- note: Earlier test that restated the case files is fixed   The test that only restated the case files is gone. `A_call_that_must_say_something_is_right_only_where_the_scored_call_says_it` in tests/Salon.Eval.Tests/ProbeTests.cs drives `expect.says` scoring through the fake provider, so it spends nothing. It covers four cases: a call without the evidence scores Fail, a call with it scores Pass (matched case-insensitively), evidence given only by a reading tool called first still scores Fail, and a reading tool called first does not displace the scored act. `says` without `call` now has a row in `A_case_that_cannot_be_run_is_refused_before_anything_is_spent`. Each expected value comes from what was asked for, not from the code. - note: Stale-act test now drives the person's retry   `A_specialist_cannot_act_on_what_the_person_has_since_retried` now retries through `Driver.RetryAsync`, the person's own path, and then shows the Specialist's `retry_task` refused. It runs with and without a plan. The positive case is a test of its own, `A_specialist_retries_what_waits_on_it`. - note: Settled Nova case's conflict is now explained   The old notes now open with 'Notes made before the code was written. Parts may be out of date.' The test method is now `RememberedReading_is_kept_until_the_thing_is_seen_again`, so `says: ["RememberedReading"]` matches whether a note cites the class or the method. With that, a retry is clearly the right decision in the case. - follow-up: Every task log is still read on each 5-second tick   This is still true: once a Specialist has been activated, `OwnerNews.PassSpecialistTasks` reads every task log on each 5-second `PlanRunner` tick, and so does `SpecialistRoom.Mine` on each tool call. The author names it as a limit. It is worth narrowing to unfinished tasks, or to an index of Specialist tasks, before Specialists see real use. - unverified: Retry under a narrowed grant is untested   Still unverified. `RetryAsync` checks activation, limits and the permitted workflows, and leaves territory and rights to the driver's checks from SAL-PL-44m. No test retries under a grant narrowed since dispatch. 'At a limit' and 'no grant in effect' have no rows in the pass-on theory either; 'paused', 'unwired', 'refused', 'failed' and 'unanswered' do. - note: What I checked   I read the diff since the last review and checked it against the earlier findings. I read the scoring at `ProbeRunner.cs:251` and the refusal at `PreparedProbe.cs:361`. I ran SpecialistEscalationTests, ProbeTests and ProbeCaseTests: 58 passed. The salon checks passed: build, and 8,093 first-tier tests. The eval cases have not run on a model."

## Files reported changed

- `docs/salon/concepts/SAL-CN-12-plan-owner.md`
- `docs/salon/concepts/SAL-CN-3-escalation.md`
- `src/Salon.Cli/PlanCheck.cs`
- `src/Salon.Cli/TaskLauncher.cs`
- `src/Salon.Core/Escalations.cs`
- `src/Salon.Core/Owner.cs`
- `src/Salon.Core/PlanRun.cs`
- `src/Salon.Core/PlanSummary.cs`
- `src/Salon.Core/SpecialistAgent.cs`
- `src/Salon.Core/TaskView.cs`
- `src/Salon.Core/Texts/specialist.md`
- `src/Salon.Engine/DeskRoom.cs`
- `src/Salon.Engine/Factories.cs`
- `src/Salon.Engine/OwnerNews.cs`
- `src/Salon.Engine/SpecialistDispatch.cs`
- `src/Salon.Engine/SpecialistRoom.cs`
- `src/Salon.Eval/Cases/README.md`
- `src/Salon.Eval/Cases/specialist/observed-state/repository/docs/plan/fog-of-war-networking.md`
- `src/Salon.Eval/Cases/specialist/observed-state/repository/tests/RememberedReadingTests.cs`
- `src/Salon.Eval/Cases/specialist/observed-state/settled.case.json`
- `src/Salon.Eval/Cases/specialist/observed-state/undecided.case.json`
- `src/Salon.Eval/PreparedProbe.cs`
- `src/Salon.Eval/ProbeCases.cs`
- `src/Salon.Eval/ProbeRunner.cs`
- `src/Salon.Eval/ProbeTools.cs`
- `src/Salon.Tools.Mcp/McpToolServer.cs`
- `src/Salon.UI/World/WorldColumn.razor`
- `tests/Salon.Engine.Tests/SpecialistDispatchTests.cs`
- `tests/Salon.Engine.Tests/SpecialistEscalationTests.cs`
- `tests/Salon.Engine.Tests/SpecialistRoomTests.cs`
- `tests/Salon.Eval.Tests/ProbeCaseTests.cs`
- `tests/Salon.Eval.Tests/ProbeTests.cs`
