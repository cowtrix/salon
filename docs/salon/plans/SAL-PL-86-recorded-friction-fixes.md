# Finishing, stopping and briefing: the fixes salon still owes for its frictions

Display title: Leftover friction fixes

Icon: 🧹

This plan builds what is left of the steps A1 to A16 of the observed fixes. The old list is
`docs/salon/plans/done/observed_fixes_plan.md`, and it says for each old id which step of this plan
holds it. The person said of frictions (2026-12-18): "The fix is tracked by a plan step or a task."

Territory: src/Salon.Cli/**, src/Salon.Core/**, src/Salon.Engine/**, src/Salon.Host/**, src/Salon.UI/**, src/Salon.SourceControl.Git/**, tests/**, docs/salon/manual/**, docs/salon/concepts/**, docs/salon/styles/layout.md

## What is there already

- **Finishing a plan.** `PlanFinishing.Finish` in `src/Salon.Engine/PlanFinishing.cs` moves a finished
  plan to `docs/salon/plans/done/`. Only `salon plan finish` calls it (`PlanCheck.cs`).
- **Stopping from a terminal.** `salon decline` calls `Driver.GiveUpAsync` and `salon plan decline`
  calls `PlanCheck.DeclineAsync`, each on one command (`Program.cs`). Who stopped a task is recorded
  (`GivenUp.By`).
- **Builds.** `salon` on the path starts the build in use, and that build continues every task
  (`docs/salon/manual/installing.md`). A running `salon serve` keeps the build it started as, and the
  commands it runs use that build too (`Composition.ThisSalon`).
- **Notes to a retried step.** `PromptBuilder.RetryNotes` gives each note its date and tells the author
  to keep an earlier note unless a later note withdraws it.
- **Questions of an agent.** The Desk withdraws its proposals and drafts, not its forks. A Specialist
  has `withdraw` for its forks. A plan's owner has no tool that asks, so it has no question to withdraw.
- **Renames and deletions.** An author deletes and moves files with salon's `delete` and `move` tools
  (`docs/salon/plans/done/SAL-PL-22-file-deletion.md`, `SAL-PL-80-copy-and-move-files.md`), and a
  rename only of case takes two moves.
- **Role models.** `roleModels` accepts `specialist`. `docs/salon/manual/model-roles.json` sets `desk`
  and `owner` and not `specialist`.

## Decided

- The person, 2026-12-25: A3, A1, A6 and A8 come first. "No later step holds one of them up."
- The person, 2026-12-25: A2 lies close to SAL-PL-85. "It waits on the right step of that plan, or is
  left to that plan."
- The person, 2026-12-25: the person wants to drop single steps when approving. No step rests on
  another unless it must, and one that does says so in its line.
- The person, 2026-12-25: the steps must not stand in two places.

## The author's choices

- **No old step is dropped as built.** A5, A6, A7, A8, A11 and A12 are partly built. The other ten are
  not built. Each step below asks only for what is left.
- **A6 is smaller than its old words.** `resume` and `decide` no longer hand a task to the build that
  started it, so a fix reaches the task from a terminal, and no task has to be started again. What is
  left is a server that runs an older build than the one in use.
- **A8.** Dates and the keeping of earlier notes are built. What is left is which note is latest, and
  that a later note replaces what it contradicts.
- **A11.** The owner has nothing to withdraw, so only the Desk gets a tool.
- **Order.** Steps after `SAL-PL-86e` wait on it, so that no later work is on the plan's branch when
  the first four steps land. That wait takes no step along when one of the first four is dropped.
- **Shared standing texts.** Several steps add sentences to the same files under
  `src/Salon.Core/Texts/`. Each adds its own sentences, so they have no order among themselves.
- **A2 is two steps.** `SAL-PL-86f` records what became of a stopped step and needs no kept session.
  `SAL-PL-86w` takes the step up in its session. `SAL-PL-86w` waits on `SAL-PL-85q`, the gate that
  lands the answer to `SAL-PL-85r`. Waiting on `SAL-PL-85n` alone would build on sessions that the
  answer may give up. `SAL-PL-86w` has a gate of its own, so that its long wait holds no other step.
  `SAL-PL-86w` waits on `SAL-PL-86v` too, so that the gate of the other fixes lands none of its work.
- **A usage limit is a stop too.** `Driver` drops what an attempt wrote where the attempt meets the
  usage limit, as it does for an interrupted one, so `SAL-PL-86w` takes up both. The rule of SAL-PL-85
  that an expired session starts fresh holds here too. A limit may reset after the provider has let the
  session's cache go, and the step then begins anew.
- **A dropped last step finishes a plan too.** A3 asks that a finished plan finish itself, and a plan
  whose last open steps are dropped is finished (`SAL-CN-7`). `salon plan finish` refuses such a plan
  today, so `SAL-PL-86a` also says how the change reaches the repository's branch.
- **Older plans.** `standing_texts_plan.md` and `desk_and_dogfooding_plan.md` hold no open step that
  asks for the same thing as a step here. Step 6 of `standing_texts_plan.md` built the part of A5 that
  is already there. The A7 of `desk_and_dogfooding_plan.md` is another item than the A7 here.

## Steps

- [x] [[a]] {by SAL-TK-900; large} **A finished plan finishes itself.** A plan with an address is moved to `docs/salon/plans/done/` and committed by salon, through `PlanFinishing.Finish`, as soon as its last step is ticked or dropped and its work has landed. The move follows the last gate's landing, whether the person's command, the page or the server lands it. The move also follows a `human` step marked done after that gate, with `salon plan done` or with the page's Complete step (both `PlanMarksDone.Mark`), and an approved change that drops the last open step. Such a change drops every gate still to land, so nothing would carry the change from the plan's branch. Where the only work on the plan's branch that has not landed is to the plan's document, the approval brings the document to the repository's branch, as `PlanMarksDone.Mark` writes a tick there after the last landing, leaves the plan's branch holding nothing that the repository's branch lacks, and then moves the plan. Where the plan's branch holds other work that has not landed, the plan stays in `docs/salon/plans/`. Where `PlanFinishing.Finish` refuses, the landing, the mark or the change stands, and `salon plan finish` still makes the move later. A command prints why salon refused. On the page the reason is a warning of the move's answer (`PlanResult.Warnings`, filled in `src/Salon.Host/PlanMoves.cs`), also for a step marked done and a change approved, whose answers hold a message alone today. `docs/salon/styles/layout.md`, "The right-hand column", draws the answer of a plan's move below the toolbar, on the plan and on the step the move was made from, and never folds a warning; the step keeps that rule. Where the server lands an approval that was answered "Approved, merge pending" (`PlanScheduler.Land`), nobody is asking and nothing tells the person why the plan was not moved; `salon plan finish` then gives the reason. `salon plan finish` stays for a plan with no address. The step updates "Finished" of `docs/salon/concepts/SAL-CN-7-plan.md`, what `SAL-CN-11` says an approved change writes, and what `page.md` says a plan's move is answered with. A test is to catch a finished plan that stays in `docs/salon/plans/`, also where a change dropped the last open steps, a plan with a `human` step left that is moved, and a refused move that loses the landing.
  - Files: `src/Salon.Engine/PlanFinishing.cs`, `src/Salon.Engine/PlanLandings.cs`, `src/Salon.Engine/PlanChanges.cs`, `src/Salon.Engine/PlanMarksDone.cs`, `src/Salon.Host/PlanMoves.cs`, `src/Salon.Cli/PlanCheck.cs`, `tests/Salon.Engine.Tests/PlanFinishingTests.cs`, `docs/salon/concepts/SAL-CN-7-plan.md`, `docs/salon/concepts/SAL-CN-11-plan-change.md`, `docs/salon/manual/commands.md`, `docs/salon/manual/page.md`
  - Same file: `SAL-PL-79h` adds an option of `salon serve` under `src/Salon.Cli/**` and in `commands.md`, not a plan command. `SAL-PL-85m` changes what `commands.md` says of `salon measure`.
  - Same file: `SAL-PL-79m` sends notices from `src/Salon.Host/**` and does not change the moves of a plan.
  - Same file: `SAL-PL-79g`, `SAL-PL-79j` and `SAL-PL-79m` change `page.md` for reach, not for what a plan's move answers.
- [x] [[b]] {by SAL-TK-901} **A stop from a terminal warns first.** `salon decline` and `salon plan decline` end nothing on the first command where a step or an agent is running, and `salon plan decline` then declines no plan either, approved or not. Each command then names what it would stop and how long it has run, and says how to go on. The flag `--yes` is the second action, which an agent, a script or the server gives. Where nothing is running, both commands act as they do now. Three places in salon run `decline` for a person who has already asked, and each gives the flag: the detached command of `TaskLauncher.InterveneAsync` (the page declines a task), `TaskLauncher.EndAsync` (the page declines a plan, through `MachineCommands.EndTaskAsync`) and `Program.EndTaskAsync` (`salon plan decline` ends the plan's tasks). The step updates "Declined and ended" of `docs/salon/concepts/SAL-CN-7-plan.md` and the two decline commands in `commands.md`. A test is to catch a running task ended by one command without the flag, a decline from the page that stops at the warning, and a declined plan whose running task goes on.
  - Files: `src/Salon.Cli/Program.cs`, `src/Salon.Cli/PlanCheck.cs`, `src/Salon.Cli/TaskLauncher.cs`, `tests/Salon.Engine.Tests/StopWarningTests.cs`, `docs/salon/manual/commands.md`, `docs/salon/concepts/SAL-CN-7-plan.md`
  - Same file: `SAL-PL-86a` changes the plan finishing part of `PlanCheck.cs`, of `commands.md` and of SAL-CN-7, and this step changes `DeclineAsync`, the decline commands and "Declined and ended".
  - Same file: `SAL-PL-79h` adds an option of `salon serve`, not the decline commands. `SAL-PL-85m` changes what `commands.md` says of `salon measure`.
- [x] [[c]] {by SAL-TK-902} **An old server says so.** Where the build that `salon serve` runs differs from the build in use, named by `salon/current` (`InstalledBuilds`), the page says so. The button of the machine in the header counts it as a problem, its panel names both builds and says to start the server again, and a gate or a decision in the command bar says the same in one line. `docs/salon/styles/layout.md` under "The page" keeps problems in the button of the machine, and the step keeps that rule. A server run from the source tree says nothing. The step updates `installing.md`, `server.md` and what `page.md` says under "The machine is in the header". A test is to catch an install made under a running server that the page does not tell of.
  - Files: `src/Salon.Cli/Program.cs`, `src/Salon.Cli/Composition.cs`, `src/Salon.Cli/SalonHome.cs`, `src/Salon.Host/**`, `src/Salon.UI/**`, `tests/Salon.Host.Tests/OlderServerTests.cs`, `docs/salon/manual/installing.md`, `docs/salon/manual/server.md`, `docs/salon/manual/page.md`, `docs/salon/styles/layout.md`
  - Same file: `SAL-PL-86b` changes the decline commands in `Program.cs`, and this step changes how the server is composed.
  - Same file: `SAL-PL-86a` changes what a move of a plan answers in `PlanMoves.cs`, and this step tells of the server's build.
  - Same file: `SAL-PL-79g`, `SAL-PL-79h`, `SAL-PL-79j` and `SAL-PL-79m` change the connection, the start at logon, the web app and the notices, none of which names a build. The person lets this step come first.
- [x] [[d]] {by SAL-TK-903; small} **The latest note is marked.** The section of notes that `PromptBuilder.RetryNotes` writes marks which note is latest and says that a later note replaces what it contradicts in an earlier one. The reviewer is told the same, in the same words, so that a reviewer does not fail work for following the later note. A test is to catch a prompt of an author or of a reviewer, with two notes that contradict each other, that does not show which one holds.
  - Files: `src/Salon.Core/PromptBuilder.cs`, `tests/Salon.Core.Tests/RetryNotesTests.cs`
  - Same file: `SAL-PL-85k` adds the text that keeps a task through a compression, not the retry notes.
- [x] [[e]] {after a, b, c, d; gate} **Finishing, stopping, builds and notes.** The person merges the first four fixes. `salon decline` warns before the decline stops running work, a finished plan moves itself to `done/`, the page tells of an old server, and a retried step knows which note holds.
- [x] [[f]] {after e; by SAL-TK-914; small} **A summary tells of a stopped step.** A task's summary says of each attempt that was stopped while the attempt ran whether a later attempt took the step up again, began the step anew, or did not come. The step reads `SummaryWriter` first and copies the way it lists attempts. The step adds what became of each stopped attempt to "The task's summary and outcome" of `docs/salon/manual/architecture.md`, which lists what `summary.md` holds. A test is to catch a task that was stopped and resumed, or declined, whose summary does not say what became of the stopped step.
  - Files: `src/Salon.Engine/SummaryWriter.cs`, `tests/Salon.Engine.Tests/StoppedAttemptSummaryTests.cs`, `docs/salon/manual/architecture.md`
  - Same file: `SAL-PL-85j`, `SAL-PL-85k` and `SAL-PL-85m` change what `architecture.md` says of sessions, not of the summary.
- [x] [[g]] {after y; by SAL-TK-923; large} **A territory change holds its step.** A proposed change of a plan's territory names the step the change is for, and that step does not start while the change waits (`PlanChanges`, and the refusal of `Touches` in `PlanTasks.cs`). A change that names a step already started or merged is refused unless the change also adds or alters a step that will use the new path, and the refusal says so to the owner. A waiting change that can no longer be approved says so where the change is decided: on the page in the change's section (`PlanCommands`) of the plan's right-hand column, beside Approve and Decline, and in what the command line shows of the change. `docs/salon/styles/layout.md` keeps a plan change decided beside the change ("The toolbar") and never folds a warning ("The right-hand column"), and the step keeps both rules. The text of `propose_change` tells the owner to say once that a change waits. The step updates `SAL-CN-11`, which tells of a waiting change, and `SAL-CN-7` where its words no longer hold. A test is to catch a step that starts while its territory change waits.
  - Files: `src/Salon.Engine/PlanChanges.cs`, `src/Salon.Engine/PlanTasks.cs`, `src/Salon.Core/PlanRun.cs`, `src/Salon.Core/PlanView.cs`, `src/Salon.Core/Owner.cs`, `src/Salon.Core/Texts/owner-tool-propose-change.md`, `src/Salon.Cli/PlanCheck.cs`, `src/Salon.Host/**`, `src/Salon.UI/**`, `tests/Salon.Engine.Tests/TerritoryChangeTests.cs`, `docs/salon/concepts/SAL-CN-7-plan.md`, `docs/salon/concepts/SAL-CN-11-plan-change.md`
  - Same file: `SAL-PL-79g`, `SAL-PL-79j` and `SAL-PL-79m` change the connection, the web app and the notices, not how a change is shown. `SAL-PL-79h` adds an option of `salon serve`, not what a change shows.
- [x] [[h]] {after e; by SAL-TK-915; small} **Standing texts get four new rules.** This step holds the words of the dropped steps `SAL-PL-86n`, `SAL-PL-86t` and `SAL-PL-86u` too. First, a brief omits what salon enforces. The rule that a brief leaves out everything salon enforces goes into `brief-rule.md`, which the Desk, a plan's owner and a planner all get. The rule covers the places to write and the time limits, and more, with examples, such as that no agent can activate a Specialist. `desk.md` loses its own sentence that a description does not repeat the places to write or the time limits, so that the rule stands once. `desk.md` keeps the sentences that say what salon's prompt tells a step. Second, a cited question gives its words. The standing texts of the Desk, a plan's owner and a Specialist say that a brief which cites a question gives the question's words, not only its address. The standing texts also say that a committed document cites no question that has no answer. Third, a landing or refusal is reviewed. `specialist.md` says that after a landing or a refusal a Specialist compares what landed with its goal before it sends out more work. A Specialist proposes no new work while the Specialist asks why its last proposal was refused. Where decisions for the person depend on one another, the Specialist brings one at a time. The words are general to every Specialist. Fourth, the record and the text agree. Where a Specialist's definition names where its record is kept, `specialist.md` tells the Specialist to keep next steps and evidence there, and does not lead the Specialist to ask for a plan for the record. Where no record is named, the text stays as now. Work that spans several tasks still starts with a plan. No test reads the words. The text rules check the text.
  - Files: `src/Salon.Core/Texts/brief-rule.md`, `src/Salon.Core/Texts/desk.md`, `src/Salon.Core/Texts/specialist.md`
  - Same file: `SAL-PL-86p`, `SAL-PL-86r` and `SAL-PL-86s` add other sentences to `desk.md` and `specialist.md`.
- [x] [[j]] {after e; by SAL-TK-916; small} **A rename only of case is committed.** A file that an author renames only by the case of its name has the new case in salon's commit on Windows (`GitSourceControl`, at its `add --all`), where git keeps the old path today. A test is to catch a commit that holds the old name after the rename.
  - Files: `src/Salon.SourceControl.Git/GitSourceControl.cs`, `tests/Salon.Engine.Tests/CaseRenameTests.cs`
- [x] [[k]] {after e; by SAL-TK-917} **A claimed rename is checked.** Salon compares an author's account that says a file was renamed or deleted with the changed paths salon records for the attempt, and shows the reviewer each claim the paths do not bear out. An account that names no such file adds nothing to the reviewer's prompt. The step finds how an account names a file before it chooses what to compare. The step updates item 6 of "What a step is given" in `docs/salon/manual/architecture.md`, and what `docs/salon/manual/workflows.md` says a reviewer is told and shown. A test is to catch a reviewer who is not told that a claimed rename did not happen.
  - Files: `src/Salon.Core/PromptBuilder.cs`, `src/Salon.Engine/Driver.cs`, `tests/Salon.Engine.Tests/ClaimedRenameTests.cs`, `docs/salon/manual/architecture.md`, `docs/salon/manual/workflows.md`
  - Same file: `SAL-PL-86d` changes the retry notes of `PromptBuilder.cs`, and this step changes what a reviewer is shown of the changed files.
  - Same file: `SAL-PL-86f` changes what `architecture.md` says of the summary, not of what a step is given.
  - Same file: `SAL-PL-85j`, `SAL-PL-85k` and `SAL-PL-85m` change what is said of sessions, compression and the trial, not the reviewer's account of files.
- [x] [[m]] {after e; by SAL-TK-918; small} **A search names what it left out.** `list_files` and `search_files` (`StepFiles`) say that something was left out only where the thing left out falls under the prefix asked. Each then names the files over the size limit and the first folder that the total limit cut short. A binary file over the size limit is skipped in silence, as other binary files are. The step updates what `workflows.md` says of the two tools. A test is to catch a warning for a file outside the prefix, and a file left out that is not named.
  - Files: `src/Salon.Engine/StepFiles.cs`, `src/Salon.Engine/StepFiles.Search.cs`, `tests/Salon.Engine.Tests/StepFilesLeftOutTests.cs`, `docs/salon/manual/workflows.md`
  - Same file: `SAL-PL-86k` changes what `workflows.md` says a reviewer is shown, not the two tools.
  - Same file: `SAL-PL-85j` and `SAL-PL-85k` change what `workflows.md` says of sessions, not of the two tools.
- [ ] [[n]] {dropped} **A cited question gives its words.** `SAL-PL-86h` holds this step's words.
- [ ] [[p]] {after h, z} **An answer settles other questions.** The Desk gets `withdraw`, the tool a Specialist has, to take back a fork of its own that no longer needs an answer (`ForkAnswers.Withdraw`). The tool refuses a fork of another conversation. The standing texts of the Desk and of a Specialist say that when an answer arrives, the agent checks its other open questions, withdraws those the answer settles and says which, citing the answer. The step updates each concept and manual page that says the Desk cannot withdraw a fork, such as what `page.md` says of a Desk's `choose` fork. A test is to catch a withdrawn fork of the Desk that still waits on the person.
  - Files: `src/Salon.Core/Desk.cs`, `src/Salon.Core/Texts/desk.md`, `src/Salon.Core/Texts/specialist.md`, `src/Salon.Engine/DeskRoom.cs`, `tests/Salon.Engine.Tests/DeskForkWithdrawTests.cs`, `docs/salon/manual/server.md`, `docs/salon/manual/page.md`, `docs/salon/concepts/**`
  - Same file: `SAL-PL-86h` adds other sentences to `desk.md` and `specialist.md`.
  - Same file: `SAL-PL-86a` and `SAL-PL-86g` change what SAL-CN-7 and SAL-CN-11 say of finishing and of changes, not of forks.
  - Same file: `SAL-PL-86c` changes what `server.md` and `page.md` say of the server's build, not of the Desk's tools.
  - Same file: `SAL-PL-86w` changes what SAL-CN-15 says of a step that was stopped, not of forks.
  - Same file: `SAL-PL-79g`, `SAL-PL-79h`, `SAL-PL-79j` and `SAL-PL-79m` change `server.md` and `page.md` for reach, not for the Desk's forks.
- [x] [[q]] {after e; by SAL-TK-919; small} **The examples set all three role models.** `docs/salon/manual/model-roles.json` sets `desk`, `owner` and `specialist`, each to a strong model, and `workflows.md` says why a strong model is set. No new test is needed for the example.
  - Files: `docs/salon/manual/model-roles.json`, `docs/salon/manual/workflows.md`
  - Same file: `SAL-PL-86k` and `SAL-PL-86m` change what `workflows.md` says of reviewers and of the file tools, not of models.
  - Same file: `SAL-PL-85j` and `SAL-PL-85k` change what `workflows.md` says of sessions, not of models.
- [x] [[r]] {after y; by SAL-TK-928} **A changed definition is news.** A Specialist hears of a change to its accepted definition as an event, as the Specialist hears of its activation, with what changed. The Specialist's next turn weighs whether its plans and holds still stand. The event is listed where events are listed, in `desk.md` and in `server.md`. A test is to catch an accepted change of a definition that gives the Specialist no turn that names the change.
  - Files: `src/Salon.Engine/SpecialistEvents.cs`, `src/Salon.Engine/SpecialistActivations.cs`, `src/Salon.Core/Specialists.cs`, `src/Salon.Core/SpecialistListening.cs`, `src/Salon.Core/Texts/desk.md`, `tests/Salon.Engine.Tests/SpecialistDefinitionNewsTests.cs`, `docs/salon/manual/server.md`
  - Same file: `SAL-PL-86h` and `SAL-PL-86p` change other sentences of `desk.md`.
  - Same file: `SAL-PL-86c` and `SAL-PL-86p` change what `server.md` says of builds and of the Desk's tools, not of events.
  - Same file: `SAL-PL-86s` adds another event to `SpecialistEvents.cs` and `server.md`.
  - Same file: `SAL-PL-79h`, `SAL-PL-79j` and `SAL-PL-79m` change what `server.md` says of reach, not of events.
- [x] [[y]] {after f, h, j, m, q; gate} **The five small fixes.** The person merges the five small fixes. A summary tells what became of a stopped step, the standing texts hold four new rules, a rename only of case is committed, a search names what it left out, and the examples set all three role models. `SAL-PL-86g` and `SAL-PL-86r` start after this gate and need about 2,600,000 more weighted tokens.
  - Read: account of SAL-PL-86h
- [ ] [[z]] {after y; human} **Release the held steps.** The person marks this step done when the held steps `SAL-PL-86p` and `SAL-PL-86s` are to start. Until then neither starts. The person asks the plan's owner for a change to release or drop only one of them.
- [ ] [[s]] {after h, z; large} **A Specialist's hold is recorded.** A Specialist that waits names what it waits on as an open question, a proposal or a wait on a task, not only in prose, and `specialist.md` says so. A Specialist gets a tool that records a wait on a task by the task's address. The wait ends when that task lands or is declined, which gives the Specialist a turn. The Specialist's node on the plane and the Status tab of its right-hand column say which task it waits on. `docs/salon/styles/layout.md` keeps the waiting sign for what waits on the person, so a wait on a task shows no such sign and adds to no such count. `layout.md`, "The right-hand column", lists what a Specialist's Status tab holds, and the step adds the wait on a task to that list. The step updates that list, `server.md` and what `page.md` says of the Specialist's column. A test is to catch a wait on a task that has landed which still shows, or which gives no turn.
  - Files: `src/Salon.Core/SpecialistAgent.cs`, `src/Salon.Core/WaitRule.cs`, `src/Salon.Core/Texts/specialist.md`, `src/Salon.Engine/SpecialistRoom.cs`, `src/Salon.Engine/SpecialistListeners.cs`, `src/Salon.Engine/SpecialistEvents.cs`, `src/Salon.Host/**`, `src/Salon.UI/**`, `tests/Salon.Engine.Tests/SpecialistWaitTests.cs`, `docs/salon/manual/server.md`, `docs/salon/manual/page.md`, `docs/salon/styles/layout.md`
  - Same file: `SAL-PL-86h` and `SAL-PL-86p` add other sentences to `specialist.md`.
  - Same file: `SAL-PL-86c` changes what `layout.md` says of the server's build, and `SAL-PL-79g` and `SAL-PL-79m` change what `layout.md` says of reach, not of a Specialist's column.
  - Same file: `SAL-PL-86r` adds another event to `SpecialistEvents.cs` and `server.md`.
  - Same file: `SAL-PL-86c`, `SAL-PL-86g` and `SAL-PL-86p` change other parts of the page and of `server.md`.
  - Same file: `SAL-PL-79g`, `SAL-PL-79h`, `SAL-PL-79j` and `SAL-PL-79m` change the page and `server.md` for reach, not for a Specialist's wait.
- [ ] [[t]] {dropped} **A landing or refusal is reviewed.** `SAL-PL-86h` holds this step's words.
- [ ] [[u]] {dropped} **The record and the text agree.** `SAL-PL-86h` holds this step's words.
- [x] [[v]] {after g, r; gate} **Territory holds and definition news.** The person merges the hold of a step whose territory change waits, and the news to a Specialist that its accepted definition changed. This gate waits on no held step.
  - Read: account of SAL-PL-86g
  - Read: account of SAL-PL-86r
- [ ] [[w]] {after v, SAL-PL-85q; large} **A stopped step goes on in its session.** An attempt that was stopped while the attempt ran is taken up in the same provider session, with its working copy kept and not rewound. A stop by an abort, by the end of the driving process and by the provider's usage limit are each such a stop. The step reads the answer to `SAL-PL-85r` under "Decided" of SAL-PL-85 and builds on the session ids and the working copy that SAL-PL-85 records. The step begins anew, as now, where the provider cannot continue a session, where `authorSessions` keeps no session for the step, and where the session is lost, expired or of another model or provider, as SAL-PL-85 says of an author's session. The summary says which happened. The step updates "Abort" in `docs/salon/concepts/SAL-CN-15-pause.md` and what `docs/salon/manual/commands.md` says of `abort`, which both say that a step cut off loses what it had not committed. The step also updates "The provider's usage limit" in `docs/salon/manual/architecture.md`, which says that what the attempt wrote goes, and what SAL-PL-85 adds to that page of an author that goes on. The person drops this step where `SAL-PL-85r` keeps a fresh session for each attempt. The step needs nothing that `SAL-PL-86v` lands. The step waits on `SAL-PL-86v` because a gate lands what the plan's branch holds, and without the wait `SAL-PL-86v` could land this step with the other fixes. A test is to catch a resumed task whose stopped attempt, with a session that can be taken up, loses its work or starts a new session.
  - Files: `src/Salon.Engine/Driver.cs`, `src/Salon.Core/StepSessions.cs`, `src/Salon.Engine/SummaryWriter.cs`, `tests/Salon.Engine.Tests/ResumedSessionTests.cs`, `docs/salon/manual/architecture.md`, `docs/salon/manual/commands.md`, `docs/salon/concepts/SAL-CN-15-pause.md`
  - Same file: `SAL-PL-86f` writes what became of a stopped step in `SummaryWriter.cs`. Where `SAL-PL-86f` is dropped, this step writes it.
  - Same file: `SAL-PL-79h` adds an option of `salon serve` in `commands.md`, not `abort`.
- [ ] [[x]] {after w; gate} **Stopped steps go on.** The person stops a running step, resumes the task and sees the step go on where it stopped. Where the person drops `SAL-PL-86w`, the person drops this gate too.
