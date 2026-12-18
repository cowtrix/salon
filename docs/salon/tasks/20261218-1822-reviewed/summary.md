---
task: 20261218-1822-reviewed
address: SAL-TK-560
workflow: reviewed
steps: SAL-PL-49s
stopped: reviewed
started: 2026-12-18T07:22:52Z
ended: 2026-12-18T07:29:06Z
branch: sal/tk-560
base: a88aad185fb4cba086cd3c2e861c947daa44d8d7
tokens: 195783
by-model: claude-opus-5-5=46364, claude-sonnet-5-5=103055
budget: 0
---

# Task 20261218-1822-reviewed

## Task

> Wanted: reports no longer take the `note` finding kind. The person chose this (2026-12-18): "Remove it": "Reports take only `to fix`, `unverified` and `follow-up`; anything else goes in the agent's last message. New `note` findings are refused; old logs still read and draw."
>
> Where
> - `src/Salon.Core/AgentReports.cs`: `Kinds` serves both `Read` (which accepts) and `Result` (which names a logged finding with `Kinds.First(...)`). `Read` must refuse `note`, and its refusal must name `to fix`, `unverified` and `follow-up`. A `note` finding already in a task's log or a conversation's log is still read, still named `note` by `Result`, and still drawn by the page. So do not just delete the entry from `Kinds`, and keep `FindingKind.Note` and the page's drawing of it (`src/Salon.UI/Components/AgentReport.razor`). Where a reviewer sent findings, the Driver builds the step's result from them, so a logged `note` must not break that.
> - Texts that offer the kinds, to offer three only: `src/Salon.Core/Texts/author-report.md`, `src/Salon.Core/Texts/report-message.md`, the reviewer's list in `src/Salon.Core/PromptBuilder.cs` (about line 270), and the `send_report` description in `src/Salon.Tools.Mcp/McpToolServer.cs`. Search for any other text that lists them.
> - What each agent is told of the rest:
>   - an author: anything else goes in the last message;
>   - an agent that reports with a message: anything else goes in the message;
>   - a reviewer: what is none of the three kinds goes in the last message, and the author is not given the last message (where the reviewer sent findings, the step's result is made from the findings only). Add no new place for a reviewer's remarks.
> - `src/Salon.Mock/Scenes.cs`: the made-up reports hold no `note` finding (there are two).
> - `docs/salon/manual/`: update each page that lists the kinds, `workflows.md` among them.
>
> Tests, in `tests/Salon.Core.Tests/`, in the first tier: one that fails if a new `note` finding is accepted, and one that fails if a logged `note` finding breaks a review's result. Do not test the words of the texts.
>
> Follow `docs/salon/styles/language.md` for changed texts.
>
> Done when the above holds, `TextRulesTests` passes and the first test tier passes.
>
> The step's line, as the user approved it: **Reports lose the `note` kind.** `AgentReports.Read` in `src/Salon.Core/AgentReports.cs` refuses a finding of kind `note`, and the refusal names `to fix`, `unverified` and `follow-up`. A `note` finding that a task's log or a conversation's log already holds is still read, is still named `note` by `AgentReports.Result`, and is still drawn by the page. `src/Salon.Core/Texts/author-report.md`, `src/Salon.Core/Texts/report-message.md`, the reviewer's list in `src/Salon.Core/PromptBuilder.cs` and the `send_report` description in `src/Salon.Tools.Mcp/McpToolServer.cs` offer the three kinds only. An author is told that anything else goes in the last message, and an agent that reports with a message is told that anything else goes in the message. A reviewer is told what "The author's choices" says of a reviewer. The made-up reports of `src/Salon.Mock/Scenes.cs` hold no `note` finding. The step updates each page under `docs/salon/manual/` that lists the kinds, `workflows.md` among them. Tests in `tests/Salon.Core.Tests/` catch a new `note` finding being accepted, and a logged `note` finding breaking a review's result. The text rules of `TextRulesTests` pass.
>
> This is step SAL-PL-49s of the plan in docs/salon/plans/SAL-PL-49-design-md-becomes-a-map.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: I've built `SAL-PL-49s`: new `note` findings are now refused, and ones already in a log are still read, named `note` and drawn. The build passes. So do the Core, UI, Eval and selected Engine tests, including the text rules, under the first-tier filter.  **What changed** - **Refusal:** `AgentReports.Read` accepts only `to fix`, `unverified` and `follow-up`, and its refusal names those three. `Kinds` keeps `note`, so `Result` can still name a logged one. - **Texts:** `author-report.md`, `report-message.md`, the reviewer's list in `PromptBuilder.cs` and the `send_report` description offer three kinds. Authors and agents reporting with a message are told where anything else goes. Reviewers are also told that the author is not given their last message. - **Made-up reports:** in `Scenes.cs`, I dropped one `note` finding. I replaced the other ("The checkout moved") with an `unverified` one, so that report still has a finding. - **Manual:** only `workflows.md` listed the kinds, and it is updated. - **Tests:** one refuses a new `note`, and one checks that a logged `note` still comes through in a review's result. The existing page test that draws a `note` finding is unchanged.  I did not run the process-tier tests, because nothing here changes what starts git, salon or a server. I did not look at the changed mock scenes on the page. | 103055 | 697b2541 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | passed: - follow-up: design.md:1398 still lists `note` among the kinds   `docs/salon/design.md` line 1398 still says the kinds are `to fix`, `unverified`, `follow-up` and `note`. The step's line asked only for the manual pages, and `SAL-PL-49n` replaces design.md with the map, so this text goes away with it. If design.md is kept longer than planned, this line needs the same change. - follow-up: Two edited lines in workflows.md are not rewrapped   In `docs/salon/manual/workflows.md`, around lines 377 and 390, the edited sentences run well past the file's wrap width. The other paragraphs there are wrapped at about 100 characters. This is cosmetic. | 92728 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `AFF56FF80E521B3A`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 8,563 tests passed

## Tool calls

- implement attempt 1: `read_file` 13, `search_files` 26, `build` 1, `test` 1, `plan_step` 1
- review attempt 1: `read_file` 4, `search_files` 10

## Friction

- review finding: review attempt 1: passed with findings: "- follow-up: design.md:1398 still lists `note` among the kinds   `docs/salon/design.md` line 1398 still says the kinds are `to fix`, `unverified`, `follow-up` and `note`. The step's line asked only for the manual pages, and `SAL-PL-49n` replaces design.md with the map, so this text goes away with it. If design.md is kept longer than planned, this line needs the same change. - follow-up: Two edited lines in workflows.md are not rewrapped   In `docs/salon/manual/workflows.md`, around lines 377 and 390, the edited sentences run well past the file's wrap width. The other paragraphs there are wrapped at about 100 characters. This is cosmetic."

## Files reported changed

- `docs/salon/manual/workflows.md`
- `src/Salon.Core/AgentReports.cs`
- `src/Salon.Core/PromptBuilder.cs`
- `src/Salon.Core/Texts/author-report.md`
- `src/Salon.Core/Texts/report-message.md`
- `src/Salon.Mock/Scenes.cs`
- `src/Salon.Tools.Mcp/McpToolServer.cs`
- `tests/Salon.Core.Tests/AgentReportsTests.cs`
