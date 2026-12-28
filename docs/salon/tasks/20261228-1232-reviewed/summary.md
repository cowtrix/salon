---
task: 20261228-1232-reviewed
address: SAL-TK-1078
workflow: reviewed
steps: SAL-PL-96p
stopped: reviewed
started: 2026-12-28T01:32:51Z
ended: 2026-12-28T01:58:22Z
branch: sal/tk-1078
base: 019c6329c0de750ab459a611a5f30d27c4056942
tokens: 150441
by-model: claude-opus-5-6=45866, claude-sonnet-5-6=58709
budget: 0
---

# Task 20261228-1232-reviewed

## Task

> Line numbers are of the plan's branch when this was written.
>
> ## Where to start
>
> - `src/Salon.Core/SpecialistAgent.cs`, `Standing` (53): fills the text `specialist` from its arguments. Follow `notes` (87): the caller hands in what is kept, and `Standing` chooses the sentence, with one for having none. The class does no I/O, so it takes the icon as a value that may be null and does not read it.
> - `src/Salon.Core/Texts/specialist.md`, "Your icon" (93-96): the place for the new sentence. It is a prompt, so keep it short and plain. The advice there, to change the icon later only for a reason, stays and should read well both with an icon set and with none.
> - `src/Salon.Engine/SpecialistRoom.cs` (110-111): the constructor builds the standing text, with `NotesText(folder)` among its arguments. Read the icon beside it with `SpecialistIcon.Read(folder)`, which gives null where there is no file, or the file cannot be read or holds no single emoji. That is the same reading as the page's, so the Specialist is told what the page shows.
> - `src/Salon.Eval/PreparedProbe.cs` (135): the other caller of `Standing`. An eval case has no icon, so it says that none is set. Add no field to the cases.
> - `docs/salon/manual/evals.md` (42-47): the list of tools that are not scored. `set_icon` is not a tool that only tells the agent something, so it belongs with `send_report` and `edit_file` at the end of the sentence, outside the brackets.
>
> ## Settled
>
> - A change of the standing text reaches a session that goes on at its next turn, as a changed note or definition does today (`A_specialist_keeps_its_history_and_notes_when_its_definition_changes` shows it). An icon just set may do the same. Build nothing to prevent it.
> - `set_icon`, `KeepIcon`, `SpecialistIcon` and the page stay as they are.
>
> ## Tests: `tests/Salon.Engine.Tests/SpecialistRoomTests.cs`
>
> - Copy `A_lost_session_begins_again_from_the_accepted_grant_the_notes_and_the_plans_that_hold_its_work` (95): it deletes the kept sessions, speaks again and reads the message that the new session got. Use the file's `Define`, `Activate`, `Room`, `Say` and `SetIcon` (169).
> - For a Specialist with an icon, the new session's message names that icon, and the last one set where there were two. Make sure the test would fail without the change: the message of a session that begins again also holds what was said before, so the icon must not be able to come from there.
> - For a Specialist with no icon, the message says that none is set. A sibling's icon is not told to it.
> - A file that holds no emoji counts as none, as in `An_icon_file_that_holds_no_emoji_gives_no_icon_and_leaves_the_rest_of_the_picture` (208).
>
> The step's line, as the user approved it: **A Specialist is told its icon.** The standing text of a Specialist's session says which icon the Specialist has set, or that it has set none. Today the text does not say, so a Specialist whose session was lost may set another icon without knowing that it replaces one. `SpecialistRoom` reads the icon with `SpecialistIcon.Read` and gives it to `SpecialistAgent.Standing`, which fills it into "Your icon" of `src/Salon.Core/Texts/specialist.md`. The tool `set_icon`, where the icon is kept and how the page shows it stay as they are. In `docs/salon/manual/evals.md`, name `set_icon` among the tools that are not scored, as `src/Salon.Eval/ProbeTools.cs` has it. Tests are to catch a new session of a Specialist with an icon that is not told which, and one with no icon that is told of one.
>
> This is step SAL-PL-96p of the plan in docs/salon/plans/SAL-PL-96-plane-sections-archive-and-agent-icons.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-6 (high) | passed: A Specialist's session is now told which icon the Specialist has set, or that it has set none. I ticked SAL-PL-96p.  **What changed** - "Your icon" in `specialist.md` now reads either "Your icon is set to 📦." or "You have set no icon, so the page shows the first letter of your name." The advice to change a set icon only for a reason stays. - `SpecialistRoom` reads the icon with `SpecialistIcon.Read`, the same way the page does, and gives it to `SpecialistAgent.Standing`. The new argument is required, and eval cases pass none. - `evals.md` now lists `set_icon` among the tools that are not scored. - I also changed `docs/salon/manual/server.md`, which the plan doesn't list for this step, so it will be reported at the gate. It lists what a session is told, and would have been incomplete without the icon.  **Tests** I added two tests to `SpecialistRoomTests`: - A session that begins again is told the last icon set. The icons are set after the first turn, so they can't come from the earlier conversation. - A Specialist with no icon file, or one holding no emoji, is told it has set none, and isn't told its sibling's icon.  The build passed, and so did the selected first-tier tests: the Specialist room and listening tests, the text rules and the eval tests. I didn't run the new tests against the old code.  **Not verified:** no real model has read the new sentences, and I ran no eval because that costs money. I didn't run the process tier, since nothing here changes what starts git, salon or a server. | 58709 | 3ae47db1 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-6 (high) | passed: - follow-up: server.md's line on what a session is told is too long   docs/salon/manual/server.md:1036 ("of those plans, its listeners in effect, its notes, its icon or that it has none, and its standing instructions: …") already ran past the paragraph's width of about 100 characters, and this change makes it longer. It is cosmetic: rewrap the paragraph when it is next edited. The addition itself is right. The step's Files list does not name server.md, but the plan's territory does, and the sentence would have been incomplete without the icon. | 91732 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `FF0C2B128DD70566`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 12,379 tests passed

## Tool calls

- implement attempt 1: `read_file` 9, `search_files` 6, `build` 1, `test` 1, `plan_step` 1
- review attempt 1: `read_file` 8, `search_files` 4, `test` 2

## Friction

- review finding: review attempt 1: passed with findings: "- follow-up: server.md's line on what a session is told is too long   docs/salon/manual/server.md:1036 ("of those plans, its listeners in effect, its notes, its icon or that it has none, and its standing instructions: …") already ran past the paragraph's width of about 100 characters, and this change makes it longer. It is cosmetic: rewrap the paragraph when it is next edited. The addition itself is right. The step's Files list does not name server.md, but the plan's territory does, and the sentence would have been incomplete without the icon."

## Files reported changed

- `docs/salon/manual/evals.md`
- `docs/salon/manual/server.md`
- `src/Salon.Core/SpecialistAgent.cs`
- `src/Salon.Core/Texts/specialist.md`
- `src/Salon.Engine/SpecialistRoom.cs`
- `src/Salon.Eval/PreparedProbe.cs`
- `tests/Salon.Engine.Tests/SpecialistRoomTests.cs`
