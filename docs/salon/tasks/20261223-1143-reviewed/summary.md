---
task: 20261223-1143-reviewed
address: SAL-TK-717
workflow: reviewed
steps: SAL-PL-61b
stopped: reviewed
started: 2026-12-23T00:43:37Z
ended: 2026-12-23T00:59:34Z
branch: sal/tk-717
base: 23d4f14bcc12f619426c1fc7aec848ff4eacd4f7
tokens: 298731
by-model: claude-opus-5-5=83012, claude-sonnet-5-5=132707
budget: 0
---

# Task 20261223-1143-reviewed

## Task

> Add two pure pieces to `src/Salon.Core`, with first-tier tests in `tests/Salon.Core.Tests/`:
> - `ReadPassage`: turns a logged `read_file` selection into a path and a line range, "whole", or "unknown". Step SAL-PL-61e will reuse it for the compression note.
> - `CompressionMeasure`: counts compression, rereading and brief coverage over a task's events and its brief text. Step SAL-PL-61c will print its output from a `salon measure` command.
>
> This step adds no command, changes no manual page, and changes nothing in `src/Salon.Engine`.
>
> **What the log holds.** Read these to confirm. They are where to start, not a limit on where to look.
> - `src/Salon.Engine/StepTools.cs`, `CallAsync`, about lines 316–331. A successful file read appends `ToolCallStarted { Tool, Select = Shown(select) }`. Then it appends `ToolCallFinished { Call = <that start's sequence number> }` with the summary `Gave N characters.`, or `Gave a picture.` for a picture.
>   - A refused read does not log `ToolCallStarted` at all: it goes through `Refuse` and is logged as `ToolCallRefused`.
>   - `Shown` (about line 894) cuts each argument to `ToolCommands.LongestName` characters, so an `after` anchor in the log may be cut short.
> - `src/Salon.Engine/StepFiles.Read.cs`, `ReadFile`, about lines 34–44: the selection forms that are accepted:
>   - `[path, part]`
>   - `[path, "whole", part]`
>   - `[path, "line", first, lines]`
>   - `[path, "after", anchor, count]`
>   - `[path, "offset", start, count]`
>   - `ToolCommands.ReadFile` is `"read_file"` (`src/Salon.Core/ToolCommands.cs:108`).
> - `src/Salon.Core/Events.cs`:
>   - `StepStarted` has `BuildVersion`, about line 344.
>   - `FileChanged`, `ToolCallStarted` and `ToolCallFinished` are at about 366–445. `ToolCallFinished.Call` is the start's sequence number.
>   - `SessionCompressed` is at about 936.
> - `src/Salon.Core/StepSelection.cs` and `StepExplanation.cs`: how `salon explain` picks a step's attempt and reads its records. Use them to pick the first implement attempt, and extend them in `src/Salon.Core` where needed, so that `salon explain` and the later `salon measure` share them. Find there, or in `TaskView.cs`, how a task's workflow, description and plan step line are kept in its log.
>
> **ReadPassage**
> - `line first lines` gives that line range.
> - A part, or `whole` with a part, gives "whole". The plan decides that a part counts as a whole-file read.
> - `after` and `offset` give "unknown", unless you find the log holds enough to work out the lines. The log holds no file text.
> - A partial range must never become "whole".
>
> **CompressionMeasure: settled.** The plan's sections "How the comparison is counted", "Observation periods" and "Which build ran" in `docs/salon/plans/SAL-PL-61-compression-note-and-brief-rule.md` give the definitions. Follow them exactly. In short:
> - **Sample:** the first implement attempt of each `reviewed` task. Count repeated starts of attempt 1 once. Show unfinished attempts apart.
> - **Builds:** group by `StepStarted.BuildVersion`. Show missing, unidentifiable and mixed-build attempts apart, and leave them out of comparisons.
> - **Compressed:** the attempt has a `SessionCompressed`.
> - **Read files:** distinct paths from successful textual `read_file` results, matched to their start by `Call`.
> - **Whole-file share:** whole-file characters over all textual file characters, summing before dividing. Report both totals and characters per attempt. Leave out refusals, pictures and handover text.
> - **Rereading:** only reads after the first compression count, against the set of paths read before it. An attempt with no compression has no rereading share.
> - **Changed files:** distinct `FileChanged` paths.
> - **Named in the brief:** the path from the repository root, with forward slashes, appears as text in the task's description or its plan step's line. A bare file name does not count.
> - **Size bands** by number of changed files: none, 1–2, 3–5, 6 or more. Flag a band with fewer than 20 attempts as weak evidence.
> - **Missing sizes:** read the size from `Gave N characters.`. Where a read has no such summary, count it in reads, keep it out of the character ratios, report that attempt as missing evidence, and report the incomplete sample apart.
> - **Overview consumption:** report it as unrecorded. Overviews have not landed.
>
> Write nothing to disk and take no provider.
>
> **Tests to copy:** the synthetic-event style of `tests/Salon.Core.Tests/TaskViewTests.cs` (about line 31) and `FrictionTests.cs` (the `Squeezed` helper, about line 46). The tests must catch:
> - a read counted twice
> - a file named in the brief only by its file name counted as named
> - an attempt with no compression counted in the rereading share
> - a partial range turned into "whole".
>
> Also test unequal read sizes, so a mean of ratios would fail; repeated starts of attempt 1; and a read with no size summary.
>
> **Done when:** `dotnet build` and the first tier pass. Your account says whether every successful `read_file` path writes `Gave N characters.`. This answers the plan's open question "What a result's size is in the log".
>
> The step's line, as the user approved it: **Measure compression in Core.** `src/Salon.Core` defines `ReadPassage`, which turns the selection of a `read_file` call (a part, `line` and `lines`, an `after` anchor, or an `offset` and `count`) into a path and a line range, or "whole", or "unknown" where the range cannot be worked out. `SAL-PL-61e` uses `ReadPassage` too. Core also defines a pure `CompressionMeasure` over a task's events and its brief text: the sample under "How the comparison is counted", the number compressed, whole-file reads, the share of read characters (or a separate count in calls where the log has no size) from files already read before the compression, brief coverage of read and of changed files, and these split by compressed and not compressed and by size band. `CompressionMeasure` names missing evidence by attempt. Read legacy sizes from "Gave N characters." Keep missing sizes out of character ratios and report the incomplete sample separately. Test unequal read sizes, repeated starts and missing evidence. Tests, with synthetic events, catch a read counted twice, a file named in the brief only by its file name counted as named, an attempt with no compression counted in the rereading share, and a partial range turned into a whole file.
>
> This is step SAL-PL-61b of the plan in docs/salon/plans/SAL-PL-61-compression-note-and-brief-rule.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: I added `ReadPassage` and `CompressionMeasure` to `src/Salon.Core`, with tests in `tests/Salon.Core.Tests/CompressionMeasureTests.cs`. `dotnet build` passes, and I ran the new tests and `ArchitectureTests`, which pass. I did not run the full first tier; the workflow's check does that. I ticked `SAL-PL-61b`. I added no command, changed no manual page, and changed nothing in `src/Salon.Engine`. I added no packages or project references.  **Plan's open question, "What a result's size is in the log":** yes. Every successful `read_file` writes the summary in one place, `StepTools.cs:316-331`. It is `Gave N characters.`, or `Gave a picture.` for a picture. A refused read writes a `ToolCallRefused` and no start.  A start with no finish, or a summary in some other form, is counted as a read with no size. It stays out of the character figures and its attempt is listed as missing evidence. The same applies to logs from before the summary existed.  **`ReadPassage`** (`ReadPassage.cs`): - `[path, part]` and `[path, "whole", part]` give "whole". - `[path, "line", first, lines]` gives `Lines(first..first+lines-1)`. - An `after` anchor, an `offset`, or any malformed selection gives "unknown". The log holds no file text, so no line range can be worked out for them. - A partial range is never "whole". - `ReadPassage.Normal` turns backslashes into forward slashes and drops a leading `./`.  **`CompressionMeasure`** (`CompressionMeasure.cs`): - **Sample:** `CompressionMeasure.Of` takes `MeasuredTask(SavedTask, brief)` values. It picks the first implement attempt of each `reviewed` task through `StepSelection.Select(task, "implement", 1, …)`, so `salon explain` and the later `salon measure` share it. Repeated starts of attempt 1 count once. - **Split:** `CompressionReport` has `Unfinished`, `Excluded` (missing, unidentifiable or mixed builds), `Comparable`, `Incomplete`, `ByBuild` and `Combined(builds)`. `CompressionMeasure.Split` gives all, compressed, not compressed and each size band, as `CompressionFigures`. `CompressionFigures.Weak` flags fewer than 20 attempts. - **Figures:** whole-file share is summed before dividing, and characters per attempt are reported. Rereading counts only reads after the first compression of paths read before it; an attempt with no compression has none. Reads with no size also have separate counts in calls. Overview consumption is the constant `"unrecorded"`. - **Brief coverage:** a file is named only where its full path appears in the brief text, so a bare file name does not count. - **Unidentifiable build:** I defined it as a recorded build that holds whitespace or a control character. - **Character ratios:** they leave out only the unsized reads, not whole attempts. `CharsPerAttempt` uses only attempts where every size is known.  **Tests:** they catch each of the four failures you named: a read counted twice, a bare file name counted as named, an attempt with no compression counted in the rereading share, and a partial range turned into "whole". They also cover unequal read sizes (a mean of ratios would fail), repeated starts of attempt 1, and a read with no size. Further tests cover pictures, other workflows, unfinished attempts, build states, and build and size-band splits.  **Left for later steps:** - The log does not keep a plan step's line, only its address. `MeasuredTask.Of(task, params planStepLines)` takes the line as text, so `SAL-PL-61c` has to read it from the plan document. - The log cuts each selection argument at 200 characters (`Shown` in `StepTools.cs`). A longer path would be cut short and could fail to match a brief; I did not handle this. | 104613 | 2496eef6 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | failed: - to fix: The log does keep the plan step's line   The doc comment on `MeasuredTask.Brief` (`src/Salon.Core/CompressionMeasure.cs:6`) says "The log keeps the first and the step's address only, so the caller gives the line". The account repeats it and tells SAL-PL-61c to read the line from the plan document. That is not true. A plan step's task gets its description from `OwnerNews.cs:151`, `Owner.Briefed(brief, step.Text, step.Description, …)` (`src/Salon.Core/Owner.cs:145`). That text holds "The step's line, as the user approved it: <line>". An unbriefed step's description begins with the line (see the `description` param there). This task's own description shows it. So `TaskStarted.Description` already holds the line, which is what the plan means by "as the log keeps them". Reading the line from the plan document instead would pick up later edits, such as ticks, `by` marks and splits, and would add the line twice. Fix: drop `planStepLines` from `MeasuredTask.Of`, or make the brief the description alone. Correct the comment to say the description holds the step's line, and pass this on to SAL-PL-61c in the account. The task asked the author to find out how the line is kept in the log, and this is the answer it got wrong. - follow-up: Brief match is an unbounded substring   `Named` (`CompressionMeasure.cs`, `brief.Contains(path)`) counts `src/X/Plan.cs` as named when the brief says only `src/X/Plan.csproj`. It counts a root file `a.cs` as named inside `src/a.cs`. A check that the path starts and ends at a boundary (not after `/` or a name character, and not followed by one) would follow the definition more closely. This is rare, so it need not block. - follow-up: Paths cut by Shown are not marked   `StepTools.Shown` cuts each logged argument to `ToolCommands.LongestName` characters. A long path is then logged cut short: it counts as a distinct read file that matches no brief and no `FileChanged` path. The account says so. SAL-PL-61c could report such reads as missing evidence. | 96242 |  |
| implement | 2 | claude-sonnet-5-5 | passed: I added `ReadPassage` and `CompressionMeasure` to `src/Salon.Core`, with first-tier tests in `tests/Salon.Core.Tests/CompressionMeasureTests.cs`. The new tests and `ArchitectureTests` pass, and `dotnet build` passed on the first attempt. I did not re-run the build after this attempt's edits, and I did not run the full first tier. I ticked `SAL-PL-61b` last attempt. I added no command, changed no manual page, changed nothing in `src/Salon.Engine`, and added no packages or project references.  **This attempt's fixes, from the review:** - **The brief:** the task's logged `TaskStarted.Description` already holds the plan step's line. A step's task gets it through `OwnerNews`/`Owner.Briefed` as "The step's line, as the user approved it: …". Last attempt's account said the log keeps only the step's address; that was wrong. `MeasuredTask.Of(task)` now takes no extra lines, and the doc comment says the description holds the line. **SAL-PL-61c** should build the brief from the log with `MeasuredTask.Of`, and should not read the line from the plan document. The document would add later edits such as ticks and splits, and would repeat the line. - **Named paths:** a path now counts as named only at path boundaries. `src/X/Plan.cs` is not named by `src/X/Plan.csproj`, and `a.cs` is not named inside `src/a.cs`. A new test covers both.  **Plan's open question, "What a result's size is in the log":** every successful `read_file` writes the summary in one place, `StepTools.cs:316-331`. It is `Gave N characters.`, or `Gave a picture.` for a picture. A refused read writes a `ToolCallRefused` and no start. A start with no finish, or a summary in some other form, counts as a read with no size. That covers older logs from before the summary existed.  **`ReadPassage`** (`ReadPassage.cs`): - `[path, part]` and `[path, "whole", part]` give "whole". - `[path, "line", first, lines]` gives `Lines(first..first+lines-1)`. - An `after` anchor, an `offset`, or any malformed selection gives "unknown", because the log holds no file text. - A partial range is never "whole". - `ReadPassage.Normal` turns backslashes into forward slashes and drops a leading `./`.  **`CompressionMeasure`** (`CompressionMeasure.cs`): - **Sample:** it takes the first implement attempt of each `reviewed` task through `StepSelection.Select`, the same as `salon explain`. Repeated starts of attempt 1 count once. - **Report:** `CompressionReport` has `Unfinished`, `Excluded` (missing, unidentifiable or mixed builds), `Comparable`, `Incomplete`, `ByBuild` and `Combined(builds)`. `CompressionMeasure.Split` gives all, compressed, not compressed and each size band, as `CompressionFigures`. `Weak` flags fewer than 20 attempts. - **Whole-file share:** it is summed before dividing, and characters per attempt are reported. Reads with no size have their own counts in calls. - **Rereading:** it counts only reads after the first compression of paths read before it. An attempt with no compression has none. - **Overview consumption:** it is the constant `"unrecorded"`. - **Unidentifiable build:** I defined it as a recorded build that holds whitespace or a control character. - **Character ratios:** they leave out only the unsized reads, not whole attempts. `CharsPerAttempt` uses only attempts where every size is known.  **Tests:** they catch a read counted twice, a bare file name counted as named, an attempt with no compression counted in the rereading share, and a partial range turned into "whole". They also cover unequal read sizes (a mean of ratios would fail), repeated starts of attempt 1, and a read with no size. Further tests cover pictures, other workflows, unfinished attempts, build states, and build and size-band splits.  **Left for later:** `StepTools.Shown` cuts each logged argument at `ToolCommands.LongestName` characters. A path cut short counts as a distinct read file that matches no brief and no changed file. I did not handle it, and SAL-PL-61c could report such reads as missing evidence. | 28094 | 3182df78 |
| check | 2 | driver | passed: checks passed | 0 |  |
| review | 2 | claude-opus-5-5 | passed: - follow-up: Paths cut by Shown are not marked   `StepTools.Shown` cuts each logged argument to `ToolCommands.LongestName` characters. A long path is logged cut short, so it counts as a distinct read file that matches no brief and no `FileChanged` path. The account says so. SAL-PL-61c could report such reads as missing evidence. - follow-up: Path boundary lets '.' come before a path   `PathChar` in `CompressionMeasure.cs` does not count '.' as part of a path, so it works for a full stop after a path. But it also lets `x.src/a.cs` count as naming `src/a.cs`. This is rare and need not block. | 69782 |  |

## Texts that judged

- review attempt 2: role `32AC211DC710CBE4`, templates `684F351A3AC4913C`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 9,866 tests passed
- check attempt 2: `build` exited 0: passed
- check attempt 2: `test` exited 0: 9,867 tests passed

## Tool calls

- implement attempt 1: `read_file` 8, `search_files` 9, `build` 1, `test` 1, `plan_step` 1, 3 refused
- review attempt 1: `read_file` 5, `search_files` 5, `test` 1, 1 refused
- implement attempt 2: `search_files` 4, `read_file` 1, `test` 2
- review attempt 2: `read_file` 2, `search_files` 2, `test` 1

## Loops

- review back to implement, iteration 1

## Friction

- refused: implement attempt 1: `search_files` refused 3 times: "Give up to 16 terms, before and after from 0 to 20, a positive limit and up to 200 characters for include."
- refused: review attempt 1: `read_file` refused once: "Choose part (optionally whole), line with lines, or after or offset with count."
- review finding: review attempt 2: passed with findings: "- follow-up: Paths cut by Shown are not marked   `StepTools.Shown` cuts each logged argument to `ToolCommands.LongestName` characters. A long path is logged cut short, so it counts as a distinct read file that matches no brief and no `FileChanged` path. The account says so. SAL-PL-61c could report such reads as missing evidence. - follow-up: Path boundary lets '.' come before a path   `PathChar` in `CompressionMeasure.cs` does not count '.' as part of a path, so it works for a full stop after a path. But it also lets `x.src/a.cs` count as naming `src/a.cs`. This is rare and need not block."

## Files reported changed

- `src/Salon.Core/CompressionMeasure.cs`
- `src/Salon.Core/ReadPassage.cs`
- `tests/Salon.Core.Tests/CompressionMeasureTests.cs`
