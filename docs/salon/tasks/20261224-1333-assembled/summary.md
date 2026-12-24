---
task: 20261224-1333-assembled
address: SAL-TK-802
workflow: assembled
stopped: gate
started: 2026-12-24T02:33:59Z
ended: 2026-12-24T03:00:45Z
branch: sal/tk-802
base: 3a628b1e0ef6f1a0b00f4786e932561e186a325a
tokens: 171341
by-model: claude-opus-5-5=47936, claude-sonnet-5-5=75469
budget: 0
---

# Task 20261224-1333-assembled

## Task

> The project board in the command bar (`src/Salon.UI/World/BoardView.razor`) is hard to read. Make each post read like an email, and set expired posts apart.
>
> 1. **Addressing like an email.** Today line 71 draws `post.Author` (or "You") in a bold `.who` span next to the time, then the text, then a small line (lines 90–106) with "For <tags>" and "About <subjects>". People read the name at the top as an identifier, not as the author. Instead, give each post a header with three labelled addressing fields, in this order, before the text:
>    - **From:** the author (`post.Author`, or "You" where it is the person).
>    - **To:** the tags (`post.Tags`, through the existing `Name`). Leave the line out where there are none.
>    - **Subject:** what it is about (`post.About`). Leave the line out where there is none.
>    Keep the time with the header. Keep "Until"/"Expiry", the "Withdrawn by" and "Expired" tags and "Withdraw" as they are, but take "For" and "About" out of the facts line, since To and Subject now say them. Where the author is an agent id, show it as the feed gives it. Do not invent a new naming scheme.
>
> 2. **Expired and active posts look the same.** Today an expired post differs only by a small "Expired" tag and "Expiry" instead of "Until" (lines 76–79, 91). `listed` already orders active before expired (line 9). Put the expired and withdrawn posts after the active ones, under their own small heading such as "Expired", and mute them. The archived group behind "Archived" (lines 39–50) stays as it is.
>
> Starting files:
> - `src/Salon.UI/World/BoardView.razor`: the whole view, as above.
> - `src/Salon.UI/wwwroot/salon.css`: the board's rules are near line 173 (`.bar-panel .conversation.board`, `.board-facts`, `.board-archived`). Add any new board rules beside them and nowhere else. Another plan (SAL-PL-76) is changing the conversation rules in this file.
> - `tests/Salon.UI.Tests/BoardBarTests.cs`: extend it in its own style, and update any test that looks for "For" or "About". Hold that a post shows From with its author, To with its tags and Subject with what it is about, that To and Subject are left out when empty, and that an expired post is listed apart from active posts under its heading. Assert the text the person sees, not CSS classes.
> - `docs/salon/manual/page.md`, the bullet "Each repository has one board, read and written in the command bar" (lines 97–106): change it in the same commit to describe the From/To/Subject header and how expired posts are set apart.
>
> Settled: the labels are exactly "From", "To" and "Subject", in that order. This changes the page only. The words the agents' board tools use are not changed.
>
> Done when: the build and first-tier tests pass, the tests hold the points above, and the manual bullet matches what the page draws.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: Each board post now opens with a From / To / Subject header, and expired posts sit after the active ones under a muted "Expired" heading. The new `BoardBarTests` pass (4 tests in that class). I didn't run the build or the full first tier, and I didn't look at the page with `look`, so the spacing and the muted style are unseen.  - **Header:** `src/Salon.UI/World/BoardView.razor` draws From (the author, or "You", with the time beside it), then To (the tags) and Subject (`post.About`). To and Subject are left out when empty. "For" and "About" are gone from the facts line. "Until"/"Expiry", "Withdrawn by", "Expired" and "Withdraw" are as they were. - **Expired posts:** active posts come first. Expired and withdrawn posts follow under an "Expired" heading, in a muted list. The archived group is as before. "No posts." now shows only when there are no active and no expired posts. - **CSS:** the new `.board-head`, `.board-expired-head` and `.board-expired` rules are in `src/Salon.UI/wwwroot/salon.css`, beside the other board rules. - **Manual:** the board bullet in `docs/salon/manual/page.md` now describes the header and how expired posts are set apart. - **Tests:** three new tests in `tests/Salon.UI.Tests/BoardBarTests.cs`, using the `concept` scene and asserting the text a person sees. One holds From, To and Subject in that order before the text. One holds that To and Subject are left out when empty. One holds that the expired post comes after the active one, under the "Expired" heading. No existing test looked for "For" or "About", so none needed updating.  I added no packages or project references. | 40101 | a1b93e2f |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | passed: - follow-up: Manual bullet has one line far past the wrap   In docs/salon/manual/page.md, the board bullet's changed lines end with one line of about 150 characters (`say "Expired" or "Withdrawn by". Archived posts are behind "Archived", closed. What the person sends is a post by the person with the default expiry`). The rest of the file wraps near 95. The text is right. Only the wrapping is off, and it can be fixed the next time that passage is touched. | 50854 |  |
| implement | 2 | claude-sonnet-5-5 | passed: Both changes from the note are done. The build passes, and the five `BoardBarTests` pass. I ran only that class, not the whole first tier.  - **Dates:** `src/Salon.UI/World/BoardView.razor` now uses `Format.Day` instead of `Format.Time` for when a post was posted and for "Until"/"Expiry". Both show as `yyyy-MM-dd HH:mm`. - **Test:** `BoardBarTests` has a new test, `A_post_shows_the_day_and_time_it_was_posted_and_the_day_and_time_it_expires`. It checks that the post's From line carries a day and time, and that "Until" is followed by a day and time. - **Manual:** I wrapped the board bullet in `docs/salon/manual/page.md` as the rest of the file is wrapped, keeping its words. I added that the post time and the expiry show the day and the time. - **Look:** I opened the board with `look` (scene `concept`, then "Message"). The From/To/Subject header, the dates, the muted "Expired" group after the active post, and the closed "Archived" group all draw as expected.  These parts are unchanged from the first attempt:  - **Header:** each post opens with From, To and Subject, in that order. To and Subject are left out when empty, and "For" and "About" are out of the facts line. - **Expired posts:** they come after the active ones under an "Expired" heading and are muted. - **CSS:** the new board rules sit beside the existing ones in `salon.css`.  I added no packages or project references. | 35368 | 9f9b357e |
| check | 2 | driver | passed: checks passed | 0 |  |
| review | 2 | claude-opus-5-5 | passed: - follow-up: Date test checks the date's form, not the scene's dates   In tests/Salon.UI.Tests/BoardBarTests.cs, A_post_shows_the_day_and_time_it_was_posted_and_the_day_and_time_it_expires matches `\d{4}-\d{2}-\d{2} \d{2}:\d{2}` after From and Until. The old Format.Time output (HH:mm:ss) would fail it, so the test does hold the change. It does not check that the day shown is the post's own day. A pattern does avoid depending on the machine's time zone, because Format.Day uses local time. It is good enough as it is. | 45018 |  |

## Texts that judged

- review attempt 2: role `32AC211DC710CBE4`, templates `637FD942B5E592EA`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 10,232 tests passed
- check attempt 2: `build` exited 0: passed
- check attempt 2: `test` exited 0: 10,233 tests passed

## Tool calls

- implement attempt 1: `read_file` 4, `search_files` 5, `test` 1
- review attempt 1: `read_file` 3, `search_files` 1, `build` 1, `look` 2
- implement attempt 2: `read_file` 3, `search_files` 4, `build` 1, `test` 1, `look` 1, 4 refused
- review attempt 2: `read_file` 3, `search_files` 1, `build` 1, `look` 1, `test` 1

## What the human did

- at gate approve, sent the work back to implement: The header, the order and the Expired heading are right: keep them. Two things to change.  1. In src/Salon.UI/World/BoardView.razor, a post shows only a clock time, for when it was posted and for Until or Expiry. Posts last for days, so the reader cannot tell which day is meant. Show the date and the time in both places, with the existing Format.Day in place of Format.Time. Hold in tests/Salon.UI.Tests/BoardBarTests.cs that a post shows the day it was posted and the day it expires.  2. In docs/salon/manual/page.md, the board bullet has one line of about 150 characters. Wrap it as the rest of the file is wrapped, and keep its words.  Look at the board with look before you finish: scene concept, path /plane?at=demo%2F%40board%2Fnotes, then click the button named Message to open the panel.

## Friction

- review finding: review attempt 1: passed with findings: "- follow-up: Manual bullet has one line far past the wrap   In docs/salon/manual/page.md, the board bullet's changed lines end with one line of about 150 characters (`say "Expired" or "Withdrawn by". Archived posts are behind "Archived", closed. What the person sends is a post by the person with the default expiry`). The rest of the file wraps near 95. The text is right. Only the wrapping is off, and it can be fixed the next time that passage is touched."
- refused: implement attempt 2: `edit_file` refused 4 times: "Give text that occurs exactly once in this file."
- repeated: implement attempt 2: `edit_file` refused or broken off 4 times for the same selection: "docs/salon/manual/page.md"
- review finding: review attempt 2: passed with findings: "- follow-up: Date test checks the date's form, not the scene's dates   In tests/Salon.UI.Tests/BoardBarTests.cs, A_post_shows_the_day_and_time_it_was_posted_and_the_day_and_time_it_expires matches `\d{4}-\d{2}-\d{2} \d{2}:\d{2}` after From and Until. The old Format.Time output (HH:mm:ss) would fail it, so the test does hold the change. It does not check that the day shown is the post's own day. A pattern does avoid depending on the machine's time zone, because Format.Day uses local time. It is good enough as it is."

## Files reported changed

- `docs/salon/manual/page.md`
- `src/Salon.UI/World/BoardView.razor`
- `src/Salon.UI/wwwroot/salon.css`
- `tests/Salon.UI.Tests/BoardBarTests.cs`
