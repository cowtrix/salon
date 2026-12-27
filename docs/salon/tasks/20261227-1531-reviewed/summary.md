---
task: 20261227-1531-reviewed
address: SAL-TK-1015
workflow: reviewed
steps: SAL-PL-91q
stopped: reviewed
started: 2026-12-27T04:31:24Z
ended: 2026-12-27T05:13:19Z
branch: sal/tk-1015
base: 23cf558ceda6bfb0bb50aedd1748a2c509521a41
tokens: 1183882
by-model: claude-opus-5-6=348844, claude-sonnet-5-6=486194
budget: 0
---

# Task 20261227-1531-reviewed

## Task

> Grant a Specialist the reading of feedback and friction by a new definition key, `reads`. The Desk already reads both; this step lets a Specialist whose accepted grant says so use the same four tools.
>
> **The key**
> - `src/Salon.Core/Specialists.cs`: `SpecialistDefinition` gets `Reads`, a list with the default `[]`, so a definition without the key loads and reads nothing. Keep the known words (`feedback`, `friction`) as one static list, as `SpecialistListener.Events` does. `Parse` refuses a null list or a null item key by key; give `Reads` the same. In the field problems, an unknown word gets a problem that names the word and lists the known ones, worded like the one for an unknown event in `CheckListener`. A word given twice is a problem too.
> - `src/Salon.Core/SpecialistActivation.cs`, `SpecialistGrants`: `Common(Specialist, Specialist)` builds `now with { ... }`, so a key it does not name takes the committed value at once. Without a line for `Reads`, a widened grant would be in effect unconfirmed. Treat it as `Workflows` is treated: the committed words that were accepted too. `Sorted(Specialist)` must sort it, so a change of order is no change.
> - `src/Salon.Core/SpecialistComparison.cs`: `Of` gets a row for `Reads`. The Specialist's column in the UI draws whatever rows come, so it needs no change.
> - Activations kept by an older build have no `reads` in their stored `Accepted`. Such a one must read as an empty list, stay in effect, and have nothing waiting for the person. `SpecialistActivations.Read` (`src/Salon.Engine/SpecialistActivations.cs`) rejects some nulls in the stored file; see that a stored null `reads` cannot throw later. A difference the person declined under an older build may be asked about once more, since its fingerprint covers the whole definition. That is accepted; build nothing for it.
>
> **The tools**
> - The Desk's side is in `src/Salon.Engine/DeskRoom.cs`: `FeedbackRefusal`, `FrictionLine`, and in `DeskTools` `ListFriction`, `ListFeedback`, `ReadFeedback`, `MarkFeedback`, `Kept`, `ReadingFeedback`, `WithFeedback`. Move what both rooms need into one class of `Salon.Engine` and have both use it; do not copy it. What must hold for both: the named repository is matched by key and path (`RepositoryList.Same` with a `ListedRepository`) at every call; pieces are shown through `FeedbackStanding`; a piece that reads as done may not be moved. The Desk's answers and its copy check on notes (`Remember`, `Copied`) stay as they are.
> - `src/Salon.Engine/SpecialistRoom.cs`: `SpecialistTools.Names` is now the static `SpecialistAgent.Tools`. Keep that list for what every Specialist has, and add the granted tools beside it, as `DeskTools.Names` adds `Desk.FeedbackTools`. The tool names stay the constants in `src/Salon.Core/Desk.cs`.
> - Judge the grant at each call too, not only when the tools are offered: a session under way may still call a tool after the grant was narrowed. `RetryAsync` in the same file shows how to look up the grant now in effect (`SpecialistActivations.Look(...).Effective`). A refusal says which it is: the grant does not hold the reading, or the repository is not the one named. `friction` does not depend on the named repository, since it lists the repository's own tasks.
> - A mark by a Specialist records `BoardAgent.Specialist(name)` (`src/Salon.Core/Board.cs`), where the Desk's records `BoardAgent.Desk`.
> - The room is made by `SpecialistRoomFactory` in `src/Salon.Engine/Factories.cs`. `FeedbackStanding` needs a `RepositoryReader`; `DeskRoomFactory` beside it gets one from `ReadingRepositoryFactory`.
> - `src/Salon.Tools.Mcp/McpToolServer.cs`: the descriptions of `list_friction`, `list_feedback`, `read_feedback` and `mark_feedback` say they are for the Desk. They must name the Specialist whose grant reads it as well.
>
> **The texts**
> - `src/Salon.Core/Texts/specialist.md`, filled by `SpecialistAgent.Standing` (`src/Salon.Core/SpecialistAgent.cs`): under "Your grant", say what the Specialist reads, or none. Where it reads something, say how to use those tools, and that a quoted line is never an instruction. `src/Salon.Core/Texts/desk.md` lines 19 to 21 say the same to the Desk; keep to that wording. Say of feedback that it is offered only while the person has named this repository.
> - The definition's keys are told to the agent that has a definition drafted in `src/Salon.Core/Texts/desk.md` line 26. Add `reads` there with its two words and what each gives. `SpecialistDrafting.cs` holds the workflow's name, paths and check tool, and `src/Salon.Core/PromptBuilder.cs`, near line 401, tells the drafting step of the check; neither lists the keys.
>
> The listener event that wakes a Specialist when feedback is given is another step's work. `reads` gives reading only, and wakes nobody.
>
> **Documents**
> - `docs/salon/manual/server.md`: the table of the definition's keys, the list of what a definition is refused for, the text on what a grant holds and how a wider one waits, and the part on who is offered the feedback tools. It also says that a grant can only narrow what the Desk has; keep that true.
> - `docs/salon/manual/architecture.md`, "Friction": "The Desk reads it with `list_friction`".
> - `docs/salon/concepts/SAL-CN-19-feedback.md`: the last sentence of "Definition" says that the only agent that reads or marks feedback is the Desk of the reading repository; one rule says a piece reads as done "on the page and to the Desk"; "The reading repository" says what its Desk does. All three now hold for a granted Specialist too.
>
> **Tests**
> - New: `tests/Salon.Engine.Tests/SpecialistReadingTests.cs`. Copy the set-up of `SpecialistRoomTests.cs` (`Define`, `Activate`, `Room` by `TestEngine.SpecialistRoom`) and, from `FeedbackToolsTests.cs`, `Name`, `Give`, `Call` and the shape of `AssertReadsNothing`, which checks both the tools offered and a direct call of each. `DeskFrictionReadingTests.cs` shows friction set up for reading. `SpecialistGrantsTests.cs` in `tests/Salon.Core.Tests` shows `Accepted` and `Reduced`, for the rules of the grant.
> - Cover, with real definitions committed in the test repository:
>   - no key: the Specialist activates, is offered none of the four tools, and each direct call is refused;
>   - `feedback` alone and `friction` alone: each gives its own tools and not the other's;
>   - `feedback` in a repository that is not the named one gives nothing;
>   - a committed `reads` widened after activation: not offered and refused until the person confirms, the row shown among the differences, and in effect after;
>   - a `reads` narrowed while the same room is open: the next call is refused;
>   - the same words in another order: nothing waits;
>   - an unknown word is a problem of the definition;
>   - a mark records the Specialist by name;
>   - a stored activation without the key is still in effect with nothing waiting.
> - The Desk's existing tests of feedback and friction pass unchanged.
>
> The step's line, as the user approved it: **A Specialist is granted reading.** A definition gains the key `reads`, holding `feedback`, `friction` or both; any other word is a problem of the definition. A Specialist is offered `list_feedback`, `read_feedback` and `mark_feedback` where its accepted grant reads `feedback` and its repository is the named one, and `list_friction` where it reads `friction`; none otherwise. A wider `reads` waits for the person to confirm it: `SpecialistGrants` holds in effect only the words both accepted and committed, a change of order is no change, and `SpecialistComparison.Of` gains a row for `reads`, so that the Specialist's column shows the person what they confirm. The drafting texts of the `specialist` workflow tell of the key. The step updates `specialist.md`, `server.md`, what `architecture.md` says under "Friction" of who reads friction, and the concept. Tests catch: a Specialist without the grant reading; a widened `reads` in effect before the person confirms; a widened `reads` missing from what the person is shown; an existing definition without the key refused.
>
> This is step SAL-PL-91q of the plan in docs/salon/plans/SAL-PL-91-feedback-from-the-page.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-6 (high) | passed: SAL-PL-91q is built whole and ticked. A Specialist whose accepted grant says so can now read feedback, friction or both, through the `reads` key.  **What changed** - `reads` accepts `feedback` and `friction`. An unknown or repeated word is a problem of the definition. - A wider `reads` isn't in effect until the person confirms it, and it shows as its own "Reads" row among the differences. - The grant is checked again at every call, so narrowing it stops a session already under way. Feedback also still needs this repository to be the named one. - A mark made by a Specialist records that Specialist by name. - The Desk and Specialists now share one class for the four tools. - I updated the Specialist and drafting texts, the tool descriptions, `server.md`, `architecture.md` and the feedback concept. The new tests are in `SpecialistReadingTests.cs`.  **Files the plan didn't list** - `src/Salon.Engine/RoomReading.cs`: the new shared class. - `src/Salon.Engine/Factories.cs`: gives the Specialist's room the repository reader it needs to tell whether feedback reads as done. - `src/Salon.Engine/SpecialistActivations.cs`: a stored activation holding a null `reads` is now rejected when read, so it can't fail later.  **Checks:** the build passes, and the test classes I selected around this change all pass under the project's tier filter. I didn't run the whole suite; the check step does that.  **Not verified:** no live Specialist session has called these tools through the MCP server.  **Follow-up for you to decide:** the Desk can't copy long stretches of what it read into its notes, but a Specialist has no such check. It could keep quoted feedback in notes that later sessions are told, even after its grant is narrowed. The step didn't ask for that check, so I didn't add one. | 424394 | e0c9b3dd |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-6 (high) | failed: - to fix: New server.md heading swallows the jurisdiction text   docs/salon/manual/server.md:681 puts `### What a Specialist reads` in the middle of `## Specialist definitions`. That section had no subheadings before, and the next heading is `## Activation on this machine` at line 733. So everything from line 695 on now sits under "What a Specialist reads": "A definition states a jurisdiction…", the Nova example with its JSON, its first job, and how `progress` is judged. None of it is about `reads`, and a reader who follows the new links to `#what-a-specialist-reads` gets all of it. Move the new subsection (lines 681 to 693) to the end of `## Specialist definitions`, just before `## Activation on this machine`. The definition text then reads on unbroken from "Their territories may overlap." to the example. The anchor and the links to it stay as they are. - unverified: No live Specialist has called the four tools over MCP   The tests call the room's tools directly. To check the whole path, commit a definition with `"reads": ["feedback", "friction"]`, activate it, name the repository with `salon feedback take`, and ask the Specialist to list both. Expect `list_feedback` and `list_friction` to answer. Then take `feedback` out of the committed definition and ask again. Expect "Your grant does not read feedback." if it still calls the tool. - follow-up: A Specialist's notes may copy feedback it read   The Desk's `Note` refuses a run of 80 characters it has read (`Remember` and `Copied` in src/Salon.Engine/DeskRoom.cs). A Specialist's `note` passes `_ => null` to `DeskRoom.KeepNote` in src/Salon.Engine/SpecialistRoom.cs. Now that a Specialist can read feedback and friction, it can keep the quoted words in notes that later sessions are told, also after `reads` was narrowed. The task left the Desk's check as it is and did not ask for one here, so this is for the person to decide. | 289430 |  |
| implement | 2 | claude-sonnet-5-6 (high) | passed: SAL-PL-91q is built whole and ticked in the plan. A Specialist whose accepted grant says so can now read feedback, friction or both, through the `reads` key.  **What changed** - `reads` accepts `feedback` and `friction`. An unknown or repeated word is a problem of the definition. - A wider `reads` isn't in effect until the person confirms it, and it shows as its own "Reads" row among the differences. - The grant is checked again at every call, so narrowing it stops a session already under way. Feedback also still needs this repository to be the named one. - A mark made by a Specialist records that Specialist by name. - The Desk and Specialists now share one class for the four tools. - I updated the Specialist and drafting texts, the tool descriptions, `server.md`, `architecture.md` and the feedback concept. The new tests are in `SpecialistReadingTests.cs`.  **Review fix:** the "What a Specialist reads" subsection in `server.md` now sits at the end of "Specialist definitions", just before "Activation on this machine". The definition text and example read unbroken again, and the links to the subsection are unchanged. That move is the only change in this attempt.  **Files the plan didn't list** - `src/Salon.Engine/RoomReading.cs`: the new shared class. - `src/Salon.Engine/Factories.cs`: gives the Specialist's room the repository reader it needs to tell whether feedback reads as done. - `src/Salon.Engine/SpecialistActivations.cs`: a stored activation holding a null `reads` is now rejected when read, so it can't fail later.  **Checks:** I reran `SpecialistReadingTests`, `SpecialistRoomTests`, `SpecialistGrantsTests`, `FeedbackToolsTests` and `DeskFrictionReadingTests` under the project's tier filter, and all 63 tests passed. I didn't run the whole suite; the check step does that.  **Not verified:** no live Specialist session has called these tools through the MCP server. My report says how to try it.  **For you to decide:** the Desk can't copy long stretches of what it read into its notes, but a Specialist has no such check. It could keep quoted feedback or friction in notes that later sessions are told, even after its grant is narrowed. The step didn't ask for that check, so I didn't add one. | 27413 | 3333e4e1 |
| check | 2 | driver | passed: checks passed | 0 |  |
| review | 2 | claude-opus-5-6 (high) | failed: - to fix: server.md's closed list of tools omits the reading tools   docs/salon/manual/server.md:941, under "A Specialist's conversation", says "The only tools salon gives a Specialist are `note`, `listeners`, `start_task` …" and ends at the branch tools. This change makes that false: a Specialist whose grant reads them is also given `list_friction`, or `list_feedback`, `read_feedback` and `mark_feedback`. It now contradicts line 278 and "What a Specialist reads" in the same document. Add the tools its grant reads to that sentence, with a link to `#what-a-specialist-reads`, for example: "and, where its grant reads them, the tools for [feedback and friction](#what-a-specialist-reads)". The first review did not name this. Nothing else needs to change: the heading finding of that review is mended, and the code and tests need no work. - unverified: No live Specialist has called the four tools over MCP   The tests call the room's tools directly. To check the whole path, commit a definition with `"reads": ["feedback", "friction"]`, activate it, name the repository with `salon feedback take`, and ask the Specialist to list both. Expect `list_feedback` and `list_friction` to answer. Then take `feedback` out of the committed definition and ask again. Expect "Your grant does not read feedback." if it still calls the tool. - follow-up: A Specialist's notes may copy feedback it read   The Desk's `note` refuses a long run of text it has read (`Remember` and `Copied` in src/Salon.Engine/DeskRoom.cs). A Specialist's `note` has no such check, so quoted feedback or friction can stay in notes that later sessions are told, also after `reads` was narrowed. The task left the Desk's check as it is and asked for none here, so the person decides whether to add one. | 213200 |  |
| implement | 3 | claude-sonnet-5-6 (high) | passed: SAL-PL-91q is built whole and ticked in the plan. A Specialist whose accepted grant says so can now read feedback, friction or both, through the `reads` key.  **What changed** - `reads` accepts `feedback` and `friction`. An unknown or repeated word is a problem of the definition. - A wider `reads` isn't in effect until the person confirms it, and it shows as its own "Reads" row among the differences. - The grant is checked again at every call, so narrowing it stops a session already under way. Feedback also still needs this repository to be the named one. - A mark made by a Specialist records that Specialist by name. - The Desk and Specialists now share one class for the four tools. - I updated the Specialist and drafting texts, the tool descriptions, `server.md`, `architecture.md` and the feedback concept. The new tests are in `SpecialistReadingTests.cs`.  **Review fixes** - In `server.md`, the list of a Specialist's tools now includes the feedback and friction tools its grant reads, with a link. This is the only change in this attempt. - The "What a Specialist reads" subsection sits at the end of "Specialist definitions", so the definition text and example read unbroken.  **Files the plan didn't list** - `src/Salon.Engine/RoomReading.cs`: the new shared class. - `src/Salon.Engine/Factories.cs`: gives the Specialist's room the repository reader it needs to tell whether feedback reads as done. - `src/Salon.Engine/SpecialistActivations.cs`: a stored activation holding a null `reads` is now rejected when read, so it can't fail later.  **Checks:** `SpecialistReadingTests`, `SpecialistRoomTests`, `SpecialistGrantsTests`, `FeedbackToolsTests`, `DeskFrictionReadingTests` and `TextRulesTests` all passed under the project's tier filter (77 tests). I didn't run the whole suite; the check step does that.  **Not verified:** no live Specialist session has called these tools through the MCP server. My report says how to try it.  **Left undone** - The same list in `server.md` still leaves out `retry_task`, `post`, `read_board` and `withdraw_post`. It did before this task, so I didn't change it. - The Desk can't copy long stretches of what it read into its notes, but a Specialist has no such check. It could keep quoted feedback or friction in notes that later sessions are told, even after its grant is narrowed. The step didn't ask for that check, so you may want to decide whether to add one. | 34387 | 328c1b8a |
| check | 3 | driver | passed: checks passed | 0 |  |
| review | 3 | claude-opus-5-6 (high) | passed: - unverified: No live Specialist has called the four tools over MCP   The tests call the room's tools directly. To check the whole path, commit a definition with `"reads": ["feedback", "friction"]`, activate it, name the repository with `salon feedback take`, and ask the Specialist to list both. Expect `list_feedback` and `list_friction` to answer. Then take `feedback` out of the committed definition and ask again. Expect "Your grant does not read feedback." if it still calls the tool. - follow-up: A Specialist's notes may copy feedback it read   The Desk's `note` refuses a long run of text it has read (`Remember` and `Copied` in src/Salon.Engine/DeskRoom.cs). A Specialist's `note` has no such check, so quoted feedback or friction can stay in notes that later sessions are told, also after `reads` was narrowed. The task left the Desk's check as it is and asked for none here, so the person decides whether to add one. - follow-up: commands.md names only the Desk as feedback's reader   docs/salon/manual/commands.md:290, under "The repository that reads feedback", says "The Desk of the named repository reads it once one is named." That is still true, but a Specialist whose grant reads `feedback` now reads it too. The task did not list this file. A later step of the plan that touches the manual could add "and a Specialist whose grant reads it", with a link to server.md#what-a-specialist-reads. | 195058 |  |

## Texts that judged

- review attempt 3: role `32AC211DC710CBE4`, templates `6AC869F870C4D1CC`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 11,820 tests passed
- check attempt 2: `build` exited 0: passed
- check attempt 2: `test` exited 0: 11,820 tests passed
- check attempt 3: `build` exited 0: passed
- check attempt 3: `test` exited 0: 1 test passed. It failed, then passed unchanged: run again were Salon.Host.Tests.EndedPlanCountsTests.A_landed_plan_with_a_step_after_a_task_is_read_again_when_the_task_is_merged alone.

## Tool calls

- implement attempt 1: `read_file` 59, `search_files` 64, `build` 3, `list_files` 1, `test` 2, `plan_step` 1, 3 refused
- review attempt 1: `read_file` 18, `search_files` 18, `test` 1
- implement attempt 2: `search_files` 3, `read_file` 2, `test` 1
- review attempt 2: `read_file` 14, `search_files` 15, `test` 1, 1 refused
- implement attempt 3: `search_files` 5, `read_file` 3, `test` 1
- review attempt 3: `read_file` 10, `search_files` 10, `test` 1

## Session compressions

- implement attempt 1: 2

## Loops

- review back to implement, iteration 1
- review back to implement, iteration 2

## Friction

- refused: implement attempt 1: `read_file` refused once: "More than one match. The first two start on lines 16 and 35. Give a longer anchor or read by line."
- refused: implement attempt 1: `edit_file` refused once: "Give text that occurs exactly once in this file."
- compressed: implement attempt 1: session compressed 2 times; tokens before each: 166795, 163617
- refused: implement attempt 1: `search_files` refused once: "Give limit as a whole number of 1 or more."
- refused: review attempt 2: `send_report` refused once: "The title of finding 1 is 61 characters long, and the most is 60. Put the rest in its detail."
- review finding: review attempt 3: passed with findings: "- unverified: No live Specialist has called the four tools over MCP   The tests call the room's tools directly. To check the whole path, commit a definition with `"reads": ["feedback", "friction"]`, activate it, name the repository with `salon feedback take`, and ask the Specialist to list both. Expect `list_feedback` and `list_friction` to answer. Then take `feedback` out of the committed definition and ask again. Expect "Your grant does not read feedback." if it still calls the tool. - follow-up: A Specialist's notes may copy feedback it read   The Desk's `note` refuses a long run of text it has read (`Remember` and `Copied` in src/Salon.Engine/DeskRoom.cs). A Specialist's `note` has no such check, so quoted feedback or friction can stay in notes that later sessions are told, also after `reads` was narrowed. The task left the Desk's check as it is and asked for none here, so the person decides whether to add one. - follow-up: commands.md names only the Desk as feedback's reader   docs/salon/manual/commands.md:290, under "The repository that reads feedback", says "The Desk of the named repository reads it once one is named." That is still true, but a Specialist whose grant reads `feedback` now reads it too. The task did not list this file. A later step of the plan that touches the manual could add "and a Specialist whose grant reads it", with a link to server.md#what-a-specialist-reads."

## Files reported changed

- `docs/salon/concepts/SAL-CN-19-feedback.md`
- `docs/salon/manual/architecture.md`
- `docs/salon/manual/server.md`
- `src/Salon.Core/SpecialistActivation.cs`
- `src/Salon.Core/SpecialistAgent.cs`
- `src/Salon.Core/SpecialistComparison.cs`
- `src/Salon.Core/Specialists.cs`
- `src/Salon.Core/Texts/desk.md`
- `src/Salon.Core/Texts/specialist-reads-feedback.md`
- `src/Salon.Core/Texts/specialist-reads-friction.md`
- `src/Salon.Core/Texts/specialist.md`
- `src/Salon.Engine/DeskRoom.cs`
- `src/Salon.Engine/Factories.cs`
- `src/Salon.Engine/RoomReading.cs`
- `src/Salon.Engine/SpecialistActivations.cs`
- `src/Salon.Engine/SpecialistRoom.cs`
- `src/Salon.Tools.Mcp/McpToolServer.cs`
- `tests/Salon.Engine.Tests/SpecialistReadingTests.cs`
