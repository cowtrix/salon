---
task: 20261229-1252-reviewed
address: SAL-TK-1143
workflow: reviewed
steps: SAL-PL-108a
stopped: reviewed
started: 2026-12-29T01:52:27Z
ended: 2026-12-29T02:06:14Z
branch: sal/tk-1143
base: 82041b838164ea693656388774137feeec61730e
tokens: 301663
by-model: claude-opus-5-6=98290, claude-sonnet-5-6=105083
budget: 0
---

# Task 20261229-1252-reviewed

## Task

> A Specialist's definition gains an optional key, `samples`. This step only reads, narrows and compares it. Nothing draws a sample yet; later steps of the plan do.
>
> Start in:
> - `src/Salon.Core/Specialists.cs`: `SpecialistDefinition` gets the key, beside `SpecialistListener` as the model for a nested record. `Specialists.Parse` refuses nulls inside the definition, so nulls in `samples.paths` belong there. `CheckFields` holds the field rules; `InRepository` is the test for a path that leaves the repository. The `Strict` options already refuse an unknown key, in nested objects too.
> - `src/Salon.Core/SpecialistActivation.cs`, `SpecialistGrants`: `Common(Specialist, Specialist)` narrows. `Common(IReadOnlyList<string>, IReadOnlyList<string>)` narrows path patterns, and drops a pattern where it cannot see that the other side covers it. `Sorted` puts lists in one order so that `Changes` does not take a reordering for a change; the paths of `samples` need the same there.
> - `src/Salon.Core/SpecialistComparison.cs`: `Of` gives the rows, and `Listener` shows how a nested value is worded.
> - `src/Salon.Core/Texts/desk.md`: the bullet that begins "A Specialist is defined by one file" lists the keys and explains each briefly.
> - `docs/salon/manual/server.md`: "Specialist definitions" (the table of keys, the paragraph on a listener's shape, the list of refusals) and "Activation on this machine" (its two lists).
>
> Settled:
> - `samples` lives in the definition only. There is no local edit of it and no default rate.
> - No `paths` means every path. Two cases need care, because the existing `Common` for lists knows nothing of that meaning: where one side has no paths, the result is the other side's paths; where both have paths and nothing is common, the result is no samples at all, never samples with an empty list. An empty list in the file means the same as leaving `paths` out.
> - The hours and the paths narrow separately. A change that is slower and also wider takes the slower rate at once, and the wider paths wait.
> - `SpecialistDifference.Fingerprint` serialises the whole difference with the default options, and `Same` compares serialised text. So a null `samples` must be left out by an attribute on the property, not by options.
> - Where nothing waits, the narrowed definition must serialise exactly as the committed one, as the summary of `Common` says. Otherwise a difference would show for ever.
>
> Tests:
> - `tests/Salon.Core.Tests/SpecialistsTests.cs`: copy its `Definition` text and the call of `Specialists.Resolve` for what loads and what is refused.
> - `tests/Salon.Core.Tests/SpecialistGrantsTests.cs`: copy `A_right_reaches_only_the_hosts_both_grants_reach` for a table of accepted, committed and held samples, and `What_the_definition_withdrew_is_kept_while_something_else_waits_and_dropped_once_nothing_does` for what waits.
> - For the declined difference, compare with the serialised text as it is without the key: a fingerprint made and compared by the same new code would pass even if a null were written.
>
> The step's line, as the user approved it: **Samples in the definition.** A definition may hold `samples`, an object with `everyHours` and optional `paths`, beside `listeners` (`SpecialistDefinition` in `src/Salon.Core/Specialists.cs`). `Specialists` refuses a `samples` with no `everyHours` of 1 or more, a path that leaves the repository and an unknown key. `SpecialistGrants.Common` in `src/Salon.Core/SpecialistActivation.cs` keeps samples only where both the accepted and the committed definition have them, with the larger `everyHours` and the narrower `paths`; no `paths` means every path, and two `paths` with nothing in common leave no samples. `SpecialistComparison.Of` gives a row "Samples" that states the hours and the paths, or "None". A null `samples` is left out of the serialised definition, so that the fingerprint of a difference the person declined before this step does not change. `src/Salon.Core/Texts/desk.md` names the key among a definition's keys, so that a `specialist` task can be asked to add it. The step updates "Specialist definitions" in `docs/salon/manual/server.md`, and both lists under "Activation on this machine" there: "At once" gains a slower rate, narrower paths and the removal of samples, and "After confirmation" gains new samples, a faster rate and wider paths. On the page, the row "Samples" appears in the difference table of a Specialist's column (`src/Salon.UI/World/SpecialistColumn.razor`), which draws the rows of `SpecialistComparison.Of` and needs no change. The row keeps the rule of `docs/salon/styles/layout.md`, "The right-hand column": a difference is "a table of the field, what is accepted here and what is committed now", with the rows that are the same behind a count. Tests copy `SpecialistsTests` and `SpecialistGrantsTests`, and are to catch: a definition that asks for samples with no rate loading; a faster rate or a wider path taking effect with no confirmation; a slower rate or the removal of samples waiting for confirmation; narrowed paths widening to every path; and a definition without samples whose declined difference is asked about again.
>
> This is step SAL-PL-108a of the plan in docs/salon/plans/SAL-PL-108-sampling-of-landed-work.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-6 (high) | passed: I built `SAL-PL-108a` and ticked it. A Specialist's definition can now hold `samples`, which salon reads, narrows and compares. Nothing draws a sample yet.  **What changed** - **Loading:** `everyHours` of 1 or more is required. A path that leaves the repository, a null inside `paths` or an unknown key is refused. - **Narrowing:** samples survive only where both the accepted and committed definitions have them. The slower rate and narrower paths apply at once. If both have paths and nothing is common, there are no samples. - **Declined differences:** a null `samples` is left out of the serialised definition, so a difference declined before this change stays declined. - **Comparison:** the new "Samples" row reads, for example, "Every 24 hours; src/**", "Every hour; every path" or "None". - **Docs:** `desk.md` and `server.md` now describe the key.  **Checks:** the build passes, and the Specialist and text-rule tests I selected pass with the usual tier filter. I changed only the files the plan lists for this step.  **Worth knowing** - `"samples": null` in a definition counts as leaving the key out. - `server.md` says salon asks for at most one sample in each interval. That becomes true when `SAL-PL-108d` adds the draw. - I didn't look at the page. The column draws the comparison rows as before, and no made-up scene has samples, so it would only show "None" among the unchanged rows. | 105083 | 3ed75ba8 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-6 (high) | passed: - follow-up: Dropping a redundant samples path asks to confirm   Found by reading, not run. Where the accepted `samples.paths` are ["src/**", "src/a/**"] and the committed ones are ["src/**"], `Common(IReadOnlyList<string>, IReadOnlyList<string>)` in src/Salon.Core/SpecialistActivation.cs keeps `src/a/**` as well, because the committed `src/**` covers it. The narrowed definition then does not serialise as the committed one, so the person is asked to confirm a change that takes in no other path. Nothing gets wider, and one confirmation settles it. The task told the author to use this method, and territories and listeners' paths behave the same way today, so it is no fault of this step. A mend belongs in that shared method: leave out an accepted pattern that a pattern already kept covers. - unverified: No picture of a Samples row that waits with a rate   On the scene `specialist-operations`, the Specialist Mixed shows the row "Samples", None and None, under "9 the same", in the same table as the other rows. No made-up scene has a definition with `samples`, so a row such as "Every 24 hours; src/**" beside "(waits for you)" was not seen drawn. The words are tested in SpecialistGrantsTests and the column draws every row alike. SAL-PL-108f adds a scene of a Specialist with samples. To see the waiting row sooner, commit a definition with `samples` for an active Specialist and open its column: "Samples" should stand above the count of rows that are the same. | 196580 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `D6FCBA3692F9235D`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 12,693 tests passed

## Tool calls

- implement attempt 1: `read_file` 10, `search_files` 11, `build` 1, `test` 1, `plan_step` 1, 1 refused
- review attempt 1: `read_file` 10, `search_files` 15, `test` 1, `build` 1, `look` 2

## Friction

- refused: implement attempt 1: `read_file` refused once: "No match for after in this file."
- review finding: review attempt 1: passed with findings: "- follow-up: Dropping a redundant samples path asks to confirm   Found by reading, not run. Where the accepted `samples.paths` are ["src/**", "src/a/**"] and the committed ones are ["src/**"], `Common(IReadOnlyList<string>, IReadOnlyList<string>)` in src/Salon.Core/SpecialistActivation.cs keeps `src/a/**` as well, because the committed `src/**` covers it. The narrowed definition then does not serialise as the committed one, so the person is asked to confirm a change that takes in no other path. Nothing gets wider, and one confirmation settles it. The task told the author to use this method, and territories and listeners' paths behave the same way today, so it is no fault of this step. A mend belongs in that shared method: leave out an accepted pattern that a pattern already kept covers. - unverified: No picture of a Samples row that waits with a rate   On the scene `specialist-operations`, the Specialist Mixed shows the row "Samples", None and None, under "9 the same", in the same table as the other rows. No made-up scene has a definition with `samples`, so a row such as "Every 24 hours; src/**" beside "(waits for you)" was not seen drawn. The words are tested in SpecialistGrantsTests and the column draws every row alike. SAL-PL-108f adds a scene of a Specialist with samples. To see the waiting row sooner, commit a definition with `samples` for an active Specialist and open its column: "Samples" should stand above the count of rows that are the same."

## Files reported changed

- `docs/salon/manual/server.md`
- `src/Salon.Core/SpecialistActivation.cs`
- `src/Salon.Core/SpecialistComparison.cs`
- `src/Salon.Core/Specialists.cs`
- `src/Salon.Core/Texts/desk.md`
- `tests/Salon.Core.Tests/SpecialistGrantsTests.cs`
- `tests/Salon.Core.Tests/SpecialistsTests.cs`
