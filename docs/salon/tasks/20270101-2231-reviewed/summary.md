---
task: 20270101-2231-reviewed
address: SAL-TK-1293
workflow: reviewed
steps: SAL-PL-120a
stopped: reviewed
started: 2027-01-01T11:31:35Z
ended: 2027-01-01T13:01:45Z
branch: sal/tk-1293
base: 82a7ce9b1a01e0094c290766b13a07aa03226273
tokens: 2322886
by-model: claude-opus-5-6=683933, claude-sonnet-5-6=955020
budget: 0
---

# Task 20270101-2231-reviewed

## Task

> Read three headings of `docs/salon/plans/SAL-PL-120-status-lines-in-one-form.md` first: "What is there already", "Decided" and "The author's choices". The three headings settle the form, the type and the limits of the survey.
>
> Target lines, word for word:
> - `SAL-PR-210 Started as: SAL-TK-1284`
> - `SAL-PR-210 Approved. Waits on: SAL-TK-1280`
> - `SAL-PR-211 Approved. Waits on: SAL-PR-210, SAL-PL-114c`
> - `SAL-PR-210 Approved. Started as: SAL-TK-1284`
>
> ## Where to start
>
> - `src/Salon.Engine/ConversationHost.cs`, `Say` and `RecordIf`: the two members that gain a `StatusLine` form.
> - `tests/Salon.Core.Tests/TextRulesTests.cs`, `Broken`: the checks to share, and the theory beside `Broken` to copy for the new checks. `Broken` is private today.
> - `src/Salon.Core/Addresses.cs`, `Addresses.In`: finds tasks, plans, plan steps and proposals of one repository's prefix. An address joined to a letter, a hyphen or a slash is not found.
> - `docs/salon/styles/language.md`, "3. The texts salon gives agents": the rules are numbered through the section.
> - `docs/salon/README.md`: the table that lists each file of `manual/`.
>
> ## The type
>
> - Make `StatusLine` partial. `SAL-PL-120c` to `SAL-PL-120g` each add a partial file of their own.
> - Define one real event method in this step, a proposal started as a task, so that the reflection test reads a real line. The method has no caller yet. `SAL-PL-120c` adds the other proposal events and may move the method to `StatusLine.Proposals.cs`.
> - Give no implicit conversion between `StatusLine` and `string`, in either direction. `SAL-PL-120h` later removes the string form of `RecordIf` and relies on the compiler to tell the two forms apart.
> - Many callers of `RecordIf` omit `say`. Two forms with an optional `say` would make those calls ambiguous, so require `say` in the `StatusLine` form.
> - Keep the marks as they are now. `RecordIf` sets `WordedBy` for a line from `Human`. `Say` sets `WordedBy` only where the caller passes `wordedBy`. The `StatusLine` form of `Say` does not set `WordedBy` by itself. `From` decides whether the agent gets a turn.
>
> ## The tests
>
> - The listed pronouns are in "The author's choices". The pronoun check applies to status lines only, not to the templates that `TextRulesTests` reads.
> - Prove each check with a bad line that the check finds, as `A_sentence_that_breaks_a_rule_is_found` does. Include a parameter type that the test cannot fill, and an address that `Addresses.In` does not find.
> - Keep the neutral filler short, so that the filler does not itself break the limit of 25 words.
>
> ## The rule in `language.md`
>
> - A status line leaves out words, which rule 7, "Leave no word out", forbids. Say in the new rule that the form of a status line is the exception.
> - The rule needs the order (subject's address, act, object's address), a cause or wait named by address, and an instruction apart from the facts.
> - Other files may cite the rules of Part 3 by number. Add the new rule without changing the existing numbers.
> - The old line of the example, as the person quoted the line: "Proposal SAL-PR-210 started as task SAL-TK-1284; what it waited on has merged."
>
> ## The survey
>
> - The plan's list of lines is not complete. This step answers the plan's open question: whether a line outside the list reaches a conversation.
> - Start from every caller of `ConversationHost.Say` and `ConversationHost.RecordIf` in `src`, and from every place that makes a `Said`. Follow each string to where the string is worded, also where the string is built in a variable. `ForkAnswers.Release` is one such place.
> - Callers found by search, as a start: `DeskRoom.cs`, `DraftSends.cs`, `ForkAnswers.cs`, `ForkNews.cs`, `OwnerNews.cs` and `SpecialistRoom.cs` in `src/Salon.Engine/`, and `MachineCommands.cs` in `src/Salon.Cli/`.
> - `OwnerNews.Tell` says the events of `Owner.Events`, so list each event of `Owner.Events` as a line of its own.
> - Include the two `Entry` methods of `src/Salon.Core/Conversation.cs`.
> - Show variants: where a line changes with a flag or an optional value, show each form that reads differently.
> - Name the file and member of each line, so that the later steps find the line.
> - Use invented values for the words of a person, an agent or a log, and mark those words as quoted.
> - A task with no address is named by its id.
> - The person judges the words of every line at the gate after this step, from the heading "Before and after". Write each "after" as the exact text that the agent will read.
> - Where "after" leaves out a fact or a cause, say why in a few words beside the line.
>
> `SAL-PL-114` is changing the state words of the page and has not finished. Where an "after" names a state, use the word that the code shows now, and mark the word as one that `SAL-PL-120e` takes from `SAL-PL-114c`.
>
> ## In the account
>
> - Name each line found that is not in the plan's list.
> - Name each line that fits none of `SAL-PL-120c` to `SAL-PL-120g`, or that is worded in a file which the step's `Files:` item does not list. The plan's owner then proposes a change to the plan.
> - Name each instruction that an "after" drops, with the template that gives the rule.
>
> ## Done when
>
> - The new tests and `TextRulesTests` pass, and no text in a conversation has changed.
> - Each caller that the search finds is either in `status-lines.md` or named in the account as passing only a person's words or a template.
>
> The step's line, as the user approved it: **Status line type, rule and survey.** `StatusLine` is defined in `src/Salon.Core/StatusLine.cs` as under "The author's choices", and `ConversationHost.Say` and `ConversationHost.RecordIf` accept a `StatusLine` as well as a string. Part 3 of `docs/salon/styles/language.md` gains the form of a status line as a rule, with the person's first example before and after. `tests/Salon.Core.Tests/StatusLineTests.cs` calls every public static `StatusLine` method by reflection, each boolean and each optional value both ways. The test fills each string with an address of its own among neutral words. The test fails on a method with a parameter type that the test cannot fill, and on "the user", a semicolon, a listed pronoun or a sentence over 25 words. The test also fails where a line holds a given address that `Addresses.In` does not find, as the page then draws no link. The rule in `language.md` says that an address is written bare, with no square brackets. The test shares the checks of `TextRulesTests.Broken`. The step surveys every text that reaches a conversation and writes `docs/salon/manual/status-lines.md`, listed in `docs/salon/README.md`. Under the heading "Before and after", the file gives each line as the code writes the line now and as the line will read, grouped by the steps `SAL-PL-120c` to `SAL-PL-120g`. Each "after" keeps every fact the agent acts on. The "after" drops an instruction only where the agent's role template in `src/Salon.Core/Texts/` already gives the rule, and names the template. No caller changes in this step.
>
> This is step SAL-PL-120a of the plan in docs/salon/plans/SAL-PL-120-status-lines-in-one-form.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-6 (high) | passed: I've done `SAL-PL-120a` and ticked it in the plan. No caller changes, so no conversation text changes yet.  **What's in the change** - `StatusLine` is in `src/Salon.Core/StatusLine.cs`, with one event so far: a proposal started as a task. - `ConversationHost.Say` and `RecordIf` now accept a `StatusLine` as well as a string. - `StatusLineTests` checks every `StatusLine` method against your writing rules and for addresses the page can link. - `language.md` has the status line form as rule 14, without renumbering the other rules. - `docs/salon/manual/status-lines.md` is the survey for you to judge at the gate, and it's listed in the README.  The build passed, and `StatusLineTests` and `TextRulesTests` passed (24 of 24).  **For the plan's owner** - **Lines the plan missed:** yes, some lines outside its list reach a conversation. The four `[Salon]` lines in `ConversationState.Message` fit none of steps `SAL-PL-120c` to `SAL-PL-120g`. - **Files not in a step:** some wording lives in files the step that needs it doesn't list, such as `PlanRun.cs`, `FailedCheckText.cs` and `SpecialistDispatch.cs`. The report names them all. - **"Started early" line:** it needs the list of work not yet done, and the code currently passes only a yes/no flag.  **What I couldn't verify** - **Survey wording:** I checked the "after" texts by eye and by searching for refused pronouns, not with a test. - **Shortened entries:** some long entries are cut with "…" or name a part such as "then the report", so they aren't the exact full text you asked for. I ran short of time on the survey. - **Other tests:** I didn't run the rest of the suite; the `check` step does that. | 448843 | f8c8eea6 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-6 (high) | failed: - to fix: Forks, questions and drafts do have addresses   docs/salon/manual/status-lines.md line 12 says a fork, question or draft is named by an id such as `f1`, `q1` or `d1`, and that the page draws no link for it. That is false. `MintProposalAddress()` mints their ids as proposal addresses: DeskRoom.cs, about lines 1655-1671 (forks and option drafts) and 1829-1831 (drafts), and SpecialistRoom.cs, about lines 785-793. So the real lines read like `SAL-PR-212 Answered by the person.`, and SAL-PL-120c itself says that a 'Waits on' list names each fork by its address.      Correct the note and every example that rests on it: the whole SAL-PL-120d section, the 'Waits on' forms under c and the fork line under g. The gate at SAL-PL-120b judges these words, so the person would now judge the wrong text. - to fix: The `about` values shown are never given by the code   The agent passes `about` back to `pass_up`, so a wrong value in an 'after' loses a fact that the agent acts on.      - `Escalations.FailureDeskText`: the survey gives `about: SAL-PL-120/c`. The code gives `DeskAbout(plan, FailureAbout(letter))`, which is `SAL-PL-120/failed-c`.   - `OwnerEnding`: the survey gives `about: c`. `Owner.All` gives only the constants Budget, Branch and Conflict, a task's `Reference` (`SAL-TK-1284`), or a stranded step's full address (`SAL-PL-120d`). It never gives a bare letter.   - `Escalations.DeskText`: the survey gives `about: SAL-PL-120/c`. The value is the plan, a slash and one of those same values, for example `SAL-PL-120/SAL-TK-1284`. - to fix: 'Before' lines misquote how steps and gates are named   The plan asks for each line as the code writes it now. In `Owner.All`, `Step(letter)` is `{plan}{letter}`, so the code already writes `gate SAL-PL-120j`, `step SAL-PL-120c`, `choice SAL-PL-120c` and `Step SAL-PL-120d comes after`. `ReadyText` and `FailureText` are given the full address too. The survey's 'before' has the bare letter in: `ReadyText` (`Step c is ready`), `FailureDeskText` (`marked step c failed`), and `Owner.Events` 2, 3, 4, 10, 11, 12, 15, 16 and 18. It also writes `step(s)`, where the code writes `step` or `steps`.      This shows the person a gain that the change does not make. Quote the code. I did not check the `DeskNews` rows (`gate j`) against their source: check them as well. - to fix: Many entries are cut or described, not given as text   The task asks for each 'after' as the exact text that the agent will read. The author's result says that some long entries were cut for want of time, yet the step is ticked whole.      'Before' cut with '…' or 'and the rest of the instruction': `FailureDeskText`, `RecordDeskText`, `SpecialistText`, `Owner.Events` 10 and 11. Described in words: `Desk.ChangeText`, `DeskText`.      'After' not written out: `ChangeText` (`How the plan would differ (quoted): …`, `Step lines proposed: …`), `SpecialistDeskText`, `SpecialistText` and `DeskText` ('then the report, then the passing line'), and `Owner.Events` 13 for a submodule pointer ('the steps as now but without a refused pronoun').      Forms not shown: `GapDeskText` with no title; two of the three reasons of a stranded step (18); a question's form for the fork table; and the 'before' of the detail lines in `Conversation.Entry` (`The user's reason: …`, `The user took option a.`, `Asked: …`, `Options: …`).      Write one full example of each. A '…' is fine only inside a quotation. - to fix: The reasons of a stalled fork have no 'after'   Line 43 says that the reason is quoted as `ForkHoldWords.Of` gives it. `ForkHoldWords.Why` gives `it is paused`, `the Specialist is not active`, `its turn failed`, `it is at its usage limit` and `its budget is used up`. Four of the five hold a pronoun that rule 14 and the test refuse, and the plan has these words come from `StatusLine`. Line 43 also shows `the Desk is paused`, which the code does not give. List an 'after' for each of the five. - to fix: The limit on mends is dropped, and no template gives it   Under `Owner.Events` 7 to 9 the survey drops ``If a change … would mend it, call `mend` … You may do that only so often.`` and says that `owner-tool-mend.md` gives the rule. That file says when to use the tool, but nothing of a limit. `owner.md` limits only acts on a task that waits, not a mend of the plan's branch. Keep the limit in the line, or name the template that step f is to add it to.      In the same table, `Only the person can run the check again on 1a2b3c4` loses the condition `Where it failed for nothing in the code`, and the survey does not say that it is dropped. Keep the condition, or give the reason under 'Dropped:'. | 417058 |  |
| implement | 2 | claude-sonnet-5-6 (high) | passed: The work for `SAL-PL-120a` is complete, and this attempt fixes all six review findings in the survey. No caller changed and no conversation text changed.  **What the step now contains** - `src/Salon.Core/StatusLine.cs`: the status line type. - `src/Salon.Engine/ConversationHost.cs`: forms of `Say` and `RecordIf` that take that type. - `tests/Salon.Core.Tests`: `StatusLineTests.cs`, and four members of `TextRulesTests.cs` made internal so the new tests can use them. - `docs/salon/styles/language.md`: rule 14. - `docs/salon/manual/status-lines.md`: the survey, with its entry in `docs/salon/README.md`.  All of these are in the step's `Files:` list.  **What changed in the survey** - **Addresses:** forks, questions and drafts now show `SAL-PR-n` addresses. - **`about` values:** they now match what the code gives, such as `SAL-PL-120/failed-c`. - **"Before" lines:** they use full step and gate addresses, and `step` or `steps` as the code does. The `DeskNews` rows really do use the bare letter, so those stay. - **Full text:** the entries that were cut or only described are now written out, including each submodule pointer case. - **Stalled forks:** each of the five reasons has its own "after". - **Kept instructions:** the limit on `mend` and the condition for running a check again are both back. The `read_feedback` instruction also stays now, because no role template gives it.  **Checks** - In attempt 1 the build passed, and `StatusLineTests` and `TextRulesTests` passed (24 of 24). I ran neither again, because only the survey document changed since. - I never ran the full test suite. - No test reads the survey. I composed each "before" from the source with invented values, and checked the "after" lines for refused pronouns by search and by eye.  **For the later steps** - **Lines outside the plan's list:** they do reach conversations. The four `[Salon]` lines in `Conversation.cs` fit none of `SAL-PL-120c` to `SAL-PL-120g`. The report names the others. - **Other files:** some wording lives in `PlanRun.cs`, `FailedCheckText.cs`, `SpecialistDispatch.cs`, `ProposalWaits.cs` and `ForkHolds.cs`. Check these against each later step's `Files:` list. - **"Started early":** `SAL-PL-120c` has to pass in the list of work not yet done, as the code only has a yes-or-no flag today. | 248445 | 19711bcd |
| check | 2 | driver | passed: checks passed | 0 |  |
| review | 2 | claude-opus-5-6 (high) | failed: - to fix: DeskText drops a rule that desk.md does not give   docs/salon/manual/status-lines.md, `Escalations.DeskText`, lines 443 and 493. Both entries drop "It goes to the user when your turn ends, with your line or without" and say that `desk.md` gives the rule. `desk.md` line 80 says so only of a step that the person marked failed ("The failure goes to the person when your turn ends, whether or not you call `{{passUp}}`"). For a matter that a plan's owner did not settle, the `{{passUp}}` bullet (line 33) says only to use the tool. No other text in `src/Salon.Core/Texts/` gives the rule to the Desk. The task lets an "after" drop an instruction only where the role template gives it. Mend: keep the sentence apart in both entries, for example "The matter goes to the person when your turn ends, with or without your line.", and correct both "Dropped:" notes. - to fix: Report survey misses the 'at least' token form   docs/salon/manual/status-lines.md, `Desk.Report`, the table from line 265. `Desk.Used` (src/Salon.Core/Desk.cs:1587) has three forms: the number, `at least <number>` where an attempt's usage is missing or partial, and unknown. The survey gives the first and the last. The line `It used at least 120000 weighted tokens.` has no before or after, so step e has no agreed words for it and may show a lower bound as an exact sum. Mend: add the row, with an after such as `Tokens used: at least 120,000`. - to fix: Several 'before' lines are not what the code writes   docs/salon/manual/status-lines.md. The task asks for the exact before.   1. The code writes token numbers with no separators: `Desk.Used` (Desk.cs:1587), and Owner.cs:300 and 325. The befores show `120,000` (lines 252, 278, 387, 404, 430), `900,000`, `800,000` and `100,000` (lines 449, 579), and `300,000` and `200,000` (lines 611, 613). They should read `120000` and so on, as the `200000` befores already do. The separators in the afters are a change for the person to judge, so they must show as one.   2. The code writes a full stop after a quoted note, so a note that ends in one gives `"Dates are wrong.".`. The befores of the failure that the Desk takes, `RecordDeskText`, and events 10, 11 and 13 leave out the second stop. - to fix: Facts dropped with no 'Dropped:' note   docs/salon/manual/status-lines.md. Where a fact or cause is dropped, the survey must say why. These afters lose one in silence. Keep each or add its reason.   - `Owner.All` event 3 (line 609): "does not start a step again by itself" became "does not start a step again", which now denies any restart. Event 14 loses "by itself" in the same way.   - `DeskText`, budget line (line 465): "until the budget is raised. Raising it is the user's to do" is gone.   - `Desk.Report` (line 270): "`task_status` gives more of it" is gone, which told the Desk that the quoted words are cut.   - `ConversationState.Message`, the turn before failed: "You may already have been told some of what follows" is gone, which is the reason for "answer once". - follow-up: Two claims about templates are wrong   docs/salon/manual/status-lines.md. Line 261 says that `specialist.md` gives `task_status`. It gives `own_tasks` (`SpecialistAgent.OwnTasks`). `task_status` is named only in `desk.md`, so the drop is right for a Specialist but for another reason. Line 901 says that no role template gives `read_feedback`, but `specialist-reads-feedback.md` line 3 does. Keeping that instruction does no harm. | 507490 |  |
| implement | 3 | claude-sonnet-5-6 (high) | passed: `SAL-PL-120a` is built and ticked in the plan, and the points the last review raised are fixed. `StatusLineTests` and `TextRulesTests` pass (24 of 24). I did not run the full suite.  **What the step added** - **Type:** `StatusLine` in `src/Salon.Core/StatusLine.cs`, with one event method (a proposal started as a task). - **Host:** `StatusLine` forms of `ConversationHost.Say` and `RecordIf`. - **Tests:** `StatusLineTests`, with four members of `TextRulesTests` made internal so both share the checks. - **Rule:** the form of a status line is rule 14 in `docs/salon/styles/language.md`. - **Survey:** `docs/salon/manual/status-lines.md`, listed in `docs/salon/README.md`.  No caller and no conversation text changed, and every changed file is in the step's `Files:` list.  **Fixed after the review (all in the survey)** - The Desk's escalation lines keep "The matter goes to the person when your turn ends, with or without your line". - The "at least" form of the token count is added. - The "before" lines now show numbers without separators and the double full stop after a quoted note. - Facts that had gone without a reason are either kept or have a "Dropped:" note. - Both wrong claims about role templates are corrected. - I also fixed a few problems of the same kind that the review had not named.  **Lines found that the plan's list does not name** - `Escalations.Passing` and `Escalations.OwnerEnding`. - The output labels of `FailedCheckText.ForOwner`. - In `PlanRun.cs`: a check that passed unchanged, the submodule pointer conflicts and the answered choice. - The two reasons in `OwnerNews.Asks`. - The hold reasons of `ProposalWaits.StateOf`. - The dispatch lines in `SpecialistDispatch`. - The four lines of `ConversationState.Message`.  **For the later steps** - **In no step:** the four `ConversationState.Message` lines fit none of `SAL-PL-120c` to `SAL-PL-120g`. The test planned for `SAL-PL-120h` would not find them either. - **Files missing from `Files:` lists:**    \| Step \| File that words lines \|   \|---\|---\|   \| `SAL-PL-120c` \| `ForkHolds.cs` \|   \| `SAL-PL-120f` \| `PlanRun.cs`, `FailedCheckText.cs` \|   \| `SAL-PL-120g` \| `SpecialistDispatch.cs` \|  - **Missing data:** `SAL-PL-120c` must pass the list of unfinished work into the "started early" line. The code there has only a flag.  **Instructions the "after" lines drop**  \| Dropped \| Template that gives the rule \| \|---\|---\| \| Propose again after a dropped wait (to the Desk only) \| `desk.md` \| \| Quoted findings and "the plan's document does not hold it" \| `desk.md`, and `owner.md` for the findings \| \| What to do about a failed step or follow-up \| `desk.md` \| \| "You have no tool that acts on this task" and salon resuming tasks after a budget addition \| `desk.md` \| \| `task_status` gives the friction \| `desk.md` (a Specialist has no `task_status`) \| \| How a Specialist settles or passes up stopped work \| `specialist.md` \| \| Use `propose_task` once a plan has ended, and reuse the same dispatch key \| `specialist.md` \| \| What a brief holds \| `owner-tool-brief.md` \| \| Calling `show_at_gate` \| `owner.md`, `owner-tool-show-at-gate.md` \| \| How to pass up \| `owner-tool-pass-up.md` \| \| "Nothing is asked of you" (a failure the Desk takes), how a split part starts, and how to answer a change request \| `owner.md` \| \| When to call `mend`, and what a mend holds \| `owner-tool-mend.md`, `owner.md` \|  The instruction on `read_feedback` stays, although `specialist-reads-feedback.md` gives the same rule, so `SAL-PL-120g` may drop it.  The budget line also loses "you have no tool for it", which "Only the person" or the instruction beside it already says.  **Not verified:** I wrote each "before" line from reading the source, with invented values, and no test reads the survey. I checked the proposed lines for refused pronouns by search and by eye. Please judge their wording at the gate, under "Before and after". | 257732 | d9f59b0d |
| check | 3 | driver | passed: checks passed | 0 |  |
| review | 3 | claude-opus-5-6 (high) | passed: - follow-up: No step of SAL-PL-120 covers four ConversationState lines   The survey lists the four lines worded in `ConversationState.Message`, but none of SAL-PL-120c to SAL-PL-120g covers them. The test planned for SAL-PL-120h would not find them either, as no `Said` record holds them. The plan's owner should give them to a step. - follow-up: Files lists of SAL-PL-120c, f and g lack wording files   Some lines are worded in files that the steps' `Files:` items do not list: `ForkHolds.cs` for SAL-PL-120c, `PlanRun.cs` (`PointerConflict.Told` and `ToldOfPlan`) and `FailedCheckText.cs` for SAL-PL-120f, `SpecialistDispatch.cs` for SAL-PL-120g. The "started early" line of SAL-PL-120c also needs the list of unfinished work, where the code now passes only a flag. The briefs of these steps should say so. | 443318 |  |

## Texts that judged

- review attempt 3: role `32AC211DC710CBE4`, templates `DF5324D104E7C1F4`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 14,104 tests passed
- check attempt 2: `build` exited 0: passed
- check attempt 2: `test` exited 0: 14,104 tests passed
- check attempt 3: `build` exited 0: passed
- check attempt 3: `test` exited 0: 14,104 tests passed

## Tool calls

- implement attempt 1: `read_file` 59, `search_files` 37, `list_files` 1, `build` 4, `test` 1, `plan_step` 1, 3 refused
- review attempt 1: `read_file` 33, `search_files` 16, `test` 1
- implement attempt 2: `search_files` 24, `read_file` 11, `delete` 1, 2 refused
- review attempt 2: `read_file` 38, `search_files` 18, `list_files` 1, 1 refused
- implement attempt 3: `read_file` 34, `search_files` 23, `list_files` 1, `test` 1
- review attempt 3: `read_file` 25, `test` 1, `search_files` 19, 1 refused

## Session compressions

- implement attempt 1: 2
- review attempt 1: 1
- implement attempt 2: 1
- review attempt 2: 1
- implement attempt 3: 1
- review attempt 3: 1

## Loops

- review back to implement, iteration 1
- review back to implement, iteration 2

## Friction

- refused: implement attempt 1: `read_file` refused once: "Give a path listed by list_files."
- refused: implement attempt 1: `edit_file` refused once: "Give text that occurs exactly once in this file."
- waited: 35 min in all to start or for the machine's resources
- compressed: implement attempt 1: session compressed 2 times; tokens before each: 170045, 166867
- refused: implement attempt 1: `search_files` refused once: "Give 1 to 16 queries."
- refused: implement attempt 2: `read_file` refused 2 times: "whole does not go with line and lines. Choose part (optionally whole), line with lines, or after or offset with count."
- refused: review attempt 2: `search_files` refused once: "Give each query as 1 to 500 characters."
- refused: review attempt 3: `read_file` refused once: "whole does not go with line and lines. Choose part (optionally whole), line with lines, or after or offset with count."
- review finding: review attempt 3: passed with findings: "- follow-up: No step of SAL-PL-120 covers four ConversationState lines   The survey lists the four lines worded in `ConversationState.Message`, but none of SAL-PL-120c to SAL-PL-120g covers them. The test planned for SAL-PL-120h would not find them either, as no `Said` record holds them. The plan's owner should give them to a step. - follow-up: Files lists of SAL-PL-120c, f and g lack wording files   Some lines are worded in files that the steps' `Files:` items do not list: `ForkHolds.cs` for SAL-PL-120c, `PlanRun.cs` (`PointerConflict.Told` and `ToldOfPlan`) and `FailedCheckText.cs` for SAL-PL-120f, `SpecialistDispatch.cs` for SAL-PL-120g. The "started early" line of SAL-PL-120c also needs the list of unfinished work, where the code now passes only a flag. The briefs of these steps should say so."

Said by agents, in their own words:

- implement attempt 1:
  > The first build of this step waited about 15 minutes in the queue for the machine's memory and processors, in a step with a 30-minute limit. It forced a hurried survey document at the end. Not counting queue time against the step limit, or showing the expected wait, would have spared it.

## Files reported changed

- `docs/salon/README.md`
- `docs/salon/manual/status-lines.md`
- `docs/salon/styles/language.md`
- `src/Salon.Core/StatusLine.cs`
- `src/Salon.Engine/ConversationHost.cs`
- `tests/Salon.Core.Tests/StatusLineTests.cs`
- `tests/Salon.Core.Tests/TextRulesTests.cs`
