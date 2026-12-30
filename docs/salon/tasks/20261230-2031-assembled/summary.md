---
task: 20261230-2031-assembled
address: SAL-TK-1158
workflow: assembled
stopped: gate
started: 2026-12-30T09:31:39Z
ended: 2026-12-30T13:25:59Z
branch: sal/tk-1158
base: 2ed4424d927817c98cf679e0eddea4a4b894b88a
tokens: 300521
by-model: claude-opus-5-6=70831, claude-sonnet-5-6=158859
budget: 0
---

# Task 20261230-2031-assembled

## Task

> A message in a conversation on the page shows only a clock time with seconds, such as `14:03:27`, and no date. The person's feedback 20 (2026-12-30), whole: "Agent messages in chat only show time, not date. Prefer "5 minutes ago" type message instead of timestamp." Show how long ago each message was, with the exact date and time one step away.
>
> ## Starting files
>
> - `src/Salon.UI/World/ConversationView.razor`: `Format.Time` is drawn twice, in the row that no message heads and in `MessageItem`.
> - `src/Salon.UI/World/Widgets/AskView.razor` and `src/Salon.UI/World/Widgets/ChooseView.razor`: the replies of a question's and a choice's thread draw it in the same way.
> - `src/Salon.UI/Format.cs`: `Time` and `Day`. The words of an age belong here.
> - `src/Salon.UI/IPageClock.cs` and `src/Salon.UI/OptionalParts.cs`: the page's clock, which may be absent. `src/Salon.UI/World/TurnFigures.razor` is the pattern for a time that moves with it and lets the clock go when disposed of.
> - `src/Salon.UI/Components/TokenCount.razor`: the pattern for a short figure whose exact value is in a tip that the keyboard can reach.
> - `src/Salon.UI/Pages/UsagePage.razor`, `Ago`: a private wording of the same thing ("3 min ago", "2 h ago").
>
> ## Settled
>
> - **Words:** "just now" under a minute, and also where the message's time is ahead of the clock. Then "1 minute ago", "5 minutes ago", "1 hour ago", "3 hours ago", "1 day ago", "2 days ago", each cut and not rounded. From seven days on, the date and time as `Format.Day` writes them.
> - **One shared component** draws it in all four places, as a `time` element that keeps the class `muted`, has `datetime`, and has the full local date and time, with seconds, in its tip. It is reached by the keyboard as `TokenCount` is.
> - **Without a page clock** it draws the date and time.
> - **One wording on the page:** the usage page uses the same words from `Format`, and its private `Ago` goes.
> - **What stays:** times elsewhere, such as the log and the facts of a step in `StepDetail.razor`, keep clock times. A row whose time is not known still shows none.
>
> ## Easy to get wrong
>
> - **Many messages, one timer.** `IPageClock.Every` makes a timer on the server at each call, and a conversation can have hundreds of rows (the mock scene `long-conversation` has 900). Use one timer for a conversation and not one for each message, and on a tick redraw only times whose words changed: do not render the messages' Markdown again. How is yours to choose.
> - **Screen readers.** The list has `role="log"`, which announces changed text. A time that moves on must not be announced, for example with `aria-live="off"` on the element.
> - **An existing test** in `tests/Salon.UI.Tests/TurnFiguresTests.cs`, `Neither_is_shown_where_there_is_no_turn`, draws a message and expects that nothing holds the clock. Others there count what holds it. Change what they count where a message's time now holds the clock, and keep what they guard: the turn figures let the clock go.
>
> ## Tests
>
> - `TurnFiguresTests` has a `Clock` set by hand to copy. `ConversationRowsViewTests.cs` draws a whole `ConversationView`; its test `A_gates_choices_share_one_message_under_its_words_and_a_time_that_is_not_known_is_not_shown` compares a row's time with `Format.Time` and has to change.
> - `UsagePageTests.cs`, `The_age_of_the_figures_moves_on_an_open_page_without_Tavily_being_asked_again`, expects "3 min ago" and has to change.
> - Catch: a wrong word or number at each boundary, singular and plural; a time that stays still while only the clock moves; more than one timer for a conversation of many messages; a timer left after the conversation is closed; a reply in a thread still drawn as a clock time; no date where there is no clock.
>
> ## Documents
>
> - `docs/salon/styles/language.md`, rule 25 under "Numbers and time": say when an age is written, its words, and that the exact time is in the tip.
> - `docs/salon/manual/page.md`: one sentence where it describes a conversation as "one column of rows, newest first by time".
>
> ## Done when
>
> The tests above pass, and you have looked at the mock scenes `actions` and `long-conversation` at a computer's width and at 390 pixels: the words fit on the line with the sender's name, and the tip gives the date. Say in your account what you looked at, and how many timers an open conversation holds.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-6 (high) | passed: Messages in a conversation, and replies in question and choice threads, now say how long ago they were sent ("5 minutes ago"). The exact date and time, with seconds, is in a tip that the keyboard can reach.  **What changed** - A new shared component, `src/Salon.UI/World/MessageTime.razor`, draws the time in all four places. Its `time` element keeps `muted`, has `datetime`, and is marked `aria-live="off"`. Without a page clock it shows the date and time. - **Timers:** an open conversation holds one, however many messages it has, and none when it shows no times. It lives in `MessageClock.cs` and ticks every 10 seconds, so words can lag by up to that. A tick redraws only the times whose words changed, not the messages' Markdown. A running turn's "Running" figure still has its own timer, as before. - The wording is in `Format.Age`. The usage page uses it too, and its private `Ago` is gone. - I updated rule 25 in `language.md` and added a sentence to `page.md`.  **Tests** - I added `MessageTimeTests.cs` and updated the three tests the task named. - All 4744 UI tests and 14 text-rule tests passed. After that I re-indented part of `ConversationView.razor`; it builds, and the conversation, time and usage tests passed again.  **What I looked at** - `actions` at 1280 and 390 pixels, and `long-conversation` at 1280 and 390. The words sit on the line with the sender's name, and the long conversation loaded with no slowness reported. - I saw the tip with its date on `long-conversation` at both widths, and on `actions` at 390. On `actions` at 1280 my hover selector matched 40 elements, so no tip was shown there. - The mock scenes only ever show "just now". For one extra look I moved the scene clock forward 59 minutes: "Owner of DEM-PL-2 · 59 minutes ago · About DEM-TK-8" fits on one line at 390. I then reverted that change.  **Not verified:** I haven't tried it with a screen reader. To check, leave a conversation open past a minute boundary with one running; nothing should be announced.  **One consequence to know:** reaching each time by keyboard, as the task asked, adds a Tab stop for every message, which is a lot in a long conversation. | 158859 | 6a703da2 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-6 (high) | passed: - unverified: Silence of a moving time in a screen reader   Each time element has aria-live="off" inside the list with role="log", and a test holds the attribute. No tool here runs a screen reader. To check: with NVDA or Narrator running, leave a conversation open while a message goes from "just now" to "1 minute ago". Nothing should be announced. - follow-up: Every message is now a Tab stop   MessageTime.razor gives each time tabindex="0", as the task settled ("reached by the keyboard as TokenCount is"). In a conversation of hundreds of messages, a keyboard user passes one stop for each message on the way to a later action or past the list. A single stop for the list, with arrow keys between its rows, would keep the tips reachable. That is a design choice for the person and is outside this task. | 141662 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `8425C62CCAB4854F`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 12,825 tests passed

## Tool calls

- implement attempt 1: `read_file` 23, `search_files` 25, `build` 5, `list_files` 1, `test` 5, `look` 7
- review attempt 1: `read_file` 25, `build` 4, `search_files` 13, `look` 11, `test` 4

## Friction

- waited: 2 h 23 min in all to start or for the machine's resources
- review finding: review attempt 1: passed with findings: "- unverified: Silence of a moving time in a screen reader   Each time element has aria-live="off" inside the list with role="log", and a test holds the attribute. No tool here runs a screen reader. To check: with NVDA or Narrator running, leave a conversation open while a message goes from "just now" to "1 minute ago". Nothing should be announced. - follow-up: Every message is now a Tab stop   MessageTime.razor gives each time tabindex="0", as the task settled ("reached by the keyboard as TokenCount is"). In a conversation of hundreds of messages, a keyboard user passes one stop for each message on the way to a later action or past the list. A single stop for the list, with arrow keys between its rows, would keep the tips reachable. That is a design choice for the person and is outside this task."

## Files reported changed

- `docs/salon/manual/page.md`
- `docs/salon/styles/language.md`
- `src/Salon.Cli/Program.cs`
- `src/Salon.UI/Format.cs`
- `src/Salon.UI/Pages/UsagePage.razor`
- `src/Salon.UI/World/ConversationView.razor`
- `src/Salon.UI/World/MessageClock.cs`
- `src/Salon.UI/World/MessageTime.razor`
- `src/Salon.UI/World/Widgets/AskView.razor`
- `src/Salon.UI/World/Widgets/ChooseView.razor`
- `tests/Salon.UI.Tests/ConversationRowsViewTests.cs`
- `tests/Salon.UI.Tests/MessageTimeTests.cs`
- `tests/Salon.UI.Tests/TurnFiguresTests.cs`
- `tests/Salon.UI.Tests/UsagePageTests.cs`
