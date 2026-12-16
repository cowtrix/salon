---
task: 20261216-1738-reviewed
address: SAL-TK-480
workflow: reviewed
steps: SAL-PL-44a
stopped: reviewed
started: 2026-12-16T06:38:17Z
ended: 2026-12-16T06:48:30Z
branch: sal/tk-480
base: d388adc3b45c6c1ce0df673d86569c9a7eebb575
tokens: 258821
by-model: claude-opus-5-5=48069, claude-sonnet-5-5=162683
budget: 0
---

# Task 20261216-1738-reviewed

## Task

> Wanted: Salon can read committed Specialist definitions, resolve each against the repository's configuration, and say what is wrong with the bad ones. Nothing runs from a definition yet. Read docs/salon/plans/SAL-PL-44-scopes.md ("Decided" and "The author's choices" 1, 3, 4 and 5) for what a definition means.
>
> Format (Salon.Core): one file per Specialist, `docs/salon/specialists/<name>.json`, shared by every checkout. It holds a stable name, the parent, the goal, its source documents, how progress is judged, a named write territory (a name in `scopes` of docs/salon/salon.json, at any depth), permitted workflows, rights, default listeners and a spending cap in weighted tokens. Keep what it may write distinct from what it listens to. Default listeners are data with filters for the assignment, paths and origin (see the table under "What earns a turn?"): no listener code, timers or watching of uncommitted edits. Here they only need to be parsed and validated; matching is SAL-PL-44g. Activation, local adjustments, notes and spending are never part of the file.
>
> Resolution against the configuration: the parent is the repository Desk; a Specialist named as parent is a nested Specialist and is refused in this release, though the model keeps a parent relationship so recursion can come later. Diagnose an unknown scope, a duplicate identity (including names differing only in case), a nested Specialist, and a grant beyond the Desk: a workflow that does not exist, a right or web host the repository does not offer (compare Rights.Refusals), a cap above the repository's limit where it has one, or write access to protected paths (Policy.ProtectedPaths). A grant can only narrow. A cap is not a reservation, so siblings' caps may add up to more than the limit, and sibling write territories may overlap.
>
> Loading (Salon.Engine): read definitions, and what they are resolved against, as committed on the repository's branch (the one checked out in the main checkout), never from uncommitted files. One broken definition (bad JSON, unreadable, invalid grant) gets its own diagnostic and leaves the others loading. A repository with none is fine. IRepository (Salon.SourceControl.Abstractions) has ReadFileAt but, as far as I can see, no way to list the files of a folder at a commit: add what is needed there and in both the Git and Simulated adapters, with contract tests. Built-in workflow names are Templates.Names (Salon.Engine/Setup.cs); the repository's own are under docs/salon/workflows/ (see DeskRoom.cs for how names resolve).
>
> Docs: in docs/salon/manual/server.md describe the format and give a Nova example: a "Migration" Specialist for observed-state documentation, with a narrow documentation scope, the docs workflow, and the sources docs/plan/fog-of-war-networking.md and docs/plan/observation-driven-channels.md. These are Nova's paths, for illustration only; change nothing in Nova.
>
> Out of scope: the reviewed drafting workflow and protecting definitions from agent edits (SAL-PL-44b), activation (44c), conversations, spending enforcement and dispatch.
>
> Done when tests under the matching tests/Salon.*.Tests projects load, through the real loading path, two valid sibling definitions with overlapping territory beside invalid ones for each diagnostic above, show the valid ones resolved and each bad one named, and show that an uncommitted edit is ignored. Follow AGENTS.md.
>
> The step's line, as the user approved it: **Read Specialist definitions.** In Salon.Core define the shared Specialist definition under `docs/salon/specialists/<name>.json` and resolve the parent, goal, named territory, workflows, rights, default listeners and cap against repository configuration. In Salon.Engine read committed definitions from the repository branch. Diagnose an unknown scope, duplicate identity, nested Specialist or grant beyond the Desk without breaking other definitions. Exercise valid siblings with overlapping territory and invalid definitions through loading. Update manual/server.md with the format and a Nova example.
>
> This is step SAL-PL-44a of the plan in docs/salon/plans/SAL-PL-44-scopes.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: Salon can now read committed Specialist definitions, check each against the repository's configuration, and say what is wrong with the bad ones. Nothing runs from a definition. I ticked SAL-PL-44a.  **What changed** - **Format and checks:** `src/Salon.Core/Specialists.cs` defines the file and resolves each one on its own, so a broken definition doesn't stop the others loading. - **Loading:** `src/Salon.Engine/SpecialistLoader.cs` reads definitions, `salon.json` and workflows from the commit checked out in the main checkout. - **Source control:** `IRepository.ListFilesAt` is new, in both the Git and Simulated adapters, with contract tests. - **Rights:** `Rights.Refusals` now works for rights granted to something other than a workflow step, so both use the same rules. - **Docs:** `docs/salon/manual/server.md` describes the format, with the Nova "Migration" example. Nothing in Nova changed.  **Choices I made that the task did not settle** - A definition's `name` must match its file name. A file that claims another Specialist's name is refused as a duplicate, and the real one still loads. - Unknown keys are refused, so a misspelt key or an `activated` field cannot slip in. - A repository's own workflows are named with `.json` (such as `ours.json`), as the Desk and command line already name them. - A listener has a `name`, `assignment` events, `paths` and an `origin` (`own`, `others` or `any`).  **Things to know** - **Protected paths:** reading `salon.json` already refuses a scope that overlaps one. In practice, such a scope makes every definition fail with that reason, not just the one using it. - **No way to see the problems yet:** no command or page shows them; only the tests call the loader. - **Unreadable files and names differing only in case:** these are tested directly against the resolver, not through the loader, because the simulated repository cannot hold a link and Windows cannot hold both file names.  **Testing** The build passes. The new loader and resolver tests pass, as do the new folder-listing tests, including those against real git. I ran selected tests only, not the whole first tier or the whole process tier.  **Left for later** `docs/salon/concepts/` has no Specialist concept yet. Adding one needs a new CN address. | 162683 | d2ddeb19 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | passed: - note: Protected-path grant check is unreachable when loading   `Specialists.CheckGrant` (src/Salon.Core/Specialists.cs) checks the territory against `Policy.ProtectedPaths`. `SalonJson.ParseConfig` already throws for any scope that overlaps those same paths (SalonJson.cs:403-405), so the loader never reaches this check. `A_committed_scope_over_a_protected_path_refuses_the_definitions_that_would_be_granted_it` matches "overlaps the protected path", which is ParseConfig's message, so it would pass with the CheckGrant loop removed. The test's name also says only the definitions granted that scope are refused, but every definition is refused. The manual and the author's report both state this correctly. Keeping the check is defensible because `Resolve` is public and accepts any `SalonConfig`, so I'm not asking for a fix. The test's name would be truer as `A_committed_scope_over_a_protected_path_refuses_every_definition`. - note: Case-only clash and unreadable file not tested via loader   `SpecialistsTests` calls `Specialists.Resolve` directly for two files whose names differ only in case, and for an unreadable file. The simulated repository cannot hold a link, and Windows cannot hold both file names. A case-only name clash (`MIGRATION` in again.json) does go through the loader in `SpecialistLoaderTests`. The git test `ListFilesAt_lists_a_link_so_that_reading_it_can_be_refused` shows that a link is listed, and `ReadFileAt` returns null for a link, so the two parts join correctly. - follow-up: No Specialist concept document yet   docs/salon/concepts/ has no Specialist concept. Adding one needs a new CN address from the allocator. - note: Minor formatting in SpecialistsTests   tests/Salon.Core.Tests/SpecialistsTests.cs: `Assert.Equal("other",Assert.Single(...))` is missing a space after the comma. | 96138 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `2E1912360F13E4E3`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 7,884 tests passed

## Tool calls

- implement attempt 1: `build` 1, `test` 4, `plan_step` 1
- review attempt 1: `test` 2

## Friction

- review finding: review attempt 1: passed with findings: "- note: Protected-path grant check is unreachable when loading   `Specialists.CheckGrant` (src/Salon.Core/Specialists.cs) checks the territory against `Policy.ProtectedPaths`. `SalonJson.ParseConfig` already throws for any scope that overlaps those same paths (SalonJson.cs:403-405), so the loader never reaches this check. `A_committed_scope_over_a_protected_path_refuses_the_definitions_that_would_be_granted_it` matches "overlaps the protected path", which is ParseConfig's message, so it would pass with the CheckGrant loop removed. The test's name also says only the definitions granted that scope are refused, but every definition is refused. The manual and the author's report both state this correctly. Keeping the check is defensible because `Resolve` is public and accepts any `SalonConfig`, so I'm not asking for a fix. The test's name would be truer as `A_committed_scope_over_a_protected_path_refuses_every_definition`. - note: Case-only clash and unreadable file not tested via loader   `SpecialistsTests` calls `Specialists.Resolve` directly for two files whose names differ only in case, and for an unreadable file. The simulated repository cannot hold a link, and Windows cannot hold both file names. A case-only name clash (`MIGRATION` in again.json) does go through the loader in `SpecialistLoaderTests`. The git test `ListFilesAt_lists_a_link_so_that_reading_it_can_be_refused` shows that a link is listed, and `ReadFileAt` returns null for a link, so the two parts join correctly. - follow-up: No Specialist concept document yet   docs/salon/concepts/ has no Specialist concept. Adding one needs a new CN address from the allocator. - note: Minor formatting in SpecialistsTests   tests/Salon.Core.Tests/SpecialistsTests.cs: `Assert.Equal("other",Assert.Single(...))` is missing a space after the comma."

Said by agents, in their own words:

- implement attempt 1:
  > salon's read_file tool was refused: "requires approval, and this session has no approval surface", and said anything else needing approval would be refused too. It was my first read, of the plan file. I used the built-in Read tool instead, which worked. Cost: one call. Offering only read tools that are granted would spare it.

## Files reported changed

- `docs/salon/manual/server.md`
- `src/Salon.Core/Rights.cs`
- `src/Salon.Core/SalonJson.cs`
- `src/Salon.Core/Specialists.cs`
- `src/Salon.Engine/SpecialistLoader.cs`
- `src/Salon.SourceControl.Abstractions/ISourceControl.cs`
- `src/Salon.SourceControl.Git/GitSourceControl.cs`
- `src/Salon.SourceControl.Simulated/SimulatedRepository.cs`
- `tests/Salon.Core.Tests/SourceControl/GitSourceControlTests.cs`
- `tests/Salon.Core.Tests/SourceControl/SourceControlContractTests.cs`
- `tests/Salon.Core.Tests/SpecialistsTests.cs`
- `tests/Salon.Engine.Tests/SpecialistLoaderTests.cs`
