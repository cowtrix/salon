---
task: 20261219-1825-reviewed
address: SAL-TK-626
workflow: reviewed
steps: SAL-PL-55f
stopped: reviewed
started: 2026-12-19T07:26:03Z
ended: 2026-12-19T07:36:55Z
branch: sal/tk-626
base: 62be8710645b8557b121ca74e4ae5584309ccf1c
tokens: 586797
by-model: claude-opus-5-5=194656, claude-sonnet-5-5=197485
budget: 0
---

# Task 20261219-1825-reviewed

## Task

> Step SAL-PL-55f: record the limits of preview. This is a documentation step in two files, `docs/salon/manual/architecture.md` and `docs/salon/plugin-design.md`. It changes no code, test or other document.
>
> Read first: `docs/salon/plans/SAL-PL-55-resolve-profiles-in-preview.md` (goal, "What a trial means", "Version 1", "Where to compare"), then the code below. Write what the code does, not what the plan intended; where they differ, say so in the document and in your report.
>
> ## What exists
>
> - `salon profile preview <workflow> [--file trial.json --profile second]`: `src/Salon.Cli/ProfileCommand.cs`. `docs/salon/manual/commands.md` already has its syntax, trial document, output, refusals and exit codes. Link to that; do not repeat it.
> - Reading a trial: `src/Salon.Engine/TrialFile.cs`, `src/Salon.Core/TrialDocument.cs`. Declarations and digests: `src/Salon.Core/Declarations.cs`.
> - Resolving: `src/Salon.Core/ProfileResolver.cs`.
> - The ordinary side: `src/Salon.Engine/OrdinarySelection.cs`, `src/Salon.Core/SelectionDescription.cs`.
> - Comparing: `src/Salon.Engine/ProfilePreview.cs`, `src/Salon.Core/ProfileComparison.cs`.
> - Evidence: `ProfileResolverTests` and `ProfileComparisonTests` in `tests/Salon.Core.Tests`; `OrdinarySelectionTests`, `ProfilePreviewTests` and `ProfileCommandTests` in `tests/Salon.Engine.Tests`.
>
> ## Wanted in `architecture.md`
>
> A section on previewing a profile, near "Explaining a step" and in its style: the comparison boundary as it is today.
>
> - What each project does: Core holds values, resolving and comparing; Engine reads the trial file and goes through the start's binding and checks (`ConfigLoader.Bind`, `ConfigLoader.RequireAtStart`); the CLI reads the workflow and settings and prints.
> - The ordinary side never passes through the resolver. Both sides start from the same parsed workflow and the same settings, read once.
> - The order: the ordinary side is checked with its assignments intact, and a refusal there ends the comparison. Only then is a supplied review's choice put in a copy, with that step's assignment cleared, and the copy bound and checked afresh.
> - What counts as a difference: model, source only, or definition. One that no plugin supplies is a failure.
> - What is outside the answer: a plan's territory, delegation, a provider other than the one `salon.json` names, whether a provider is available, and the tools an attempt is offered.
> - It writes nothing, and no profile takes effect anywhere in salon.
>
> ## Wanted in `plugin-design.md`
>
> A section on what the second plan found, beside "What a profile must explain", which holds the first plan's findings. Correct any sentence elsewhere in the design that the landed work makes untrue, but leave the proposals and the sequence of plans as they are.
>
> 1. **The default comparison as it actually is.** What is compared, for which workflow paths, and against what: `The_default_profile_agrees_with_what_the_driver_requests` compares with the requests a capturing provider received from the real driver. Say what that shows and what it does not. The shipped `default` supplies no overrides, so agreement shows that the path through the resolver and the copy changes nothing. It does not show that today's choices could be expressed as a profile's contributions.
> 2. **Gaps.** Check each against the code before writing it, and add any others you find:
>    - a contribution is one model choice for one existing review. Roles, steps, order, checks, rights and gates cannot be supplied, and ordered additions are not designed;
>    - the comparison is kept in memory and no record of it is written;
>    - the output gives a digest for each declaration, but names the workflow and `salon.json` by path or name only, so two previews cannot be shown to have had the same inputs;
>    - some faults in `salon.json` are reported without naming the setting.
> 3. **Inputs a later plan would need to retain** to repeat or rely on a comparison, such as the workflow as parsed and its source, the settings that decide binding and the start's checks, the provider, the contents of every selected declaration with its source, revision and digest, the edges between them, and the build. Say for each whether preview has it today, and whether it is shown. A digest identifies contents but cannot recover them. Present these as needs, not as a record format: the next plan designs that.
> 4. **Facts apart from authority.** Keep two things plainly separate. Facts about definitions are what a declaration says, where it came from, its digest, and what it would change. Authority to use them is who approved it, for which repository, contents and access, and whether that still holds. Preview establishes only facts. A valid preview, a matching digest or a file in a checkout approves nothing. Say that no approval exists today, and leave its design to the later plans.
> 5. **A worked example where the dependency changes but the profile does not.** A small version 1 trial: a profile enables one plugin, which requires a second, and the second changes under the same revision. Show before and after: which digest changes, which stay the same (the profile's and the requiring plugin's), and what the comparison then says if the changed plugin supplies a different model. `Changing_a_required_plugin_changes_only_its_own_entry_in_the_trace` in `ProfileResolverTests` holds the trace part. Every plugin must supply one review choice and two may not supply the same step, so the example needs a workflow with two reviews; say so. Do not invent output or digests: shorten or name digests symbolically, and mark as reasoning anything no test shows.
>
> ## How to write it
>
> Plain, short sentences in the style of the two files. Name the test or type that supports each claim. Keep what exists, what is missing and what is only proposed apart. State no test result or run you did not see. If preview has not been run as a built program on a real repository, do not say that it has.
>
> ## Done when
>
> Both files describe the landed behaviour, all five design points are there, links and headings resolve, and every type and test named exists. If the plan and this brief differ, follow the plan and say so in your report.
>
> The step's line, as the user approved it: **Record the limits of preview.** Update `docs/salon/manual/architecture.md` with the comparison boundary and the design with the actual default comparison, any gaps and the inputs a later plan would need to retain. Separate facts about definitions from the authority to use them. Give a worked example where the dependency changes but the profile does not.
>
> This is step SAL-PL-55f of the plan in docs/salon/plans/SAL-PL-55-resolve-profiles-in-preview.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: I recorded the limits of preview in both files and ticked SAL-PL-55f. I changed only documentation, and I ran no build or tests.  **What changed** - `docs/salon/manual/architecture.md` has a new section, "Previewing a profile". It covers what each project does, the order of the comparison, what counts as a difference and what is outside the answer. - `docs/salon/plugin-design.md` has a new section, "What the preview found", with all five points. I found no sentence elsewhere in the design that the landed work makes untrue.  **Where the code differs from the brief or the plan** - **The default comparison makes no copy.** With no choices, `ProfileComparison.Apply` returns the workflow it was given. So agreement does not test the copy, although the brief said it shows the copy changes nothing. It also compares model ids only. - **A successful preview does not name `salon.json`.** The brief said the output names it by path. It does so only when a side is refused or the sides differ where no plugin asks. - **The profile is resolved first.** A conflict or missing plugin ends the command before the workflow or `salon.json` is read. That refusal shows no revisions or digests.  **Other gaps I added:** no digest covers the selection as a whole, a plugin's revision is not tied to its contents, and a start also makes a provider for each agent step, which preview does not.  **Not verified** - No test runs the worked example. A test holds its digest and edge changes; the output it describes is my reading of the code, and the document says so. - The tests I cite run inside the test process on a simulated repository. The document does not claim preview has been run as a built program on a real repository. | 137900 | c54479d6 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | failed: - to fix: Profile digest is said not to cover what it enables   docs/salon/plugin-design.md, "What is missing", third bullet: "a profile's digest does not cover what it enables (`ProfileDeclaration.Canonical`)". The method cited writes the `enable` ids into the digested bytes (src/Salon.Core/Declarations.cs), and `TrialDocumentTests.A_changed_profile_field_changes_its_digest` has a row that empties `enable` and expects another digest. What the digest leaves out is the contents of the plugins those ids name, and likewise a plugin's digest covers its `requires` ids but not the contents of the required plugins. As written, a later plan would conclude that enabling another plugin leaves the profile's digest alone. Say that each digest covers the ids a declaration names, not the contents behind them. That is also the point the worked example rests on. - to fix: Providers are made per distinct name, not per agent step   docs/salon/manual/architecture.md, "What is outside the answer": "A start also makes a provider for each agent step". `Program.cs` (around lines 939-953) makes the task's provider and one more for each other distinct provider name among the assignments. `Driver.StartAsync` then only looks one up for each agent step (`ProviderFor`) and refuses a step whose provider was not registered. Say that a start makes the providers its steps need and checks that each agent step has one, and that preview does neither. - to fix: Two smaller statements are wider than the code   Both in docs/salon/plugin-design.md. (1) The "What is missing" bullet and the settings row of the inputs table say the path of `salon.json` is shown "only where a side is refused or the sides differ where no plugin asks". `ProfileCommand.Run` also names it where the file is missing, cannot be read or is not valid, and the last bullet of the same list relies on that. (2) The opening paragraph says the tests named there run "on a simulated repository". `ProfileResolverTests`, named in the worked example, is a Core test that uses no repository. While there, rewrap the line ending "Neither has a digest. So two", which runs well past its neighbours. - unverified: The worked example's output was checked by reading only   I traced the two-review trial through `ProfileResolver`, `ProfileComparison` and `ProfileCommand`, and the described differences, chain and digests follow from the code. I did not run it. No test runs it, as the document says. | 230148 |  |
| implement | 2 | claude-sonnet-5-5 | passed: I recorded the limits of preview in both documents and fixed the three points the review raised. SAL-PL-55f is ticked. I changed only documentation, and ran no build or tests.  **What the two files hold** - `docs/salon/manual/architecture.md` has a section, "Previewing a profile". It covers what each project does, the order of the comparison, what counts as a difference and what is outside the answer. - `docs/salon/plugin-design.md` has a section, "What the preview found", with all five design points. I found no sentence elsewhere in the design that the landed work makes untrue.  **Fixed after the review** - **Digests:** a digest covers the ids in `enable` or `requires`, not the contents of the plugins they name. - **Providers:** a start makes the providers its steps need and checks that each agent step has one. Preview does neither. - **`salon.json`:** it is named when the file or one side of the comparison is at fault, and never on success. - **Tests:** only the comparison tests are now said to use a simulated repository. - I also rewrapped the over-long line.  **Where the code differs from the brief or the plan** - **The default comparison makes no copy.** With no choices, `ProfileComparison.Apply` returns the workflow it was given. Agreement therefore does not test the copy, although the brief said it shows the copy changes nothing. It also compares model ids only. - **A successful preview does not name `salon.json`**, although the brief said the output names it by path or name. - **The profile is resolved first.** A conflict or missing plugin ends the command before the workflow or `salon.json` is read, and that refusal shows no revisions or digests.  **Other gaps recorded:** no digest covers the selection as a whole, and nothing ties a plugin's revision to its contents.  **Not verified** - No test runs the worked example. A test holds its digest and edge changes, but the output it describes comes from reading the code, and the document says so. - Preview has not been run as a built program on a real repository, as far as I have seen, and the document claims no such run. | 59585 | 76338c4b |
| check | 2 | driver | passed: checks passed | 0 |  |
| review | 2 | claude-opus-5-5 | passed: - unverified: The two-review worked example was not run   docs/salon/plugin-design.md, "A dependency changes and the profile does not": the differences, chain and refusal it describes follow from ProfileResolver, ProfileComparison and ProfileCommand as I read them, and ProfileResolverTests.Changing_a_required_plugin_changes_only_its_own_entry_in_the_trace holds the digests, lineage and edges. No test runs a trial over a workflow with two reviews, and I did not run one. The document marks this part as reasoning. | 159164 |  |

## Texts that judged

- review attempt 2: role `32AC211DC710CBE4`, templates `6BC0426A1CE66984`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 9,269 tests passed
- check attempt 2: `build` exited 0: passed
- check attempt 2: `test` exited 0: 9,269 tests passed

## Tool calls

- implement attempt 1: `read_file` 22, `search_files` 16, `plan_step` 1, 3 refused
- review attempt 1: `read_file` 17, `search_files` 12, 1 refused
- implement attempt 2: `search_files` 5, `read_file` 7, `plan_step` 1
- review attempt 2: `read_file` 12, `search_files` 6, `test` 1, 2 refused

## Loops

- review back to implement, iteration 1

## Friction

- refused: implement attempt 1: `search_files` refused 3 times: "Give up to 16 terms, before and after from 0 to 20, a positive limit and up to 200 characters for include."
- refused: review attempt 1: `search_files` refused once: "Give up to 16 terms, before and after from 0 to 20, a positive limit and up to 200 characters for include."
- refused: review attempt 2: `search_files` refused 2 times: "Give up to 16 terms, before and after from 0 to 20, a positive limit and up to 200 characters for include."
- review finding: review attempt 2: passed with findings: "- unverified: The two-review worked example was not run   docs/salon/plugin-design.md, "A dependency changes and the profile does not": the differences, chain and refusal it describes follow from ProfileResolver, ProfileComparison and ProfileCommand as I read them, and ProfileResolverTests.Changing_a_required_plugin_changes_only_its_own_entry_in_the_trace holds the digests, lineage and edges. No test runs a trial over a workflow with two reviews, and I did not run one. The document marks this part as reasoning."

## Files reported changed

- `docs/salon/manual/architecture.md`
- `docs/salon/plugin-design.md`
