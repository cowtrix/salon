# Passing up to the Desk: a failed turn loses no matter, and the chat shows how each stands

> "Give Desk a turn when a specialist passes something up." (feedback 2, friction, 27 December
> 2026)

This plan takes up feedback 2. The turn on a Specialist's gap was built by SAL-PL-47d, so it is
not built again: the plan closes the ways a gap is left without that turn, and makes the item in
the Desk's conversation say how the matter stands.

Territory: src/Salon.Core/**, src/Salon.Engine/**, src/Salon.Host/**, src/Salon.UI/**, src/Salon.Mock/**, tests/Salon.Core.Tests/**, tests/Salon.Engine.Tests/**, tests/Salon.Host.Tests/**, tests/Salon.UI.Tests/**, docs/salon/concepts/SAL-CN-3-escalation.md, docs/salon/manual/server.md, docs/salon/manual/page.md, docs/salon/styles/layout.md

Icon: 📨

Display title: No passed-up matter is lost

Specialist: friction

## What is there already

Read from the code; nothing was run.

- A gap is kept by `SpecialistRoom.PassUp` as `PassedUp` under `gap:<n>` in the Specialist's
  conversation. `OwnerNews.PassSpecialistGaps` tells the Desk of it once, under
  `Escalations.GapDeskKey`. `Escalations.Wakes` accepts the key, `OwnerNews.Pass` returns the turn
  due, and `PlanRunner.PassAsync` starts `salon desk turn`.
- `Owner.Waits` is false once `ConversationState.FailedUpTo` has reached the line that told the
  Desk. A failed turn or a refusal (`TurnRefused`, as at a spending limit) therefore ends the
  gap's claim to a turn. A plan's escalation then goes on to the person; nothing does so for a gap.
- A turn that was cut off (its process gone) is closed as failed by the next
  `ConversationHost.RunTurnAsync`, which then asks `DeskRoom.EscalationDue` whether to give a turn.
  For a gap told to the cut turn the answer is no, so the process started for it gives none.
- `PlanRunner.PassAsync` asks once for each state (last pending line, open turn, cut or limit). A
  `desk turn` that printed `driving` and then recorded nothing leaves that state as it was, and
  nothing asks again until the server restarts.
- `PlanRunner.RunOnceAsync` goes to the next repository when `PlanScheduler.Next` throws, before
  `PassAsync` and `SpecialistsAsync`. In `OwnerNews.Pass`, plans are read before and after the gaps
  are told, and an exception there that is not caught loses the whole answer.
- `DeskFeed.PassedToDesk` draws each matter as an `OtherWidget`, which is always ended, at the time
  of the Specialist's latest turn (`SpecialistPicture.LastTurn`), or now where it had none.
  `ConversationRows` sorts newest first, so later turns lift old items above the Desk's replies.
  The time of the pass-up is kept in `ConversationState.PassedAt`.
- The Desk's mark waits on the person by `DeskFeed.Asks` and `WaitRule.OpenItems`, which count
  what the Desk's own conversation holds.
- A matter of a plan's task passed up by a Specialist goes on to the person where the Desk's turn
  fails (`Escalations.Ended`). A matter of a task of no plan waits on the person at the task all
  the while (`OwnerNews.PassSpecialistTasks`).

## Decided

- **The turn and the sight of it.** The person asked (feedback 2): "Give Desk a turn when a
  specialist passes something up." The request for this plan (27 December 2026) asks that every
  matter a Specialist passes up "gets a turn of the Desk that ends well, or visibly waits on the
  person", and that the person "can see on the page that it did".
- **It comes first,** because the small fixes of the friction Specialist reach the Desk only this
  way (the request).
- **The item** stands at the time it was passed up and keeps that place. It says whether it is
  "waiting for the Desk's turn, being answered, answered (with a way to the Desk's reply), or not
  answered because the turn failed, with the reason" (the request).
- **No new right** for the Desk or a Specialist (the request).
- **A pause and the provider's usage limit keep holding turns** as they do now (the request).

## The author's choices

- **Two tries, then the person.** A gap whose Desk turn failed, was refused or was cut off is
  asked about once more, at once, and no third time. So a gap costs at most two turns by itself.
  It then waits on the person. A turn cut by an abort or ended at the usage limit is not a try.
- **No new button or command.** An unanswered gap says to send the Desk a message, which is how a
  failed turn is tried again now. Any later turn that ends well answers it, since it is still
  pending.
- **Only a gap is tried again.** A matter of a plan's task already goes to the person when the
  Desk's turn fails, and one of a task of no plan already waits at its task. Trying those again
  would spend for nothing that is lost.
- **A turn asked for and never recorded counts as a try** after a minute in which no process held
  the conversation. A launch that fails is recorded as refused already; this covers one that
  reports success and does nothing.
- **Gaps already lost get one more turn** once the build is installed, since the tries are read
  from the log. One turn of a repository's Desk takes all of its gaps together.
- **The item keeps a row of its own** and is not moved into the Desk's reply, as an escalation's
  item is, because it is to keep its place.
- **The person was not asked whether the Desk replied about Interface's paths.** Either answer
  leads to the same steps: a lost turn and an answered matter shown as unanswered are both mended.

## Open

- Which of the faults the person met in project-nova is not known. Its logs were not read.
- How a test makes a repository's plans unreadable so that `PlanScheduler.Next` throws.
- Whether a message of the Desk's in the panel can be focused by `focusAction` in `chat.js` as an
  item is, or needs a mark of its own.

## Steps

- [x] [[a]] {by SAL-TK-1035; large} **A gap always gets the Desk's turn.** In `Salon.Core`, the fold of a conversation (`ConversationState`) keeps each failed try at answering: a turn that ended unsuccessfully, neither aborted nor at the provider's limit, with the `UpTo` it was told of and its problem; and a refusal, with its place in the log. The fold also keeps the `UpTo` of each turn that ended well. A failure that lost the session, and that `ConversationHost.RunTurnAsync` gives again at once to a new session, is not a try of its own. `Escalations` defines, from the Desk's conversation and the key a matter is told under, how that matter stands: waiting for the Desk, being answered, answered (with the turn that answered), or not answered (with the latest failed try's reason). A gap's key (`specialist:<name>:gap:<n>`) waits on the Desk until a turn ends well or two tries have failed. Every other key waits as `Owner.Waits` has it now. `OwnerNews.Pass`, `DeskRoom.EscalationDue`, `DeskRoom.ActCause` and `DeskRoom.ActSubject` use that one rule, so a gap whose turn failed, was refused or was cut off is asked about once more and no third time. `PlanRunner.PassAsync` tells one state of the Desk from the next by its failed tries too. Where a `desk turn` that `PassAsync` asked for has recorded nothing a minute later, no process holds the conversation and the same turn is still due, `PassAsync` records the refusal "The Desk was asked for a turn and gave none." (`OwnerNews.DeskRefused`). Gaps are told to the Desk before anything reads plans. `OwnerNews.Pass` returns the due turn also where a plan cannot be read. `PlanRunner.RunOnceAsync` runs `PassAsync` and `SpecialistsAsync` where `PlanScheduler.Next` throws, instead of going to the next repository. A pause and the usage limit hold turns as they do now. Update "A Specialist raises a gap" in `docs/salon/manual/server.md`, and `docs/salon/concepts/SAL-CN-3-escalation.md`. Tests: in `tests/Salon.Engine.Tests/SpecialistEscalationTests.cs`, copying `A_gap_raised_while_the_desks_turn_runs_is_told_at_once_and_starts_no_turn_until_that_one_has_ended`, a gap whose turn failed, was refused or was cut off is due once more, after two such tries no turn is due, and a later turn on the person's message answers it. In `tests/Salon.Host.Tests`, copying the runner in `PauseHoldTests`, a gap gets a turn asked for in a repository whose plans cannot be read, and a turn asked for and never given is recorded as refused and asked for twice at most. In `tests/Salon.Core.Tests`, no matter stands as answered before its turn has ended well.
    - Files: `src/Salon.Core/Conversation.cs`, `src/Salon.Core/Escalations.cs`, `src/Salon.Engine/ConversationHost.cs`, `src/Salon.Engine/OwnerNews.cs`, `src/Salon.Engine/DeskRoom.cs`, `src/Salon.Host/PlanRunner.cs`, `tests/Salon.Core.Tests/**`, `tests/Salon.Engine.Tests/**`, `tests/Salon.Host.Tests/**`, `docs/salon/manual/server.md`, `docs/salon/concepts/SAL-CN-3-escalation.md`
    - Same file: SAL-PL-94 and SAL-PL-91 change other behaviour in `OwnerNews.cs`, `PlanRunner.cs`, `DeskRoom.cs`, the host's tests, the manual and the concepts. This step changes only when the Desk is due a turn and how a matter passed to it stands.
- [x] [[b]] {after a; by SAL-TK-1038; large} **Show how a passed matter stands.** This is the plan's main step: it mends the fault the person met. By the person's report of 27 December 2026 from the conversation of project-nova's Desk, a matter of its Specialist Interface was told to the Desk at 18:20:01Z on 26 December 2026, the Desk's turn began at 18:20:13Z, it answered at 18:20:26Z and put a choice to the person at 18:20:35Z, and the page did not show that the Desk had answered. This takes the place of what "Open" says of a fault not known and of what "The author's choices" says of the person not being asked: the Desk replied, and no turn was lost there. The lost turns and the unreadable plans that SAL-PL-95a mends were found by reading the code, and the person did not report them. SAL-PL-95a comes first because the item shows the standing that `Escalations` gives, which rests on the tries and the answering turn that SAL-PL-95a has the conversation keep. In the command bar, in the Desk's conversation, each matter a Specialist passed up (`DeskFeed.PassedToDesk`, drawn now by `OtherView` with the badge "Ended") becomes an item of its own kind, with its widget in `src/Salon.UI/IWorldFeed.cs` and its view under `src/Salon.UI/World/Widgets`. The item's time is the pass-up's (`ConversationState.PassedAt` of the Specialist's conversation, as `EscalationWidgets` uses the Desk's), and no later turn of the Specialist or the Desk moves it. The feed places the item among the conversation's messages by that time, so that `ConversationRows` joins items into one row only where no message lies between them. The item's standing is the one `Escalations` gives for the Desk's key of the matter: `GapDeskKey` for a gap, the same key for a matter of a task of no plan, and `DeskKey` with its plan for a matter of a plan's task. The standing is read on the folded line without opening it: "Waiting for the Desk's turn", "Being answered", "Answered" or "Not answered: the turn failed". A turn whose process is gone is not "Being answered". An answered item has a "Reply" button beside its line, which scrolls to the last message of the Desk's turn that answered and focuses it; where that turn said nothing, the item has no button. An item not answered is an open card with the reason. A gap not answered says "Send the Desk a message to try again." and waits on the person: in the closed bar's count, as a sign on the Desk's mark and in the repository's count (`DeskFeed.Asks`, `WaitRule`). No button on the card answers a gap. A matter of a task or a plan not answered says that it waits on the person at its task or escalation, and is not counted a second time. A matter of a task or a plan that the Desk was never told of, and that no longer waits, is shown ended. In `docs/salon/styles/layout.md`, the rule that every pending item has one shape says what this item does while it waits for the Desk, when it is answered and when it is not. In `docs/salon/manual/page.md`, update what the Specialists part says of a matter passed to the Desk, the bullet "Every pending item has one shape", which names the item views and says when an item is open, answered or ended, and the list of scenes in the bullet "`serve --mock <scene>`". Add a scene `passed-up` to `src/Salon.Mock/Scenes.cs` with a matter in each state and the Desk's reply, and look at it in light and dark, at 1280 x 720 and 390 x 844, saying in the account the words shown for each standing and what the pictures showed. Tests: in `tests/Salon.Host.Tests`, copying the `PassedAt` tests of an escalation's time in `DeskTests.cs`, an item keeps its time and place after the Specialist takes a later turn, it does not say answered while the Desk's turn runs or after one failed, and a gap not answered makes the Desk wait on the person until a later turn ends well.
  - Files: `src/Salon.Core/Escalations.cs`, `src/Salon.Core/SpecialistPicture.cs`, `src/Salon.Core/WaitRule.cs`, `src/Salon.Engine/SpecialistPictures.cs`, `src/Salon.Host/DeskFeed.cs`, `src/Salon.UI/**`, `src/Salon.Mock/**`, `tests/Salon.Host.Tests/**`, `tests/Salon.UI.Tests/**`, `docs/salon/manual/page.md`, `docs/salon/styles/layout.md`
  - Same file: SAL-PL-91 and SAL-PL-94 change other behaviour in the feed, the page, the mock, the host's tests, the manual and the layout rules. This step changes only the item for a matter passed to the Desk and what counts it.
- [x] [[c]] {after b; gate} **Gap retries and item standings land.** Judge from the two accounts whether two tries and then a message of yours is what you want for an unanswered gap, and whether the item's words and what the pictures showed are what you want.
    - Read: account of SAL-PL-95a
    - Read: account of SAL-PL-95b
- [ ] [[d]] {after c; human} **Try a gap on the installed build.** Once the landed build is installed and the server runs it, wait until the Desk is idle, then send a Specialist a message asking it to pass up to the Desk a small matter with no task behind it. Open the Desk's chat. The step passes where all of these hold: the Desk takes a turn without being asked; the item goes from "Waiting for the Desk's turn" to "Answered" (it may show "Being answered" between) and stays at the time it was passed up; "Reply" leads to what the Desk said about the matter; and the item reads well on a phone as well as on a wide screen. Fail the step otherwise, with what the item said.
