---
task: 20261219-1758-reviewed
address: SAL-TK-624
workflow: reviewed
steps: SAL-PL-55d
stopped: reviewed
started: 2026-12-19T06:58:25Z
ended: 2026-12-19T07:06:21Z
branch: sal/tk-624
base: 459407bde343855f3ed818e6dfc3a185b827cd8e
tokens: 268184
by-model: claude-opus-5-5=83035, claude-sonnet-5-5=102114
budget: 0
---

# Task 20261219-1758-reviewed

## Task

> Read `docs/salon/plans/SAL-PL-55-resolve-profiles-in-preview.md` first: "What a trial means", "Where to compare" and "Verification". They are the contract for this step.
>
> ## Wanted
>
> A function that compares one workflow as ordinary selection gives it with the same workflow under a resolved profile. Its inputs are the parsed workflow, its source, a `SalonConfig` already read, and a `ProfileResolution`. Both sides use that same workflow and configuration. It does not start the driver, contact a provider, run a check or write anything. Put values, the applying of choices and the comparing in `Salon.Core`; put the calls to binding and start checks in `Salon.Engine`. Add no command: that is step e.
>
> In order:
> 1. **Ordinary side.** Describe the workflow as given, with all its assignments, through `OrdinarySelection.Describe`. If it is refused, stop: the result is a failure of the ordinary side, whatever the profile proposes.
> 2. **Choices.** Each supplied step must exist and be a `Verify` step. If not, refuse, naming the step and the supplying plugin.
> 3. **Candidate side.** On a copy, put each choice in `StepModels`, keeping every other entry, and clear `Assignment` on those steps only. Then bind and run the start checks afresh.
> 4. **Compare** the two sides.
>
> **The result holds** both descriptions as far as they were reached, the resolution (so that every chain can be followed), which side failed and why, whether the two sides agree, and the differences by step. For a changed review it gives the steps it judges and their models, and the old and new configured name, provider, model id, weight and origin, with the supplying plugin. Step e must be able to print the plan's trial from this value alone, and to recognise a disagreement under `default`.
>
> ## What exists
>
> - `src/Salon.Engine/OrdinarySelection.cs` binds with `ConfigLoader.Bind`, calls `RequireAtStart` and returns a `SelectionDescription` (`src/Salon.Core/SelectionDescription.cs`). You may share its path with the candidate, but it must not come to depend on profiles, and the ordinary side must not pass through the code that applies choices.
> - `src/Salon.Core/ProfileResolver.cs` gives `ProfileResolution`, with `Choices`, `Edges`, `Lineage` and `Plugins`.
>
> ## Rules easy to get wrong
>
> - `ModelSelection.Bind` accepts a `StepModels` entry for an author as well as a review. Without the check in 2, a plugin could change an author's model.
> - `ModelChoice` equality includes `Name`. Where provider, id and weight agree, a new alias or supplier is a change of source only, not of model. Compare those three fields for that.
> - In the candidate, the described origin of a supplied choice is `StepModels`. Say that the plugin supplied it, and do not confuse it with an entry the workflow already had.
> - Setting `StepModels` makes `Bind` leave its early return and assign every step. That alone is not a difference.
> - `DescribedStep` does not hold everything in a step: role text, library step and territories are missing. The plan asks for the complete effective workflow to be compared, so a difference in these must not go unseen. Only the supplied reviews may differ, and only in their model.
> - A reviewer sharing its author's model is refused by the validator when the names match, and by preflight when two names give one id. Either way the result must lead to the review, the author, the supplier and the reason.
> - A stale assignment fails on the ordinary side, even on the very review the profile overrides. A valid one on that review must not block the candidate.
> - Step and model names come verbatim from the trial document and may hold control characters. Keep them as data in the result, and do not put them raw in messages you write.
>
> ## Tests
>
> First tier, with simulated source control. `OrdinarySelectionTests` has the helpers to follow. The driver's captured requests, or literals, are the expected side; comparing the function with itself shows nothing. Give the same configuration with `Provider = "fake"`. Cover:
> - `default` agreeing for a built-in, a repository file, a file that declares a built-in's id, and an assembly from `Assembly.Build`, with the models equal to the driver's requests; include a role default and a workflow already holding `StepModels`;
> - a changed reviewer: only that review differs, and a driver started with the same choice written by hand in `StepModels` requests the candidate's model;
> - a supplied model equal to the ordinary one under the same name and under an alias: a change of source only;
> - a supplied step that is missing, an author, a check and a gate;
> - a supplied model that the configuration does not map;
> - a reviewer sharing its author's model by name and by id;
> - an assembly that breaks `Assembly.Hold`, with a valid proposed model: refused on the ordinary side;
> - an assembled review with a valid prior assignment, overridden, with the other assignments kept; and one with a stale assignment, refused;
> - after a success and after each kind of refusal: the original workflow serializes as before, the driver still treats it as it would have, and the comparison itself left no task folder or branch.
>
> ## Done when
>
> Those tests pass with the repository's build and checks, and starting a task, parsing and resolving behave as before. The manual and design are written in later steps. If the plan and this brief differ, follow the plan and say so in your report.
>
> The step's line, as the user approved it: **Compare the two workflows.** Apply the selected choices to a separate workflow copy through its step model choices. Bind and validate afresh. Compare the complete effective workflow and origins. Prove default agreement for all three paths from a, including a file sharing a built-in id. Exercise a changed reviewer, a different supplier of the same model, a missing or non-review step and a reviewer sharing the author's model. Refuse an invalid assembly even if the proposed model is valid. Test an assembled review with a valid prior assignment and one with a stale assignment. The original must remain usable unchanged after a successful or refused comparison.
>
> This is step SAL-PL-55d of the plan in docs/salon/plans/SAL-PL-55-resolve-profiles-in-preview.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: `SAL-PL-55d` is built: a function now compares a workflow under ordinary selection with the same workflow under a resolved profile. The build passes, the 22 new tests pass, and the existing `OrdinarySelection`, architecture and test-tier tests I ran passed earlier in the step. I left the full suite to the workflow's `check` step.  **What's in it** - `src/Salon.Core/ProfileComparison.cs` holds the result, applies the choices to a copy and compares the two sides. - `src/Salon.Engine/ProfilePreview.cs` is the function, `ProfilePreview.Compare`. It binds and runs start checks on each side through `OrdinarySelection.Describe`, which is unchanged.  **Choices step `SAL-PL-55e` should know about** - **Agreement:** every supplied review gets a difference entry, even if its model stays the same. A change of source only therefore counts as not agreeing, and is marked `Source` rather than `Model`. - **Other differences:** any change outside a step's model, such as role text or territories, is marked `Definition`. - **Shared model:** when a reviewer ends up on its author's model, the failure lists the review, the author and the supplying plugin. - **Control characters:** failure messages, and the candidate's refusal, show them as `U+001B` and the like. Step and model names held as data are still raw, so step e must escape them when printing.  I ticked `SAL-PL-55d` in the plan and added no packages or project references. The manual and design are left for the later steps. | 102114 | e2ea6cb1 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | passed: - follow-up: An ordinary-side message can hold control characters   The doc of `ComparisonFailure.Message` (src/Salon.Core/ProfileComparison.cs) says it holds no control character. `WithoutCandidate` copies `ordinary.Refusal.Message` and its violations without `Printable`. A workflow file whose step id or model name holds one, such as a model `a\u001bb` that salon.json does not map, therefore gives a raw one in `Failure.Message`. No trial name reaches that message, so the brief's rule is kept, but SAL-PL-55e should not rely on the comment when it prints the ordinary side. Either pass that message through `Printable` in the failure, leaving `Ordinary.Refusal` as the start gives it, or narrow the comment to the candidate side. - follow-up: No test holds that other StepModels entries are kept   `ProfileComparison.Apply` keeps the workflow's other `StepModels` entries, and reads correctly. No test would fail if it dropped them: the only workflows in ProfilePreviewTests with `StepModels` have an entry for `review` alone, which is the supplied step or is compared under `default`, where `Apply` returns the workflow as it is. A row with `StepModels` for `implement` and a plugin's choice for `review`, expecting `review` as the only difference, would hold it. | 166070 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `6BC0426A1CE66984`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 9,252 tests passed

## Tool calls

- implement attempt 1: `read_file` 13, `search_files` 11, `build` 1, `test` 3, `plan_step` 1, 1 refused
- review attempt 1: `read_file` 10, `search_files` 6, `test` 1

## Friction

- refused: implement attempt 1: `read_file` refused once: "Give a path listed by list_files."
- review finding: review attempt 1: passed with findings: "- follow-up: An ordinary-side message can hold control characters   The doc of `ComparisonFailure.Message` (src/Salon.Core/ProfileComparison.cs) says it holds no control character. `WithoutCandidate` copies `ordinary.Refusal.Message` and its violations without `Printable`. A workflow file whose step id or model name holds one, such as a model `a\u001bb` that salon.json does not map, therefore gives a raw one in `Failure.Message`. No trial name reaches that message, so the brief's rule is kept, but SAL-PL-55e should not rely on the comment when it prints the ordinary side. Either pass that message through `Printable` in the failure, leaving `Ordinary.Refusal` as the start gives it, or narrow the comment to the candidate side. - follow-up: No test holds that other StepModels entries are kept   `ProfileComparison.Apply` keeps the workflow's other `StepModels` entries, and reads correctly. No test would fail if it dropped them: the only workflows in ProfilePreviewTests with `StepModels` have an entry for `review` alone, which is the supplied step or is compared under `default`, where `Apply` returns the workflow as it is. A row with `StepModels` for `implement` and a plugin's choice for `review`, expecting `review` as the only difference, would hold it."

## Files reported changed

- `src/Salon.Core/ProfileComparison.cs`
- `src/Salon.Engine/ProfilePreview.cs`
- `tests/Salon.Core.Tests/ProfileComparisonTests.cs`
- `tests/Salon.Engine.Tests/ProfilePreviewTests.cs`
