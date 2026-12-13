---
task: 20261214-0055-plan
address: SAL-TK-363
workflow: plan
stopped: gate
started: 2026-12-13T13:55:32Z
ended: 2026-12-13T14:12:22Z
branch: sal/tk-363
base: 84e72fdf084688ac0f6d9f79d41638c6494fb9f5
tokens: 1059700
by-model: claude-opus-5-5=334658, claude-sonnet-5-5=390384
budget: 0
---

# Task 20261214-0055-plan

## Task

> Write one plan: what agents tell the person is drawn, not written out, and every act is in one toolbar.
>
> The person, 2026-12-14: "Our UX is messy. Firstly, we have talked, in our design documentation, about how agents can underestimate the mental cost of a human reading large paragraphs of text, or even just a sentence, compared to a structured UX object. This is why humans use things like icons, colours, sections, and other UI principles to quickly communicate large amounts of data. Consider the sidebar for things like a plan or a step. This sidebar can often contain large AND important lumps of text which an agent can both write and read almost instantly, but which takes a human significant time. We did some small work at just sweeping it under the rug with our long-text modal form, but really I think the agent needs a way to present structured widgets of feedback to the user. We should also have a consistent toolbar for user driven state changes (e.g. approve, decline, archive, etc)."
>
> They were then shown a mock-up of the shape below, for a passed review, a plan at its gate and a plan out of budget, and said the same day: "This is a significant improvement yes. I think decline is fine, but discard is perhaps too ambiguous."
>
> ## What is there
>
> Read on 2026-12-14 from the live page, the code and the logs. Read the code again before you rely on it.
>
> - An agent's result reaches the page as one text. Since 2026-12-03 an author's last message has a median of 332 words, a review's 338, a planner's 320 and the Desk's messages 264. `LongText` shows the first line and an "Open" button. Nothing says which part of the text matters.
> - A passed review's findings (unverified, to follow up, a note) are sentences inside that text. `design.md` section 8 keeps them whole as friction.
> - The plan's column in `src/Salon.UI/World/WorldColumn.razor` puts the note for the owner, which one agent wrote for another, above the plan's steps.
> - A step's column gives the role's whole text, and the transcript as raw tool arguments, more room than the result.
> - Escalations passed up by the owner and the Desk tell the person to run a command, such as `salon plan budget SAL-PL-18 1500000`, with the reasons in a paragraph.
> - Acts are drawn by `DecideCommands`, `InterveneCommands`, `PlanCommands`, `ArchiveControl` and `ProposalView`, each in its own place and order. On a task at its gate, "Archive" stands above "Approve". Ending something is called Reject, Decline or End plan. A note's field is always shown beside the acts.
> - The widgets `ask` and `choose` already turn an agent's call into something drawn: a table from tool name to component (`design.md` section 3).
>
> ## What is wanted
>
> 1. **An agent reports in a form and salon draws it.** The parts in the mock-up were:
>    - a verdict, with an icon and a colour;
>    - findings, each with a kind (to fix, unverified, follow-up, note), a short title and a detail that opens;
>    - a suggested act, with its amount or target and one short reason, drawn as a button that does it where the person may do it.
>    Salon limits the length of a title and refuses a longer one, saying the limit, as `name_task` does. What salon knows already (tests run, times, files, tokens, steps done, budget) salon draws itself from its own data and never asks an agent for. The full account is kept and is one click away: later agents still read it.
>    Say who reports so: authors, reviewers, planners, the plan's owner and the Desk. Say what is drawn for an agent that did not report, and for tasks from before this.
>    A suggested act is only a suggestion: the person presses it, and nothing an agent writes may widen what the act does.
> 2. **The column leads with what the person needs.** Title and state, the toolbar, what waits on them, then figures and findings. What agents write for each other (the owner's note, roles) and raw transcripts are folded away.
>    - For a plan: its steps as a row of small marks by state, and a meter for the budget.
>    - For a plan out of budget: the meter, what is left to do, what is kept, and the suggested amount as a button.
> 3. **One toolbar, under the title, for everything that can be selected.** The main act is first and is the one prominent button. The act that ends the thing is last and apart. The order never changes. A note's field appears only once an act that takes a note is pressed. Acts that end or undo something ask again first and name what is lost. As shown to the person:
>
>    | State | First | Then | Last |
>    |---|---|---|---|
>    | At a gate | Approve | Send back | Decline |
>    | Escalated | Retry | Retry with a note | Decline |
>    | Over budget | Add the suggested amount | Other amount | Decline |
>    | Running | Message | | Decline |
>    | Finished | Archive | | |
>
>    Work out the states that this table leaves out from the components named above, so that no act the page has today is lost.
> 4. **Decline is the one word for ending a task or a plan.** The person settled this on 2026-12-14. `language.md` rule 9 says that a button's word is the command's word: say what becomes of `salon abandon` and of `reject`.
>
> ## To settle with the person, with `choose`
>
> - **The name of "Discard" at a plan's gate.** They find it ambiguous. It takes the plan back to its last landing: the branch is set back, the steps since then are unticked, the work stays under a tag, and the plan waits until the person approves the owner's next proposal. The plan does not end. In all plan runs so far there are 33 approvals, 1 send back and no discard. Recommend "Undo steps…", behind a menu and not in the row, with a question that names the number of steps. Offer "Start over" and one more.
> - Anything else that `plan.md` says is the person's.
>
> ## Shape
>
> - Read `docs/salon/styles/language.md`, `visual.md` and `audit.md`, sections 3 and 14 of `docs/salon/design.md`, `docs/salon/manual/page.md` and SAL-CN-10 first. The plan adds to the styles that an agent's words to the person are data for a form, and changes the concepts, manual and design with the behaviour.
> - SAL-PL-30 (task SAL-TK-360) gives plan gates quotations, choices and several ticks at once. Build on its parts and do not make a second kind: steps that touch a gate come after it. SAL-PL-31 (task SAL-TK-361) changes the prompt's texts. Order steps that share files with either. Both may still be waiting for the person.
> - Steps that change the same files come one after another, with `after`. `WorldColumn.razor`, `PlanCommands.razor` and `salon.css` are shared by most of this.
> - Put a first gate early, once one kind of report (a review's) is drawn from end to end, so that the person sees it on real work before the rest is built on it.
> - Every step that changes the page looks at it with `look`, light, dark and below 640px, in a mock scene that shows its states.
> - Test what the person or an agent meets: what is drawn for a report, what a refused report is told, what each act does. Follow "What to test" in `AGENTS.md`.
> - Where a change to the texts could make agents report less well, say how the evals (`src/Salon.Eval`) would show it.
>
> ## Not this plan
>
> - New colour schemes, type sizes and spacing (V2 to V4 of `styles_plan.md`).
> - The plane.
> - How the Desk's conversation works, beyond how its reports and suggestions are drawn.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| plan | 1 | claude-sonnet-5-5 | passed: I wrote the plan, `docs/salon/plans/SAL-PL-32-drawn-reports-and-one-toolbar.md`, and left the note for its owner. No code changed.  **What the plan does, in order:** 1. Reviewers report in a form, salon draws it, and a first gate lets you try it on a real task. 2. One toolbar for tasks, then the Decline commands, then one toolbar for plans. 3. Authors, planners, the owner and the Desk report the same way. 4. The column is reordered, then agents can suggest an act and escalations stop telling you to run commands. 5. A final gate on real work.  **Four choices for you.** The plan is written on option a of each:  \| Choice \| Question \| Option a \| \|---\|---\|---\| \| 67 \| New name for "Discard" \| "Undo steps…", behind a menu, asking with the number of steps \| \| 68 \| The old `abandon` and `reject` commands \| Add `decline`, and keep the old words working \| \| 69 \| What an agent may suggest \| Any act that ends or undoes nothing, Approve included \| \| 70 \| Verdict for authors, planners, the owner and the Desk \| "Done", "Partly done" or "Needs you" \|  **One ordering gap.** Neither SAL-PL-30 nor SAL-PL-31 has a document in this worktree, so I couldn't read them or name their steps. The affected steps wait on tasks SAL-TK-360 and SAL-TK-361, which may finish before those plans are built. Once both plans are committed, the plan's owner needs to propose the exact `after` marks; both the plan and the note say so.  **Not verified:** - I ran no build, tests or plan check, and didn't look at the page. - I didn't check whether `salon plan decline` works on a plan that isn't approved yet. The plan offers Decline only where "End plan" or "End tasks" appears today. | 219122 | a9cb40bb |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | failed: - Choice 67 is answered, but the plan still lists the choice under "Open" as "Written on option a". cowtrix, 2026-12-14, turned down all three options: "None of these: call it "Revert…", behind a menu. … The command's word follows it." Move the choice to "Decided", with the person's words and the date. Remove the Open entry and its sentence saying that the label and command word in SAL-PL-32f wait. - The steps build the name that the person rejected. SAL-PL-32f says "'Discard' becomes 'Undo steps…' in a menu", `salon plan decide <plan> undo`, and "Undo acting without the number of steps asked first". SAL-PL-32m says "Decline and Undo steps are refused". Open choice 69 is about the same act. The label must be "Revert…" and the command `salon plan decide <plan> revert`, with a question such as "Revert 11 steps?". - The same answer gives a rule for the whole page, and the plan records the rule nowhere. A confirmation says only what differs this time. What is always true of an act goes in its tip or the manual, "never beside the live facts". The person said: "Put this rule in the styles with this plan, and hold the toolbar, confirmations, reports and suggested acts to it." The rule must be quoted under "Decided". A step must add the rule to `docs/salon/styles/language.md` or `visual.md`: SAL-PL-32b now adds only the rule on data for a form, and SAL-PL-32d changes only rule 14 of `visual.md`. The steps that draw reports (SAL-PL-32b, SAL-PL-32j, SAL-PL-32k), the toolbar and its confirmations (SAL-PL-32d, SAL-PL-32f) and suggested acts (SAL-PL-32m, SAL-PL-32n) must be held to the rule. Today's confirmations break the rule: `PlanCommands.razor:180` puts the fixed `DiscardTip` beside "Discard?", and `DecideCommands.razor:35` says "This ends the task." - Steps that change the same files have nothing between them. SAL-PL-32d, SAL-PL-32e and SAL-PL-32f form one chain after SAL-PL-32c. SAL-PL-32j and SAL-PL-32k form another chain after SAL-PL-32c. The chains may run side by side until SAL-PL-32h. SAL-PL-32d, SAL-PL-32f, SAL-PL-32j and SAL-PL-32k each change `docs/salon/design.md` and each add a mock scene (`src/Salon.Mock/Scenes.cs`). SAL-PL-32d and SAL-PL-32f also change `src/Salon.UI/World/WorldColumn.razor`, where `ArchiveControl`, `DecideCommands` and `PlanCommands` are placed. SAL-PL-32k changes the plan's column, which the same file draws. Put one chain after the other, for example SAL-PL-32j after SAL-PL-32f. - SAL-PL-32e changes the command words but leaves out documents that describe the commands. SAL-PL-32e names only `language.md` and `manual/commands.md`. `abandon` is also described in `docs/salon/concepts/SAL-CN-2-task.md:34`, `SAL-CN-3-escalation.md:18`, `SAL-CN-7-plan.md:48` and `docs/salon/design.md:401` and `:1655`. `docs/salon/concepts/SAL-CN-11-plan-change.md:24` describes `reject` for a plan change. The step must say that the step updates these documents. - SAL-PL-32n changes what `pass_up` takes and how an escalation reaches the person, but names only `design.md` and `manual/page.md`. `docs/salon/concepts/SAL-CN-3-escalation.md:42-52` describes `pass_up` as taking "a line" and describes what is recorded and shown. The step must say that the step updates SAL-CN-3. - Open choice 68 says that only SAL-PL-32e waits on the answer. SAL-PL-32f also depends on the answer: the step keeps `reject` accepted beside the new word of `salon plan decide`, which option b (remove the old words) would not allow. The entry must name SAL-PL-32f too. | 197108 |  |
| plan | 2 | claude-sonnet-5-5 | passed: I revised the plan, `docs/salon/plans/SAL-PL-32-drawn-reports-and-one-toolbar.md`, to answer the review, and left a new note for its owner. No code changed.  **What the plan does, in order (each step now follows the one before):** 1. Reviewers report in a form and salon draws it, then a first gate lets you try it on a real task. 2. One toolbar for tasks, then the Decline commands, then one toolbar for plans. 3. Authors, planners, the owner and the Desk report the same way. 4. The column is reordered, agents can suggest an act, and escalations stop telling you to run commands. 5. A final gate on real work.  **Changed since the last attempt:** - "Discard" is now **"Revert…"**, with `salon plan decide <plan> revert`, asking only "Revert 11 steps?". - Your rule is recorded: a text on the page says only what differs this time, and what is always true goes in a tip or the manual. SAL-PL-32b adds it to `language.md`, and the toolbar, confirmations, reports and suggested acts are held to it. - The steps run one after another, because they share files. - The command renaming and `pass_up` steps now name the other documents they have to update.  **Choices still waiting for you.** The plan is written on option a of each:  \| Choice \| Question \| Option a \| \|---\|---\|---\| \| 68 \| What happens to the old `abandon` and `reject` commands \| Add `decline`, and keep the old words working \| \| 69 \| What an agent may suggest \| Any act that ends or undoes nothing, Approve included (never Decline or Revert) \| \| 70 \| Verdict for authors, planners, the owner and the Desk \| "Done", "Partly done" or "Needs you" \|  **One ordering gap.** SAL-PL-30 and SAL-PL-31 still have no document in this worktree, so I couldn't name their steps. The affected steps wait on tasks SAL-TK-360 and SAL-TK-361, which may finish before those plans are built. Once both plans are committed, the plan's owner needs to propose the exact `after` marks.  **Not verified:** - I ran no build, tests or plan check, and didn't look at the page. - I didn't check whether `salon plan decline` works on a plan that isn't approved yet. The plan offers Decline only where "End plan" or "End tasks" appears today. | 77286 | fd08daf0 |
| check | 2 | driver | passed: checks passed | 0 |  |
| review | 2 | claude-opus-5-5 | failed: - Choice 68 is answered, but the plan still lists the choice under "Open" as "Written on option a". cowtrix, 2026-12-14, took option b: "Rename them and remove `abandon` and `reject`". Move the choice to "Decided" with the option's words and the date. Remove the Open entry and its sentence saying that SAL-PL-32e and SAL-PL-32f wait on the answer. - SAL-PL-32e builds the option that the person did not take. The step says "The old words still work", and its tests catch "an old word that stops working". Under option b, `salon abandon`, `salon decide <task> reject` and `salon plan change <plan> reject <n>` are removed, and the old words are refused. The step and its tests must say so. - SAL-PL-32f says that `salon plan decide <plan> revert` comes "with `reject` still accepted". Option b of choice 68 removes `reject`. The step must replace `reject` with `revert` and not keep both. - With the old words removed, SAL-PL-32e and SAL-PL-32f leave out code that tells people to type the old words. SAL-PL-32e names only `Program.cs`, `TaskLauncher.cs` and `Format.cs`, and covers "the help and the commands the page shows". `src/Salon.Engine/PlanFinishing.cs:149` tells the person to run `salon abandon`, and `:154` to run `salon plan change … reject`. `src/Salon.Cli/PlanCheck.cs:315` prints `salon plan change … reject`, and `:415` and `:594` print `salon plan decide … reject`. Each message would name a command that is refused. SAL-PL-32e must cover the task and plan change messages, and SAL-PL-32f the landing messages. - SAL-PL-32e does not say what happens to a task that an earlier installed build started. `src/Salon.Cli/HandOver.cs` passes a task's commands to the build that started the task, and `Program.Elsewhere` passes the arguments on unchanged. An earlier build knows only `abandon` and `reject`, so `decline` from the new page or command line would be refused, and such a task could not be declined. `Program.IsHandable` (`Program.cs:493-504`) also lists only the old words, so the new words must be added there for the hand-over to happen at all. The step must say that a command handed to an earlier build uses the word that build knows, and a test must catch a task of an earlier build that cannot be declined. | 226756 |  |
| plan | 3 | claude-sonnet-5-5 | passed: I revised the plan, `docs/salon/plans/SAL-PL-32-drawn-reports-and-one-toolbar.md`, to match your answers and the review, and left a new note for its owner. No code changed, and no questions are waiting for you.  **What the plan does, in order (each step follows the one before):** 1. **SAL-PL-32a to 32c:** reviewers report in a form, salon draws it, and a first gate lets you try it on a real task. 2. **SAL-PL-32d to 32f:** one toolbar for tasks, then the move to `decline`, then one toolbar for plans. 3. **SAL-PL-32j and 32k:** authors, planners, the owner and the Desk report the same way. 4. **SAL-PL-32h, 32m and 32n:** the column is reordered, agents can suggest an act, and escalations stop telling you to run commands. 5. **SAL-PL-32p:** a final gate on real work.  **Your answers, as the plan records them:** - **Discard** is now "Revert…", in a menu, asking only for example "Revert 11 steps?". Your rule that a text says only what differs this time goes into the styles. - **Old commands** (`abandon` and `reject`) are removed and refused. - **Suggestions** can be any act that ends or undoes nothing, Approve included. - **Report verdicts** for authors, planners, the owner and the Desk are "Done", "Partly done" or "Needs you".  **Changed in this attempt, from removing the old commands:** - **Tasks from an earlier build:** that build only knows `abandon` and `reject`, so the new commands are translated before being passed to it. `task.json` will record which builds know `decline`. - **Messages:** every message that tells you to type an old command now names the new one. - **Revert:** `salon plan decide <plan> revert` replaces `reject` rather than sitting beside it.  **Choices I made that you might want to change:** - `salon plan change <plan> reject <n>` also becomes `decline`. Your choice named only the task commands. - What salon says afterwards follows the new words ("declined", "reverted"). - If you roll the installed version back to before the rename, the older build won't be able to decline tasks started by a newer one. The plan doesn't cover this.  **One ordering gap:** SAL-PL-30 and SAL-PL-31 have no document in this worktree, so the affected steps wait on tasks SAL-TK-360 and SAL-TK-361. Those tasks may finish before the plans are built. Once both plans are committed, this plan's owner needs to propose the exact `after` marks.  **Not verified:** - I ran no build, tests or plan check, and didn't look at the page. - I didn't check whether `salon plan decline` works on a plan that isn't approved yet. The plan offers Decline only where "End plan" or "End tasks" appears today. | 93976 | 5dfd3233 |
| check | 3 | driver | passed: checks passed | 0 |  |
| review | 3 | claude-opus-5-5 | passed: - All five findings of the last review are mended. Choice 68 is under "Decided" as option b. SAL-PL-32e and SAL-PL-32f remove and refuse the old words, and cover the messages of `PlanFinishing.cs` and `PlanCheck.cs`. SAL-PL-32e covers the hand-over to an earlier build, `IsHandable` and a test of both. The entries for choices 67 to 70 match the log, and the plan's claims that I checked against the code are true. - To follow up, not a reason to fail: SAL-PL-32f makes a rejected landing read "reverted", but the step does not name two places that use the old word. `docs/salon/concepts/SAL-CN-12-plan-owner.md:31` says "a landing merged, sent back or rejected", and `docs/salon/README.md:35` describes SAL-CN-10 as "approving, sending back or rejecting them". Only the word goes stale, and both files are in the plan's territory. The owner should name both files in the brief of SAL-PL-32f. - To follow up, not a reason to fail: the Open entry on SAL-PL-30 and SAL-PL-31 lists SAL-PL-32a, SAL-PL-32j and SAL-PL-32k as waiting for the prompt's texts. SAL-PL-32n also carries `after SAL-TK-361` and changes the texts for the owner and the Desk. SAL-PL-32n comes after SAL-PL-32k, so the order is safe, but the owner should include SAL-PL-32n when proposing the exact `after` marks. - Not verified: the documents of SAL-PL-30 and SAL-PL-31 are not in this worktree, so I could not check how the gate parts and prompt texts of those plans fit this plan. I ran no build or test. | 245452 |  |

## Texts that judged

- review attempt 3: role `08CBA4E4FD3F427B`, templates `30799FE711FB4A56`

## Checks

- check attempt 1: `plans` exited 0
- check attempt 2: `plans` exited 0
- check attempt 3: `plans` exited 0

## Tool calls

- plan attempt 1: `plan_note` 1
- plan attempt 2: `plan_note` 1
- plan attempt 3: `plan_note` 1

## Session compressions

- plan attempt 1: 1

## Loops

- review back to plan, iteration 1
- review back to plan, iteration 2

## Friction

- nothing new: plan attempt 2: changed no file that its earlier attempts had not; 77286 weighted tokens
- nothing new: plan attempt 3: changed no file that its earlier attempts had not; 93976 weighted tokens
- review finding: review attempt 3: passed with findings: "- All five findings of the last review are mended. Choice 68 is under "Decided" as option b. SAL-PL-32e and SAL-PL-32f remove and refuse the old words, and cover the messages of `PlanFinishing.cs` and `PlanCheck.cs`. SAL-PL-32e covers the hand-over to an earlier build, `IsHandable` and a test of both. The entries for choices 67 to 70 match the log, and the plan's claims that I checked against the code are true. - To follow up, not a reason to fail: SAL-PL-32f makes a rejected landing read "reverted", but the step does not name two places that use the old word. `docs/salon/concepts/SAL-CN-12-plan-owner.md:31` says "a landing merged, sent back or rejected", and `docs/salon/README.md:35` describes SAL-CN-10 as "approving, sending back or rejecting them". Only the word goes stale, and both files are in the plan's territory. The owner should name both files in the brief of SAL-PL-32f. - To follow up, not a reason to fail: the Open entry on SAL-PL-30 and SAL-PL-31 lists SAL-PL-32a, SAL-PL-32j and SAL-PL-32k as waiting for the prompt's texts. SAL-PL-32n also carries `after SAL-TK-361` and changes the texts for the owner and the Desk. SAL-PL-32n comes after SAL-PL-32k, so the order is safe, but the owner should include SAL-PL-32n when proposing the exact `after` marks. - Not verified: the documents of SAL-PL-30 and SAL-PL-31 are not in this worktree, so I could not check how the gate parts and prompt texts of those plans fit this plan. I ran no build or test."

## Files reported changed

- `docs/salon/plans/SAL-PL-32-drawn-reports-and-one-toolbar.md`
