---
task: 20261231-1053-reviewed
address: SAL-TK-1191
workflow: reviewed
steps: SAL-PL-115a
stopped: reviewed
started: 2026-12-30T23:53:38Z
ended: 2026-12-31T00:12:58Z
branch: sal/tk-1191
base: 2bfc7589ad28021de97bc2021fc46e3553e88411
tokens: 155665
by-model: claude-opus-5-6=43870, claude-sonnet-5-6=67925
budget: 0
---

# Task 20261231-1053-reviewed

## Task

> This is a memory mend. What a verdict gives must not change by one character, and nor may the events the stream gives.
>
> Start here
> - `src/Salon.Providers.ClaudeCode/ClaudeStream.cs`
>   - `_written`: the list that now keeps every text block of the session's own agent.
>   - `Assistant`, the `case "text"` of its switch: it calls `Text(block, "text")` up to three times, and each call decodes the string again. Only blocks with a length above zero count, and only the agent's own (`own`) are kept. `AgentText` is still given for every such block, a subagent's too, with or without a verdict.
>   - `Verdict`: the only reader of `_written`. It joins, trims, then cuts to `WrittenTail`.
> - `tests/Salon.Providers.ClaudeCode.Tests/StreamAndCommandTests.cs`: copy the shape of `A_fail_verdict_fails_the_step_and_what_the_reviewer_wrote_is_left_for_the_author`, which uses the `End` helper with `Requests.Verify()`. The new tests go after it, in the same class.
> - `src/Salon.Providers.ClaudeCode/Salon.Providers.ClaudeCode.csproj` already lets the test project see internal members.
>
> Settled: the buffer
> - It holds two parts: the last 8,000 characters of the text up to and including its last non-whitespace character, and the last 8,000 characters of the whitespace that came after that.
> - The "\n\n" between two blocks is text like any other. It counts as whitespace after what came before, and joins the first part once a non-whitespace character follows.
> - Leading whitespace of the whole text is dropped, including separators after blocks that were only whitespace.
> - Whitespace means what `string.Trim()` means by it, which is `char.IsWhiteSpace`.
> - The trim comes before the cut, and there is no second trim: a result cut to 8,000 characters may begin with whitespace, as today.
> - The buffer must stay bounded however long one block or one run of whitespace is. It must not keep a reference to a whole block's string.
> - A failed verdict with nothing written still gives "fail, with no findings given".
>
> Tests
> - Work out the expected text in the test by the old rule: join the agent's own non-empty blocks with "\n\n", `Trim()`, keep the last 8,000 characters. Do not take it from the new buffer.
> - For the long run of whitespace, cover both the case where nothing follows it and the case where more text follows it. The second is where a wrong bound shows.
> - For block boundaries, include a block that is only whitespace, at the start and between two others.
> - The test that a stream with no verdict holds no characters should fail if the text were kept. The same member should show characters held on a stream with a verdict.
>
> Not wanted here: changes to how events are written to a log (a direct UTF-8 write was considered and left out), or to how conversation logs are read, which is another step's work.
>
> The step's line, as the user approved it: **Workers keep only a verdict's text.** `ClaudeStream.Assistant` decodes each text block once. A `ClaudeStream` made with `verdict: false` keeps none of the agent's text. A `ClaudeStream` made with `verdict: true` keeps a bounded buffer, as "The author's choices" of this plan describes, and `Verdict` gives exactly the text that `string.Join("\n\n", blocks).Trim()` cut to its last `WrittenTail` characters gives today. A test reads, through an internal member of `ClaudeStream`, that a stream with no verdict holds no characters after text blocks. Tests after `A_fail_verdict_fails_the_step_and_what_the_reviewer_wrote_is_left_for_the_author` in `tests/Salon.Providers.ClaudeCode.Tests/StreamAndCommandTests.cs` compare a failed verdict's text with the rule above, for more than 8,000 characters over several blocks, for more than 8,000 characters of trailing whitespace, for whitespace at block boundaries, and for a subagent's text between the agent's own.
>
> This is step SAL-PL-115a of the plan in docs/salon/plans/SAL-PL-115-less-memory-conversations-and-workers.md.
>
> Your work may need a choice of the plan that you were not given here. Do not guess it: stop, and say which choice is missing.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-6 (high) | passed: I built `SAL-PL-115a`: a Claude worker now holds only the text a failed verdict needs. The build passed, and all 126 tests in `Salon.Providers.ClaudeCode.Tests` passed.  **What changed, in `src/Salon.Providers.ClaudeCode/ClaudeStream.cs`:** - **Decoding:** `Assistant` now decodes each text block once. - **No verdict:** the stream keeps none of the agent's text. - **With a verdict:** it keeps at most 8,000 characters of text and 8,000 of the whitespace after it. Both are copied into two fixed arrays (about 32 KB together), so no block's string is kept. - **Unchanged:** events are given as before, and by the new tests a failed verdict's text matches the old join, trim and cut. A passed verdict and "fail, with no findings given" also behave as before. - **For the test:** an internal member, `HeldCharacters`, says how much text is held.  **Tests** are in `StreamAndCommandTests.cs`, after the existing fail-verdict test. They cover: - long text over several blocks - long whitespace, both with and without text after it - whitespace at block boundaries, including whitespace-only blocks - a subagent's text between the agent's own - a review that wrote only whitespace - a stream without a verdict holding no characters  I ticked `SAL-PL-115a` in the plan. Both files I changed are ones the plan lists for the step.  I did not measure how much memory this saves; the step did not ask for it. | 67925 | 4bc4edf9 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-6 (high) | passed: - follow-up: The four-block long case is only 7,398 characters   tests/Salon.Providers.ClaudeCode.Tests/StreamAndCommandTests.cs, A_failed_review_that_wrote_much_leaves_the_end_of_it_over_all_its_blocks, first line: Numbers(0, 800) is 3,090 characters, Numbers(800, 800) 3,800, "so" 2, Numbers(1_600, 100) 500, and three separators 6. That makes 7,398, under the 8,000 limit, so this case is never cut, though the test's name says it is long. Raising the last count from 100 to 400 gives 8,898 and a cut inside the first block.      This does not block the change, because the cut is proved elsewhere. In the same test, Numbers(0, 5_000) with "last" pushes characters out of a full buffer across a block boundary. In Words_after_much_whitespace_are_left_with_the_end_of_the_whitespace_before_them, blocks that are each under 8,000 characters add up to more than 8,000: "before", 7,990 spaces, "after", and also the case with 5,000 spaces and 5,000 newlines. | 87740 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `8425C62CCAB4854F`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 13,075 tests passed

## Tool calls

- implement attempt 1: `read_file` 4, `search_files` 5, `build` 1, `test` 1, `plan_step` 1
- review attempt 1: `read_file` 3, `search_files` 3, `test` 1

## Friction

- waited: 9 min in all to start or for the machine's resources
- review finding: review attempt 1: passed with findings: "- follow-up: The four-block long case is only 7,398 characters   tests/Salon.Providers.ClaudeCode.Tests/StreamAndCommandTests.cs, A_failed_review_that_wrote_much_leaves_the_end_of_it_over_all_its_blocks, first line: Numbers(0, 800) is 3,090 characters, Numbers(800, 800) 3,800, "so" 2, Numbers(1_600, 100) 500, and three separators 6. That makes 7,398, under the 8,000 limit, so this case is never cut, though the test's name says it is long. Raising the last count from 100 to 400 gives 8,898 and a cut inside the first block.      This does not block the change, because the cut is proved elsewhere. In the same test, Numbers(0, 5_000) with "last" pushes characters out of a full buffer across a block boundary. In Words_after_much_whitespace_are_left_with_the_end_of_the_whitespace_before_them, blocks that are each under 8,000 characters add up to more than 8,000: "before", 7,990 spaces, "after", and also the case with 5,000 spaces and 5,000 newlines."

## Files reported changed

- `src/Salon.Providers.ClaudeCode/ClaudeStream.cs`
- `tests/Salon.Providers.ClaudeCode.Tests/StreamAndCommandTests.cs`
