---
task: 20261225-1600-reviewed
address: SAL-TK-878
workflow: reviewed
steps: SAL-PL-84c
stopped: reviewed
started: 2026-12-25T05:00:35Z
ended: 2026-12-25T05:09:57Z
branch: sal/tk-878
base: 1675574fd8f0526132a9ff44a5ab2f6017e882d7
tokens: 176812
by-model: claude-opus-5-6=48363, claude-sonnet-5-6=80086
budget: 0
---

# Task 20261225-1600-reviewed

## Task

> This is the client only. A later step, SAL-PL-84d, calls it from the server and shows the figures on the Usage page. Nothing in salon calls it yet, and this step wires it to nothing.
>
> Where to start:
> - `src/Salon.Engine/WebSearcher.cs` is the pattern for all of it: `HttpWebSearchTransport` (a handler per call, no cookies, no proxy, no redirect), `WebSearchResponse`, and in `WebSearcher.SearchAsync` the check of the key before anything is sent, the time limit through `TimeProvider`, the caller's own cancellation kept apart from the time limit, and the key replaced in an exception's message. `ReadCappedAsync` is the size cap.
> - Share code with it where that is simple, such as the handler's settings, the check of the key and the capped read. What `WebSearcher` sends and answers must not change, and `WebSearcherTests.cs` must pass unedited.
> - The plan, `docs/salon/plans/SAL-PL-84-web-search-costs.md`: "What the API reports" quotes the fields, and "The author's choices" says how the figures will be used.
>
> Settled:
> - The six figures sit under the objects `key` and `account` of the answer.
> - "Absent" and "no limit" are different answers, and the caller must be able to tell them apart. Only `key.limit` has a documented null, which means no limit. A `key.limit` that is not in the answer is absent. For the other five, take null as absent: no page read says what null means there.
> - One absent figure does not refuse the others. An answer that holds none of the six is not the JSON expected, and is a refusal. So is a figure that is there, is not null and is not a number.
> - No agent has called this address. The shape comes from Tavily's documentation, so read no more into the answer than the fields named, and ignore other fields. No test sends a real request, and the step does not need a key.
> - A type that holds the key must not show it when printed. The simplest is that the key is only a parameter, as in `WebSearcher`.
>
> Tests, in the new `tests/Salon.Engine.Tests/SearchUsageReaderTests.cs`: copy `FakeTransport`, `HangingTransport` and `Answering` from `WebSearcherTests.cs`, and `HandTime` as it is used there. These tests are the ones to copy:
> - `One_basic_search_goes_to_Tavily_alone_with_the_key_and_the_query`, for the address and the key.
> - `A_status_other_than_200_is_a_refusal_naming_it_after_one_request`, for statuses including 302, 401 and 429. Give the body valid figures and the key, so that reading figures from an error, or quoting the body, fails the test.
> - `An_answer_that_is_not_the_JSON_expected_is_a_refusal`, `A_body_over_the_size_cap_is_stopped_and_one_at_the_cap_is_read`, `A_search_is_stopped_at_thirty_seconds`, `The_callers_own_cancellation_is_not_told_as_a_time_limit`, `A_failed_connection_is_a_refusal_that_says_what_happened_without_the_key` and `A_key_that_cannot_be_sent_is_refused_without_quoting_it`.
> - New: each figure left out in turn stays absent while the others are read, a reported 0 is read as 0, and `key.limit` as null, as left out and as a number gives three different results.
>
> The step's line, as the user approved it: **Tavily usage client.** `src/Salon.Engine/SearchUsageReader.cs` sends one `GET` to `https://api.tavily.com/usage` with the key as bearer token, and defines its own transport interface and HTTP transport, because `IWebSearchTransport` only posts. The reader returns `key.usage`, `key.limit`, `account.plan_usage`, `account.plan_limit`, `account.paygo_usage` and `account.paygo_limit` as "What the web says" quotes them. A figure that is absent stays absent, and a `key.limit` of null means no limit. The reader follows no redirect, stops at 30 seconds and at 1,000,000 bytes, as `WebSearcher` does, and may share that code with `WebSearcher`. A status other than 200, an answer that is not the JSON expected and a key that cannot be sent in a header come back as a refusal, never as figures. No result and no refusal holds the key. Tests copy the fake transport of `tests/Salon.Engine.Tests/WebSearcherTests.cs` and catch a key sent to another host, a redirect followed, an absent figure read as 0, an error status read as figures, and the key quoted in a refusal.
>
> This is step SAL-PL-84c of the plan in docs/salon/plans/SAL-PL-84-web-search-costs.md.
>
> The choices this step waits on, each with the person's answer:
>
> - SAL-PL-84g: What should the Usage page say where the chosen range holds web searches but no tokens? Today it says "Nothing spent in this range." directly above the "Web searches" panel.
>   Answer: option a, ""No tokens in this range.""
>
> Your work may need a choice of the plan that you were not given here. Do not guess it: stop, and say which choice is missing.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-6 (high) | passed: I built the Tavily usage client for SAL-PL-84c and ticked that step. The build passes, and the 114 tests in the classes I selected pass, including `WebSearcherTests` unedited. Nothing in salon calls the client yet.  **What changed** - **New reader:** `src/Salon.Engine/SearchUsageReader.cs` has the reader, its own transport interface and HTTP transport, and the result types. It returns the six figures or a refusal. - **No limit versus absent:** `KeyUnlimited` is true only when `key.limit` was null. A `key.limit` that was left out gives `KeyLimit` null with `KeyUnlimited` false. - **Figure type:** figures are `decimal`, so a fractional credit count is read rather than refused. - **Shared code:** `src/Salon.Engine/WebSearcher.cs` now has an internal `SearchService` holding the handler settings, key check, capped read, size cap and time limit. What `WebSearcher` sends and answers is unchanged. The reader also reuses `WebSearchResponse`. - **Tests:** they are in `tests/Salon.Engine.Tests/SearchUsageReaderTests.cs`.  All three files are on the plan's list for the step.  **One test beyond the ones you asked me to copy:** it runs the real HTTP transport against a throwaway server on this machine (`127.0.0.1`), with the fake key. It checks that the request is a `GET` with the bearer token and that a 302 redirect is not followed. A fake transport can't show either of those. Nothing goes to Tavily. If "no test sends a real request" was meant to rule this out too, delete the last test in the file.  **Not verified:** nothing has called `https://api.tavily.com/usage`, so the shape of the answer comes only from Tavily's documentation as the plan quotes it. I did not run the process-tier tests, because nothing here starts git, salon or a server. | 80086 | c230b60b |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-6 (high) | passed: - follow-up: SearchUsage's summary omits a figure sent as null   `src/Salon.Engine/SearchUsageReader.cs`, summary of `SearchUsage`: "A figure that is null was not in the answer". The reader also gives null for the five figures other than `key.limit` where Tavily sent null, as the task settled and `A_figure_left_out_or_null_stays_absent_and_the_others_are_read` tests. The behaviour is right; only the sentence is narrower than it. "was left out of the answer or sent as null" would be exact. SAL-PL-84d, which reads this type, could mend it if its scope allows. - unverified: The shape of Tavily's real /usage answer   No request has gone to `https://api.tavily.com/usage`, by design of the step. The names `key` and `account` and the six fields match the plan's quotes of Tavily's documentation. If Tavily sends a figure as a string, the whole answer is refused, as the task asks. SAL-PL-84f is the first comparison with real figures. | 96726 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `730A1CF2235505E6`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 10,802 tests passed

## Tool calls

- implement attempt 1: `read_file` 4, `search_files` 7, `build` 2, `test` 3, `plan_step` 1
- review attempt 1: `read_file` 4, `test` 1, `search_files` 2

## Friction

- review finding: review attempt 1: passed with findings: "- follow-up: SearchUsage's summary omits a figure sent as null   `src/Salon.Engine/SearchUsageReader.cs`, summary of `SearchUsage`: "A figure that is null was not in the answer". The reader also gives null for the five figures other than `key.limit` where Tavily sent null, as the task settled and `A_figure_left_out_or_null_stays_absent_and_the_others_are_read` tests. The behaviour is right; only the sentence is narrower than it. "was left out of the answer or sent as null" would be exact. SAL-PL-84d, which reads this type, could mend it if its scope allows. - unverified: The shape of Tavily's real /usage answer   No request has gone to `https://api.tavily.com/usage`, by design of the step. The names `key` and `account` and the six fields match the plan's quotes of Tavily's documentation. If Tavily sends a figure as a string, the whole answer is refused, as the task asks. SAL-PL-84f is the first comparison with real figures."

## Files reported changed

- `src/Salon.Engine/SearchUsageReader.cs`
- `src/Salon.Engine/WebSearcher.cs`
- `tests/Salon.Engine.Tests/SearchUsageReaderTests.cs`
