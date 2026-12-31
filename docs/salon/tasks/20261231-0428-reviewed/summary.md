---
task: 20261231-0428-reviewed
address: SAL-TK-1182
workflow: reviewed
steps: SAL-PL-102g
stopped: reviewed
started: 2026-12-30T17:28:42Z
ended: 2026-12-30T18:09:35Z
branch: sal/tk-1182
base: b1267c699e7a84431c99e120d742c4dc00809592
tokens: 927762
by-model: claude-opus-5-6=241966, claude-sonnet-5-6=443830
budget: 0
---

# Task 20261231-0428-reviewed

## Task

> A task that waits at its approve step already shows a summary (`ApprovalSummaryView`). For a planning task, the person wants the plan itself there, formatted, as "a prominent artifact". This step reads that document and draws it in the summary.
>
> Where to start
> - `src/Salon.Engine/Driver.cs`, `PlanDocument(string commit)` (about line 2016): the logic to move. `RecordReplies` calls it and must go on doing so through the moved code.
> - `src/Salon.Engine/TaskArchive.cs`: `FileAt` and `Size` are the pattern for a read at a commit. Only a hash reaches git there (`IsCommit`), and null means it could not be read. `Source` gives the `IRepository`, which has the `PathsChanged` and `FileExistsAt` that the driver uses.
> - `src/Salon.Core/TaskView.cs`, `Build`: a `TaskView` has neither `WritesPlan` nor `RewrittenDocument`, though `TaskState` has both. Carry them over. `WithoutLogs` keeps what it does not name, so the listed, stripped view has them too.
> - `src/Salon.UI/ITaskFeed.cs` and `src/Salon.Host/FolderTaskFeed.cs`: `ChangeSizeAsync` is the pattern for the new method, including the default answer in the interface (many test feeds implement it), `Task.Run` and `Quietly`.
> - `src/Salon.UI/Components/ApprovalSummaryView.razor`: where it is drawn. `OnParametersSetAsync` shows how an answer is asked for once per commit and how a late answer is dropped.
> - `src/Salon.UI/Components/MarkdownText.cs`: `Longest`, and why it exists. Do not raise it.
> - `src/Salon.Core/Plans.cs`: `Checkbox`, `StepLine` and `Fence`, and how `Read` follows an open fence. Use the same reading of fences for the split.
> - `src/Salon.Mock/MockWorld.cs`: `Changes` and `ChangeSizeAsync` show how a scene gives a task its own text and how the feed answers it.
> - `src/Salon.Mock/Scenes.cs`: `Approval` (the scene `approval`) is the scene to copy from; `AnswerNotInPlan` shows a planning task brought to its gate, with `task.Begin("DEM-PL-1")`.
>
> Settled
> - The commit to be approved is `TaskView.WorkHead`. A reply given at the gate is committed into the plan by salon (`QuestionRecorded`), and that moves `WorkHead`, so the document must be asked for again when `WorkHead` changes. Do not read the main checkout, the base commit or the author attempt's commit.
> - A planning task is one with `WritesPlan`. Any other task's summary stays as it is.
> - A task that rewrites several plans shows the lead one, which is what `RewrittenDocument` names.
> - Order in the summary of a planning task: one short line with the reviews' verdicts, the checks and the number of unsettled matters; then the document, with its path and commit; then the parts the summary has today, whole. The short line takes its figures from `ApprovalSummary`, so that it cannot disagree with the parts below.
> - The document stands open and whole: no preview, no `LongText`, no fold, no scroll box of its own.
> - Three states differ on the page: still being read, read, and cannot be read. In the last, the rest of the summary stays.
> - The document is an agent's text. It goes through `MarkdownText` only, never as markup.
> - The split is a pure function with tests of its own. A document no longer than `Longest` is one part. The parts joined give back the document, except for the fence lines named next. Where a stretch between two headings or step lines is still too long, cut it at a blank line outside a fence, or failing that at a line's end. A single fence too long for one part is closed at a line's end and opened again with its own opening line. A single line longer than `Longest` is the one case that may fall back to plain text.
> - A step line may have indented lines beneath it (`Files:`, `Read:`, options). They stay with their step unless the step alone is too long.
>
> Tests
> - Reading: `tests/Salon.Host.Tests/FeedTests.cs` has `Feed`, `Open` and the simulated repository. `tests/Salon.Engine.Tests/RecordedReplyTests.cs` has `AtGateAsync`, which brings a planning task to its gate, and `TakeAsync`, which makes salon commit a reply into the plan. The document read after the reply must hold the reply; that is the wrong-commit test. Cover a rewritten plan too (`tests/Salon.Engine.Tests/PlanRewritingTests.cs`), and a document that cannot be read. The simulation is enough; no new test on real git is needed.
> - Drawing: `tests/Salon.UI.Tests/ApprovalSummaryUiTests.cs`, with its `GateFeed` and `Open`. Assert that a long document has no `p.plain` and that text near its end is drawn as Markdown. Assert that an unreadable document leaves the other parts of the summary.
> - The split: headings and step lines inside a fence are not places to cut; a document just over the limit; `\r\n` line ends.
> - Each new test should fail when the fault it names is put in.
>
> The scene
> - A new named scene, with a planning task at its gate whose document is longer than `MarkdownText.Longest` and has headings, step lines with marks and `Files:` lines, a table and a code fence. Look at its top and at its end, in light and dark, at desktop and phone width. Nothing may make the page scroll sideways.
>
> Documents
> - `docs/salon/styles/layout.md`, "A task's body": the bullet on the Step tab of a gate that waits, and the bullet that states the exception to one tab per thing. That exception speaks of short previews; the plan document is whole, so the text must say so.
> - `docs/salon/manual/page.md`: the passage "A task's body is in tabs", where it describes the summary for approval.
>
> The step's line, as the user approved it: **A planning task shows its plan.** `ITaskFeed` gains a method that gives the path, text and commit of the plan document a planning task wrote, at the commit to be approved. The path is found as `Driver.PlanDocument` finds it (`RewrittenDocument`, or the changed file with the plan's address); move that logic where `FolderTaskFeed` can call it, and answer from `MockWorld` too. The summary draws the whole document with `MarkdownText` as its main reading, after a short line of review, checks and unsettled counts. A document longer than `MarkdownText.Longest` is split before headings and step lines, outside code fences, so that no part falls back to plain text. A document that cannot be read says so, and the rest of the summary stays. `page.md` and `layout.md` say where the document stands. A mock scene holds a planning task at approve; look at the scene in light and dark, at desktop and phone width. Tests cover a planning task and catch a document read from the wrong commit and a long document drawn as plain text.
>
> This is step SAL-PL-102g of the plan in docs/salon/plans/SAL-PL-102-approval-summaries-and-kept-looks.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-6 (high) | passed: A planning task waiting at approve now shows its plan in the summary. A short line gives the reviews, checks and unsettled count. Below it is the whole document from the commit to be approved, drawn as Markdown under its path and commit, then the parts the summary already had. I ticked `SAL-PL-102g` in the plan.  **What changed** - **Reading the plan:** `ITaskFeed` has a new `PlanAsync`. The driver's lookup of the plan document moved into `TaskArchive`, and recording replies uses the same code. - **Long plans:** `Plans.Parts` (in `src/Salon.Core/PlanParts.cs`) splits them so they don't fall back to plain text. - **Mock and documents:** there's a new `plan-approval` scene, and `page.md` and `layout.md` say where the plan appears.  The build passes, and the tests I selected pass. I didn't run the whole suite; that is left to the check step.  In the screenshots, light and dark at desktop and phone width looked right, with no sideways page scroll. Two of the end-of-plan views (desktop dark and phone light) stop just short of the last line.  **Left undone:** nothing in the step.  **Not verified:** I didn't put each fault back into the code to watch its new test fail.  **Worth a follow-up:** plan lines such as `Territory: src/**, tests/**` without backticks can be drawn as bold with the asterisks missing. That would misstate the plan you're approving. I left it because the step says to draw the document only through `MarkdownText`. My report has the details. | 227373 | f0c44a3d |
| check | 1 | driver | failed: check failed: test: 1 test failed: `Salon.Core.Tests.TestTierTests.A_test_with_no_tier_starts_n…` | 0 |  |
| implement | 2 | claude-sonnet-5-6 (high) | passed: A planning task waiting at its approve step now shows its plan in the summary. The work for `SAL-PL-102g` is complete and the step is ticked in the plan.  **What the person sees** - A short line gives the review verdicts, the checks and the number of unsettled matters. - Below it is the whole plan document as it stands at the commit to be approved, drawn as Markdown under its path and commit. - The parts the summary already had follow, unchanged. - If the document cannot be read, the summary says so and keeps the rest.  **What changed** - **Reading the plan:** `ITaskFeed` has a new `PlanAsync`. The driver's lookup of the plan document moved into `TaskArchive`, and recording replies uses the same code. - **Long plans:** `Plans.Parts` (in `src/Salon.Core/PlanParts.cs`) splits them so no part falls back to plain text, except a single line longer than the limit. - **Mock and documents:** there is a new `plan-approval` scene, and `page.md` and `layout.md` say where the plan appears.  **The failed check:** one new test made a `TaskArchive` in a way that the test-tier scan counts as starting a process. It now uses the simulated repository's helper. That test line is the only change this attempt made.  **Verification** - The build passes, and the related tests pass, including the tier scan that failed. The full first tier is left to the `check` step. - I put three faults into the code: reading the author's commit, drawing a long plan unsplit, and ignoring code fences in the split. The matching tests failed each time, and passed once the faults were removed. I did not do this for the unreadable-document or rewritten-plan tests. - The last attempt looked at the scene in light and dark, at desktop and phone width, and saw no sideways page scroll. This attempt looked again at the two views that had stopped short of the plan's end (desktop dark and phone light), and both now show the last line.  **Left undone:** nothing in the step.  **Worth a follow-up:** a plan line such as `Territory: src/**, tests/**` written without backticks would draw as bold text with the asterisks missing. That would misstate the plan being approved. I left it because the step says to draw the document only through `MarkdownText`. | 102048 | 5b5d3bce |
| check | 2 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-6 (high) | failed: - to fix: A plan's Territory line loses its /** when drawn   The approval summary misstates the paths a plan asks to write. `Texts/plan.md` line 11 tells planners to write `Territory: src/**, tests/**` with no backticks, `Plans` rewrites the line in that form, and nearly every plan in `docs/salon/plans` has it. `MarkdownText` reads the `**` of one path and the `**` of the next as a pair of bold marks.      I checked this on the page. In the scene `plan-approval` I started a new task with the description `Territory: src/**, tests/**, docs/salon/manual/**, docs/salon/concepts/**` and opened its Brief tab, which draws the description with the same component. It showed `Territory: src/, tests/, docs/salon/manual/, docs/salon/concepts/`, with parts in bold and every `**` gone. The document in the summary goes through the same `MarkdownText`, so a person approving a plan would read a write scope that the plan does not say.      The author's result names this and leaves it because the step says to draw only through `MarkdownText`. That rule does not stop a mend inside `MarkdownText`, which is in the step's files and already treats `__init__.py` this way (the `dunder` case in `Inlines`). A `**` that belongs to a path should be drawn as the characters it is, also in `src/**/*.cs`, while `**Title.**` after a step's marks stays bold.      The new scene hides the fault, because `LongPlan` in `Scenes.cs` puts backticks round each path of its Territory line. Write that line there as `plan.md` prescribes, add a test that a drawn Territory line of several paths keeps its text, and look at the scene again. - follow-up: No page test that a moved WorkHead reads the plan again   `RecordedReplyTests` shows that the feed gives the newer document after a reply. Nothing tests that `ApprovalSummaryView` asks the feed again when `WorkHead` changes while the summary is open. Read by eye, `OnParametersSetAsync` does this correctly, since `WorkHead` is in `_wanted`. If it were dropped from there, the page would keep showing the plan without the reply and every test would still pass. `GateFeed` in `ApprovalSummaryUiTests` has a settable `Held`; with a settable `Plan` too, one test could cover it. The "Reading…" state has no test either. - follow-up: The rewrite test passes without RewrittenDocument   `The_plan_read_for_approval_of_a_rewrite_is_the_lead_one_…` in `PlanRewritingTests` changes both plans, and `WritesPlan` is the lead's address. By reading, `PlanPath` would therefore find the same file through `PathsChanged` if `RewrittenDocument` were not carried into `TaskView`, or if `rewritten ??` were removed. I did not put the fault in to confirm it. A task that leaves the lead plan unchanged and rewrites only the second would tell the two apart. | 318696 |  |
| implement | 3 | claude-sonnet-5-6 (high) | passed: A planning task waiting at its approve step now shows its plan in the summary, and a `Territory` line in that plan now draws with its paths intact. The work for `SAL-PL-102g` is complete and ticked in the plan.  **What the person sees** - A short line gives the review verdicts, the checks and the number of unsettled matters. - Below it is the whole plan document at the commit to be approved, drawn as Markdown under its path and commit. - The parts the summary already had follow, unchanged. - If the document cannot be read, the summary says so and keeps the rest.  **What changed** - **Reading the plan:** `ITaskFeed` has a new `PlanAsync`. The driver's lookup of the plan document moved into `TaskArchive`, and recording replies uses the same code. - **Long plans:** `Plans.Parts` (in `src/Salon.Core/PlanParts.cs`) splits them so no part falls back to plain text, except a single line longer than the limit. - **Path stars:** this mends what the review found. `MarkdownText` now draws the stars of paths such as `src/**`, `**/*.cs` and `SAL-PL-9-*.md` as written, instead of reading them as bold or italic. It applies everywhere Markdown is drawn, including conversations, and `page.md` says so. - **Mock and documents:** there is a new `plan-approval` scene, with its `Territory` line written as `plan.md` prescribes. `page.md` and `layout.md` say where the plan appears. - **Review follow-ups:** a new page test checks that the plan is read again when the commit to approve moves. The rewritten-plan test now leaves the lead plan unchanged, so it depends on `RewrittenDocument`.  **Limit of the path rule:** it covers paths, not bare name patterns with no `/`, such as `Salon.*.Tests`. Two of those in one paragraph can still draw as italic. In the other direction, bold text that ends directly after a `/`, such as `**src/**`, now shows its asterisks.  **Verification** - The build passes, and the Markdown, summary, plan-splitting, reply, rewrite and feed tests pass. The full first tier is left to the `check` step. - On the scene, the `Territory` line reads correctly in light at desktop width and in dark at phone width. - An earlier attempt looked at the whole scene in light and dark at both widths and saw no sideways page scroll. I did not look at the end of the plan again. - Earlier, I put faults in for the wrong commit, the unsplit long plan and the ignored code fences, and the matching tests failed. I did not do that for the unreadable-document, rewritten-plan or moved-commit tests.  **Left undone:** nothing in the step. | 114409 | 2b472ce2 |
| check | 3 | driver | passed: checks passed | 0 |  |
| review | 2 | claude-opus-5-6 (high) | passed: - follow-up: Emphasis that ends on a path can show its stars   `PathStars` in `src/Salon.UI/Components/MarkdownText.cs` applies wherever Markdown is drawn, and by reading it takes some real closing marks for a path's stars. The author names one case: `**src/**` meant as bold. Two more follow from the rule: an italic sentence whose last word is a path and a full stop, `*See docs/a.md.*`, loses its italic, because the star before the end follows punctuation and the last word holds a `/`; and bold that opens on a rooted path of two parts, `**/usr/bin**`, loses its bold through `GlobTail`. I did not run these cases. The characters all stay on the page and only the emphasis is lost, so nothing is misstated, which is the better way to be wrong for a plan's territory. Agents here nearly always put paths in backticks, which the rule does not touch. A row for each in `Bold_that_is_not_a_paths_stars_stays_bold` would settle whether to narrow the rule. - follow-up: The "Reading…" state of the plan has no test   The step asks that being read, read and cannot be read differ on the page. `ApprovalSummaryUiTests` covers the last two. `GateFeed.PlanAsync` always answers at once, so nothing would fail if `ApprovalSummaryView` said "The plan cannot be read" while the document is still being read. By reading, `_read` handles it correctly. A `GateFeed` whose answer is held by a `TaskCompletionSource` would cover it, and a late answer for an earlier commit too. | 165236 |  |

## Texts that judged

- review attempt 2: role `32AC211DC710CBE4`, templates `8425C62CCAB4854F`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 1: 1 test failed: `Salon.Core.Tests.TestTierTests.A_test_with_no_tier_starts_n…`. It was run twice: Salon.Core.Tests.TestTierTests.A_test_with_no_tier_starts_no_process alone did not pass when run again.
- check attempt 2: `build` exited 0: passed
- check attempt 2: `test` exited 0: 12,951 tests passed
- check attempt 3: `build` exited 0: passed
- check attempt 3: `test` exited 0: 12,961 tests passed

## Tool calls

- implement attempt 1: `read_file` 35, `search_files` 32, `build` 5, `look` 9, `test` 2, `plan_step` 1, 1 refused
- implement attempt 2: `search_files` 11, `read_file` 15, `build` 2, `test` 3, `look` 8
- review attempt 1: `read_file` 28, `build` 1, `search_files` 17, `look` 11, `test` 1
- implement attempt 3: `read_file` 10, `search_files` 10, `build` 3, `test` 5, `look` 4
- review attempt 2: `read_file` 12, `build` 1, `test` 2, `look` 6, `search_files` 4

## Session compressions

- implement attempt 1: 1

## Loops

- check back to implement, iteration 1
- review back to implement, iteration 1

## Friction

- refused: implement attempt 1: `edit_file` refused once: "Cannot create this file. To change an existing file, give the text to replace."
- review finding: review attempt 2: passed with findings: "- follow-up: Emphasis that ends on a path can show its stars   `PathStars` in `src/Salon.UI/Components/MarkdownText.cs` applies wherever Markdown is drawn, and by reading it takes some real closing marks for a path's stars. The author names one case: `**src/**` meant as bold. Two more follow from the rule: an italic sentence whose last word is a path and a full stop, `*See docs/a.md.*`, loses its italic, because the star before the end follows punctuation and the last word holds a `/`; and bold that opens on a rooted path of two parts, `**/usr/bin**`, loses its bold through `GlobTail`. I did not run these cases. The characters all stay on the page and only the emphasis is lost, so nothing is misstated, which is the better way to be wrong for a plan's territory. Agents here nearly always put paths in backticks, which the rule does not touch. A row for each in `Bold_that_is_not_a_paths_stars_stays_bold` would settle whether to narrow the rule. - follow-up: The "Reading…" state of the plan has no test   The step asks that being read, read and cannot be read differ on the page. `ApprovalSummaryUiTests` covers the last two. `GateFeed.PlanAsync` always answers at once, so nothing would fail if `ApprovalSummaryView` said "The plan cannot be read" while the document is still being read. By reading, `_read` handles it correctly. A `GateFeed` whose answer is held by a `TaskCompletionSource` would cover it, and a late answer for an earlier commit too."

## Files reported changed

- `docs/salon/manual/page.md`
- `docs/salon/styles/layout.md`
- `src/Salon.Core/PlanParts.cs`
- `src/Salon.Core/Plans.cs`
- `src/Salon.Core/TaskView.cs`
- `src/Salon.Engine/Driver.cs`
- `src/Salon.Engine/TaskArchive.cs`
- `src/Salon.Host/FolderTaskFeed.cs`
- `src/Salon.Mock/MockWorld.cs`
- `src/Salon.Mock/Scenes.cs`
- `src/Salon.UI/Components/ApprovalSummaryView.razor`
- `src/Salon.UI/Components/MarkdownText.cs`
- `src/Salon.UI/ITaskFeed.cs`
- `src/Salon.UI/wwwroot/salon.css`
- `tests/Salon.Core.Tests/PlanDocumentSplitTests.cs`
- `tests/Salon.Engine.Tests/PlanRewritingTests.cs`
- `tests/Salon.Engine.Tests/RecordedReplyTests.cs`
- `tests/Salon.UI.Tests/ApprovalSummaryUiTests.cs`
- `tests/Salon.UI.Tests/MarkdownTests.cs`
