---
task: 20261216-2220-reviewed
address: SAL-TK-490
workflow: reviewed
steps: SAL-PL-44e
stopped: reviewed
started: 2026-12-16T11:20:16Z
ended: 2026-12-16T11:35:36Z
branch: sal/tk-490
base: 9e0e63816c913b600a3c8d8080d2021fc9e9f35b
tokens: 390741
by-model: claude-opus-5-5=70232, claude-sonnet-5-5=250277
budget: 0
---

# Task 20261216-2220-reviewed

## Task

> Wanted: each Specialist has its own lasting conversation and local notes, separate from its siblings and the Desk, and can rebuild a lost provider session. Read docs/salon/plans/SAL-PL-44-scopes.md ("Decided": "Pending work belongs in the project's plans", "Each Specialist keeps its own local notes using the Desk's mechanism", "The person decides when to archive a Specialist"; choice 5).
>
> Already built: definitions and their checks (Salon.Core/Specialists.cs, Salon.Engine/SpecialistLoader.cs), and local activation with the effective grant (Salon.Core/SpecialistActivation.cs, Salon.Engine/SpecialistActivations.cs; "Specialist definitions" and "Activation on this machine" in docs/salon/manual/server.md).
>
> - Reuse Salon.Engine/ConversationHost.cs and DeskNotes.cs (see DeskRoom.cs and OwnerRoom.cs for how the Desk and a plan's owner use them). Each Specialist gets its own log, notes and a stable identity per repository and name, in the machine's data folder, never committed. The identity and history survive a restart and changes to the definition. Text that the notes or log show must not call a Specialist the Desk.
> - A lost session is rebuilt from the effective grant, the goal (the accepted objective, not a pending one), the local notes and links to the shared plans that hold its work. It needs nothing from the old provider session.
> - Add standing instructions in Salon.Core/Texts: keep next steps, open questions and supporting evidence in the project's planning documents as work proceeds, so anyone can continue without the conversation; report gaps to the Desk; remain available for messages and matching events after the objective is complete. A finding worth sharing goes into project documentation through a commissioned change or by asking the Desk. The instructions must not claim tools or powers that do not exist yet. Escalation judgement is SAL-PL-44p.
> - Do not connect any path that runs a paid turn: spending limits are SAL-PL-44f, and turns are wired in SAL-PL-44q. No dispatch, no page.
>
> Done when tests under the matching tests/Salon.*.Tests projects, with stand-in providers, show two sibling Specialists and the Desk with independent histories and notes, and a fresh provider session rebuilt from the sources above, and that nothing in the running server starts a Specialist turn. Update docs/salon/manual/server.md. Follow AGENTS.md.
>
> The step's line, as the user approved it: **Keep Specialist conversations.** In Salon.Engine and Salon.Core use ConversationHost and DeskNotes with separate logs, notes and stable identity per Specialist. Rebuild a lost session from the effective grant, goal, local notes and links to shared plans. Provide standing instructions in Salon.Core/Texts for documenting pending work, reporting gaps and staying available after completion. Exercise two siblings and the Desk with independent histories and a fresh provider session. Keep paid turns disconnected until both limits are checked. Update manual/server.md.
>
> This is step SAL-PL-44e of the plan in docs/salon/plans/SAL-PL-44-scopes.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: `SAL-PL-44e` is built and ticked. Each active Specialist now has its own lasting conversation and notes in the data folder, apart from its siblings and the Desk, and nothing in salon starts a Specialist turn.  - **Lost sessions:** a new session is told the accepted grant and objective (not a pending one), the local notes, the linked plans and the standing instructions, and gets what was said before from the log. - **Desk notes:** Specialists use the same note mechanism, and their headings and error messages name them, not the Desk. I also changed the `note` tool's description to cover both. - **Docs:** `docs/salon/manual/server.md` has a new section, "A Specialist's conversation".  **Checks:** the build passed, and so did the project's test run, which leaves out the `process`, `slow`, `live` and `flaky` tiers. I edited only the manual after that run.  **One choice for you:** nothing linked a plan to a Specialist, so I made up a convention. A committed, unfinished plan with a line `Specialist: <name>` at the left margin holds that Specialist's work. It's easy to change before any Specialist takes a turn.  **Not verified:** only the fake provider has run these turns, so no real model has seen the standing text or called `note` as a Specialist.  **Left for later:** the standing text says a Specialist can't start tasks, message agents or reach the Desk with a tool. The later steps that add those abilities need to update it. | 250277 | 6a92810d |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | passed: - note: Plan link convention `Specialist: <name>` was invented   Neither the plan nor any concept says how a plan is linked to a Specialist. The author chose this rule: a committed plan outside `done/` that has a line `Specialist: <name>` at the left margin (`SpecialistAgent.Holds`, `SpecialistRoom` constructor). The rule is documented in manual/server.md and the standing text, and it is easy to change before turns are wired in SAL-PL-44q. The person should confirm it at gate SAL-PL-44j. - note: Desk notes heading is now written in two places   `DeskNotes.Heading` (used by DeskFeed and its tests) is still a literal. `Compose` now builds the same words from `_whose`. For the Desk the two agree today, but an edit to one will not reach the other. `Heading` could be derived from the same format. There is also a slip in the comment on `_whose`: it says the value begins with "the" or "the Specialist", but it always begins with "the". - note: Cap assertion in the redefinition test is weak   `A_specialist_keeps_its_history_and_notes_when_its_definition_changes` checks `Assert.Contains("500", told.Message)`. The standing text also holds the checkout's temp path, which could contain "500" by chance, and then the assertion would pass even if the lowered cap were never told. Matching the cap's own line ("weighted tokens: 500") would tie the check to the grant. - follow-up: note tool description still speaks of the Desk's subjects   In `McpToolServer.cs`, the `note` description now names a Specialist but still says the notes are "about workflows and how tasks are shaped". That describes the Desk's notes. When SAL-PL-44q gives Specialists real turns, the description should fit both agents. - note: What was checked   Each Specialist gets its own folder, `specialists/<key>/<name lower>`, holding its conversation and DeskNotes. Siblings and the Desk are tested apart. A rebuilt session gets the standing text, which holds the accepted grant, the accepted goal (not a pending one), the notes and the linked plans, followed by the log's "What was said before". The standing text is sent again when it changes (ConversationHost compares the standing mark). The new text claims no tool beyond `note`. `SpecialistRoom` is reached only through its factory and the registration, and the source-scan test holds this. I re-ran SpecialistRoomTests, DeskNotesTests and DeskNotesStandingTests: 25 passed. The plan tick matches what was built. - unverified: Specialist text not run by a real model   Only FakeProvider has run these turns. No real model has read specialist.md or called `note` through MCP as a Specialist. | 140464 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `86FEC8D291BFA01F`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 7,991 tests passed

## Tool calls

- implement attempt 1: `read_file` 34, `list_files` 4, `search_files` 32, `build` 3, `test` 4, `plan_step` 1, 1 refused
- review attempt 1: `read_file` 7, `search_files` 5, `test` 1

## Session compressions

- implement attempt 1: 1

## Friction

- refused: implement attempt 1: `send_report` refused once: "The title of finding 2 is 61 characters long, and the most is 60. Put the rest in its detail."
- review finding: review attempt 1: passed with findings: "- note: Plan link convention `Specialist: <name>` was invented   Neither the plan nor any concept says how a plan is linked to a Specialist. The author chose this rule: a committed plan outside `done/` that has a line `Specialist: <name>` at the left margin (`SpecialistAgent.Holds`, `SpecialistRoom` constructor). The rule is documented in manual/server.md and the standing text, and it is easy to change before turns are wired in SAL-PL-44q. The person should confirm it at gate SAL-PL-44j. - note: Desk notes heading is now written in two places   `DeskNotes.Heading` (used by DeskFeed and its tests) is still a literal. `Compose` now builds the same words from `_whose`. For the Desk the two agree today, but an edit to one will not reach the other. `Heading` could be derived from the same format. There is also a slip in the comment on `_whose`: it says the value begins with "the" or "the Specialist", but it always begins with "the". - note: Cap assertion in the redefinition test is weak   `A_specialist_keeps_its_history_and_notes_when_its_definition_changes` checks `Assert.Contains("500", told.Message)`. The standing text also holds the checkout's temp path, which could contain "500" by chance, and then the assertion would pass even if the lowered cap were never told. Matching the cap's own line ("weighted tokens: 500") would tie the check to the grant. - follow-up: note tool description still speaks of the Desk's subjects   In `McpToolServer.cs`, the `note` description now names a Specialist but still says the notes are "about workflows and how tasks are shaped". That describes the Desk's notes. When SAL-PL-44q gives Specialists real turns, the description should fit both agents. - note: What was checked   Each Specialist gets its own folder, `specialists/<key>/<name lower>`, holding its conversation and DeskNotes. Siblings and the Desk are tested apart. A rebuilt session gets the standing text, which holds the accepted grant, the accepted goal (not a pending one), the notes and the linked plans, followed by the log's "What was said before". The standing text is sent again when it changes (ConversationHost compares the standing mark). The new text claims no tool beyond `note`. `SpecialistRoom` is reached only through its factory and the registration, and the source-scan test holds this. I re-ran SpecialistRoomTests, DeskNotesTests and DeskNotesStandingTests: 25 passed. The plan tick matches what was built. - unverified: Specialist text not run by a real model   Only FakeProvider has run these turns. No real model has read specialist.md or called `note` through MCP as a Specialist."

## Files reported changed

- `docs/salon/manual/server.md`
- `src/Salon.Core/SpecialistAgent.cs`
- `src/Salon.Core/Texts/specialist.md`
- `src/Salon.Engine/DeskNotes.cs`
- `src/Salon.Engine/DeskRoom.cs`
- `src/Salon.Engine/EngineServices.cs`
- `src/Salon.Engine/Factories.cs`
- `src/Salon.Engine/SpecialistRoom.cs`
- `src/Salon.Tools.Mcp/McpToolServer.cs`
- `tests/Salon.Engine.Tests/SpecialistRoomTests.cs`
- `tests/Salon.Engine.Tests/TestEngine.cs`
