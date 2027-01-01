# The Desk takes a definition and listeners, as a Specialist does

A repository may say what its Desk is for and what wakes it, with the committed file, the
acceptance and the listeners that a Specialist has. This plan is the second half of feedback 39,
given by the person on 2027-01-01. The person's words:

> Reorganize how we interact with the Desk. The Desk should just be a Specialist of the entire
> repository, and the same tooling we use to define specialist behaviour should be used to define
> Desk (e.g. listeners), and the inspector for the Desk should therefore be a derivative close to
> the inspector for specialists. We should move things like Waiting on you, Tasks, Plans, Commits
> to what is shown when we have the repo selected, and make that much easier to do (e.g. selecting
> the circle of the repo, or as a tighter solution selecting the repo name at the top of the
> circle, focuses the repo).

`SAL-PL-122` does the page half: the repository gets a column of its own, and the Desk's column is
built from the frame of a Specialist's.

Territory: src/**, tests/**, docs/salon/design.md, docs/salon/manual/**, docs/salon/styles/layout.md, docs/salon/concepts/SAL-CN-4-limit.md, docs/salon/concepts/SAL-CN-19-feedback.md

Specialist: friction

Icon: 🛎️

## What is there already

- `SpecialistDefinition` (`src/Salon.Core/Specialists.cs`) is one committed file,
  `docs/salon/specialists/<name>.json`. `Specialists.Resolve` refuses a definition named `desk`
  (`CheckIdentity`) and any key it does not know. A broken definition does not stop the others.
- `SpecialistActivations` and `SpecialistGrants` keep what a person accepted on the machine, in
  `specialists.json`. A narrower committed definition holds at once, and a wider one waits for
  Confirm. Each look reduces every record of the repository against what is committed.
- `SpecialistListening` (`src/Salon.Core`) holds the intrinsic rules, the shared defaults, the
  local edits and promotion. `SpecialistEvents` and `SpecialistListeners` (`src/Salon.Engine`)
  look for events and keep the edits. A Specialist's own task is one that records its name.
- `SpecialistColumn.razor` draws the Listeners tab with `SpecialistListeners.razor`, over
  `ISpecialistCommands`.
- Nothing defines a Desk. Its standing text, `src/Salon.Core/Texts/desk.md`, is the same in every
  repository. The Desk's `listeners` tool is for Specialists' listeners.
- What gives the Desk a turn is code. `DeskRoom.EscalationDue` looks at tasks the Desk dispatched
  that escalated or wait at a gate of its own, and at the keys that `Escalations.Wakes` names: a
  plan's matter, a failed follow-up record, a Specialist's matter, a held line and news of a fork.
  A held line (`Escalations.HeldKeys`) is what the person said where a pause held the turn, what
  still waited when an abort cut a turn, or an answer to a fork that holds work. The person's
  message gives a turn too, and so does the person's request that the Desk hand over
  (`HandoverRequest`, which `OwnerNews.Pass` looks at). New feedback gives none, and a finished
  task of the Desk's gives none.
- `SAL-PL-122d` makes the frame of the two columns shared and gives the Desk's column the tabs
  Status and Notes.

## Decided

- **The same tooling** (2027-01-01, the person): "The Desk should just be a Specialist of the
  entire repository, and the same tooling we use to define specialist behaviour should be used to
  define Desk (e.g. listeners)".
- **The definition** (2027-01-01, the request): "A repository may commit a definition of its Desk,
  in the same place, form and checks as a Specialist's, changed by the same `specialist` workflow
  and approved by the person in the same way."
- **No definition** (2027-01-01, the request): "A repository with no such definition has the Desk
  of today, with no step to take. A Desk is never \"not activated\", and a definition that is
  broken, gone or not yet accepted leaves a Desk that still answers the person and still takes
  what is passed up to it, and says what is wrong."
- **Intrinsic rules** (2027-01-01, the request): "The rules of today that work relies on are
  intrinsic and cannot be removed: the person's word, what is passed up, and answers to its
  forks."
- **No more power** (2027-01-01, the request): "The Desk gains no power. It still writes no file,
  proposes work and starts none, decides no gate, and changes no definition or protected path by
  itself."
- **The parent** (2027-01-01, the request): "The Desk stays the parent of every Specialist. Nested
  Specialists stay out."
- **The order** (2027-01-01, the request): "First the definition and the listeners that show what
  holds today, with no change of behaviour. Then what can be added."
- **Choice 169 of SAL-TK-1296: today's rules all stay.** 2027-01-01, the person took option a,
  "None: all are intrinsic": "The tab shows each rule and nobody can remove one. The Desk is given
  the same turns as today."
- **Choice 170 of SAL-TK-1296: when the Desk changes its own listeners.** 2027-01-01, the person
  took option a, "Only in a turn that answers you": "You can tell the Desk to watch new feedback
  and it sets the listener. A turn that salon gives by itself cannot change what wakes the Desk."
- **Choice 171 of SAL-TK-1296: a Desk with no cap.** 2027-01-01, the person took option a, "The
  repository's limit alone": "A listener works at once, with nothing committed. One turn takes all
  that waits. With no limit set, only the number of events bounds the cost."

## The author's choices

- **The file is `docs/salon/specialists/desk.json`**, with `name` `desk`. No valid Specialist has
  that name today. An older build reads the file as a broken Specialist named `desk` and loads the
  other definitions, so an older build goes on working.
- **The keys.** Every key but `name` may be left out, so that a definition may hold listeners
  alone.

| Key | For a Desk |
| --- | --- |
| `name` | Holds: `desk`. |
| `goal` | Holds: what the Desk is for in this repository, told to it after its fixed text. |
| `sources` | Holds: told to it, with what changed, as to a Specialist. |
| `progress` | Holds: how its work is judged, told to it. |
| `listeners` | Holds: the shared defaults. |
| `cap` | Holds: the most that turns given by added listeners alone may use in a period, in weighted tokens. It never holds a person's message or a matter passed up. |
| `parent` | Refused: the Desk is the parent of every Specialist and has none. |
| `territory` | Refused: the Desk writes no file and reads the whole repository. |
| `workflows` | Refused: the Desk may propose any workflow, and a person approves each proposal. |
| `rights` | Refused: rights are added to one proposal and shown on it. |
| `reads` | Refused: what the Desk reads follows which repository this machine names to read feedback. |
| `samples` | Refused: a sample serves a Specialist's recommendation, which the Desk has no tool for. |

- **The Desk's file on the machine is its own.** The Desk's accepted definition, its local
  listener edits and what its listeners heard are kept beside `specialists.json`, not in it. An
  older build reads every record of `specialists.json` as a Specialist's and would withdraw and
  rewrite one named `desk`.
- **Own work.** A Desk starts no task. Its own tasks are those that record the Desk as the one
  that dispatched them (`DispatchedBy`), which came from proposals a person approved. Every other
  task of the repository is others' work.
- **No loop.** The Desk writes no file and starts no task, so work of its own that a listener can
  hear has a person's approval behind it. A path listener leaves out the landings of the Desk's
  own tasks. A turn that a listener gives gets no follow-up turn for offering the person no way
  to act (`nudge`).
- **A quiet repository spends what it spends now.** Salon adds no listener by itself, and a Desk
  with no added listener has nothing looked for on its behalf. One turn takes all that waits.
- **A held turn.** A pause, the repository's limit or the `cap` holds a listener's turn and keeps
  what was heard, and nothing is recorded as refused. A person's message is still answered where
  the `cap` is reached.
- **A broken definition.** Where a definition was accepted and the committed one now has a
  problem, added listeners give no turn, as nothing runs on a Specialist whose definition has a
  problem. A definition that was never accepted, or that is removed, leaves the Desk as one with
  no definition, whose local listeners the repository's limit alone bounds.
- **Two listeners on one event** are seen, not prevented. The turn of each names who else hears
  the event, and the standing texts say that the Desk leaves such work to the Specialist.
- **A change of the Desk's definition gives no turn.** The Desk is told at its next turn, so that
  accepting a change costs nothing by itself. A listener may name `definition-changed` to get one.
- **The words on a listener's turn** are "Heard by a listener", beside the sender's name as
  "Passed up by a Specialist" is. One turn takes all that waits, so the words name no one event.
- **The Desk's toolbar** gains Confirm and Decline for a difference, and no Rescan: the server
  looks for what the Desk's listeners name by itself. The Listeners tab keeps Preview rescan,
  which the shared component draws.
- **Two gates.** `SAL-PL-123d` lands the definition and the rules of today, and waits on no page
  work. The Listeners tab lands with the added listeners at `SAL-PL-123j`.
- **Other plans.** `SAL-PL-123e` waits on `SAL-PL-120j`, so that the lines the Desk is told are
  written once, in the one form. The held steps `SAL-PL-86p` and `SAL-PL-86s` may never start, so
  no step waits on them. The tab waits on `SAL-PL-122e`. The clearer comparison of feedback 40 is
  a task of its own, and `SAL-PL-123h` uses what that task leaves.

## Open

Nothing.

## Steps

- [ ] [[a]] {large} **The Desk's definition is read.** `Specialists.Resolve` (`src/Salon.Core/Specialists.cs`) reads `docs/salon/specialists/desk.json` as the Desk's definition and gives it, sound or broken, apart from the Specialists, in a new member `Desk` of `SpecialistSet`. `name`, `goal`, `sources` and `progress` hold. `parent`, `territory`, `workflows`, `rights`, `reads` and `samples` are each refused with the reason the table of keys gives. `cap` is refused as not yet taken until `SAL-PL-123e`, and `listeners` until `SAL-PL-123f`. A draft of the file is checked by the same rules where the `specialist` workflow checks one (`SpecialistLoader.Landing` and `check_definition`). `RoomBoard.Specialists` leaves the file out of the Specialists' names. `desk.md` says which keys a Desk's definition takes, beside the keys of a Specialist's. A test copied from `SpecialistLoaderTests.cs` is to catch a `desk.json` with a `territory` that lands, and a broken `desk.json` that keeps a Specialist from loading or shows as a Specialist named `desk`. The step adds "The Desk's definition" to `server.md`, with the table of keys, and updates what `workflows.md` says of the `specialist` workflow.
  - Files: `src/Salon.Core/Specialists.cs`, `src/Salon.Core/Texts/desk.md`, `src/Salon.Engine/SpecialistLoader.cs`, `src/Salon.Engine/RoomBoard.cs`, `tests/Salon.Engine.Tests/DeskDefinitionTests.cs`, `docs/salon/manual/server.md`, `docs/salon/manual/workflows.md`
  - Same file: other open plans cover these files by folder patterns, for other work. `SAL-PL-114e` is of the plan on how a waiting plan is shown, and `SAL-PL-121a` to `SAL-PL-121c` are of the plan on revising an open proposal. `SAL-PL-117g` mends one cause of engine test time. `SAL-PL-120c` to `SAL-PL-120h` write status lines in one form, and this step adds no status line. A conflict is merged by hand.
- [ ] [[b]] {after a; large} **The Desk's definition is accepted.** `SpecialistActivations` and `SpecialistGrants` keep what was accepted for the Desk, by the code that keeps a Specialist's, in the Desk's own file in salon's data folder. A Desk counts as active: a first committed definition is a difference to Confirm or Decline, a narrower one holds at once and a wider one waits. A definition that is removed leaves the Desk as one with none. `ISpecialistCommands.LookAsync`, `ConfirmAsync` and `DeclineAsync` answer the name `desk`, with the rules of a paired page as for a Specialist. The Desk is told the accepted `goal`, `sources` and `progress` after its fixed text (`DeskRoom`), with each source's last change as `SpecialistSources` tells a Specialist. An accepted change is told at the next turn and gives none. Where the committed definition has a problem, a turn of the Desk is told the problem and goes on. A test is to catch a broken `desk.json` that keeps the Desk from answering the person, and a definition not yet confirmed that reaches the Desk. The step updates the bullet on the **Desk** under "The parts are" in `design.md`, and "The Desk's definition" and "Activation on this machine" in `server.md`.
  - Files: `src/Salon.Core/SpecialistActivation.cs`, `src/Salon.Engine/SpecialistActivations.cs`, `src/Salon.Engine/SpecialistSources.cs`, `src/Salon.Engine/DeskRoom.cs`, `src/Salon.Host/SpecialistCommands.cs`, `tests/Salon.Engine.Tests/DeskAcceptanceTests.cs`, `docs/salon/design.md`, `docs/salon/manual/server.md`
  - Same file: `SAL-PL-120e` changes the status lines of `DeskRoom.cs`; this step changes the Desk's standing text.
  - Same file: `SAL-PL-86p` gives the Desk a `withdraw` tool in `DeskRoom.cs`.
- [ ] [[c]] {after b} **The Desk's rules are listeners.** `SpecialistListening` holds the Desk's intrinsic rules, which name what gives the Desk a turn today: the person's message, also one a pause held; the person's request that the Desk hand over; what still waited when an abort cut a turn; an answer to its fork; news that work an open fork is about has landed or ended; a task of its own that stops or waits at a gate that goes to it; and what plans, follow-up records and Specialists pass up to it. The `listeners` tool and `ISpecialistCommands.ListenersAsync` answer the name `desk` with these rules. `set` and `remove` of an intrinsic rule are refused with the reason, as for a Specialist, and a `set` of any other listener of the Desk is refused as not yet taken, until `SAL-PL-123e`. The code that gives the turns is not changed. A test is to catch an intrinsic rule of the Desk that `set` or `remove` takes away, and a repository with no `desk.json` whose Desk is given a turn for new feedback or for a finished task. The step adds "What gives the Desk a turn" to `server.md`, with the rules.
  - Files: `src/Salon.Core/SpecialistListening.cs`, `src/Salon.Engine/SpecialistListeners.cs`, `src/Salon.Engine/DeskRoom.cs`, `src/Salon.Host/SpecialistCommands.cs`, `src/Salon.Core/Texts/desk.md`, `tests/Salon.Engine.Tests/DeskRulesTests.cs`, `docs/salon/manual/server.md`
  - Same file: `SAL-PL-120e` changes the status lines of `DeskRoom.cs`; this step changes the `listeners` tool.
  - Same file: `SAL-PL-86p` adds a tool to `DeskRoom.cs` and a sentence to `desk.md`, and `SAL-PL-86s` changes a Specialist's waits in `SpecialistListeners.cs`.
- [ ] [[d]] {after c; gate} **Land the definition and today's rules.** Judge the keys the Desk's definition takes and refuses, and the rules that nobody can remove from the Desk. The Desk is given the same turns as before.
  - Read: `docs/salon/manual/server.md`, "The Desk's definition"
  - Read: `docs/salon/manual/server.md`, "What gives the Desk a turn"
- [ ] [[e]] {after d, SAL-PL-120j; large} **Added listeners give the Desk turns.** The person adds, edits and removes a local listener of the Desk with `ISpecialistCommands.SetListenerAsync` and `RemoveListenerAsync`. The Desk's `listeners` tool sets and removes the Desk's own listeners only in a turn that answers the person, that is a turn that was told a message or an answer of the person's; in any other turn the tool refuses with the reason. The Desk's use of the tool on a Specialist's listeners stays as it is. A local listener of the Desk needs no committed definition. Its assignment events are a Specialist's without `activated`, its paths any in the repository, and `own` means the tasks the Desk dispatched. `SpecialistEvents` looks for what the listeners name and keeps it in the Desk's own file, from the moment the first added listener takes effect until the last is gone. `feedback-given` hears only where this machine names the repository to read feedback, and the listeners' view says so elsewhere. The server asks for the turn (`OwnerNews.Pass`), also where the Desk has no conversation yet. The turn is told each thing heard. `listener` is a new value of `ActCauses`, and the cause only of a turn given for listeners alone: where anything else is due too, the turn has the cause and the follow-up turn that it has today. The page names the cause beside the sender and time of the Desk's message of that turn, in the Desk's conversation wherever that is drawn, such as the command bar's panel: `DeskFeed.PromptOf` gives "Heard by a listener", with no subject. No rule of `layout.md` governs those words, and they keep rules 5 and 14 of `language.md`: sentence case, and no full stop after a fragment. `ISpecialistCommands.PreviewAsync` answers the name `desk`. `desk.json` takes `cap`, which counts the weighted tokens of turns given for listeners alone and holds once accepted; a lowered cap holds as soon as it is committed, and a cap raised, or taken out of a definition that stays, waits for Confirm. With no cap the repository's limit alone bounds those turns. Where a definition was accepted and the committed one now has a problem, no added listener gives a turn, and the listeners' view says why. A held or failed turn keeps what it was told for a later turn. The step writes no new kind of event to the Desk's conversation, so an older build still reads the conversation. A test is to catch a listener that gives the Desk no turn or two turns for one event, one that hears the landing of the Desk's own task by its paths, a reached `cap` that holds the person's message, a turn with nothing of the person's in it that sets or removes a listener of the Desk, a listener that gives a turn while the accepted definition is broken, and a Desk with no added listener that gets a new turn. The step updates "What gives the Desk a turn" in `server.md`. The step updates the passage of "The Desk" in `server.md` on the causes of a turn that salon gives on its own word: `listener` joins the causes, and a listener's turn is given no follow-up turn. The step updates "Waking a Specialist" in `SAL-CN-19-feedback.md`, which is to say that the Desk of the reading repository may listen for `feedback-given` too, and the paragraph on a Specialist's cap in `SAL-CN-4-limit.md`, which is to say that the Desk's cap counts only the turns that added listeners give.
  - Files: `src/Salon.Core/Specialists.cs`, `src/Salon.Core/SpecialistListening.cs`, `src/Salon.Core/SpecialistActivation.cs`, `src/Salon.Core/SpecialistInbox.cs`, `src/Salon.Core/Conversation.cs`, `src/Salon.Core/Desk.cs`, `src/Salon.Core/Texts/desk.md`, `src/Salon.Engine/SpecialistEvents.cs`, `src/Salon.Engine/SpecialistListeners.cs`, `src/Salon.Engine/SpecialistActivations.cs`, `src/Salon.Engine/DeskRoom.cs`, `src/Salon.Engine/OwnerNews.cs`, `src/Salon.Engine/ConversationHost.cs`, `src/Salon.Engine/SpendingLimit.cs`, `src/Salon.Cli/Program.cs`, `src/Salon.Host/SpecialistCommands.cs`, `src/Salon.Host/DeskFeed.cs`, `src/Salon.Host/PlanRunner.cs`, `tests/Salon.Engine.Tests/DeskListenersTests.cs`, `docs/salon/manual/server.md`, `docs/salon/concepts/SAL-CN-4-limit.md`, `docs/salon/concepts/SAL-CN-19-feedback.md`
  - Same file: `SAL-PL-86p` changes `Desk.cs`, `DeskRoom.cs` and `desk.md` for forks, and `SAL-PL-86s` changes `SpecialistEvents.cs` and `SpecialistListeners.cs` for a Specialist's waits. Other open plans cover the two concepts by the folder `docs/salon/concepts/**`, for other work.
- [ ] [[f]] {after e} **The Desk has shared default listeners.** `desk.json` takes `listeners`, checked as a Specialist's are, with `activated` refused and no `reads` needed for `feedback-given`. The defaults are accepted as the other keys are, so a new listener waits for Confirm and a removed one stops at once. A local edit overrides a default, and `promote`, in the tool and in `PromoteAsync`, proposes a task of the `specialist` workflow that writes `desk.json`. A test copied from `SpecialistListenersTests.cs` is to catch an unconfirmed default that gives a turn, and a promotion that writes another file than `desk.json`. The step updates "The Desk's definition" and "What gives the Desk a turn" in `server.md`.
  - Files: `src/Salon.Core/Specialists.cs`, `src/Salon.Core/SpecialistListening.cs`, `src/Salon.Core/SpecialistActivation.cs`, `src/Salon.Core/Texts/desk.md`, `src/Salon.Engine/SpecialistListeners.cs`, `src/Salon.Engine/SpecialistEvents.cs`, `src/Salon.Engine/DeskRoom.cs`, `src/Salon.Host/SpecialistCommands.cs`, `tests/Salon.Engine.Tests/DeskListenerDefaultsTests.cs`, `docs/salon/manual/server.md`
  - Same file: other open plans cover these files by folder patterns, for other work. `SAL-PL-117g` mends one cause of engine test time, and `SAL-PL-121a` to `SAL-PL-121c` are of the plan on revising an open proposal. A conflict is merged by hand.
- [ ] [[g]] {after f} **A shared event is seen by both.** A turn of the Desk or of a Specialist that is told of an event also names who else hears that event: the Desk, or an active Specialist whose listeners in effect match it (`SpecialistListening.Match` over their rules). `desk.md` says to leave such work to the Specialist, and `specialist.md` says that the Desk leaves it. The listeners' view gives, beside each rule that names an assignment event, who else hears that event. A test is to catch a `feedback-given` that the Desk and a Specialist both hear, where either turn does not name the other. The step updates "Listeners" in `server.md`.
  - Files: `src/Salon.Core/SpecialistListening.cs`, `src/Salon.Core/Texts/desk.md`, `src/Salon.Core/Texts/specialist.md`, `src/Salon.Engine/SpecialistListeners.cs`, `src/Salon.Engine/SpecialistRoom.cs`, `src/Salon.Engine/DeskRoom.cs`, `tests/Salon.Engine.Tests/SharedEventTests.cs`, `docs/salon/manual/server.md`
  - Same file: `SAL-PL-86p` adds other sentences to `desk.md` and `specialist.md`, and `SAL-PL-86s` changes a Specialist's waits in `specialist.md`, `SpecialistRoom.cs` and `SpecialistListeners.cs`.
- [ ] [[h]] {after g, SAL-PL-122e; large} **The Desk column shows its listeners.** In the right-hand column of the Desk, the frame that `SAL-PL-122d` shares gains a Listeners tab with its count, drawn by `SpecialistListeners.razor` with the name `desk`. Status gives the accepted goal, progress and sources. A problem of the definition, and the rows of a difference that waits, are drawn above the tabs by the same component as a Specialist's, moved out of `SpecialistColumn.razor` with what feedback 40 left of the comparison. The buttons that decide the difference are in the Desk's toolbar and not beside the rows: Confirm and Decline while the difference waits, and Confirm once it is declined. `Acts.cs` says when the Desk offers them, and `Toolbar.razor` draws them with the Desk's Message, Pause, Resume and Abort and sends the difference as drawn, by `ISpecialistCommands` with the name `desk`. A device paired from away is offered Confirm and Decline, and no control that sets, removes, promotes or previews a listener of the Desk: the Listeners tab says "At the machine:" as a Specialist's does. Each rule says who else hears its event. The step changes these lines of "The toolbar" in `layout.md`, so that each holds for the Desk too: what a Desk's and a repository's toolbar offers, where a difference is decided, what a paired device is offered, and that Decline refuses one difference and acts at once. A repository's toolbar stays as it is. `layout.md` keeps that every tab but Status carries its count, and its section on the Desk's column gains the tab and the definition, with the rule that a difference stands open; `page.md` says the same. A scene in `Scenes.cs` shows the Listeners tab of a Desk beside that of a Specialist, wide and at phone width. A test copied from `SpecialistOperationsTests.cs` is to catch a listener added or a Confirm pressed on the Desk's column that does not reach the Desk.
  - Files: `src/Salon.UI/World/**`, `src/Salon.UI/Acts.cs`, `src/Salon.UI/IWorldFeed.cs`, `src/Salon.UI/Components/Toolbar.razor`, `src/Salon.UI/Components/SpecialistToolbar.razor`, `src/Salon.UI/wwwroot/salon.css`, `src/Salon.Host/DeskFeed.cs`, `src/Salon.Mock/**`, `tests/Salon.UI.Tests/DeskListenersTabTests.cs`, `docs/salon/styles/layout.md`, `docs/salon/manual/page.md`
  - Same file: `SAL-PL-86s` changes a Specialist's column, `layout.md` and `page.md` for a wait on a task, and `SAL-PL-86p` changes what `page.md` says of forks.
- [ ] [[j]] {after h; gate} **Land added listeners and the tab.** Judge what bounds the cost of a Desk's listeners, how an event that two hear is seen, and what the Desk's column now holds.
  - Read: `docs/salon/manual/server.md`, "What gives the Desk a turn"
  - Read: account of SAL-PL-123h
- [ ] [[k]] {after j; human} **Wake the Desk with a listener.** On the installed build, open the Desk's column, read what wakes the Desk, add a listener, make its event happen, see the Desk take a turn for it, and remove the listener again.
  - Tell: Good is that the tab lists the rules, the added listener gives one turn that says what it heard, and the same event gives no turn once the listener is removed. Bad is no turn, two turns for one event, or a turn after removal.
