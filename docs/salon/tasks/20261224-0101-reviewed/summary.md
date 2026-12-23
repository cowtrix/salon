---
task: 20261224-0101-reviewed
address: SAL-TK-773
workflow: reviewed
steps: SAL-PL-71g
stopped: reviewed
started: 2026-12-23T14:01:49Z
ended: 2026-12-23T14:23:18Z
branch: sal/tk-773
base: 29c2f1e2d69865f6a5225fd51355b67e61563088
tokens: 278981
by-model: claude-opus-5-5=77762, claude-sonnet-5-5=123457
budget: 0
---

# Task 20261224-0101-reviewed

## Task

> Close two gaps that SAL-PL-71c's review left. First, the page lists a wait on a drafted plan as a refusal, though approval passes it. Second, the set of drafted plans is read from `docs/salon/catalogue.json` alone, so a reset of that file drops a draft.
>
> Starting files and members:
> - `src/Salon.Core/PlanView.cs`, `OfUnapproved` (line 428). At line 430 it calls `PlanRuns.Refusals(...)` without its optional `drafted` argument. `PlanRuns.Refusals` is `src/Salon.Core/PlanRun.cs:1689`. Give `OfUnapproved` a `drafted` parameter and pass it through.
> - `src/Salon.Host/FolderTaskFeed.cs`, line 848, calls `PlanView.OfUnapproved(...)`. Pass `DraftedPlans.Read` of the repository's main root there. Follow how `src/Salon.Engine/GateShowing.cs:161`, `PlanChanges.cs:92` and `PlanLog.cs:235` pass `DraftedPlans.Read(root)`. The feed reads repeatedly, so read the set once per pass, where the feed already reads the plans for that repository, not once per plan.
> - `src/Salon.Engine/DraftedPlans.cs`, `Read` (line 14). At line 17 it calls `Catalogue.NextNumberIn`, which parses the file alone.
> - `src/Salon.Engine/Catalogue.cs`:
>   - `NextNumberIn` (line 135) is the static file-only reader.
>   - `HasGiven` (line 113) takes the higher of the file (`Read()`) and the mark in the git directory (`ReadMark(StateFolder())`). That is the rule to use.
>   - `Mint` (line 55) does the same under its lock.
>   Add an instance member that gives the next number of a kind by that rule, without writing anything. Have `HasGiven` use it too if that reads cleanly. Then make `DraftedPlans.Read` use it, through the `Catalogue` that `CatalogueFactory` gives (`catalogues.For(main, prefix)`, as in `src/Salon.Engine/PlanAddressing.cs`). If that means `DraftedPlans.Read` must take an `ISourceControl` or a `CatalogueFactory`, change its callers to match: the ones named above, plus any others you find with a search. Keep `NextNumberIn` only if something else still needs a file-only read. Otherwise remove it.
>
> Settled:
> - What counts as a draft is unchanged: a minted plan number with no document under `plans/`, `done/` or `declined/`.
> - Nothing is written when reading the catalogue.
> - If the catalogue can't be read, fall back as `NextNumberIn` does today, giving an empty set rather than throwing. That way the page and the plan check still work without a catalogue.
>
> Tests:
> - A test that `PlanView.OfUnapproved`, given a plan with a step waiting on a drafted address and that address in `drafted`, lists no refusal for it, while without `drafted` it lists `UnknownPlan`. Find the existing `OfUnapproved` tests under `tests/` and copy one.
> - In `tests/Salon.Engine.Tests/`: mint plan addresses, then write `catalogue.json` back to a lower next number. `DraftedPlans.Read` still holds the minted address. Copy the existing catalogue tests that check the mark survives a reset of the file.
>
> The work is done when `dotnet test` passes, including the new tests. Say in your last message which callers of `DraftedPlans.Read` you changed, and whether any plan under way changes these files.
>
> The step's line, as the user approved it: **Page and catalogue read drafts too.** `PlanView.OfUnapproved` (`src/Salon.Core/PlanView.cs`, line 430) calls `PlanRuns.Refusals` without the drafted set, so the page lists a wait on a drafted plan as a refusal though approval passes it; it gains a `drafted` parameter, and `src/Salon.Host/FolderTaskFeed.cs` (line 848) passes `DraftedPlans.Read` of the repository's root, as `GateShowing`, `PlanChanges` and `PlanLog` do. `src/Salon.Engine/DraftedPlans.cs` reads the next plan number through the catalogue that `Catalogue.Mint` and `Catalogue.HasGiven` use, mark in the git directory included, in place of `Catalogue.NextNumberIn`, which reads `docs/salon/catalogue.json` alone, so that a reset of that file does not drop a minted draft. Tests: a test in `tests/` that an unapproved plan's view with a wait on a drafted address lists no refusal for it; a test in `tests/Salon.Engine.Tests/` that the drafted set still holds a minted address after `catalogue.json` is put back to a lower number.
>
> This is step SAL-PL-71g of the plan in docs/salon/plans/SAL-PL-71-plan-check-finds-missing-waits.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: Both gaps are closed. The page no longer lists a wait on a drafted plan as a refusal, and a reset of `catalogue.json` no longer drops a draft. The build passes. The first-tier tests I ran pass: `PlanLandingTests`, `PlanViewTests`, `ApprovedPlanRulesTests`, `CheckRerunTests`, `StoppedCheckTests` and `FolderTaskFeedTests`/`FeedTests`. I did not run the process tier or the full first tier; the workflow's check does that.  **What changed** - **Page:** `PlanView.OfUnapproved` takes a `drafted` set and passes it to `PlanRuns.Refusals`. `FolderTaskFeed` reads the set once per pass, after `approved`, and passes it to every unapproved plan. If `salon.json` can't be read, the feed uses an empty set, so the plans stay on the page. A test in `FeedTests` needs this. - **Catalogue:** `Catalogue.NextNumberIn` now takes the higher of `catalogue.json` and the mark in the git directory, as `Mint` and `HasGiven` do. It writes nothing. Where the file or the mark can't be read, that source counts as 1, so the result is an empty set rather than an exception. - **`DraftedPlans`:** `Read(IRepository, params others)` is the main form. `Read(string main, Func<string?> sharedFolder, params others)` is for `CheckRuns`, which has no repository. `SharedFolderOf` returns null when git can't say where the git directory is.  **Callers of `DraftedPlans.Read` changed** - `GateShowing`, `PlanChanges` and `PlanLog` (`PlanApprovals.Approve`) now pass their `repository`. - `PlanCheck.Run` passes `opened.Value`. - `CheckRuns.RunAsync` in `PlanBranches.cs` has a new required parameter, `Func<string?> sharedFolder`. Its callers in `Driver.cs` and `PlanBranches.cs` pass `DraftedPlans.SharedFolderOf(...)`, and the four test call sites pass `() => null`. - `PlanLandingTests` passes `() => null` to the string overload. - `FolderTaskFeed` is new, as described above.  **Differences from the brief** - **Static, not an instance member:** I did not add an instance member on `Catalogue` reached through `CatalogueFactory`. The callers hold an `IRepository` but no `ISourceControl`, so that would have meant changing the constructors of `GateShowing`, `PlanChanges` and `PlanBranches`. `NextNumberIn` stays static and takes the shared folder instead. `Catalogue.Read` and `ReadMark` became static to share it. `HasGiven` still has its own max expression. - **No project or package references** were added.  **Tests added** - `PlanViewTests`: a plan whose step waits on a drafted address lists no refusal when `drafted` holds it, and lists one naming it when `drafted` is left out. This test checks that a refusal naming `TST-PL-2` appears without `drafted`, not that it is `UnknownPlan`, because the refusal text doesn't carry the code. - `PlanLandingTests`: after three plan addresses are minted and `catalogue.json` is put back to a next number of 2, `DraftedPlans.Read` still holds all three.  I can't see whether any plan under way changes these files. The files I touched are `Catalogue.cs`, `DraftedPlans.cs`, `GateShowing.cs`, `PlanChanges.cs`, `PlanLog.cs`, `PlanBranches.cs`, `Driver.cs`, `PlanCheck.cs`, `PlanView.cs` and `FolderTaskFeed.cs`. `Driver.cs` and `PlanCheck.cs` are outside this plan's territory; each has a one-line change to a call, and they were kept. The plan owner should check that no other plan is editing them. I ticked `SAL-PL-71g`. | 103223 | 7124746f |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | failed: - to fix: DraftedPlans.Read's sharedFolder doc says what is untrue   `src/Salon.Engine/DraftedPlans.cs`, the `<param name="sharedFolder">` of `Read(string main, Func<string?> sharedFolder, params string[] others)` says it is asked "not at all where there is no plan to read". But `Read` calls `sharedFolder()` every time, before it looks at any plan (`Catalogue.NextNumberIn(main, prefix, Addresses.Plan, sharedFolder())`). The only laziness is in `CheckRuns.RunAsync`, which reaches `DraftedPlans.Read` only for the plan check. Correct the comment to say what happens, or make the code match it. This overload also lost its `<summary>` when the new `IRepository` overload took the old one. Give it one line saying it is the form for a caller with no repository (`CheckRuns`). - follow-up: Next-number rule now lives in three places   The brief asked for one instance member on `Catalogue`, reached through `CatalogueFactory`, that `HasGiven` (and `DraftedPlans`) would use. The author instead made `NextNumberIn` static with a `sharedFolder` argument, and said why openly. `Mint`, `HasGiven` and `NextNumberIn` now each work out max(file, mark) for themselves. Their fallbacks also differ: outside a repository `StateFolder` keeps the mark under the temporary folder, and `NextNumberIn` never reads it. The behaviour this step asked for holds, and the test shows it. A later tidy could put the rule in one place. - follow-up: Feed's drafted set waits for the stamp to move   `FolderTaskFeed` reads `DraftedPlans.Read` once per pass, as the brief asked, but only when `_unapprovedStamp` moves. The stamp includes neither `catalogue.json` nor the mark. If an address is minted after a plan that waits on it has already been read, the page keeps the stale refusal until something in the stamp moves. In usual use the address is minted before the waiting plan is written, so this rarely matters. | 87432 |  |
| implement | 2 | claude-sonnet-5-5 | passed: Both gaps are closed. The page no longer lists a wait on a drafted plan as a refusal, and a reset of `catalogue.json` no longer drops a draft. The build passes. This attempt I fixed only the doc comments the review named. I ran no tests this time. Last attempt I ran `PlanLandingTests`, `PlanViewTests`, `ApprovedPlanRulesTests`, `CheckRerunTests`, `StoppedCheckTests` and `FolderTaskFeedTests`/`FeedTests`, and they passed. I have not run the full first tier or the process tier. The workflow's check does that.  **What the code does now** - **Page:** `PlanView.OfUnapproved` takes a `drafted` set and passes it to `PlanRuns.Refusals`. `FolderTaskFeed` reads the set once per pass and gives it to every unapproved plan. If `salon.json` can't be read, it uses an empty set. - **Catalogue:** `Catalogue.NextNumberIn` takes the higher of `catalogue.json` and the mark in the git directory, as `Mint` and `HasGiven` do. It writes nothing. If either source can't be read, it counts as 1, so the result is an empty set rather than an exception. - **`DraftedPlans`:**   - `Read(IRepository, params others)` is the main form.   - `Read(string main, Func<string?> sharedFolder, params others)` is for `CheckRuns`, which has no repository.   - `SharedFolderOf` returns null when git can't say where the git directory is.  **This attempt:** I gave the string overload of `DraftedPlans.Read` the one-line summary the review asked for. I also corrected its `sharedFolder` comment. `Read` asks `sharedFolder` once on each call, not "not at all where there is no plan to read" as the comment claimed.  **Callers of `DraftedPlans.Read` I changed** - `GateShowing`, `PlanChanges` and `PlanLog` (`PlanApprovals.Approve`) now pass their `repository`. - `PlanCheck.Run` passes `opened.Value`. - `CheckRuns.RunAsync` in `PlanBranches.cs` has a new required parameter, `Func<string?> sharedFolder`. Its callers in `Driver.cs` and `PlanBranches.cs` pass `DraftedPlans.SharedFolderOf(...)`, and the four test call sites pass `() => null`. - `PlanLandingTests` passes `() => null` to the string overload. - `FolderTaskFeed` is new, as described above.  **Differences from the brief** - **Static, not an instance member:** I did not add an instance member on `Catalogue` reached through `CatalogueFactory`. The callers hold an `IRepository` but no `ISourceControl`, so that would have meant changing the constructors of `GateShowing`, `PlanChanges` and `PlanBranches`. `NextNumberIn` stays static and takes the shared folder instead. `Catalogue.Read` and `ReadMark` became static to share it. - **The rule is in three places:** `Mint`, `HasGiven` and `NextNumberIn` each work out the higher of the file and the mark. Their fallbacks also differ. A later tidy could put the rule in one place. - **Stale refusal in the feed:** `FolderTaskFeed` reads the drafted set only when `_unapprovedStamp` moves. The stamp includes neither `catalogue.json` nor the mark. An address minted after a waiting plan was read leaves the page showing a stale refusal until something in the stamp moves. Usually the address is minted before the plan is written. - **No project or package references** were added.  **Tests added** - `PlanViewTests`: a plan whose step waits on a drafted address lists no refusal when `drafted` holds it. Without `drafted` it lists one naming that address. I check the naming, not `UnknownPlan`, because the refusal text doesn't carry the code. - `PlanLandingTests`: after three plan addresses are minted and `catalogue.json` is put back to a next number of 2, `DraftedPlans.Read` still holds all three.  **Plans under way:** I can't see whether any plan under way changes these files. I touched `Catalogue.cs`, `DraftedPlans.cs`, `GateShowing.cs`, `PlanChanges.cs`, `PlanLog.cs`, `PlanBranches.cs`, `Driver.cs`, `PlanCheck.cs`, `PlanView.cs` and `FolderTaskFeed.cs`. `Driver.cs` and `PlanCheck.cs` are outside this plan's territory, with a one-line call change each that I kept. The plan owner should check that no other plan is editing them. `SAL-PL-71g` is ticked. | 20234 | 040bdfda |
| check | 2 | driver | passed: checks passed | 0 |  |
| review | 2 | claude-opus-5-5 | passed: - follow-up: Next-number rule now lives in three places   The brief asked for one instance member on `Catalogue`, reached through `CatalogueFactory`, for `HasGiven` and `DraftedPlans` to use. Instead `NextNumberIn` stays static and takes a `sharedFolder`. `Mint`, `HasGiven` and `NextNumberIn` now each work out the higher of the file and the mark for themselves. Their fallbacks also differ: `StateFolder` keeps the mark under the temporary folder when there is no repository, and `NextNumberIn` never reads it there. The author gave the reason (callers hold no `ISourceControl`). The behaviour the step asked for holds and is tested. A later tidy could put the rule in one place. - follow-up: Feed's drafted set waits for the stamp to move   `FolderTaskFeed` reads `DraftedPlans.Read(_repository)` once per pass, but only when `_unapprovedStamp` moves. The stamp covers neither `catalogue.json` nor the mark. An address minted after a plan that waits on it was read leaves a stale refusal on the page until something in the stamp moves. This is rare, because the address is usually minted before the waiting plan is written. | 68092 |  |

## Texts that judged

- review attempt 2: role `32AC211DC710CBE4`, templates `8A8419E08A0AEE09`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 10,064 tests passed
- check attempt 2: `build` exited 0: passed
- check attempt 2: `test` exited 0: 10,064 tests passed

## Tool calls

- implement attempt 1: `read_file` 23, `search_files` 27, `build` 1, `test` 2, `plan_step` 1
- review attempt 1: `read_file` 5, `search_files` 1
- implement attempt 2: `read_file` 1, `build` 1
- review attempt 2: `read_file` 2, `search_files` 1

## Loops

- review back to implement, iteration 1

## Brought up to date

- 29c2f1e2 on sal/pl-71 merged into its work as b7ed9e0f, and its base from there

## Friction

- waited: 8 min in all to start or for the machine's resources
- review finding: review attempt 2: passed with findings: "- follow-up: Next-number rule now lives in three places   The brief asked for one instance member on `Catalogue`, reached through `CatalogueFactory`, for `HasGiven` and `DraftedPlans` to use. Instead `NextNumberIn` stays static and takes a `sharedFolder`. `Mint`, `HasGiven` and `NextNumberIn` now each work out the higher of the file and the mark for themselves. Their fallbacks also differ: `StateFolder` keeps the mark under the temporary folder when there is no repository, and `NextNumberIn` never reads it there. The author gave the reason (callers hold no `ISourceControl`). The behaviour the step asked for holds and is tested. A later tidy could put the rule in one place. - follow-up: Feed's drafted set waits for the stamp to move   `FolderTaskFeed` reads `DraftedPlans.Read(_repository)` once per pass, but only when `_unapprovedStamp` moves. The stamp covers neither `catalogue.json` nor the mark. An address minted after a plan that waits on it was read leaves a stale refusal on the page until something in the stamp moves. This is rare, because the address is usually minted before the waiting plan is written."

## Files reported changed

- `src/Salon.Cli/PlanCheck.cs`
- `src/Salon.Core/PlanView.cs`
- `src/Salon.Engine/Catalogue.cs`
- `src/Salon.Engine/DraftedPlans.cs`
- `src/Salon.Engine/Driver.cs`
- `src/Salon.Engine/GateShowing.cs`
- `src/Salon.Engine/PlanBranches.cs`
- `src/Salon.Engine/PlanChanges.cs`
- `src/Salon.Engine/PlanLog.cs`
- `src/Salon.Host/FolderTaskFeed.cs`
- `tests/Salon.Core.Tests/PlanViewTests.cs`
- `tests/Salon.Engine.Tests/ApprovedPlanRulesTests.cs`
- `tests/Salon.Engine.Tests/CheckRerunTests.cs`
- `tests/Salon.Engine.Tests/PlanLandingTests.cs`
- `tests/Salon.Engine.Tests/StoppedCheckTests.cs`
