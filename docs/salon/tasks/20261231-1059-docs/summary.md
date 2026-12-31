---
task: 20261231-1059-docs
address: SAL-TK-1193
workflow: docs
stopped: gate
started: 2026-12-30T23:59:11Z
ended: 2026-12-31T00:10:00Z
branch: sal/tk-1193
base: 3c65827cea05452ab33d7a784ed5dff5f008f475
tokens: 494873
by-model: claude-opus-5-6=154536, claude-sonnet-5-6=185801
budget: 0
---

# Task 20261231-1059-docs

## Task

> Bring two passages of the concept `docs/salon/concepts/SAL-CN-7-plan.md` up to what salon does today. Both behaviours are built and merged; change no code. Check each sentence against the code before you write it, and correct what is said here if the code differs.
>
> 1. Under "Pause": the passage says that checks of a task's merge "that a pause holds" are recorded as held and run after Resume. A fork that holds the task (a choice put to the person that names the task, its plan or its step as waiting on the answer) does the same: the checks are recorded as held, and the server asks for them once no fork holds the task. `docs/salon/manual/server.md` says this in the list item "A held task stops at its next safe point", and `docs/salon/concepts/SAL-CN-20-merge-queue.md` names a pause or a fork together. Say it in the concept in a clause or a sentence, with a link to `../manual/server.md#the-desk` as the other concepts link "fork holds". Do not copy server.md's detail.
>
> 2. Under "Declined and ended": say what now holds for a plan declined after its approval, and for a step that comes after a declined plan. Task SAL-TK-1172 built it. Its review confirmed these facts:
> - A plan declined after its approval is declined to the plan check too, though its document stays in `docs/salon/plans/`.
> - A plan not yet approved is refused a step that comes after something the declined plan had not landed. So is a step that a change to an approved plan gives such a wait.
> - The declined plan had landed a step that was ticked when the plan was approved, or whose gate has landed. A tick made on its branch since then is not enough, even where a later landing carried that tick into the document.
> - A wait that an approved plan already holds is not refused. It is recorded as never to be met, and that plan's landings and changes go on.
> The section already says part of this for a plan declined before its approval, in its last paragraph. Fit the new facts in without saying anything twice, and keep the two cases easy to tell apart.
>
> Follow the repository's writing style in `docs/salon/styles/`. Done when both passages are true of the code as merged, nothing else in the document has changed its meaning, and links resolve.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| write | 1 | claude-sonnet-5-6 (high) | passed: I updated both passages in `docs/salon/concepts/SAL-CN-7-plan.md`. No code changed.  **Under "Pause"** I added one sentence, with the `fork holds` link to `server.md#the-desk`. It is narrower than the task's wording, because the code differs. A fork doesn't hold merge checks the way a pause does. It only ends their wait for a turn or for the machine, and then they are recorded as held and run once no fork holds the task. A check with nothing to wait for still runs under a fork.  **Under "Declined and ended"** I added one paragraph after the first, about a plan declined after its approval. The paragraph on plans declined before approval is unchanged. All your facts matched the code, with one exception that I wrote in:  - An approved plan's existing wait is still refused if it names a step that only the declined plan's branch holds. This happens when an approved change added the step and it never landed. The check then says it is not a step of that plan, and refuses changes to the waiting plan that keep the wait.  The statement that such a wait is recorded as never to be met was already in the section's first paragraph, so the new one refers back to it.  **Possible code tasks**, if either behaviour isn't what you want: - Make a fork hold merge checks as fully as a pause does. - Stop refusing the branch-only wait, and then remove that exception from the concept.  I had no shell, so both passages rest on reading the code, not on running it. The link target heading `## The Desk` exists in `server.md`. | 185801 | 6e7256e9 |
| review | 1 | claude-opus-5-6 (high) | passed: - follow-up: A fork stops merge checks only while they wait   The new sentence under "Pause" is right to be narrower than the task's wording. `CheckPlanBranchAsync` (src/Salon.Engine/Driver.cs:3315 and 3343) looks at `HoldsNow()`, which reads pauses alone (Driver.cs:4695). Only `WatchWaitAsync` (Driver.cs:3849), through `Stopped()`, sees a fork, and only while a check waits for its turn or its claim. So a check of a task's merge that waits for nothing still starts while a fork holds the task, where a pause would hold it. If a fork is meant to stop these checks as a pause does, that is a code task, and the concept's sentence then becomes simpler. - follow-up: A wait on a branch-only step blocks a plan's changes   The exception the author wrote at the end of the new paragraph under "Declined and ended" is true of the code. After the decline, `CurrentPlans.Read` takes the declined plan's document from the checkout, which lacks a step added on its branch. `Plans.CheckTogether` then passes over the declined-plan branch for an approved waiting plan and gives `UnknownStep`, and `PlanRuns.Refusals` refuses every change that keeps the wait, though the wait is already recorded as never to be met. The review of SAL-TK-1172 listed this as a follow-up too. Once the code is mended, the exception's sentence is to be removed from SAL-CN-7. | 309072 |  |

## Texts that judged

- review attempt 1: role `F8F8C9B6EB895510`, templates `8425C62CCAB4854F`

## Tool calls

- write attempt 1: `read_file` 16, `list_files` 1, `search_files` 27
- review attempt 1: `read_file` 30, `search_files` 25, `list_files` 1, `read_log` 1

## Friction

- waited: 6 min in all to start or for the machine's resources
- review finding: review attempt 1: passed with findings: "- follow-up: A fork stops merge checks only while they wait   The new sentence under "Pause" is right to be narrower than the task's wording. `CheckPlanBranchAsync` (src/Salon.Engine/Driver.cs:3315 and 3343) looks at `HoldsNow()`, which reads pauses alone (Driver.cs:4695). Only `WatchWaitAsync` (Driver.cs:3849), through `Stopped()`, sees a fork, and only while a check waits for its turn or its claim. So a check of a task's merge that waits for nothing still starts while a fork holds the task, where a pause would hold it. If a fork is meant to stop these checks as a pause does, that is a code task, and the concept's sentence then becomes simpler. - follow-up: A wait on a branch-only step blocks a plan's changes   The exception the author wrote at the end of the new paragraph under "Declined and ended" is true of the code. After the decline, `CurrentPlans.Read` takes the declined plan's document from the checkout, which lacks a step added on its branch. `Plans.CheckTogether` then passes over the declined-plan branch for an approved waiting plan and gives `UnknownStep`, and `PlanRuns.Refusals` refuses every change that keeps the wait, though the wait is already recorded as never to be met. The review of SAL-TK-1172 listed this as a follow-up too. Once the code is mended, the exception's sentence is to be removed from SAL-CN-7."

## Files reported changed

- `docs/salon/concepts/SAL-CN-7-plan.md`
