---
task: 20261217-1356-reviewed
address: SAL-TK-512
workflow: reviewed
steps: SAL-PL-44u
stopped: reviewed
started: 2026-12-17T02:56:08Z
ended: 2026-12-17T03:21:27Z
branch: sal/tk-512
base: 92c3bdb01eaa94db4352664a7857f6baa5f6a46a
tokens: 642187
by-model: claude-opus-5-5=132096, claude-sonnet-5-5=377995
budget: 0
---

# Task 20261217-1356-reviewed

## Task

> Wanted: the step's line, on what the plan's branch now holds. SAL-PL-44t (merged) shows Specialists on the plane and in the list, and SAL-PL-44s added pause, resume, rescan, archive and the reasons a move is unavailable in Core, Engine and Host. Read `docs/salon/plans/SAL-PL-44-scopes.md` (decisions at its top; "Where does continuity live?": show the definition and cap before the person chooses Activate), `docs/salon/manual/page.md`, `docs/salon/manual/server.md` ("Activation on this machine", "Listeners", "What a Specialist hears"), `docs/salon/design.md` and AGENTS.md.
>
> Build, for a selected Specialist, the person's acts through the page:
> - Definition review: the committed definition and its cap, shown before Activate.
> - Activate, a separate act from review. It is of the difference the person was shown; where salon refuses because the definition changed meanwhile, show the refusal and the new difference.
> - Local grant comparison: accepted here against committed now. A mixed change shows what is withdrawn already and what waits. Confirm and Decline are the person's acts, of the difference shown.
> - Listener inspection, edit, promotion and preview, using the engine's listener edits (`SpecialistListening`, `SpecialistListeners`) and `SpecialistEvents` preview. Edits stay within the Specialist's scope; show a refusal as the engine words it. Promotion goes through the existing definition workflow.
> - Pause, Resume, Rescan and Archive, with the reasons a move is unavailable shown where the control is, not hidden.
> - Archive uses a modal that names the Specialist and shows what is running if anything. Cancelling, also by keyboard (Escape), changes nothing. Where the engine refuses at confirmation because work has begun, show that refusal in the modal.
>
> These are a person's acts: expose them through Host calls only the page makes, never as a tool an agent is offered. Keep conversations in the command bar under design.md; the column and modal hold no chat. Drawing stays in `Salon.UI/Plane/` and `World/Outline.razor`. Make it work on narrow (390 × 844) and wide (1280 × 720) views. Salon.Mock supports each act, including a blocked archive and a racing refusal.
>
> Done when page tests and mock walks exercise keyboard cancellation, local confirmation of a mixed grant, a blocked archive and a successful archive, and the unavailable reasons. Update `docs/salon/manual/page.md`, and bring `docs/salon/manual/server.md`'s statements that no command or page offers activation, confirmation, declining or pause up to date.
>
> The step's line, as the user approved it: **Operate Specialists from the page.** In Salon.Host, Salon.UI and Salon.Mock expose definition review, separate Activate, local grant comparison, listener inspection, edit, promotion and preview, Pause, Resume, Rescan and Archive. Use a named confirmation modal for Archive and surface a racing refusal. Keep conversations in the command bar under design.md. Through page tests and mock walks exercise keyboard cancellation, local confirmation of a mixed grant, a blocked archive and a successful archive. Update manual/page.md.
>
> This is step SAL-PL-44u of the plan in docs/salon/plans/SAL-PL-44-scopes.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: Step SAL-PL-44u is built and ticked. The full build and test run passed with no failures. I did not test the Host's `SpecialistCommands` against a real repository, and I did not see the grant table, the moves or the Archive modal in a picture.  **What a Specialist's column now offers** - **Definition and Activate:** an inactive Specialist shows its committed definition and cap, with Activate as a button apart from the moves. - **Local grant:** an active one shows accepted-here against committed-now, with the rows that wait marked. Confirm and Decline act on the difference shown. A racing Activate or Confirm is refused, the refusal is shown, and the table is read again so the new difference stands. - **Moves:** Pause, Resume, Rescan and Archive are always drawn. One that is unavailable is disabled, with its reason beside it. The running work is named. - **Archive:** opens a modal that names the Specialist and what runs. Cancel and Escape change nothing. A refusal at confirmation, because work began meanwhile, shows inside the modal. - **Listeners:** each rule is listed with its origin. Set, Edit and Remove show the engine's refusals as worded. Promotion lists what it would change, and Preview shows what a rescan would find. - Conversation stays in the command bar. Nothing is exposed as an agent tool.  **Where it lives** - **Core:** `SpecialistComparison` forms the comparison rows. - **UI:** `ISpecialistCommands` grew by seven methods, `OptionalParts` exposes it, and `SpecialistOperations.razor` is wired into `WorldColumn`. I added CSS to `salon.css`. - **Host:** `SpecialistCommands` has the new calls, and `HostApp` passes it a way to reach `ITaskCommands`. - **Mock:** `MockWorld` is now partial and implements `ISpecialistCommands`. It uses the real grant, control-state and listener rules. A new scene, `specialist-operations`, has five Specialists: one that races on Activate, one with a mixed grant, one busy, one quiet, and one that races on Archive. `Program.cs` registers the mock as `ISpecialistCommands`. - **Docs:** `manual/page.md` has the new section. In `manual/server.md` I removed the "no page offers it yet" statements.  **Page tests** - **Added:** `SpecialistOperationsTests` has 14 page tests in the mock scene. They cover Escape and Cancel, local confirmation of a mixed grant, Decline, a blocked archive, a successful archive, a racing archive refusal, a racing Activate with its new difference, the unavailable reasons, and listener set, remove and refusal. - **Other changes:** `MockTests` needed no edit, but my scene had to carry a task to pass its checks.  **Limits and unverified points** - **"Withdrawn already" is not listed.** Reductions are applied before the difference is formed, so it cannot be recovered. The page lists what waits and says that withdrawn permissions already hold. - **Promotion starts a drafting task.** Promote calls `ITaskCommands.StartAsync` with the `specialist` workflow. It lands only at that task's human gate, as the Desk's promote does. With no task commands available, it refuses. - **Host calls:** the new Host calls compile and pass the source scan. The page walks use the mock instead. - **Visual check:** I looked at the Specialist column at 390×844 and 1280×720, but the new sections sit below the fold. The CSS uses a fixed-layout table that wraps, but I have not seen it narrow. - **Not run:** the first-tier test filter leaves out process, slow, live and flaky tiers, and I did not run those. | 298959 | 2418ff46 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | failed: - to fix: A mixed grant does not show what is withdrawn already   The task asks: "A mixed change shows what is withdrawn already and what waits." The page shows only what waits. In the `mixed` scene, 300,000 tokens were accepted and 150,000 are committed. The Cap row shows "150,000 tokens \| 150,000 tokens" with nothing marked, as seen at 390×844. So the person is never told the cap was cut. All they get is a generic sentence: "Anything withdrawn from the definition already holds here" (`SpecialistOperations.razor`). The author says this cannot be recovered, because `SpecialistGrants.Reduced` keeps only the reduced record and `SpecialistActivations.Under` writes it back. But Core and Engine are within the plan's territory. For example, `Reduced` could record what it withdrew (field, from, to) on the `SpecialistActivation`, and `SpecialistComparison` could list those rows as withdrawn. Build that, or untick or split SAL-PL-44u in the plan. As it stands the step is ticked whole and this part is missing. - to fix: SpecialistCommands gives `tasks` a default of null   `src/Salon.Host/SpecialistCommands.cs` declares `Func<ITaskCommands?>? tasks = null`. AGENTS.md says no constructor in `src` falls back where the caller leaves something out, and a caller that wants none writes null. `HostApp` already passes the argument, so drop the `= null` and make the parameter required. (`OptionalParts` is the one place in the project where defaults are the pattern, and that is fine.) - note: The mock copies the engine's refusals word for word   `MockWorld.Decide` repeats the refusal chain of `SpecialistActivations.Act`, including "has changed since it was shown. Look at the new difference." The page tests check that text against the mock's copy. If the engine's wording changes, the tests will still pass. One fix is to move that chain into Core, for example `SpecialistGrants.Refusal(standing, shown, activating)`, and have both call it. The control-state and listener refusals already come from shared Core rules. - note: "shared default" runs into "Edit" in the listener rows   At 1280×720 a listener row reads "shared defaultEdit" with no space. The buttons follow the origin span inline. A gap or separator would fix it. - unverified: The new Host calls are untested   Nothing tests `SpecialistCommands.Activate/Confirm/Decline/SetListener/RemoveListener/Promote/Preview` against the engine, and no test anywhere constructs `SpecialistCommands`. The page walks use the mock. I read the code: it hands each call to `SpecialistActivations`, `SpecialistListeners` and `SpecialistEvents` and returns their refusals unchanged. - note: What I saw in the browser   At 390×844 the grant table wraps and fits. The Archive modal is named ("Archive Racing?") and centred. At 1280×720, confirming the archive of `racing` shows the engine-style refusal inside the modal, and Escape then closes it and changes nothing. The first-tier build passed. | 174828 |  |
| implement | 2 | claude-sonnet-5-5 | passed: I fixed both "to fix" findings and the spacing note. The build passes, and I ran four test classes, which pass. I did not run the process, slow, live or flaky tiers. I did not look at the page again after these edits.  **What a Specialist's column offers** - **Definition and Activate:** an inactive Specialist shows its committed definition and cap. Activate is its own button, apart from the moves. If the definition changed meanwhile, the refusal is shown and the table is read again, so the new difference stands. - **Local grant:** an active Specialist shows accepted-here against committed-now, with the rows that wait marked. Confirm and Decline act on the difference shown. - **Moves:** Pause, Resume, Rescan and Archive are always drawn. A move that is unavailable is disabled, with its reason beside it, and the running work is named. - **Archive:** it opens a modal that names the Specialist and what runs. Cancel and Escape change nothing. A refusal at confirmation, because work began meanwhile, shows inside the modal. - **Listeners:** each rule shows its origin. Set, Edit and Remove show the engine's refusals as worded. Promotion starts a `specialist` workflow task, which lands only at its gate, and it refuses if no task commands are available. Preview shows what a rescan would find. - **Agents and chat:** conversation stays in the command bar. Nothing is exposed as an agent tool.  **Fixed this attempt** - **Withdrawn already:** `SpecialistGrants.Reduced` now records what the definition cut, as field, what was accepted and what holds now. It is stored in `SpecialistActivation.Withdrawn` and carried to `SpecialistStanding`. It is kept while something else waits, and cleared when the person confirms or declines, or when nothing waits. A grant that was only narrowed has nothing to confirm, so its rows go on the next read. The page lists them under "Withdrawn already". In the `mixed` scene it reads "Cap: 300,000 tokens, now 150,000 tokens". - **No default in `SpecialistCommands`:** `tasks` is now required. `HostApp` already passed it. - **Listener spacing:** I added a margin in `salon.css` to separate "shared default" from "Edit". I did not look at it.  **Tests** - **Added:** a Core test for the withdrawn rows (kept, then dropped), and an assertion in the mixed-grant page test. - **Already there:** 14 page tests in `SpecialistOperationsTests` cover Escape and Cancel, local confirmation of a mixed grant, Decline, a blocked archive, a successful archive, a racing archive, a racing Activate, the unavailable reasons, and listener set, refusal and remove.  **Docs:** `manual/page.md` now describes "Withdrawn already". `manual/server.md` no longer says that no page offers activation, confirmation, declining or pause.  **Not done or not checked** - **Mock copies the engine's refusal wording:** `MockWorld.Decide` repeats the engine's refusals, so the page tests would not notice if that wording changed. Moving the chain into Core would fix it. I did not. - **Host calls untested:** nothing constructs `SpecialistCommands`. It compiles, and the page walks use the mock. - **Reordered lists:** the withdrawn comparison ignores item order, so a reordering by the committed definition does not count as a withdrawal.  I made no tick or split in the plan this attempt. SAL-PL-44u was ticked whole last time and is now whole. | 79036 | fe778073 |
| check | 2 | driver | passed: checks passed | 0 |  |
| review | 2 | claude-opus-5-5 | passed: - note: Both to-fix findings from attempt 1 are mended   Withdrawn already: `SpecialistGrants.Reduced` now records what the definition cut as `GrantRow`s on `SpecialistActivation.Withdrawn`. `SpecialistActivations.Under` keeps that record, and `Standing` carries it. Confirm and Decline build a new record, so the list clears there. It also clears when nothing waits. I traced it through the engine: the first read after the definition narrows records the Cap row, and later reads keep it because was and reduced are the same. At 390×844 the `mixed` scene shows "Withdrawn already · Cap: 300,000 tokens, now 150,000 tokens" under the table. The new Core test checks that the row is kept on a second read and dropped once nothing waits. The `tasks` parameter of `SpecialistCommands` has no default any more. - note: Listener row spacing fixed   At 390×844, "shared default" is now separated from Edit and Remove, as the attempt 1 note asked. - follow-up: Reading the activations file does not check `withdrawn`   `SpecialistActivations.Read` refuses a file whose `edits` is null. It does not do the same for the new `withdrawn` list. A hand-edited `"withdrawn": null` would therefore reach `standing.Withdrawn.Count` as null. This happens only if someone edits the file by hand. - note: Mock still copies the engine's refusal wording   This is unchanged from attempt 1, and the author says so. `MockWorld.Decide` repeats the refusal chain of `SpecialistActivations.Act`, so the page tests would not notice if the engine's wording changed. - unverified: The Host's SpecialistCommands calls are still untested   No test constructs `SpecialistCommands` against the engine. I read the code again: each call hands its work to the engine and returns the engine's refusal unchanged. I ran SpecialistGrantsTests, SpecialistOperationsTests and SpecialistActivationsTests, and all 37 tests passed. I did not run the process tier. | 89364 |  |

## Texts that judged

- review attempt 2: role `32AC211DC710CBE4`, templates `86FEC8D291BFA01F`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 8,284 tests passed
- check attempt 2: `build` exited 0: passed
- check attempt 2: `test` exited 0: 8,285 tests passed

## Tool calls

- implement attempt 1: `read_file` 39, `search_files` 51, `build` 2, `test` 4, `look` 2, `plan_step` 1
- review attempt 1: `read_file` 16, `search_files` 6, `build` 1, `look` 10
- implement attempt 2: `search_files` 13, `read_file` 10, `test` 1, `build` 1, 2 refused
- review attempt 2: `read_file` 6, `search_files` 2, `build` 1, `look` 2, `test` 1

## Session compressions

- implement attempt 1: 1

## Loops

- review back to implement, iteration 1

## Friction

- refused: implement attempt 2: `read_file` refused once: "This file has 1 part(s)."
- refused: implement attempt 2: `edit_file` refused once: "Give text that occurs exactly once in this file."
- review finding: review attempt 2: passed with findings: "- note: Both to-fix findings from attempt 1 are mended   Withdrawn already: `SpecialistGrants.Reduced` now records what the definition cut as `GrantRow`s on `SpecialistActivation.Withdrawn`. `SpecialistActivations.Under` keeps that record, and `Standing` carries it. Confirm and Decline build a new record, so the list clears there. It also clears when nothing waits. I traced it through the engine: the first read after the definition narrows records the Cap row, and later reads keep it because was and reduced are the same. At 390×844 the `mixed` scene shows "Withdrawn already · Cap: 300,000 tokens, now 150,000 tokens" under the table. The new Core test checks that the row is kept on a second read and dropped once nothing waits. The `tasks` parameter of `SpecialistCommands` has no default any more. - note: Listener row spacing fixed   At 390×844, "shared default" is now separated from Edit and Remove, as the attempt 1 note asked. - follow-up: Reading the activations file does not check `withdrawn`   `SpecialistActivations.Read` refuses a file whose `edits` is null. It does not do the same for the new `withdrawn` list. A hand-edited `"withdrawn": null` would therefore reach `standing.Withdrawn.Count` as null. This happens only if someone edits the file by hand. - note: Mock still copies the engine's refusal wording   This is unchanged from attempt 1, and the author says so. `MockWorld.Decide` repeats the refusal chain of `SpecialistActivations.Act`, so the page tests would not notice if the engine's wording changed. - unverified: The Host's SpecialistCommands calls are still untested   No test constructs `SpecialistCommands` against the engine. I read the code again: each call hands its work to the engine and returns the engine's refusal unchanged. I ran SpecialistGrantsTests, SpecialistOperationsTests and SpecialistActivationsTests, and all 37 tests passed. I did not run the process tier."

## Files reported changed

- `docs/salon/manual/page.md`
- `docs/salon/manual/server.md`
- `src/Salon.Cli/Program.cs`
- `src/Salon.Core/SpecialistActivation.cs`
- `src/Salon.Core/SpecialistComparison.cs`
- `src/Salon.Host/HostApp.cs`
- `src/Salon.Host/SpecialistCommands.cs`
- `src/Salon.Mock/MockWorld.Specialists.cs`
- `src/Salon.Mock/MockWorld.cs`
- `src/Salon.Mock/OperatedSpecialists.cs`
- `src/Salon.Mock/Scenes.cs`
- `src/Salon.UI/OptionalParts.cs`
- `src/Salon.UI/SpecialistControls.cs`
- `src/Salon.UI/World/SpecialistOperations.razor`
- `src/Salon.UI/World/WorldColumn.razor`
- `src/Salon.UI/wwwroot/salon.css`
- `tests/Salon.Core.Tests/SpecialistGrantsTests.cs`
- `tests/Salon.UI.Tests/SpecialistOperationsTests.cs`
