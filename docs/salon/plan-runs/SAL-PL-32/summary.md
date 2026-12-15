---
plan: SAL-PL-32
outcome: finished
approved: 2026-12-14T06:33:38Z
ended: 2026-12-15T09:05:02Z
branch: sal/pl-32
into: main
base: 78d70de425569fffbf4041dd040d9c7973bc3063
tokens: 6795908
budget: 15398665
---

# Plan SAL-PL-32

Finished: its last gate, p, landed in main.

## Steps

- **a** **Reviewers report in a form.** `Salon.Core` defines an agent's report (findings with a kind, a title and a detail) and the checks on a report, and a reviewer sends one with the new tool `send_report` (`Rights.cs`, `McpToolServer.cs`, `StepTools.cs`). A title over 60 characters is refused, and the refusal says the limit; a kind outside the four is refused. The report is kept in the task's log with the attempt. The step's result is built from the reported findings, so later agents, `Friction.cs` and `ProbeRunner` still read the findings, and a failed review whose findings were reported is not said to have none. The text in `PromptBuilder.cs` asks reviewers to report, with titles and details that say only what is particular to the review. `docs/salon/design.md` and `docs/salon/manual/workflows.md` say so. Tests catch a refusal that names no limit, and reported findings that do not reach the author on a failed review. The review cases of `salon eval review` show whether reviewers find as much as before.
  Size: large. SAL-TK-412 (418,540 weighted tokens): merged.
- **b** **A review is drawn.** One component in `src/Salon.UI` draws a report: the verdict with an icon and a colour, each finding with its kind and title, and each detail closed until opened. The figures salon knows (tests run, time, files, tokens) are drawn from salon's own data, and the full account opens with one click. The column and the task page draw the component for a review. A review with no report, or from before reports, shows its verdict, the figures, and the first line with "Open". `docs/salon/styles/language.md` and `visual.md` gain the rule that an agent's words to the person are data for a form. `language.md` also gains the person's rule under "Decided": a text on the page says only what differs this time, and what is always true of an act goes in a tip or the manual, never beside the live facts. A drawn report follows that rule, with no fixed sentence beside the verdict, findings or figures. `docs/salon/manual/page.md` and `design.md` section 3 describe the drawing. In `manual/page.md`, the line on `/plane` that calls each repository "a tree about its Desk" now says "a circle about its Desk". A scene in `src/Salon.Mock/Scenes.cs` shows a passed review with findings, a failed one and an unreported one, looked at with `look` in light, dark and below 640px. Tests catch a finding that is not drawn and an unreported review that loses its text.
  Size: unmarked. SAL-TK-413 (574,229 weighted tokens): merged.
- **c** **Try a drawn review.** The person runs a task with a review and opens the review's step, to say whether verdict and findings can be read at a glance, and what is missing or too much, before reports for other agents are built.
  Landed 2026-12-15T02:44:12Z.
- **d** **One toolbar for tasks.** One component under the title, used by the column and the task page, offers the acts of a task and of the task's gate, merge, agents and attempts, from one list of acts per state that later steps use. A gate offers Approve, Send back, Decline; an escalated task Retry, Retry with a note, Decline; a task over budget the amount to add, Other amount, Decline; a held merge Merge, Decline; a stop at a provider, repository or plan limit, or a stalled task, Resume, Decline; a running or asking task Message where an agent can be spoken to, then Decline; a finished task Archive; an archived one Unarchive; an unfinished task keeps Archive before Decline. The Desk and a repository offer Message. Acts on the parts of a task replace those of `DecideCommands`, `InterveneCommands` and `ArchiveControl`, and no act is lost, including "after task" on a retry and the typed commands where the page takes no commands. A note's field appears after its act is pressed. Decline asks again, and so does Archive on a task that waits, which declines the task first. Each question says only what differs this time, such as the number of changed files that will not be merged, and what is always true of the act is in the button's tip, as the rule that SAL-PL-32b adds to `language.md` requires. "Reject" reads Decline. A choice that a task asks keeps its own options beside the question, as today. `docs/salon/manual/page.md`, `design.md` section 3 and rule 14 of `visual.md` say so. A mock scene shows the states, looked at in light, dark and below 640px. Tests catch a state that offers the wrong acts, Decline acting without asking, and Send back acting with no note.
  Size: large. SAL-TK-414 (979,584 weighted tokens): merged.
- **e** **Decline in the commands.** `salon decline <task>` replaces `salon abandon <task>`, `salon decide <task> decline` replaces `salon decide <task> reject`, and `salon plan change <plan> decline <n>` replaces `salon plan change <plan> reject <n>`. The three old commands are removed and are refused as any unknown command is (`src/Salon.Cli/Program.cs`, `TaskLauncher.cs`). The help, the typed commands the page shows, both messages of `src/Salon.Engine/PlanFinishing.cs` and the plan change that `src/Salon.Cli/PlanCheck.cs` prints name the new commands. What salon says of a declined task or plan change reads "declined", at a gate too (`Format.cs`). A task started by an earlier installed build can still be declined from a terminal and from the page: `task.json` records that the starting build knows `decline` (`TaskInfo`), and for a task without the record `HandOver` passes `abandon` for `decline` and `decide … reject` for `decide … decline`. `Program.IsHandable` lists the new commands. The step updates the Terms table of `language.md`, `docs/salon/README.md`, `docs/salon/manual/commands.md`, `design.md`, and the concepts SAL-CN-2, SAL-CN-3, SAL-CN-7 and SAL-CN-11. Tests catch a new command that is refused, an old command that still acts, and a task of an earlier build that cannot be declined.
  Size: unmarked. SAL-TK-415 (783,083 weighted tokens): merged.
- **f** **One toolbar for plans.** A plan and a plan's step use the toolbar that SAL-PL-32d defines, in place of the buttons of `PlanCommands.razor`. An unapproved plan offers Approve and Other budget; a landing gate Approve, Send back, Decline; a plan out of budget the amount to add, Other amount, Decline; a running plan Message, Add budget, Decline; failed checks Check again; a landing approved and not merged Approve again; a step that is the person's Complete step. Decline is offered wherever "End plan" or "End tasks" is offered today. "Discard" becomes "Revert…" in a menu. `salon plan decide <plan> revert` replaces `salon plan decide <plan> reject`, which is removed and refused (`Program.cs`). The messages of `PlanCheck.cs` that tell the person to type the old command name `revert`, and what salon says of a reverted landing reads "reverted". Revert asks with the number of steps that lose their ticks, such as "Revert 11 steps?", and says nothing else beside the question: that the work is kept under a tag is in the tip and the manual. Every other confirmation of a plan follows the same rule of `language.md`, so the fixed sentences `DiscardTip` and `endTip` leave the questions. The Terms table of `language.md` gains Revert. A plan change offers Approve then Decline beside the change. The gate keeps the parts that SAL-PL-30 adds, drawn by the same widgets (`QuestionWidgets.cs`, `ChooseView.razor`), and no second kind is made. A choice of a gate, and a choice asked away from a gate, is answered by its own options beside the question, never from the toolbar. While a choice of a gate has no answer, the toolbar's Approve is disabled under the label that SAL-PL-30e gives it, and Send back, Decline and Revert stay offered. A plan with a choice asked away from a gate keeps the toolbar of a running plan. A selected choice has no toolbar act of its own. `docs/salon/concepts/SAL-CN-10-gate.md`, `manual/page.md`, `manual/commands.md` and `design.md` say so. A landing turned down reads "reverted" in `docs/salon/concepts/SAL-CN-12-plan-owner.md` too, and the line of `docs/salon/README.md` on SAL-CN-10 says reverting in place of rejecting. A mock scene shows the states, among them a gate with a choice unanswered and a running plan with a choice asked, looked at in light, dark and below 640px. Tests catch an act of today's page that a state no longer offers, Approve offered while a choice of the gate has no answer, Revert acting without the number of steps asked first, and `salon plan decide <plan> reject` still acting.
  Size: large. SAL-TK-416 (888,686 weighted tokens): merged.
- **j** **Authors and planners report.** Authors, planners among them, are given `send_report` with a verdict of done, partly done or needs you, and findings; the last message stays the full account. The texts in `src/Salon.Core/Texts` and `PromptBuilder.cs` ask for the report, and for findings that say only what is particular to the work, as the rule that SAL-PL-32b adds to `language.md` requires. An author's step and a task are drawn with the component of SAL-PL-32b, and an unreported step as SAL-PL-32b draws an unreported review. `docs/salon/design.md` says so. A mock scene shows a partly done step, looked at in light, dark and below 640px. Tests catch a report lost with the attempt and a verdict outside the three accepted. The cases of `salon eval probes` for authors show whether authors do as well as before.
  Size: unmarked. SAL-TK-417 (488,345 weighted tokens): merged.
- **k** **The owner and the Desk report.** The plan's owner and the Desk send the same report with a message, kept with the conversation (`Conversation.cs`, `ConversationHost.cs`) and drawn in the conversation and the plan's column. A short reply needs no report, and a message without one is drawn as today. The texts ask for reports that say only what is particular to the matter, under the same rule of `language.md`. How a conversation takes turns does not change. `src/Salon.Core/Texts/desk.md`, `owner.md` and `docs/salon/design.md` say so. A mock scene shows a reported and an unreported message, looked at in light, dark and below 640px. Tests catch a report drawn on the wrong message. The `desk` and `owner` eval cases show whether either agent does worse.
  Size: unmarked. SAL-TK-424 (549,578 weighted tokens): merged.
- **h** **The column leads with the person.** The column shows title and state, the toolbar, what waits on the person, then figures and findings (`WorldColumn.razor`, `StepDetail.razor`, `TaskDetail.razor`, `salon.css`). What waits on the person includes a gate's quotations and choices, and each choice asked away from a gate with the steps the choice holds, as SAL-PL-30 draws them; none of these is folded behind the figures. A choice is not one of a plan's step marks. The owner's note, roles and transcripts are folded away. A plan shows its steps as a row of small marks by state, each named to a reader who cannot see colour, and a meter for the budget. A plan out of budget shows the meter, what is left to do and what is kept, as live counts and names with no fixed sentence beside them. `docs/salon/manual/page.md` says so. Mock scenes show a task, a plan, a plan with a choice asked away from a gate and a plan out of budget, looked at in light, dark and below 640px. Tests catch a folded account that cannot be opened and a waiting matter, a choice asked away from a gate among them, that the column leaves out.
  Size: large. SAL-TK-426 (499,880 weighted tokens): merged.
- **m** **Agents suggest an act.** A report may name one act, with an amount for a budget act and a reason of at most 120 characters. The act is drawn as the toolbar's own button, with the same question before acting, and only where the person may do the act now. The reason says only what differs this time, and the texts ask for such a reason; what is always true of the act stays in the button's tip, as the rule that SAL-PL-32b adds to `language.md` requires. Approve may be suggested; Decline and Revert are refused, as are an amount of zero or below, an amount above the budget as it stands, and a reason too long. A suggestion passes no note or other text of the agent's to the act. `docs/salon/design.md` and `manual/page.md` say so. A mock scene shows a suggested retry and a suggested amount, looked at in light, dark and below 640px. Tests catch a suggestion that does more than the toolbar's act and a stale suggestion still drawn.
  Size: large. SAL-TK-427 (571,255 weighted tokens): merged.
- **n** **Escalations without commands.** `pass_up` takes a title and may take a suggested act (`Escalations.cs`), and the texts for the owner and the Desk say to suggest an act and not to tell the person to run a command. An escalation is drawn with title, holder and suggested button, and the full text folded. A plan out of budget offers the agent's suggested amount where one was given, and salon's own amount otherwise. `docs/salon/design.md`, `manual/page.md` and `docs/salon/concepts/SAL-CN-3-escalation.md`, which says what `pass_up` takes and what is shown, say so. A mock scene shows an escalation from before and one with a suggestion, looked at in light, dark and below 640px. Tests catch an old escalation that is no longer drawn. The `owner` and `desk` eval cases show whether escalations say less than before.
  Size: unmarked. SAL-TK-430 (473,924 weighted tokens): merged.
- **p** **Try the whole on real work.** The person uses the page on live tasks and a plan, to say whether each state offers the acts expected and whether anything that was needed is now folded away.
  Landed 2026-12-15T09:05:02Z.

## Mends

- SAL-TK-425: merged.

## Landings

- 2026-12-15T02:36:35Z gate c: approved by cowtrix.
- 2026-12-15T02:44:12Z gate c: landed.
- 2026-12-15T09:04:58Z gate p: approved by cowtrix.
- 2026-12-15T09:05:02Z gate p: landed.

## Escalations

Nothing went above the plan's owner.

## Budget

6,795,908 of 15,398,665 weighted tokens used: 6,269,425 by its tasks, 526,483 by its owner's turns.
- Approved with 15,398,665 weighted tokens by cowtrix.

## Friction

- The checks on the plan's branch after it took in main were stopped: the branch moved from 31e179f3577c to ddd8a137cf5f.
- main conflicted with the plan's branch in src/Salon.UI/Components/StepDetail.razor.

By task, as each task's log shows it:

- SAL-TK-412: refused 1, review finding 1.
- SAL-TK-413: refused 2, nothing new 1, review finding 1.
- SAL-TK-414: refused 2, nothing new 1, review finding 1.
- SAL-TK-415: refused 1, nothing new 1, review finding 1.
- SAL-TK-416: refused 1, review finding 1.
- SAL-TK-417: refused 1, waited 1, review finding 1.
- SAL-TK-424: refused 2, review finding 1.
- SAL-TK-425: review finding 1.
- SAL-TK-426: refused 1, went round 2, review finding 1.
- SAL-TK-427: refused 2, waited 1, review finding 1.
- SAL-TK-430: review finding 1.
