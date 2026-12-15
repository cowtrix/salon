---
task: 20261215-2109-reviewed
address: SAL-TK-441
workflow: reviewed
steps: SAL-PL-36a
stopped: reviewed
started: 2026-12-15T10:09:35Z
ended: 2026-12-15T10:12:59Z
branch: sal/tk-441
base: 9dca01baa0b7e412e9ebd659643e0d373d16cd3f
tokens: 41690
by-model: claude-opus-5-5=13833, claude-sonnet-5-5=14024
budget: 0
---

# Task 20261215-2109-reviewed

## Task

> Plan SAL-PL-36 gives a Desk's proposal its own address kind, `PR` (written SAL-PR-n). This step only defines the kind and fixes a comment.
>
> 1. In `src/Salon.Core/Addresses.cs`, add `public const string Proposal = "PR";` beside `Task` ("TK") and `Plan` ("PL"), in the same style, with a one-line XML summary saying it is the kind of a Desk's proposal. Do not change `Addresses.Parse` or `Addresses.IsKind`.
> 2. In `src/Salon.Core/Desk.cs`, change the summary of `TaskProposed.Id`. It now says the proposal's `PR` address (e.g. SAL-PR-3), and that an older log holds `TK` ids and `P1`-style ids, which are no `PR` address and are read as they are (as opaque strings).
>
> Add no test. Change no other file. Build with the build tool to confirm it compiles. Done when the constant exists, the summary is changed, and the build passes.
>
> The step's line, as the user approved it: **`PR` kind constant and id comment.** In `src/Salon.Core/Addresses.cs`, define `Addresses.Proposal = "PR"` beside `Task` and `Plan`, with a one-line summary saying it is the kind of a Desk's proposal. In `src/Salon.Core/Desk.cs`, change the summary of `TaskProposed.Id` to say that it is the proposal's `PR` address, and that an older log holds `TK` ids and `P1`-style ids, which are no `PR` address and are read as they are. Define the kind only; `Addresses.Parse` is unchanged. No test is added: `AddressTests.cs` already holds that any kind reads with or without leading zeroes, and step `b` holds the constant through what uses it.
>
> This is step SAL-PL-36a of the plan in docs/salon/plans/SAL-PL-36-proposal-address-kind-pr.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: I added `Addresses.Proposal = "PR"` and changed the `TaskProposed.Id` summary. The build passes. I added no test and ran none, as the task said.  - **Constant:** `src/Salon.Core/Addresses.cs` now has `Proposal = "PR"` right after `Plan`, with the one-line summary "The kind of a Desk's proposal." I left `Parse` and `IsKind` unchanged. - **Summary:** In `src/Salon.Core/Desk.cs`, `TaskProposed.Id` now says it is the proposal's `PR` address, such as SAL-PR-3. It also says an older log holds `TK` ids and `P1`-style ids, which are no `PR` address and are read as they are.  I ticked step `SAL-PL-36a` in the plan, and I added no package or project reference. | 14024 | 64a33855 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | passed: - note: Constant and summary match step SAL-PL-36a   `Addresses.Proposal = "PR"` sits after `Plan` in `src/Salon.Core/Addresses.cs` in the same style, with a one-line summary. `Parse` and `IsKind` are unchanged. In `src/Salon.Core/Desk.cs`, the summary of `TaskProposed.Id` now names the `PR` address and the older `TK` and `P1`-style ids, which are read as they are. The tick of SAL-PL-36a in the plan matches what was built. No test was added, which is what the step asked for. The build and the first-tier tests passed. | 27666 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `56D428D1E571B8BA`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 7,731 tests passed

## Tool calls

- implement attempt 1: `build` 1, `plan_step` 1

## Friction

- review finding: review attempt 1: passed with findings: "- note: Constant and summary match step SAL-PL-36a   `Addresses.Proposal = "PR"` sits after `Plan` in `src/Salon.Core/Addresses.cs` in the same style, with a one-line summary. `Parse` and `IsKind` are unchanged. In `src/Salon.Core/Desk.cs`, the summary of `TaskProposed.Id` now names the `PR` address and the older `TK` and `P1`-style ids, which are read as they are. The tick of SAL-PL-36a in the plan matches what was built. No test was added, which is what the step asked for. The build and the first-tier tests passed."

## Files reported changed

- `src/Salon.Core/Addresses.cs`
- `src/Salon.Core/Desk.cs`
