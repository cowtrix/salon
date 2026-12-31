---
task: 20261231-1315-specialist
address: SAL-TK-1208
workflow: specialist
stopped: gate
started: 2026-12-31T02:15:55Z
ended: 2026-12-31T02:19:03Z
branch: sal/tk-1208
base: dda5eff624e53b3fea5a77013f72ad42a45dd6a6
tokens: 88696
by-model: claude-opus-5-6=28759, claude-sonnet-5-6=31178
budget: 0
---

# Task 20261231-1315-specialist

## Task

> The person wants the Specialist `critic` to be given samples of landed work, at most one every hour. Salon has this as the key `samples` of a Specialist's definition.
>
> ## The change
>
> In `docs/salon/specialists/critic.json`, add this key after `listeners`:
>
> ```json
> "samples": { "everyHours": 1, "paths": ["src/**", "tests/**"] },
> ```
>
> Change nothing else in the file.
>
> ## What is settled
>
> - **One hour.** The person asked for it, and 1 is the least that `everyHours` takes.
> - **The paths.** The goal of `critic` is the design of the code in `src/` and `tests/`, so a landing that changes neither is not sampled.
> - **The goal and `listeners` stay.** The goal forbids a listener that gives a turn for each landing. Samples are no such thing: salon draws one landing at random, at most one an hour, and none where nothing landed.
> - **The cap stays 500,000.** What a sample costs has not been measured. The cap bounds it until then.
>
> ## Where to look
>
> - `docs/salon/manual/server.md`, "Specialist definitions" (the keys, and what `samples` holds) and "Samples of landed work" (the draw).
> - `src/Salon.Core/Specialists.cs`, `SpecialistSamples` and the check of `definition.Samples`.
>
> ## Done when
>
> The key is as above, every other value is unchanged, and `check_definition` finds no problem. If `check_definition` refuses the key `samples` as unknown, the salon that runs this task is older than the feature: say exactly that in your report, and do not leave the key out or put a listener in its place.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| write | 1 | claude-sonnet-5-6 (high) | passed: I added `"samples": { "everyHours": 1, "paths": ["src/**", "tests/**"] },` after `listeners` in `docs/salon/specialists/critic.json`. Nothing else in the file changed. `check_definition` passes, so the salon running this task knows the `samples` key.  **After landing:** new `samples` don't take effect until you confirm the difference on this machine (`docs/salon/manual/server.md`, "Activation on this machine"). If `critic` isn't active here, it gets no samples until you activate it.  Nothing asked for is left undone. I did not see a sample drawn, and what one costs is still unmeasured, so the 500,000 cap is what limits it for now. | 31178 | 25df663a |
| review | 1 | claude-opus-5-6 (high) | passed: - unverified: No sample drawn for `critic` yet, so its cost is unknown   The added line in docs/salon/specialists/critic.json is exactly the one the task gives, it is the only line changed, and `check_definition` passes the draft. No tool of this task can draw a sample. After the merge, confirm the changed definition of `critic` on this machine: new `samples` take effect only then (docs/salon/manual/server.md, "After confirmation"). Only work landed after that is drawn from. Expect `sample (<address>)` under "Why it will take a turn" in the column of `critic`, an hour or slightly more after a landing that changes `src/` or `tests/`, if `critic` may take a turn then. The spending of that turn, set against the cap of 500,000, shows how many samples the cap allows. | 57518 |  |

## Texts that judged

- review attempt 1: role `F8F8C9B6EB895510`, templates `2335C7A7A982841B`

## Tool calls

- write attempt 1: `read_file` 2, `search_files` 2, `check_definition` 1
- review attempt 1: `read_file` 2, `check_definition` 1, `search_files` 4

## Friction

- review finding: review attempt 1: passed with findings: "- unverified: No sample drawn for `critic` yet, so its cost is unknown   The added line in docs/salon/specialists/critic.json is exactly the one the task gives, it is the only line changed, and `check_definition` passes the draft. No tool of this task can draw a sample. After the merge, confirm the changed definition of `critic` on this machine: new `samples` take effect only then (docs/salon/manual/server.md, "After confirmation"). Only work landed after that is drawn from. Expect `sample (<address>)` under "Why it will take a turn" in the column of `critic`, an hour or slightly more after a landing that changes `src/` or `tests/`, if `critic` may take a turn then. The spending of that turn, set against the cap of 500,000, shows how many samples the cap allows."

## Files reported changed

- `docs/salon/specialists/critic.json`
