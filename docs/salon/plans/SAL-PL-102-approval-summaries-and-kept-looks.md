# Task and plan approvals: a summary to decide by, and kept `look` pictures

A person who opens a task or a plan that waits for approval should see at once what is needed to
decide, and the pictures agents take with `look` should be kept and shown. Both are feedback from the
person, dated 2026-12-28.

Feedback 11, given on SAL-TK-1097 at its `approve` step:

> A Task at approve, on the initial click in, should form a summary of relevant information towards
> that approval. In the case of a planning task, it should show the task in a nice markdown formatted
> format as a prominent artifact here. At gates as well - consider what the user should know in order
> to decide to approve. Consider: being able to attach a screenshot grabbed by `look` to present as an
> acceptance artifact.

Feedback 12, given on a `look` call in the transcript of SAL-TK-1096's review:

> Where a Task does a look, we could present a grid of thumbnails expanding to full modal view of the
> look results. Looks can be kept until the task is accepted.

"Show the task" in feedback 11 is read as the plan document that the planning task wrote.

Territory: `src/Salon.Core/**`, `src/Salon.Engine/**`, `src/Salon.Host/**`, `src/Salon.Cli/**`, `src/Salon.Tools.Mcp/**`, `src/Salon.UI/**`, `src/Salon.Mock/**`, `tests/**`, `docs/salon/manual/**`, `docs/salon/concepts/**`, `docs/salon/styles/layout.md`, `AGENTS.md`

Display title: What an approval shows

Icon: 🖼️

Specialist: friction

## What is there already

- `src/Salon.Engine/PageLooker.cs` writes the pictures of a `look` to `looks` in the attempt's scratch
  folder, named after the call's sequence number. `RunStepAsync` in `src/Salon.Engine/Driver.cs`
  discards the scratch folder when the step ends.
- `Looked` in `src/Salon.Engine/StepTools.cs` writes the call's text, with a `Picture:` line for each
  file, and gives the paths to `StepFiles.RememberPictures`. The recorded `ToolCallFinished` holds no
  list of pictures. `LookMade` in `src/Salon.Core/TaskState.cs` keeps the view and the paths.
- `src/Salon.UI/Components/StepDetail.razor` draws a `look` call as plain text.
- A task at its approve step opens on the Step tab of `TaskDetail.razor`. The tab shows "Waiting on
  you", the time and the check steps. The author's report is in Records, the diff in Change and the
  brief in Brief. `ITaskFeed` has no method that reads a file at a commit, so a plan that a planning
  task wrote can be read only as a diff. `Driver.PlanDocument` already finds the document's path.
- `ITaskFeed.ChangeAsync` gives a task's diff as text, which `TaskArchive.Change` cuts at
  `TaskArchive.ChangeLimit`, 200,000 characters.
- `src/Salon.UI/Components/PlanCommands.razor` shows at a landing the gate's quotations, the owner's
  findings, carried checks, checks left out and check results (SAL-CN-10). The page shows no
  pictures, nothing the reviews of the landed tasks left unsettled, and no diff of the landing. Salon
  does write the diff, to `landing-<gate>.diff` (`PlanLandings.DiffOf`).
- Feedback's pictures are served by `FeedbackPictureAsync`, mapped in
  `src/Salon.Host/HostApp.cs` with `nosniff`, `no-store` and `same-origin` headers.
  `FeedbackRules.PictureType` and `PictureLimit` check type and size. `ReachSignIn` passes a GET of a
  paired device and redirects a device that is not paired.
- `MarkdownText` draws a text longer than 30,000 characters as plain text.
- A task's folder, `docs/salon/tasks/<task id>/`, is in the main checkout. Its `sources/` are not
  committed, and agents may not write under `docs/salon/tasks/**`.

## Decided

The person and the request, 2026-12-28:

- Pictures of a `look` outlive the step, are kept at least until the task is accepted, and are then
  removed. "Looks can be kept until the task is accepted." Pictures are not committed.
- A `look` call in the transcript shows "a grid of thumbnails expanding to full modal view". The large
  view is usable by keyboard and on a phone. Each picture says the path, and the view, size and light
  or dark where recorded.
- A picture that is gone or cannot be read is said to be so and breaks nothing else.
- A task that waits at approve shows first, without another click: what was asked, what was done,
  what the reviewer found, whether the checks passed, what is unsettled, and the size of the change
  with a way to the diff. Pictures chosen to show the result stand in the summary.
- For a planning task the plan document at the commit to be approved is shown as formatted Markdown
  and is "a prominent artifact".
- A plan's gate is reviewed against "what the user should know in order to decide to approve", and
  keeps what SAL-CN-10 already gives.

Earlier decisions of the person, 2026-12-14, kept in SAL-PL-30:

- "a gate which has a 'please read' note presents said information to the user in that one spot"
- **Choice 51 of SAL-TK-360: who gathers what a gate shows.** Option a (the person, 2026-12-14):
  both. The planner names it in the plan, and the owner adds what the work found.

## The author's choices

- **Where pictures are kept.** In `looks/` of the task's folder, with a `.gitignore` holding `*`
  written into `looks/`, so that no repository can commit a picture by accident. The folder is beside
  `sources/`, and no agent may write there.
- **The rule on `tasks/`.** `AGENTS.md` says that only the driver writes under `tasks/`, with
  `record.json` as the one exception, and `docs/salon/manual/architecture.md` says that salon deletes
  nothing of a started task's folder but `record.json`. Removing pictures deletes under `tasks/` from
  the server, so both lines gain an exception for `looks/`. The pictures stay in the task's folder
  because they belong to the repository's task, and salon's data folder holds what belongs to the
  machine.
- **When pictures are copied.** As the `look` call returns, before the call is recorded as finished,
  so a crashed or stopped step keeps them too.
- **Limits.** A picture over 5 MB, or that is not a PNG, is not kept, and the call records why. A task
  keeps at most 200 pictures. Past 200 the oldest picture that no report chose is removed.
- **What "accepted" means.** A task of no plan: approved and merged, or finished with nothing to
  merge. A task of a plan: a landing that holds its merge has landed, since the person sees the gate
  only after the task merged.
- **Declined or given up.** Pictures are removed 7 days after. A given-up task can be retried, and a
  person may want to look again at what was declined. The same holds for the tasks of a plan that was
  declined, or whose work a rejected gate set back.
- **Who picks.** The author and the reviewer, through an optional `show` of `send_report`: at most 4
  pictures of their own attempt, each with a short caption. The page never chooses for them and never
  presents every picture as proof. Each chosen picture says the step and attempt that took and chose
  it, the commit, and that it is an agent's picture and not a check. A picture whose attempt's commit
  is not the commit to be approved says that the work has changed since.
- **No model for the summary.** The summary is worked out from what the logs record.
- **Where the summary stands.** In the Step tab of the step that waits, which a fresh selection
  already opens. "Each thing is in one tab" in `docs/salon/styles/layout.md` gets one stated exception:
  the summary repeats short previews of the brief, the report and the pictures, each leading to the
  whole thing in its own tab.
- **The plan document is drawn whole**, not as the preview of SAL-PL-46, because the person asked for
  it to be prominent. It is drawn in sections so that a long document stays formatted.
- **Serving.** By repository, task and picture name, never by path. Only a name the task's log records
  as kept is served. A paired phone reads the pictures as it reads the rest of the page.
- **Order against other plans.** Keeping and removing pictures wait on nothing: what they change in
  `StepTools`, `Driver` and `Events` is not what the open steps of other plans change. The first step
  that draws waits for the landings of SAL-PL-96 (`SAL-PL-96g`), SAL-PL-98 (`SAL-PL-98h`) and
  SAL-PL-99 (`SAL-PL-99d`), which change `StepDetail`, `TaskDetail`, the views of attempts,
  `PlanCommands` and `layout.md`, and every later step follows it. No step waits for SAL-PL-85,
  SAL-PL-86, SAL-PL-100 or SAL-PL-101: they share folders with this plan but not behaviour, and several
  of their steps wait on the person.
- **The command line** shows no pictures and no summary. The feedback is about the page.

## Open

Nothing waits on the person. Whether 200 pictures a task and 7 days are right is judged from use, and
no step waits on the answer.

## Steps

- [x] [[a]] {by SAL-TK-1116; large} **Keep the pictures of a look.** As `look` returns in `src/Salon.Engine/StepTools.cs`, a new store in `src/Salon.Engine` copies each picture of `LookedPage.Files` into `looks/` of the task's folder under the name `PageLooker` gave, and writes `looks/.gitignore` holding `*`. A picture is kept only where it is at most `FeedbackRules.PictureLimit` and `FeedbackRules.PictureType` calls it a PNG. `ToolCallFinished` gains an optional list of pictures: name, page path, view, width, height, light or dark, and why one was not kept. A log without the list reads as before. A failed copy never fails the `look` call. A task keeps at most 200 pictures, the oldest removed first. `docs/salon/manual/architecture.md` ("Project state") and the `look` passage of `docs/salon/manual/workflows.md` say what is kept. Tests follow `tests/Salon.Engine.Tests/LookToolTests.cs` with its fake looker and catch: a picture gone once the scratch folder is discarded, a file that is not a PNG kept, and an old log that no longer reads.
  - Files: `src/Salon.Core/Events.cs`, `src/Salon.Core/TaskState.cs`, `src/Salon.Core/TaskView.cs`, `src/Salon.Engine/**`, `tests/**`, `docs/salon/manual/architecture.md`, `docs/salon/manual/workflows.md`
  - Same file: this step adds the keeping of pictures: a new store, what `Looked` does with its files and an optional list on `ToolCallFinished`. The open steps of other plans that list these files change author sessions, holds, pauses, forks, the Archive and icons, test guards and submodule libraries, none of which is what a `look` keeps, so a merge settles neighbouring edits.
- [x] [[b]] {after a; by SAL-TK-1117; large} **Remove pictures once accepted.** A sweep in `src/Salon.Engine` removes the `looks/` folder of each task that is due, by the rules under "The author's choices": a task of no plan when approved and merged or finished with nothing to merge; a task of a plan when the plan's log holds a landed landing whose commit holds the task's merge (the squash commit on the repository's branch does not hold the merge); a declined or given-up task, and a task of a plan declined or set back, 7 days after. The sweep runs after a task ends, after a landing lands, and when `serve` starts and once a day after. A task that waits, escalates, or whose merge is held keeps its pictures. A folder that cannot be removed is tried again and fails nothing. The sweep removes a folder under the task's lock. The invariant of `AGENTS.md` that says "Only the driver writes under `tasks/`" gains the exception that salon's sweep removes a task's `looks/`, under the task's lock. In `docs/salon/manual/architecture.md` ("Project state"), the line saying that salon deletes nothing of a started task's folder apart from `record.json` gains the same exception for `looks/`, and the same document says when pictures go. Tests use a fixed `TimeProvider` and catch: pictures removed before a plan's landing, pictures removed from a task retried inside 7 days, and pictures never removed.
  - Files: `src/Salon.Engine/**`, `src/Salon.Cli/**`, `src/Salon.Host/HostApp.cs`, `tests/**`, `docs/salon/manual/architecture.md`, `AGENTS.md`
  - Same file: this step adds a sweep of its own and the places that start it: a task's end, a landing and the start of `serve`. The open steps of other plans that list these files change other behaviour and remove no kept picture. `SAL-PL-100e` also lists `AGENTS.md`, for the invariant about what a class needs, and this step changes only the invariant about protected paths. A merge settles neighbouring edits.
- [x] [[c]] {after b, SAL-PL-96g, SAL-PL-98h, SAL-PL-99d; by SAL-TK-1130; large} **Thumbnails and a large view.** `HostApp` maps a GET route beside the feedback picture route, by repository, task id and picture name, with the same headers. The route asks a new method, `PictureAsync`, of `ITaskFeed`. `FolderTaskFeed` answers from the engine's picture store, only for a listed repository and a name that the task's log records as kept, and checks type and size again. `MockWorld` answers under `serve --mock`, where `MockApp` already registers `ITaskFeed`, so `src/Salon.Cli` does not change. A new `PictureGrid.razor` in `src/Salon.UI/Components` draws thumbnails as buttons. Pressing a thumbnail opens a `<dialog>` with the large picture, Previous, Next and Close, closed by Escape as well; the caption gives path, view, size and light or dark where recorded, the attempt and the commit. A picture that does not load says so and why where known (removed once accepted, too large to keep), and the other pictures stay. `StepDetail.razor` keeps a `look` call's one collapsed line and draws the grid beneath that line, so the thumbnails show without opening the call. Two lines of `docs/salon/styles/layout.md` change. "A task's body" says that "each call is one collapsed line", and gains that a `look` call also shows its thumbnails beneath its collapsed line. The "Width" rule listing what lies over the page gains the picture dialog. `docs/salon/manual/page.md` says what a `look` call shows, and its rule "Each call is one line that opens on its own" gains the same exception. A mock scene holds `look` calls with `MadeUpPicture` pictures and one picture gone; look at the scene and at `long-conversation` in light and dark, at desktop and phone width. Tests: requests for `events.jsonl`, for a path with `..`, for an unrecorded PNG placed in `looks/` and for an unlisted repository are refused; bUnit covers a gone picture and the keyboard path into the dialog.
  - Files: `src/Salon.Host/**`, `src/Salon.Engine/**`, `src/Salon.UI/**`, `src/Salon.Mock/**`, `tests/**`, `docs/salon/styles/layout.md`, `docs/salon/manual/page.md`
  - Same file: the plans that change the views this step draws in, SAL-PL-96, SAL-PL-98 and SAL-PL-99, have landed by this step's waits. The other open steps that list these files change author sessions, holds, test guards and submodule libraries, and draw nothing under a `look` call, so a merge settles neighbouring edits.
- [x] [[d]] {after c, n; gate} **Land kept and shown pictures.** Judge from the four accounts whether pictures outlive their step, are removed as the plan says, show as thumbnails with a large view, whether only kept pictures can be fetched, and whether a rejected gate sets back all work that had not landed.
  - Read: account of SAL-PL-102a
  - Read: account of SAL-PL-102b
  - Read: account of SAL-PL-102n
  - Read: account of SAL-PL-102c
- [x] [[e]] {after d; by SAL-TK-1166} **Agents choose pictures to show.** `send_report` in `src/Salon.Tools.Mcp/McpToolServer.cs` gains an optional `show`: at most 4 entries of a picture path, as `look` gave the path, and a caption of at most 120 characters. `StepTools` refuses a path that is not a kept picture of the calling attempt, an empty or longer caption, more than 4 entries, and `show` from a step with no `look` right. `ReportSent` records the chosen names and captions, and a later report replaces them. The 200-picture limit spares chosen pictures. `PromptBuilder` asks an author and a reviewer that hold `look` to choose pictures where the work changes what a page shows. `workflows.md` says who chooses and that a chosen picture is no check. Tests catch: another attempt's picture accepted, a chosen picture dropped by the limit, and an old log that no longer reads.
  - Files: `src/Salon.Tools.Mcp/McpToolServer.cs`, `src/Salon.Engine/**`, `src/Salon.Core/**`, `tests/**`, `docs/salon/manual/workflows.md`
  - Same file: this step adds `show` to `send_report` and what records it. The open steps of other plans that list these files change author sessions, holds, test guards and submodule libraries, not what a report carries, so a merge settles neighbouring edits.
- [x] [[f]] {after e; by SAL-TK-1177; large} **The summary for a task's approval.** A pure `ApprovalSummary` in `src/Salon.Core`, built from a whole `TaskView`, gives: the description; the latest author attempt's verdict and result; each reviewer step's latest verdict and findings; each check step's latest result; what is unsettled (open `to fix` rows, `unverified` and `follow-up` findings, open questions); the pictures chosen by the latest author attempt and by each latest review, with step, attempt, commit and whether the work changed since; and how many other pictures the task has. `StepDetail.razor` shows the summary for a human gate step that waits, above the check steps. Long texts are `LongText` previews and the pictures use `PictureGrid`. The size of the change (files, lines added and removed) is a button that opens the Change tab. `src/Salon.Engine/TaskArchive.cs` counts the size from the whole diff, before `ChangeLimit` cuts the text, and a new `ChangeSizeAsync` of `ITaskFeed` gives the size, answered by `FolderTaskFeed` and `MockWorld`. The size is never counted from the text of `ChangeAsync`. A size that cannot be read is said to be so. An empty part is left out, except checks and review, which say that none ran. A decided gate shows the decision as today. In `layout.md`, "A task's body" states the exception to one tab per thing and what a waiting step's Step tab holds. `page.md` says the same. A mock scene holds a task at approve with pictures; look at the scene in light and dark, at desktop and phone width. Tests cover an ordinary task and a task with no pictures, and catch a superseded attempt's verdict shown as current, a freshly opened task that does not show the summary, and a change whose diff is longer than `ChangeLimit` counted from the cut text.
  - Files: `src/Salon.Core/**`, `src/Salon.Engine/**`, `src/Salon.Host/FolderTaskFeed.cs`, `src/Salon.UI/**`, `src/Salon.Mock/**`, `tests/**`, `docs/salon/styles/layout.md`, `docs/salon/manual/page.md`
  - Same file: this step adds the summary of a waiting approve step, on the views that SAL-PL-96, SAL-PL-98 and SAL-PL-99 leave when landed. The other open steps that list these files change author sessions, holds, test guards and submodule libraries, and none adds a part to an approval's summary, so a merge settles neighbouring edits.
- [x] [[g]] {after f; by SAL-TK-1182} **A planning task shows its plan.** `ITaskFeed` gains a method that gives the path, text and commit of the plan document a planning task wrote, at the commit to be approved. The path is found as `Driver.PlanDocument` finds it (`RewrittenDocument`, or the changed file with the plan's address); move that logic where `FolderTaskFeed` can call it, and answer from `MockWorld` too. The summary draws the whole document with `MarkdownText` as its main reading, after a short line of review, checks and unsettled counts. A document longer than `MarkdownText.Longest` is split before headings and step lines, outside code fences, so that no part falls back to plain text. A document that cannot be read says so, and the rest of the summary stays. `page.md` and `layout.md` say where the document stands. A mock scene holds a planning task at approve; look at the scene in light and dark, at desktop and phone width. Tests cover a planning task and catch a document read from the wrong commit and a long document drawn as plain text.
  - Files: `src/Salon.Core/**`, `src/Salon.Engine/**`, `src/Salon.Host/FolderTaskFeed.cs`, `src/Salon.UI/**`, `src/Salon.Mock/**`, `tests/**`, `docs/salon/styles/layout.md`, `docs/salon/manual/page.md`
  - Same file: this step adds the reading and drawing of a planning task's document in the summary. The other open steps that list these files change author sessions, holds, test guards and submodule libraries, and read no document for an approval, so a merge settles neighbouring edits.
- [x] [[h]] {after g, p; gate} **Land the summary for a task's approval.** Judge from the four accounts and the changed rule whether a task waiting at approve says what was asked, done, found and left unsettled, shows chosen pictures as an agent's evidence, and draws a planning task's document.
  - Read: account of SAL-PL-102e
  - Read: account of SAL-PL-102p
  - Read: account of SAL-PL-102f
  - Read: account of SAL-PL-102g
  - Read: `docs/salon/styles/layout.md`, "A task's body"
- [x] [[j]] {after h; by SAL-TK-1241; large} **A plan's gate shows what it lacks.** A landing in `PlanCommands.razor` gains three things beside what SAL-CN-10 gives. First, the pictures that the landing's tasks chose, grouped by step address, drawn with `PictureGrid`. Second, what the reviews and last reports of those tasks left unsettled, in a preview naming the step. Third, the size of the landing and its diff. A new method of `ITaskFeed`, answered by `FolderTaskFeed` and `MockWorld`, reads the file at `PlanLandings.DiffOf`, counts the size from the whole file, and gives the text cut at `TaskArchive.ChangeLimit`, saying how much was cut; the text is drawn as `ChangeView` draws a diff. The two rules of `docs/salon/styles/layout.md`, "The right-hand column", that bear on the landing are kept: the column goes from "what waits on the person" to "figures and findings" to "what is folded away", and "What waits on the person is never folded behind the figures". All three additions stand inside the landing section, which is what waits on the person, above the check results and every figure. The order in the section is: the gate's text, the quotations, the chosen pictures, the owner's findings, what the reviews left unsettled, the carried checks and the checks left out, and last the size, which opens the diff and is the one new thing folded. "The right-hand column" gains a line that says what a landing holds in that order. The landing's tasks are those `GateQuoting` takes as the gate's. Reuse `ApprovalSummary` for each task rather than gathering again. A task that cannot be read is said to be so. `TaskRecord.CurrentVersion` in `src/Salon.Core/TaskRecord.cs` is raised by one, because this plan added `RewrittenDocument`, `Shown` and `BaseCommit` to `TaskView` and its attempts while the repository's branch had already used version 4, so a `record.json` written without them is made again from the log. `docs/salon/concepts/SAL-CN-10-gate.md` gains a section "What a landing shows". `page.md` says the same. A mock scene holds a gate with pictures; look at the scene in light and dark, at desktop and phone width. Tests cover a gate with pictures and catch: a task of an earlier gate shown again, a missing diff file that breaks the landing, and a diff longer than `ChangeLimit` counted from the cut text.
  - Files: `src/Salon.Core/**`, `src/Salon.Engine/**`, `src/Salon.Host/FolderTaskFeed.cs`, `src/Salon.UI/**`, `src/Salon.Mock/**`, `tests/**`, `docs/salon/concepts/SAL-CN-10-gate.md`, `docs/salon/styles/layout.md`, `docs/salon/manual/page.md`
  - Same file: this step adds to what a landing shows. SAL-PL-99c adds a rule to `SAL-CN-10` on when a landing's checks start, and has landed by the waits. The other open steps that list these files change author sessions, holds, test guards and submodule libraries, and none adds a part to what a gate shows, so a merge settles neighbouring edits.
- [x] [[n]] {after b; by SAL-TK-1124} **Set back work merged after a landing.** `PlanState` in `src/Salon.Core/PlanRun.cs` counts every task started before a landing as landed (`LandedTasks`), though the task may merge only after it. When the person then rejects a later gate, such a task is not marked `Discarded`: its step is unticked but cannot start again, and its `looks/` is never removed. A rejected landing now marks as `Discarded` each task that was started after the last landing, and each task that was neither merged nor dropped when that landing was recorded. The notes in `SentBack` follow the same rule. A task merged or dropped before the last landing stays as it is. No event changes, so existing logs are read by the new rule. Tests follow `A_gate_that_a_waiting_change_alters_is_not_shown_and_tasks_landed_are_not_discarded_by_a_later_rejection` in `tests/Salon.Engine.Tests/PlanChangeTests.cs`, and catch: a step that cannot start again after the rejection and an approved change, a landed task discarded, and pictures of such a task kept past 7 days.
  - Files: `src/Salon.Core/PlanRun.cs`, `tests/Salon.Engine.Tests/PlanChangeTests.cs`, `tests/Salon.Engine.Tests/LookSweepTests.cs`
  - Same file: this step changes only which tasks a rejected landing sets back, and adds tests of that. SAL-PL-102c draws and serves pictures and does not touch `PlanRun.cs`. The open steps of other plans that list these files change other behaviour, so a merge settles neighbouring edits.
- [x] [[p]] {after e; by SAL-TK-1207} **Mend chosen pictures in manual and log.** In `docs/salon/manual/architecture.md` ("Project state"), the line saying that salon removes the oldest picture of `looks/` to make room says instead that salon removes the oldest that no report chose, as `workflows.md` already does. In `Reported` of `src/Salon.Engine/StepTools.cs`, every refusal of `send_report` is logged without the `show` entries, as the refusal of an unfit picture already is, so no scratch path reaches the log that way. What the agent is told does not change. A test beside `A_report_records_the_chosen_pictures_by_name_and_a_later_one_without_them_leaves_none` in `tests/Salon.Engine.Tests/LookToolTests.cs` sends a report with a chosen picture and a fault in its findings, and catches a scratch path in the logged call.
  - Files: `docs/salon/manual/architecture.md`, `src/Salon.Engine/StepTools.cs`, `tests/Salon.Engine.Tests/LookToolTests.cs`
  - Same file: this step changes one line of the manual, what a refused `send_report` logs, and adds one test. SAL-PL-102f and SAL-PL-102g add a summary and the reading of a plan document, and do not change how `send_report` is refused. The open steps of other plans that list these files change other behaviour, so a merge settles neighbouring edits.
- [x] [[k]] {after j; gate} **Land what a plan's gate shows.** Judge from the account and the changed concept whether a landing gives what is needed to decide: pictures, what is unsettled, and the size and diff, with everything SAL-CN-10 gave before.
  - Read: account of SAL-PL-102j
  - Read: `docs/salon/concepts/SAL-CN-10-gate.md`, "What a landing shows"
- [ ] [[m]] {after k; human} **Decide one task and one gate.** On the installed build, run a task that changes a page and a planning task to their approve steps, on desktop and on a paired phone. Say whether each summary held what you needed, whether the chosen pictures helped, and whether the pictures were gone after acceptance. Open a plan's gate with pictures and say what was still missing.
