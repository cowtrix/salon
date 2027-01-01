---
task: 20270101-2235-plan
address: SAL-TK-1296
workflow: plan
stopped: gate
started: 2027-01-01T11:35:45Z
ended: 2027-01-01T12:51:38Z
branch: sal/tk-1296
base: e18bf831ae689745e08f1af340b599b901ac14a4
tokens: 1389829
by-model: claude-opus-5-6=383489, claude-sonnet-5-6=622851
budget: 0
---

# Task 20270101-2235-plan

## Task

> Write a plan that lets a repository define its Desk with the tooling that defines a Specialist: a committed definition, listeners that can be seen and edited, and a Listeners tab in the Desk's column. This is the second half of feedback 39, given by the person on 2027-01-01. The person's words:
>
> > Reorganize how we interact with the Desk. The Desk should just be a Specialist of the entire repository, and the same tooling we use to define specialist behaviour should be used to define Desk (e.g. listeners), and the inspector for the Desk should therefore be a derivative close to the inspector for specialists. We should move things like Waiting on you, Tasks, Plans, Commits to what is shown when we have the repo selected, and make that much easier to do (e.g. selecting the circle of the repo, or as a tighter solution selecting the repo name at the top of the circle, focuses the repo).
>
> The page half is SAL-PL-122 (`docs/salon/plans/SAL-PL-122-repository-column-and-desk-column.md`): the repository gets its own column, and the Desk's column is built from the frame of a Specialist's, with the tabs Status and Notes. It leaves the definition, the listeners and the Listeners tab to this plan. Do not plan its work again.
>
> ## What is there now
>
> Found by reading main. Nothing was run.
>
> - A Specialist is defined by `docs/salon/specialists/<name>.json` (`src/Salon.Core/Specialists.cs`, `SpecialistDefinition`): goal, sources, progress, territory, workflows, rights, reads, listeners, samples and cap. A definition named `desk` is refused ("is the Desk's name", `CheckIdentity`). `docs/salon/manual/server.md`, "Specialist definitions", "Activation on this machine" and "Listeners", has the rules.
> - Nothing defines a Desk. What it is for is the fixed text `src/Salon.Core/Texts/desk.md`, the same in every repository. What is kept of one Desk is its conversation and its notes, on the machine.
> - What gives the Desk a turn is fixed in code: the person's word; tasks that escalate and gates that go to it (`Desk.EscalationsDue`, `Desk.GatesDue`); and what `Escalations.Wakes` names by the beginning of a key: plans' matters, failed follow-up records, Specialists' matters, held words and forks (`src/Salon.Core/Escalations.cs` near 246, `src/Salon.Engine/DeskRoom.cs` near 376). Nobody can see these rules on the page, add to them or turn one off.
> - A Specialist's listeners are data: intrinsic `salon:` rules, shared defaults from the definition, and local edits on the machine, with promotion (`src/Salon.Core/SpecialistListening.cs`, `src/Salon.Engine/SpecialistListeners.cs`, `SpecialistEvents.cs`). The page draws them with `src/Salon.UI/World/SpecialistListeners.razor`. The Desk already has the `listeners` tool, for Specialists' listeners only.
> - The Desk of the repository named to read feedback has the feedback tools, but new feedback gives it no turn.
>
> ## What the plan achieves
>
> 1. A repository may commit a definition of its Desk, in the same place, form and checks as a Specialist's, changed by the same `specialist` workflow and approved by the person in the same way. The plan says for each key whether it holds for a Desk and what it means there, and refuses, with a reason, a key that does not. The Desk writes no file, so a territory may have no meaning for it.
> 2. A repository with no such definition has the Desk of today, with no step to take. A Desk is never "not activated", and a definition that is broken, gone or not yet accepted leaves a Desk that still answers the person and still takes what is passed up to it, and says what is wrong.
> 3. What gives the Desk a turn is shown as listeners. The rules of today that work relies on are intrinsic and cannot be removed: the person's word, what is passed up, and answers to its forks. Beyond them the Desk can be given listeners as a Specialist can, on paths, on outcomes of work and on new feedback, as shared defaults or local edits. Say what "own" means for a Desk, which starts no task and whose proposals become tasks.
> 4. The Desk's column gets a Listeners tab from the same component as a Specialist's, and its definition, goal and any difference that waits are shown as a Specialist's are.
> 5. The engine uses the Specialist's code for definitions, acceptance and listeners for both, and not a second copy of it for the Desk.
> 6. The documents say it: `design.md`, `server.md`, `page.md`, `docs/salon/styles/layout.md` and the texts given to the Desk and to those who draft definitions.
>
> ## Bounds
>
> - The Desk gains no power. It still writes no file, proposes work and starts none, decides no gate, and changes no definition or protected path by itself. `docs/salon/design.md` says so, and the person's words ask for the same tooling, not for more leave.
> - The Desk stays the parent of every Specialist. Nested Specialists stay out.
> - No listener may give the Desk a turn for its own doing in a loop, and a quiet repository must not begin to spend more than now. Say what bounds the cost of a Desk's listeners, and what happens to a turn of its own that a limit or a pause holds.
> - Two listeners on the same event, one of the Desk's and one of a Specialist's, such as new feedback, must not make both take up the same work unawares. Say how this is seen or prevented.
> - An older build reading the new file, and a machine where the Desk's conversation already exists, must go on working.
>
> ## Order
>
> - The Listeners tab comes after `SAL-PL-122e`, which lands the shared frame of the two columns. Work in the engine need not wait for it.
> - SAL-PL-120 is running and changes the status lines in `DeskRoom.cs`, and SAL-PL-86 has steps left that touch a Specialist's waits. Read both documents for files in common, and order the steps or name the overlap.
> - Feedback 40 asks for a clearer comparison of a Specialist's definition, "Current" against "Proposed". It is with the repository's Desk as a small task of its own. Use what it leaves and do not plan it here.
> - First the definition and the listeners that show what holds today, with no change of behaviour. Then what can be added. Keep the plan small, with a gate where the person can judge each of the two.
>
> Where the code does not settle something that the person could reasonably want otherwise, such as which of today's rules may be turned off, ask the person, with the choice you recommend.
>
> ## How to tell it is done
>
> - Tests: a repository with no Desk definition gives the Desk the same turns as before; a broken definition still lets the Desk answer the person; an intrinsic rule cannot be removed; and a listener added to the Desk gives it one turn for one event.
> - A scene shows the Listeners tab of a Desk beside that of a Specialist, wide and at phone width.
> - The person, on the installed build, opens the Desk's column, reads what wakes it, adds a listener, sees the Desk take a turn for it, and removes it again.
>
> Write this line in the plan's document, on a line of its own:
>
> Specialist: friction

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| plan | 1 | claude-sonnet-5-6 (high) | asked: I drafted the plan for SAL-PL-123, but three choices need your answer before it's complete. It is in `docs/salon/plans/SAL-PL-123-the-desk-is-defined-like-a-specialist.md`.  **What the plan does** - A repository can commit `docs/salon/specialists/desk.json`. It takes `name`, `goal`, `sources`, `progress`, `listeners` and `cap`. It refuses `parent`, `territory`, `workflows`, `rights`, `reads` and `samples`, each with a reason. - You confirm or decline changes to it as you do for a Specialist. - The first landing shows the definition and today's wake rules, with the same turns as now. - The second adds your own listeners, then the Listeners tab once `SAL-PL-122e` has landed.  **Your three choices**  \| Choice \| Question \| My recommendation \| \| --- \| --- \| --- \| \| 169 \| May any of today's wake rules be turned off, including news that work a fork is about has landed or ended? \| No, keep them all. \| \| 170 \| May the Desk add or remove its own listeners? \| Only in a turn that answers you. \| \| 171 \| What bounds the cost of your listeners when no `cap` is set? \| The repository's limit alone. With no limit set, only the number of events bounds it. \|  **Left to do:** once you answer, each choice gets a "Decided" entry and its sentence goes into `SAL-PL-123c` or `SAL-PL-123e`.  **Not verified:** I ran no build, tests or plan check. My account of the code, including how an older build would treat `desk.json`, comes from reading it at `e18bf831ae68`. | 358873 | fbbdf1e4 |
| plan | 2 | claude-sonnet-5-6 (high) | passed: I've written plan SAL-PL-123. It lets a repository define its Desk in `docs/salon/specialists/desk.json`, accepted the way a Specialist's definition is, and gives the Desk listeners and a Listeners tab.  **Your three answers, recorded under "Decided"** - **Today's wake rules:** all are intrinsic. The tab shows each one and none can be removed. - **The Desk changing its own listeners:** only in a turn that answers you. - **A Desk with no `cap`:** only the repository's spending limit bounds added listeners.  **Order of work** 1. **Definition and today's rules (SAL-PL-123a to c, gate d):** the file is read and checked, then accepted, and today's rules are shown as listeners. The Desk gets the same turns as today. 2. **Added listeners and the tab (SAL-PL-123e to h, gate j):** you can add listeners, share them through the file, and see when the Desk and a Specialist both listen for one event. The Desk column then gets its Listeners tab. 3. **Your check (SAL-PL-123k):** on the installed build, you add a listener, see it give a turn, and remove it.  The tab waits on SAL-PL-122e, and added listeners wait on SAL-PL-120j.  **Choices I made that you might want otherwise** - The Desk definition can hold a name, goal, sources, progress, listeners and a cap. Parent, territory, workflows, rights, reads and samples are refused, each with a reason. - Two listeners on the same event are shown, not prevented. - A definition that is missing, or was never accepted, leaves you with today's Desk. If an accepted one later breaks, the Desk still answers you, but added listeners stop until it's fixed. - An older build would read `desk.json` as a broken Specialist called `desk`.  **Not verified** - I ran no build, test or plan check. The plan's account of the code comes from reading it, including what an older build would do. - SAL-PL-121, about revising open proposals, was approved while I was planning, but its document isn't in my copy. I haven't checked it for overlap; it may share `Desk.cs`, `DeskRoom.cs` or `desk.md` with this plan. | 55509 | eee81ab2 |
| check | 1 | driver | failed: check failed: plans | 0 |  |
| plan | 3 | claude-sonnet-5-6 (high) | passed: I've written plan SAL-PL-123 (`docs/salon/plans/SAL-PL-123-the-desk-is-defined-like-a-specialist.md`). It lets a repository define its Desk in `docs/salon/specialists/desk.json`, accepted the way a Specialist's definition is, and gives the Desk listeners and a Listeners tab. No code changed.  **This attempt** The plan check refused `SAL-PL-123a` and `SAL-PL-123f` for sharing files with other open plans with no order between them. I added a `Same file:` note to each, giving why the files can be shared, and added no new waits.  **Your three answers, recorded under "Decided"** - **Today's wake rules:** all are intrinsic. The tab shows each one and none can be removed. - **The Desk changing its own listeners:** only in a turn that answers you. - **A Desk with no `cap`:** only the repository's spending limit bounds added listeners.  **Order of work** 1. **Definition and today's rules (`SAL-PL-123a` to `SAL-PL-123c`, gate `SAL-PL-123d`):** the file is read and checked, then accepted, and today's rules are shown as listeners. The Desk gets the same turns as today. 2. **Added listeners and the tab (`SAL-PL-123e` to `SAL-PL-123h`, gate `SAL-PL-123j`):** you can add listeners, share them through the file, and see when the Desk and a Specialist both listen for one event. The Desk column then gets its Listeners tab. 3. **Your check (`SAL-PL-123k`):** on the installed build, you add a listener, see it give a turn, and remove it.  Added listeners wait on `SAL-PL-120j`, and the tab waits on `SAL-PL-122e`.  **Choices I made that you might want otherwise** - The Desk definition can hold a name, goal, sources, progress, listeners and a cap. Parent, territory, workflows, rights, reads and samples are refused, each with a reason. - Two listeners on the same event are shown, not prevented. - A definition that is missing, or was never accepted, leaves you with today's Desk. If an accepted one later breaks, the Desk still answers you, but added listeners stop until it's fixed. - An older build would read `desk.json` as a broken Specialist called `desk`.  **Not verified** - I ran no build, test or plan check. The `check` step will show whether the file clashes are gone. - The plan's account of the code comes from reading it, including what an older build would do. - `SAL-PL-121` (revising open proposals) and step `SAL-PL-114e` aren't in my copy of the project, so my reasons for sharing files with them rest on the plans' titles. `SAL-PL-121` may change `Desk.cs`, `DeskRoom.cs` or `desk.md` in ways that matter here, so read it before approving. | 76055 | e508bbf9 |
| check | 2 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-6 (high) | failed: - to fix: SAL-CN-19 and SAL-CN-4 are left out of the plan   `SAL-PL-123e` lets new feedback wake the Desk and gives the Desk a `cap`. Two concepts describe this behaviour, and neither is in the `Territory:` line nor in any step.      - `docs/salon/concepts/SAL-CN-19-feedback.md`, "Waking a Specialist", says that a Specialist of the reading repository that reads `feedback` may listen for `feedback-given`, with the 10 and 60 minute rules. After `SAL-PL-123e` the Desk may listen too.   - `docs/salon/concepts/SAL-CN-4-limit.md`, last paragraph: "A Specialist also has a **cap**", which counts its own turns and its delegated tasks. The Desk's cap differs: it counts only turns given by added listeners.      Add both files to `Territory:` and to the `Files:` of `SAL-PL-123e`, and say in the step that it updates them. - to fix: SAL-PL-123e leaves the list of turn causes stale   `SAL-PL-123e` adds a value to `ActCauses` and says it updates only "What gives the Desk a turn" in `server.md`. The causes are described in another section, "The Desk" (near line 414): the cause is `escalation`, `gate` or `specialist`, and such a turn that ends with no way for the person to act is warned of once (`nudge`). The plan gives a listener's turn no nudge, so that passage becomes wrong in two ways. Say in the step that it updates this passage, with the new cause and the exception from the follow-up turn. - to fix: SAL-PL-123e draws a cause but names no place or rule   `SAL-PL-123e` says "the page says that cause (`DeskFeed`)". `DeskFeed.PromptOf` gives the few words shown with an agent's message, such as "Passed up by a Specialist". The step does not say where on the page the words appear (the message of that turn in the Desk's conversation, in the command bar), and names no rule of `layout.md` or `language.md` that it was checked against. Name the place, the rule and the words. - to fix: SAL-PL-123h changes toolbar rules without saying so   `SAL-PL-123h` says the difference, "with Confirm and Decline", is drawn above the tabs by the same component. `layout.md`, "The toolbar", has rules on this that the step neither names nor changes:      - "A Desk and a repository have one that offers Message, Pause, Resume and Abort." With a difference to decide, the Desk's toolbar offers more.   - "A Specialist's difference is decided in the toolbar and not beside its rows". In the code the buttons are in `SpecialistToolbar.razor`. The step's sentence reads as if they stood with the rows.   - A device paired from away is offered no listener controls, and the column says "At the machine:". The step does not say what holds for the Desk's Listeners tab.      Say that the buttons are in the Desk's toolbar and the rows above the tabs, and that the step changes these lines of "The toolbar".      `Files:` must follow. `src/Salon.UI/Components/Toolbar.razor` hosts `SpecialistToolbar` (line 65) for a Specialist, and `src/Salon.UI/Acts.cs` holds what each state offers, with the acts on a difference (near line 263). Neither is in the `Files:` of `SAL-PL-123h`. Add them, or say how the Desk's toolbar gets the acts without them. - to fix: SAL-PL-123c leaves out the hand-over as a cause of a turn   "What is there already" and `SAL-PL-123c` list what gives the Desk a turn today, and the tab is to show every rule. One is missing. `OwnerNews.Pass` (near line 889) also makes the Desk due a turn where `HandoverRequest` is not null: the person's request that the Desk hand over. `Escalations.HeldKeys` also covers what was pending when an abort cut a turn, where `SAL-PL-123c` names only a message that a pause held. Add both to the account of the code and to the rules of `SAL-PL-123c`, or say that the rule for the person's word covers them. - to fix: design.md has no section "The Desk"   Small. `SAL-PL-123b` says it updates "The Desk" in `design.md`. That file has no heading of that name, only one bullet on the Desk under "The parts are". The section "The Desk" is in `docs/salon/manual/server.md`. Name the bullet. - unverified: Overlap with SAL-PL-121 and SAL-PL-114e   `SAL-PL-123a` and `SAL-PL-123f` give reasons for sharing files with steps of SAL-PL-121 and with `SAL-PL-114e`. No document of SAL-PL-121 is in this checkout, and the document of SAL-PL-114 here has no step e, so the reasons could not be checked. Before approving, open both plans and compare their `Files:` and texts with these two steps. The expected result is that they change neither the `listeners` tool nor what the Desk is told about definitions. | 382558 |  |
| plan | 4 | claude-sonnet-5-6 (high) | passed: I've written the plan, `SAL-PL-123`, at `docs/salon/plans/SAL-PL-123-the-desk-is-defined-like-a-specialist.md`, with all six review findings fixed. No code changed.  **What it does** - A repository can commit `docs/salon/specialists/desk.json`, which you accept on your machine as you do a Specialist's definition. - The Desk gets listeners and a Listeners tab in its column. - `SAL-PL-123a` to `c`, landing at gate `d`, add the definition and show today's rules. The Desk gets the same turns as now. - `SAL-PL-123e` to `h`, landing at gate `j`, add your own listeners and the tab. `SAL-PL-123k` is your check on the installed build. - `SAL-PL-123e` waits on `SAL-PL-120j`, and `SAL-PL-123h` waits on `SAL-PL-122e`.  **Your three answers, as built in** - All of today's rules are intrinsic, so nobody can remove one. - The Desk changes its own listeners only in a turn that answers you. - With no cap set, only the repository's limit bounds listener turns.  **Fixed since the last review** - `SAL-PL-123e` now updates `SAL-CN-19`, `SAL-CN-4` and the list of turn causes in `server.md`. A turn given for listeners alone reads "Heard by a listener". - `SAL-PL-123h` puts Confirm and Decline in the Desk's toolbar and says which `layout.md` rules change. - `SAL-PL-123c` now counts your hand-over request, and anything still waiting after an abort, among the rules. - `SAL-PL-123b` now names the Desk bullet in `design.md`.  **Choices you might want otherwise** - **Definition keys:** it takes `name`, `goal`, `sources`, `progress`, `listeners` and `cap`. It refuses `parent`, `territory`, `workflows`, `rights`, `reads` and `samples`. - **Shared events:** if the Desk and a Specialist hear the same event, both are told who else hears it. Nothing stops them both acting. - **Broken definition:** if one you had accepted breaks, added listeners stop giving turns, but the Desk still answers you. - **Older builds:** one will show `desk.json` as a broken Specialist named `desk`, and otherwise keep working. - **No Rescan button:** the Desk's toolbar has none. The Listeners tab keeps Preview rescan.  **Not verified** - `SAL-PL-121` and step `SAL-PL-114e` aren't in my copy of the project. Before approving, compare their files and text with `SAL-PL-123a` and `f`. I expect they change neither the `listeners` tool nor what the Desk is told about definitions. `SAL-PL-121` may share other Desk files with this plan. - I ran no plan check, build or test. The `check` step runs the plan check next, and my account of today's code comes from reading it. | 132414 | 7b123343 |
| check | 3 | driver | passed: checks passed | 0 |  |
| review | 2 | claude-opus-5-6 (high) | passed: - unverified: Overlap with SAL-PL-121 and SAL-PL-114e   Steps a and f say that SAL-PL-121a to SAL-PL-121c and SAL-PL-114e cover the same files for other work. Neither plan is in this checkout: a search of docs/salon/plans finds the two addresses only in SAL-PL-123 itself. Before approving, open both plans and compare their Files and step texts with SAL-PL-123a and SAL-PL-123f. Expected: neither changes the keys of a definition, the `listeners` tool or what the Desk is told of definitions. If one does, the order between the steps needs a wait and not a merge by hand. - follow-up: Steps e and g name no StatusLine file   SAL-PL-120h makes the sentences that salon tells an agent come from `StatusLine`, and a source test there fails on those made elsewhere. SAL-PL-123e (the turn is told each thing heard) and SAL-PL-123g (the turn names who else hears the event) both come after it and add such sentences, but their Files name no `src/Salon.Core/StatusLine*.cs`. Step g also leaves out `src/Salon.Engine/SpecialistTurns.cs`, where `SpecialistTurns.Say` words a Specialist's batch today. The plan's Territory has `src/**`, so the work is not blocked. Whoever does these steps should expect to change those files, and a concurrent plan that looks for overlaps by Files will not see it. | 384420 |  |

## Texts that judged

- review attempt 2: role `6B78692D716DC8E8`, templates `DF5324D104E7C1F4`

## Checks

- check attempt 1: `plans` exited 1
- check attempt 2: `plans` exited 0
- check attempt 3: `plans` exited 0

## Tool calls

- plan attempt 1: `read_board` 1, `read_file` 34, `list_files` 7, `search_files` 47, `plan_note` 1
- plan attempt 2: `list_files` 1, `read_file` 2, `search_files` 1, `plan_note` 1
- plan attempt 3: `list_files` 1, `read_file` 6, `search_files` 8, `read_board` 1, `plan_note` 1
- review attempt 1: `read_file` 24, `search_files` 22, `list_files` 1
- plan attempt 4: `search_files` 23, `read_file` 22, `plan_note` 1
- review attempt 2: `read_file` 28, `search_files` 23, `list_files` 2, 1 refused

## Session compressions

- plan attempt 1: 1
- plan attempt 2: 1
- review attempt 1: 1
- plan attempt 4: 1
- review attempt 2: 1

## Loops

- check back to plan, iteration 1
- review back to plan, iteration 1

## Friction

- waited: 18 min in all to start or for the machine's resources
- refused: review attempt 2: `read_file` refused once: "More than one match. The first two start on lines 381 and 598. Give a longer anchor or read by line."
- review finding: review attempt 2: passed with findings: "- unverified: Overlap with SAL-PL-121 and SAL-PL-114e   Steps a and f say that SAL-PL-121a to SAL-PL-121c and SAL-PL-114e cover the same files for other work. Neither plan is in this checkout: a search of docs/salon/plans finds the two addresses only in SAL-PL-123 itself. Before approving, open both plans and compare their Files and step texts with SAL-PL-123a and SAL-PL-123f. Expected: neither changes the keys of a definition, the `listeners` tool or what the Desk is told of definitions. If one does, the order between the steps needs a wait and not a merge by hand. - follow-up: Steps e and g name no StatusLine file   SAL-PL-120h makes the sentences that salon tells an agent come from `StatusLine`, and a source test there fails on those made elsewhere. SAL-PL-123e (the turn is told each thing heard) and SAL-PL-123g (the turn names who else hears the event) both come after it and add such sentences, but their Files name no `src/Salon.Core/StatusLine*.cs`. Step g also leaves out `src/Salon.Engine/SpecialistTurns.cs`, where `SpecialistTurns.Say` words a Specialist's batch today. The plan's Territory has `src/**`, so the work is not blocked. Whoever does these steps should expect to change those files, and a concurrent plan that looks for overlaps by Files will not see it."

Said by agents, in their own words:

- plan attempt 3:
  > The plans check reads newer plans than the planner's worktree holds: SAL-PL-121 and step SAL-PL-114e were refused against but could not be read, so the Same file reasons rest on plan titles. It also named the clashes only after a whole attempt. Merging main's plan documents into the step's worktree, or letting a planner run the plan check, would spare both.

## Files reported changed

- `docs/salon/plans/SAL-PL-123-the-desk-is-defined-like-a-specialist.md`
