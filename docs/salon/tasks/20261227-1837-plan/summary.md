---
task: 20261227-1837-plan
address: SAL-TK-1030
workflow: plan
stopped: gate
started: 2026-12-27T07:37:15Z
ended: 2026-12-27T07:50:31Z
branch: sal/tk-1030
base: 63d41151e59548e65ccb26822861f66b0992e792
tokens: 1227657
by-model: claude-opus-5-6=406958, claude-sonnet-5-6=413741
budget: 0
---

# Task 20261227-1837-plan

## Task

> Plan a small set of fixes so that whatever a Specialist passes up to the Desk reliably gets a turn of the Desk, and the person can see on the page that it did.
>
> ## The request
>
> Feedback 2 (friction, given 2026-12-27 02:02Z on build 1095a74106ae, with the repository project-nova open): "Give Desk a turn when a specialist passes something up."
>
> The focus was on a folded line in the chat bar that read: "▸ passed to the Desk Interface · Add web/Worlds.Tests/** to Interface's paths · NOV-PL-20a landed web/Worlds.Tests, ...". So this was a gap: `pass_up` with `about` empty, no task behind it, raised by the Specialist Interface. The window was 414 by 785 pixels.
>
> The person has since said that this comes first, because the small fixes of the friction Specialist reach the Desk only this way.
>
> ## What is there already
>
> Read at main c320f78130c4. Nothing below was run.
>
> - The turn is already built, by SAL-PL-47d. `SpecialistRoom.PassUp` records `PassedUp` under `gap:<n>`. `OwnerNews.PassSpecialistGaps` (src/Salon.Engine/OwnerNews.cs) tells the Desk once, under `Escalations.GapDeskKey`. `Escalations.Wakes` accepts that key, `OwnerNews.Pass` returns the turn due, and `PlanRunner.PassAsync` (src/Salon.Host/PlanRunner.cs) asks for it.
> - Two tests in tests/Salon.Engine.Tests/SpecialistEscalationTests.cs hold the success path: a gap makes a turn due, and one raised during a Desk turn is due after it.
> - SAL-CN-3 and docs/salon/manual/server.md ("A Specialist raises a gap") both say that the Desk is given a turn.
>
> So do not build the turn a second time. Find why the person saw none.
>
> ## Faults found by reading
>
> 1. A gap is lost when the Desk's turn fails or is refused. `Owner.Waits` is false once `FailedUpTo` has reached the line, so no further turn is due for that gap. A plan's escalation goes on to the person in that case (`Escalations.Ended`, then `Passed`). Nothing does this for a gap, so neither the Desk nor the person is prompted again. The words stay pending and reach the Desk only with some later turn.
> 2. The page cannot show whether the Desk had its turn. `DeskFeed.PassedToDesk` (src/Salon.Host/DeskFeed.cs) draws each item as an `OtherWidget`, whose state is always Ended. `OtherView.razor` gives it the badge "Ended" from the moment it is raised.
> 3. The item has the wrong time. Its time is `picture.LastTurn`, the Specialist's latest turn, or the present time where there is none. It is not the time of the pass-up. `ConversationRows` puts the newest first, so each later turn of the Specialist lifts every old item above the Desk's reply, and an answered matter looks unanswered. The right time is already kept, in `ConversationState.PassedAt`.
> 4. `PlanRunner.RunOnceAsync` goes to the next repository (`continue`) when `scheduler.Next` throws, before `PassAsync`. In a repository whose plans cannot be read, no gap reaches the Desk.
>
> ## What is not known
>
> Which of these the person met in project-nova. It may have been a lost turn, or an answered matter that the page showed as unanswered, or a cause not listed here. The friction Specialist did not read project-nova's logs, since they are another repository's. The plan is not to rest on a guess: ask the person whether the Desk ever replied about Interface's paths, if the answer changes the steps. Also look for other ways a turn that is due is not given, such as a detached `desk turn` process that starts and then gives no turn while `_deskAsked` holds the same key.
>
> ## What the plan is to achieve
>
> - Every matter a Specialist passes up gets a turn of the Desk that ends well, or visibly waits on the person. A failed or refused turn does not lose it. Say how it is tried again or put to the person, with a bound, so that a Desk that keeps failing does not spend without end. A pause and the provider's usage limit keep holding turns as they do now.
> - A gap reaches the Desk also where the repository's plans cannot be read.
> - In the Desk's conversation the item stands at the time it was passed up and keeps that place. It says in plain words how it stands: waiting for the Desk's turn, being answered, answered (with a way to the Desk's reply), or not answered because the turn failed, with the reason.
> - It reads well at phone width as well as on a wide screen.
>
> ## Where
>
> Likely src/Salon.Core (Escalations.cs, Conversation.cs, SpecialistPicture.cs), src/Salon.Engine (OwnerNews.cs, SpecialistPictures.cs), src/Salon.Host (PlanRunner.cs, DeskFeed.cs), src/Salon.UI and src/Salon.Mock for the item and its scene, their tests, SAL-CN-3, docs/salon/manual/server.md and page.md, and docs/salon/styles/layout.md if it speaks of the item.
>
> SAL-PL-94 is running and also changes OwnerNews.cs and the feed, and SAL-PL-91 is running and changes the page and the manual. Give each step that shares a file with them a `Same file:` item. No step should need to wait for either plan unless you find that it must.
>
> ## Out of scope
>
> - Any new right for the Desk or a Specialist. What the Desk may do about a gap stays: it proposes work or a wider definition.
> - The layout of the plane (feedback 1) and changes to running plans (feedback 3). Each gets a plan of its own.
>
> ## How to tell it is done
>
> - Tests catch: a gap whose Desk turn failed or was refused and which nobody is told of again; a repeated failure that spends without a bound; a gap not told where the plans cannot be read; an item that moves when the Specialist takes a later turn; an item that says answered before the Desk's turn ended well.
> - A scene shows the item in each state, looked at in light and dark, at 1280 x 720 and 390 x 844.
> - A human step after the landed build is installed: have a Specialist pass up a small matter while the Desk is idle. The Desk takes a turn without being asked, and the item goes from waiting to answered and leads to the reply.
>
> Keep it small: about two building steps, one for the turn and one for the page, then a gate and the trial. The plan takes up feedback 2, so name it in the document.
>
> Write this line in the plan's document, on a line of its own:
>
> Specialist: friction

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| plan | 1 | claude-sonnet-5-6 (high) | passed: I wrote plan SAL-PL-95 in `docs/salon/plans/SAL-PL-95-specialist-gaps-get-a-desk-turn.md`. It takes up feedback 2 and carries the `Specialist: friction` line. I changed no code.  **Why a gap can get no turn.** The code bears out the four faults in the request, and reading it turned up a fifth. If a Desk turn is cut off, the next attempt marks it failed and then finds nothing left to give a turn for. I also found that a `desk turn` which reports it has started but records nothing is never asked for again until the server restarts.  **Steps** 1. **The turn:** a failed, refused or cut-off turn is tried once more, and an unreadable plan no longer blocks gaps. 2. **The page:** each passed matter stays at the time it was passed up. It shows waiting, being answered, answered (with a Reply button) or not answered. 3. **Gate:** you judge the result and the new scene. 4. **Trial:** you have a Specialist pass up a small matter on the installed build.  **Choices of mine to check before you approve** - After two failed tries, a gap waits on you and asks you to send the Desk a message. I added no retry button. - Gaps already lost get one more try once the build is installed. That costs a Desk turn in each repository that has one. - Matters tied to a task or a plan are not retried, because they already end up waiting on you.  I didn't ask whether the Desk ever replied about Interface's paths, since either answer leads to the same steps.  I couldn't verify anything by running it, and I don't know which fault you met in project-nova. | 351574 | 0e1f5a88 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-6 (high) | failed: - to fix: The four step titles lack a full stop   The titles of SAL-PL-95a, SAL-PL-95b, SAL-PL-95c and SAL-PL-95d are bold runs with no full stop at the end, such as `**A gap always gets the Desk's turn** In ...`. `src/Salon.Core/StepTitles.cs:14` reads a title only where the bold run ends in `.**`, and `docs/salon/concepts/SAL-CN-7-plan.md:43` says the same. `StepTitles.Written` therefore finds no title in any of the four, and the page names each step by its first words, cut at 40 characters, so the gate is headed "Land the turn and the item Judge ...". The `plans` check does not refuse a missing title. Fix: end each title with a full stop inside the bold marks, such as `**Land the turn and the item.**`. - to fix: Gate SAL-PL-95c points to pictures nobody can open   The gate says "The pictures of the scene `passed-up` are in the transcript of SAL-PL-95b." This sends the person elsewhere to read, which a gate may not do. The sentence also looks untrue: `docs/salon/manual/workflows.md` says that pictures are available only from the scratch directory of the same attempt, `docs/salon/plans/done/look_plan.md:80` says they are not kept, and a search of `src/Salon.UI` found an image drawn only for a repository's icon. Fix: remove the sentence. SAL-PL-95b already has its account say what the pictures showed, and the gate already quotes that account. - to fix: SAL-PL-95b leaves two parts of page.md out of date   SAL-PL-95b updates only "the Specialists part" of `docs/salon/manual/page.md`. Two other parts of that file describe what the step changes. The bullet "`serve --mock <scene>`" lists every scene, and the step adds the scene `passed-up`. The bullet "Every pending item has one shape" names the item views (`ProposalView`, `AskView`, `ChooseView`, `EscalationView`) and says when an item is open, answered or ended; the step adds a new view and new standings. The step changes the same rule in `layout.md`, so the two documents would disagree. Fix: have SAL-PL-95b name both bullets among what it updates in `page.md`. The file is already in `Files:` and in the territory. - to fix: The display title could head another plan   `Display title: Matters passed to the Desk` names the part and not the change. It would fit any plan about passing up, such as the one that first built it. Fix: name the change as well, for example "No passed-up matter is lost". - unverified: The fault behind feedback 2 is not known   The plan says under "Open" that it does not know which fault the person met in project-nova, because its logs were not read. I could not read them either. The faults the plan lists are borne out by the code, but nothing shows that one of them caused the feedback. | 459524 |  |
| plan | 2 | claude-sonnet-5-6 (high) | passed: I wrote plan `SAL-PL-95` in `docs/salon/plans/SAL-PL-95-specialist-gaps-get-a-desk-turn.md`. It takes up feedback 2 and carries the `Specialist: friction` line. I changed no code.  **Why a gap can get no turn.** The turn is already built, but reading the code showed these ways for a gap to miss it:  - A failed or refused Desk turn is never tried again, and nothing puts the gap to you. - A turn that is cut off is marked failed, and no new turn follows. - A `desk turn` that reports it has started but records nothing isn't asked for again until the server restarts. - A repository whose plans can't be read passes no gaps to the Desk.  The page also shows every passed matter as "Ended", at a time that moves whenever the Specialist takes a later turn.  **Steps** 1. **`SAL-PL-95a`, the turn:** a gap whose turn failed, was refused or was cut off is tried once more. Unreadable plans no longer block gaps. 2. **`SAL-PL-95b`, the page:** each matter stays at the time it was passed up. It shows waiting, being answered, answered (with a Reply button) or not answered. 3. **`SAL-PL-95c`, gate:** you judge the retry rule, the item's words and the account of how it looked. The gate can't show you the pictures themselves. 4. **`SAL-PL-95d`, trial:** on the installed build, you have a Specialist pass up a small matter. You check that the item reads well on a phone and a wide screen.  **Choices of mine to check before you approve** - After two failed tries, a gap waits on you and asks you to send the Desk a message. I added no retry button. - Gaps already lost get one more try once the build is installed. That costs a Desk turn in each repository that has one. - Matters tied to a task or a plan aren't retried, because they already wait on you.  I didn't ask whether the Desk ever replied about Interface's paths, since either answer leads to the same steps.  **Fixed after review** - The step titles now end in full stops. - The gate no longer points to pictures you can't open. - `SAL-PL-95b` now updates all the affected parts of `page.md`. - The display title is now "No passed-up matter is lost".  **Not verified:** nothing was run, and I don't know which of these faults you met in project-nova, because its logs weren't read. | 62167 | ce873ca7 |
| check | 2 | driver | passed: checks passed | 0 |  |
| review | 2 | claude-opus-5-6 (high) | passed: - unverified: Fault met in project-nova is still not known   The plan says under "Open" that it is not known which fault the person met when a passed-up matter got no turn of the Desk. The logs of project-nova were not read, by the author or by this review. The faults that SAL-PL-95a mends are real in the code I compared (`OwnerNews.Pass`, `PlanRunner.RunOnceAsync`, `Conversation`), but nothing shows that one of them is the fault the person met. SAL-PL-95d, the trial of a gap on the installed build, is what would show it. | 354392 |  |

## Texts that judged

- review attempt 2: role `3E357EACC4702827`, templates `4479FB3B385C022F`

## Checks

- check attempt 1: `plans` exited 0
- check attempt 2: `plans` exited 0

## Tool calls

- plan attempt 1: `search_files` 35, `read_file` 41, `list_files` 2, `plan_note` 1
- review attempt 1: `read_file` 21, `search_files` 25, `list_files` 2
- plan attempt 2: `list_files` 1, `read_file` 5, `search_files` 5, `plan_note` 1
- review attempt 2: `read_file` 18, `search_files` 15

## Session compressions

- plan attempt 1: 1
- review attempt 1: 1
- review attempt 2: 1

## Loops

- review back to plan, iteration 1

## Friction

- review finding: review attempt 2: passed with findings: "- unverified: Fault met in project-nova is still not known   The plan says under "Open" that it is not known which fault the person met when a passed-up matter got no turn of the Desk. The logs of project-nova were not read, by the author or by this review. The faults that SAL-PL-95a mends are real in the code I compared (`OwnerNews.Pass`, `PlanRunner.RunOnceAsync`, `Conversation`), but nothing shows that one of them is the fault the person met. SAL-PL-95d, the trial of a gap on the installed build, is what would show it."

## Files reported changed

- `docs/salon/plans/SAL-PL-95-specialist-gaps-get-a-desk-turn.md`
