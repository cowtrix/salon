---
task: 20261231-1418-plan
address: SAL-TK-1210
workflow: plan
stopped: gate
started: 2026-12-31T03:18:23Z
ended: 2026-12-31T03:30:42Z
branch: sal/tk-1210
base: 5ac0f2301c6935bc414f13d0365bb634a9a0e473
tokens: 1006857
by-model: claude-opus-5-6=326651, claude-sonnet-5-6=353555
budget: 0
---

# Task 20261231-1418-plan

## Task

> Work at the head of a repository branch's merge queue gets machine time first, and a gate that asks for approval again says why.
>
> The person's friction brief of 2026-12-31 reports it, observed on SAL-PL-110, gate b. The points below were checked by reading code and logs at main `6c9bd8be443e`; nothing was run.
>
> ## 1. The head's commands wait like everyone else's
>
> All merges into a branch wait on the head of its merge queue (SAL-CN-20), so each minute the head waits for the machine delays every holder behind it. The head's mend already starts over the `running` limit for this reason. Its commands get no such help.
>
> - `ResourceQueue` (`src/Salon.Engine/ResourceQueue.cs`) orders waiters only by `QueueOrder` (`src/Salon.Core/QueueOrder.cs`): time asked plus four times the expected length, at most ten minutes. `ResourceRequest` and `QueueEntry` hold nothing that says the asker is a head.
> - Requests are made in `src/Salon.Engine/PlanBranches.cs` (about line 97) and `src/Salon.Engine/StepTools.cs` (about line 861). The merge queues are in `src/Salon.Engine/MergeQueue.cs`, `merge-queues.json` in the same data folder.
> - Evidence, `docs/salon/tasks/20261231-1241-reviewed/events.jsonl` (SAL-TK-1205, a mend for SAL-PL-110): its build check at seq 57 joined at place 9 of 9 and waited 1,225 s (seq 58: 616 s for the machine's free memory, 605 s for processors). Its other five waits, 40 to 85 s each, were at place 1 or 2. So going first would have shortened the long wait, not removed it: commands already running still have to end.
>
> Wanted: a command that works for the head of a repository branch's merge queue is taken before the other waiters. That covers the checks of a plan at the head, the mend that head waits for (its agent's calls and its check steps), and a task of no plan at the head. Nothing running is stopped for it.
>
> To settle in the plan:
> - A holder can become the head, or stop being it, while its command already waits.
> - One head's commands among another repository's: the machine's queue is shared by all repositories.
> - `QueueOrder` promises that no waiter is passed for ever. Say what is still promised.
> - The place an agent is told, the forecast of its wait (`QueueForecast`) and the page's list must follow the new order.
> - Salons of an older build share `resource-queue.json`, and must still read it.
> - The heads of queues for plans' own branches (SAL-PL-105f, built on that plan's branch and not yet landed) hold up only their plan. Say whether they count; the brief asks only for the repository's branch.
>
> SAL-CN-6 and SAL-CN-20 are to say the rule.
>
> ## 2. A gate that asks again does not say why
>
> The person approved SAL-PL-110's gate b, and over two hours later it asked again with no reason given. The approval had been withdrawn at a merge conflict by a server from before SAL-PL-105. A conflict no longer withdraws an approval, but these still do: a mend that escalates or is declined, checks that fail, a commit made by hand on the plan's branch, a choice newly open, a step written, a plan change that touches the gate.
>
> - `PlanLandingView`, made by `LandingOf` in `src/Salon.Core/PlanView.cs`, holds nothing of an earlier approval.
> - The log has the facts. `LandingWithdrawn` has a `Reason`; other events clear `PlanState.Approving` as they are folded in `src/Salon.Core/PlanRun.cs`, and `BranchConflicted` says `approvalStands`. Only the plan's summary (`src/Salon.Core/PlanSummary.cs`) puts a `LandingWithdrawn` in words, among the files read.
>
> Wanted: where a gate was approved since the plan's last landing and that approval was withdrawn, the page's view of the gate and `salon plan show` say that it was approved, when, and in one plain sentence why it asks again. The same is said while the plan is still on its way back to the gate. A log written by an older build, as SAL-PL-110's is (`docs/salon/plan-runs/SAL-PL-110/events.jsonl`, seq 23 to 43), gives the reason too. A gate shown for the first time says nothing new. `docs/salon/styles/layout.md` rules where it stands on the page.
>
> ## Not in this plan
>
> - **The order of places in the merge queue.** Whether approved landings go before gates still being prepared is put to the person apart from this. Do not decide it, ask it or build on an answer. If they change it, the change is asked of this plan's owner.
> - **Checks run twice on one commit after a mend** (SAL-PL-110, seq 34 to 37). SAL-PL-104a and SAL-PL-104c fix it on that plan's branch, which has not landed.
>
> ## Done when
>
> - Tests show a head's command taken before waiters that asked earlier, also where the holder becomes the head while its command waits; a holder that is no longer the head loses that; a running command is left alone; and with no head waiting the order is as today.
> - Tests show the reason for each way an approval is withdrawn, for an old log, and none at a first showing.
> - The manual and the concepts say both.
>
> SAL-PL-105 (gate g open) and SAL-PL-104 (gate e open) change some of the same files, so check both branches.
>
> Write this line in the plan's document, on a line of its own:
>
> Specialist: friction

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| plan | 1 | claude-sonnet-5-6 (high) | passed: I wrote the plan in `docs/salon/plans/SAL-PL-118-queue-heads-first-gates-say-why.md`. No code changed and nothing was run; the `plans` check comes next.  **The steps** - **a:** the machine queue takes a merge-queue head's commands first. - **b** (after a): a head also goes next in the line for a check's turn. - **c:** a gate whose approval was withdrawn says when it was approved and why it asks again, on the page and in `salon plan show`. - **d:** one gate that lands all three.  **What I decided that you might want to change** - **Which heads count:** only heads of the repository branch's queue, not of queues for plans' own branches. - **Waiting can last:** a command that isn't a head's is passed for as long as head commands keep arriving. I added no age limit. - **Older salons:** they can still read the queue file, but order by their own rule and may pass a head. - **Check turns:** your brief didn't mention this second line, and I included it as step b. - **Old logs:** this may fall short of your "one plain sentence". Where an older log recorded a withdrawal with its own reason, that text is shown as written. It can be two sentences, or include a commit hash or a command. - **No note:** your own send back, revert or decline shows none.  No step waits on SAL-PL-105 or SAL-PL-104, though they share files. Whichever lands second has to keep the other's behaviour.  **What I couldn't check** - **SAL-PL-110's log:** the file isn't in this worktree. That its approval was cleared by the conflict record comes from reading the code. The plan covers both kinds of record that could have done it. - **The other branches:** I judged the overlaps from the SAL-PL-105 and SAL-PL-104 plan documents here, not from their branches' code.  A post on the project board says you've asked SAL-PL-105 to change the order of places in the merge queue. This plan leaves that order alone and treats whatever the queue puts first as the head. | 314017 | 30e8cd4f |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-6 (high) | failed: - to fix: SAL-PL-118b leaves architecture.md out   `docs/salon/manual/architecture.md`, "Sharing the machine", describes the turn line that SAL-PL-118b changes: "Such runs take turns, in the order asked, one at a time for each repository and check name". Once a head's run is served before runs that asked earlier, the sentence is false. SAL-PL-118b says only that SAL-CN-6 states the rule, and its `Files:` item does not list `architecture.md`. SAL-PL-118a changes that document only "where the queue's order is described", which is the paragraph before, on the machine's queue. Have SAL-PL-118b say that it updates the check-turn paragraph of `architecture.md`, and add the file to its `Files:` item. SAL-PL-118b already comes after SAL-PL-118a, so the shared file needs no new wait. - to fix: SAL-PL-118c misses 'one plain sentence' for old logs   "Decided" quotes the person: the page and `salon plan show` say "in one plain sentence why it asks again", and "A log written by an older build [...] gives the reason too". Under "Why a gate asks again" the author chooses to show an older `LandingWithdrawn.Reason` as written, "which may hold a commit's hash or a command". The writers confirm that these are not plain sentences: `PlanBranches.cs` and `PlanLandings.cs` write "<branch> is at <hash>, and what was approved is <hash>.", and `Unanswered` in `PlanLandings.cs` writes two or three sentences with a `salon plan answer` command. So the plan does not deliver what its own "Decided" records, and the person was not asked. Give an older `LandingWithdrawn` a plain sentence too, for instance one per known form of `Reason` and one general sentence for the rest, and have the test for older logs in SAL-PL-118c catch a hash or a command in the note. - to fix: What LandingOf gives today is misstated   "What is there already" says that `LandingOf` in `src/Salon.Core/PlanView.cs` "gives no landing while the gate is not shown". It uses `PlanState.DisplayedAt(tip)`, which falls back to `Approving` where no landing is shown at the tip. An approved landing whose gate is no longer shown, as after `BranchTookIn` or a `BranchConflicted` with `approvalStands`, therefore still gives a `PlanLandingView`, with `Waits` false and `Approved` true. `salon plan show` has the matching branch, "The landing at gate … is approved and not merged". Say that `LandingOf` gives no landing where the gate is neither shown at the tip nor approved. That is the case SAL-PL-118c needs, since the note must show there without a landing. - to fix: The display title is a list of two features   `Display title: Queue heads first, gates say why` repeats the two features of the heading, joined by a comma. The line is there to give the change in a few words where the heading lists several features, and may not itself be a list. Proposed: `Display title: Smoother landings`, or another short phrase that covers both the shorter wait at the head and the explained second asking. - unverified: Overlap with the SAL-PL-104 and SAL-PL-105 branches   The task asks that both branches be checked. The author judged the overlap from the two plan documents in this worktree, and I could read only those documents and the code here, not the branches' code. From the documents, SAL-PL-105f gives places in a plan's own branch queue to tasks of that plan, which fits the plan's statement that no command names such a holder. To settle it, the person can compare `PlanBranches.cs`, `Driver.cs`, `MergeQueue.cs` and `PlanRun.cs` on both plans' branches with main, and should find no change to how a machine claim is asked for or to which events clear `Approving`. | 322134 |  |
| plan | 2 | claude-sonnet-5-6 (high) | passed: I wrote the plan in `docs/salon/plans/SAL-PL-118-queue-heads-first-gates-say-why.md`, displayed as "Smoother landings". No code changed and nothing was run.  **The steps** - **a:** the machine queue takes a merge-queue head's commands first. - **b** (after a): a head also goes next in the line for a check's turn. - **c:** a gate whose approval was withdrawn says when it was approved and why it asks again, on the page and in `salon plan show`. - **d:** one gate that lands all three.  **What I decided that you might want to change** - **Which heads count:** only heads of the repository branch's queue, not of queues for plans' own branches. - **Waiting can last:** a command that isn't a head's is passed for as long as head commands keep arriving. I added no age limit. - **Older salons:** they can still read the queue file, but order by their own rule and may pass a head. - **Check turns:** your brief didn't mention this second line, and I included it as step b. - **Old logs:** a withdrawal recorded by an older build gets a short sentence chosen from the form of its recorded reason, so no commit hashes or commands show. An unrecognised reason with nothing else to go on reads only "Salon withdrew the approval." - **No note:** your own send back, revert or decline shows none.  No step waits on SAL-PL-105 or SAL-PL-104, though they share files. Whichever lands second has to keep the other's behaviour.  **Changed since the review** - Old logs now get plain sentences instead of the recorded reason as written. The one exception is the reason about a failed or abandoned mend, which is already plain. - Step b now also updates the check-turn paragraph in `architecture.md`. - I corrected what the plan view shows today: an approved landing still appears there when its gate is no longer shown. - I replaced the two-part display title.  **What I couldn't check** - **SAL-PL-110's approval:** its log shows the merge conflict at gate b after the gate was shown, but no approval or withdrawal line. How the approval was cleared comes from reading the code; the plan covers both kinds of record that could have done it. - **The other branches:** I judged the overlaps from the SAL-PL-105 and SAL-PL-104 plan documents and the code here, not from their branches. To settle it, compare `PlanBranches.cs`, `Driver.cs`, `MergeQueue.cs` and `PlanRun.cs` there with main.  A post on the project board says you've asked SAL-PL-105 to change the order of places in the merge queue. This plan leaves that order alone and treats whatever the queue puts first as the head. | 39538 | 00b3129c |
| check | 2 | driver | passed: checks passed | 0 |  |
| review | 2 | claude-opus-5-6 (high) | passed: - unverified: The SAL-PL-104 and SAL-PL-105 branches were not read   The task asks that both branches be checked. Neither the author nor I could read the branches' code. The plan's statement that no step has to wait on SAL-PL-104 or SAL-PL-105 rests on the two plan documents and on the code in this worktree. To settle it, the person can compare `PlanBranches.cs`, `Driver.cs`, `MergeQueue.cs` and `PlanRun.cs` on both plans' branches with main. Expected: no change to how a command asks for a claim, to who holds a place in the repository branch's merge queue, or to which events clear `PlanState.Approving`. - unverified: SAL-PL-110's lost approval was not seen in its log   SAL-PL-118c rests on an older log giving the reason. `docs/salon/plan-runs/SAL-PL-110/events.jsonl` is not in the worktree, and `read_log` prints no line for a `LandingApproved` and none saying whether a conflict kept the approval. The log shows a conflict at 2026-12-31 00:32:19Z after the landing's checks passed, and no `LandingWithdrawn`, which fits a `BranchConflicted` without `approvalStands`. The person can search seq 23 to 43 of that file. Expected: a `landingApproved` for gate b before that `branchConflicted`, and no `approvalStands` on the `branchConflicted`. SAL-PL-118c covers that form. | 331168 |  |

## Texts that judged

- review attempt 2: role `3E357EACC4702827`, templates `2335C7A7A982841B`

## Checks

- check attempt 1: `plans` exited 0
- check attempt 2: `plans` exited 0

## Tool calls

- plan attempt 1: `read_file` 38, `search_files` 34, `list_files` 5, `read_log` 1, `read_board` 1, `plan_note` 1, 1 refused
- review attempt 1: `read_file` 19, `search_files` 23, `read_log` 1
- plan attempt 2: `read_file` 3, `search_files` 7, `read_log` 1, `plan_note` 1
- review attempt 2: `read_file` 16, `search_files` 33, `read_log` 1, `list_files` 1

## Session compressions

- plan attempt 1: 1

## Loops

- review back to plan, iteration 1

## Friction

- refused: plan attempt 1: `read_file` refused once: "Give a path listed by list_files."
- review finding: review attempt 2: passed with findings: "- unverified: The SAL-PL-104 and SAL-PL-105 branches were not read   The task asks that both branches be checked. Neither the author nor I could read the branches' code. The plan's statement that no step has to wait on SAL-PL-104 or SAL-PL-105 rests on the two plan documents and on the code in this worktree. To settle it, the person can compare `PlanBranches.cs`, `Driver.cs`, `MergeQueue.cs` and `PlanRun.cs` on both plans' branches with main. Expected: no change to how a command asks for a claim, to who holds a place in the repository branch's merge queue, or to which events clear `PlanState.Approving`. - unverified: SAL-PL-110's lost approval was not seen in its log   SAL-PL-118c rests on an older log giving the reason. `docs/salon/plan-runs/SAL-PL-110/events.jsonl` is not in the worktree, and `read_log` prints no line for a `LandingApproved` and none saying whether a conflict kept the approval. The log shows a conflict at 2026-12-31 00:32:19Z after the landing's checks passed, and no `LandingWithdrawn`, which fits a `BranchConflicted` without `approvalStands`. The person can search seq 23 to 43 of that file. Expected: a `landingApproved` for gate b before that `branchConflicted`, and no `approvalStands` on the `branchConflicted`. SAL-PL-118c covers that form."

## Files reported changed

- `docs/salon/plans/SAL-PL-118-queue-heads-first-gates-say-why.md`
