---
task: 20261224-1333-assembled
address: SAL-TK-802
workflow: assembled
stopped: gate
started: 2026-12-24T02:33:59Z
ended: 2026-12-24T02:40:31Z
branch: sal/tk-802
base: 3a628b1e0ef6f1a0b00f4786e932561e186a325a
tokens: 90955
by-model: claude-opus-5-5=25427, claude-sonnet-5-5=40101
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

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `637FD942B5E592EA`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 10,232 tests passed

## Tool calls

- implement attempt 1: `read_file` 4, `search_files` 5, `test` 1
- review attempt 1: `read_file` 3, `search_files` 1, `build` 1, `look` 2

## Friction

- review finding: review attempt 1: passed with findings: "- follow-up: Manual bullet has one line far past the wrap   In docs/salon/manual/page.md, the board bullet's changed lines end with one line of about 150 characters (`say "Expired" or "Withdrawn by". Archived posts are behind "Archived", closed. What the person sends is a post by the person with the default expiry`). The rest of the file wraps near 95. The text is right. Only the wrapping is off, and it can be fixed the next time that passage is touched."

## Files reported changed

- `docs/salon/manual/page.md`
- `src/Salon.UI/World/BoardView.razor`
- `src/Salon.UI/wwwroot/salon.css`
- `tests/Salon.UI.Tests/BoardBarTests.cs`
