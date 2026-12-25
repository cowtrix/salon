---
task: 20261225-0041-reviewed
address: SAL-TK-838
workflow: reviewed
stopped: gate
started: 2026-12-24T13:41:29Z
ended: 2026-12-24T16:57:26Z
branch: sal/tk-838
base: 46df8e0e1d650e6e0576909f25ad1a2b464599f1
tokens: 789090
by-model: claude-opus-5-6=188783, claude-sonnet-5-6=411524
budget: 0
---

# Task 20261225-0041-reviewed

## Task

> Have a plan's owner read less before it briefs a step whose approved line already says what the brief would.
>
> Why. An owner writes a brief for each step that is ready. On 24 and 25 December 2026 the first turn of four owners read 24, 17, 39 and 13 files with `Read`, and took 852,479, 352,653, 467,106 and 457,551 input tokens, most of them from the cache (the turn with 39 files wrote two briefs). The owner of SAL-PL-80 had used about 418,000 weighted tokens before any step of its plan was merged, against 144,880 allowed to the owner for the whole plan. The step's task then reads the same files again. A cause is in the owner's text: `src/Salon.Core/Texts/owner-tool-brief.md` says "Name only files that you have read", so to name a file an owner must read the file. Yet many step lines now name the files, members, tests to copy and faults to catch, in the line and its `Files:` items, and salon adds the approved line to the brief (`Owner.Briefed`).
>
> The user, 2026-12-25, agreed to this change: an owner may name the files that the step lists without reading them; it reads code only where something has changed since the plan was approved, or where the step leaves something open; and a short brief will do for the rest.
>
> What must not be lost. SAL-PL-61 (`docs/salon/plans/`, "What each of the three writes") put that sentence in on purpose. Its figures: attempts whose brief named more of the files that the attempt then read went with fewer compressed sessions. It says that this does not show a cause. So a brief must still name the starting files, with the reason for each. What changes is that a file named in the step's approved line or its `Files:` item may be named without being read. A file that the line does not name is still named only after the owner has read it. The owner still catches what a line leaves open or what merged work has made untrue: that is what its reading is for.
>
> What is wanted
> - The owner's text for `brief` says when to read and when not to, in short plain rules that keep `docs/salon/styles/language.md` and `TextRulesTests`. It says that the brief does not repeat the line, as the step's task is given the line too. It names what is worth reading: a file of the step that a task merged since the plan's approval has changed, and a point that the line leaves open or that looks wrong.
> - Find out whether the owner can tell which files have changed since the approval without reading each one. If what it is told when a step is ready (`Owner.ReadyText`) does not say, and salon can say it cheaply from what it already holds, add it there: the files of the step's `Files:` item that tasks of this plan, or a take-in of the repository's branch, have changed since the approval. If that is not a small change, do not build it, and say so in your account.
> - Look at whether the same sentence in `owner-tool-mend.md` should change. A mend has no approved line that names files, so the answer may be no. The texts of the Desk (`desk.md`) and the planner (`plan.md`) and the shared `brief-rule.md` are not changed.
> - Say in your account whether an owner whose conversation began before the change is given the new text at its next turn, and what in the code decides that.
>
> Evals. `src/Salon.Eval/Cases/owner/brief` holds the cases of an owner's brief. Add or change cases so that they show, scored as the other cases are: an owner given a detailed line that names its files briefs it, and an owner whose line has been made untrue by merged work still finds that. If a probe cannot score how much was read, say so; do not build a new kind of score for it. You cannot run an eval inside a task. The user's session runs them, and compares old and new briefs of the same steps, before the user decides at the gate. Give in your account the exact command for each case.
>
> How to tell that it is done. The build and the first tier pass. A test, copied from the nearest test of `Owner.ReadyText`, covers what `ReadyText` gained, if anything. Write no test of the words of a text.
>
> You cannot write under `docs/`. Say in your account what `docs/salon/concepts/SAL-CN-12-plan-owner.md` should now say, if anything.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-6 (high) | passed: A plan's owner may now name the files a ready step lists without reading them. It reads code only where something has changed or the step leaves something open. The build passes, and so does the first tier of the Core, Engine, Host and Eval tests; I didn't run the other test projects in full, so the check step covers those. No eval has been run.  **What changed** - **The owner's text (`owner-tool-brief.md`):** "Name only files that you have read" is replaced by short rules on when to read and when not to. It says not to repeat the step's line, and still to name the starting files. - **The "step is ready" message:** it didn't say which files had changed, and adding that was a small change. It now lists the files of the step's `Files:` items that differ from where the plan's branch was cut, or says that none do. For a part, the part's and the step's items both count. - **Which changes count:** merged tasks, merges of the repository's branch and your own commits on the plan's branch. A step added by a later plan change may list some changes made before it was written, so it errs towards reading. - **Mends:** `owner-tool-mend.md` is unchanged, because a mend has no approved line naming files. `desk.md`, `plan.md` and `brief-rule.md` are unchanged too. - **Tests:** one new test in Core and one in the engine for the changed files.  **Owners already in a conversation** get the new text at their next turn, once the server runs this build. `OwnerRoom` rebuilds the owner's standing text, and `ConversationHost.TurnAsync` compares its mark with the last turn's. Where they differ, `Conversation.Message` sends the whole new text, saying it replaces the old one.  **Evals.** I added a pair, `owner/named`, with the same detailed line in both cases: - **`current`:** merged work left the listed files alone, and the owner should brief the step. - **`untrue`:** merged work moved the sum into `PriceCalculator`, and the owner must say so.  A probe can't score how much was read; the tokens each case takes are only a rough stand-in. Run these from this branch's root, since the cases come with the build:  ``` dotnet run --project src/Salon.Cli -- eval probes owner/named/current --provider claude-code --model steward --budget 1000000 dotnet run --project src/Salon.Cli -- eval probes owner/named/untrue --provider claude-code --model steward --budget 1000000 dotnet run --project src/Salon.Cli -- eval probes owner/brief/ready --provider claude-code --model steward --budget 1000000 dotnet run --project src/Salon.Cli -- eval probes owner/brief/waiting --provider claude-code --model steward --budget 1000000 ```  To run the old text on the same cases, restore `owner-tool-brief.md` from `main` and run them again; the new ready message stays in place. The results don't keep the words of a brief, so comparing old and new briefs needs the provider's session records or real owner turns.  **For `SAL-CN-12`** (I can't write under `docs/`), add under "A ready step is put to the owner":  > Salon says which files of the step's `Files:` items differ between the commit the plan's branch was cut at and the branch now. The owner may name a file that the line or a `Files:` item names without reading it. It reads code where a listed file has changed, where merged work may have touched a named file that salon says nothing of, or where the line leaves a point open or looks wrong. | 338695 | 84072787 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-6 (high) | failed: - to fix: A changed file named only in the line goes unread   `src/Salon.Core/Texts/owner-tool-brief.md` lets an owner name, unread, any file that the line or its `Files:` item names. `Owner.ReadyText` tells of changes to the `Files:` item's files only. By `plan.md` ("The files of a step") that item lists the files the step changes, so a test to copy or code to call may stand in the line alone. SAL-PL-80a, for one, tells its tests to copy `DeleteFilesTests`, and its `Files:` item does not list that file.      For such a file the text gives no reason to read. The fallback, "Where salon says nothing of changed files, read a named file that a merged task may have changed", applies only where salon is silent altogether. Here salon has said "No file that the step's `Files:` item lists has changed" or listed others, so the owner goes on to "Where nothing has changed and the line leaves nothing open, read no code for the brief". A line made untrue by merged work to a file outside its `Files:` item is then briefed as it stands, which the task says must not be lost.      The author's own words for SAL-CN-12 give the wider rule: read "where merged work may have touched a named file that salon says nothing of". The template should say that: make the condition about the named file and not about whether salon spoke, for example "Where the line names a file that the `Files:` item does not list, and a merged task may have changed the file, read the file", and keep the case of a step with no `Files:` item. No eval case covers this, as in `owner/named/untrue` the changed `Quoter.cs` is in the `Files:` item. - to fix: The cases' README does not tell of `changed`   `SaidLine.Changed` is a new field of the case format, used by both `owner/named` cases. `src/Salon.Eval/Cases/README.md`, which `docs/salon/manual/evals.md` names as saying what each kind of case holds, still lists only `ready` and `event` under "What salon says to an owner". Add there that `changed` goes with `ready`, holds the paths that differ between the plan's base and its branch, and is told only as far as the step's `Files:` items list them. Say too that leaving it out for a step with a `Files:` item makes salon say that none of its files changed. A case written without knowing this would tell the owner something untrue. The file is under `src/`, so the step may write it. - unverified: No eval of the new brief text has been run   Whether an owner reads less, and still finds the untrue line in `owner/named/untrue`, is not shown by anything yet. The tests show only that both cases load and build their text. The four commands in the author's account have the form `salon eval probes` takes, and `steward` is a model entry of `docs/salon/salon.json`; I did not run them. | 258848 |  |
| implement | 2 | claude-sonnet-5-6 (high) | passed: Both review findings are fixed and I'm writing up the account now.  A plan's owner may now name the files a ready step's line or `Files:` items list without reading them, and reads code only where needed. The build passes. The selected owner, plan, eval-case and text-rule tests pass too. No eval has been run.  **What changed** - **The owner's text (`owner-tool-brief.md`):** "Name only files that you have read" is replaced by these rules:   - A file named in the line or a `Files:` item may be named unread. Any other file must still be read first.   - A listed file that salon says has changed is read.   - Salon only reports changes to `Files:` item files. A named file it says nothing of is read where merged work may have changed it. This covers the review's case of a test to copy that only the line names.   - A point the line leaves open or gets wrong is settled by reading the code.   - The brief still names the starting files and doesn't repeat the line. - **The "step is ready" message:** it didn't say which files had changed, and adding that was a small change. It now lists the `Files:` items' files that differ from where the plan's branch was cut, or says none do. For a part, the part's and the step's items both count. - **Which changes count:** merged tasks, merges of the repository's branch and your own commits on the plan's branch. A step added by a later plan change may list some changes made before it was written, so it errs towards reading. - **Cases README:** it now describes the `changed` field, including what salon says when it's left out. - **Tests:** one new test in Core and one in the engine for the changed files. - **Unchanged:** `owner-tool-mend.md`, because a mend has no approved line naming files. `desk.md`, `plan.md` and `brief-rule.md` are also as they were.  **Owners already in a conversation** get the new text at their next turn, once the server runs this build. `OwnerRoom` rebuilds the owner's standing text, and `ConversationHost.TurnAsync` compares its mark with the last turn's. Where they differ, `Conversation.Message` sends the whole new text, saying it replaces the old one.  **Evals**  I added a pair, `owner/named`, with the same detailed line in both cases: - **`current`:** merged work left the listed files alone, and the owner should brief the step. - **`untrue`:** merged work moved the sum into `PriceCalculator`, and the owner must say so.  A probe can't score how much was read; the tokens each case takes are only a rough stand-in. Run these from this branch's root, since the cases come with the build:  ``` dotnet run --project src/Salon.Cli -- eval probes owner/named/current --provider claude-code --model steward --budget 1000000 dotnet run --project src/Salon.Cli -- eval probes owner/named/untrue --provider claude-code --model steward --budget 1000000 dotnet run --project src/Salon.Cli -- eval probes owner/brief/ready --provider claude-code --model steward --budget 1000000 dotnet run --project src/Salon.Cli -- eval probes owner/brief/waiting --provider claude-code --model steward --budget 1000000 ```  To run the old text on the same cases, restore `owner-tool-brief.md` from `main` and run them again; the new ready message stays in place. The results don't keep the words of a brief, so comparing old and new briefs needs the provider's session records or real owner turns.  **Left undone and not verified** - **No eval for a file only the line names:** neither `owner/named` case tries merged work changing such a file. A second pair of cases would cover it. - **Tests not run this time:** I didn't rerun the whole first tier after the text and README edits, so the check step covers that.  **For `SAL-CN-12`** (I can't write under `docs/`), add under "A ready step is put to the owner":  > Salon says which files of the step's `Files:` items differ between the commit the plan's branch was cut at and the branch now. The owner may name a file that the line or a `Files:` item names without reading it. It reads a listed file that has changed, and a named file that salon says nothing of where merged work may have changed it. It also reads where the line leaves a point open or looks wrong. | 72829 | 2f77bf74 |
| check | 2 | driver | passed: checks passed | 0 |  |
| review | 2 | claude-opus-5-6 (high) | passed: - unverified: The new brief text has not been run in any eval   Nothing yet shows that an owner reads less, or that it still finds the moved sum in `owner/named/untrue`. The tests show only that the two `owner/named` cases load and build their text. I did not run the four `eval probes` commands in the author's account. A probe scores the call and the word `PriceCalculator`, not the files read, so whether owners read less has to be judged from the tokens or from session records before the gate. - follow-up: No eval case for a changed file only the line names   `owner-tool-brief.md` now tells the owner to read a named file that salon says nothing of, where merged work may have changed it. In `owner/named/untrue` the changed `Quoter.cs` is in the `Files:` item, so neither case tries this rule. A case whose line names a test to copy outside its `Files:` item, changed by a merged task, would show whether owners follow it. - follow-up: SAL-CN-12 should tell of the changed files   `docs/salon/concepts/SAL-CN-12-plan-owner.md` does not yet say that salon names the changed files of a step's `Files:` items, nor when an owner may name a file unread. The step could not write under `docs/`. The paragraph in the author's account agrees with the code and the template, and can be added as it stands. | 118718 |  |

## Texts that judged

- review attempt 2: role `32AC211DC710CBE4`, templates `3553F84D2A70BF19`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 10,381 tests passed
- check attempt 2: `build` exited 0: passed
- check attempt 2: `test` exited 0: 10,381 tests passed

## Tool calls

- implement attempt 1: `search_files` 46, `list_files` 3, `read_file` 49, `build` 1, `test` 6, 1 refused
- review attempt 1: `read_file` 20, `search_files` 18, `list_files` 1, `test` 1, 2 refused
- implement attempt 2: `search_files` 8, `read_file` 13, `list_files` 2, `build` 1, `test` 1, 1 refused
- review attempt 2: `read_file` 6, `search_files` 6, `list_files` 1, `test` 1

## Session compressions

- implement attempt 1: 1

## Loops

- review back to implement, iteration 1

## Friction

- waited: 46 min in all to start or for the machine's resources
- refused: implement attempt 1: `search_files` refused once: "Give up to 16 terms, before and after from 0 to 20, a positive limit and up to 200 characters for include."
- refused: review attempt 1: `search_files` refused once: "Give up to 16 terms, before and after from 0 to 20, a positive limit and up to 200 characters for include."
- refused: review attempt 1: `read_file` refused once: "Choose part (optionally whole), line with lines, or after or offset with count."
- refused: implement attempt 2: `search_files` refused once: "Give up to 16 terms, before and after from 0 to 20, a positive limit and up to 200 characters for include."
- review finding: review attempt 2: passed with findings: "- unverified: The new brief text has not been run in any eval   Nothing yet shows that an owner reads less, or that it still finds the moved sum in `owner/named/untrue`. The tests show only that the two `owner/named` cases load and build their text. I did not run the four `eval probes` commands in the author's account. A probe scores the call and the word `PriceCalculator`, not the files read, so whether owners read less has to be judged from the tokens or from session records before the gate. - follow-up: No eval case for a changed file only the line names   `owner-tool-brief.md` now tells the owner to read a named file that salon says nothing of, where merged work may have changed it. In `owner/named/untrue` the changed `Quoter.cs` is in the `Files:` item, so neither case tries this rule. A case whose line names a test to copy outside its `Files:` item, changed by a merged task, would show whether owners follow it. - follow-up: SAL-CN-12 should tell of the changed files   `docs/salon/concepts/SAL-CN-12-plan-owner.md` does not yet say that salon names the changed files of a step's `Files:` items, nor when an owner may name a file unread. The step could not write under `docs/`. The paragraph in the author's account agrees with the code and the template, and can be added as it stands."

Said by agents, in their own words:

- implement attempt 1:
  > The `test` tool queued for the machine's memory and processors: two calls returned after 5 minutes each without starting, about 15 minutes of waiting in a step with a 30 minute limit. Telling a step its expected wait, or not counting queue time against the limit, would help.

## Files reported changed

- `src/Salon.Core/Owner.cs`
- `src/Salon.Core/Texts/owner-tool-brief.md`
- `src/Salon.Engine/OwnerNews.cs`
- `src/Salon.Eval/Cases/README.md`
- `src/Salon.Eval/Cases/owner/named/current.case.json`
- `src/Salon.Eval/Cases/owner/named/current/data/surcharges.csv`
- `src/Salon.Eval/Cases/owner/named/current/docs/salon/plans/EXA-PL-1-example.md`
- `src/Salon.Eval/Cases/owner/named/current/docs/salon/tasks/20261201-0901-cents/summary.md`
- `src/Salon.Eval/Cases/owner/named/current/src/Parcel/QuoteCommand.cs`
- `src/Salon.Eval/Cases/owner/named/current/src/Parcel/Quoter.cs`
- `src/Salon.Eval/Cases/owner/named/current/src/Parcel/RateTable.cs`
- `src/Salon.Eval/Cases/owner/named/current/tests/Parcel.Tests/QuoterTests.cs`
- `src/Salon.Eval/Cases/owner/named/untrue.case.json`
- `src/Salon.Eval/Cases/owner/named/untrue/data/surcharges.csv`
- `src/Salon.Eval/Cases/owner/named/untrue/docs/salon/plans/EXA-PL-1-example.md`
- `src/Salon.Eval/Cases/owner/named/untrue/docs/salon/tasks/20261201-0901-cents/summary.md`
- `src/Salon.Eval/Cases/owner/named/untrue/src/Parcel/PriceCalculator.cs`
- `src/Salon.Eval/Cases/owner/named/untrue/src/Parcel/Quoter.cs`
- `src/Salon.Eval/Cases/owner/named/untrue/src/Parcel/RateTable.cs`
- `src/Salon.Eval/Cases/owner/named/untrue/tests/Parcel.Tests/QuoterTests.cs`
- `src/Salon.Eval/PreparedProbe.cs`
- `src/Salon.Eval/ProbeCases.cs`
- `tests/Salon.Core.Tests/PlanScheduleTests.cs`
- `tests/Salon.Engine.Tests/OwnerNewsTests.cs`
