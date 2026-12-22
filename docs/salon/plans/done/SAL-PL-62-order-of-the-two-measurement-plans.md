# Plans SAL-PL-60 and SAL-PL-61: order written as after waits

Territory: docs/salon/plans/SAL-PL-60-file-overviews-in-read-file.md, docs/salon/plans/SAL-PL-61-compression-note-and-brief-rule.md

Two plans were written at the same time, and neither planner could see the other's plan. This plan makes the order between them right and enforced, and makes each plan's text match the fact that the other exists. It builds no code.

## What is there already

- `docs/salon/plans/SAL-PL-60-file-overviews-in-read-file.md`: file overviews in `read_file`. Its step `SAL-PL-60c` reads `{after b, SAL-PL-61n; large}`.
- `docs/salon/plans/SAL-PL-61-compression-note-and-brief-rule.md`: a note after compression and a shared rule for briefs. Its step `SAL-PL-61m` is the human measurement of briefs, and its gate `SAL-PL-61n`, "Brief comparison before overviews", lands the comparison. No step of `SAL-PL-61` waits on `SAL-PL-60`.

## Decided

- The person chose the order (2026-12-22): `SAL-PL-61` lands first, since its baseline and brief measurements must be taken before overviews change what `read_file` returns.
- The request (2026-12-22): every cross-plan order is an `after` wait with the full address.

## The author's choices

- `SAL-PL-60c` waits on `SAL-PL-61n`, not `SAL-PL-61m`. The comparison exists only once the person accepts it at the gate, and `SAL-PL-61n` waits on `SAL-PL-61m`.
- `SAL-PL-60f` also waits on `SAL-PL-61g`, where `salon measure`, `StepSelection`, `ReadPassage` and `CompressionMeasure` land. `SAL-PL-60c` covers the wait already, but the plan check refuses only redundant waits on letters of the plan's own address, and the request asks for the dependency to be explicit.
- `SAL-PL-60b`, `SAL-PL-60d` and `SAL-PL-60e` take nothing from `SAL-PL-61` and keep no cross-plan wait.

## Steps

- [x] [[a]] {gate} **Order of SAL-PL-60 and SAL-PL-61 landed.** The two plans are merged with `SAL-PL-60c` waiting on `SAL-PL-61n` and `SAL-PL-60f` on `SAL-PL-61g`, and the prose of both plans says the same.
  - Read: `docs/salon/plans/SAL-PL-60-file-overviews-in-read-file.md`, "The author's choices"
