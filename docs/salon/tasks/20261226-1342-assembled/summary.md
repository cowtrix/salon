---
task: 20261226-1342-assembled
address: SAL-TK-922
workflow: assembled
stopped: gate
started: 2026-12-26T02:42:42Z
ended: 2026-12-26T02:58:51Z
branch: sal/tk-922
base: 144f5537581ceedc196605ff5c29d194a450a7fe
tokens: 281923
by-model: claude-opus-5-6=87382, claude-sonnet-5-6=107159
budget: 0
---

# Task 20261226-1342-assembled

## Task

> A reviewer must not send work back for a proof that no agent in the task can give. Such a finding goes to the person at the gate and spends no attempt. Plans must also stop asking steps for such proofs.
>
> **What happened (the user's account, 2026-12-26, in another project)**
>
> Plans wrote steps such as "done when redraws.mjs passes", a browser script run by node. No step has a tool that runs a node script. One task used up its loop limit on that alone, with nothing else for its author to do. Six others carry the finding "not run, no shell".
>
> **What the code says now**
>
> - A step that an agent runs has no shell. `PromptBuilder.Tools` in `src/Salon.Core/PromptBuilder.cs` lists what it has: file tools, and where the project sets them `build`, `test`, `report` and `look`.
> - In the same file, the reviewer's part under "Your verdict" gives three kinds of finding. `to fix` is "something wrong that must be mended" and `unverified` is "something you could not check". A `fail` needs a `to fix` finding. Nothing says which kind a proof is that the task asks for and nobody could run.
> - A failed review sends the author back through the loop, and `Planner.Next` in `src/Salon.Core/Planner.cs` escalates when the loop's limit is used up.
> - `src/Salon.Core/Texts/plan.md` tells a planner to say how the work is shown to be correct. It does not say that something in the workflow must be able to show it. `src/Salon.Core/Texts/review-plan.md` does not check it.
>
> **What is wanted**
>
> 1. The reviewer is told: where the task asks for a proof that neither the reviewer's tools, the author's tools nor the workflow's checks can give, its absence is an `unverified` finding and never a `to fix`, and is no reason to fail the work. The finding names what the person is to run and what result to expect. A fault that the reviewer finds by reading is still `to fix`, and so is a proof that the author could have given with its tools and did not. The words also hold for a reviewer that has no report tool, which writes its findings as text.
> 2. The author is told: where the task asks for a proof that none of its tools can give, do the rest of the work, do not claim the proof, and report it as `unverified` with what the person is to run. That alone is no reason to call `cannot_do`.
> 3. `plan.md` says that what shows a step to be correct is something the step's tools or a check of its workflow can run. The checks are in the repository's `docs/salon/salon.json`, and the workflow's check step names which of them run. A proof that only a person can give is put at a gate or in a `human` step. A script that should run every time belongs in a check that the workflow runs.
> 4. `review-plan.md` makes a step that asks for a proof which nothing in its workflow can run a finding.
> 5. `docs/salon/manual/workflows.md` says the reviewer's rule where it describes the kinds of finding, in the paragraph that begins "A reviewer answers with a verdict".
>
> Keep the words short, plain and in the style of the text around them. These texts go to agents of every project, so name no file or script of the project above. Change no behaviour of the loops, the verdict or the report tool, and add no tool or setting.
>
> Write no test that only repeats the wording. Mend existing tests that compare the changed text.
>
> It is done when a reviewer given only its prompt can tell which kind the missing browser script is, the author's and the reviewer's texts agree, and the manual says the same. Quote the new sentences in your account.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-6 (high) | passed: All five changes are in. The build passed and the selected first-tier tests pass.  **Reviewer** (new `Texts/review-proof.md`, shown under "Your verdict" with or without the report tool):  > No agent of the task has a shell. Only a tool of a step, or a check of the workflow, runs a program. > > A task may ask for a proof that neither your tools, the author's tools nor the workflow's checks can give. Where such a proof is missing, report an `unverified` finding and never a `to fix` finding. The missing proof is no reason to fail the work. In the finding, name what the person is to run and what result to expect. > > A fault that you find by reading is still `to fix`. A proof that the author could have given with a tool, and did not give, is also `to fix`.  **Author** (new `Texts/author-proof.md`, under the heading "A proof you cannot give"):  > No agent of the task has a shell. Where the task asks for a proof that none of your tools can give: > - Do the rest of the work. > - Do not claim the proof. > - Report the proof as `unverified`, with what the person is to run and what result to expect. > - Where a check of the workflow gives the proof, name the check in place of a run by the person. > - The missing proof alone is no reason to call `cannot_do`.  The last line appears only where the author has `cannot_do`. The check line is my addition: without it, an author would ask the person to run something a check already runs.  **`plan.md`:**  > A proof that a step asks for is something that the step's tools, or a check of the step's workflow, can run. No agent has a shell. > - The checks are in the repository's `docs/salon/salon.json`. The check step of a workflow names which checks run. > - Put a proof that only a person can give at a gate or in a `human` step. > - A script that is to run every time belongs in a check that the workflow runs. No task may write `salon.json`, so a `human` step adds a new check.  The final sentence is also mine. It stops a plan asking a task to add a check, which salon would refuse.  **`review-plan.md`:**  > A step that asks for a proof which nothing in the step's workflow can run is a finding. No agent has a shell, so only a tool of the step or a check runs a program. The checks are in the repository's `docs/salon/salon.json`, and the check step of a workflow names which checks run. A proof that a gate or a `human` step asks of the person is not a finding.  **Manual** (`workflows.md`, in the paragraph beginning "A reviewer answers with a verdict"):  > Where the task asks for a proof that neither the reviewer's tools, the author's tools nor the workflow's checks can give, the missing proof is an `unverified` finding and never a `to fix`, and is no reason to fail the work. The finding names what the person is to run and what result to expect. A fault the reviewer finds by reading is still `to fix`, and so is a proof the author could have given with its tools and did not. A reviewer without `send_report` is told the same and writes the finding as text. An author asked for a proof that none of its tools can give does the rest of the work, does not claim the proof and reports it as `unverified` with what the person is to run. The missing proof alone is no reason to call `cannot_do`.  I changed one existing test, in `ContinuedPromptTests`, so that it expects the new author heading to be left out when an author goes on in its session. I added no tests, since any would only repeat the wording.  **Not verified:** no real reviewer, author or planner has been run on the new words. I also did not run the process tier.  **Still open:** a task whose whole work is such a proof will still stop, because an author step that changes nothing counts as failed. Changing that was outside this task. | 107159 | 856ddb3c |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-6 (high) | passed: - unverified: No live reviewer has judged by the new proof words   I checked by reading, and the first-tier prompt tests I ran pass. That the words change what a model decides is not shown, and no step has a tool that runs `salon eval`. The person may run, from a build of this branch, `salon eval review --provider <provider> --model <model> --budget <weighted tokens>`, which spends tokens. Expect no case to do worse than before the change: planted faults are still failed as `to fix`. From their names, none of the present review cases is about a proof that nobody can run, so this run shows only that the new words did no harm. - follow-up: Add a review eval case for a proof nobody can run   `src/Salon.Eval/Cases/review/` has no case named for this. A case whose task asks for a browser script to pass, with sound code and no tool or check that runs the script, would show whether a reviewer passes the work with an `unverified` finding. A twin where the author had `test` and did not use it would show that `to fix` still holds. - follow-up: Manual omits the author's line on workflow checks   `src/Salon.Core/Texts/author-proof.md` tells the author to name the check, in place of a run by the person, where a check of the workflow gives the proof. The paragraph in `docs/salon/manual/workflows.md` says only that the author reports the proof with what the person is to run. The two do not conflict on the kind of finding, so this need not hold the change. One clause in the manual would complete it. | 174764 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `BFAD72F19A2892B0`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 11,202 tests passed

## Tool calls

- implement attempt 1: `read_file` 15, `list_files` 1, `search_files` 17, `build` 1, `test` 2, 1 refused
- review attempt 1: `read_file` 9, `search_files` 14, `list_files` 2, `test` 2

## Friction

- refused: implement attempt 1: `search_files` refused once: "Give up to 16 terms, before and after from 0 to 20, a positive limit and up to 200 characters for include."
- review finding: review attempt 1: passed with findings: "- unverified: No live reviewer has judged by the new proof words   I checked by reading, and the first-tier prompt tests I ran pass. That the words change what a model decides is not shown, and no step has a tool that runs `salon eval`. The person may run, from a build of this branch, `salon eval review --provider <provider> --model <model> --budget <weighted tokens>`, which spends tokens. Expect no case to do worse than before the change: planted faults are still failed as `to fix`. From their names, none of the present review cases is about a proof that nobody can run, so this run shows only that the new words did no harm. - follow-up: Add a review eval case for a proof nobody can run   `src/Salon.Eval/Cases/review/` has no case named for this. A case whose task asks for a browser script to pass, with sound code and no tool or check that runs the script, would show whether a reviewer passes the work with an `unverified` finding. A twin where the author had `test` and did not use it would show that `to fix` still holds. - follow-up: Manual omits the author's line on workflow checks   `src/Salon.Core/Texts/author-proof.md` tells the author to name the check, in place of a run by the person, where a check of the workflow gives the proof. The paragraph in `docs/salon/manual/workflows.md` says only that the author reports the proof with what the person is to run. The two do not conflict on the kind of finding, so this need not hold the change. One clause in the manual would complete it."

## Files reported changed

- `docs/salon/manual/workflows.md`
- `src/Salon.Core/PromptBuilder.cs`
- `src/Salon.Core/Texts/author-proof.md`
- `src/Salon.Core/Texts/plan.md`
- `src/Salon.Core/Texts/review-plan.md`
- `src/Salon.Core/Texts/review-proof.md`
- `tests/Salon.Core.Tests/ContinuedPromptTests.cs`
