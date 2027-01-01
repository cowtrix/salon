---
task: 20261231-2103-reviewed
address: SAL-TK-1237
workflow: reviewed
steps: SAL-PL-116a
stopped: reviewed
started: 2026-12-31T10:03:06Z
ended: 2026-12-31T11:52:06Z
branch: sal/tk-1237
base: 575ba2f86fc604918ebe305094399a86e49c714c
tokens: 1326644
by-model: claude-opus-5-6=327586, claude-sonnet-5-6=671472
budget: 0
---

# Task 20261231-2103-reviewed

## Task

> Read "The author's choices" and "Decided" in `docs/salon/plans/SAL-PL-116-address-links-and-recommendations.md` first. They settle which texts link, the short forms and how an address looks. `WorkLink` has landed since the plan was written; what follows is from the code as it is now.
>
> ## Where to start
>
> Finding addresses
> - `src/Salon.Core/Addresses.cs`: `ParseAfter` and `StepLetters.IsStepOrPart` already read a plan's step and part. Build the new function on them. Cases that are easy to get wrong: `SAL-PL-1a.` at the end of a sentence is step `a`, while `SAL-PL-1a.2` is a part; `PL-34d` must not be found inside another repository's `DEM-PL-34d`; `SAL-TK-7/implement` is a path form and stays text.
> - The page does not know a repository's prefix today. `RepositoryView` in `src/Salon.UI/ITaskFeed.cs` has none. The server builds it in `src/Salon.Host/FolderTaskFeed.cs` (about line 523), and `Addresses.PrefixFor` gives the prefix, called with the main checkout's folder name as `MintProposalAddress` in `src/Salon.Engine/DeskRoom.cs` does. `MockWorld` has its own `Prefix(repository)`. An optional init member keeps the existing constructions building.
>
> Drawing
> - `src/Salon.UI/Components/MarkdownText.cs`: `Inlines` draws `LiteralInline` and `CodeInline`, and calls itself inside a web `LinkInline`, where no address may become a link. `Blocks` draws code blocks apart. Without a repository it must draw as now: `MarkdownTests` renders it with no feed registered.
> - `src/Salon.UI/Components/WorkLink.razor`: it draws `Address` as its text, and an address it cannot open as a `code.address` badge. `ProposalView.razor` and `ProposalLinkTests.cs` rely on that badge, so the text as written (plain, or a plain code span) for an unknown address must be something the Markdown caller asks for.
> - `WorkLink` finds an archived task only by `TaskId`, and a `PR` address only by `Agent` and `Item`. A message has only the address, so something must resolve it.
>
> Resolving a `PR` address
> - `Opening` in `src/Salon.Host/DeskFeed.cs` (about line 1357) searches the conversations of the Desk, owners and Specialists of one repository. Copy the search, not the answer: it looks at proposals only, and gives the task where one has started. This step opens the proposal itself, and forks and drafts too.
> - In `Conversation(...)` there, a proposal's and a fork's item id is its address. Drafts are in `Conversation.Drafts`, by the same kind of id, and `ConversationView` marks both with `data-item`. A draft that a fork's option carries takes a `PR` address too (`DeskRoom.cs`, about line 1574). Check whether it has an item of its own; where it has none, its address opens the fork.
> - `IWorldFeed` has no member for this. Give a new one a default, as its neighbours have, since many tests implement the interface. `MockWorld.Propose` shows how the mock resolves the same thing.
>
> ## Places where a mistake is easy
>
> - **Pages with no column.** `WorkLink.OpenInColumn` uses the cascaded `OpenNode` and otherwise calls `Session.Select`. Only `CommandBar.razor` cascades `OpenNode`, around the bar's conversation. Texts will now link from places outside the bar, such as `TaskDetail` on a task's full-width page, where selecting a node shows nothing. `InColumn` in `CommandBar.razor` tells the pages apart and navigates; the links need the same behaviour there.
> - **Cost.** Each `WorkLink` subscribes to the session, the task feed and the world feed, and searches all nodes. With the shared index, a change should draw again only the links whose answer changed. An address must still turn into a link when its thing appears although the message is unchanged. Many tests register services by hand; `tests/Salon.UI.Tests/BunitContext.cs` is where a service that every test needs is registered.
> - **Phone height.** `salon.css` (about line 1310) gives every `.work-link` a 2.5rem minimum height under 640px. In running text that would push the lines apart. Keep it for proposals, and give links in a text a way to be pressed by finger that leaves the line height readable.
> - **The dialog of `LongText`.** `CloseAsync` puts the focus back on the opener. After a link is pressed the focus belongs where the link leads, so check that the two do not compete. The dialog also stops clicks from reaching what holds it.
> - **`feedback.js`.** `shortcode` walks up from the element and takes the badges it finds in each ancestor, so excluding only the nearest ancestor is not enough: a badge in a Markdown text must be passed over at every level unless it, or the link that holds it, is the element pressed. Its text may now be a short form, so the badge needs to carry the whole address for `shortcode` to give.
>
> ## Callers
>
> `MarkdownText` is used in `AgentReport`, `BoardView`, `ConversationView`, `LongText`, `StepDetail`, `TaskDetail` and `GateQuoteList`. `LongText` is used in many more; search for `<LongText`. Two kinds stay without links: role instructions (`StepDetail`, the `Title="Role"` texts, and `role-instructions` in `TaskDetail`) and the `quote-source` heading in `GateQuoteList`. The person's own messages are drawn as literal text and stay so.
>
> ## Tests to copy
>
> - `tests/Salon.UI.Tests/MarkdownTests.cs`: `Draw` and `Html` for one text, and `MarkdownInConversationTests.View` for a conversation.
> - `tests/Salon.UI.Tests/ProposalLinkTests.cs`: its `World(...)`, `ChattyFeed` and `ArchiveFeed` give nodes and an archived task. `A_plan_the_task_writes_is_linked_once_the_world_has_it` is the pattern for an address whose thing appears later, and `A_link_in_the_bar_opens_its_node_and_closes_only_a_narrow_windows_panel` for presses on different pages.
> - `tests/Salon.Host.Tests/DeskTests.cs`, `A_waiting_proposal_shows_what_it_awaits_a_held_one_shows_why_and_only_the_held_one_is_open` (about line 1610): the setup for a feed test that a `PR` address resolves to the right agent and item.
> - `FeedbackScriptTests.cs`: `Board` and `An_area_takes_the_innermost_elements_it_shows_and_nothing_hidden_covered_or_outside`. The new test is in the `process` tier, which the step's own test runs leave out, so say in the account that it was not run.
>
> ## The mock
>
> `LongConversation` in `src/Salon.Mock/Scenes.cs` (about line 962) has the repository `demo`, whose prefix is `DEM`, and one task and no plan. Its proposals carry `SAL-PR-` addresses, which count as another repository's. Put addresses in its messages that the scene really holds, enough that hundreds of links are drawn; otherwise the look proves nothing about cost. `ProposalLinks` in the same file shows a scene with an archived task and plans.
>
> ## Documents
>
> Rule 19 is in `docs/salon/styles/visual.md` under its number. In `docs/salon/concepts/SAL-CN-1-address.md` the section is "On the page".
>
> ## Account
>
> The person decides the landing from the account alone. Say what was seen in `address-links` and in `long-conversation` at each size, whether `long-conversation` answered in seconds, what each kind of address opens, and anything that could not be looked at.
>
> The step's line, as the user approved it: **Addresses in messages become links.** `src/Salon.Core/Addresses.cs` gains a function that finds addresses in a text, given the repository's prefix: `TK`, `PL` and `PR` addresses, plan steps and parts, and the short forms of `PL` and `TK` as "The author's choices" says. The function finds no address inside a longer word, a path, a branch name or a file name such as `SAL-PL-116-address-links.md`. `MarkdownText` takes the repository. `MarkdownText` links an address in plain text, and a code span that is exactly one address, and leaves code blocks and existing web links as they are, with no link inside a link. Each link is drawn by `WorkLink`: a plan step or gate opens its step node, where `PlanCommands` shows a waiting landing; a task opens its node, or its page when archived; a `PR` address opens the proposal, fork or draft in its agent's conversation. An address that salon does not know is left as written. A link holds the badge, a `code.address` whose text is what the author wrote, as "The author's choices" says under "How an address in a message looks". `WorkLink` is given what to show where `WorkLink` takes no such thing yet. Rule 19 of `docs/salon/styles/visual.md` today says that an unknown shortcode is drawn as a plain badge, and that pressing the selected node's own badge selects its text. This step keeps the badge and changes rule 19 to say the exceptions for an address in a message or other running text: an unknown one gets no badge, a short form keeps its written text, the selected node's own address opens as any link does, and an archived task or a `PR` address is a link with no node. `shortcode` in `src/Salon.UI/wwwroot/feedback.js` no longer takes a badge in a Markdown text as naming the elements around the badge, and still gives the address where the badge itself is what was pressed. A script test copies `tests/Salon.Engine.Tests/Scripts/FeedbackScriptTests.cs` and catches feedback on a message being recorded against an address that the message mentions. That test is in the `process` tier, which the `process` check runs at the plan's landing. Every caller named under "Which texts link" gives the repository, and a link pressed inside the dialog of `LongText` closes the dialog. A conversation can hold hundreds of links, so the step must not add three feed subscriptions and a search of all nodes for each link: where `WorkLink` does that, the links share one index, built once for each change of the world, and `WorkLink` stays the one component. Add the scene `address-links` to `src/Salon.Mock/Scenes.cs` with each kind of address, an unknown one and one in a code block, and put addresses in the messages of `long-conversation`. Tests copy `tests/Salon.UI.Tests/MarkdownTests.cs` and catch: a link for an address that salon does not know or that is of another repository, a link from a code block, a path or a web link, a short form that does not link, a press on a gate's address that does not open the gate, and an address that stays plain after its thing appears. `docs/salon/concepts/SAL-CN-1-address.md` says which written forms the page links, and its section "On the page" says how an address in a text is drawn and what a link opens that is no node. `docs/salon/manual/page.md` says what a link does and lists the scene, and `docs/salon/styles/layout.md` says where a link leads. Look at `address-links` at 390 by 844 and 1280 by 720, and at `long-conversation` as `AGENTS.md` says.
>
> This is step SAL-PL-116a of the plan in docs/salon/plans/SAL-PL-116-address-links-and-recommendations.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-6 (high) | passed: Addresses in messages and other agents' texts are now links, so `SAL-PL-116a` is built and ticked. I consider it done, with the gaps listed at the end.  **What each kind of address opens** - **Task, plan, step, part or gate:** its node in the right-hand column, or on the plane from a page with no column. A part opens its step. - **Archived task:** its task page. - **`PR` address:** the proposal, fork or draft in its agent's conversation. The draft of a fork option not yet taken opens the fork. - **Short forms** (`PL-34`, `PL-34d`, `TK-7`): these link and keep the text as written. - **Left as written:** unknown addresses, `PR-12`, other repositories' addresses, code blocks, paths, file names, web links and your own messages. Role instructions and gate quotation headings get no links either.  **`address-links`** - **1280 × 720:** each kind drew as a badge inside its line. The unknown, other-repository, path, web link and code block examples stayed as written. Pressing the gate showed the gate step in the column, a draft's address focused the draft, and an option draft's address focused its fork. - **390 × 844:** the badges, short forms included, wrapped with the text and did not spread the lines apart. Pressing the archived task's address opened its task page.  **`long-conversation`** It was viewed at 1280 × 720 and answered in seconds. The whole look took 11.7 s, including a 3 s wait, against 10.7 s for the small scene, and reported no slow load. The visible messages were full of links. The scene holds hundreds of addresses, but I did not count how many the page had drawn.  **Other changes** - Feedback on a message no longer records an address the message only mentions. Pressing the badge or its link still gives the whole address. - Many links now share one index of the world, and a link redraws only when its answer changes. - Rule 19, the address concept, the page manual and the layout style are updated. No file outside the plan's list changed.  **Tests** - The UI tests (4,939) and Core tests (3,052) passed, with the slower tiers filtered out. - The Host run had 799 passes and 3 failures. Two expected repositories without a prefix and one had not registered a service. I updated all three, and their classes then passed. - The new script test is in the `process` tier, which salon's check leaves out. I ran it here and it passed, as did the rest of `FeedbackScriptTests`. - I did not run the whole Engine test project.  **Not verified** - Where the focus lands after a link closes a long text's dialog. A test covers only the closing. - A press on a link on a page with no column, such as a task's full page. - Pressing a live task, a plan, a proposal or a fork in the browser. - The waiting landing after opening a gate, because the mock scene had none. - The `PR` lookup on a real server. Only a test covers it. - A finger press on a phone. A link in text has a target of about 2rem, below the 2.5rem that proposals keep, so that lines stay close. Targets on neighbouring lines may overlap slightly. | 556359 | 7f756161 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-6 (high) | failed: - to fix: A paired phone's page draws no address links   MarkdownText now finds the repository's prefix through the new `OptionalParts.Tasks` (src/Salon.UI/OptionalParts.cs, read in MarkdownText.BuildRenderTree). `PairedPage.Limit` in src/Salon.Host/PairedPage.cs builds a new OptionalParts for a paired device part by part and was not changed, so `tasks` keeps its default of null. On every paired page `_prefix` is then null and each address in a message, report, post or description stays plain text. The request says that the links work at phone width, and SAL-PL-116f has the person press one on the phone. The mock's paired scenes go through the same Limit (HostApp.BuildShown). Pass the task feed on in Limit (`tasks: own.Tasks`, or the `feed` it is already given), and add a test beside `A_paired_page_is_given_Tavily_s_figures_to_show` in tests/Salon.Host.Tests/PairedPageTests.cs that fails without it, best by drawing a text with a known address from the limited parts. The looks at 390 by 844 did not show this, because address-links is served as the machine's own page. - to fix: No proof that a link works on a page with no column   The task names this as a place where a mistake is easy: on a task's full-width page, selecting a node shows nothing, so the link must go to the plane. WorkLink.PressNodeAsync has a new branch for it (`Skins.HasColumn`, then NavigateTo `plane?at=...`), but no test reaches that branch and the author's account lists the press as not verified. By reading, the branch looks right. A first-tier test can give the proof: in AddressLinkTests, navigate bUnit's NavigationManager to `r/r/tasks/t1`, draw a text with TST-PL-1b with no OpenNode cascaded, press the link, and expect the address to be the plane with `at` set to the gate's node. - follow-up: A link in a dialog closes the bar on a wide window too   Seen in the scene `senders` at 1280 by 1400, in the conversation of the owner of DEM-PL-1: pressing DEM-PL-1 in the dialog of a long message closed the dialog, showed the plan and put the focus on the column's heading, as the task asks. The bar's unpinned panel closed as well, because bar.js closes it when the focus leaves it. A link pressed straight in a message leaves the panel open on a wide window (CommandBar.OpenLinked: only a narrow window has to close it). The person may find the two presses inconsistent. If the difference is meant, layout.md could say so beside 'A link pressed in the dialog of a long text closes the dialog'. - unverified: A waiting landing and a finger press were not tried   No scene has an address in a text that leads to a gate whose landing waits, so arriving at Approve from a message was not seen. That the gate's step is selected is held by A_press_on_a_gates_address_opens_the_gate. The touch area of a link in a text (about 2rem high, which may overlap the next line's) can only be judged on a phone. After the paired page is mended, the person presses the address of a waiting gate in a Desk message on the phone, and expects the step with its landing and Approve. | 330880 |  |
| implement | 2 | claude-sonnet-5-6 (high) | passed: `SAL-PL-116a` is built and ticked, and both of the review's "to fix" points are now fixed: addresses in messages are links, on a paired phone's page too.  **What the review asked for** - **Paired pages drew no links.** `PairedPage.Limit` now passes the task feed on. A new test in `PairedPageTests` draws an address from the limited parts, and I checked that it fails without the fix. I also looked at `address-links` served as a paired page at 390 by 844, and the links were there. That was a temporary change to the scene, since reverted. - **No proof for a page without a column.** A new test in `AddressLinkTests` presses a gate's address on a task's full-width page and ends on the plane at that gate. - **The dialog follow-up.** On a wide window, a link pressed in a long text's dialog closes the bar's unpinned panel, while one pressed straight in a message leaves it open. I kept this, because the focus belongs where the link leads, and said so in `layout.md`.  **What each address opens**  \| Address \| Opens \| \|---\|---\| \| Task \| Its node; if archived, its page \| \| Plan, plan step or gate \| Its node, where a waiting landing is shown \| \| Part of a step \| Its step's node \| \| `PR` \| The proposal, choice (a fork) or draft in its agent's conversation; a draft held by a choice's option opens the choice \|  From a page without a column, a node address goes to the plane. Full and short forms both link, except that a short `PR-12` stays text. Unknown addresses, other repositories' addresses, file paths, web links, code blocks and longer code spans stay as written. Role instructions, the quote-source heading and your own messages get no links.  The documents are updated (rule 19 in `visual.md`, `SAL-CN-1`, `layout.md` and the manual's `page.md`), and every changed file is one the plan lists for the step.  **What was seen** - **`address-links` at 1280 by 720, and taller where a link needed it:** each kind of address is a link, and the text that should stay text does. Presses on a task, a plan, a gate, a proposal, a choice, a draft and a choice's carried draft each reached the right thing. - **`address-links` at 390 by 844:** short forms wrap and lines are not spread apart. Pressing an archived task's address opened its page. - **`long-conversation` at 1280 by 720 and 390 by 844:** it answered in seconds at both, at about 12 to 13 seconds per look including a 3-second wait. The visible messages are full of links and read normally. The scene holds hundreds of addresses; I did not count the links drawn.  **Tests** - **This attempt:** 4940 UI and 803 Host tests passed, leaving out the slow, process, live and flaky tiers. The paired-page, address-link and feedback-page tests also passed with every tier. - **First attempt:** 3052 Core tests passed, and so did the feedback script tests, including the new one. That one is in the `process` tier, so the `check` step will not run it. - **Not run:** I did not run the whole Engine test project.  **Not verified** - **Finger press on a real phone:** the touch area is about 2rem high and may overlap the next line's. `SAL-PL-116f` covers trying it. - **A waiting landing reached from a message:** no scene has one. On the phone, press a waiting gate's address in a Desk message and expect the step with Approve. - **Only held by tests:** the press from a page without a column, and the real server's `PR` lookup. - **Not tried by me:** where the focus goes after a dialog link (the reviewer saw it work), and a press on a step part's address. | 115113 | 19cf84b2 |
| check | 2 | driver | passed: checks passed | 0 |  |
| review | 2 | claude-opus-5-6 (high) | passed: - follow-up: A text drawn before the prefix is known never links   MarkdownText reads the repository's prefix only while it is drawn (src/Salon.UI/Components/MarkdownText.cs, BuildRenderTree) and listens to no feed. Its parameters are strings, so Blazor does not draw it again when only the feed changes. FolderTaskFeed gives RepositoryView.Prefix as null until the repository has been found and its salon.json read. A conversation open at that moment keeps its addresses as plain text until the page is reloaded or the text is drawn anew. This was found by reading and not seen. It should be rare, because HostApp waits up to 5 seconds (SeekPatience) for the repositories before it serves a page. That leaves a slow or absent drive, or a salon.json that could not be read at first. WorkLink handles a thing that appears later, and A_link_once_its_thing_appears covers that; a prefix that appears later is not covered. A mend could have the text drawn again once its repository's prefix changes, without a feed subscription for each text. - unverified: Arriving at Approve from a message, and a finger press   No scene has a text whose address leads to a gate with a waiting landing. A press on PL-1b was seen to open the gate's step in the column at 1280 and 390 wide, but that gate had no landing. The touch area of a link in a text on a phone (salon.css, .work-link.in-text::after, 0.45rem above and below the badge) may overlap the next line's link, and only a real finger can judge it. SAL-PL-116f covers both: on the installed build, on the phone, the person presses the address of a waiting gate in a Desk message, and expects the step with its landing and Approve. They also press one of two addresses that stand on neighbouring lines, and expect the one pressed to open. | 324292 |  |

## Texts that judged

- review attempt 2: role `32AC211DC710CBE4`, templates `2335C7A7A982841B`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 13,428 tests passed
- check attempt 2: `build` exited 0: passed
- check attempt 2: `test` exited 0: 13,430 tests passed

## Tool calls

- implement attempt 1: `read_file` 75, `search_files` 101, `build` 4, `look` 10, `test` 9, `report` 1, `plan_step` 1, 1 refused
- review attempt 1: `read_file` 25, `build` 1, `search_files` 13, `look` 8, `test` 2, 1 refused
- implement attempt 2: `search_files` 22, `read_file` 13, `build` 3, `test` 3, `look` 9
- review attempt 2: `read_file` 22, `build` 1, `test` 2, `search_files` 10, `look` 8

## Session compressions

- implement attempt 1: 2
- implement attempt 2: 1

## Loops

- review back to implement, iteration 1

## Friction

- refused: implement attempt 1: `search_files` refused once: "Give 1 to 16 queries."
- compressed: implement attempt 1: session compressed 2 times; tokens before each: 172893, 169252
- waited: 47 min in all to start or for the machine's resources
- refused: review attempt 1: `read_file` refused once: "This file has 7 part(s). Give part from 1."
- review finding: review attempt 2: passed with findings: "- follow-up: A text drawn before the prefix is known never links   MarkdownText reads the repository's prefix only while it is drawn (src/Salon.UI/Components/MarkdownText.cs, BuildRenderTree) and listens to no feed. Its parameters are strings, so Blazor does not draw it again when only the feed changes. FolderTaskFeed gives RepositoryView.Prefix as null until the repository has been found and its salon.json read. A conversation open at that moment keeps its addresses as plain text until the page is reloaded or the text is drawn anew. This was found by reading and not seen. It should be rare, because HostApp waits up to 5 seconds (SeekPatience) for the repositories before it serves a page. That leaves a slow or absent drive, or a salon.json that could not be read at first. WorkLink handles a thing that appears later, and A_link_once_its_thing_appears covers that; a prefix that appears later is not covered. A mend could have the text drawn again once its repository's prefix changes, without a feed subscription for each text. - unverified: Arriving at Approve from a message, and a finger press   No scene has a text whose address leads to a gate with a waiting landing. A press on PL-1b was seen to open the gate's step in the column at 1280 and 390 wide, but that gate had no landing. The touch area of a link in a text on a phone (salon.css, .work-link.in-text::after, 0.45rem above and below the badge) may overlap the next line's link, and only a real finger can judge it. SAL-PL-116f covers both: on the installed build, on the phone, the person presses the address of a waiting gate in a Desk message, and expects the step with its landing and Approve. They also press one of two addresses that stand on neighbouring lines, and expect the one pressed to open."

## Files reported changed

- `docs/salon/concepts/SAL-CN-1-address.md`
- `docs/salon/manual/page.md`
- `docs/salon/styles/layout.md`
- `docs/salon/styles/visual.md`
- `src/Salon.Core/Addresses.cs`
- `src/Salon.Host/DeskFeed.cs`
- `src/Salon.Host/FolderTaskFeed.cs`
- `src/Salon.Host/HostApp.cs`
- `src/Salon.Host/PairedPage.cs`
- `src/Salon.Mock/MockWorld.cs`
- `src/Salon.Mock/Scenes.cs`
- `src/Salon.UI/Components/AgentReport.razor`
- `src/Salon.UI/Components/AttemptReport.razor`
- `src/Salon.UI/Components/GateQuoteList.razor`
- `src/Salon.UI/Components/LinkPressed.cs`
- `src/Salon.UI/Components/LongText.razor`
- `src/Salon.UI/Components/MarkdownText.cs`
- `src/Salon.UI/Components/PlanCommands.razor`
- `src/Salon.UI/Components/RecordsView.razor`
- `src/Salon.UI/Components/StepDetail.razor`
- `src/Salon.UI/Components/TaskDetail.razor`
- `src/Salon.UI/Components/WorkIndex.cs`
- `src/Salon.UI/Components/WorkLink.razor`
- `src/Salon.UI/ITaskFeed.cs`
- `src/Salon.UI/IWorldFeed.cs`
- `src/Salon.UI/Layout/CommandBar.razor`
- `src/Salon.UI/OptionalParts.cs`
- `src/Salon.UI/Skins.cs`
- `src/Salon.UI/World/BoardView.razor`
- `src/Salon.UI/World/ConversationView.razor`
- `src/Salon.UI/World/DeskNotesPanel.razor`
- `src/Salon.UI/World/QuoteSourceView.razor`
- `src/Salon.UI/World/SpecialistColumn.razor`
- `src/Salon.UI/World/SpecialistPanel.razor`
- `src/Salon.UI/World/Widgets/AskView.razor`
- `src/Salon.UI/World/Widgets/ChangeItemView.razor`
- `src/Salon.UI/World/Widgets/EscalationView.razor`
- `src/Salon.UI/World/Widgets/HandoverView.razor`
- `src/Salon.UI/World/Widgets/ProposalView.razor`
- `src/Salon.UI/World/WorldColumn.razor`
- `src/Salon.UI/wwwroot/feedback.js`
- `src/Salon.UI/wwwroot/salon.css`
- `tests/Salon.Engine.Tests/Scripts/FeedbackScriptTests.cs`
- `tests/Salon.Host.Tests/DeskTests.cs`
- `tests/Salon.Host.Tests/FeedTests.cs`
- `tests/Salon.Host.Tests/MachineTests.cs`
- `tests/Salon.Host.Tests/PairedPageTests.cs`
- `tests/Salon.Host.Tests/QuoteEvidencePageTests.cs`
- `tests/Salon.UI.Tests/AddressLinkTests.cs`
- `tests/Salon.UI.Tests/BunitContext.cs`
- `tests/Salon.UI.Tests/OneChatTests.cs`
