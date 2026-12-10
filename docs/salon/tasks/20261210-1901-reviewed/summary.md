---
task: 20261210-1901-reviewed
address: SAL-TK-273
workflow: reviewed
steps: SAL-PL-25d
stopped: reviewed
started: 2026-12-10T08:01:26Z
ended: 2026-12-10T08:11:11Z
branch: sal/tk-273
base: 116d81a39f5a7f574205eedb2cc93b87b2255595
tokens: 101820
by-model: claude-opus-5-5=17868, claude-sonnet-5-5=66084
budget: 0
---

# Task 20261210-1901-reviewed

## Task

> Move the four texts a mend's task is told from C# into Markdown templates, without changing one character of any of them.
>
> Where:
> - `src/Salon.Engine/PlanScheduler.cs`: `MendText`, `FixText`, `ReviseText` and `SentBackText`. Each fills a template of its own.
> - Four new templates in `src/Salon.Core/Texts/`, one for each text, each with a name beginning `mend`: later steps pick them out by that prefix.
> - `src/Salon.Core/Texts.cs` has `Texts.Fill`. A `.md` file in `Texts/` is built in already.
>
> What depends on the state or the call (the branch, the plan, the paths, the check, the short commit, `FailedCheckText.ForMend`, the note, the sent-back task's address or id) stays in code and is passed as values. The signatures need not change: `src/Salon.Engine/OwnerNews.cs` also calls these methods, and `tests/Salon.Engine.Tests/PlanChecksBegunTests.cs` calls `FixText`.
>
> Traps:
> - `Fill` refuses a missing or an unused value, so a template must take exactly what is passed for it.
> - A value is `{{name}}`, letters and digits only. A value is put in as it is.
> - Loading a template turns CRLF into LF and drops the file's last line break only. The repository checks files out with LF.
>
> Temporary test: a new file in `tests/Salon.Engine.Tests` that holds copies of the old methods and compares the old and new texts, for inputs that reach each branch (a commit longer and shorter than 12 characters; a sent-back task found with an address, and not found). A later step deletes the file, so keep it self-contained.
>
> Done when: the build and all tests pass, the existing tests unchanged, and the comparison test shows the same text, character for character. Do not reword anything.
>
> The step's line, as the user approved it: **The mends' texts as templates.** `MendText`, `FixText`, `ReviseText` and `SentBackText` in `src/Salon.Engine/PlanScheduler.cs` fill templates `src/Salon.Core/Texts/mend*.md`, one for each of the four texts. Each text is the same, character for character. A temporary test in a new file of `tests/Salon.Engine.Tests` holds copies of the old methods and compares the old and new texts.
>
> This is step SAL-PL-25d of the plan in docs/salon/plans/SAL-PL-25-agent-texts-as-templates.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: The four texts a mend's task is told now come from Markdown templates, with the wording unchanged. The build passes, and the tests I selected by name pass, including the new comparison test. I did not run the whole suite; salon's checks do that next.  **Templates**, new in `src/Salon.Core/Texts/`:  \| Template \| Filled by \| Values \| \|---\|---\|---\| \| `mend-conflict.md` \| `MendText` \| `into`, `branch`, `plan`, `paths` \| \| `mend-check.md` \| `FixText` \| `plan`, `branch`, `check`, `commit`, `failure` \| \| `mend-landing.md` \| `ReviseText` \| `plan`, `branch`, `gate`, `note` \| \| `mend-sent-back.md` \| `SentBackText` \| `plan`, `branch`, `task`, `note` \|  - **Code:** the method signatures in `src/Salon.Engine/PlanScheduler.cs` are the same. A missing `Into` or `Branch` is passed as an empty string, as the old text printed it, because `Fill` refuses a null value. - **Temporary test:** `tests/Salon.Engine.Tests/MendTextsMoveTests.cs` holds copies of the old methods and compares old and new text. It covers commits longer than, equal to and shorter than 12 characters, and a sent-back task found with an address, found without one, and not found. It is self-contained, so a later step can just delete it. - **Plan:** I ticked step `d` (SAL-PL-25d). | 66084 | f26799b9 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | passed: - `MendText`, `FixText`, `ReviseText` and `SentBackText` in `src/Salon.Engine/PlanScheduler.cs` now fill `mend-conflict`, `mend-check`, `mend-landing` and `mend-sent-back`. Their signatures are unchanged. Everything that depends on the state or the call is still worked out in code and passed in as a value: the branch, into, plan, paths, check, short commit, `FailedCheckText.ForMend`, gate, note, and the sent-back task's address or id. - Each template's prose matches the old interpolated string. Each file ends with a single LF, which loading drops, so the filled text matches the old raw string, which had no trailing newline. A null `Branch` or `Into` is mapped to "", the same as the old interpolation gave. - The four template names begin with `mend`. No existing template begins with `mend`, since `step-place-mend` does not, so the prefix picks out exactly these four. - `tests/Salon.Engine.Tests/MendTextsMoveTests.cs` is self-contained and holds copies of the old methods. Its inputs reach every branch: commits longer than, exactly, and shorter than 12 characters, and empty; a sent-back task with an address, with an empty address, and not found; and a state with no branch or into. It also covers values that contain `{{…}}` and CRLF. - No existing test was changed. The checks passed: the build, and 7,799 first-tier tests. - Step d is ticked in the plan's document, and it was built whole. | 35736 |  |

## Texts that judged

- review attempt 1: role `51A4754A0A212FB3`, templates `2DC055BD90B8377E`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 7,799 tests passed

## Tool calls

- implement attempt 1: `build` 1, `test` 1, `plan_step` 1

## Friction

- review finding: review attempt 1: passed with findings: "- `MendText`, `FixText`, `ReviseText` and `SentBackText` in `src/Salon.Engine/PlanScheduler.cs` now fill `mend-conflict`, `mend-check`, `mend-landing` and `mend-sent-back`. Their signatures are unchanged. Everything that depends on the state or the call is still worked out in code and passed in as a value: the branch, into, plan, paths, check, short commit, `FailedCheckText.ForMend`, gate, note, and the sent-back task's address or id. - Each template's prose matches the old interpolated string. Each file ends with a single LF, which loading drops, so the filled text matches the old raw string, which had no trailing newline. A null `Branch` or `Into` is mapped to "", the same as the old interpolation gave. - The four template names begin with `mend`. No existing template begins with `mend`, since `step-place-mend` does not, so the prefix picks out exactly these four. - `tests/Salon.Engine.Tests/MendTextsMoveTests.cs` is self-contained and holds copies of the old methods. Its inputs reach every branch: commits longer than, exactly, and shorter than 12 characters, and empty; a sent-back task with an address, with an empty address, and not found; and a state with no branch or into. It also covers values that contain `{{…}}` and CRLF. - No existing test was changed. The checks passed: the build, and 7,799 first-tier tests. - Step d is ticked in the plan's document, and it was built whole."

## Files reported changed

- `src/Salon.Core/Texts/mend-check.md`
- `src/Salon.Core/Texts/mend-conflict.md`
- `src/Salon.Core/Texts/mend-landing.md`
- `src/Salon.Core/Texts/mend-sent-back.md`
- `src/Salon.Engine/PlanScheduler.cs`
- `tests/Salon.Engine.Tests/MendTextsMoveTests.cs`
