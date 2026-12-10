---
task: 20261210-2137-plan
address: SAL-TK-275
workflow: plan
stopped: gate
started: 2026-12-10T10:37:42Z
ended: 2026-12-10T10:48:40Z
branch: sal/tk-275
base: 7cd742598dd2f8075fe21607619980fca7be4736
tokens: 521871
by-model: claude-opus-5-5=79445, claude-sonnet-5-5=362981
budget: 0
---

# Task 20261210-2137-plan

## Task

> A plan's page shows a task inside it that waits on the person, and tasks that tick neighbouring lines of a plan's document merge.
>
> Write one plan with two parts. The person asked for both on 2026-12-10: "Yes to both".
>
> ## Part one: the page hides an escalation inside a plan
>
> SAL-TK-272, the task for SAL-PL-25c, escalated on 2026-12-10. The escalation reached the person: the plan's owner passed it to the Desk, and the Desk passed it on. `salon plan show SAL-PL-25` lists it under "Waits on you". Yet the plan's row on the page says "Running", and so does the row of SAL-PL-25c. Only the task's own row says "Escalated", and it is folded away beneath the step.
>
> What we found:
>
> - `WorldView.Of` in `src/Salon.Core/WorldView.cs` sets a plan node's state to `Running` whenever the plan runs. It sets `WaitsOnHuman` on a plan node only while the plan is unapproved.
> - `PlanStepState.Running` in `src/Salon.Core/PlanView.cs` means a task of the plan has the step and is not merged. An escalated task is not merged, so its step reads as running.
> - `Place` in `WorldView.cs` puts an escalation on the node of the task it is about. It puts it on the plan's node only when that task's node is missing.
> - `WorldNode.AsksYou` is true on the plan here. Only the owner's badge in `src/Salon.UI/Plane/Plane.razor` reads it. The outline, the list and the state labels do not.
> - `salon plan show` says "Under way: SAL-TK-272" for the escalated task, beside "Waits on you".
>
> What should hold:
>
> - A plan, and the step that a task covers, show that something inside waits on the person. That is an escalated task, or a task stopped for its budget or at its provider's limit, that the person has not ended.
> - The sidebar's count and the Desk's "Waiting on you" list count the task once. They do not also count its step and its plan. So the new mark is not `WaitsOnHuman`.
> - `salon plan show` does not call an escalated task under way.
> - A scene in `src/Salon.Mock/Scenes.cs` shows a running plan with an escalated task, and `docs/salon/manual/page.md` says what the page shows.
>
> ## Part two: neighbouring ticks in a plan's document conflict
>
> SAL-TK-272 ticked SAL-PL-25c in `docs/salon/plans/SAL-PL-25-agent-texts-as-templates.md`. Just before, SAL-TK-271's merge into `sal/pl-25` changed the neighbouring line, for SAL-PL-25b. SAL-TK-272's merge then conflicted. It tried to resolve its own conflict twice, then escalated. See `docs/salon/tasks/20261210-1840-reviewed-3/events.jsonl`, lines 286 and 325, and the plan's log in `docs/salon/plan-runs/SAL-PL-25/events.jsonl`.
>
> SAL-PL-11c claims this case. Its tests include "adjacent ticks in the document". So find out why it did not hold here: what the tests cover, what this merge did differently, and whether the author's attempts changed more than the tick. Then plan the fix. A plan whose steps run side by side should not escalate because their ticks sit on neighbouring lines.
>
> The investigation is the plan's first step, and its result decides the fix's steps. Where the cause cannot be known before that step, the plan says so and leaves the fix's step open for the person at a gate.
>
> ## Constraints
>
> - Tests of salon's logic run on `SimulatedTestRepo`, in the first tier.
> - Steps that change the same files come after one another.
> - SAL-PL-25 is running now and changes `src/Salon.Core/Texts/`, `Owner.cs` and the templates. Order any step that touches those files against SAL-PL-25's steps.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| plan | 1 | claude-sonnet-5-5 | asked: I wrote the plan `SAL-PL-26` to `docs/salon/plans/SAL-PL-26-waiting-tasks-show-and-ticks-merge.md`. I changed no code. I ran no build, tests or plan check, as this step has no way to.  **The cause of SAL-TK-272's escalation is still unknown.** The logs the task cites are ignored by git and aren't in this worktree, so I couldn't read them.  The code does show one weakness for certain. A conflict only in the plan's document still runs the task's author, then the check and review, and uses one of its two tries. The author is also told the document has conflict marks, which it doesn't. The existing test covers a single such round, with an author that changes nothing.  **Steps** - **Showing the wait:** `SAL-PL-26b` marks the plan and step, `SAL-PL-26c` shows the mark on the page with a mock scene and the manual, and `SAL-PL-26d` fixes `salon plan show`. - **Investigation:** `SAL-PL-26a` is the first step and reproduces the tick conflicts in tests. - **Your gate:** at `SAL-PL-26e` you read the findings and decide whether the fix stands, changes or needs more steps. - **Fix:** `SAL-PL-26f` has salon merge a document-only tick conflict itself, and `SAL-PL-26g` lands it. `SAL-PL-26f` waits on `SAL-PL-25e`, which may edit the same test file, so the fix could be delayed.  **For you to answer on the task** (the plan is written on option a of both choices): - **Question 61:** paste the escalation reason and the relevant log lines for SAL-TK-272. This is the only way I see to learn the actual cause. - **Choice 62:** the rows keep "running" and add "waiting inside". - **Choice 63:** salon merges a document-only conflict itself, with no author, check or review run again. The plan branch's checks still run on the merge. | 223081 | 9c2a6628 |
| plan | 2 | claude-sonnet-5-5 | passed: I updated `SAL-PL-26` with your log lines, which show why SAL-TK-272 escalated. I changed only the plan, and ran no tests.  **Cause:** a conflict in the plan's document alone uses one of a task's two tries, even though the author has nothing to resolve. 1. The first try went on the real `.csproj` conflict. 2. The second went on a tick conflict. 3. SAL-PL-25b's tick then merged on the line beside SAL-PL-25c's. That was a third conflict, so it was refused.  The author's later attempts changed no files. The existing "adjacent ticks" test moves the plan's branch only once, so it never reaches the limit.  **One correction to your reading of the log:** the branch did take in `sal/pl-25`. `20a3edd7` is salon's own merge of `61c38b53`, so there was nothing left for the author to commit. The escalation came from a new conflict with SAL-PL-25b's tick. I worked this out from `Driver.cs`; I couldn't inspect the commit itself.  **Changes to the plan:** - **First step:** `SAL-PL-26a` stays first, but now reproduces the known cause in a test. - **Fix:** no gate holds `SAL-PL-26f` open any more, because the cause is known. - **Landing:** the waiting mark lands at `SAL-PL-26e` without waiting on SAL-PL-25. The tick fix lands at `SAL-PL-26g`, after `SAL-PL-25e`.  **Still open for you.** The plan is written on option a of both: - **Choice 62:** a running plan's row and step's row keep "running" and add "waiting inside". - **Choice 63:** salon merges a conflict that is only in the plan's document itself, and runs no step.  The plan does not itself unstick SAL-TK-272. | 93422 | 5996f012 |
| check | 1 | driver | failed: check failed: plans | 0 |  |
| plan | 3 | claude-sonnet-5-5 | passed: I fixed the three entries that the plan check refused in `docs/salon/plans/SAL-PL-26-waiting-tasks-show-and-ticks-merge.md`. I couldn't run the check here, so salon's `check` step will confirm it.  - **Question 61:** your account of SAL-TK-272's logs is now a "Decided" entry in the form the check asks for, with your words and the date. - **Choices 62 and 63:** neither is answered yet, so both stay under "Open", each marked as written on option a. They are the words "waiting inside" on the running rows, and salon merging a tick-only conflict itself without running any step.  **One difference from your account:** you wrote that the branch never took in `sal/pl-25` after the document-only conflict. From `Driver.cs`, the recorded head `20a3edd7` is salon's own merge, so it already held `sal/pl-25` up to `61c38b53`. The conflict at the finish was therefore a new one, from the tick of SAL-PL-25b. Your words are quoted unchanged, and this reading is now under "Why SAL-TK-272 escalated".  **Cause:** SAL-TK-272 used one of its two tries on the unrelated `.csproj` conflict and one on a tick. A third conflict, another tick, then escalated it. SAL-PL-26a reproduces this in a test before SAL-PL-26f changes it, so I left no gate holding the fix open.  I changed no code. I also updated the note for the plan's owner. | 46478 | 3534289b |
| check | 2 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | passed: - Not failing (minor): step SAL-PL-26d makes `salon plan show` stop calling an escalated task "Under way". `docs/salon/concepts/SAL-CN-10-gate.md:26` says plan show lists "what waits, each task of the plan under way". That sentence stays roughly true, since an escalated task is part of "what waits". SAL-PL-26d could still say whether SAL-CN-10 needs a word changed. `docs/salon/concepts/**` is in the plan's territory. - Not failing (minor): SAL-PL-26c touches four files in `src/Salon.UI`, a new mock scene, `page.md` and the UI tests, and is left at the middle size. That is near `large`, but next to the other unmarked steps (SAL-PL-26b and SAL-PL-26f) it is defensible. - Not failing (minor): "The author's choices" gives "Over budget" as the page's word. `Format.cs:85` also has "Plan over budget" and "At limit" for some budget stops. The SAL-PL-26d text could say which word each kind of stop gets. | 158890 |  |

## Texts that judged

- review attempt 1: role `CCE657841C322E6C`, templates `2DC055BD90B8377E`

## Checks

- check attempt 1: `plans` exited 1
- check attempt 2: `plans` exited 0

## Tool calls

- plan attempt 1: `plan_note` 1
- plan attempt 2: `plan_note` 1
- plan attempt 3: `plan_note` 1

## Session compressions

- plan attempt 1: 1

## Loops

- check back to plan, iteration 1

## Friction

- nothing new: plan attempt 2: changed no file that its earlier attempts had not; 93422 weighted tokens
- nothing new: plan attempt 3: changed no file that its earlier attempts had not; 46478 weighted tokens
- review finding: review attempt 1: passed with findings: "- Not failing (minor): step SAL-PL-26d makes `salon plan show` stop calling an escalated task "Under way". `docs/salon/concepts/SAL-CN-10-gate.md:26` says plan show lists "what waits, each task of the plan under way". That sentence stays roughly true, since an escalated task is part of "what waits". SAL-PL-26d could still say whether SAL-CN-10 needs a word changed. `docs/salon/concepts/**` is in the plan's territory. - Not failing (minor): SAL-PL-26c touches four files in `src/Salon.UI`, a new mock scene, `page.md` and the UI tests, and is left at the middle size. That is near `large`, but next to the other unmarked steps (SAL-PL-26b and SAL-PL-26f) it is defensible. - Not failing (minor): "The author's choices" gives "Over budget" as the page's word. `Format.cs:85` also has "Plan over budget" and "At limit" for some budget stops. The SAL-PL-26d text could say which word each kind of stop gets."

Said by agents, in their own words:

- plan attempt 1:
  > The task cited events.jsonl logs of a task and a plan run to find why SAL-TK-272 escalated. They are gitignored and outside the worktree, so file tools refused them. The cause could not be established; the plan carries it as open and asks the person to paste lines. A copy of the cited logs, or their key lines in the task text, would have spared this.
- plan attempt 2:
  > A planning step asked to explain an escalation cannot read docs/salon/tasks/*/events.jsonl or plan-runs logs: git ignores them, so no worktree has them. It cost a round of asking the person to paste log lines by hand. Giving the step a read-only copy of the named task's log, or a tool that returns it (as task_status does for the Desk), would have spared it.

## Files reported changed

- `docs/salon/plans/SAL-PL-26-waiting-tasks-show-and-ticks-merge.md`
