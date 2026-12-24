---
task: 20261224-2126-reviewed
address: SAL-TK-817
workflow: reviewed
steps: SAL-PL-77a
stopped: reviewed
started: 2026-12-24T10:26:12Z
ended: 2026-12-24T10:38:12Z
branch: sal/tk-817
base: 3f5343da835149a14855e68119ffdf100439e8ff
tokens: 259487
by-model: claude-opus-5-6=76489, claude-sonnet-5-6=106509
budget: 0
---

# Task 20261224-2126-reviewed

## Task

> **What is wanted**
>
> A made-up scene `long-conversation`: a Desk conversation of about 900 rows, so that a fault that only a long conversation shows can be seen with `look`. The case behind it is SAL-TK-804: opening a long conversation in the chat panel froze the page, while every scene we had looked fine.
>
> **Where**
>
> All in `src/Salon.Mock/Scenes.cs`:
>
> - The list `Known`, from line 144. The entry goes beside `actions` (line 148), in the same form: name, description, `false`, builder. The description says that the scene is for the speed of the conversation, and that the conversation is opened in the chat panel, at a width of 1100 pixels or more.
> - `Actions(MockWorld world)`, line 505, is the function to copy. Write a private function `LongConversation` beside it. Take from it the opening lines (repository, Desk, one played task, `Rowed`): keep the played task, because `MockTests` asserts that every scene has tasks. A second plan, an owner and a Specialist are not needed.
>
> Read, and do not change: `src/Salon.Mock/MockWorld.cs` for `Say`, `Ask`, `Offer`, `Raise`, `Propose`, `Reply`, `Settle` and `Take` (from line 1226), `Draft` (627) and `Rowed` (393); and `src/Salon.UI/ConversationRows.cs`, which says what makes a row.
>
> **How rows are counted**
>
> - Each message is a row. An action or a draft whose `row` names a message stands beside that message and adds no row. A `Raise` with `belongs` and no `row` heads a row of its own where it falls.
> - A draft that names no message is put after all the items, not where it was made. Give each draft a `Row`, so that it stands where you mean it to.
> - The view draws the newest first, so the top of the drawn list is the end of your loop. "Row 20" and "the last 10" are places in the list as drawn.
> - The ids `Say` returns count messages and actions together. Keep the returned id; do not work one out.
>
> **What the conversation holds**
>
> - About 900 rows, made in loops: short messages from "you" (`mine: true`), short agent messages, tall agent messages of several paragraphs (line 547 shows one built with `string.Join`), and now and then a `Raise` and a `Draft`. Spread the kinds and vary the heights by the index, so that neighbouring rows differ.
> - Open `Ask`, `Offer` and `Propose` beside rows at three places: about row 20, about row 450 and within about the last 10. At each place one message carries several of them, as at lines 535-544.
> - Ended ones near the same three places: an `Offer` ended with `Take`, an `Ask` ended with `Reply` and `Settle`, and a `Propose` that is `ProposalState.Approved`.
> - Proposal addresses (`SAL-PR-1`, `SAL-PR-2`, ...) and draft ids differ from one another.
> - The scene is the same every time it is loaded: no clock, no randomness, no io. `MockTests` checks that the made-up world has none.
>
> One small helper that builds the actions of a place, called three times, is better than three copies.
>
> **What is settled**
>
> - No new test. The tests that go over every scene (`tests/Salon.UI.Tests/PlaneSceneTests.cs`, `MockTests.cs` and others) load this one by themselves. They must pass; if the scene makes one of them slow or fail, say so in your report.
> - `AGENTS.md` and `docs/salon/manual/page.md` are written by the next step, `SAL-PL-77c`. Do not change them here.
> - This step makes the scene. If the scene shows a fault of the page, report it with what you saw; do not mend the page here, and do not make the scene shorter to hide it.
>
> **Look at it**
>
> Call `build`, then `look` with the scene `long-conversation`, the path `/plane?at=demo%2F%40desk`, width 1280, and these steps:
>
> 1. `{"do": "click", "name": "Message", "role": "button"}`
> 2. `{"do": "wait", "ms": 3000}`
> 3. `{"do": "picture"}`
>
> The button comes from `src/Salon.UI/World/WorldColumn.razor` line 32, which names it "Message" where the selected node is the speaker. If it is not found, find the steps that open the chat panel on the Desk and use those.
>
> Then look once more with the picture straight after the click, without the `wait`. The reason: a `wait` step only passes time on salon's side and asks the page nothing, so a page that is frozen for some seconds after the click can recover within the wait, and `look` then says nothing of it. A picture straight after the click has to be answered by the page, so its time shows the freeze.
>
> `look` names a time only where the load or a step took more than 10 seconds, and it stops a step at 30 seconds ("the page did not answer within 30 seconds"). `src/Salon.Engine/PageLooker.cs` holds both limits, if you need to read them. Where it says nothing, the load and the steps each took 10 seconds or less.
>
> **How to tell it is done**
>
> - `look` serves the scene, and the pictures show the chat panel open on the Desk with the rows and the actions lane beside them. The open actions near row 20 can be reached; a `wheel` step helps to see further down.
> - The conversation has about 900 rows. Say in your report how many, and how you counted.
> - The build has no warnings and the first tier passes.
>
> **What to report**
>
> - What `look` said of the load and of each step, in both looks: the times it named, or that it named none, which means 10 seconds or less. Do not give a time that `look` did not say.
> - The exact steps and path that opened the conversation. `SAL-PL-77c` writes them into `AGENTS.md`.
> - If a step was stopped at 30 seconds, say so plainly: that stop has not yet been seen to work against a frozen page.
> - Any fault the scene shows in the page.
>
> The step's line, as the user approved it: **Scene `long-conversation` of the Desk.** Add a scene `long-conversation` to the list of `src/Salon.Mock/Scenes.cs`, beside `actions`, built by a new private function like `Actions`: one repository `demo`, a Desk set `Rowed`, and a conversation of about 900 rows made in loops. Rows are of mixed kinds (short messages from "you", short and tall agent messages of several paragraphs, `Raise` and `Draft` rows) and of mixed heights. Open actions (`Ask`, `Offer`, `Propose`) stand beside rows near the top (about row 20), the middle (about 450) and the end (about the last 10), each also stacked in one place, and ended ones (`Take`, `Settle`, an approved `Propose`) stand near the same three places. The scene's description says it is for the speed of the conversation, and that the conversation is opened in the chat panel, at a width of 1100 pixels or more (the rows and the actions lane are drawn only from that width, `docs/salon/manual/page.md` about line 520). The freeze of SAL-TK-804 came on opening the conversation with the "Message" button of the Desk's column, not on loading the page, so loading `/plane?at=demo%2F%40desk` alone does not show the fault. The author serves the scene with `look` at width 1280 and the steps `{"do": "click", "name": "Message", "role": "button"}`, `{"do": "wait", "ms": 3000}`, `{"do": "picture"}`; where the Desk's column has no such button, the author finds the steps that open the chat panel on the Desk and uses those. The author reports the time of the load and of each step, as `SAL-PL-77b` makes `look` say them. No new test: the theories over `Scenes.All` in `tests/Salon.UI.Tests/PlaneSceneTests.cs` already load every scene, and a test of a made-up scene is no test.
>
> This is step SAL-PL-77a of the plan in docs/salon/plans/SAL-PL-77-long-conversation-scene-and-advisory-landing-check.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-6 (high) | passed: I added the scene `long-conversation`, a Desk conversation of 900 rows. I saw no fault in the page: it opens without freezing.  **What changed**  Only `src/Salon.Mock/Scenes.cs`. The new entry sits in `Known` beside `actions`, and is built by `LongConversation` with a small helper, `ActionsAt`, called three times. `SAL-PL-77a` is ticked.  **What the scene holds**  - **Rows:** 900, of which 871 are messages (289 from "you", 144 agent messages of several paragraphs) and 29 are standalone `Raise` rows. - **Drafts:** 12, each beside a message. They are all ended (sent or dismissed), so the only open actions are the nine at the three places. - **Actions:** at drawn rows 19–20, 449–450 and 895–896, counting the newest as row 0. Each place has one message with an open `Ask`, `Offer` and `Propose` stacked, and one with the three ended ones. The proposals are `SAL-PR-1` to `SAL-PR-6`.  I counted these with `ConversationRows.Of` in a temporary test, which I then deleted. The only later change was the wording of the three subjects in the actions.  **Opening the conversation** (for `SAL-PL-77c`)  - View `long-conversation`, path `/plane?at=demo%2F%40desk`, width 1280. - Steps: `{"do":"click","name":"Message","role":"button"}`, `{"do":"wait","ms":3000}`, `{"do":"picture"}`. - To reach the open actions, click the button named `9 open actions below`; the number drops by one with each jump. Put a `wait` or `picture` before the first such click, because straight after "Message" the button was not there yet.  **What `look` said** (on the final code)  \| Look \| Steps \| Load and step times \| Whole call \| \|---\|---\|---\|---\| \| With the wait \| click, wait, picture \| none named, so each took 10 seconds or less \| 10.9 seconds \| \| Without the wait \| click, picture \| none named, so each took 10 seconds or less \| 8.1 seconds \|  No step was stopped at 30 seconds, so that stop has still not been seen to work against a frozen page.  The pictures show the chat panel open on the Desk with the rows. Before the last wording change, I also jumped to all three places and saw the actions lane beside the rows at each.  **Checks**  The build passes. The UI tests that go over every scene pass (755 tests, about 6 seconds), so the scene does not noticeably slow them. I did not run the whole first tier; the `check` step does. | 106509 | 11bd140d |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-6 (high) | passed: - unverified: Not shown that the old freeze shows in this scene   The scene opens without a freeze on the page as it now is, with the mend of `stickMessages` in `src/Salon.UI/wwwroot/chat.js` (SAL-TK-811) in place. Nobody has served `long-conversation` with the old `size` put back, and a reviewer may not change files, so it is not known that the scene would have caught the freeze of SAL-TK-804. SAL-TK-811 could not reproduce that freeze on its own made-up page of 900 rows, and guessed that tall messages or the widgets in the lane were what it lacked. This scene has the real page's markup and open widgets in the lane. Its tallest messages have 8 short parts; the ones I saw were all shorter than the list at a window height of 900. One run of `look` with the old `size` put back by hand would settle it, and would also show whether the 30-second stop of `look` works against a frozen page. | 152978 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `3553F84D2A70BF19`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 10,344 tests passed

## Tool calls

- implement attempt 1: `read_file` 16, `search_files` 11, `build` 3, `test` 4, `delete` 1, `look` 6, `plan_step` 1
- review attempt 1: `read_file` 13, `build` 1, `look` 3, `search_files` 3, `test` 1, `read_log` 1, 1 refused

## Friction

- refused: review attempt 1: `look` refused once: "A call has at most 20 steps; 21 were given."
- review finding: review attempt 1: passed with findings: "- unverified: Not shown that the old freeze shows in this scene   The scene opens without a freeze on the page as it now is, with the mend of `stickMessages` in `src/Salon.UI/wwwroot/chat.js` (SAL-TK-811) in place. Nobody has served `long-conversation` with the old `size` put back, and a reviewer may not change files, so it is not known that the scene would have caught the freeze of SAL-TK-804. SAL-TK-811 could not reproduce that freeze on its own made-up page of 900 rows, and guessed that tall messages or the widgets in the lane were what it lacked. This scene has the real page's markup and open widgets in the lane. Its tallest messages have 8 short parts; the ones I saw were all shorter than the list at a window height of 900. One run of `look` with the old `size` put back by hand would settle it, and would also show whether the 30-second stop of `look` works against a frozen page."

## Files reported changed

- `src/Salon.Mock/Scenes.cs`
- `tests/Salon.UI.Tests/TempRowCountTests.cs`
