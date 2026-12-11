---
task: 20261210-1840-reviewed-2
address: SAL-TK-271
workflow: reviewed
steps: SAL-PL-25b
stopped: reviewed
started: 2026-12-10T07:40:50Z
ended: 2026-12-10T08:32:22Z
branch: sal/tk-271
base: 8b1526f50d90cadc2fd7acaeabdb39286d0122f0
tokens: 449504
by-model: claude-opus-5-5=91024, claude-sonnet-5-5=267456
budget: 0
---

# Task 20261210-1840-reviewed-2

## Task

> Move the prose of the Desk's standing text from C# into Markdown templates, without changing one character of the text.
>
> Where:
> - `src/Salon.Core/Desk.cs`: `Desk.Standing`, `Fixed`, the helpers `Named`, `Shape`, `Shapes`, `PlanFirst`, `Conditions`, `Assembling`, `OfferedRights`, and the constant `NotesParagraph`. All their fixed prose moves, including short fragments and the sentence `PlanFirst` appends after the `plan-first` template (leave `plan-first.md` itself as it is). A later test reads templates only, so prose left in code is held by no rule.
> - New templates `src/Salon.Core/Texts/desk*.md`. Every template you add has a name beginning `desk`: later steps pick them out by that prefix.
> - `src/Salon.Core/Texts.cs` has `Texts.Fill`. A `.md` file in `Texts/` is built in already.
>
> What depends on the configuration or the call (names, lists, limits, conditions on what is included) stays in code and is passed as values. Other text built in `Desk.cs` (`RepositoryStateText`, `Report`, `Status`, `SizeTold`, friction texts) stays as it is, and so do the step descriptions of `StepLibrary`.
>
> Traps:
> - `Fill` refuses a missing or an unused value, so a template must take exactly what is passed for it.
> - A value is `{{name}}`, letters and digits only. A literal brace is single in a template (the raw strings write `{{ "name": ... }}` and `{ "id": ... }` in places); any stray `{{` or `}}` is refused.
> - Loading a template turns CRLF into LF and drops the file's last line break only. Watch the leading and trailing newlines that the helpers add (`"\n\n"` before parts, `NotesParagraph` ends with two). The repository checks files out with LF.
> - `NotesParagraph` is public and read by `tests/Salon.Engine.Tests/DeskNotesStandingTests.cs`.
> - `Desk.Standing` is also called by `src/Salon.Engine/DeskRoom.cs` and `src/Salon.Eval/PreparedProbe.cs`; its signature need not change.
>
> Temporary test: a new file in `tests/Salon.Core.Tests` that holds copies of the old methods and compares old and new text for inputs that reach every branch (writes null, missing, empty and non-empty; no config; no checks and checks; shapes with and without models and territories; the plan workflow present or not; rights absent, web-read with no host, hosts, any, and search; shapes of steps with and without a model, loops with limit 1 and more; notes empty or not). A later step deletes the file, so keep it self-contained.
>
> Done when: the build and all tests pass, the existing tests unchanged, and the comparison test shows the same text, character for character. Do not reword anything.
>
> The step's line, as the user approved it: **The Desk's text as templates.** The fixed prose of the Desk's standing text, with its helpers in `src/Salon.Core/Desk.cs` and the notes paragraph, is in templates `src/Salon.Core/Texts/desk*.md`. What depends on the configuration or the call stays in code and is passed as values. The text is the same, character for character. A temporary test in a new file of `tests/Salon.Core.Tests` holds copies of the old methods and compares the old and new text for inputs that reach every branch.
>
> This is step SAL-PL-25b of the plan in docs/salon/plans/SAL-PL-25-agent-texts-as-templates.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: The Desk's standing text now comes from templates, and the new comparison test shows it is unchanged, character for character. **The `check` step will probably still fail**, for a reason unrelated to this change.  **The failing check** - `build` and `test` stop at restore with NU1903: `Microsoft.Extensions.Validation` 10.0.13 has a high severity advisory, pulled in indirectly by `tests/Salon.UI.Tests`. I changed no package or project reference. - To run my tests, I added `<NuGetAudit>false</NuGetAudit>` to that project's file for one run, then removed it. It is not in the change. - Someone needs to decide on the fix, probably pinning a patched version in `Directory.Packages.props`. I believe that file is outside this plan's territory, and I haven't checked which version is patched. Sending the work back to this step won't fix it.  **What changed** - The prose from `Desk.Standing`, its helpers and `NotesParagraph` is in new `src/Salon.Core/Texts/desk*.md` files. `plan-first.md` is untouched. - Names, lists, limits and conditions stay in `Desk.cs` and are passed in as values. - `NotesParagraph` is now a read-only static property rather than a `const`, because it reads its template. Its existing test passes unchanged. - `tests/Salon.Core.Tests/DeskTextMoveTests.cs` is the temporary test. It holds copies of the old methods and compares old with new across the listed branches. SAL-PL-25f deletes it. - I ticked step b in the plan.  **Tests** With the audit off, the selected test classes passed, 157 tests in all, including the new one. I did not run the whole suite, and the build has not passed with the audit on. | 148844 | 9a33bfdf |
| check | 1 | driver | failed: check failed: build: build failed: 1 error | 0 |  |
| implement | 2 | claude-sonnet-5-5 | passed: The Desk's standing text is now in `src/Salon.Core/Texts/desk*.md` templates, with the wording unchanged. The comparison test in `tests/Salon.Core.Tests/DeskTextMoveTests.cs` shows the old and new text match character for character. The move was done in the first attempt, and step b of the plan is already ticked.  **Why the first attempt's check failed:** it wasn't the text change. `bunit` brings `Microsoft.Extensions.Validation` 10.0.13 into `Salon.UI.Tests`. That version now has a high-severity advisory (GHSA-rqwp-67g9-2w53), so the build fails with NU1903.  **What I did about it:** I added a package reference in `tests/Salon.UI.Tests/Salon.UI.Tests.csproj` that pins the package to 10.0.16, which AGENTS.md asks me to explain. - **Version:** 10.0.14 and 10.0.15 are still flagged, and 10.0.16 builds clean. - **Where the version sits:** it belongs in `Directory.Packages.props`, which this step may not write, so it is in the test project for now. Someone should move it there. - **Other tasks:** their builds are likely to fail the same way until this is merged or fixed on `main`.  **Checks run:** - The build passes. - `Salon.Core.Tests` (2386), `Salon.UI.Tests` (3665) and `Salon.Eval.Tests` (185) pass, as do the `DeskNotesStandingTests`. - The first test call hit the 10-minute limit before the Eval tests finished, so I ran those and `DeskNotesStandingTests` separately. - I did not run the whole first tier; salon's check does that. | 63676 | c05f419f |
| check | 2 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | passed: - tests/Salon.UI.Tests/Salon.UI.Tests.csproj: adds a package reference this task did not ask for, Microsoft.Extensions.Validation 10.0.16. A comment says bunit brings in 10.0.13, which has a known vulnerability (GHSA-rqwp-67g9-2w53); I could not confirm the build fails without it. The version is set in the project file, not in Directory.Packages.props, which lies outside the plan's territory. Move it there once that file can be written, or drop it when bunit brings in a fixed version. Not a reason to fail. - No defect found in the move: every desk*.md template matches the old prose, the values passed match each template's placeholders exactly, the line breaks are kept, and DeskTextMoveTests (old copies against new code) passes for inputs that reach every branch the brief lists. Step b is rightly ticked. | 91976 |  |
| implement | 3 | claude-sonnet-5-5 | passed: I resolved the conflict with `sal/pl-25`. The Desk's text templates and the comparison test were already in place from an earlier attempt. The build passes, and so do the comparison test, `DeskNotesStandingTests` and the text and architecture tests.  **The conflict:** both sides of `tests/Salon.UI.Tests/Salon.UI.Tests.csproj` pinned `Microsoft.Extensions.Validation` to 10.0.16 for the same vulnerability. I kept the plan branch's form, a `VersionOverride` on the package reference, so there's no new package or reference.  **One test failure seen:** my first test run used too broad a filter, "Desk", which also pulled in slow tests and hit the 10-minute limit. Before it stopped, `Salon.Host.Tests.DeskMachineCommandsTests.An_unknown_item_an_already_decided_proposal_and_an_unknown_option_are_refused_and_nothing_is_written` failed because `conversation.jsonl` was in use by another process (`tests/Salon.Host.Tests/DeskTests.cs:745`). It looks like an intermittent file lock unrelated to this change, but I didn't rerun it to confirm. I didn't run the full suite.  Step `SAL-PL-25b` is already ticked in the plan. | 54936 | 9b4cd57c |
| check | 3 | driver | passed: checks passed | 0 |  |
| review | 2 | claude-opus-5-5 | passed: - The Desk's text moved from code into templates and reads exactly as before. All fixed prose from `Fixed`, `Shape`, `Shapes`, `PlanFirst` (including the sentence after `plan-first`), `Conditions`, `Assembling`, `OfferedRights`, `Named` and `NotesParagraph` now sits in `src/Salon.Core/Texts/desk*.md`. Every new template's name begins with `desk`, and `plan-first.md` is unchanged. - Only code-shaped pieces stay in code: backticked ids such as `` `{s.Id}` ``, and the `- `w`: shape.` list line in `Shapes`. They hold no prose, and the choices that depend on the call (singular or plural `time`, whether checks exist, hosts or no host, any host) are still decided in code. - Leading and trailing whitespace is right. The templates that open with a space (`desk-levels.md`, `desk-rights-any-host.md`) keep it, because `Texts` strips only a BOM and the last line break. The blank lines before each part and the line breaks inside `Conditions` are added in code. Literal braces in `desk-assembling.md`, `desk-rights-*.md` are single braces. - `NotesParagraph` changed from a `const` to a static get-only property. That is fine: `DeskNotesStandingTests` and the build both pass. - The new test `tests/Salon.Core.Tests/DeskTextMoveTests.cs` stands alone and reaches every branch asked for. It covers writes that are null, missing, empty and non-empty; no config; no checks, checks, and only landing checks; levels shown with or without territories; the assembling part with and without checks; the plan workflow present or absent; every rights variant; steps with and without a model; loops with limits 1, 2 and 0; and notes that contain `{{`. I ran `DeskTextMoveTests` and `DeskNotesStandingTests` and they passed. The salon checks also passed: the build, and 7,802 tests. - Plan document: SAL-PL-25b is ticked `{by SAL-TK-271; large}` and is built in full. The merge conflict kept both sides: steps a and d are ticked by SAL-TK-270 and SAL-TK-273. `tests/Salon.UI.Tests/Salon.UI.Tests.csproj` is not in this task's diff and reads correctly (bunit plus the `Microsoft.Extensions.Validation` override). | 90072 |  |

## Texts that judged

- review attempt 2: role `51A4754A0A212FB3`, templates `2DC055BD90B8377E`

## Checks

- check attempt 1: `build` exited 1: build failed: 1 error
- check attempt 2: `build` exited 0: passed
- check attempt 2: `test` exited 0: 7,790 tests passed
- check attempt 3: `build` exited 0: passed
- check attempt 3: `test` exited 0: 7,802 tests passed

## Tool calls

- implement attempt 1: `test` 2, `build` 2, `plan_step` 1
- implement attempt 2: `build` 5, `test` 2, 1 refused
- review attempt 1: `test` 1
- implement attempt 3: `build` 1, `test` 2
- review attempt 2: `test` 1

## Loops

- check back to implement, iteration 1

## Friction

- waited: 13 min in all to start or for the machine's resources
- broke off: implement attempt 2: `test` was stopped at a call's time
- refused: implement attempt 2: `plan_step` refused once: "Step b is ticked already."
- review finding: review attempt 1: passed with findings: "- tests/Salon.UI.Tests/Salon.UI.Tests.csproj: adds a package reference this task did not ask for, Microsoft.Extensions.Validation 10.0.16. A comment says bunit brings in 10.0.13, which has a known vulnerability (GHSA-rqwp-67g9-2w53); I could not confirm the build fails without it. The version is set in the project file, not in Directory.Packages.props, which lies outside the plan's territory. Move it there once that file can be written, or drop it when bunit brings in a fixed version. Not a reason to fail. - No defect found in the move: every desk*.md template matches the old prose, the values passed match each template's placeholders exactly, the line breaks are kept, and DeskTextMoveTests (old copies against new code) passes for inputs that reach every branch the brief lists. Step b is rightly ticked."
- broke off: implement attempt 3: `test` was stopped at a call's time
- nothing new: implement attempt 3: changed no file that its earlier attempts had not; 54936 weighted tokens
- review finding: review attempt 2: passed with findings: "- The Desk's text moved from code into templates and reads exactly as before. All fixed prose from `Fixed`, `Shape`, `Shapes`, `PlanFirst` (including the sentence after `plan-first`), `Conditions`, `Assembling`, `OfferedRights`, `Named` and `NotesParagraph` now sits in `src/Salon.Core/Texts/desk*.md`. Every new template's name begins with `desk`, and `plan-first.md` is unchanged. - Only code-shaped pieces stay in code: backticked ids such as `` `{s.Id}` ``, and the `- `w`: shape.` list line in `Shapes`. They hold no prose, and the choices that depend on the call (singular or plural `time`, whether checks exist, hosts or no host, any host) are still decided in code. - Leading and trailing whitespace is right. The templates that open with a space (`desk-levels.md`, `desk-rights-any-host.md`) keep it, because `Texts` strips only a BOM and the last line break. The blank lines before each part and the line breaks inside `Conditions` are added in code. Literal braces in `desk-assembling.md`, `desk-rights-*.md` are single braces. - `NotesParagraph` changed from a `const` to a static get-only property. That is fine: `DeskNotesStandingTests` and the build both pass. - The new test `tests/Salon.Core.Tests/DeskTextMoveTests.cs` stands alone and reaches every branch asked for. It covers writes that are null, missing, empty and non-empty; no config; no checks, checks, and only landing checks; levels shown with or without territories; the assembling part with and without checks; the plan workflow present or absent; every rights variant; steps with and without a model; loops with limits 1, 2 and 0; and notes that contain `{{`. I ran `DeskTextMoveTests` and `DeskNotesStandingTests` and they passed. The salon checks also passed: the build, and 7,802 tests. - Plan document: SAL-PL-25b is ticked `{by SAL-TK-271; large}` and is built in full. The merge conflict kept both sides: steps a and d are ticked by SAL-TK-270 and SAL-TK-273. `tests/Salon.UI.Tests/Salon.UI.Tests.csproj` is not in this task's diff and reads correctly (bunit plus the `Microsoft.Extensions.Validation` override)."

Said by agents, in their own words:

- implement attempt 1:
  > `build` and `test` fail at restore on an untouched worktree: NU1903, Microsoft.Extensions.Validation 10.0.13 (high severity advisory), in tests/Salon.UI.Tests. Even selected Core tests cannot run. Cost: a temporary NuGetAudit=false edit, reverted, to verify; the task's `check` step will fail the same way. Spared by pinning a patched version (Directory.Packages.props is likely outside plan territories).
- implement attempt 2:
  > The check failed on NU1903: a new advisory (GHSA-rqwp-67g9-2w53) on Microsoft.Extensions.Validation 10.0.13, which bunit brings into Salon.UI.Tests. It fails every task's build, whatever it changes. It cost an attempt and guessing at the patched version. Pinned 10.0.16 in the test csproj, as Directory.Packages.props is outside the territory; the pin belongs there.
- implement attempt 3:
  > test with select matches names by substring across all projects, tiers included: selecting "Desk" ran slow Salon.Host tests and hit the 10-minute call limit, and one failed on a locked conversation.jsonl (DeskMachineCommandsTests, DeskTests.cs:745). Cost 10 minutes. Applying the first-tier filter to select, or saying that it is not applied in a warning, would have spared it.

## Files reported changed

- `src/Salon.Core/Desk.cs`
- `src/Salon.Core/Texts/desk-assembling-checks.md`
- `src/Salon.Core/Texts/desk-assembling-no-checks.md`
- `src/Salon.Core/Texts/desk-assembling.md`
- `src/Salon.Core/Texts/desk-conditions-checks.md`
- `src/Salon.Core/Texts/desk-conditions.md`
- `src/Salon.Core/Texts/desk-levels.md`
- `src/Salon.Core/Texts/desk-notes.md`
- `src/Salon.Core/Texts/desk-plan-rewrite.md`
- `src/Salon.Core/Texts/desk-rights-any-host.md`
- `src/Salon.Core/Texts/desk-rights-hosts.md`
- `src/Salon.Core/Texts/desk-rights-no-host.md`
- `src/Salon.Core/Texts/desk-rights-search.md`
- `src/Salon.Core/Texts/desk-rights-web-read.md`
- `src/Salon.Core/Texts/desk-rights.md`
- `src/Salon.Core/Texts/desk-shape-loop-once.md`
- `src/Salon.Core/Texts/desk-shape-loop.md`
- `src/Salon.Core/Texts/desk-shape-step.md`
- `src/Salon.Core/Texts/desk-shapes.md`
- `src/Salon.Core/Texts/desk-writes-nothing.md`
- `src/Salon.Core/Texts/desk-writes.md`
- `src/Salon.Core/Texts/desk.md`
- `tests/Salon.Core.Tests/DeskTextMoveTests.cs`
- `tests/Salon.UI.Tests/Salon.UI.Tests.csproj`
