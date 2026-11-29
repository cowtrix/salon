---
task: 20261129-2256-reviewed
address: SAL-TK-77
workflow: reviewed
stopped: gate
started: 2026-11-29T11:56:30Z
ended: 2026-11-29T12:00:14Z
branch: sal/tk-77
base: fb87609727cd04cfa1d2b3f01620f6e556731639
tokens: 114079
budget: 0
---

# Task 20261129-2256-reviewed

## Task

> Do step R2 of docs/salon/plans/rights_plan.md ("`rights` in `salon.json`"). Read the plan's Decided section, Proposed shape item 2, "Cost and fit" and the R2 step first. Read each code location it cites yourself (SalonConfig.cs, SalonJson.cs: ParseConfig, Serialize, and how `scopes` is read, checked and round-tripped). R1 has merged: src/Salon.Core/Rights.cs holds the registry. Use its right names where they apply.
>
> Wanted: an optional `rights` section in salon.json, beside `scopes`.
> - It names which rights the repository offers and their limits. For `web-read`: `hosts` (a list of hosts), `any` (a flag, off by default, saying whether `any` host may be offered), the size cap, the time cap and the count of fetches. For `search`: the provider name and the count of queries. Keep the shapes small. Do not add the provider key.
> - Load validates it: an unknown right, a limit below 1, and a host that is not a plain host name (no scheme, path, query, port or spaces) are refused with a message naming the problem.
> - A file without the section reads as before, with no rights offered.
> - `SalonJson.Serialize` writes the section back as given, as it does for `scopes`. A test must show read, write, read gives an equal config, and that a config without the section serialises with no `rights` key.
>
> Do not add Step.Rights, Assembly changes, the fetch or search tools, or events. Those are later steps. Do not edit docs/salon/salon.json (agents may not). Write only under src/ and tests/, in the first tier. In your closing account, name any member that differs from the plan.

## Steps

| Step | Attempt | Model | Result | Tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: `salon.json` now takes an optional `rights` section beside `scopes`. The 25 `RightsConfigTests` pass, and the build is clean with warnings as errors. The earlier run of `ScopeConfigTests` and `SalonJsonTests` passed too, apart from my own test's bad reader name. I did not run the whole first tier.  **What changed** - **Section shape:** `rights` holds `web-read` and `search`.   - `web-read` takes `hosts`, `any` (off by default), `maxBytes`, `timeoutSeconds` and `fetches`.   - `search` takes `provider` and `queries`. There is no provider key. - **Validation:** load refuses the following, each with a message that names the problem:   - an unknown right   - a key a right doesn't take, such as a misspelled `hostz`   - a limit below 1   - a host with a scheme, path, query, port, `@`, `*`, spaces, empty labels or an empty name   - a `search` with no provider - **Missing section:** a file without it reads with `Rights` null and serialises with no `rights` key. `"rights": null` reads the same way. - **Round-trip:** `SalonJson.Serialize` writes the section as given. A limit that wasn't given is left out, and `any` is written only when true. The tests read, write and read again, and compare the config and the written text. - **Files:** the code is in `src/Salon.Core/SalonConfig.cs`, `src/Salon.Core/SalonJson.cs` and `src/Salon.Core/Rights.cs`. The tests are in `tests/Salon.Core.Tests/RightsConfigTests.cs`.  **Members that differ from the plan** - **Not in the plan:** I added `Rights.WebRead`, `Rights.Search` and `Rights.Offerable` to `Rights.cs`. R1's registry had only the four existing rights, and the load check needed these names. I did not add them to `Rights.All`, so the tool names offered are unchanged. - **Default limits:** the plan gives no defaults. I added `WebReadConfig.DefaultMaxBytes` (1,000,000), `DefaultTimeoutSeconds` (30) and `DefaultFetches` (20), and `SearchConfig.DefaultQueries` (10). The fetch and search steps read them through the `...OrDefault` properties. These numbers are my own picks, so change them if you want others. - **Equality:** `WebReadConfig` has its own `Equals` so `hosts` compares by content. `SalonConfig` as a whole still has no value equality because of its dictionaries, so the tests compare the rights parts and the written text instead.  I did not add `Step.Rights`, Assembly changes, the fetch or search tools, or events. I did not edit `docs/salon/salon.json`. | 71346 | 8eed73d4 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | passed: - No blocking findings. The change does step R2 as asked. `SalonConfig.Rights` is a `RightsConfig?` holding `web-read` (hosts, any, maxBytes, timeoutSeconds, fetches) and `search` (provider, queries). There is no provider key. - Load validation (`CheckRightsShape` and `CheckRights`, called from `SalonJson.ParseConfig`) refuses each of these with a message that names it: an unknown right, an unknown key, a limit below 1, a host that is not a plain host name (scheme, path, query, port, spaces, wildcard, empty label, userinfo) and a search with no provider. - A file without the section reads as before: `Rights` is null. Serialising that config writes no `rights` key, because `JsonIgnore(WhenWritingNull)` leaves it out. Values that were not given are also left out on write, so the section is written back as given, including on the path that patches in weights and readers. - `RightsConfigTests` covers read → write → read. It checks that the rights parts are equal and that the serialised text comes out the same, and it checks that a config without the section writes no key. Its 25 tests pass in the first tier. The full build and test checks also passed. - Minor, not blocking: `Rights.cs` gains `WebRead`, `Search` and `Offerable`. The plan's R2 file list names only `SalonConfig.cs`, `SalonJson.cs` and tests, but the task asks for the registry's right names, so this addition is reasonable. - Minor, not blocking: `IsPlainHost` accepts labels with a leading or trailing hyphen and accepts `_`. These are not strict hostname rules, but the task's criteria (no scheme, path, query, port or spaces) are met. | 42733 |  |

## Checks

- check attempt 1: `build` exited 0
- check attempt 1: `test` exited 0

## Tool calls

- implement attempt 1: `test` 2
- review attempt 1: `test` 1

## Files reported changed

- `src/Salon.Core/Rights.cs`
- `src/Salon.Core/SalonConfig.cs`
- `src/Salon.Core/SalonJson.cs`
- `tests/Salon.Core.Tests/RightsConfigTests.cs`
