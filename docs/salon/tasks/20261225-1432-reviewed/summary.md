---
task: 20261225-1432-reviewed
address: SAL-TK-874
workflow: reviewed
steps: SAL-PL-78j
stopped: reviewed
started: 2026-12-25T03:32:19Z
ended: 2026-12-25T03:42:54Z
branch: sal/tk-874
base: 184ba2d8f63fea10b721b1201ae27b9f6b3b2d90
tokens: 343891
by-model: claude-opus-5-6=86973, claude-sonnet-5-6=169945
budget: 0
---

# Task 20261225-1432-reviewed

## Task

> SAL-PL-78h is merged: the whole text of each `search` and `fetch` is kept in the task's folder. This task lets the reviewer of such a step read it. `read_log` is the pattern to follow. Where to start, and why (a start, no limit on where to look):
>
> **Offering the tool**
> - `src/Salon.Core/Rights.cs`: `ToolsOf`, with `ReadLogTool` as a tool that no right grants; `HeldBy`, the granted rights of an author step.
> - The callers of `ToolsOf` in `src/`: the constructor of `src/Salon.Engine/StepTools.cs`, `Offered` in `src/Salon.Core/ToolAccount.cs`, and `src/Salon.Eval/PreparedProbe.cs`. Many tests call it too, so an optional parameter keeps them building.
> - `src/Salon.Engine/Driver.cs`: `RunOnProviderAsync` has the workflow and calls `_tools.For(...)`; `StepToolsFactory.For` in `src/Salon.Engine/Factories.cs` hands values on. `StepTools` knows only its own step, so it must be told which verified steps held a web right.
> - `ToolAccount.cs`: the list `conditions` says why a tool is offered. `tests/Salon.Engine.Tests/StepToolAccountTests.cs` covers it.
> - `src/Salon.Eval/ProbeTools.cs`: `Reading`.
>
> **Reading**
> - `src/Salon.Engine/StepTools.cs`: `KeepSource` writes `sources/<step id>-<call>.txt`, with lines such as `Query:`, `URL:`, `Final URL:` and `Time:` above the text. `ReadLog` shows the refusals, the part number and a log record that says only which part was given.
> - `src/Salon.Core/CitedLogs.cs`: `Part` and `PartLimit` cut a long text into marked parts of at most 20,000 characters.
> - `src/Salon.Engine/WebFetcher.cs`: `UntrustedTag`, and `Wrap`, which keeps a text from closing the mark.
> - `src/Salon.Tools.Mcp/McpToolServer.cs`: the method `ReadLog`.
>
> **Telling the reviewer**
> - `src/Salon.Core/PromptBuilder.cs`: the section "Logs the task cites", and the call to `Tools(...)` after it, whose list names the tools that have a section of their own.
> - `docs/salon/manual/server.md`, "Rights". `docs/salon/manual/evals.md`, the list that names `fetch`, `search` and `read_log`.
>
> **Settled**
> - Whether a verified step holds a web right is read from its grant in the workflow, not from what `salon.json` offers now. Files kept before the offer was withdrawn can then still be checked.
> - A verifier whose `verifies` is empty is not offered the tool, though other code reads an empty list as every author.
> - A step's id may hold hyphens and digits. Files of the steps `write` and `write-2` both begin with `write-`, so match the whole id and take the number after the last hyphen. Test this.
> - The reviewer picks a file from the list and never gives a path. A name that is not in the list, one with `..` or a separator included, is refused and nothing is read.
> - The files of every attempt of a verified step are listed, each with its query or URL and its time, so that the reviewer can choose.
> - Every answer is marked as untrusted by itself: each page of a file, not only the first and the last, and the list, since queries and URLs come from the agent or the web. Nothing inside may close the mark.
> - No kept file is an ordinary state: say so in the answer and do not fail.
> - The log records which file and page were given, not the text.
> - The tool is offered to no author. The verifier's `Rights` and `HeldBy` stay empty.
> - A refused or failed call, and a search that found nothing, leave no file. The template says so: that such a call was made cannot be judged from the kept text, and its missing file alone is no reason to report a claim. A claim about what a page says still needs a kept source.
>
> **Tests**: `Make(...)` of `tests/Salon.Engine.Tests/KeptSourcesTests.cs` builds a `StepTools` with a `taskId` whose calls write the files. Give a second one a verifying step on the same repository and task.
>
> Done when the solution builds, the tests pass, and each failure the step names has a test that catches it.
>
> The step's line, as the user approved it: **Reviewer reads the kept sources.** Add a tool `read_sources` for a verifier whose `verifies` names a step holding `search` or `web-read`. `read_sources` lists the files that SAL-PL-78h writes for the verified steps and returns one file a page at a time, marked as untrusted. `read_sources` reads files on the machine and sends nothing out, so the verifier holds no right. `Rights.ToolsOf` takes one step, so each caller of `Rights.ToolsOf` says whether a verified step holds a web right. A new template `src/Salon.Core/Texts/web-sources-review.md` tells the verifier to check each claim from the web against the kept text and to report a claim that no kept source bears out. The "Rights" section of `docs/salon/manual/server.md` says that a reviewer of a step with a web right is given `read_sources` and still holds no right, and `docs/salon/manual/evals.md` lists `read_sources` with the tools that only read. Tests catch a verifier of ungranted steps offered `read_sources`, a verifier reading the sources of a step outside its `verifies`, and kept text returned without the untrusted mark.
>
> This is step SAL-PL-78j of the plan in docs/salon/plans/SAL-PL-78-web-search-for-steps.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-6 (high) | passed: `SAL-PL-78j` is built and ticked. A reviewer whose `verifies` names a step granted `web-read` or `search` now gets `read_sources`, and still holds no right.  **What it does** - With no file, it lists the kept files of the verified steps from every attempt, each with its query or URL and its time. With a name from that list, it returns that file a part at a time. - A name that isn't on the list, including any path, is refused. - The list and every part are marked as untrusted, and nothing inside them can close the mark. - With nothing kept, the answer says so and does not fail. - The task's log records which file and part were given, not the text. - The grant is read from the workflow, so files can still be checked after `salon.json` withdraws the offer. Authors and reviewers with an empty `verifies` don't get the tool.  The new `web-sources-review.md` also says that `search` returns only titles and URLs, so a claim about what a page says needs a kept `fetch` of that page. That is narrower than the task's "still needs a kept source". `salon explain` now shows a "kept sources" condition alongside the others. The "Rights" section of `server.md` and the list in `evals.md` are updated.  **Files changed that the plan doesn't list** - `src/Salon.Core/CitedLogs.cs`: I moved its cutting of long text into `Pieces`, so `read_log` and `read_sources` share it. - `tests/Salon.Tools.Mcp.Tests/ServerTests.cs`: added `read_sources` to the list of every tool. - `tests/Salon.Engine.Tests/KeptSourcesTests.cs`: its setup is now shared with the new tests and takes a step id. - `tests/Salon.Engine.Tests/StepToolAccountTests.cs`: now checks that the reviewer is offered the tool and told about it.  **Checks** - The build passes. - The first-tier `Salon.Core.Tests` and `Salon.Eval.Tests` pass, as do the Engine, UI and Host tests I selected. - `Salon.Tools.Mcp.Tests` passes with the tier filter off.  **Not verified:** no real model has used the tool, so I don't know how well a reviewer follows the new instructions. | 169945 | cdc0ea75 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-6 (high) | passed: - unverified: No model has used read_sources on a web claim   The tests call StepTools directly, and ServerTests checks only that the server lists read_sources by name. I read the mapping of `file` and `part` in McpToolServer.ReadSources and it matches what StepTools.ReadSources takes, but no test or run sends a call with those arguments through the server. Whether a reviewer follows web-sources-review.md and reports a claim that no kept source bears out is also untried. The gate SAL-PL-78k is where both would show. | 173946 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `1734C45C2D936A94`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 10,716 tests passed

## Tool calls

- implement attempt 1: `read_file` 27, `search_files` 15, `list_files` 1, `build` 1, `test` 3, `plan_step` 1, 1 refused
- review attempt 1: `read_file` 10, `search_files` 11, `test` 1

## Friction

- refused: implement attempt 1: `edit_file` refused once: "Give text that occurs exactly once in this file."
- review finding: review attempt 1: passed with findings: "- unverified: No model has used read_sources on a web claim   The tests call StepTools directly, and ServerTests checks only that the server lists read_sources by name. I read the mapping of `file` and `part` in McpToolServer.ReadSources and it matches what StepTools.ReadSources takes, but no test or run sends a call with those arguments through the server. Whether a reviewer follows web-sources-review.md and reports a claim that no kept source bears out is also untried. The gate SAL-PL-78k is where both would show."

## Files reported changed

- `docs/salon/manual/evals.md`
- `docs/salon/manual/server.md`
- `src/Salon.Core/CitedLogs.cs`
- `src/Salon.Core/PromptBuilder.cs`
- `src/Salon.Core/Rights.cs`
- `src/Salon.Core/Texts/web-sources-review.md`
- `src/Salon.Core/ToolAccount.cs`
- `src/Salon.Engine/Driver.cs`
- `src/Salon.Engine/Factories.cs`
- `src/Salon.Engine/StepTools.cs`
- `src/Salon.Eval/PreparedProbe.cs`
- `src/Salon.Eval/ProbeTools.cs`
- `src/Salon.Tools.Mcp/McpToolServer.cs`
- `tests/Salon.Engine.Tests/KeptSourcesTests.cs`
- `tests/Salon.Engine.Tests/ReadSourcesTests.cs`
- `tests/Salon.Engine.Tests/StepToolAccountTests.cs`
- `tests/Salon.Tools.Mcp.Tests/ServerTests.cs`
