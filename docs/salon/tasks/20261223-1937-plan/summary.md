---
task: 20261223-1937-plan
address: SAL-TK-728
workflow: plan
stopped: gate
started: 2026-12-23T08:37:47Z
ended: 2026-12-23T08:52:21Z
branch: sal/tk-728
base: add13167ba8873255ee9a9a995a47d8b0acf6774
tokens: 418178
by-model: claude-opus-5-5=109904, claude-sonnet-5-5=198370
budget: 0
---

# Task 20261223-1937-plan

## Task

> # Plan: a waiting proposal starts one task, and its buttons show where they work
>
> The person asked for this plan on 2026-12-23, "Let's do it", of a proposal to mend what the reviews of SAL-PL-65, SAL-TK-711 and
> SAL-TK-712 left open. The points below come from those reviews and from reading `main`; nothing was run. Check each against
> `main` first. Leave out one that no longer holds, and say so in the plan.
>
> ## What was found
>
> 1. **A proposal can start two tasks.** `TaskLauncher` starts a detached `salon task` and waits for its answer. If the claiming
>    process dies after that and before the child writes `TaskStarted`, `ProposalAnswers.Settle` (`src/Salon.Engine/ForkAnswers.cs`)
>    finds no task and releases the claim. A start right after makes a second task once the child's log appears. The window is a
>    few seconds. The reviewer named two ways to close it: record the child's process in the claim, or let the child claim.
>    `DraftSends.Settle` was said to have the same shape: find whether it can send twice, and mend it only if it can.
> 2. **No test holds the calls to `Settle`** in `MachineCommands` before Start now, Drop wait and the follower's start. One that is
>    dropped would leave a proposal stuck and no test would fail. A first-tier test goes through `MachineCommands.AnswerAsync`.
> 3. **Start now and Drop wait show where they cannot be used.** `ProposalView.razor` draws them wherever `Answer` is set, and
>    `ConversationView.Parameters` always sets it. `CanAnswer` is given only to an open widget, so a waiting one never has it.
> 4. **The two buttons are hidden while the proposal waits.** The item is folded, and they appear only once it is opened. A held
>    proposal is open and shows them. Read `docs/salon/styles/layout.md` and say what fits: the page's words and rows cost the reader.
>    A review also saw the two buttons stacked. The markup has changed since, so look before planning anything for that.
>
> ## Bounds
>
> - About three or four tasks, each a whole behaviour a person could meet, with one gate. Do not split to make more tasks, and do
>   not join unlike things to make fewer.
> - Other plans are under way: SAL-PL-66 changes `Driver.cs`, `PlanRechecks.cs`, `PlanMoves.cs`, `Acts.cs`, `Program.cs` of the CLI and
>   `TaskDetail`'s checks; SAL-PL-67 changes `Events.cs`, the queue and `MachineBlock.razor`. Keep off those files. Where a step
>   cannot, make it wait for that plan's step by its full address.
> - An older build and this one read the same conversation logs. Say what each does with a claim the other wrote.
> - What needs the person to decide goes under "Open" as a question with your recommendation.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| plan | 1 | claude-sonnet-5-5 | passed: I wrote plan `SAL-PL-68` in `docs/salon/plans/SAL-PL-68-a-waiting-proposal-starts-one-task.md`. It has four tasks and a gate. I ran nothing and haven't run `salon plan check`; every claim comes from reading `main`.  **The four points against `main`** - **Two tasks from one proposal:** this holds. The claim names only the claiming process. `ProposalAnswers.Settle` releases it when that process is dead and no `TaskStarted` exists yet. - **No test holds the `Settle` calls in `MachineCommands`:** this holds. - **Start now and Drop wait shown where they can't be used:** this holds. `ProposalView` ignores `CanAnswer`, and `ConversationView` only sets `CanAnswer` for an open widget. - **Buttons hidden while the proposal waits:** this holds. A waiting proposal is folded, and a held one is open. - **The two buttons stacked:** I did not check. The plan's last step looks at the `waiting-proposals` scene before changing the layout.  **Steps** - **`SAL-PL-68a`** (large): the claim records the child process that starts the task. The launcher reports the child's process id and start time, and a second `ProposalClaimed` carries them. `Settle` first looks for a started task. It leaves the claim alone while the child lives with no task found. Otherwise it releases the claim as before. - **`SAL-PL-68b`** (small, after `a`): first-tier tests that each `Settle` call in `MachineCommands` is made, over a stale claim. - **`SAL-PL-68c`** (small, after `b`): find out whether `DraftSends` can send twice. It mends the fault only if there is one, and says why if it doesn't. - **`SAL-PL-68d`** (large, no wait): "Start now" and "Drop wait" move into the item header, drawn only where `CanAnswer` is set. It updates `layout.md` and `page.md`, and uses the `look` tool first. - **`SAL-PL-68e`**: the gate, after `c` and `d`.  **Choices and limits** - **Child recorded in the claim, not child claiming:** letting the child claim would change `Program.cs` and `Driver.cs`, which SAL-PL-66 changes. A very small window stays between starting the child and recording it, and the plan says so. - **Older and newer builds:** an older build's claim has no child and settles as it does now. A newer claim reads in an older build as a claim of the claimer alone, so that build has the same window as today and no worse. Step `a` tests that the event reader ignores the new fields. - **No waits on other plans:** the plan waits on neither SAL-PL-66 nor SAL-PL-67 and writes none of their files. - **Open:** a hung child that never writes `TaskStarted` keeps its proposal claimed. I recommend leaving it. This is the only item under Open, and I asked the person nothing.  I also left the owner a note with what was dropped and where trouble is likely. | 107050 | 08090fff |
| check | 1 | driver | failed: check failed: plans | 0 |  |
| plan | 2 | claude-sonnet-5-5 | passed: I shortened the titles of steps `b`, `c`, `d` and `e` in `SAL-PL-68` so the plan check should pass. Nothing else in the plan changed. I ran no checks, so `salon plan check` is untested on the new titles. I counted their lengths by hand. I also didn't re-read the plan's body this attempt.  The plan is in `docs/salon/plans/SAL-PL-68-a-waiting-proposal-starts-one-task.md`. The new titles are: - **`b`:** "Tests of `Settle` calls in commands." - **`c`:** "Draft sends settle a live claim." - **`d`:** "Proposal buttons move to the header." - **`e`:** "One task per proposal; buttons placed."  The title of `a` already fit and is unchanged.  **The plan as it stands.** It has four tasks and a gate. All the claims about the code come from reading `main`. - **`a` (large):** The claim records the child process that starts the task. `Settle` leaves a claim alone while that child is alive and no task has started. Otherwise it releases the claim as before. This closes the two-tasks window. - **`b` (small):** First-tier tests that each `Settle` call in `MachineCommands` is made. - **`c` (small):** Finds out whether `DraftSends` can send twice. It mends the fault only if there is one. - **`d` (large):** "Start now" and "Drop wait" move into the item header and are drawn only where an answer is possible. It updates `layout.md` and `page.md`, and uses `look` first on the `waiting-proposals` scene. That `look` also settles the reviews' report of stacked buttons, which I didn't check. - **`e`:** The gate.  **Limits.** - The plan waits on neither SAL-PL-66 nor SAL-PL-67, and no step writes the files they change. - An older build's claim has no child recorded and settles as it does today. - A newer claim read by an older build has the same window as today, no worse. - A very small window remains between starting the child and recording it. - A hung child that never writes `TaskStarted` keeps its proposal claimed. I recommend leaving that, and it is the only item under Open.  I did not call `plan_note` this attempt. The owner's note from the last attempt should still be in place. | 29011 | 02b7b0cd |
| check | 2 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | failed: - to fix: Open holds the person's call, and step a rests on it   The one entry under "Open" (a claim whose child lives and never writes `TaskStarted` stays claimed, with nothing to release it but the child's end) is behaviour only the person can settle: whether a hung start may hold a proposal for good. Step `SAL-PL-68a` builds exactly that behaviour ("Where none is found and the child lives, the claim stays"), so the step rests on an answer the person has not given. The entry also says it "changes nothing in the steps below", which is not so: another answer (such as a time after which `Settle` asks the person) would change how `Settle` is built in `SAL-PL-68a`. Ask the person and record the answer under "Decided" with their words and the date. Or make it a choice line, with the recommendation, and have `SAL-PL-68a` wait on it. - to fix: Step d names a layout.md line that does not exist   `SAL-PL-68d` puts buttons in the header of an answered (waiting) item. That breaks the rule in `docs/salon/styles/layout.md` lines 100–103: "Every pending item has one shape … Open, it has its buttons. Answered, it is one line with the answer and who gave it." The step says it "Updates the lines of `docs/salon/styles/layout.md` … that say where a waiting proposal's buttons are", but layout.md has no line about a waiting proposal's buttons. The rule that breaks is the one-shape line. The step should name that rule as the one it checked, and say that it changes that line to allow the exception: an answered proposal that waits keeps "Start now" and "Drop wait" in its header on a page that may write. `page.md`'s "Every pending item has one shape" bullet (line 480) says the same, so name it beside the "A proposal approved to wait" bullet. - to fix: Display title is a list of two parts and names no change   `Display title: Proposal claims and waiting buttons` joins two parts with "and" and does not say what changes in either. Propose something like `Display title: Waiting proposals start once, buttons shown`, or another short phrase that says the change and not only the parts. Smaller, and not a finding of its own: step `SAL-PL-68d` names "the stylesheet that holds `.pending header`". No such selector exists. It is `.widget.pending > header` in `src/Salon.UI/wwwroot/salon.css`, so name the file. - unverified: Order of TaskStarted against the driving line not traced   I confirmed that `TaskLauncher.LaunchAsync` begins the `--detached task` process itself, so the process it holds after `Begin` is the driver, as `SAL-PL-68a` needs. I confirmed that `Driver.cs:479` writes `Proposal` into `TaskStarted`, and that `Program.cs:776` writes the driving line. I did not trace whether `TaskStarted` reaches the log before or after the driving line, which the plan's finding 1 asserts. The fix in step a does not depend on the order. | 163126 |  |
| plan | 3 | claude-sonnet-5-5 | asked: I've put the one open decision to you as choice 194. The plan can't pass review until you answer it. I ran no checks, so `salon plan check` hasn't seen the plan since the title changes.  **Choice 194.** If the child that starts a proposal's task lives but never writes `TaskStarted`, may it hold the proposal claimed for good? Step `SAL-PL-68a` builds exactly that behaviour, so it depends on your answer. - **a (recommended):** Hold the claim until the child ends. A second task can never start, and a hung child keeps the proposal stuck until it is killed. - **b:** After a set time, ask you whether to release. This adds a time setting and a question on the page to step `a`. - **c:** Release after a set time. A slow child could then give a second task, which this plan is meant to prevent.  Once you answer, I'll record it under "Decided" as `**Choice 194 of SAL-TK-728: <title>.**` with your words and the date, and remove the "Open" entry. If you pick b or c, I'll change step `SAL-PL-68a` to match. I haven't yet removed the entry's false line that the question "changes nothing in the steps below", because I'm waiting on your answer.  **Changes this attempt:** - **Display title:** it is now `Waiting proposals start once, buttons shown`. - **Step `SAL-PL-68d`:** it names the rule it breaks, which is "Every pending item has one shape" in `docs/salon/styles/layout.md` (lines 100–103).   - It also says it changes that line to allow one exception: an answered proposal that waits keeps "Start now" and "Drop wait" in its header on a page that may write.   - It makes the same change to the matching bullet in `docs/salon/manual/page.md`, beside the "A proposal approved to wait" bullet.   - It names the style rule `.widget.pending > header` in `src/Salon.UI/wwwroot/salon.css`.   - I removed the false claim that layout.md has a line about a waiting proposal's buttons.  **The plan as it stands:** - **`a` (large):** the claim records the child process that starts the task. `Settle` leaves a claim alone while that child lives and no task has started. - **`b` (small):** first-tier tests that each call to `Settle` in `MachineCommands` is made. - **`c` (small):** finds out whether `DraftSends` can send twice, and mends it only if it can. - **`d` (large):** the two buttons move into the item header and are drawn only where an answer is possible. It starts with a `look` at the `waiting-proposals` scene, which also settles the reviews' report of stacked buttons. - **`e`:** the gate.  **What I couldn't verify:** - **Event order.** I did not trace whether `TaskStarted` reaches the log before or after the driving line. Step `a` doesn't depend on the order. - **Stacked buttons.** Whether the buttons still stack is left to `d`'s `look`. - **Older builds.** An older build's claim has no child recorded and settles as it does today. A newer claim read by an older build has the same window as today, no worse. - **Remaining window.** A very small window stays between starting the child and recording it.  The plan waits on neither SAL-PL-66 nor SAL-PL-67, and no step writes the files they change. I did not call `plan_note` this attempt, so the note from the first attempt should still stand. I have not called `send_report` either. | 34157 | 946af50a |
| plan | 4 | claude-sonnet-5-5 | passed: I recorded your answer to choice 194 in the plan. I ran no checks, so `salon plan check` hasn't seen the plan since this edit.  **What changed this attempt:** - Under "Decided" there is now an entry headed `**Choice 194 of SAL-TK-728: A hung child may hold its proposal.**`. It quotes your answer: cowtrix, 2026-12-23, option a, "Hold until the child ends". It says `Settle` leaves a claim alone while its child lives and no task is found, and that no time limit is added. - The "Open" entry is gone. The section now reads "Nothing is open.". - I replaced the plan note with a shorter one for the agent that will own the plan. I sent the report with verdict `done`.  **The plan as it stands:** - **Display title:** `Waiting proposals start once, buttons shown`. The plan's file is `docs/salon/plans/SAL-PL-68-a-waiting-proposal-starts-one-task.md`. - **`SAL-PL-68a` (large):** the claim records the child process that starts the task. `Settle` leaves a claim alone while that child lives and no task has started. Step `SAL-PL-68a` already builds what option a says, so it needed no change. - **`SAL-PL-68b` (small):** first-tier tests that each call to `Settle` in `MachineCommands` is made. It waits on `SAL-PL-68a`. - **`SAL-PL-68c` (small):** finds out whether `DraftSends` can send twice and mends it only if it can. It waits on `SAL-PL-68b`. - **`SAL-PL-68d` (large):** it starts with a `look` at the `waiting-proposals` scene. It then moves "Start now" and "Drop wait" into the item header, drawn only where an answer is possible. It also changes the "Every pending item has one shape" line in `docs/salon/styles/layout.md` and the matching bullet in `docs/salon/manual/page.md`. The exception is an answered proposal that waits, which keeps both buttons in its header on a page that may write. It waits on nothing. - **`SAL-PL-68e`:** the gate, after `SAL-PL-68c` and `SAL-PL-68d`. - **Older builds:** an older build's claim has no child recorded and settles as it does today. A newer claim read by an older build has the same window as today, no worse. - **Other plans:** the plan waits on neither SAL-PL-66 nor SAL-PL-67, and no step writes the files they change.  **What I could not verify:** - **Event order:** I did not trace whether `TaskStarted` reaches the log before or after the driving line. Step `SAL-PL-68a` doesn't depend on the order. - **Stacked buttons:** whether the buttons still stack is left to the `look` in `SAL-PL-68d`. - **Remaining window:** a very small window stays between starting the child and recording it. - **Plan check:** the title and step edits from earlier attempts have not been checked by `salon plan check` either. | 28152 | 16d98560 |
| check | 3 | driver | passed: checks passed | 0 |  |
| review | 2 | claude-opus-5-5 | passed: - unverified: Order of TaskStarted against the driving line not traced   Finding 1 of the plan says the child writes `TaskStarted` after the claimer is told it is driving. I did not trace that order through `Program.cs` and `Driver.cs`. Step `SAL-PL-68a` does not depend on it: `Settle` keeps the claim while the recorded child lives, whichever line is written first. | 56682 |  |

## Texts that judged

- review attempt 2: role `645E25950B6D92F7`, templates `8A8419E08A0AEE09`

## Checks

- check attempt 1: `plans` exited 1
- check attempt 2: `plans` exited 0
- check attempt 3: `plans` exited 0

## Tool calls

- plan attempt 1: `search_files` 17, `read_file` 16, `list_files` 1, `plan_note` 1, 1 refused
- plan attempt 2: `list_files` 1, `search_files` 1
- review attempt 1: `read_file` 12, `search_files` 18
- plan attempt 3: `read_file` 1, `search_files` 2
- plan attempt 4: `list_files` 1, `read_file` 1, `plan_note` 1
- review attempt 2: `read_file` 2, `search_files` 3

## Loops

- check back to plan, iteration 1
- review back to plan, iteration 1

## Friction

- refused: plan attempt 1: `read_file` refused once: "More than one match. The first two start on lines 82 and 86. Give a longer anchor or read by line."
- review finding: review attempt 2: passed with findings: "- unverified: Order of TaskStarted against the driving line not traced   Finding 1 of the plan says the child writes `TaskStarted` after the claimer is told it is driving. I did not trace that order through `Program.cs` and `Driver.cs`. Step `SAL-PL-68a` does not depend on it: `Settle` keeps the claim while the recorded child lives, whichever line is written first."

## Files reported changed

- `docs/salon/plans/SAL-PL-68-a-waiting-proposal-starts-one-task.md`
