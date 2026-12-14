---
task: 20261214-1653-docs
address: SAL-TK-386
workflow: docs
stopped: gate
started: 2026-12-14T05:53:34Z
ended: 2026-12-14T06:14:38Z
branch: sal/tk-386
base: 056df1570d567d0a6b477faf021548c55bcdb590
tokens: 78402
by-model: claude-opus-5-5=28990, claude-sonnet-5-5=20422
budget: 0
---

# Task 20261214-1653-docs

## Task

> Give two plans titles that say what the plans are about. Change the titles only.
>
> The person said on 2026-12-14 of the title of SAL-PL-33, "One place makes each thing": "a failure of specificity. That could mean anything really." They approved the new title below the same day.
>
> 1. `docs/salon/plans/SAL-PL-33-one-place-makes-each-thing.md`: the first heading becomes `# Dependency injection, and fewer tests on real git`.
> 2. `docs/salon/plans/SAL-PL-31-time-goes-on-the-work.md`: "A step's time goes on the work" has the same fault. Read the plan, and write a title that names the part of the system the plan changes and what changes in it, with the usual technical terms, in about ten words or fewer. Nobody has chosen this title yet: say in your last message which one you wrote and why, so that the person can judge it at the gate.
>
> Do not rename the files, and change no step, mark, address or other line of either plan: SAL-PL-33 is approved and its tasks are running, and other plans refer to both by address. If another document calls either plan by its old title, change the title there too. The folders of finished tasks stay as they are.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| write | 1 | claude-sonnet-5-5 | passed: I changed the first heading of both plans and no other line.  - **SAL-PL-33** is now "Dependency injection, and fewer tests on real git", the title the person approved. - **SAL-PL-31** is now **"Step timeouts exclude queue waits; better test and check reporting"**. Nobody has chosen this title yet, so please judge it at the gate.  **Why that title for SAL-PL-31:** it names the parts the plan changes (step timeouts, test runs and check reports) and what changes in them. - "Step timeouts exclude queue waits" is the plainest single change (SAL-PL-31d). - "Better test and check reporting" covers stopped test calls, slow checks and failures the base commit already has (SAL-PL-31b, e, f, g). - The title is less exact about keeping test selections in the first tier and fixing the queue's time estimate (SAL-PL-31a, c). It leaves out reading cited logs (SAL-PL-31h), because naming all seven points would not fit in about ten words.  **Other documents:** my search for the old titles found no other document to change. A finished task's summary quotes the request "a step's time goes on the work", and I left it as it is. The file names still carry the old titles, as you asked.  **Plan notes not written:** I did not call `plan_note` for either plan, although this step's instructions ask for it. A call replaces the whole note, and I could not read the existing ones. A note about a title change would have wiped what the planning authors left for each plan's owner. | 20422 | b1b11f89 |
| review | 1 | claude-opus-5-5 | passed: - No fault that needs a correction. The diff changes line 1 of each plan and nothing else. No step, mark, address or file name is changed. - SAL-PL-33: the heading is exactly the title the person approved, `# Dependency injection, and fewer tests on real git`. - SAL-PL-31: the new title, "Step timeouts exclude queue waits; better test and check reporting", is ten words and agrees with the plan. The first half is SAL-PL-31d. The second half covers SAL-PL-31b, SAL-PL-31e, SAL-PL-31f and SAL-PL-31g. - For the person to judge at the gate, not a reason to fail: the second half of the SAL-PL-31 title is less specific than the first. "Better" does not say what changes in the reporting. A more exact title, slightly over the suggested length at twelve words, is "Step timeouts exclude queue waits, and checks report slowdowns and base failures". Both titles leave out SAL-PL-31a (test selections stay in the first tier), SAL-PL-31c (the queue's estimate) and SAL-PL-31h (reading cited logs). The author said openly that the title covers these poorly or not at all. - Other documents: I searched the worktree for both old titles, in any case and across line breaks. The only match is the request quoted in `docs/salon/tasks/20261214-0034-plan/summary.md`, a finished task's folder, which the task says to leave. The other plans that refer to these two do so by address. - The author did not call `plan_note`, and said why: a call replaces the whole note, and the author could not read the existing notes. That is the safer choice for a change of title. - Not verified: I could not run the build or the tests, and I did not look at how the new titles show on the page. | 57980 |  |

## Texts that judged

- review attempt 1: role `F8F8C9B6EB895510`, templates `3F42FF3CBB9DCE2A`

## Friction

- waited: 19 min in all to start or for the machine's resources
- review finding: review attempt 1: passed with findings: "- No fault that needs a correction. The diff changes line 1 of each plan and nothing else. No step, mark, address or file name is changed. - SAL-PL-33: the heading is exactly the title the person approved, `# Dependency injection, and fewer tests on real git`. - SAL-PL-31: the new title, "Step timeouts exclude queue waits; better test and check reporting", is ten words and agrees with the plan. The first half is SAL-PL-31d. The second half covers SAL-PL-31b, SAL-PL-31e, SAL-PL-31f and SAL-PL-31g. - For the person to judge at the gate, not a reason to fail: the second half of the SAL-PL-31 title is less specific than the first. "Better" does not say what changes in the reporting. A more exact title, slightly over the suggested length at twelve words, is "Step timeouts exclude queue waits, and checks report slowdowns and base failures". Both titles leave out SAL-PL-31a (test selections stay in the first tier), SAL-PL-31c (the queue's estimate) and SAL-PL-31h (reading cited logs). The author said openly that the title covers these poorly or not at all. - Other documents: I searched the worktree for both old titles, in any case and across line breaks. The only match is the request quoted in `docs/salon/tasks/20261214-0034-plan/summary.md`, a finished task's folder, which the task says to leave. The other plans that refer to these two do so by address. - The author did not call `plan_note`, and said why: a call replaces the whole note, and the author could not read the existing notes. That is the safer choice for a change of title. - Not verified: I could not run the build or the tests, and I did not look at how the new titles show on the page."

## Files reported changed

- `docs/salon/plans/SAL-PL-31-time-goes-on-the-work.md`
- `docs/salon/plans/SAL-PL-33-one-place-makes-each-thing.md`
