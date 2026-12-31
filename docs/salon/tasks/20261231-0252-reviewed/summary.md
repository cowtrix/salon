---
task: 20261231-0252-reviewed
address: SAL-TK-1176
workflow: reviewed
steps: SAL-PL-101b
stopped: reviewed
started: 2026-12-30T15:53:01Z
ended: 2026-12-30T16:17:50Z
branch: sal/tk-1176
base: 3a63ebf7ad2d0b26ac97e1ce821a00e38ef86523
tokens: 358908
by-model: claude-opus-5-6=106708, claude-sonnet-5-6=145492
budget: 0
---

# Task 20261231-0252-reviewed

## Task

> This step adds the setting, its resolver and the refusal at a task's start. It does not change what source control reads or what a task may write: SAL-PL-101c, SAL-PL-101e and later steps do that. Read "Decided" and "The author's choices" in `docs/salon/plans/SAL-PL-101-submodule-consumer-branches.md`, above all "A listed key is this machine's".
>
> Where to start
> - `src/Salon.Core/SalonConfig.cs`, record `SalonConfig`: the new property goes here. `Escalation` shows an optional object with its own record that is left out when null, so a configuration without the setting is written as before.
> - `src/Salon.Core/SalonJson.cs`, the private `Parse(string, RegisteredProviders?)`: validation. `Bad(setting, message)` gives the fault its path. `LeavesRepository` judges a path; it indexes the first character, so refuse an empty path before calling it. Refuse a null map or entry, an empty or outside path, and a missing or empty `repository`.
> - `src/Salon.Engine/RepositoryList.cs`: `Read()`, `ListedRepository` and `RepositoryListException`. `Find` also accepts a path, but the setting names a key, so match on `Key` alone. `IsKey` says what a key looks like.
> - `src/Salon.Engine/Driver.cs`, `StartAsync`: the refusal goes after `head` is set (`plan?.Tip ?? _repo.Head()`) and before `Directory.CreateDirectory(task.Directory)`, so a refused start leaves no folder, address or branch. The other refusals there throw `SalonSetupException`; `SetupError.ConfigInvalid` fits. `DataFolder` on the driver is where the list is, and it may be null.
> - `src/Salon.Engine/Factories.cs`, `ForkHoldsFactory.OfListed`: how a checkout is matched to its listed entry by full path. Match the consumer by `MainRootFolder`, since the list holds main checkouts only.
> - `src/Salon.Core/Desk.cs`, `Desk.SubmodulePaths(gitmodules)`: reads the paths out of the text of a `.gitmodules`.
>
> Settled
> - The resolver gives an answer and does not throw for a setting that does not resolve: either the consumer's listed key with each submodule's path and library folder, or the reason. The driver turns the reason into the refusal. SAL-PL-101e will call the same resolver from a wrapper around `ISourceControl` whenever a repository needs its libraries, and there an unresolved setting must stop nothing. So the resolver must not need to open a repository itself: take what it needs from the caller.
> - A list that cannot be read is a reason too. With the setting present and no data folder, nothing can be looked up, so the consumer counts as not listed.
> - Without the setting, the resolver answers before it reads the list or `.gitmodules`.
> - "No submodule in `.gitmodules`" is judged from the `.gitmodules` text of the commit the task starts from (`IRepository.ReadFileAt`), not with `SubmodulesAt`: `SimulatedRepository.SubmodulesAt` always answers none, and the text lets the simulated repository say this refusal too.
> - "Has no `salon.json`" means no file at `SalonConfig.RelativePath` in the listed repository's folder.
> - The refusal applies to every task's start, a plan's task included. Resuming a task is not part of this step.
>
> Tests
> - Parsing: copy the form of `tests/Salon.Core.Tests/CheckTimeoutConfigTests.cs`.
> - Refusals: copy the set-up of `tests/Salon.Engine.Tests/ForkHoldDriverTests.cs`, which has a `SimulatedTestRepo`, a `TempFolder` as the data folder and `new RepositoryList(_data.Path, _repo.Source).Add(_repo.Root)`. Cover each of the five reasons, checking that the message names the path and the key, and that a refused start leaves no task folder. Cover a setting that resolves and starts, and a repository without the setting that starts although `repositories.json` cannot be parsed, if nothing else in a start already refuses that; otherwise show it on the resolver.
> - Nothing here needs real git, so `SubmoduleTests` need not grow.
>
> Manual
> In `docs/salon/manual/workflows.md`, "Git submodules", give the setting's form, that the key is the one this machine's list gave the repository, and when a start is refused. The rest of that section stays true after this step, so do not say yet that salon reads or writes the listed library.
>
> The step's line, as the user approved it: **Opt-in setting for shared submodules.** `SalonConfig` and `SalonJson` (`src/Salon.Core/`) gain the setting of choice 87 of SAL-TK-1097, `"sharedSubmodules": { "Modules/X": { "repository": "<listed key>" } }`, which names, for a submodule's path, the listed repository behind the submodule. A new resolver in `Salon.Engine` turns the setting into the consumer's listed key and the library folders from `RepositoryList`. A task is refused at its start, with a reason that names the path and the key, where: the consumer or the named repository is not listed; the named repository is the consumer; the named repository has no `salon.json`; or the path is no submodule in the consumer's `.gitmodules`. A repository without the setting reads no list it did not read before. `docs/salon/manual/workflows.md` gains the setting under "Git submodules". Tests: the parsing in `Salon.Core.Tests`, and each refusal with the simulated repository where it can say it.
>
> This is step SAL-PL-101b of the plan in docs/salon/plans/SAL-PL-101-submodule-consumer-branches.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-6 (high) | passed: I added the `sharedSubmodules` setting, its resolver and the refusal at a task's start, and ticked SAL-PL-101b.  **What changed** - **Setting:** `SalonConfig.SharedSubmodules` maps a submodule's path to `{ "repository": "<listed key>" }`. It is left out when not given. A null map or entry, an empty or outside path, and a missing or blank `repository` are refused when the file is parsed. - **Resolver:** the new `src/Salon.Engine/SharedSubmodules.cs` answers one of three ways:   - null if the repository has not opted in, without reading the list or `.gitmodules`;   - `Resolved`, with the consumer's key and each library's folder;   - `Unresolved`, with the reason.    It opens no repository itself, so SAL-PL-101e can call it. - **Refusal:** `Driver.StartAsync` refuses the start before any task folder, address or branch is made. The reason names the path and the key. - **List helper:** `RepositoryList` gained an internal `IsAt`, used to find the consumer by its folder. - **Manual:** "Git submodules" in `docs/salon/manual/workflows.md` gives the setting's form, the key and the five cases that refuse a start. An unreadable list is covered under "not listed". - **Tests:** `SharedSubmodulesConfigTests` covers parsing. `SharedSubmoduleStartTests` covers each refusal, a start that succeeds and an unreadable list.  **Behaviour to know** - A setting written as `{}` counts as not opted in. - Paths must match `.gitmodules` exactly, so `Modules/X/` or `Modules\X` is refused as no submodule. - Where several entries are wrong, the refusal names only the first one found. - The unreadable-list case for a repository without the setting is tested on the resolver only. A full start with a data folder also reads the list to check for fork holds, so it could not show this.  **Verification:** the build passed, and so did the selected first-tier tests, including the new ones. I did not run the whole first tier, which the `check` step does, or the process tier, as nothing that starts git, salon or a server changed. Nothing is left undone. | 145492 | b43fe521 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-6 (high) | passed: - follow-up: Two settled cases have no test of their own   Both behaviours are right in the code as read, so neither holds the change. (1) `SharedSubmodules.Resolve` with the setting present and a null list (no data folder) must answer that the consumer is not listed; no test in `SharedSubmoduleStartTests` passes null. (2) `.gitmodules` must be judged from the commit the task starts from; every test commits the same text that stands in the working folder, so a driver that read the working file would pass too. A row that changes `.gitmodules` without committing it would tell them apart. SAL-PL-101e, which calls the same resolver, is a natural place for both. | 213416 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `8425C62CCAB4854F`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 12,903 tests passed

## Tool calls

- implement attempt 1: `read_file` 17, `search_files` 12, `build` 1, `test` 1, `plan_step` 1
- review attempt 1: `read_file` 9, `search_files` 13, `test` 1

## Friction

- waited: 14 min in all to start or for the machine's resources
- review finding: review attempt 1: passed with findings: "- follow-up: Two settled cases have no test of their own   Both behaviours are right in the code as read, so neither holds the change. (1) `SharedSubmodules.Resolve` with the setting present and a null list (no data folder) must answer that the consumer is not listed; no test in `SharedSubmoduleStartTests` passes null. (2) `.gitmodules` must be judged from the commit the task starts from; every test commits the same text that stands in the working folder, so a driver that read the working file would pass too. A row that changes `.gitmodules` without committing it would tell them apart. SAL-PL-101e, which calls the same resolver, is a natural place for both."

## Files reported changed

- `docs/salon/manual/workflows.md`
- `src/Salon.Core/SalonConfig.cs`
- `src/Salon.Core/SalonJson.cs`
- `src/Salon.Engine/Driver.cs`
- `src/Salon.Engine/RepositoryList.cs`
- `src/Salon.Engine/SharedSubmodules.cs`
- `tests/Salon.Core.Tests/SharedSubmodulesConfigTests.cs`
- `tests/Salon.Engine.Tests/SharedSubmoduleStartTests.cs`
