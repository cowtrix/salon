---
task: 20261228-2314-plan
address: SAL-TK-1110
workflow: plan
stopped: gate
started: 2026-12-28T12:14:12Z
ended: 2026-12-28T13:11:26Z
branch: sal/tk-1110
base: 08c41ad418438929b59fdd0ae866c2689bb4d91f
tokens: 1642567
by-model: claude-opus-5-6=362094, claude-sonnet-5-6=918379
budget: 0
---

# Task 20261228-2314-plan

## Task

> **What the person asked (2026-12-28):** "Can we also make docs changes as smooth as possible, e.g. if we merge cleanly and it's just doc changes, don't recheck. It's possible this is already the behaviour."
>
> **Aim.** Where a merge, a taking in or a landing differs from what was already checked only in paths a check ignores, that check does not run again. No commit has the same check run twice without the person asking for it.
>
> **What holds already, and is to stay.** A check's `ignores` in `docs/salon/salon.json` names the paths it does not read. A task's check step skips a check where the task changed only such paths (`Driver.RunChecks`). `PlanBranches.Carried` in `src/Salon.Engine/PlanCarry.cs` is the one place that carries an earlier pass to a later commit; SAL-PL-10 and SAL-PL-66 (both in `docs/salon/plans/done/`) decided the rule. A task of no plan runs nothing after its merge. It works in the plain cases: at SAL-PL-100 on 2026-12-28, a taking in and gate b's landing both carried `build` and `test`.
>
> **Three gaps.** The evidence is in `docs/salon/plan-runs/<plan>/events.jsonl`.
>
> 1. **A carried pass is forgotten.** `RunOf` in `PlanCarry.cs` reads only `Passed` and `Failed` of a recorded run, not `Carried`. A task's merge that carried every check from the task's own check step is recorded with `passed: []`, so later runs find no pass there. The task's own results are in the task's log, which later runs do not read. Seen at SAL-PL-96, commit `62809d5e`: the merge carried `build` and `test`, then gate c's landing on the same commit ran both in full (36 s and 147 s). By reading, a merge or taking in of documents just after a code task's merge has the same fault.
>    Wanted: a recorded carry counts as a pass for later merges, takings in and landings. It is not to weaken the rule: compare the changed paths from the commit where the check really ran, let a newer failure still end the carry, and still show the true source commit and task. SAL-PL-66 decided "Only the merging task's own results are sources, never another task's". This change uses only what the plan's log recorded as carried, but it does touch that sentence, so the plan should say so.
>
> 2. **One commit is checked twice after a mend of a conflict.** The mend's merge has its checks as a task's merge, and the taking in it completes has its own (`PlanState.Owed`, `PlanBranches.CheckAsync`).
>    - SAL-PL-96 `4a232287`: the merge carried both checks from the mend's own run, and 3 seconds later the taking in began both in full on the same commit (32 s and 142 s). Mending gap 1 may be enough here.
>    - SAL-PL-99 `e38690b0`, a conflict only in `docs/salon/concepts/SAL-CN-6-claim.md`, and SAL-PL-96 `2345f594`: both runs went side by side on one commit (at SAL-PL-99 30 s + 129 s and 52 s + 173 s; at SAL-PL-96 37 s + 127 s and 62 s + 165 s). One run was needed, since the taking in may bring in code.
>    Wanted: one run for each check at that commit, serving both. A comment at `Owed` in `src/Salon.Core/PlanRun.cs` says a task's checks may be fewer than the taking in's; the checks the task's run does not cover are still owed and still run. A pause, a stop or a failure of the one run must leave the taking in's checks owed as now.
>
> 3. **A plan that changed only documents runs everything at its first landing.** Its log has no earlier run to carry from. SAL-PL-62 changed only two plan documents, and its landing ran `build` and `test` in full: 167 s and 372 s, about 9 minutes (2026-12-22). That was before SAL-PL-66 landed; by reading, the present code still does it, as `Carried` looks only in the plan's own log. A check marked `landing: true` (`process`, which took 12 to 15 minutes at two recent landings) may be run too; whether its `advisory` setting changes that was not read.
>    Wanted: where every path that differs between the plan's branch and the commit of the repository's branch it holds is in a check's `ignores`, that check is not run, at a landing or after a taking in. This is the rule a task's check step already uses against its base. It is to be recorded and shown as skipped for that reason, not as a pass.
>
> **Also find out, and tell the person in the plan:** which documents no test reads but `ignores` does not cover. Candidates: `docs/salon/desk-design.md`, `docs/salon/specialists/*.json`, `CLAUDE.md`. `AGENTS.md` is read by `AgentsFileTests`, and `src/Salon.Core/Texts/**` is part of the product, so neither is one. `docs/salon/salon.json` is protected and the person edits it by hand, so give the exact lines to add as something for the person to do, not as a step.
>
> **Limits.** No new setting. A check with no `ignores` always runs. A failed check, or one that passed only on a rerun, is never carried. Any changed path outside `ignores` makes the check run. `salon plan recheck --all` and "Check all again" still run everything.
>
> **Order with other work.** The likely files are `PlanCarry.cs`, `PlanBranches.cs`, `PlanRechecks.cs` and `Driver.cs` in `src/Salon.Engine/`, `PlanRun.cs` and `PlanSummary.cs` in `src/Salon.Core/`, and their tests. Check these against the running plans (SAL-PL-85, 86, 98, 100, 101) and SAL-PL-102. Proposal SAL-PR-159, a merge queue for each target branch, waits on the person and changes how landings are checked. If it becomes a plan, both must use the one rule in `PlanCarry.cs`, and a landing of documents only should pass through the queue without running these checks. This work is smaller and does not need the queue, so it need not wait for it.
>
> **Done when:**
> - Tests that count the check commands cover each case above: a landing on a commit whose merge carried every check runs none; a merge of documents after a code task's merge runs none; a mend of a conflict has each check run at most once on its commit; a plan of documents only lands with none run.
> - Tests show the checks still run where a code path changed, where the newer run failed, and where `docs/salon/salon.json` changed.
> - `salon plan show`, the plan's page and the summary say why nothing ran.
> - "A check's ignores" in `docs/salon/manual/workflows.md` and `docs/salon/concepts/SAL-CN-10-gate.md` say the rule as it then is.
>
> Write this line in the plan's document, on a line of its own:
>
> Specialist: friction

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| plan | 1 | claude-sonnet-5-6 (high) | passed: I wrote the plan, `docs/salon/plans/SAL-PL-104-branch-checks-over-document-changes.md`, and changed no code. The answer to your "it's possible this is already the behaviour" is yes in the plain cases, but not in three others: a carried pass is forgotten, a mended conflict can be checked twice on one commit, and a plan of only documents runs everything.  **Steps** 1. A recorded carry counts as a pass. 2. A plan's branch skips checks that read nothing it changed, including at a task's merge. 3. Each check runs once per commit. 4. Skipped checks are shown as skipped, not passed. 5. A gate lands the work.  **Choices I made that you might want to change** - **A changed `salon.json` from `main`:** a plan of only documents still skips its checks after taking it in. That follows your comparison against the repository's commit, but your "done when" list says a changed `salon.json` still runs checks. It does run them if the file changed on the plan's branch, or if the plan has code. - **A failed check:** the taking in records the same failure instead of running the check again. Your "leave the taking in's checks owed" could also be read the other way, which would run it twice. - **A check with no `ignores`:** it still runs again, even on the same commit. All the checks here have `ignores`.  **For you to do, if you want it:** no test reads `docs/salon/desk-design.md`, `docs/salon/specialists/`, `CLAUDE.md`, `docs/Ongoing Usage Notes.txt`, `reports/` or `research_notes/`, and `ignores` doesn't cover them. The exact lines to add to `salon.json` are in the plan.  **A gap that exists today:** a test checks that the files named in `AGENTS.md` exist, and some of them are in ignored folders. Moving or deleting one of those runs no `test`.  I ran no commands and didn't read the run logs you cited, so the timings and commits are taken from your request. The plan check had not run when I finished. | 600297 | c30c082d |
| check | 1 | driver | failed: check failed: plans | 0 |  |
| plan | 2 | claude-sonnet-5-6 (high) | passed: I wrote the plan, `docs/salon/plans/SAL-PL-104-branch-checks-over-document-changes.md`, and changed no code. The answer to "it's possible this is already the behaviour" is yes in the plain cases, but not in three others: a carried pass is forgotten, a mended conflict can be checked twice on one commit, and a plan of only documents runs everything.  **Steps** 1. **a:** A recorded carry counts as a pass, and a pass that needed a rerun stops carrying. 2. **b:** A plan's branch skips checks that read nothing it changed, including at a task's merge. 3. **c:** Each check runs once per commit. 4. **d:** Skipped checks are shown as skipped, not passed. 5. **e:** A gate lands the work.  **A further fault, found by reading the code:** a check that passed only on a rerun on a plan's branch appears to be carried to later commits today. Your limits say it never should be, so step a fixes it.  **Choices I made that you might want to change** - **A changed `salon.json` from `main`:** a plan of only documents still skips its checks after taking it in. That follows your comparison against the repository's commit, though your "done when" list says a changed `salon.json` still runs checks. It does run them if the file changed on the plan's branch, or if the plan has code. - **A failed check:** the taking in records the same failure instead of running the check again. "Leave the taking in's checks owed" could also be read the other way, which would run it twice. - **A rerun pass on the same commit:** it counts there, so the check isn't run a second time, but it never carries to another commit. - **A check with no `ignores`:** it still runs again, even on the same commit. All the checks here have `ignores`.  **Since the first attempt:** the plan check refused it because the steps listed whole folders that other open plans also list. Each step now names narrower files and says why it can share them, without waiting on any other plan.  **For you to do, if you want it:** `ignores` doesn't cover `docs/salon/desk-design.md`, `docs/salon/specialists/`, `CLAUDE.md`, `docs/Ongoing Usage Notes.txt`, `reports/` or `research_notes/`, and my search found no test that reads them. The exact lines to add to `salon.json` are in the plan.  **A gap that exists today:** a test checks that the files named in `AGENTS.md` exist, and some of them are in ignored folders. Moving or deleting one of those runs no `test`.  **Merge queues:** a board post says they are now being planned as `SAL-PL-105`, which isn't in this worktree. I posted a note asking that plan to use the same carry and skip rule.  **Not verified:** I ran nothing, so the plan check hasn't been run on this revision. I didn't read the run logs you cited, so the timings and commits come from your request. | 193005 | ae9ae04c |
| check | 2 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-6 (high) | failed: - to fix: SAL-PL-104c drops "a failure leaves the checks owed"   "Decided" quotes the request: "A pause, a stop or a failure of the one run must leave the taking in's checks owed as now." SAL-PL-104c does the opposite for a failure: "Where the newest result there of a check that the run would make is a failure, the run records the same failure with its output and runs nothing." A `BranchChecked` with no task and a `Failed` clears `PlanState.Owed` and sets `TookInEscalation` (`src/Salon.Core/PlanRun.cs`, the case `BranchChecked x`), so nothing is owed after it.      The effect is real. Today, when the merge's run fails, the taking in's checks stay owed and run. If they pass, that record also clears `TaskEscalation`. Under SAL-PL-104c the first failure is copied, and the branch stays escalated until a mend, a move of the repository's branch or a recheck by the person.      "The author's choices" says that the words "could also be read as leaving them owed". That is what the words say. The author may be right that this pulls against "No commit has the same check run twice without the person asking for it", but then the person settles it, and no question was asked.      Mend: either have SAL-PL-104c leave the checks owed and run after a failure, or ask the person which of the two sentences wins and record the answer under "Decided". The same question can cover the smaller clash in SAL-PL-104c, which carries "a pass that needed a rerun included" at the same commit, while "Decided" says that a check that passed only on a rerun "is never carried".      If the sentence on failures stays in any form, it must also say what holds for an advisory check. As written, an earlier advisory failure of `process` at the commit would make a later landing run there record a failure and run nothing. `SAL-CN-10` says that an advisory failure does not hold the gate and is not counted as a landing's checks failing. - to fix: SAL-CN-9 describes these runs and no step updates it   `docs/salon/concepts/SAL-CN-9-plan-branch.md` describes the behaviour that SAL-PL-104b and SAL-PL-104c change, and neither the text nor the `Files:` item of any step names it.      - "Taking in" says: "Every check a task runs is then run on the commit that left." After SAL-PL-104b a check can be skipped there, and after SAL-PL-104c a result of the merge's run at that commit serves instead.   - "The plan's branch and the repository's" says of a mend: "Once its merge is in the plan's branch the conflict is over and the checks are run, as after any taking in." That is the case of gap 2, where SAL-PL-104c makes one run serve both.   - The paragraph on a failure after a taking in says how it ends. It needs to agree with whatever SAL-PL-104c does with a failure.      The `Territory:` line already covers `docs/salon/concepts/**`. Mend: add the file to the `Files:` items of SAL-PL-104b and SAL-PL-104c, and say in each step's text which of these sentences it updates. - unverified: Timings and commits of the three gaps not read   The run logs of SAL-PL-62, SAL-PL-96, SAL-PL-99 and SAL-PL-100 (`events.jsonl`) are ignored by git and are not in this worktree. I did not open them with `read_log`. The plan attributes the SAL-PL-100 case to the request, and the causes it gives for the gaps agree with the code: `RunOf` in `PlanCarry.cs` reads no `Carried`, `CheckPlanBranchAsync` takes no lock, and `Carried` reads only the plan's own log and the merging task's results. | 338676 |  |
| plan | 3 | claude-sonnet-5-6 (high) | passed: The plan is revised and both review points are fixed; this is the final account.  I wrote `docs/salon/plans/SAL-PL-104-branch-checks-over-document-changes.md` and changed no code. The answer to "it's possible this is already the behaviour" is yes in the plain cases, but not in three others: a carried pass is forgotten, a mended conflict can be checked twice on one commit, and a plan of only documents runs everything.  **Steps** - **`SAL-PL-104a`:** a recorded carry counts as a pass, and a pass that needed a rerun no longer carries to another commit. - **`SAL-PL-104b`:** a plan's branch skips checks that read nothing it changed, including at a task's merge. - **`SAL-PL-104c`:** runs on the same commit share passes, so a check that passed there isn't run again. - **`SAL-PL-104d`:** skipped checks are shown as skipped, not passed. - **`SAL-PL-104e`:** a gate lands the work.  **Changed since the review** - **A failed check:** `SAL-PL-104c` no longer copies the failure. The taking in's checks stay owed and the failed check runs again, as today. - **The plan's branch concept:** `SAL-PL-104b` and `SAL-PL-104c` now update `SAL-CN-9-plan-branch.md`.  **Please check before approving** - **One failed check can run twice on a commit.** Your request says a failure "must leave the taking in's checks owed as now", and also that no commit has the same check run twice without your asking. I followed the first, because it is about this exact case. If you'd rather a failed check wasn't rerun, send the plan back and say so. - **A rerun pass on the same commit counts there,** so the check isn't run again, but it never carries to a later commit. - **A changed `salon.json` from `main`:** a plan of only documents still skips its checks after taking it in. This follows your comparison against the repository's commit, though "done when" says a changed `salon.json` still runs checks. It does run them if the file changed on the plan's branch, or if the plan has code. - **A check with no `ignores`** still runs again, even on the same commit. All the checks here have `ignores`.  **A further fault, found by reading the code:** a check that passed only on a rerun on a plan's branch appears to be carried to later commits today. Your limits say it never should be, so `SAL-PL-104a` fixes it.  **For you to do, if you want it:** `ignores` doesn't cover `docs/salon/desk-design.md`, `docs/salon/specialists/`, `CLAUDE.md`, `docs/Ongoing Usage Notes.txt`, `reports/` or `research_notes/`, and my search found no test that reads them. The lines to add to `salon.json` are in the plan.  **A gap that exists today:** a test checks that the files named in `AGENTS.md` exist, and some are in ignored folders. Moving or deleting one of those runs no `test`.  **Merge queues:** they are being planned as `SAL-PL-105`, which isn't in this worktree. An earlier attempt posted a note on the board asking that plan to use the same carry and skip rule, and the post is still there.  **Not verified:** I ran nothing, so the plan check hasn't been run on this revision. I didn't read the run logs you cited, so the timings and commits come from your request. | 125077 | 9c94ee60 |
| check | 3 | driver | passed: checks passed | 0 |  |
| review | 2 | claude-opus-5-6 (high) | passed: - follow-up: SAL-PL-104d: "This holds for" names no subject   In `docs/salon/plans/SAL-PL-104-branch-checks-over-document-changes.md`, SAL-PL-104d says a skipped check is shown as skipped and never as passed, and then goes on "This holds for `salon plan show` …". The word "This" stands alone as the subject. The meaning is plain from the sentence before it, so no step would be built wrongly. Replace the start of the sentence with: "The rule that a skipped check is shown as skipped holds for `salon plan show` …", and leave the rest as it is. | 385512 |  |

## Stopped attempts

- plan attempt 1: began anew

## Texts that judged

- review attempt 2: role `3E357EACC4702827`, templates `D6FCBA3692F9235D`

## Checks

- check attempt 1: `plans` exited 1
- check attempt 2: `plans` exited 0
- check attempt 3: `plans` exited 0

## Tool calls

- plan attempt 1: `read_file` 54, `search_files` 93, `list_files` 17, `read_board` 1, `plan_note` 1, 2 refused
- plan attempt 2: `list_files` 4, `search_files` 34, `read_file` 17, `read_board` 1, `plan_note` 1, `post` 1, 1 refused
- review attempt 1: `read_file` 21, `search_files` 25
- plan attempt 3: `list_files` 1, `search_files` 11, `read_file` 13, `read_board` 1, `plan_note` 1
- review attempt 2: `read_file` 22, `search_files` 28, `list_files` 6, `read_log` 4, 1 refused

## Session compressions

- plan attempt 1: 2
- review attempt 2: 1

## Loops

- check back to plan, iteration 1
- review back to plan, iteration 1

## Friction

- refused: plan attempt 1: `read_file` refused 2 times: "whole does not go with line and lines. Choose part (optionally whole), line with lines, or after or offset with count."
- compressed: plan attempt 1: session compressed 2 times; tokens before each: 171027, 168879
- refused: plan attempt 2: `edit_file` refused once: "Give text that occurs exactly once in this file."
- refused: review attempt 2: `read_log` refused once: "The log of SAL-PL-96 has 1 part."
- review finding: review attempt 2: passed with findings: "- follow-up: SAL-PL-104d: "This holds for" names no subject   In `docs/salon/plans/SAL-PL-104-branch-checks-over-document-changes.md`, SAL-PL-104d says a skipped check is shown as skipped and never as passed, and then goes on "This holds for `salon plan show` …". The word "This" stands alone as the subject. The meaning is plain from the sentence before it, so no step would be built wrongly. Replace the start of the sentence with: "The rule that a skipped check is shown as skipped holds for `salon plan show` …", and leave the rest as it is."

## Files reported changed

- `docs/salon/plans/SAL-PL-104-branch-checks-over-document-changes.md`
