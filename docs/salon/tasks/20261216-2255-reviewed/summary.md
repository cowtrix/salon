---
task: 20261216-2255-reviewed
address: SAL-TK-493
workflow: reviewed
steps: SAL-PL-44g
stopped: reviewed
started: 2026-12-16T11:55:18Z
ended: 2026-12-16T12:06:55Z
branch: sal/tk-493
base: e178ac50f13a7289d5c08b3d37052ffaac1c02dc
tokens: 394150
by-model: claude-opus-5-5=64778, claude-sonnet-5-5=264594
budget: 0
---

# Task 20261216-2255-reviewed

## Task

> Wanted: the rules for which listener hears an event, and local listener edits on top of the committed defaults. Read docs/salon/plans/SAL-PL-44-scopes.md ("Decided": "Listener management is shared", "Listener adjustments are local by default"; choice 3 and its event table).
>
> Already built: listener format and checks (Salon.Core/Specialists.cs), effective grant with revocation of listeners (Salon.Core/SpecialistActivation.cs, Salon.Engine/SpecialistActivations.cs), a Specialist's conversation and tools (Salon.Engine/SpecialistRoom.cs, Salon.Core/SpecialistAgent.cs), the drafting workflow (Salon.Core/SpecialistDrafting.cs) and spending limits.
>
> - Intrinsic listeners carry the rows of the event table every Specialist needs: activation, a person's message, and the outcome or question of its own task. No one can remove or change them. A task start is recorded with no turn, a gate merely awaiting approval gives no turn, and a landing of its own task counts through the task outcome alone even where paths also match.
> - Matching takes an event and gives the matching rules with their evidence. Collecting events and batching them is SAL-PL-44h; no turns are wired here.
> - The Specialist (for itself only), the repository Desk and the person can inspect listeners and add, change or remove custom ones. Edits are kept on this machine, take effect at once, and are never committed. Give agents tools for this; give the person's side an engine operation (the page is SAL-PL-44u).
> - A watch is in scope when its paths lie within what the current effective definition already concerns: its write territory, its sources and the paths of its default listeners. Refuse others, and re-check kept edits whenever the grant narrows. Watching grants no write access, and no edit widens authority.
> - Valid local changes survive updates to the defaults. Show each effective rule with its origin (intrinsic, shared default, local) and who last changed it, and what promotion would change.
> - Promoting selected edits goes through the drafting workflow and its human gate. After landing, a promoted rule is not matched twice; declining leaves the local edit in place.
>
> Done when tests under the matching tests/Salon.*.Tests projects show isolation between two machine data folders, refusal to remove an intrinsic listener, refusal of an out-of-scope watch, a local edit surviving a default update, and no duplicate match after promotion. Update docs/salon/manual/server.md. Follow AGENTS.md.
>
> The step's line, as the user approved it: **Resolve local listener edits.** In Salon.Core and Salon.Engine match intrinsic and custom listeners using the event table under What earns a turn. Allow in-scope local edits by the Specialist, Desk and person. Preserve valid local changes across default updates. Show effective rules, origin and last editor. Reuse the definition workflow to promote selected edits. Verify isolation across machines, rejection of intrinsic removal and out-of-scope watches, and no duplicate match after promotion. Update manual/server.md.
>
> This is step SAL-PL-44g of the plan in docs/salon/plans/SAL-PL-44-scopes.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: Plan step `SAL-PL-44g` is built and ticked. The build passes, and the selected test classes pass, including the slower process-tier ones.  **What was done** - **Matching:** every Specialist has three intrinsic listeners (activation, a person's message and its own task outcomes or questions). These sit alongside its committed defaults and any local edits, and each match carries its evidence. - **Local edits:** they are kept per machine, take effect at once and are never committed. The Desk and each Specialist (for itself only) use a new `listeners` tool. The person's side is the engine operation `SpecialistListeners`. - **Scope:** watches outside what a Specialist concerns are refused. Kept watches are withdrawn when its grant narrows. - **Promotion:** selected edits go through the `specialist` drafting workflow and its human gate, and are heard only once afterwards. - **Manual:** `docs/salon/manual/server.md` has a new section on listeners.  **Choices you might want to change** - A shared default shows no "who last changed", because nothing records that for the committed definition. Local edits do show it. - If a narrower grant leaves a local edit with nothing to hear, a committed default of the same name is heard again. The edit and its withdrawn paths stay listed.  **Left for later steps** - There is no page or command for the person yet (`SAL-PL-44u`). That includes starting a promotion draft themselves. - Events aren't collected or turned into turns yet (`SAL-PL-44h`).  **Not verified:** no live Desk or Specialist session called the new tool, and I didn't run the whole test suite. | 264594 | f8067707 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | passed: - follow-up: A promoted removal leaves a hidden local edit behind   `SpecialistListening.Rechecked` keeps every edit whose `Listener` is null, which is a removal. Once a promoted removal lands, the default is gone, so the removal edit no longer appears in `Rules`. `Promotion` filters it out too (Shared and Local are both null), and `Render` lists edits only where something is withdrawn. The edit is still kept in `specialists.json`, though. If a later definition adds a default with the same name, that default is quietly removed on this machine. A fix: drop a removal edit from `Rechecked` once no default of its name remains. Promoting an added or replaced rule is not affected; that case is tested and is heard once. - note: The person cannot start a promotion draft yet   `SpecialistListeners.Promotion` gives the person's side the draft's description or a refusal. Only the Desk's `listeners promote` actually starts the `specialist` drafting task. Plan step `SAL-PL-44u` names promotion among the page's controls, so starting a draft from the person's side fits there. The implement step says so too. - note: The new tests check what the task asks for   `tests/Salon.Engine.Tests/SpecialistListenersTests.cs` uses the simulated repository and two data folders. It covers:   - isolation between two machines, and that no commit is made   - refusal to remove or change each intrinsic listener   - three watches outside the Specialist's scope: a wider glob, a parent glob and a path leaving the repository   - a local edit surviving a new default   - withdrawal of a watch when the grant narrows   - a promotion through the real drafting workflow, at the gate and after approval and confirmation, heard once and leaving no edit   - the Specialist editing only its own listeners, and the Desk's `promote`      The matching rows follow the plan's event table: a task start gives no turn, a waiting gate is heard by no listener, and the outcome of its own landing stands without the paths. The manual's new 'Listeners' section matches the code. - note: A line in the server manual wraps unevenly   In `docs/salon/manual/server.md`, under 'A Specialist's conversation', the line "of those plans, its listeners in effect, its notes and its standing instructions: …" runs past the width of the paragraph around it. This is cosmetic only. | 129556 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `86FEC8D291BFA01F`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 8,015 tests passed

## Tool calls

- implement attempt 1: `read_file` 30, `search_files` 22, `list_files` 1, `build` 2, `test` 3, `plan_step` 1, 1 refused
- review attempt 1: `read_file` 8, `search_files` 2

## Session compressions

- implement attempt 1: 1

## Friction

- refused: implement attempt 1: `edit_file` refused once: "Give text that occurs exactly once in this file."
- review finding: review attempt 1: passed with findings: "- follow-up: A promoted removal leaves a hidden local edit behind   `SpecialistListening.Rechecked` keeps every edit whose `Listener` is null, which is a removal. Once a promoted removal lands, the default is gone, so the removal edit no longer appears in `Rules`. `Promotion` filters it out too (Shared and Local are both null), and `Render` lists edits only where something is withdrawn. The edit is still kept in `specialists.json`, though. If a later definition adds a default with the same name, that default is quietly removed on this machine. A fix: drop a removal edit from `Rechecked` once no default of its name remains. Promoting an added or replaced rule is not affected; that case is tested and is heard once. - note: The person cannot start a promotion draft yet   `SpecialistListeners.Promotion` gives the person's side the draft's description or a refusal. Only the Desk's `listeners promote` actually starts the `specialist` drafting task. Plan step `SAL-PL-44u` names promotion among the page's controls, so starting a draft from the person's side fits there. The implement step says so too. - note: The new tests check what the task asks for   `tests/Salon.Engine.Tests/SpecialistListenersTests.cs` uses the simulated repository and two data folders. It covers:   - isolation between two machines, and that no commit is made   - refusal to remove or change each intrinsic listener   - three watches outside the Specialist's scope: a wider glob, a parent glob and a path leaving the repository   - a local edit surviving a new default   - withdrawal of a watch when the grant narrows   - a promotion through the real drafting workflow, at the gate and after approval and confirmation, heard once and leaving no edit   - the Specialist editing only its own listeners, and the Desk's `promote`      The matching rows follow the plan's event table: a task start gives no turn, a waiting gate is heard by no listener, and the outcome of its own landing stands without the paths. The manual's new 'Listeners' section matches the code. - note: A line in the server manual wraps unevenly   In `docs/salon/manual/server.md`, under 'A Specialist's conversation', the line "of those plans, its listeners in effect, its notes and its standing instructions: …" runs past the width of the paragraph around it. This is cosmetic only."

## Files reported changed

- `docs/salon/manual/server.md`
- `src/Salon.Core/Desk.cs`
- `src/Salon.Core/SpecialistActivation.cs`
- `src/Salon.Core/SpecialistAgent.cs`
- `src/Salon.Core/SpecialistListening.cs`
- `src/Salon.Core/Specialists.cs`
- `src/Salon.Core/Texts/desk.md`
- `src/Salon.Core/Texts/specialist.md`
- `src/Salon.Engine/DeskRoom.cs`
- `src/Salon.Engine/SpecialistActivations.cs`
- `src/Salon.Engine/SpecialistListeners.cs`
- `src/Salon.Engine/SpecialistRoom.cs`
- `src/Salon.Tools.Mcp/McpToolServer.cs`
- `tests/Salon.Core.Tests/DeskTests.cs`
- `tests/Salon.Engine.Tests/SpecialistListenersTests.cs`
- `tests/Salon.Tools.Mcp.Tests/ServerTests.cs`
