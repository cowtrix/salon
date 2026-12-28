---
task: 20261228-0945-reviewed-2
address: SAL-TK-1068
workflow: reviewed
steps: SAL-PL-96e
stopped: reviewed
started: 2026-12-27T22:45:39Z
ended: 2026-12-27T23:58:54Z
branch: sal/tk-1068
base: 006b0ad598b52b06dcae06e863c6f26ac345dd63
tokens: 690339
by-model: claude-opus-5-6=181251, claude-sonnet-5-6=327837
budget: 0
---

# Task 20261228-0945-reviewed-2

## Task

> Give the Desk an icon and each Specialist its emoji or initial, wherever their mark or name heads something, and correct two statements in the documents.
>
> ## Settled
> - By the person: the Desk's icon is the same for every Desk and fixed by salon. A Specialist chooses its own, and one with none shows its initial.
> - The tool by which a Specialist sets its icon is SAL-PL-96f, which comes next. Until then `WorldView` sets no `Icon` on a Specialist's node, so every Specialist in the scenes shows its initial. Build no tool and no storage. Test the emoji with nodes made in the tests.
> - SAL-PL-96d runs at the same time and builds the Archive dialog. Leave the Archive control, `detail.js` and the documents' text on finished and archived work alone.
>
> ## Where to start
> - `src/Salon.UI/Plane/PersistentMark.razor`: two circles about (0, 0), the inner at 0.7 of the outer. It takes no node today.
> - Its four users: `Plane/PlaneMark.razor`, `Plane/PlaneKey.razor`, `Plane/PlaneOwner.razor` (stays as it is) and the `speaker-mark` in `World/ConversationView.razor`, which a plan's owner uses too.
> - `src/Salon.UI/Plane/Plane.razor`: the Archive control shows how a symbol of `icons/lucide.svg` is drawn inside the plane's SVG (`IconSheet`, `Assets`). The sheet has `lamp-desk`.
> - `src/Salon.UI/World/Outline.razor`: the rows of the list. `src/Salon.UI/World/WorldColumn.razor`: `column-head`.
> - `src/Salon.UI/wwwroot/salon.css`: the rules for `.persistent-ring`, `.speaker-mark`, `.plane-key`, `.mark .icon`, `.mark .letter` and `.mark .glyph`. The last three apply only inside `.mark`, so the header and the key need their own.
>
> ## Points to get right
> - **An emoji shown twice.** `Format.Title(WorldNode)` puts a node's `Icon` before its label, and the list and the column's heading use it. Once a Specialist has an icon, a mark drawn beside that title would show the emoji twice. Show it once in each place.
> - **The key.** One line, "Desk, owner, Specialist: an agent that lasts", stands for all three today. They now look different, so the key must show each as it is drawn.
> - **Signs of state.** They stand at 0.72 of the radius (`PlaneShape.Signs`) and reach inward. A Specialist's radius is 34 and the Desk's is 100. Check the icon against the signs for running, waiting and stalled, and the Desk's count. Move or shrink the icon and not the signs, because `PlaneShape` also says where lines stop.
> - **Sizes stay.** No mark's radius, place or press target changes, and no name on the plane moves.
> - **The initial.** Take the first whole character as a reader sees it, not half of a surrogate pair.
> - **Spoken names stay.** The icon is hidden from a screen reader, and the name still says who it is.
> - **A proxy.** A Desk or Specialist drawn outside a scene goes through `PlaneMark` too, and shows the same.
>
> ## Documents
> - `docs/salon/styles/layout.md`, "The plane": the bullet with "An agent that lasts". In the bullet on names of what waits on the person, the last sentence says that a name takes a place that leaves the Archive word, the Specialists and the Desk their names. That holds only where there is such a place: at the start of a row of four waiting tasks on a phone, two of ten Specialists lost their names.
> - `docs/salon/manual/page.md`: "An agent that lasts is a circle with a second ring inside it and no glyph" is no longer true of the Desk and a Specialist. In "Names on the plane can be read at any zoom", the promise for three waiting side by side in up to three rows of tasks must also say its limit on a phone: the repository's circle is up to about 3,300 units across, which more than 20 unfinished plans exceed. That number of plans is worked out from the code and was not tried.
>
> ## Tests
> - `tests/Salon.UI.Tests/PersistentMarkTests.cs` is the file to extend. `The_desk_has_no_glyph_and_its_inner_ring_lies_within_the_outer` says the opposite of this step in its first half: change that and keep the half on the rings. The tests of a plan's owner stay as they are. `The_key_shows_the_double_ring_for_what_lasts` expects one line in the key.
> - `tests/Salon.UI.Tests/SpecialistTests.cs`: `A_specialist_is_drawn_as_a_persistent_agent_and_pressing_it_selects_it_and_points_the_bar_at_it`.
> - Also catch the emoji shown twice, or not at all, in a Specialist's list row and column heading.
>
> The step's line, as the user approved it: **The Desk's icon and a Specialist's mark.** `PersistentMark` draws something inside: the `lamp-desk` symbol for every Desk, and for a Specialist the emoji of `WorldNode.Icon`, or the first letter of the Specialist's name while the node has none. Draw the same on the plane (`PlaneMark.razor`), in the plane's key (`PlaneKey.razor`), in the header of a conversation (`World/ConversationView.razor`), in the rows of the list and in the headings of the column that name the Desk or a Specialist. A plan owner's mark stays as it is. The signs of state on a mark stay readable beside the icon, and the icon is not the only thing that names the agent. Say the rule in `docs/salon/styles/layout.md` beside "An agent that lasts", and in `docs/salon/manual/page.md`. Also correct what the two documents say of waiting neighbours since SAL-PL-96k: `page.md` says that the promise of a name or an address for three side by side holds on a phone while the repository's circle is up to about 3,300 units across, which more than 20 unfinished plans exceed, and `layout.md` says that a name takes a place that leaves the Archive word, the Specialists and the Desk their names where there is one. A test is to catch a Specialist with no icon drawn with an empty mark, and a Desk and a Specialist drawn alike. Look in light and dark at 1280 x 720 and 390 x 844 at `specialists` and `three-repositories`, and say in the account what was seen.
>
> This is step SAL-PL-96e of the plan in docs/salon/plans/SAL-PL-96-plane-sections-archive-and-agent-icons.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-6 (high) | passed: `SAL-PL-96e` is built and ticked in the plan. The build passes, and the test classes I selected pass after my fixes. I didn't run the full test command (the check step does) or the slower process tests.  **What changed** - Every Desk's mark now holds the `lamp-desk` symbol. A Specialist's holds its emoji, or its name's initial as a capital. A plan owner's mark is as before. - The marks show on the plane, in the key, in conversation headers, in list rows and in column headings. A new small component, `World/AgentMark.razor`, draws the ones outside the plane. - In rows and headings an emoji appears only in the mark, not again before the name. - The key now has three lines: Desk, plan owner and Specialist. - `layout.md` and `page.md` state the rule and carry both corrections about waiting neighbours. The 20-plan figure is marked as worked out from the code and not tried. - I moved one exemption in `SkinContractTests.cs` from `ConversationView.razor` to `AgentMark.razor`, which now uses the plane's component.  **What I saw on screen** - **`specialists`:** I looked in light and dark at 1280 × 720 and 390 × 844. The Desk shows its lamp, and the Specialists show "E" and "R".     - Specialist rows (dark, wide), the key (dark, wide) and conversation headers (dark, phone) looked right.     - The Desk's count and the Specialists' idle signs stay clear of the icons. - **`three-repositories`:** the lamp shows on the plane and in the lists, with nothing overlapping. I checked light and dark at both sizes, except the dark list at 1280 wide. - **`crowded-repository`:** an extra look showed the running sign clear of a Specialist's initial.  **Not verified** - I haven't seen a Specialist's emoji in a browser, because no scene sets one until `SAL-PL-96f`. Only tests cover it. - I didn't see the waiting or stalled signs on a Specialist. They sit in the same place as the running and idle signs.  **Left as is** - With the whole plane fitted on a phone, a Specialist's initial is too small to read. Mark sizes had to stay. - The "selected" strip at the foot of a phone screen still shows no mark. It wasn't one of the step's places. | 263349 | f192bf1d |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-6 (high) | failed: - to fix: The conversation header's mark grew, the plan owner's too   `src/Salon.UI/wwwroot/salon.css`: the change replaces `.speaker-mark` (1.4rem square, ring stroke 1.6) with `.agent-mark` (1.6rem square, ring stroke 1.4), and `World/ConversationView.razor` now draws the header's mark with it for every agent that lasts. So the mark of a plan's owner in the header of its conversation is about 14% larger with thinner rings. The task says that a plan owner's mark stays as it is, names the `speaker-mark` as one a plan's owner uses too, and says under 'Sizes stay' that no mark's radius changes. The account says a plan owner's mark is as before, which does not hold here. Mend: keep the header's mark at 1.4rem with a ring stroke of 1.6, for example by a rule for `.conversation .speaker .agent-mark` and its rings placed after the general one. The new marks in the list's rows and the column's headings had no size before and may stay at 1.6rem. Then look at the header of a Desk, a Specialist and a plan's owner. - unverified: A Specialist's emoji was not seen in a browser   No scene sets `Icon` on a Specialist until SAL-PL-96f, so only the bUnit tests cover the emoji. By the numbers its font size is 0.9 of the radius, the inner ring is at 0.7, and the signs of a Specialist of radius 34 reach in to about 24.0 against an inner ring of 23.8, so it should clear the signs. How wide the emoji is drawn is known only in a browser. Once SAL-PL-96f is built, open a Specialist with an emoji on the plane, in the list, in the column and in its conversation: expect the emoji once in each place, within the inner ring and clear of the signs for running, waiting and stalled. - follow-up: The Selected strip on a phone shows no lamp or initial   `src/Salon.UI/World/WorldFrame.razor`, the `strip` section, still uses `Format.Title(node)`. For a selected Desk or a Specialist with no emoji it shows the name alone, while a Specialist with an emoji will show the emoji as text and not in its mark. The strip is not among the places the step names, so leaving it out is no fault of this change. - follow-up: page.md says nothing sets a Specialist's emoji yet   The sentence 'Nothing sets a Specialist's emoji yet.' in `docs/salon/manual/page.md` is true now and stops being true with SAL-PL-96f, which should take it out. | 223160 |  |
| implement | 2 | claude-sonnet-5-6 (high) | passed: `SAL-PL-96e` is built and ticked in the plan. The review's finding is fixed: the mark in a conversation header is back to 1.4rem with its old ring stroke, so a plan owner's mark is as before. I posted a note on the board for `SAL-PL-96f`.  **What changed** - Every Desk's mark holds the `lamp-desk` symbol. A Specialist's holds its emoji, or its name's initial as a capital. - The marks show on the plane, in the key, in conversation headers, in list rows and in column headings. A new small component, `World/AgentMark.razor`, draws the ones outside the plane and the key. - All those small marks are now one size, 1.4rem. In rows and headings they are slightly smaller than in my last attempt. - In rows and headings an emoji appears only in the mark, not again before the name. - The key has three lines: Desk, plan owner and Specialist. - `layout.md` and `page.md` state the rule and carry both corrections about waiting neighbours. The 20-plan figure is marked as worked out from the code and not tried. - I moved one exemption in `SkinContractTests.cs` from `ConversationView.razor` to `AgentMark.razor`, which now uses the plane's component.  The build passes, and the tests I selected pass. I didn't run the full test command (the check step does) or the slower process tests.  **What I saw on screen** - **Headers, at the final size:** the Desk and a Specialist at 1280 × 720, a Specialist at 390 × 844, and a plan owner in the `actions` scene all looked right. The owner's mark is two empty rings. - **Lists and column headings, at the final size:** the lamp and initials read clearly. I spot-checked both `specialists` and `three-repositories`, but not every mix of light, dark and width. - **Plane and key:** these don't use the size I changed. In my last attempt I looked at both scenes in light and dark at 1280 × 720 and 390 × 844, and saw nothing overlapping. The dark list I had missed then, `three-repositories` at 1280 wide, I have now seen. - **Signs of state:** the running and idle signs stayed clear of a Specialist's initial. The count and the waiting sign stayed clear of the Desk's lamp.  **Not verified** - **Specialist's emoji:** I haven't seen one in a browser, because no scene sets one until `SAL-PL-96f`. Only tests cover it. - **Signs on a Specialist:** I didn't see the waiting or stalled sign on one.  **Left as is** - With the whole plane fitted on a phone, a Specialist's initial is too small to read. Mark sizes on the plane had to stay. - The "selected" strip at the foot of a phone screen still shows no mark. It isn't one of the step's places. - `page.md` says "Nothing sets a Specialist's emoji yet." `SAL-PL-96f` should take that sentence out. | 64488 | 0386e09d |
| check | 2 | driver | passed: checks passed | 0 |  |
| review | 2 | claude-opus-5-6 (high) | passed: - unverified: A Specialist's emoji was not seen in a browser   No scene sets `Icon` on a Specialist until SAL-PL-96f, so only the bUnit tests cover the emoji. Its font size is 0.9 of the radius and the inner ring is at 0.7. Once SAL-PL-96f is built, open a Specialist with an emoji on the plane, in the list, in the column and in its conversation: expect the emoji once in each place, within the inner ring and clear of the signs. - unverified: Waiting and stalled signs on a Specialist were not seen   In the scene `specialists` I saw only the idle sign on a Specialist, clear of the initial. The author saw the running sign too, but neither of us saw the waiting or the stalled one. All stand at the same 0.72 of the radius (`PlaneShape.Signs`), so they should be as clear. To check, open the plane on a Specialist that waits on you and on one that is stalled: expect the letter whole beside the sign. - follow-up: The Selected strip on a phone shows no lamp or initial   `src/Salon.UI/World/WorldFrame.razor`, the `strip` section, still uses `Format.Title(node)`. For a Desk, or a Specialist with no emoji, it shows the name alone, and a Specialist with an emoji will show it as text and not in its mark. The strip is not among the places the step names. - follow-up: page.md says nothing sets a Specialist's emoji yet   The sentence 'Nothing sets a Specialist's emoji yet.' in `docs/salon/manual/page.md` is true now and stops being true with SAL-PL-96f, which should take it out. | 139342 |  |

## Texts that judged

- review attempt 2: role `32AC211DC710CBE4`, templates `FF0C2B128DD70566`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 12,357 tests passed
- check attempt 2: `build` exited 0: passed
- check attempt 2: `test` exited 0: 12,357 tests passed

## Tool calls

- implement attempt 1: `read_file` 47, `search_files` 40, `build` 2, `test` 2, `look` 14, `plan_step` 1
- review attempt 1: `read_file` 24, `build` 1, `search_files` 11, `look` 7, `test` 1
- implement attempt 2: `search_files` 9, `build` 1, `look` 9, `read_file` 12, `test` 1, `post` 1
- review attempt 2: `read_file` 15, `build` 1, `search_files` 7, `look` 5, `test` 1, 1 refused

## Session compressions

- implement attempt 1: 1

## Loops

- review back to implement, iteration 1

## Friction

- waited: 37 min in all to start or for the machine's resources
- refused: review attempt 2: `read_file` refused once: "Give a path listed by list_files."
- review finding: review attempt 2: passed with findings: "- unverified: A Specialist's emoji was not seen in a browser   No scene sets `Icon` on a Specialist until SAL-PL-96f, so only the bUnit tests cover the emoji. Its font size is 0.9 of the radius and the inner ring is at 0.7. Once SAL-PL-96f is built, open a Specialist with an emoji on the plane, in the list, in the column and in its conversation: expect the emoji once in each place, within the inner ring and clear of the signs. - unverified: Waiting and stalled signs on a Specialist were not seen   In the scene `specialists` I saw only the idle sign on a Specialist, clear of the initial. The author saw the running sign too, but neither of us saw the waiting or the stalled one. All stand at the same 0.72 of the radius (`PlaneShape.Signs`), so they should be as clear. To check, open the plane on a Specialist that waits on you and on one that is stalled: expect the letter whole beside the sign. - follow-up: The Selected strip on a phone shows no lamp or initial   `src/Salon.UI/World/WorldFrame.razor`, the `strip` section, still uses `Format.Title(node)`. For a Desk, or a Specialist with no emoji, it shows the name alone, and a Specialist with an emoji will show it as text and not in its mark. The strip is not among the places the step names. - follow-up: page.md says nothing sets a Specialist's emoji yet   The sentence 'Nothing sets a Specialist's emoji yet.' in `docs/salon/manual/page.md` is true now and stops being true with SAL-PL-96f, which should take it out."

## Files reported changed

- `docs/salon/manual/page.md`
- `docs/salon/styles/layout.md`
- `src/Salon.UI/Plane/PersistentMark.razor`
- `src/Salon.UI/Plane/PlaneKey.razor`
- `src/Salon.UI/Plane/PlaneMark.razor`
- `src/Salon.UI/World/AgentMark.razor`
- `src/Salon.UI/World/ConversationView.razor`
- `src/Salon.UI/World/Outline.razor`
- `src/Salon.UI/World/WorldColumn.razor`
- `src/Salon.UI/wwwroot/salon.css`
- `tests/Salon.UI.Tests/PersistentMarkTests.cs`
- `tests/Salon.UI.Tests/SkinContractTests.cs`
- `tests/Salon.UI.Tests/SpecialistTests.cs`
