---
plan: SAL-PL-30
outcome: finished
approved: 2026-12-13T14:41:32Z
ended: 2026-12-14T04:12:34Z
branch: sal/pl-30
into: main
base: 6ed1c10285c3932f1e5e61a3f3aec4309cd47cae
tokens: 10460999
budget: 10875000
---

# Plan SAL-PL-30

Finished: its last gate, k, landed in main.

## Steps

- **a** **Choices are read and checked.** `Salon.Core` reads a choice as a node of a plan: a line marked `choice`, written `{after c; choice}` or `{at k; choice}`, where `k` is a gate, with 2 to 6 indented lines `- a) <label> | <what it leads to> | <cost to undo>`. `(recommended)` after the letter marks at most one option, which then has a line `- Why: <reason>`. A choice of ticks has, in place of options, lines ``- Does: <step address>`` or ``- Does: <id>, <id> of `<path>` ``. The mark `unawaited` says that nothing waits on a choice. A choice written `at k` waits on what `k` waits on, `k` is passed only once the choice is answered, and whatever waits on the choice also waits on `k`. The gate a choice is written at does not count as something that waits on the choice. `Salon.Core` also reads a gate's indented lines ``- Read: `<path>`, <heading in quotes, or the id of a list item>``, `- Read: account of <step address>` and ``- Read: added lines holding `<words>` ``, in a new `src/Salon.Core/GateLines.cs`. A choice is never run, takes no size, and is named in `after` by letter or address, from its own plan or another. `Plans.Check` and `Plans.CheckTogether` refuse, naming the line and the choice: - an `after` naming a choice that does not exist or is dropped, and a circle through a choice - a choice with no `after` and no `at` - a choice that nothing waits on and is not marked `unawaited` - a choice marked `unawaited` that something waits on, or that is not written `at` a gate - a choice that no gate of its plan lands, unless the choice is marked `unawaited` - a step whose words give the address of a choice, or `[[x]]` of a choice, that the step does not wait on - options that the rules of `Questions.cs` refuse - a step that waits on a step that a `Does:` line names - a `Read:` line beneath a step that is not a gate
  Size: large. SAL-TK-370 (1,808,209 weighted tokens): merged.
- **b** **A gate quotes what it names.** When a landing's checks pass, `Salon.Engine` quotes each `Read:` line of the gate from the commit that passed: the named section or list item with its indented lines, what the author of the named step said at the end of the step's task, or the lines the landing adds that hold the words. Salon records the quotations in the plan's log as a new event in `src/Salon.Core/PlanRun.cs`, with a size limit, and a quotation that is cut says so. A reference that finds nothing is recorded and shown as not found, never left out. `PlanLandingView` (`PlanView.cs`) carries the quotations and `salon plan show` (`src/Salon.Cli/PlanCheck.cs`) prints them under the gate. SAL-CN-10 says so. Tests on the simulated repository reach a gate and read what `salon plan show` prints, including after the branch moves and the gate is shown again.
  Size: large. SAL-TK-371 (937,667 weighted tokens): merged.
- **c** **The page shows what to read.** The landing section of `src/Salon.UI/Components/PlanCommands.razor` shows each quotation of `PlanLandingView` under a heading that names the quotation's source and says nothing more, with markdown drawn as long text is, and a long quotation folded. `src/Salon.Mock/Scenes.cs` gains a scene `gate-asks` with a gate that has two quotations, one not found. `docs/salon/manual/page.md` says what a gate shows and lists the scene. A test checks that the page shows the quoted text at the gate. The step looks at the scene with `look`, light and dark, and at a narrow width.
  Size: unmarked. SAL-TK-372 (246,439 weighted tokens): merged.
- **d** **A gate's choices are answered.** The gate that SAL-PL-30b records also holds each choice written `at` the gate. An answer is an option's letter, words, or both. Answers are new events of the plan's log, taken by a new function of `PlanLandings.cs`, and may be changed until the gate is decided. `salon plan answer <choice address> <letter or words>` gives an answer, and `salon plan show` prints each choice, its address and its answer. Approve is refused while a choice has no answer, and the refusal names the unanswered choices. Send back and reject are not refused. On approve, the landing's commit ticks each answered choice and writes its answer as a list item under "Decided" headed with the choice's address and title, by a new function in `PlanQuestions.cs` that places the item as `PlanQuestions.Move` places an entry. A gate shown again keeps the answers already given, and a rejected landing's answers are not kept. In `src/Salon.Core/Owner.cs`, what the owner is told of an approved landing, and of a landing sent back, quotes the answers. SAL-CN-10, SAL-CN-7, SAL-CN-12 and `docs/salon/manual/commands.md` say so. Tests on the simulated repository check what approve says with a choice unanswered, what the plan's document holds after an approval, that a step waiting on a choice starts only after that approval, and what `salon plan show` prints after a gate is shown again.
  Size: unmarked. SAL-TK-373 (840,862 weighted tokens): merged.
- **m** **Work waits on a choice.** A choice written `{after ...; choice}` is asked once everything it waits on is done. `PlanSchedule.Ready` (`PlanRun.cs`) starts no step that waits on an unanswered choice, directly or through other steps, and goes on with every other step. `salon plan answer`, which SAL-PL-30d defines, answers such a choice without a gate, and refuses a change once a task has begun on a step that waits on the choice. `salon plan show` and `PlanView` list an asked choice as waiting on the person. The next landing's commit ticks the choice and writes the answer as SAL-PL-30d does; no commit is made on the plan's branch while a gate is shown. `PlanScheduler.cs` tells a step's task the question and answer of each choice the step waits on, directly or through other steps, and of no other choice, and tells the task to stop and say so where its work needs a choice it was not given. The owner is told of each answer. `Plans.ForTask` refuses a task for a step that waits on an unanswered choice. SAL-CN-7, SAL-CN-8, SAL-CN-12 and `docs/salon/manual/commands.md` say so. The step adds a point at the end of section 2, "Plan documents", of `docs/salon/design.md`: a step that waits on a choice starts only once the choice is answered, and is told no other choice. Tests on the simulated repository check which steps start before and after an answer, and which answers a started step is told.
  Size: unmarked. SAL-TK-374 (1,559,514 weighted tokens): merged.
- **e** **The page offers the choices.** `PlanCommands.razor` draws each choice of a gate, and each choice that SAL-PL-30m asks, with the widgets of `QuestionWidgets.cs` and `ChooseView.razor`, with no way to withdraw a choice, and sends an answer through `IPlanMoves`, carried out by `src/Salon.Host/PlanMoves.cs` with the functions of SAL-PL-30d. An answered choice can be changed on the page for as long as `salon plan answer` allows: `ChooseView.razor` today offers its buttons only while a choice is open. A choice of a task stays as it is. Approve is disabled while a choice of the gate is unanswered, under a short label such as "2 choices to answer". A choice that SAL-PL-30m asks shows the steps it holds, and appears wherever the page shows that something waits on the person. Words follow "Words on the page" under "Decided". The scene `gate-asks` gains a choice with a recommended option, one without, and one asked away from the gate. `docs/salon/manual/page.md` says so. Tests answer on the page, change an answer, and check what the page then shows and offers. The step looks at the scene with `look`.
  Size: unmarked. SAL-TK-375 (828,341 weighted tokens): merged.
- **f** **The gate offers other plans' ticks.** A choice with `Does:` lines takes several answers, or none, with an option for every step named, however many there are. Each option quotes the named step's line, and says where the named step is the last open step of a plan without an address. `salon plan answer` takes several letters, or `none`, and `none` is an answer. On approve, `PlanLandings.cs` commits the picked ticks to the other plans' documents on the plan's branch, in a commit of their own, merged with the landing. A step written `- [ ] R9.` or `- [ ] **A1**` is found by that id; a new function in `Salon.Core` ticks the step, and nothing else in the file changes. A step ticked meanwhile, no longer found, or of a plan approved meanwhile, is not ticked, is said in the output and does not stop the landing. SAL-CN-10, SAL-CN-8 and `docs/salon/manual/commands.md` say so. Tests on the simulated repository check the documents on the repository's branch after approving with some, all and none picked.
  Size: unmarked. SAL-TK-376 (785,293 weighted tokens): merged.
- **g** **The page ticks several at once.** The choice that SAL-PL-30f defines is drawn by `ChooseView.razor` with a box for each option and one button that sends the set, an empty set being an answer. A set already sent can be changed until the gate is decided. Words follow "Words on the page" under "Decided". The scene `gate-asks` gains such a choice with seven options. `docs/salon/manual/page.md` says so. A test picks two boxes and checks the answer the page sends. The step looks at the scene with `look`.
  Size: small. SAL-TK-377 (426,606 weighted tokens): merged.
- **h** **The owner adds what the work found.** When a gate's checks pass in a plan that has an owner, the owner is told, and is given a tool `show_at_gate` with which the owner adds quotations, by the references of SAL-PL-30a, short findings in the owner's own words, marked on the page as the owner's, and choices at the gate. With each choice the owner names the steps that wait on it, or says that the choice is `unawaited`. Salon gives the choice the next free letter, and refuses the call, saying why, where the plan's graph with the choice and the new waits added fails a rule that SAL-PL-30a holds against an approved plan, or where a named step is ticked or has a task. The two rules that SAL-PL-30a keeps to a plan not yet approved do not apply, because everything that a gate waits on is ticked by the time the owner adds a choice at the gate. The added choice and waits are kept in the plan's log, are shown at the gate with the steps they hold, hold the scheduler at once, and are written into the plan's document by the landing's commit. A rejected landing drops them. The tool's text says that a choice asks only about what the work found or what the person can judge only by seeing the work. The gate is held from being shown for that one owner turn, as a ready step is held for its brief: where the turn ends without a call, fails or cannot be given, the gate is shown with what the plan's lines name. While the gate is held, the repository's branch is not taken into the plan's branch. The step updates section 2, point 13 of `docs/salon/design.md`, which says a landing that passed has its gate shown. The step changes `src/Salon.Core/Owner.cs`, the owner's tools and `PlanScheduler.cs` in `src/Salon.Engine`, `src/Salon.Core/Texts/owner.md`, a new `owner-tool-show-at-gate.md`, the landing section of `PlanCommands.razor` and the scene `gate-asks`. SAL-CN-12, SAL-CN-10, SAL-CN-11 and `docs/salon/manual/page.md` say so. Tests on the simulated repository check a refused choice, a step held by an added choice, what the plan's document holds after the approval, and what `salon plan show` shows after a turn without a call and after a failed turn. A further test moves the repository's branch while the gate is held and checks that the gate is shown for the commit that passed. The step looks at the scene with `look`.
  Size: large. SAL-TK-378 (1,483,010 weighted tokens): merged.
- **j** **The texts plan with choices.** `plan.md`, `owner.md`, `owner-tool-propose-change.md`, `review-plan.md` and any other text in `src/Salon.Core/Texts/` that tells an agent how a plan is written say: a gate's line never sends the person elsewhere to read or to tick; what is to be read is a `Read:` line, a decision is a choice line, and steps of other plans done by the plan are a choice of ticks, in the forms SAL-PL-30a defines. `plan.md` says that a plan holds a choice only where work must come before the answer, that every other question is asked while planning, and that every step whose work depends on a choice waits on the choice. The owner's brief gives no answer of a choice that the step does not wait on. `review-plan.md` gives a plan's reviewer only what code cannot find: a step that would be built differently by another answer and does not wait on the choice, a choice marked `unawaited` that a step depends on, and a choice whose answer the person could have given while the plan was written. The step updates the bullets of section 3 of `docs/salon/design.md` on the `plan` workflow and on SAL-TK-211. The changed texts pass `TextRulesTests` and `docs/salon/styles/language.md`. No new test.
  Size: unmarked. SAL-TK-382 (550,371 weighted tokens): merged.
- **k** **The person looks it over.** The person reads what is named here and, having used the gate, says whether a task's final gate should show and ask in the same way. The recommended answer is that a later plan does so, because an approval given unread is as likely at a task's gate as at a plan's. - Read: `docs/salon/plans/SAL-PL-30-gates-show-and-ask.md`, "What the check proves" - Read: account of SAL-PL-30g - Read: account of SAL-PL-30h
  Landed 2026-12-14T04:12:34Z.

## Mends

- SAL-TK-380: merged.

## Landings

- 2026-12-14T03:57:56Z gate k: approved by cowtrix.
- 2026-12-14T04:06:05Z gate k: checks at 18d5dd237b38. No check was run there. Carried: 'build' passed at 97fad185955b (4 paths changed since); 'test' passed at 97fad185955b (4 paths changed since).
- 2026-12-14T04:12:34Z gate k: landed.

## Carried after taking in

- 2026-12-14T04:02:27Z checks at 18d5dd237b38. No check was run there. Carried: 'build' passed at 97fad185955b (4 paths changed since); 'test' passed at 97fad185955b (4 paths changed since).

## Escalations

- The plan has used 7645511 weighted tokens of its budget of 7500000: 7207781 by its tasks and 437730 by your turns. Each of its tasks stops before its next agent step, and no step starts, until the budget is raised. Raising it is the user's to do, with `salon plan budget`, and you have no tool for it.
  It went as far as the Desk.
  The plan's owner passed it up, saying: "SAL-PL-30 is over budget (7.64M of 7.5M). Left: finish SAL-PL-30g (SAL-TK-377, stopped), then h (large) and j, before gate k. My rough estimate is that about 3.5M more weighted tokens are needed; a smaller raise is likely to stop it again in h."
- The plan has used 9514062 weighted tokens of its budget of 9375000: 8915941 by its tasks and 598121 by your turns. Each of its tasks stops before its next agent step, and no step starts, until the budget is raised. Raising it is the user's to do, with `salon plan budget`, and you have no tool for it.
  It went as far as the user.
  The plan's owner passed it up, saying: "SAL-PL-30 is over budget (9.51M of 9.375M). SAL-PL-30a to 30h and 30m are merged. Left: SAL-PL-30j (changes to agent texts and design.md) and the owner's turns up to gate SAL-PL-30k. My rough estimate is that about 1M more weighted tokens would cover that, with a little room for a mend if the gate's checks fail."
  The Desk passed it up, saying: "Add 1M: `salon plan budget SAL-PL-30 1000000`. Only step j (agent texts, design.md) and your gate k are left; steps a to h and m are merged. I know of no cause outside the plan: the steps were just dearer than budgeted."

## Budget

10,460,999 of 10,875,000 weighted tokens used: 9,550,290 by its tasks, 910,709 by its owner's turns.
- Approved with 7,500,000 weighted tokens by cowtrix.
- 1,875,000 weighted tokens added by the Desk.
- 1,500,000 weighted tokens added by cowtrix.

## Friction

- The budget was added to by the Desk.
- The budget was added to.
- The check 'build' failed on the plan's branch after it took in main.
- The check 'build' failed on the plan's branch after it took in main.

By task, as each task's log shows it:

- SAL-TK-370: broke off 3, went round 3, nothing new 2, waited 1, stopped 1, review finding 1, said 1.
- SAL-TK-371: nothing new 1, review finding 1.
- SAL-TK-372: review finding 1.
- SAL-TK-373: nothing new 1, review finding 1.
- SAL-TK-374: refused 2, nothing new 1, review finding 1.
- SAL-TK-375: refused 3, waited 1, review finding 1.
- SAL-TK-376: waited 1, review finding 1.
- SAL-TK-377: refused 2, waited 1, stopped 1, review finding 1.
- SAL-TK-378: refused 3, broke off 1, nothing new 1, review finding 1, said 1.
- SAL-TK-380: review finding 1.
- SAL-TK-382: nothing new 1, review finding 1.

Said by agents, in their own words:

- SAL-TK-370 implement attempt 2:
  > `test` with `select` drops the tier filter, so a class-name substring (e.g. "Owner", "PlanRun") also runs process tests and hits the 10-minute limit with no results. It cost three calls over two attempts, about 30 minutes. Keeping the Tier filter when `select` is given would have spared it.
- SAL-TK-378 implement attempt 1:
  > A test call stopped at 603 s left five .NET Host processes running. They locked tests/Salon.Host.Tests' salon.dll and Salon.Core.dll, so later build calls failed and Host and Core tests could not be rebuilt for the rest of the attempt. Ending a stopped call's child processes would have spared it.
