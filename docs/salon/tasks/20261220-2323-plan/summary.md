---
task: 20261220-2323-plan
address: SAL-TK-634
workflow: plan
stopped: gate
started: 2026-12-20T12:23:31Z
ended: 2026-12-20T12:36:16Z
branch: sal/tk-634
base: 34069fb1ab01acee84d2187de8c7dd4827de651d
tokens: 925971
by-model: claude-opus-5-5=270919, claude-sonnet-5-5=384133
budget: 0
---

# Task 20261220-2323-plan

## Task

> Write the second plan of "Deciding with the Desk": suggested plan 2, "Follow a claim to its evidence", in the table "Suggested plans" of `docs/salon/desk-design.md`. Write a new plan. Build nothing.
>
> ## The result wanted
> At a plan's waiting gate, the person reads a quoted account that makes a claim, such as "the checks passed" or "the keyboard was tried". They ask the Desk about it. The Desk follows the claim from the quotation to the task, the step and the right attempt behind it, with its review and check result. It answers briefly, says what that evidence establishes and what stays unverified or unknown, and the person can open the supporting passage and come back. The design's row says what the person can verify: "Distinguish a passing check from an untested claim. Follow the answer to the right attempt after a restart. Missing evidence stays unknown."
>
> ## Read first
> - `docs/salon/desk-design.md`, all of it. "One return to a gate", "What the Desk can know" and "Boundaries for implementation" bear most on this plan.
> - `docs/salon/plans/SAL-PL-56-ask-about-a-landing.md` (landed), the first plan, which this one extends, and `docs/salon/plan-runs/SAL-PL-56/summary.md`.
> - The account of its last walk, `docs/salon/tasks/20261220-0059-reviewed/summary.md`, above all "Route after" and "Remaining friction".
> - `docs/salon/plans/SAL-PL-54-explain-the-present-system.md` and its run summary; "Explaining a step" in `docs/salon/manual/commands.md`.
> - `docs/salon/concepts/SAL-CN-10-gate.md`; "The Desk" in `docs/salon/manual/server.md`; "Ask about a landing" in `docs/salon/manual/page.md`; `docs/salon/styles/layout.md`.
>
> ## What is there already, to check in the code
> - SAL-PL-56: Ask Desk on a recorded quotation. The Desk is given that one passage, and its reply links back to it. `src/Salon.Core/QuoteSources.cs`, `src/Salon.Engine/GateSources.cs` and `DeskQuestions.cs`, `src/Salon.Host/DeskFeed.cs`, `src/Salon.UI/World/QuoteSourceView.razor`. A conversation is withheld from another checkout that takes over the repository's key.
> - SAL-PL-54: `salon explain` shows an attempt with every start of it, what is recorded, what today's rules say and what is unknown. `src/Salon.Core/StepExplanation.cs`, `src/Salon.Cli/ExplainCommand.cs`.
> - The Desk's tools `task_status` and `task_changes`. `task_status` takes a task and a step, and gives what every attempt of the step said.
>
> Begin, as the design asks, by reproducing the difficulty in the current build: from a question about a quoted account, find out what the Desk can and cannot reach today, and where it has to guess. Put what you found in the plan. Plan only for gaps you can show, and do not plan again what already works.
>
> ## What the plan is to settle
> - How a quotation leads to the task, step and attempt behind it, and what happens when it does not, such as a quotation from a manual or concept, or a step built by several tasks.
> - How the Desk reads the evidence of one attempt: by extending a tool it has or by a new one, sharing the reader that `salon explain` uses. Output is bounded, says when there is more and lets the Desk ask for that part.
> - How one start of an attempt is told from another under the same number, and how the reference stays right after a restart. Use existing identifiers first. A new durable record needs a gap you have shown and a way to read older work.
> - How a check result, a reviewer's verdict, an author's claim and a recorded use of a tool are told apart, so that a passing check is never offered as proof of something nobody tried. Missing, unreadable or conflicting evidence is shown as such.
> - How the reply offers the supporting passage, and where the person opens it and returns from. Links must come from what salon recorded or checked, not from words the model wrote.
> - Access: what the Desk may be given, with no general transcripts, secrets, raw provider requests or call arguments. The rule about another checkout holds for the new evidence too.
> - Reading the reply beside the landing. Today, reading the Desk's reply takes the landing off the screen, and at 390 pixels pressing "Desk" in the panel also shuts the panel. When SAL-PL-56 landed, the person chose to land it like that, with the mend left for a later plan. Ask the person whether the mend belongs in this plan or a later one, with what each would cost.
> - How answers are judged: deterministic tests for references, access and stale sources, and small eval cases (`docs/salon/manual/evals.md`) for the quality of an answer, kept apart.
>
> Ask the person about any of these that are theirs to decide, once you have read the code.
>
> ## Bounds
> - Leave for later plans: comparing revisions of a landing, questions about a numbered plan change, finding the blocking choice and stopping stale acts (suggested plan 3), and the attention list (suggested plan 4).
> - No new agent, no automatic question or paid turn to fill the page, no automatic ranking and nothing from `plugin-design.md`.
> - The Desk advises. Nothing here answers a choice or decides a gate. Reading the evidence and deciding still work when the Desk is busy or paused.
>
> ## Shape
> - Each step is one task that an agent can build and check in one go, with its tests and its part of the manual. Where two steps change the same central file, order them with `after`.
> - The steps of SAL-PL-56 used between 385,346 and 1,278,068 weighted tokens each, and its owner's turns 1,025,952. Size the steps and the budget from that.
> - The territory must hold every file the steps change, including any manual, layout, concept and eval files. Name the files that no territory can reach.
> - End with a gate whose `Read:` lines quote what the person needs to judge the journey.
>
> Done when the plan is written with its territory, steps, gate and verification, states the difficulty you reproduced with the files behind it, and leaves nothing open that the person should have been asked.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| plan | 1 | claude-sonnet-5-5 | asked: I've saved the draft plan, note and report, and I'm wrapping up now.  The draft of `SAL-PL-57` is at `docs/salon/plans/SAL-PL-57-follow-a-claim-to-its-evidence.md`, and it needs your answers before it can be finished.  **The difficulty:** when you ask the Desk about a quoted account, it gets the passage but not the task, step or attempt behind it. salon knows these when it makes the quote and doesn't keep them. The Desk then has to guess, and its task status tool doesn't list checks that passed.  **Done:** the draft records that difficulty with the files behind it, what already works, and my own design choices.  **Left undone:** the steps, gate and verification aren't written. They depend on four choices (I recommend option a in each):  \| Choice \| Question \| \|---\|---\| \| 147 \| Is reading the Desk's reply beside the landing mended in this plan or a later one? \| \| 148 \| Does the Desk read evidence through a new tool or an extended `task_status`? \| \| 149 \| Should the Desk's file tools still be able to open raw task logs? \| \| 154 \| How are the quality of its answers judged? \|  Once you answer, the next run writes the steps, gate and verification. The plan note holds the intended steps so that work isn't redone.  **Not verified:** - I traced the difficulty through the code and didn't run it against a live Desk. - The Desk appears able to read raw task logs, including transcripts and call arguments. I didn't try this, or check the Codex provider. | 203232 | 35aa5693 |
| plan | 2 | claude-sonnet-5-5 | passed: `SAL-PL-57` is now a complete plan, with your four answers recorded under "Decided". It is at `docs/salon/plans/SAL-PL-57-follow-a-claim-to-its-evidence.md`, and no code changed.  **The difficulty:** when you ask the Desk about a quoted account, it gets the passage but not the task, step or attempt behind it. salon knows these when it makes the quote and doesn't keep them. The Desk then has to guess, and its `task_status` tool doesn't list checks that passed. Reading the reply also takes the landing off the screen. The plan lists the files behind each point.  **Steps:**  \| Step \| What it does \| \|---\|---\| \| `SAL-PL-57a` \| Keeps the task and attempt each quoted account came from \| \| `SAL-PL-57b` \| Adds the Desk's `step_evidence` tool \| \| `SAL-PL-57c` \| Puts evidence buttons on the Desk's reply \| \| `SAL-PL-57d` \| Adds an "Evidence" button beside an account quotation, which needs no agent turn \| \| `SAL-PL-57e` \| Keeps the landing in view while you read the reply \| \| `SAL-PL-57f` \| Adds eval cases that check the reply's words \| \| `SAL-PL-57g` \| Walks the whole journey and mends what gets in the way \| \| `SAL-PL-57h` \| Gate: you judge the journey \| \| `SAL-PL-57j` \| You run the new eval cases, which spends tokens \|  **Choices I made that you might want to change at approval:** - **Eval timing:** you run the eval cases after the gate, on the merged build, so their results don't inform the gate. - **Drafts:** after you send a question, the bar stays on the Desk. A draft you had written to someone else is kept out of that box until the bar turns back to them. - **Task logs:** as you chose, the Desk's file tools can still open them, including transcripts and call arguments.  **Left undone:** the plan gives the Desk no way to read the landing's own checks. `step_evidence` covers only a task's checks, which say nothing about the commit you're approving. The page already shows the landing's checks.  **Not verified:** - I traced the difficulty through the code and the account of `SAL-PL-56e`, and didn't put a question to a running Desk. - I didn't try whether the Desk can actually open raw task logs, or check the Codex provider. - I haven't run `salon plan check`; salon runs it next. | 135420 | 50061cfe |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | failed: - to fix: TaskView does keep two starts of one attempt apart   "The difficulty" says: "`TaskView` holds one attempt for each number, so two starts under one number are not told apart." The code does otherwise. On every `StepStarted`, `src/Salon.Core/TaskView.cs:428-430` calls `step.Start(new AttemptBuilder { Number = x.Attempt, ... })`, and `StepBuilder.Start` (about line 849) marks an unfinished earlier one `Interrupted` and always does `Attempts.Add(attempt)`. Two starts under one number are therefore two `AttemptView`s with the same `Number`, and `Desk.StepStatus` prints both, as "Attempt 1: interrupted" and "Attempt 1: passed". The gap that is real is narrower: `task_status` gives both the same label and no `StepStarted` number, so a start cannot be named or referred to. State that instead. It is the gap SAL-PL-57b and SAL-PL-57c mend, so their scope need not change. - to fix: Desk eval cases score more than which tool is called   "What is there already" says: "Desk eval cases score only which tool is called (`src/Salon.Eval/Cases/README.md`)." `Expectation.Says` already exists: with `expect.call`, each listed text must be in what that call was given (`src/Salon.Eval/ProbeCases.cs:24-27`, judged in `ProbeRunner.Judge`, `src/Salon.Eval/ProbeRunner.cs:251`; the same README says so under `expect.says`). `PreparedProbe` refuses it only where `expect.call` is missing, not for a Desk's case. What is missing is any judgement of the reply's words. Correct the claim. Have SAL-PL-57f say how its new words for the reply stand apart from the existing `says`, which is about a call's arguments, so that the author does not reuse or collide with that name. - to fix: SAL-PL-57a leaves out server.md   SAL-PL-57a changes what the Desk is told with a question ("tells the Desk the origins, or why there are none"), but names only `docs/salon/concepts/SAL-CN-10-gate.md` to update. `docs/salon/manual/server.md`, "A question about a quoted passage", describes exactly this: "The Desk is given the question, and apart from it the passage from the plan's log: its source, plan, gate and commit, and how much was cut." That sentence is incomplete once the step lands. Add `docs/salon/manual/server.md` to the documents the step updates. The file is already in the territory. - to fix: SAL-PL-57b leaves out evals.md   SAL-PL-57b adds `step_evidence` to `ProbeTools.Reading`, so a call of it is not scored, and names only `docs/salon/manual/server.md` to update. `docs/salon/manual/evals.md`, under "Commands", lists the unscored tools by name ("Not scored are the tools that only tell the agent something (`list_tasks`, `task_status`, ...)"), and the cases' README sends its reader to that list. SAL-PL-57f updates `evals.md`, but for the new expectations, and does not mention the list. Have SAL-PL-57b update the list in `docs/salon/manual/evals.md`. SAL-PL-57f comes after SAL-PL-57b, so the two do not clash over the file. - to fix: Steps c, d and e have sentences with no subject   These sentences are not whole, as each has a verb and no subject. SAL-PL-57c: "Changes `src/Salon.Core`, `src/Salon.Engine`, `src/Salon.Host` and `src/Salon.UI`." SAL-PL-57d: "Keeps \"What the person reads or starts stays on the page\" in `docs/salon/styles/layout.md`; updates that file and `docs/salon/manual/page.md`." SAL-PL-57e: "Changes `src/Salon.UI` and `src/Salon.Mock`.", "Follows \"The command bar\" and \"Width\" ..." and "Updates `docs/salon/manual/page.md`, ...". Write them with "The step" as subject, or as instructions ("Update ..."), as SAL-PL-57a and SAL-PL-57b do. - unverified: Evidence in a running Desk and in the page   I read the code and documents only. I did not run a Desk, try whether its `Read`, `Glob` and `Grep` open a task's `events.jsonl`, or look at the page for the loss of the landing after Send. For the last I relied on the account and review of SAL-TK-632, which do say it. - follow-up: evals.md already omits plan_changes   `ProbeTools.Reading` holds `Desk.ReadPlanChanges` (`plan_changes`), and the list of unscored tools in `docs/salon/manual/evals.md` does not. Whoever adds `step_evidence` to that list can add `plan_changes` at the same time. | 323236 |  |
| plan | 3 | claude-sonnet-5-5 | passed: `SAL-PL-57` is a complete plan at `docs/salon/plans/SAL-PL-57-follow-a-claim-to-its-evidence.md`, with your four answers recorded under "Decided". No code changed.  **The difficulty:** when you ask the Desk about a quoted account, it gets the passage but not the task, step or attempt behind it. salon knows these when it makes the quote and doesn't keep them, so the Desk has to guess. Its `task_status` tool doesn't list checks that passed, and can't name one start of an attempt apart from another. Reading the reply also takes the landing off the screen. The plan lists the files behind each point.  **Steps:**  \| Step \| What it does \| \|---\|---\| \| `SAL-PL-57a` \| Keeps the task and attempt each quoted account came from \| \| `SAL-PL-57b` \| Adds the Desk's `step_evidence` tool \| \| `SAL-PL-57c` \| Puts evidence buttons on the Desk's reply \| \| `SAL-PL-57d` \| Adds an "Evidence" button beside an account quotation, which needs no agent turn \| \| `SAL-PL-57e` \| Keeps the landing in view while you read the reply \| \| `SAL-PL-57f` \| Adds eval cases that check the reply's words \| \| `SAL-PL-57g` \| Walks the whole journey and mends what gets in the way \| \| `SAL-PL-57h` \| Gate: you judge the journey \| \| `SAL-PL-57j` \| You run the new eval cases, which spends tokens \|  **This attempt:** I fixed the review's five points. The plan now describes `task_status` and the existing eval expectations correctly, adds the two manual updates that `SAL-PL-57a` and `SAL-PL-57b` had missed, and rewrites the sentences that had no subject.  **Choices I made that you might want to change at approval:** - **Eval timing:** you run the eval cases after the gate, on the merged build, so their results don't inform the gate. - **Drafts:** after you send a question, the bar stays on the Desk. A draft you had written to someone else is kept out of that box until the bar turns back to them. - **Task logs:** as you chose, the Desk's file tools can still open them, including transcripts and call arguments.  **Left undone:** the plan gives the Desk no way to read the landing's own checks. `step_evidence` covers only a task's checks, which say nothing about the commit you're approving. The page already shows the landing's checks.  **Not verified:** - I traced the difficulty through the code and the account of `SAL-PL-56e`, and didn't put a question to a running Desk. - I didn't try whether the Desk can actually open raw task logs, or check the Codex provider. - I haven't run `salon plan check`; salon runs it next. | 45481 | 39621b2d |
| check | 2 | driver | passed: checks passed | 0 |  |
| review | 2 | claude-opus-5-5 | passed: - follow-up: SAL-PL-57c will probably touch Salon.Mock too   SAL-PL-57c lists `src/Salon.Core`, `src/Salon.Engine`, `src/Salon.Host` and `src/Salon.UI` as what it changes. If the evidence dialog reads through a new member of `IWorldFeed`, as `QuoteSourceView` does for a quotation, `MockWorld` (`src/Salon.Mock/MockWorld.cs:12`) implements that interface and needs the member, or a default, for the build to pass. The territory holds `src/Salon.Mock/**`, and the other steps that change the mock (SAL-PL-57e and SAL-PL-57g) come after SAL-PL-57c, so nothing clashes. The brief for SAL-PL-57c can name the folder. - follow-up: evals.md also omits plan_changes   `ProbeTools.Reading` (`src/Salon.Eval/ProbeTools.cs:22`) holds `plan_changes`, and the list of unscored tools under "Commands" in `docs/salon/manual/evals.md` does not. SAL-PL-57b edits that list to add `step_evidence` and can add `plan_changes` with it. - unverified: The difficulty in a running Desk and in the page   I checked the difficulty against the code (`GateQuoting.SaidBy`, `QuoteSources.Evidence`, `Desk.StepStatus`, `StepSelection.Select`) and the summary of SAL-TK-632. I put no question to a Desk, did not try whether its `Read`, `Glob` and `Grep` open a task's `events.jsonl`, and did not look at the page for the loss of the landing after Send. The plan says itself that nothing was run. | 218602 |  |

## Texts that judged

- review attempt 2: role `FB884D7982AAA63A`, templates `69C1F07D949D5FB8`

## Checks

- check attempt 1: `plans` exited 0
- check attempt 2: `plans` exited 0

## Tool calls

- plan attempt 1: `read_file` 33, `search_files` 36, `list_files` 2, `plan_note` 1, 3 refused
- plan attempt 2: `list_files` 2, `read_file` 18, `search_files` 17, `plan_note` 1
- review attempt 1: `read_file` 23, `search_files` 16, `list_files` 1
- plan attempt 3: `list_files` 1, `read_file` 5, `search_files` 6, `plan_note` 1, 1 refused
- review attempt 2: `read_file` 16, `search_files` 19

## Session compressions

- plan attempt 1: 1

## Loops

- review back to plan, iteration 1

## Friction

- refused: plan attempt 1: `read_file` refused once: "Choose part (optionally whole), line with lines, or after or offset with count."
- refused: plan attempt 1: `search_files` refused 2 times: "Give up to 16 terms, before and after from 0 to 20, a positive limit and up to 200 characters for include."
- refused: plan attempt 3: `search_files` refused once: "Give up to 16 terms, before and after from 0 to 20, a positive limit and up to 200 characters for include."
- review finding: review attempt 2: passed with findings: "- follow-up: SAL-PL-57c will probably touch Salon.Mock too   SAL-PL-57c lists `src/Salon.Core`, `src/Salon.Engine`, `src/Salon.Host` and `src/Salon.UI` as what it changes. If the evidence dialog reads through a new member of `IWorldFeed`, as `QuoteSourceView` does for a quotation, `MockWorld` (`src/Salon.Mock/MockWorld.cs:12`) implements that interface and needs the member, or a default, for the build to pass. The territory holds `src/Salon.Mock/**`, and the other steps that change the mock (SAL-PL-57e and SAL-PL-57g) come after SAL-PL-57c, so nothing clashes. The brief for SAL-PL-57c can name the folder. - follow-up: evals.md also omits plan_changes   `ProbeTools.Reading` (`src/Salon.Eval/ProbeTools.cs:22`) holds `plan_changes`, and the list of unscored tools under "Commands" in `docs/salon/manual/evals.md` does not. SAL-PL-57b edits that list to add `step_evidence` and can add `plan_changes` with it. - unverified: The difficulty in a running Desk and in the page   I checked the difficulty against the code (`GateQuoting.SaidBy`, `QuoteSources.Evidence`, `Desk.StepStatus`, `StepSelection.Select`) and the summary of SAL-TK-632. I put no question to a Desk, did not try whether its `Read`, `Glob` and `Grep` open a task's `events.jsonl`, and did not look at the page for the loss of the landing after Send. The plan says itself that nothing was run."

## Files reported changed

- `docs/salon/plans/SAL-PL-57-follow-a-claim-to-its-evidence.md`
