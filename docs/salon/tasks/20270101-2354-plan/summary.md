---
task: 20270101-2354-plan
address: SAL-TK-1305
workflow: plan
stopped: gate
started: 2027-01-01T12:54:07Z
ended: 2027-01-01T14:50:44Z
branch: sal/tk-1305
base: 778fea456b712177a8ce9ceac1592dc9af3d1594
tokens: 1397456
by-model: claude-opus-5-6=438709, claude-sonnet-5-6=520038
budget: 0
---

# Task 20270101-2354-plan

## Task

> Write a plan that gives the questions and choices put to the person about a plan an address of their own.
>
> The person's words, feedback 44, 2027-01-01: "Better choice addressing in plan feedback process. Current line number is insufficient - choices should have their own shortcode address pattern, distinguished from plan step suffixes, which provides reliable lookup within a plan."
>
> The person was reading the transcript of the planning task SAL-TK-1296, and had selected a table whose header was "Choice | Question | My recommendation" and whose first row began with "169".
>
> WHAT THE CODE DOES NOW (from reading at main 6bd36dd00ab6; nothing was run, so check it)
>
> - 169 is not a line number. It is the sequence number of the event in the task's log: `src/Salon.Core/Events.cs` (about line 262) says a question's "number is its `TaskEvent.Seq`". So the first choice of a plan can be 169 and the next 170 or 212. The number says nothing of the plan, and the plan's readers cannot tell what it counts.
> - The number is how everything names a question: `PlanQuestions.Heading` and its regex (`src/Salon.Core/PlanQuestions.cs`), which write and read `**Choice N of SAL-TK-n: title.**` in a plan's document; `Questions.cs`; `PromptBuilder.cs` (about 879-894); `Driver.cs` (about 2473-2499); `AnsweredOpen.cs`; `salon answer <task-id> <question>` in `Program.cs`; `Toolbar.razor` (about 942); and `src/Salon.Core/Texts/plan.md`, line 32.
> - The card on which the person answers seems not to show the number: `AskView.razor` and `ChooseView.razor` say "Question" or "Choice" and who asks. So an agent's "Choice 169" cannot be matched to its card.
> - The number belongs to the task and not to the plan, so a plan that is rewritten by a second task holds choices of two tasks, each with numbers of its own.
> - A choice line under "Steps", such as `- [ ] [[m]] {after c; choice}`, is another thing. It takes a letter from the same letters as the steps, and its address, `SAL-PL-1m`, looks like a step's (`docs/salon/concepts/SAL-CN-1-address.md`, "Parts beneath a thing"; SAL-CN-7).
> - A Desk's or Specialist's fork already has a `PR` address. It is outside this plan.
>
> WHAT IS WANTED
>
> 1. Each question or choice that a planning task puts to the person has a short address within the plan, counted from 1, that cannot be mistaken for a step's suffix. It is never reused or renumbered, also when a later task rewrites the plan.
> 2. Lookup works both ways. The card shows the address. The plan's document heads the entry with it. In an agent's message the address is a link that opens the card, or the plan's entry where the card is gone. `salon answer` and the other commands that take a question read it.
> 3. Agents are given the address in the answer of `ask` and `choose`, and the standing texts tell them to use it and never the log's number.
> 4. What was written before is still read: the old headings in committed plans and the old logs. No old plan is rewritten.
>
> WHAT TO ASK THE PERSON, in one round, with `choose`
>
> - The form of the address. Offer forms you have checked against `Addresses` and the page's linking. A form to recommend is a part beneath the plan with a capital letter and a number, such as `SAL-PL-123-Q1`. The alternative is a kind of its own, numbered across the repository, such as `SAL-QN-12`: it is unique everywhere, but does not say which plan it belongs to, and the person asked for lookup "within a plan".
> - Whether the choice lines under "Steps" take the same form. The words "distinguished from plan step suffixes" may mean these too. Say what it would cost: such a choice now shares the steps' letters, `after` and `at` name it by its letter, and approved plans hold many of them.
>
> Settle the rest yourself, such as where the number is allocated, and what a task's question is called where the task has no plan address yet.
>
> LIMITS
>
> - An answer, its record and what waits on it do not change. This plan changes how a question is named and found.
> - `SAL-PL-116` (links for addresses) and `SAL-PL-121` (revising proposals) touch linking and proposal cards. Say how your steps are ordered with what of them is unbuilt.
> - Name `SAL-CN-1-address.md`, `plan.md`, `commands.md` and `page.md` in the steps that change what they say.
>
> HOW TO TELL IT IS DONE
>
> The building steps are few and each can be checked. The tests named catch at least: two choices of one plan with the same address after a rewrite; an address in a message that opens nothing; an old heading no longer read; a choice's address read as a step's. One human step tries it on the installed build: start a planning task that asks two things, and find each card from the address in the agent's message and in the plan's document.
>
> Write this line in the plan's document, on a line of its own:
>
> Specialist: friction

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| plan | 1 | claude-sonnet-5-6 (high) | asked: I put two choices to you and wrote a draft of the plan, `docs/salon/plans/SAL-PL-125-addresses-for-plan-questions.md`. It isn't finished until you answer them.  **Your choices** - **128, the form of the address.** I recommend `SAL-PL-125-Q1`, counted from 1 within the plan. The alternative, `SAL-QN-12`, is unique across the repository but doesn't say which plan it belongs to. - **129, the choice lines under "Steps".** I recommend they keep their letters, such as `SAL-PL-117f`. Changing them would add about two building steps, and salon would have to read both forms from then on.  **What the draft holds** - Three building steps (give each question an address, accept it in `salon answer`, show and link it), then a check and your trial on the installed build. - The steps say "the question's address" until you choose the form. If you answer yes to 129, I'll add the steps for choice lines. - The page currently shows a plan's document only when you approve a plan. So when a question's card is gone, the third step has the link show that plan entry in the right-hand column.  **Not verified:** everything comes from reading the code. I ran nothing, including `salon plan check`, and didn't check other open plans for files these steps also change. | 231383 | 05002bf5 |
| plan | 2 | claude-sonnet-5-6 (high) | passed: The plan is finished with both your answers in it, and is ready for the plan check and review. It is `docs/salon/plans/SAL-PL-125-addresses-for-plan-questions.md`.  **Your answers** - Questions and choices from a planning task get addresses like `SAL-PL-125-Q1`, with one count for each plan. - Choice lines under "Steps" keep their letters.  **The steps** - `SAL-PL-125a`: salon gives each question its address. Agents are told to use it, and old headings are still read. - `SAL-PL-125b`: `salon answer` accepts the address. - `SAL-PL-125c`: the card shows the address, and an address in a message becomes a link. - `SAL-PL-125d` is the gate where the work lands, and `SAL-PL-125e` is your trial on the installed build.  **Choices I made that you approve with the plan** - **A layout rule gets an exception.** `layout.md` says a question or choice is never drawn in the right-hand column. When a card is gone, its link will show the plan document's entry there, as text you can't answer from. - **Older questions keep their numbers.** Their cards show no address. - **Short links work too.** `PL-125-Q1` links the same way the full address does. - **No waiting on `SAL-PL-121`.** It isn't built and itself waits on `SAL-PL-120`. Its work is on proposal cards, not these question cards, so shared files are merged by hand.  **Changes from my earlier draft** - The draft listed a test folder that doesn't exist (`tests/Salon.Cli.Tests`); `SAL-PL-125b` now names the existing `salon answer` tests. - It had missed the layout rule above.  **Not verified:** everything comes from reading the code. I ran nothing, including `salon plan check`. I also didn't read every file list of the other open plans that may touch the same files. | 154793 | eecb9e07 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-6 (high) | failed: - to fix: `MarkdownText.razor` does not exist   "What is there already" says that messages link what `Addresses.In` finds in "`MarkdownText.razor`, `WorkLink.razor`, `WorkIndex.cs`". The component is `src/Salon.UI/Components/MarkdownText.cs`, and there is no `.razor` file of that name. Its two calls of `Addresses.In` (lines 240 and 330) are the only ones in `src`. SAL-PL-125c builds the link on `Addresses.In` and does not name this file, so the wrong name is the builder's only pointer to it. Correct the name in "What is there already", and name `MarkdownText.cs` in SAL-PL-125c. - to fix: `workflows.md` is missing from Territory and SAL-PL-125a   `docs/salon/manual/workflows.md` has a section "A planner's questions". It describes `ask` and `choose` in a `plan` task: what they take, that the step runs again told each question and its answer, and what the planner writes under "Decided". SAL-PL-125a changes what both tools answer with, how a question is named to the planner, and the heading of the entry under "Decided". The `Territory:` line leaves `workflows.md` out, and no step updates the section. Add `docs/salon/manual/workflows.md` to `Territory:` and to the `Files:` item of SAL-PL-125a. Have SAL-PL-125a say that the section tells of the address, and check the new path against open plans for a `Same file:` item (SAL-PL-121c lists `workflows.md`). - to fix: SAL-PL-125c omits the layout rule for address links   `docs/salon/styles/layout.md`, "Where each thing is read and answered", has the rule for this behaviour: "An address in a text is a link. One of a task, a plan or a step selects its node in the column ... A `PR` address shows its item in the agent's conversation in the bar." The rule lists where each kind of address leads. SAL-PL-125c adds a kind with two destinations: the card in the bar, or the plan's entry in the column where the card is gone. The step names and changes only the line of "The right-hand column", so the list of destinations would be left incomplete. Name the link rule in SAL-PL-125c, and say that the step adds the question's address and both destinations to it. - to fix: The allocator change is not in SAL-PL-125a or its document   "Salon gives the number" under "The author's choices" has the catalogue's allocator give a count for each plan, under its lock and outside `next`. The line of SAL-PL-125a never says so. It does not name `src/Salon.Engine/Catalogue.cs`, the lock, or that the number is above those in the plan's document and in the logs. The only hint is that tests go beside `CatalogueTests.cs`. A reviewer of the step could not hold the work to the design from the step's line. The step also updates only "Parts beneath a thing" in `SAL-CN-1-address.md`. The section "Rules" there says that the allocator "gives the next number of any kind and knows nothing of what a kind is", and that the next number of each kind is in `catalogue.json`. Neither sentence covers a count within one plan that is kept out of `next`. State the allocation in SAL-PL-125a, pointing to "Salon gives the number", and have the step update "Rules" too. - to fix: Titles of SAL-PL-125c and SAL-PL-125e are too general   "Show the address and link it." names neither whose address nor where it is shown, and could head a step of SAL-PL-116, which linked addresses in messages. "Try the addresses." has the same fault. Proposed for SAL-PL-125c: "Question addresses on cards and in links." (at most 40 characters without the full stop; shorten to "Question addresses on cards and links." if the stop counts). Proposed for SAL-PL-125e: "Find question cards by their address." - unverified: Overlap with SAL-PL-60, 86, 114, 117 and 122 not read   I read SAL-PL-121 in full and the step marks of SAL-PL-116 and SAL-PL-120. What the plan says of those three holds: SAL-PL-116a to SAL-PL-116e are ticked, and SAL-PL-121a waits on SAL-PL-120j. I did not read the steps of SAL-PL-60, SAL-PL-86, SAL-PL-114, SAL-PL-117 and SAL-PL-122 that the `Same file:` items name, so I cannot say that each reason given there is true. The `plans` check exited with 0, which shows that the items are present, not that their reasons hold. | 309854 |  |
| plan | 3 | claude-sonnet-5-6 (high) | passed: The five review fixes are made and recorded; I'm writing up the result now.  I fixed all five review findings in the plan, `docs/salon/plans/SAL-PL-125-addresses-for-plan-questions.md`, and changed no code.  **What changed since the review** - **`workflows.md`:** it is now in `Territory:` and in `SAL-PL-125a`, which updates "A planner's questions". The `Same file:` item names the other unbuilt steps that change that page, `SAL-PL-60c` and `SAL-PL-121c`. - **Address numbering:** `SAL-PL-125a` now says that `Catalogue.cs` gives the number under its lock, from a count kept for each plan. It also updates "Rules" in `SAL-CN-1-address.md`. - **Link rule:** `SAL-PL-125c` now adds question addresses to "An address in a text is a link" in `layout.md`, with both destinations: the card, or the plan's entry where the card is gone. - **File name:** the component is `MarkdownText.cs`, and `SAL-PL-125c` names it. - **Titles:** the two steps are now "Question addresses on cards and links." and "Find question cards by their address."  **The plan** - **Address:** it follows your two answers. Questions and choices share one count per plan, as `SAL-PL-125-Q1`, and choice lines keep their letters. - **Steps:** `a` gives the address and keeps old headings readable, `b` makes `salon answer` take it, `c` shows and links it, `d` is the gate, and `e` is your trial.  **Choices you approve with the plan** - Where a card is gone, the right-hand column shows the plan's entry as text. This is an exception to the current layout rule. - Older questions keep their numbers, and their cards show no address. - The short form `PL-125-Q1` is linked too. - The plan does not wait for `SAL-PL-121`.  **Not verified:** I ran nothing, including the `plans` check on this version. The facts come from reading code and documents. The riskiest step is `SAL-PL-125c`, because I found no existing view that shows a single entry of a plan's document. | 77916 | 160f0b0b |
| check | 2 | driver | passed: checks passed | 0 |  |
| review | 2 | claude-opus-5-6 (high) | failed: - to fix: Rule 19 of visual.md is missing from Territory and 125c   `docs/salon/styles/visual.md`, rule 19, describes the behaviour that SAL-PL-125c changes. Of an address in a message it says: "An archived task and a `PR` address have no node but have a place to open, so each is a link all the same." SAL-PL-125c adds a third address with no node and a place to open: the question's card in the bar, or the plan's entry in the column where the card is gone. SAL-PL-125c says only that the drawing "keeps the rules of" `visual.md`, and that the step changes two rules of `layout.md`. `visual.md` is in neither the `Territory:` line nor the `Files:` item of SAL-PL-125c, so rule 19 would be left incomplete once the step is built. SAL-PL-116a, which made archived tasks and `PR` addresses links, updated rule 19 in the same step.      To mend: add `docs/salon/styles/visual.md` to `Territory:` and to the `Files:` item of SAL-PL-125c. Have SAL-PL-125c say that it adds the address of a planning task's question to that sentence of rule 19. SAL-PL-114a or SAL-PL-114b also lists `visual.md` and is not built, so check that the `Same file:` item of SAL-PL-125c, which already names SAL-PL-114, still gives a true reason. | 267240 |  |
| plan | 4 | claude-sonnet-5-6 (high) | passed: I wrote the plan `SAL-PL-125`, in `docs/salon/plans/SAL-PL-125-addresses-for-plan-questions.md`, and changed no code.  **Your answers** - **Form of the address:** it sits beneath the plan, as `SAL-PL-125-Q1`, and questions and choices share one count per plan. - **Choice lines under "Steps":** they keep their letters.  **Steps** - `SAL-PL-125a` gives each question its address and keeps old headings readable. - `SAL-PL-125b` makes `salon answer` take the address. - `SAL-PL-125c` shows the address on cards and links it in messages. - `SAL-PL-125d` is the gate where the work lands. - `SAL-PL-125e` is your trial on the installed build.  **Choices you approve with the plan** - **Missing cards:** where a card is gone, the right-hand column shows the plan's entry as text. This is an exception to the current layout rule. - **Older questions:** they keep their numbers, and their cards show no address. - **Short form:** `PL-125-Q1` is linked too. - **Other plans:** this plan does not wait for `SAL-PL-121`.  **Since the last review:** rule 19 of `visual.md` lists the addresses that are links although they have no node. `SAL-PL-125c` now adds question addresses to that sentence. `visual.md` is also in the plan's `Territory:` line and in that step's files, with a note that `SAL-PL-114a` changes the same file.  **Not verified** - I ran nothing, including the `plans` check on this version. What the plan says about the code comes from reading it. - `SAL-PL-125c` is the riskiest step, because I found no existing view that shows a single entry of a plan's document. | 55946 | 1d67a7de |
| check | 3 | driver | passed: checks passed | 0 |  |
| review | 3 | claude-opus-5-6 (high) | passed: - follow-up: Layout's pending-item header line omits the address   `docs/salon/styles/layout.md`, "Where each thing is read and answered", says "Every pending item has one shape: a header with who put it and its kind, …", and `docs/salon/manual/page.md` repeats it. SAL-PL-125c puts the question's address in that header. The step cites `layout.md` in general and updates `page.md`, but does not name this line. The line is not broken: a plan's choice already heads its card "Choice f of SAL-PL-…" through the same `Kind` of `PendingItem.razor`. The builder of SAL-PL-125c can keep to that form, or add the address to the line while `layout.md` is open in the step. - unverified: Plan check and the trial in SAL-PL-125e were not run here   I read the code and the documents and ran nothing. The `plans` check exited with 0 for this version. Whether the addresses can be found and told apart on the page is shown only by SAL-PL-125e: on the installed build, each of the two addresses should open its own card, from the message and from the plan's entry. | 300324 |  |

## Texts that judged

- review attempt 3: role `6B78692D716DC8E8`, templates `DF5324D104E7C1F4`

## Checks

- check attempt 1: `plans` exited 0
- check attempt 2: `plans` exited 0
- check attempt 3: `plans` exited 0

## Tool calls

- plan attempt 1: `search_files` 42, `read_file` 30, `list_files` 2, `plan_note` 1
- plan attempt 2: `list_files` 3, `read_board` 1, `read_file` 8, `search_files` 27, `delete` 1, `plan_note` 1
- review attempt 1: `read_file` 17, `search_files` 24, `list_files` 2
- plan attempt 3: `read_file` 7, `search_files` 13, `plan_note` 1, 1 refused
- review attempt 2: `read_file` 17, `search_files` 28, `list_files` 1
- plan attempt 4: `list_files` 1, `search_files` 6, `read_file` 3, `plan_note` 1
- review attempt 3: `read_file` 23, `search_files` 37, `list_files` 5

## Session compressions

- plan attempt 1: 1
- plan attempt 3: 1

## Loops

- review back to plan, iteration 1
- review back to plan, iteration 2

## Friction

- refused: plan attempt 3: `search_files` refused once: "Give limit as a whole number of 1 or more."
- review finding: review attempt 3: passed with findings: "- follow-up: Layout's pending-item header line omits the address   `docs/salon/styles/layout.md`, "Where each thing is read and answered", says "Every pending item has one shape: a header with who put it and its kind, …", and `docs/salon/manual/page.md` repeats it. SAL-PL-125c puts the question's address in that header. The step cites `layout.md` in general and updates `page.md`, but does not name this line. The line is not broken: a plan's choice already heads its card "Choice f of SAL-PL-…" through the same `Kind` of `PendingItem.razor`. The builder of SAL-PL-125c can keep to that form, or add the address to the line while `layout.md` is open in the step. - unverified: Plan check and the trial in SAL-PL-125e were not run here   I read the code and the documents and ran nothing. The `plans` check exited with 0 for this version. Whether the addresses can be found and told apart on the page is shown only by SAL-PL-125e: on the installed build, each of the two addresses should open its own card, from the message and from the plan's entry."

## Files reported changed

- `docs/salon/plans/SAL-PL-125-addresses-for-plan-questions.md`
